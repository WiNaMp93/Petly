namespace Petly.DAL.Entities;

// פרופיל מקצועי של וטרינר. פרטי ההתחברות שלו נמצאים ב-AppUser המקושר.
public class Vet
{
    public int Id { get; set; }                       // מפתח ראשי
    public int UserId { get; set; }                   // מפתח זר: חשבון המשתמש של הווטרינר
    public AppUser User { get; set; } = null!;        // חשבון המשתמש

    public string? Specialty { get; set; }            // תחום התמחות
    public string? LicenseNumber { get; set; }        // מספר רישיון

    public List<WorkingHours> WorkingHours { get; set; } = new();  // ימי ושעות העבודה
    public List<TimeBlock> TimeBlocks { get; set; } = new();       // הפסקות וחסימות זמן
}

// טווח שעות עבודה של וטרינר ביום מסוים בשבוע.
// אפשר להגדיר כמה טווחים לאותו יום (למשל 09:00-13:00 וגם 16:00-19:00).
public class WorkingHours
{
    public int Id { get; set; }
    public int VetId { get; set; }                    // לאיזה וטרינר זה שייך
    public DayOfWeek DayOfWeek { get; set; }          // יום בשבוע (0 = ראשון ... 6 = שבת)
    public TimeSpan StartTime { get; set; }           // שעת התחלה
    public TimeSpan EndTime { get; set; }             // שעת סיום
}

// חסימת זמן בתאריך מסוים: הפסקה, חופשה, ישיבה וכו'. בזמן הזה אי אפשר לקבוע תורים.
public class TimeBlock
{
    public int Id { get; set; }
    public int VetId { get; set; }                    // לאיזה וטרינר זה שייך
    public DateTime Start { get; set; }               // תחילת החסימה
    public DateTime End { get; set; }                 // סוף החסימה
    public string? Reason { get; set; }               // סיבה (לא חובה)
}
