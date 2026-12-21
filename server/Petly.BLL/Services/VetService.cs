using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול וטרינרים: פרטים, שעות עבודה וחסימות זמן
public class VetService
{
    private readonly PetlyDbContext _db;
    private readonly UserManager<AppUser> _users;

    public VetService(PetlyDbContext db, UserManager<AppUser> users)
    {
        _db = db;
        _users = users;
    }

    // רשימת וטרינרים. בעלי חיות רואים רק וטרינרים פעילים (לקביעת תור); מנהל רואה את כולם.
    public async Task<List<VetDto>> GetVetsAsync(CurrentUser current)
    {
        var query = _db.Vets.Include(v => v.User).AsQueryable();
        if (!current.IsAdmin)
            query = query.Where(v => v.User.IsActive);

        var vets = await query.OrderBy(v => v.User.FullName).ToListAsync();
        return vets.Select(ToDto).ToList();
    }

    // פרופיל הווטרינר של המשתמש המחובר
    public async Task<VetDto> GetMyVetAsync(CurrentUser current)
    {
        var vet = await _db.Vets.Include(v => v.User).FirstOrDefaultAsync(v => v.UserId == current.Id)
                  ?? throw AppException.NotFound("לא נמצא פרופיל וטרינר למשתמש זה");
        return ToDto(vet);
    }

    // הוספת וטרינר (מנהל בלבד): יוצר חשבון משתמש עם תפקיד "וטרינר" + פרופיל מקצועי
    public async Task<VetDto> CreateVetAsync(CreateVetRequest req)
    {
        if (await _users.FindByEmailAsync(req.Email) != null)
            throw AppException.Conflict("כתובת האימייל כבר רשומה במערכת");

        var user = new AppUser { UserName = req.Email, Email = req.Email, FullName = req.FullName, PhoneNumber = req.Phone };
        var result = await _users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            throw AppException.BadRequest("יצירת המשתמש נכשלה: " + string.Join(", ", result.Errors.Select(e => e.Description)));
        await _users.AddToRoleAsync(user, Roles.Vet);

        var vet = new Vet { UserId = user.Id, Specialty = req.Specialty, LicenseNumber = req.LicenseNumber };

        // שעות עבודה התחלתיות: ראשון עד חמישי, 09:00-17:00. אפשר לשנות אחר כך במסך "שעות העבודה".
        for (var day = DayOfWeek.Sunday; day <= DayOfWeek.Thursday; day++)
            vet.WorkingHours.Add(new WorkingHours { DayOfWeek = day, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(17) });

        _db.Vets.Add(vet);
        await _db.SaveChangesAsync();

        vet.User = user;
        return ToDto(vet);
    }

    // עדכון פרטים אישיים ומקצועיים (המנהל, או הווטרינר עצמו)
    public async Task<VetDto> UpdateVetAsync(CurrentUser current, int vetId, UpdateVetRequest req)
    {
        var vet = await GetVetWithAccessCheckAsync(current, vetId);
        vet.User.FullName = req.FullName;
        vet.User.PhoneNumber = req.Phone;
        vet.Specialty = req.Specialty;
        vet.LicenseNumber = req.LicenseNumber;
        await _db.SaveChangesAsync();
        return ToDto(vet);
    }

    // ----- שעות עבודה -----

    public async Task<List<WorkingHoursDto>> GetWorkingHoursAsync(int vetId)
    {
        var hours = await _db.WorkingHours.Where(w => w.VetId == vetId)
            .OrderBy(w => w.DayOfWeek).ThenBy(w => w.StartTime).ToListAsync();

        return hours.Select(w => new WorkingHoursDto
        {
            DayOfWeek = (int)w.DayOfWeek,
            StartTime = w.StartTime.ToString(@"hh\:mm"),   // הופכים את השעה לטקסט בפורמט "09:00"
            EndTime = w.EndTime.ToString(@"hh\:mm")
        }).ToList();
    }

