using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL.Entities;

namespace Petly.Api.Controllers;

// פרופיל אישי + ניהול משתמשים על ידי המנהל
[Route("api/users")]
public class UsersController : BaseApiController
{
    private readonly UserService _users;

    public UsersController(UserService users)
    {
        _users = users;
    }

    [HttpGet("me")]   // GET /api/users/me - הפרטים שלי
    public Task<UserDto> GetMe() => _users.GetMeAsync(Current);

    [HttpPut("me")]   // PUT /api/users/me - עדכון הפרטים שלי
    public Task<UserDto> UpdateMe(UpdateProfileRequest req) => _users.UpdateMeAsync(Current, req);

    [HttpGet]         // GET /api/users - כל המשתמשים
    [Authorize(Roles = Roles.Admin)]   // למנהל בלבד
    public Task<List<UserDto>> GetAll() => _users.GetAllAsync();

    [HttpPut("{id}/active")]   // PUT /api/users/5/active - הפעלה / השבתה של חשבון
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> SetActive(int id, SetActiveRequest req)
    {
        await _users.SetActiveAsync(Current, id, req.IsActive);
        return NoContent();   // 204 - הצליח, אין תוכן להחזיר
    }

    [HttpPut("{id}/role")]     // PUT /api/users/5/role - שינוי תפקיד (בעל חיית מחמד / מנהל)
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> ChangeRole(int id, ChangeRoleRequest req)
    {
        await _users.ChangeRoleAsync(Current, id, req.Role);
        return NoContent();
    }
}
