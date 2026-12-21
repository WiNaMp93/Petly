using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול תיקים רפואיים + מודול חיסונים וטיפולים
public class MedicalService
{
    public const int UpcomingDays = 30;   // "טיפול קרוב" = מועד מומלץ שחל ב-30 הימים הקרובים

    private readonly PetlyDbContext _db;
    private readonly PetService _pets;

    public MedicalService(PetlyDbContext db, PetService pets)
    {
        _db = db;
        _pets = pets;
    }

    // ----- ביקורים רפואיים ואבחנות -----

    // ההיסטוריה הרפואית של חיה, מהחדש לישן
    public async Task<List<MedicalRecordDto>> GetRecordsAsync(CurrentUser current, int petId)
    {
        await _pets.GetPetWithAccessCheckAsync(current, petId);   // בעלים רואה רק תיק של חיה שלו

        var records = await _db.MedicalRecords.Include(r => r.Vet).ThenInclude(v => v.User)
            .Where(r => r.PetId == petId)
            .OrderByDescending(r => r.VisitDate).ToListAsync();
        return records.Select(ToDto).ToList();
    }

    // הוספת ביקור רפואי (וטרינר בלבד)
    public async Task<MedicalRecordDto> AddRecordAsync(CurrentUser current, int petId, MedicalRecordRequest req)
    {
        int vetId = await GetVetIdAsync(current);                  // זורק שגיאה אם המשתמש אינו וטרינר
        await _pets.GetPetWithAccessCheckAsync(current, petId);    // מוודא שהחיה קיימת

        var record = new MedicalRecord
        {
            PetId = petId,
            VetId = vetId,
            VisitDate = req.VisitDate,
            Diagnosis = req.Diagnosis,
            Notes = req.Notes
        };
        _db.MedicalRecords.Add(record);
        await _db.SaveChangesAsync();

        return ToDto(await _db.MedicalRecords.Include(r => r.Vet).ThenInclude(v => v.User).FirstAsync(r => r.Id == record.Id));
    }

    // עדכון ביקור רפואי קיים (וטרינר בלבד)
    public async Task<MedicalRecordDto> UpdateRecordAsync(CurrentUser current, int recordId, MedicalRecordRequest req)
    {
        await GetVetIdAsync(current);

        var record = await _db.MedicalRecords.Include(r => r.Vet).ThenInclude(v => v.User)
                         .FirstOrDefaultAsync(r => r.Id == recordId)
                     ?? throw AppException.NotFound("הרשומה הרפואית לא נמצאה");

        record.VisitDate = req.VisitDate;
        record.Diagnosis = req.Diagnosis;
        record.Notes = req.Notes;
        await _db.SaveChangesAsync();
        return ToDto(record);
    }

    // ----- חיסונים וטיפולים -----

