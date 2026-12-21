using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL.Services;

// מודול ניהול משתמשים - חלק ב': פרופיל אישי וניהול חשבונות על ידי המנהל
public class UserService
{
    private readonly PetlyDbContext _db;
    private readonly UserManager<AppUser> _users;

    public UserService(PetlyDbContext db, UserManager<AppUser> users)
    {
        _db = db;
        _users = users;
    }

    // הפרטים של המשתמש המחובר
    public async Task<UserDto> GetMeAsync(CurrentUser current)
    {
        var user = await _users.FindByIdAsync(current.Id.ToString()) ?? throw AppException.NotFound();
        return ToDto(user, current.Role);
    }

    // עדכון הפרטים האישיים של המשתמש המחובר
    public async Task<UserDto> UpdateMeAsync(CurrentUser current, UpdateProfileRequest req)
    {
        var user = await _users.FindByIdAsync(current.Id.ToString()) ?? throw AppException.NotFound();
        user.FullName = req.FullName;
        user.PhoneNumber = req.Phone;
        user.Address = req.Address;
        await _users.UpdateAsync(user);   // שמירה במסד הנתונים
        return ToDto(user, current.Role);
    }

    // רשימת כל המשתמשים עם התפקיד של כל אחד (למנהל בלבד - הבדיקה נעשית ב-Controller)
    public async Task<List<UserDto>> GetAllAsync()
    {
        // JOIN בין שלוש טבלאות: משתמשים, שיוך משתמש-תפקיד, ותפקידים
        var rows = await (
            from u in _db.Users
            join ur in _db.UserRoles on u.Id equals ur.UserId
            join r in _db.Roles on ur.RoleId equals r.Id
            orderby u.FullName
            select new { User = u, Role = r.Name! }).ToListAsync();

        return rows.Select(x => ToDto(x.User, x.Role)).ToList();
    }

    // הפעלה / השבתה של חשבון (למנהל בלבד)
    public async Task SetActiveAsync(CurrentUser current, int userId, bool isActive)
    {
        if (userId == current.Id)   // מנהל לא יכול לנעול את עצמו מחוץ למערכת
            throw AppException.BadRequest("אי אפשר להשבית את החשבון של עצמך");

        var user = await _users.FindByIdAsync(userId.ToString()) ?? throw AppException.NotFound();
        user.IsActive = isActive;
        await _users.UpdateAsync(user);
    }

    // שינוי תפקיד של משתמש (למנהל בלבד): בעל חיית מחמד <-> מנהל.
    // וטרינרים לא מנוהלים כאן, כי לווטרינר יש גם פרופיל מקצועי, שעות עבודה ויומן תורים.
    // מוסיפים וטרינר במסך "ניהול וטרינרים", ומשביתים אותו שם כשהוא כבר לא עובד במרפאה.
    // התפקיד החדש נכנס לתוקף בהתחברות הבאה של המשתמש (התפקיד נשמר בתוך הטוקן).
    public async Task ChangeRoleAsync(CurrentUser current, int userId, string newRole)
    {
        if (userId == current.Id)   // מנהל לא יכול להוריד לעצמו את ההרשאות בטעות
            throw AppException.BadRequest("אי אפשר לשנות את התפקיד של עצמך");
        if (newRole != Roles.Owner && newRole != Roles.Admin)
            throw AppException.BadRequest("אפשר לשנות תפקיד רק לבעל חיית מחמד או למנהל. וטרינרים מנוהלים במסך ניהול וטרינרים");

        var user = await _users.FindByIdAsync(userId.ToString()) ?? throw AppException.NotFound();
        var currentRoles = await _users.GetRolesAsync(user);   // התפקידים הנוכחיים (בפועל תמיד תפקיד אחד)

        if (currentRoles.Contains(Roles.Vet))
            throw AppException.BadRequest("אי אפשר לשנות תפקיד של וטרינר. אפשר להשבית את החשבון במסך ניהול וטרינרים");
        if (currentRoles.Contains(newRole))
            return;                                            // כבר בתפקיד הזה - אין מה לעשות

        await _users.RemoveFromRolesAsync(user, currentRoles); // מסירים את התפקיד הישן
        await _users.AddToRoleAsync(user, newRole);            // ומוסיפים את החדש
    }

    // המרה מישות של מסד הנתונים ל-DTO שנשלח ללקוח
    public static UserDto ToDto(AppUser u, string role) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? "",
        Phone = u.PhoneNumber,
        Address = u.Address,
        Role = role,
        IsActive = u.IsActive
    };
}
