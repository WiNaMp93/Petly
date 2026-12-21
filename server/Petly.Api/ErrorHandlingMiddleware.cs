using Petly.BLL;

namespace Petly.Api;

// Middleware = קוד שרץ "מסביב" לכל בקשה שמגיעה לשרת.
// כאן הוא תופס שגיאות שנזרקו במהלך הטיפול בבקשה והופך אותן לתשובת JSON מסודרת: { "message": "..." }.
// כך הלקוח תמיד מקבל הודעת שגיאה באותו מבנה, ואין צורך ב-try/catch בכל Controller.
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;                       // השלב הבא בטיפול בבקשה
    private readonly ILogger<ErrorHandlingMiddleware> _logger;    // כתיבה ליומן השרת

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);   // ממשיכים לטפל בבקשה כרגיל (עד ה-Controller)
        }
        catch (AppException ex)
        {
            // שגיאה עסקית צפויה (תור תפוס, אין הרשאה...) - מחזירים את הקוד וההודעה שהשירות קבע
            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            // שגיאה לא צפויה (באג, מסד נתונים לא זמין) - רושמים ביומן, ולא חושפים פרטים טכניים ללקוח
            _logger.LogError(ex, "שגיאה לא צפויה");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { message = "אירעה שגיאה בשרת. נסו שוב מאוחר יותר" });
        }
    }
}