    // היסטוריית הטיפולים והחיסונים של חיה לפי תאריך, מהחדש לישן
    public async Task<List<TreatmentDto>> GetTreatmentsAsync(CurrentUser current, int petId)
    {
        await _pets.GetPetWithAccessCheckAsync(current, petId);

        var list = await TreatmentsWithDetails().Where(t => t.PetId == petId)
            .OrderByDescending(t => t.DatePerformed).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    // הוספת טיפול או חיסון (וטרינר בלבד)
    public async Task<TreatmentDto> AddTreatmentAsync(CurrentUser current, int petId, TreatmentRequest req)
    {
        int vetId = await GetVetIdAsync(current);
        await _pets.GetPetWithAccessCheckAsync(current, petId);

        var kind = ValidateTreatment(req);   // בדיקות תקינות משותפות להוספה ולעדכון

        var treatment = new Treatment
        {
            PetId = petId,
            VetId = vetId,
            Kind = kind,
            Name = req.Name,
            DatePerformed = req.DatePerformed,
            NextDueDate = req.NextDueDate,
            Notes = req.Notes
        };
        _db.Treatments.Add(treatment);
        await _db.SaveChangesAsync();

        return ToDto(await TreatmentsWithDetails().FirstAsync(t => t.Id == treatment.Id));
    }

    // עדכון טיפול או חיסון קיים (וטרינר בלבד) - למשל תיקון תאריך או שינוי המועד המומלץ הבא
    public async Task<TreatmentDto> UpdateTreatmentAsync(CurrentUser current, int treatmentId, TreatmentRequest req)
    {
        await GetVetIdAsync(current);          // רק וטרינר רשאי לעדכן
        var kind = ValidateTreatment(req);     // אותן בדיקות תקינות כמו בהוספה

        var treatment = await TreatmentsWithDetails().FirstOrDefaultAsync(t => t.Id == treatmentId)
                        ?? throw AppException.NotFound("הטיפול לא נמצא");

        treatment.Kind = kind;
        treatment.Name = req.Name;
        treatment.DatePerformed = req.DatePerformed;
        treatment.NextDueDate = req.NextDueDate;
        treatment.Notes = req.Notes;
        await _db.SaveChangesAsync();          // EF Core מזהה אילו שדות השתנו ומעדכן רק אותם
        return ToDto(treatment);
    }

    // מעקב אחר מועדים מתקרבים: טיפולים וחיסונים שהמועד הבא שלהם חל בימים הקרובים.
    // בעלים רואה רק את החיות שלו; וטרינר ומנהל רואים את כל המרפאה.
    public async Task<List<TreatmentDto>> GetUpcomingAsync(CurrentUser current)
    {
        var today = DateTime.Today;
        var until = today.AddDays(UpcomingDays);

        var query = TreatmentsWithDetails().Where(t => t.NextDueDate >= today && t.NextDueDate <= until);
        if (current.IsOwner)
            query = query.Where(t => t.Pet.OwnerId == current.Id);

        var list = await query.OrderBy(t => t.NextDueDate).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    // האם מועד הטיפול הבא "מתקרב"? פונקציה טהורה שמרכזת את הכלל - נבדקת בבדיקות יחידה
    public static bool IsDueSoon(DateTime? nextDueDate, DateTime today)
    {
        return nextDueDate != null && nextDueDate >= today.Date && nextDueDate <= today.Date.AddDays(UpcomingDays);
    }

    // ----- פונקציות עזר -----

    // מחזיר את מזהה הווטרינר של המשתמש המחובר. רק וטרינר רשאי לכתוב בתיק הרפואי.
    private async Task<int> GetVetIdAsync(CurrentUser current)
    {
        if (!current.IsVet)
            throw AppException.Forbidden("רק וטרינר רשאי לעדכן את התיק הרפואי");

        var vet = await _db.Vets.FirstOrDefaultAsync(v => v.UserId == current.Id)
                  ?? throw AppException.Forbidden("לא נמצא פרופיל וטרינר למשתמש זה");
        return vet.Id;
    }

    // בדיקות תקינות של טופס טיפול / חיסון. מחזירה את סוג הטיפול כ-enum.
    private static TreatmentKind ValidateTreatment(TreatmentRequest req)
    {
        if (!Enum.TryParse<TreatmentKind>(req.Kind, out var kind))
            throw AppException.BadRequest("יש לבחור חיסון או טיפול");
        if (req.NextDueDate != null && req.NextDueDate <= req.DatePerformed)
            throw AppException.BadRequest("המועד הבא חייב להיות אחרי תאריך הביצוע");
        return kind;
    }

    private IQueryable<Treatment> TreatmentsWithDetails() => _db.Treatments
        .Include(t => t.Pet).ThenInclude(p => p.Owner)
        .Include(t => t.Vet).ThenInclude(v => v.User);

    private static MedicalRecordDto ToDto(MedicalRecord r) => new()
    {
        Id = r.Id,
        PetId = r.PetId,
        VetName = r.Vet.User.FullName,
        VisitDate = r.VisitDate,
        Diagnosis = r.Diagnosis,
        Notes = r.Notes
    };

    private static TreatmentDto ToDto(Treatment t) => new()
    {
        Id = t.Id,
        PetId = t.PetId,
        PetName = t.Pet.Name,
        OwnerName = t.Pet.Owner.FullName,
        VetName = t.Vet.User.FullName,
        Kind = t.Kind.ToString(),
        Name = t.Name,
        DatePerformed = t.DatePerformed,
        NextDueDate = t.NextDueDate,
        Notes = t.Notes
    };
}
