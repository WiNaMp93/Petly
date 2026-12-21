using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול דוחות וסטטיסטיקות - הנתונים של לוח הבקרה (Dashboard) של מנהל המרפאה
public class ReportService
{
    private readonly PetlyDbContext _db;

    public ReportService(PetlyDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardDto> GetDashboardAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var in30Days = today.AddDays(MedicalService.UpcomingDays);

        int total = await _db.Appointments.CountAsync();                                                      // כל התורים שנקבעו אי פעם
        int cancelled = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Cancelled);      // כמה מהם בוטלו

        // תורים לפי וטרינר (בלי מבוטלים): מקבצים לפי שם הווטרינר וסופרים
        var byVet = await _db.Appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => a.Vet.User.FullName)
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .ToListAsync();

        // התפלגות סוגי הטיפולים: אילו טיפולים הכי נפוצים
        var byType = await _db.Appointments
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .GroupBy(a => a.TreatmentType.Name)
            .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
            .ToListAsync();

        return new DashboardDto
        {
            // התורים של היום (בלי מבוטלים)
            AppointmentsToday = await _db.Appointments.CountAsync(a =>
                a.Start >= today && a.Start < tomorrow && a.Status != AppointmentStatus.Cancelled),
            RegisteredPets = await _db.Pets.CountAsync(),
            TotalAppointments = total,
            CancelledAppointments = cancelled,
            CancellationRate = CalculateRate(cancelled, total),
            UpcomingTreatments = await _db.Treatments.CountAsync(t => t.NextDueDate >= today && t.NextDueDate <= in30Days),
            AppointmentsByVet = byVet.OrderByDescending(x => x.Count).ToList(),
            TreatmentTypeDistribution = byType.OrderByDescending(x => x.Count).ToList()
        };
    }

    // חישוב אחוז (חלק מתוך שלם), מעוגל לספרה אחת אחרי הנקודה. נזהרים מחלוקה באפס.
    public static double CalculateRate(int part, int total)
    {
        return total == 0 ? 0 : Math.Round(100.0 * part / total, 1);
    }
}
