using Microsoft.EntityFrameworkCore;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.Tests;

// בדיקות יחידה לשירותים, מול מסד נתונים בזיכרון (כל בדיקה מקבלת מסד נתונים נקי משלה)
public class ServiceTests
{
    private readonly PetlyDbContext _db;
    private readonly PetService _pets;
    private readonly AppointmentService _appointments;
    private readonly MedicalService _medical;

    // שלושת המשתמשים שמשתתפים בבדיקות
    private readonly CurrentUser _owner = new(1, Roles.Owner);        // הבעלים של החיה
    private readonly CurrentUser _otherOwner = new(2, Roles.Owner);   // משתמש רגיל אחר
    private readonly CurrentUser _vetUser = new(3, Roles.Vet);        // הווטרינר

    private readonly DateTime _nextMonday;   // יום שני עתידי, שבו הווטרינר עובד 09:00-13:00

    // הבנאי רץ לפני כל בדיקה ומכין נתונים התחלתיים
    public ServiceTests()
    {
        var options = new DbContextOptionsBuilder<PetlyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())   // שם ייחודי = מסד נתונים נפרד לכל בדיקה
            .Options;
        _db = new PetlyDbContext(options);

        _db.Users.AddRange(
            new AppUser { Id = 1, FullName = "בעלים", Email = "owner@test.com" },
            new AppUser { Id = 2, FullName = "משתמש אחר", Email = "other@test.com" },
            new AppUser { Id = 3, FullName = "וטרינר", Email = "vet@test.com" });
        _db.Pets.Add(new Pet { Id = 1, OwnerId = 1, Name = "רקס", Species = "כלב" });
        _db.Vets.Add(new Vet { Id = 1, UserId = 3 });
        _db.WorkingHours.Add(new WorkingHours { VetId = 1, DayOfWeek = DayOfWeek.Monday, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(13) });
        _db.TreatmentTypes.Add(new TreatmentType { Id = 1, Name = "בדיקה כללית", DurationMinutes = 30 });
        _db.SaveChanges();

        _pets = new PetService(_db);
        _appointments = new AppointmentService(_db, _pets);
        _medical = new MedicalService(_db, _pets);

