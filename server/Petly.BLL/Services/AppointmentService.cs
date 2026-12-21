using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול תורים - כולל האלגוריתם לבדיקת זמינות ומניעת תורים חופפים (סעיף 8 בהצעת הפרויקט)
public class AppointmentService
{
    // כל כמה דקות מציעים שעת התחלה אפשרית (09:00, 09:15, 09:30 ...)
    public const int SlotStepMinutes = 15;

    // "מנעול" שמבטיח שרק בקשה אחת בכל רגע בודקת זמינות ושומרת תור.
    // בלי זה, שני משתמשים שלוחצים באותה שנייה על אותה שעה עלולים שניהם לעבור את הבדיקה.
    // static = מנעול אחד משותף לכל הבקשות בשרת.
    private static readonly SemaphoreSlim BookingLock = new(1, 1);

    private readonly PetlyDbContext _db;
    private readonly PetService _pets;

    public AppointmentService(PetlyDbContext db, PetService pets)
    {
        _db = db;
        _pets = pets;
    }

    // רשימת סוגי הטיפולים שאפשר לקבוע אליהם תור
    public async Task<List<TreatmentTypeDto>> GetTreatmentTypesAsync()
    {
        var types = await _db.TreatmentTypes.OrderBy(t => t.Name).ToListAsync();
        return types.Select(t => new TreatmentTypeDto { Id = t.Id, Name = t.Name, DurationMinutes = t.DurationMinutes }).ToList();
    }

    // ===================== אלגוריתם הזמינות =====================

    // לב האלגוריתם: מחשב את שעות ההתחלה הפנויות ביום מסוים.
    // זו פונקציה "טהורה" (static, בלי גישה למסד הנתונים) - מקבלת נתונים ומחזירה תוצאה,
    // ולכן קל לבדוק אותה בבדיקות יחידה.
    //   date            - התאריך המבוקש
    //   durationMinutes - משך הטיפול בדקות
    //   workRanges      - טווחי שעות העבודה של הווטרינר באותו יום
    //   busy            - זמנים תפוסים: תורים קיימים + הפסקות וחסימות
    //   now             - הזמן הנוכחי (כדי לא להציע שעות שכבר עברו)
    public static List<DateTime> CalculateFreeSlots(
        DateTime date,
        int durationMinutes,
        IEnumerable<(TimeSpan Start, TimeSpan End)> workRanges,
        IEnumerable<(DateTime Start, DateTime End)> busy,
        DateTime now)
    {
        var freeSlots = new List<DateTime>();
        var busyList = busy.ToList();

        // עוברים על כל טווח עבודה (למשל בוקר ואחר הצהריים)
        foreach (var range in workRanges.OrderBy(r => r.Start))
        {
            var slotStart = date.Date + range.Start;   // שעת ההתחלה הראשונה האפשרית
            var rangeEnd = date.Date + range.End;      // סוף טווח העבודה

            // מתקדמים בקפיצות של 15 דקות, כל עוד טיפול שלם נכנס לפני סוף הטווח
            while (slotStart.AddMinutes(durationMinutes) <= rangeEnd)
            {
                var slotEnd = slotStart.AddMinutes(durationMinutes);

                // שני טווחי זמן חופפים אם כל אחד מהם מתחיל לפני שהשני נגמר
                bool overlaps = busyList.Any(b => slotStart < b.End && b.Start < slotEnd);

                if (!overlaps && slotStart > now)   // פנוי, וגם עוד לא עבר
                    freeSlots.Add(slotStart);

                slotStart = slotStart.AddMinutes(SlotStepMinutes);
            }
        }

        return freeSlots;
    }

    // שולף ממסד הנתונים את כל מה שהאלגוריתם צריך, ומפעיל אותו.
    // ignoreAppointmentId משמש בשינוי מועד: התור שמזיזים לא נחשב "תפוס" מול עצמו.
    private async Task<List<DateTime>> GetFreeSlotsAsync(int vetId, DateTime date, int durationMinutes, int? ignoreAppointmentId = null)
    {
        var dayStart = date.Date;            // תחילת היום (00:00)
        var dayEnd = dayStart.AddDays(1);    // תחילת היום הבא

        // שלב 3 באלגוריתם: שעות העבודה של הווטרינר ביום הזה בשבוע
        var hours = await _db.WorkingHours
            .Where(w => w.VetId == vetId && w.DayOfWeek == date.DayOfWeek)
            .ToListAsync();

        // שלב 5: התורים הקיימים באותו תאריך (תור שבוטל לא תופס מקום)
        var appointments = await _db.Appointments
            .Where(a => a.VetId == vetId && a.Status != AppointmentStatus.Cancelled
                        && a.Id != ignoreAppointmentId
                        && a.Start < dayEnd && a.End > dayStart)
            .ToListAsync();

        // שלב 5: ההפסקות והחסימות באותו תאריך
        var blocks = await _db.TimeBlocks
            .Where(b => b.VetId == vetId && b.Start < dayEnd && b.End > dayStart)
            .ToListAsync();

        // מאחדים תורים וחסימות לרשימה אחת של "זמנים תפוסים"
        var busy = appointments.Select(a => (a.Start, a.End))
            .Concat(blocks.Select(b => (b.Start, b.End)));

        // שלב 6: חישוב חלונות הזמן הפנויים
        return CalculateFreeSlots(date, durationMinutes, hours.Select(h => (h.StartTime, h.EndTime)), busy, DateTime.Now);
    }

