using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;

namespace Petly.Api.Controllers;

// הרשמה והתחברות. הכתובות: /api/auth/...
[Route("api/auth")]
[AllowAnonymous]   // הפעולות כאן פתוחות לכולם - הרי המשתמש עוד לא מחובר
public class AuthController : BaseApiController
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]   // POST /api/auth/register - הרשמה
    public Task<AuthResponse> Register(RegisterRequest req) => _auth.RegisterAsync(req);

    [HttpPost("login")]      // POST /api/auth/login - התחברות
    public Task<AuthResponse> Login(LoginRequest req) => _auth.LoginAsync(req);
}