    // שמירת שעות העבודה: מחליפים את כל הרשימה הישנה ברשימה החדשה
    public async Task SetWorkingHoursAsync(CurrentUser current, int vetId, List<WorkingHoursDto> items)
    {
        await GetVetWithAccessCheckAsync(current, vetId);   // בדיקת הרשאה

        var newHours = new List<WorkingHours>();
        foreach (var item in items)
        {
            // המרת הטקסט לשעה. TryParse מחזיר false אם הטקסט אינו שעה תקינה.
            if (!TimeSpan.TryParse(item.StartTime, out var start) || !TimeSpan.TryParse(item.EndTime, out var end))
                throw AppException.BadRequest("פורמט השעה אינו תקין");
            if (start >= end)
                throw AppException.BadRequest("שעת ההתחלה חייבת להיות לפני שעת הסיום");

            // בודקים שהטווח החדש לא חופף לטווח אחר באותו יום
            if (newHours.Any(h => (int)h.DayOfWeek == item.DayOfWeek && start < h.EndTime && h.StartTime < end))
                throw AppException.BadRequest("יש טווחי שעות חופפים באותו יום");

            newHours.Add(new WorkingHours { VetId = vetId, DayOfWeek = (DayOfWeek)item.DayOfWeek, StartTime = start, EndTime = end });
        }

        _db.WorkingHours.RemoveRange(_db.WorkingHours.Where(w => w.VetId == vetId));   // מחיקת הישנים
        _db.WorkingHours.AddRange(newHours);                                            // הוספת החדשים
        await _db.SaveChangesAsync();                                                   // שתי הפעולות נשמרות יחד
    }

    // ----- הפסקות וחסימות זמן -----

    // חסימות עתידיות של הווטרינר
    public async Task<List<TimeBlockDto>> GetTimeBlocksAsync(CurrentUser current, int vetId)
    {
        await GetVetWithAccessCheckAsync(current, vetId);
        var blocks = await _db.TimeBlocks.Where(b => b.VetId == vetId && b.End >= DateTime.Now)
            .OrderBy(b => b.Start).ToListAsync();
        return blocks.Select(b => new TimeBlockDto { Id = b.Id, Start = b.Start, End = b.End, Reason = b.Reason }).ToList();
    }

    public async Task<TimeBlockDto> AddTimeBlockAsync(CurrentUser current, int vetId, TimeBlockRequest req)
    {
        await GetVetWithAccessCheckAsync(current, vetId);
        if (req.Start >= req.End)
            throw AppException.BadRequest("תחילת החסימה חייבת להיות לפני הסוף");

        // לא חוסמים זמן שכבר נקבע בו תור - קודם צריך לבטל או להזיז את התור
        bool hasAppointment = await _db.Appointments.AnyAsync(a =>
            a.VetId == vetId && a.Status == AppointmentStatus.Scheduled && a.Start < req.End && req.Start < a.End);
        if (hasAppointment)
            throw AppException.Conflict("יש תורים שנקבעו בזמן הזה. יש לבטל או להזיז אותם קודם");

        var block = new TimeBlock { VetId = vetId, Start = req.Start, End = req.End, Reason = req.Reason };
        _db.TimeBlocks.Add(block);
        await _db.SaveChangesAsync();
        return new TimeBlockDto { Id = block.Id, Start = block.Start, End = block.End, Reason = block.Reason };
    }

    public async Task DeleteTimeBlockAsync(CurrentUser current, int blockId)
    {
        var block = await _db.TimeBlocks.FindAsync(blockId) ?? throw AppException.NotFound();
        await GetVetWithAccessCheckAsync(current, block.VetId);
        _db.TimeBlocks.Remove(block);
        await _db.SaveChangesAsync();
    }

    // טוען וטרינר ובודק הרשאת ניהול: מנהל יכול לנהל כל וטרינר, וטרינר יכול לנהל רק את עצמו
    private async Task<Vet> GetVetWithAccessCheckAsync(CurrentUser current, int vetId)
    {
        var vet = await _db.Vets.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == vetId)
                  ?? throw AppException.NotFound("הווטרינר לא נמצא");

        bool isSelf = current.IsVet && vet.UserId == current.Id;
        if (!current.IsAdmin && !isSelf)
            throw AppException.Forbidden();

        return vet;
    }

    private static VetDto ToDto(Vet v) => new()
    {
        Id = v.Id,
        UserId = v.UserId,
        FullName = v.User.FullName,
        Email = v.User.Email ?? "",
        Phone = v.User.PhoneNumber,
        Specialty = v.Specialty,
        LicenseNumber = v.LicenseNumber,
        IsActive = v.User.IsActive
    };
}
