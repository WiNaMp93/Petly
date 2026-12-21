using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול משתמשים - חלק א': הרשמה, התחברות ויצירת טוקן JWT
public class AuthService
{
    private readonly UserManager<AppUser> _users;   // רכיב של Identity שמנהל משתמשים וסיסמאות (כולל Hash)
    private readonly IConfiguration _config;        // גישה להגדרות מ-appsettings.json

    public AuthService(UserManager<AppUser> users, IConfiguration config)
    {
        _users = users;
        _config = config;
    }

    // הרשמת משתמש חדש. כל מי שנרשם דרך האתר מקבל את התפקיד "בעל חיית מחמד".
    public async Task<AuthResponse> RegisterAsync(RegisterRequest req)
    {
        // מונעים הרשמה כפולה עם אותה כתובת אימייל
        if (await _users.FindByEmailAsync(req.Email) != null)
            throw AppException.Conflict("כתובת האימייל כבר רשומה במערכת");

        var user = new AppUser
        {
            UserName = req.Email,        // שם המשתמש הוא האימייל
            Email = req.Email,
            FullName = req.FullName,
            PhoneNumber = req.Phone
        };

        // CreateAsync שומר את המשתמש ומצפין את הסיסמה (Hash) - הסיסמה עצמה לעולם לא נשמרת
        var result = await _users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            throw AppException.BadRequest("ההרשמה נכשלה: " + string.Join(", ", result.Errors.Select(e => e.Description)));

        await _users.AddToRoleAsync(user, Roles.Owner);   // משייכים את התפקיד
        return await BuildResponseAsync(user);            // מחזירים טוקן כדי שהמשתמש יהיה מחובר מיד
    }

    // התחברות: בדיקת אימייל וסיסמה
    public async Task<AuthResponse> LoginAsync(LoginRequest req)
    {
        var user = await _users.FindByEmailAsync(req.Email);

        // אותה הודעה גם לאימייל שגוי וגם לסיסמה שגויה, כדי לא לחשוף אילו אימיילים רשומים במערכת
        if (user == null || !await _users.CheckPasswordAsync(user, req.Password))
            throw new AppException(401, "אימייל או סיסמה שגויים");

        if (!user.IsActive)   // חשבון שהמנהל השבית לא יכול להתחבר
            throw AppException.Forbidden("החשבון הושבת. יש לפנות למרפאה");

        return await BuildResponseAsync(user);
    }

    // בונה את התשובה ללקוח: טוקן + פרטי המשתמש
    private async Task<AuthResponse> BuildResponseAsync(AppUser user)
    {
        var role = (await _users.GetRolesAsync(user)).First();   // לכל משתמש יש תפקיד אחד
        return new AuthResponse
        {
            Token = CreateToken(user, role),
            User = UserService.ToDto(user, role)
        };
    }

    // יצירת JWT - "תעודת זהות" דיגיטלית חתומה שהלקוח מצרף לכל בקשה
    private string CreateToken(AppUser user, string role)
    {
        // Claims = הפרטים שנשמרים בתוך הטוקן
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),   // מזהה המשתמש
            new Claim(ClaimTypes.Name, user.FullName),                  // שם
            new Claim(ClaimTypes.Role, role)                            // תפקיד - משמש לבדיקת הרשאות
        };

        // המפתח הסודי שאיתו חותמים. רק השרת מכיר אותו, ולכן אי אפשר לזייף טוקן.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),   // הטוקן תקף ל-8 שעות, אחר כך צריך להתחבר מחדש
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);   // הופכים את הטוקן למחרוזת
    }
}