    // השעות הפנויות להצגה למשתמש (שלבים 1-7 באלגוריתם)
    public async Task<List<DateTime>> GetAvailableSlotsAsync(int vetId, DateTime date, int treatmentTypeId)
    {
        var type = await _db.TreatmentTypes.FindAsync(treatmentTypeId)
                   ?? throw AppException.NotFound("סוג הטיפול לא נמצא");   // שלב 4: משך הטיפול

        bool vetActive = await _db.Vets.AnyAsync(v => v.Id == vetId && v.User.IsActive);
        if (!vetActive)
            throw AppException.NotFound("הווטרינר לא נמצא או אינו פעיל");

        return await GetFreeSlotsAsync(vetId, date, type.DurationMinutes);
    }

    // ===================== קביעה, שינוי וביטול =====================

    // קביעת תור (שלבים 8-10 באלגוריתם: בדיקה נוספת בשרת ואז שמירה)
    public async Task<AppointmentDto> BookAsync(CurrentUser current, BookAppointmentRequest req)
    {
        await _pets.GetPetWithAccessCheckAsync(current, req.PetId);   // מותר לקבוע תור רק לחיה שלך

        var type = await _db.TreatmentTypes.FindAsync(req.TreatmentTypeId)
                   ?? throw AppException.NotFound("סוג הטיפול לא נמצא");

        bool vetActive = await _db.Vets.AnyAsync(v => v.Id == req.VetId && v.User.IsActive);
        if (!vetActive)
            throw AppException.NotFound("הווטרינר לא נמצא או אינו פעיל");

        await BookingLock.WaitAsync();   // נועלים: מכאן ועד השחרור רק בקשה אחת רצה
        try
        {
            // שלב 8: בודקים שוב את הזמינות ברגע השמירה. ייתכן שמישהו אחר תפס את השעה
            // בזמן שהמשתמש הסתכל על רשימת השעות הפנויות.
            var freeSlots = await GetFreeSlotsAsync(req.VetId, req.Start, type.DurationMinutes);
            if (!freeSlots.Contains(req.Start))
                throw AppException.Conflict("השעה שנבחרה כבר אינה פנויה. יש לבחור שעה אחרת");   // שלב 10

            var appointment = new Appointment
            {
                PetId = req.PetId,
                VetId = req.VetId,
                TreatmentTypeId = type.Id,
                Start = req.Start,
                End = req.Start.AddMinutes(type.DurationMinutes),   // שעת הסיום מחושבת לפי משך הטיפול
                Status = AppointmentStatus.Scheduled,
                Notes = req.Notes
            };
            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();   // שלב 9: שמירה במסד הנתונים

            return await GetDtoAsync(appointment.Id);
        }
        finally
        {
            BookingLock.Release();   // משחררים את המנעול תמיד, גם אם הייתה שגיאה
        }
    }

    // שינוי מועד של תור קיים (אותו וטרינר, אותו סוג טיפול)
    public async Task<AppointmentDto> RescheduleAsync(CurrentUser current, int appointmentId, DateTime newStart)
    {
        var appointment = await GetWithAccessCheckAsync(current, appointmentId);
        if (appointment.Status != AppointmentStatus.Scheduled)
            throw AppException.BadRequest("אפשר לשנות רק תור פעיל");

        int duration = appointment.TreatmentType.DurationMinutes;

        await BookingLock.WaitAsync();
        try
        {
            // אותה בדיקת זמינות, אבל מתעלמים מהתור עצמו כדי שלא יחסום את עצמו
            var freeSlots = await GetFreeSlotsAsync(appointment.VetId, newStart, duration, appointment.Id);
            if (!freeSlots.Contains(newStart))
                throw AppException.Conflict("השעה שנבחרה אינה פנויה. יש לבחור שעה אחרת");

            appointment.Start = newStart;
            appointment.End = newStart.AddMinutes(duration);
            await _db.SaveChangesAsync();   // השעה הישנה משתחררת ביומן אוטומטית
            return ToDto(appointment);
        }
        finally
        {
            BookingLock.Release();
        }
    }

