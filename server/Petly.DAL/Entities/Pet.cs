namespace Petly.DAL.Entities;

// חיית מחמד - הפרופיל האישי שלה
public class Pet
{
    public int Id { get; set; }                       // מפתח ראשי
    public int OwnerId { get; set; }                  // מפתח זר: הבעלים של החיה
    public AppUser Owner { get; set; } = null!;       // אובייקט הבעלים (EF ממלא אותו כשמבקשים Include)

    public string Name { get; set; } = "";            // שם החיה
    public string Species { get; set; } = "";         // סוג החיה (כלב, חתול...)
    public string? Breed { get; set; }                // גזע
    public string? Gender { get; set; }               // מין (זכר / נקבה)
    public DateTime? BirthDate { get; set; }          // תאריך לידה
    public double? WeightKg { get; set; }             // משקל בק"ג
    public string? Allergies { get; set; }            // אלרגיות ורגישויות
    public string? ImageData { get; set; }            // תמונה - נשמרת כטקסט בפורמט data URL (base64)

    public List<MedicalRecord> MedicalRecords { get; set; } = new();  // ביקורים רפואיים
    public List<Treatment> Treatments { get; set; } = new();          // טיפולים וחיסונים
    public List<Appointment> Appointments { get; set; } = new();      // תורים
}
