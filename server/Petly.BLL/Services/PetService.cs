using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול חיות מחמד (וגם "מודול בעלי חיות מחמד": הצגת החיות המשויכות למשתמש)
public class PetService
{
    private const int MaxImageLength = 2_000_000;   // גודל מקסימלי לתמונה (כ-1.5MB אחרי קידוד base64)

    private readonly PetlyDbContext _db;

    public PetService(PetlyDbContext db)
    {
        _db = db;
    }

    // רשימת חיות: בעלים רואה רק את החיות שלו; וטרינר ומנהל רואים את כולן (עם אפשרות חיפוש)
    public async Task<List<PetDto>> GetPetsAsync(CurrentUser current, string? search)
    {
        var query = _db.Pets.Include(p => p.Owner).AsQueryable();   // Include טוען גם את פרטי הבעלים

        if (current.IsOwner)
            query = query.Where(p => p.OwnerId == current.Id);      // סינון לפי הרשאה

        if (!string.IsNullOrWhiteSpace(search))                      // חיפוש לפי שם החיה או שם הבעלים
            query = query.Where(p => p.Name.Contains(search) || p.Owner.FullName.Contains(search));

        var pets = await query.OrderBy(p => p.Name).ToListAsync();
        return pets.Select(ToDto).ToList();
    }

    // חיה אחת לפי מזהה (כולל בדיקת הרשאה)
    public async Task<PetDto> GetPetAsync(CurrentUser current, int petId)
    {
        return ToDto(await GetPetWithAccessCheckAsync(current, petId));
    }

    // הוספת חיה חדשה. החיה משויכת למשתמש המחובר.
    public async Task<PetDto> AddPetAsync(CurrentUser current, PetRequest req)
    {
        if (!current.IsOwner)   // רק בעלי חיות מוסיפים חיות לחשבון שלהם
            throw AppException.Forbidden("רק בעל חיית מחמד יכול להוסיף חיה לחשבון שלו");

        var pet = new Pet { OwnerId = current.Id };
        CopyFields(req, pet);
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        return await GetPetAsync(current, pet.Id);   // טוענים מחדש כדי לקבל גם את שם הבעלים
    }

    // עדכון פרטי חיה
    public async Task<PetDto> UpdatePetAsync(CurrentUser current, int petId, PetRequest req)
    {
        var pet = await GetPetWithAccessCheckAsync(current, petId);
        CopyFields(req, pet);
        await _db.SaveChangesAsync();
        return ToDto(pet);
    }

    // מחיקת חיה (יחד איתה נמחקים התורים והתיק הרפואי שלה - הוגדר ב-DbContext)
    public async Task DeletePetAsync(CurrentUser current, int petId)
    {
        if (current.IsVet)   // וטרינר לא מוחק חיות; רק הבעלים או המנהל
            throw AppException.Forbidden();

        var pet = await GetPetWithAccessCheckAsync(current, petId);
        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();
    }

    // פונקציה מרכזית לאבטחת מידע: טוענת חיה ובודקת שלמשתמש מותר לגשת אליה.
    // משתמש רגיל יכול לגשת רק לחיות שלו. גם שירותים אחרים (תורים, תיק רפואי) משתמשים בה.
    public async Task<Pet> GetPetWithAccessCheckAsync(CurrentUser current, int petId)
    {
        var pet = await _db.Pets.Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == petId)
                  ?? throw AppException.NotFound("חיית המחמד לא נמצאה");

        if (current.IsOwner && pet.OwnerId != current.Id)
            throw AppException.Forbidden("אין לך גישה לחיית מחמד זו");

        return pet;
    }

    // העתקת השדות מהבקשה אל הישות, כולל בדיקות תקינות בצד השרת
    private static void CopyFields(PetRequest req, Pet pet)
    {
        if (req.BirthDate > DateTime.Today)
            throw AppException.BadRequest("תאריך הלידה לא יכול להיות בעתיד");

        if (req.ImageData != null && req.ImageData.Length > MaxImageLength)
            throw AppException.BadRequest("התמונה גדולה מדי (עד 1.5MB)");

        pet.Name = req.Name.Trim();
        pet.Species = req.Species.Trim();
        pet.Breed = req.Breed;
        pet.Gender = req.Gender;
        pet.BirthDate = req.BirthDate;
        pet.WeightKg = req.WeightKg;
        pet.Allergies = req.Allergies;
        pet.ImageData = req.ImageData;
    }

    private static PetDto ToDto(Pet p) => new()
    {
        Id = p.Id,
        OwnerId = p.OwnerId,
        OwnerName = p.Owner.FullName,
        OwnerPhone = p.Owner.PhoneNumber,
        Name = p.Name,
        Species = p.Species,
        Breed = p.Breed,
        Gender = p.Gender,
        BirthDate = p.BirthDate,
        WeightKg = p.WeightKg,
        Allergies = p.Allergies,
        ImageData = p.ImageData
    };
}
