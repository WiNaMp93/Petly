using Microsoft.AspNetCore.Identity;

namespace Petly.DAL.Entities;

// משתמש במערכת (בעל חיית מחמד / וטרינר / מנהל).
// יורש מ-IdentityUser של ASP.NET Core Identity, שכבר מכיל אימייל, טלפון וסיסמה מוצפנת (Hash).
// ה-<int> אומר שהמפתח הראשי (Id) הוא מספר שלם.
public class AppUser : IdentityUser<int>
{
    public string FullName { get; set; } = "";        // שם מלא להצגה
    public string? Address { get; set; }              // כתובת (לא חובה)
    public bool IsActive { get; set; } = true;        // חשבון פעיל? מנהל יכול להשבית חשבון במקום למחוק אותו

    public List<Pet> Pets { get; set; } = new();      // חיות המחמד של המשתמש (קשר אחד-לרבים)
}

// שמות התפקידים במערכת - מרוכזים במקום אחד כדי לא לטעות בהקלדה
public static class Roles
{
    public const string Owner = "Owner";   // בעל חיית מחמד
    public const string Vet = "Vet";       // וטרינר
    public const string Admin = "Admin";   // מנהל מערכת
}