        // מחשבים את יום שני הבא (תמיד בעתיד)
        _nextMonday = DateTime.Today.AddDays(1);
        while (_nextMonday.DayOfWeek != DayOfWeek.Monday)
            _nextMonday = _nextMonday.AddDays(1);
    }

    // בקשה לקביעת תור ביום שני הבא בשעה הנתונה
    private BookAppointmentRequest Request(int hour, int minute = 0) => new()
    {
        PetId = 1, VetId = 1, TreatmentTypeId = 1, Start = _nextMonday.AddHours(hour).AddMinutes(minute)
    };

    // ----- מודול תורים -----

    [Fact]   // תור תקין נשמר, ושעת הסיום מחושבת לפי משך הטיפול
    public async Task Book_FreeSlot_Succeeds()
    {
        var result = await _appointments.BookAsync(_owner, Request(9));

        Assert.Equal("Scheduled", result.Status);
        Assert.Equal(result.Start.AddMinutes(30), result.End);
    }

    [Fact]   // מניעת חפיפות: אי אפשר לקבוע שני תורים לאותו וטרינר באותה שעה
    public async Task Book_SameSlotTwice_ThrowsConflict()
    {
        await _appointments.BookAsync(_owner, Request(9));

        var ex = await Assert.ThrowsAsync<AppException>(() => _appointments.BookAsync(_owner, Request(9)));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]   // גם חפיפה חלקית נחסמת (09:15 מתנגש בתור של 09:00-09:30)
    public async Task Book_PartialOverlap_ThrowsConflict()
    {
        await _appointments.BookAsync(_owner, Request(9));

        var ex = await Assert.ThrowsAsync<AppException>(() => _appointments.BookAsync(_owner, Request(9, 15)));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]   // אי אפשר לקבוע תור מחוץ לשעות העבודה
    public async Task Book_OutsideWorkingHours_ThrowsConflict()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _appointments.BookAsync(_owner, Request(15)));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]   // ביטול תור משנה את הסטטוס ומשחרר את השעה ביומן
    public async Task Cancel_FreesTheSlot()
    {
        var first = await _appointments.BookAsync(_owner, Request(9));
        await _appointments.CancelAsync(_owner, first.Id);

        var cancelled = await _db.Appointments.FindAsync(first.Id);
        Assert.Equal(AppointmentStatus.Cancelled, cancelled!.Status);

        var second = await _appointments.BookAsync(_owner, Request(9));   // עכשיו השעה שוב פנויה
        Assert.Equal("Scheduled", second.Status);
    }

    [Fact]   // שינוי מועד מעביר את התור, והשעה הישנה מתפנה
    public async Task Reschedule_MovesAppointment()
    {
        var booked = await _appointments.BookAsync(_owner, Request(9));

        var moved = await _appointments.RescheduleAsync(_owner, booked.Id, _nextMonday.AddHours(11));

        Assert.Equal(_nextMonday.AddHours(11), moved.Start);
        var slots = await _appointments.GetAvailableSlotsAsync(1, _nextMonday, 1);
        Assert.Contains(_nextMonday.AddHours(9), slots);
    }

    // ----- הרשאות -----

    [Fact]   // משתמש רגיל לא יכול לגשת לחיה של משתמש אחר
    public async Task Owner_CannotAccessOtherOwnersPet()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _pets.GetPetAsync(_otherOwner, 1));
        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]   // משתמש רגיל לא יכול לקבוע תור לחיה של משתמש אחר
    public async Task Owner_CannotBookForOtherOwnersPet()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _appointments.BookAsync(_otherOwner, Request(9)));
        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]   // משתמש רגיל לא יכול לבטל תור של משתמש אחר
    public async Task Owner_CannotCancelOtherOwnersAppointment()
    {
        var booked = await _appointments.BookAsync(_owner, Request(9));

        var ex = await Assert.ThrowsAsync<AppException>(() => _appointments.CancelAsync(_otherOwner, booked.Id));
        Assert.Equal(403, ex.StatusCode);
    }

    // ----- מודול חיות מחמד -----

    [Fact]   // חיה חדשה מקושרת אוטומטית למשתמש שהוסיף אותה
    public async Task AddPet_IsLinkedToOwner()
    {
        var pet = await _pets.AddPetAsync(_otherOwner, new PetRequest { Name = "מיצי", Species = "חתול" });

        Assert.Equal(_otherOwner.Id, pet.OwnerId);
        Assert.Single(await _pets.GetPetsAsync(_otherOwner, null));   // הוא רואה רק את החיה שלו
    }

    [Fact]   // בדיקת תקינות: תאריך לידה עתידי נדחה
    public async Task AddPet_FutureBirthDate_ThrowsBadRequest()
    {
        var request = new PetRequest { Name = "מיצי", Species = "חתול", BirthDate = DateTime.Today.AddDays(5) };

        var ex = await Assert.ThrowsAsync<AppException>(() => _pets.AddPetAsync(_owner, request));
        Assert.Equal(400, ex.StatusCode);
    }

    // ----- מודול תיק רפואי וחיסונים -----

    [Fact]   // וטרינר שומר רשומה, והבעלים רואה אותה בהיסטוריה
    public async Task Vet_AddsRecord_OwnerSeesHistory()
    {
        await _medical.AddRecordAsync(_vetUser, 1, new MedicalRecordRequest { VisitDate = DateTime.Today, Diagnosis = "בריא" });

        var history = await _medical.GetRecordsAsync(_owner, 1);
        Assert.Single(history);
        Assert.Equal("בריא", history[0].Diagnosis);
    }

    [Fact]   // בעל חיה לא יכול לכתוב בתיק הרפואי
    public async Task Owner_CannotAddMedicalRecord()
    {
        var request = new MedicalRecordRequest { VisitDate = DateTime.Today, Diagnosis = "בדיקה" };

        var ex = await Assert.ThrowsAsync<AppException>(() => _medical.AddRecordAsync(_owner, 1, request));
        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]   // חיסון שהמועד הבא שלו קרוב מופיע ברשימת "חיסונים קרובים"; חיסון רחוק לא
    public async Task UpcomingTreatments_ReturnsOnlyNearDueDates()
    {
        await _medical.AddTreatmentAsync(_vetUser, 1, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today.AddYears(-1), NextDueDate = DateTime.Today.AddDays(10) });
        await _medical.AddTreatmentAsync(_vetUser, 1, new TreatmentRequest
            { Kind = "Vaccine", Name = "משושה", DatePerformed = DateTime.Today, NextDueDate = DateTime.Today.AddDays(200) });

        var upcoming = await _medical.GetUpcomingAsync(_owner);

        Assert.Single(upcoming);
        Assert.Equal("כלבת", upcoming[0].Name);
    }

    [Fact]   // עדכון תאריך של חיסון: המועד הבא החדש נשמר ומופיע ברשימת "חיסונים קרובים"
    public async Task UpdateTreatment_ChangesNextDueDate()
    {
        var created = await _medical.AddTreatmentAsync(_vetUser, 1, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today, NextDueDate = DateTime.Today.AddDays(365) });
        Assert.Empty(await _medical.GetUpcomingAsync(_owner));   // בעוד שנה - עדיין לא "קרוב"

        await _medical.UpdateTreatmentAsync(_vetUser, created.Id, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today.AddDays(-350), NextDueDate = DateTime.Today.AddDays(15) });

        var upcoming = await _medical.GetUpcomingAsync(_owner);
        Assert.Equal(DateTime.Today.AddDays(15), upcoming.Single().NextDueDate);
    }

    [Fact]   // בעל חיה לא יכול לעדכן חיסון, ומועד הבא שלפני תאריך הביצוע נדחה
    public async Task UpdateTreatment_InvalidCases()
    {
        var created = await _medical.AddTreatmentAsync(_vetUser, 1, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today });

        var byOwner = await Assert.ThrowsAsync<AppException>(() => _medical.UpdateTreatmentAsync(_owner, created.Id, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today }));
        Assert.Equal(403, byOwner.StatusCode);

        var badDate = await Assert.ThrowsAsync<AppException>(() => _medical.UpdateTreatmentAsync(_vetUser, created.Id, new TreatmentRequest
            { Kind = "Vaccine", Name = "כלבת", DatePerformed = DateTime.Today, NextDueDate = DateTime.Today.AddDays(-1) }));
        Assert.Equal(400, badDate.StatusCode);
    }

    [Theory]   // חישוב "מועד מתקרב": בתוך 30 יום = כן; רחוק יותר, בעבר או בלי מועד = לא
    [InlineData(0, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    [InlineData(-1, false)]
    public void IsDueSoon_ChecksThirtyDayWindow(int daysFromToday, bool expected)
    {
        var today = new DateTime(2030, 1, 1);

        Assert.Equal(expected, MedicalService.IsDueSoon(today.AddDays(daysFromToday), today));
        Assert.False(MedicalService.IsDueSoon(null, today));
    }

    // ----- מודול דוחות -----

    [Fact]   // חישוב שיעור הביטולים, כולל המקרה של אפס תורים (בלי חלוקה באפס)
    public void CancellationRate_IsCalculatedCorrectly()
    {
        Assert.Equal(25.0, ReportService.CalculateRate(1, 4));
        Assert.Equal(33.3, ReportService.CalculateRate(1, 3));
        Assert.Equal(0, ReportService.CalculateRate(0, 0));
    }

    [Fact]   // לוח הבקרה סופר נכון תורים, ביטולים וחיות
    public async Task Dashboard_CountsAppointments()
    {
        var first = await _appointments.BookAsync(_owner, Request(9));
        await _appointments.BookAsync(_owner, Request(10));
        await _appointments.CancelAsync(_owner, first.Id);

        var dashboard = await new ReportService(_db).GetDashboardAsync();

        Assert.Equal(2, dashboard.TotalAppointments);
        Assert.Equal(1, dashboard.CancelledAppointments);
        Assert.Equal(50.0, dashboard.CancellationRate);
        Assert.Equal(1, dashboard.RegisteredPets);
        Assert.Equal(1, dashboard.AppointmentsByVet.Single().Count);   // התור המבוטל לא נספר לווטרינר
    }
}
