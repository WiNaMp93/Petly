using Petly.DAL.Entities;

namespace Petly.BLL;

// המשתמש שמבצע את הבקשה הנוכחית (מזהה + תפקיד).
// ה-Controller בונה אותו מתוך ה-JWT ומעביר אותו לשירותים, וכך השירותים יכולים לבדוק הרשאות.
public record CurrentUser(int Id, string Role)
{
    public bool IsOwner => Role == Roles.Owner;   // בעל חיית מחמד?
    public bool IsVet => Role == Roles.Vet;       // וטרינר?
    public bool IsAdmin => Role == Roles.Admin;   // מנהל?
}

// שגיאה עסקית "צפויה" (למשל: התור תפוס, אין הרשאה, לא נמצא).
// השירותים זורקים אותה, וה-Middleware בשכבת ה-API הופך אותה לתשובת HTTP עם קוד והודעה מתאימים.
public class AppException : Exception
{
    public int StatusCode { get; }   // קוד ה-HTTP שיוחזר ללקוח

    public AppException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    // פונקציות עזר ליצירת השגיאות הנפוצות
    public static AppException BadRequest(string msg) => new(400, msg);   // קלט לא תקין
    public static AppException Forbidden(string msg = "אין לך הרשאה לבצע פעולה זו") => new(403, msg);
    public static AppException NotFound(string msg = "הפריט המבוקש לא נמצא") => new(404, msg);
    public static AppException Conflict(string msg) => new(409, msg);     // התנגשות (למשל תור תפוס)
}
