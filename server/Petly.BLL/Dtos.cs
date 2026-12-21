using System.ComponentModel.DataAnnotations;

namespace Petly.BLL;

// DTO = Data Transfer Object: האובייקטים שעוברים בין הלקוח לשרת.
// לא שולחים ללקוח את הישויות של מסד הנתונים עצמן, כדי לא לחשוף שדות רגישים (כמו סיסמה מוצפנת).
// ה-Attributes (כמו [Required]) הם בדיקות תקינות שהשרת מריץ אוטומטית לפני שהבקשה מגיעה לקוד שלנו.

// ---------- משתמשים והתחברות ----------

public class RegisterRequest   // בקשת הרשמה
{
    [Required(ErrorMessage = "חובה להזין שם מלא")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין אימייל"), EmailAddress(ErrorMessage = "כתובת האימייל אינה תקינה")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין סיסמה"), MinLength(6, ErrorMessage = "הסיסמה חייבת להכיל לפחות 6 תווים")]
    public string Password { get; set; } = "";

    public string? Phone { get; set; }
}

public class LoginRequest   // בקשת התחברות
{
    [Required(ErrorMessage = "חובה להזין אימייל")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין סיסמה")]
    public string Password { get; set; } = "";
}

public class UserDto   // פרטי משתמש שמוחזרים ללקוח
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
}

public class AuthResponse   // תשובה להתחברות מוצלחת: הטוקן + פרטי המשתמש
{
    public string Token { get; set; } = "";
    public UserDto User { get; set; } = new();
}

public class UpdateProfileRequest   // עדכון פרטים אישיים
{
    [Required(ErrorMessage = "חובה להזין שם מלא")]
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Address { get; set; }
}

public class SetActiveRequest   // הפעלה / השבתה של חשבון
{
    public bool IsActive { get; set; }
}

public class ChangeRoleRequest   // שינוי תפקיד של משתמש (מנהל בלבד)
{
    [Required(ErrorMessage = "חובה לבחור תפקיד")]
    public string Role { get; set; } = "";   // "Owner" או "Admin"
}

// ---------- חיות מחמד ----------

public class PetRequest   // הוספה / עדכון של חיית מחמד
{
    [Required(ErrorMessage = "חובה להזין שם")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין סוג חיה")]
    public string Species { get; set; } = "";

    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateTime? BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "המשקל חייב להיות בין 0 ל-500 ק\"ג")]
    public double? WeightKg { get; set; }

    public string? Allergies { get; set; }
    public string? ImageData { get; set; }
}

public class PetDto   // חיית מחמד כפי שהיא מוחזרת ללקוח
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string OwnerName { get; set; } = "";
    public string? OwnerPhone { get; set; }
    public string Name { get; set; } = "";
    public string Species { get; set; } = "";
    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateTime? BirthDate { get; set; }
    public double? WeightKg { get; set; }
    public string? Allergies { get; set; }
    public string? ImageData { get; set; }
}

// ---------- וטרינרים ----------

