using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL;

namespace Petly.Api.Controllers;

// מחלקת בסיס לכל ה-Controllers.
// ה-Controllers הם שכבה "דקה": מקבלים בקשת HTTP, קוראים לשירות המתאים ב-BLL ומחזירים את התוצאה.
// כל הלוגיקה ובדיקות ההרשאה נמצאות בשירותים.
[ApiController]   // מפעיל בדיקת תקינות אוטומטית לבקשות והמרה אוטומטית מ-JSON
[Authorize]       // ברירת מחדל: כל הפעולות דורשות משתמש מחובר (טוקן JWT תקין)
public abstract class BaseApiController : ControllerBase
{
    // המשתמש המחובר, נבנה מתוך ה-Claims שבטוקן
    protected CurrentUser Current => new(
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),   // מזהה המשתמש
        User.FindFirstValue(ClaimTypes.Role)!);                       // התפקיד שלו
}