    // ביטול תור. התור לא נמחק אלא מסומן כ"בוטל" - כך נשמרת היסטוריה והשעה מתפנה ביומן.
    public async Task CancelAsync(CurrentUser current, int appointmentId)
    {
        var appointment = await GetWithAccessCheckAsync(current, appointmentId);
        if (appointment.Status != AppointmentStatus.Scheduled)
            throw AppException.BadRequest("אפשר לבטל רק תור פעיל");

        appointment.Status = AppointmentStatus.Cancelled;
        await _db.SaveChangesAsync();
    }

    // סימון תור כ"התקיים" (וטרינר או מנהל)
    public async Task CompleteAsync(CurrentUser current, int appointmentId)
    {
        if (current.IsOwner)
            throw AppException.Forbidden();

        var appointment = await GetWithAccessCheckAsync(current, appointmentId);
        if (appointment.Status != AppointmentStatus.Scheduled)
            throw AppException.BadRequest("אפשר לסמן רק תור פעיל");

        appointment.Status = AppointmentStatus.Completed;
        await _db.SaveChangesAsync();
    }

    // ===================== צפייה בתורים =====================

    // רשימת תורים לפי תפקיד: בעלים - התורים של החיות שלו; וטרינר - היומן שלו; מנהל - כל התורים.
    // אפשר לסנן לפי תאריך, לפי סטטוס ולפי וטרינר.
    public async Task<List<AppointmentDto>> GetAppointmentsAsync(CurrentUser current, DateTime? date, string? status, int? vetId)
    {
        var query = WithDetails();

        if (current.IsOwner)
            query = query.Where(a => a.Pet.OwnerId == current.Id);
        else if (current.IsVet)
            query = query.Where(a => a.Vet.UserId == current.Id);
        else if (vetId != null)                                   // מנהל שמסנן לפי וטרינר
            query = query.Where(a => a.VetId == vetId);

        if (date != null)                                         // סינון ליום אחד
        {
            var dayStart = date.Value.Date;
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(a => a.Start >= dayStart && a.Start < dayEnd);
        }

        // המרת הטקסט (למשל "Cancelled") לערך של ה-enum
        if (Enum.TryParse<AppointmentStatus>(status, out var parsedStatus))
            query = query.Where(a => a.Status == parsedStatus);

        var list = await query.OrderBy(a => a.Start).ToListAsync();
        return list.Select(ToDto).ToList();
    }

    // ===================== פונקציות עזר =====================

    // שאילתת בסיס שטוענת יחד עם התור את כל הפרטים שצריך להצגה (חיה, בעלים, וטרינר, סוג טיפול)
    private IQueryable<Appointment> WithDetails() => _db.Appointments
        .Include(a => a.Pet).ThenInclude(p => p.Owner)
        .Include(a => a.Vet).ThenInclude(v => v.User)
        .Include(a => a.TreatmentType);

    private async Task<AppointmentDto> GetDtoAsync(int id) => ToDto(await WithDetails().FirstAsync(a => a.Id == id));

    // טוען תור ובודק הרשאה: בעלים - רק תורים של החיות שלו; וטרינר - רק תורים אצלו; מנהל - הכול
    private async Task<Appointment> GetWithAccessCheckAsync(CurrentUser current, int appointmentId)
    {
        var appointment = await WithDetails().FirstOrDefaultAsync(a => a.Id == appointmentId)
                          ?? throw AppException.NotFound("התור לא נמצא");

        if (current.IsOwner && appointment.Pet.OwnerId != current.Id)
            throw AppException.Forbidden();
        if (current.IsVet && appointment.Vet.UserId != current.Id)
            throw AppException.Forbidden();

        return appointment;
    }

    private static AppointmentDto ToDto(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet.Name,
        OwnerName = a.Pet.Owner.FullName,
        OwnerPhone = a.Pet.Owner.PhoneNumber,
        VetId = a.VetId,
        VetName = a.Vet.User.FullName,
        TreatmentTypeId = a.TreatmentTypeId,
        TreatmentName = a.TreatmentType.Name,
        Start = a.Start,
        End = a.End,
        Status = a.Status.ToString(),
        Notes = a.Notes
    };
}