public class CreateVetRequest   // הוספת וטרינר חדש (יוצר גם חשבון משתמש)
{
    [Required(ErrorMessage = "חובה להזין שם מלא")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין אימייל"), EmailAddress(ErrorMessage = "כתובת האימייל אינה תקינה")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "חובה להזין סיסמה"), MinLength(6, ErrorMessage = "הסיסמה חייבת להכיל לפחות 6 תווים")]
    public string Password { get; set; } = "";

    public string? Phone { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
}

public class UpdateVetRequest   // עדכון פרטי וטרינר
{
    [Required(ErrorMessage = "חובה להזין שם מלא")]
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
}

public class VetDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Specialty { get; set; }
    public string? LicenseNumber { get; set; }
    public bool IsActive { get; set; }
}

public class WorkingHoursDto   // טווח שעות עבודה. השעות עוברות כטקסט בפורמט "HH:mm"
{
    [Range(0, 6, ErrorMessage = "יום בשבוע לא תקין")]
    public int DayOfWeek { get; set; }           // 0 = ראשון ... 6 = שבת
    public string StartTime { get; set; } = "";  // למשל "09:00"
    public string EndTime { get; set; } = "";    // למשל "17:00"
}

public class TimeBlockRequest   // הוספת חסימת זמן
{
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Reason { get; set; }
}

public class TimeBlockDto
{
    public int Id { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Reason { get; set; }
}

// ---------- תורים ----------

public class TreatmentTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int DurationMinutes { get; set; }
}

public class BookAppointmentRequest   // קביעת תור
{
    public int PetId { get; set; }
    public int VetId { get; set; }
    public int TreatmentTypeId { get; set; }
    public DateTime Start { get; set; }
    public string? Notes { get; set; }
}

public class RescheduleRequest   // שינוי מועד של תור קיים
{
    public DateTime Start { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = "";
    public string OwnerName { get; set; } = "";
    public string? OwnerPhone { get; set; }
    public int VetId { get; set; }
    public string VetName { get; set; } = "";
    public int TreatmentTypeId { get; set; }
    public string TreatmentName { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = "";   // Scheduled / Cancelled / Completed
    public string? Notes { get; set; }
}

// ---------- תיק רפואי ----------

public class MedicalRecordRequest   // הוספה / עדכון של ביקור רפואי
{
    public DateTime VisitDate { get; set; }

    [Required(ErrorMessage = "חובה להזין אבחנה")]
    public string Diagnosis { get; set; } = "";
    public string? Notes { get; set; }
}

public class MedicalRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string VetName { get; set; } = "";
    public DateTime VisitDate { get; set; }
    public string Diagnosis { get; set; } = "";
    public string? Notes { get; set; }
}

public class TreatmentRequest   // הוספה / עדכון של טיפול או חיסון
{
    [Required(ErrorMessage = "חובה לבחור חיסון או טיפול")]
    public string Kind { get; set; } = "";   // "Vaccine" או "Treatment"

    [Required(ErrorMessage = "חובה להזין שם")]
    public string Name { get; set; } = "";
    public DateTime DatePerformed { get; set; }
    public DateTime? NextDueDate { get; set; }
    public string? Notes { get; set; }
}

public class TreatmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = "";
    public string OwnerName { get; set; } = "";
    public string VetName { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime DatePerformed { get; set; }
    public DateTime? NextDueDate { get; set; }
    public string? Notes { get; set; }
}

// ---------- צ'אטבוט ----------

public class ChatMessageDto   // הודעה אחת בשיחה
{
    public string Role { get; set; } = "";      // "user" (המשתמש) או "assistant" (הבוט)
    public string Content { get; set; } = "";   // תוכן ההודעה
}

public class ChatRequest   // הלקוח שולח את כל השיחה עד כה, כדי שלבוט יהיה הקשר
{
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class ChatResponse
{
    public string Reply { get; set; } = "";     // תשובת הבוט
    public bool IsEmergency { get; set; }       // האם זוהה מצב חירום (הלקוח יציג התראה בולטת)
}

// ---------- דוחות ----------

public class NameCount   // זוג של שם + כמות, משמש לציור גרפים
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
}

public class DashboardDto   // כל הנתונים של לוח הבקרה של המנהל
{
    public int AppointmentsToday { get; set; }          // מספר התורים היום
    public int RegisteredPets { get; set; }             // מספר חיות המחמד הרשומות
    public int TotalAppointments { get; set; }          // סך כל התורים שנקבעו
    public int CancelledAppointments { get; set; }      // מספר התורים שבוטלו
    public double CancellationRate { get; set; }        // שיעור הביטולים באחוזים
    public int UpcomingTreatments { get; set; }         // חיסונים וטיפולים ב-30 הימים הקרובים
    public List<NameCount> AppointmentsByVet { get; set; } = new();        // תורים לפי וטרינר
    public List<NameCount> TreatmentTypeDistribution { get; set; } = new(); // התפלגות סוגי הטיפולים
}
