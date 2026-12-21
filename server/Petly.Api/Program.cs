using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Petly.Api;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL;
using Petly.DAL.Entities;

// נקודת הכניסה של השרת: כאן מגדירים את כל הרכיבים ומחברים בין שלוש השכבות.
var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;   // ההגדרות מתוך appsettings.json

// ---------- שכבת הגישה לנתונים (DAL) ----------
builder.Services.AddDbContext<PetlyDbContext>(options =>
{
    if (config.GetValue<bool>("UseInMemoryDatabase"))
        options.UseInMemoryDatabase("PetlyDb");                                  // מסד נתונים בזיכרון - להרצה מהירה בלי SQL Server
    else
        options.UseSqlServer(config.GetConnectionString("DefaultConnection"));  // SQL Server - מסד הנתונים האמיתי
});

// ---------- ניהול משתמשים: ASP.NET Core Identity ----------
builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.Password.RequiredLength = 6;              // מדיניות סיסמאות: לפחות 6 תווים
        options.Password.RequireDigit = true;             // לפחות ספרה אחת
        options.Password.RequireNonAlphanumeric = false;  // לא מחייבים תו מיוחד
        options.Password.RequireUppercase = false;        // לא מחייבים אות גדולה
        options.User.RequireUniqueEmail = true;           // אימייל ייחודי לכל משתמש
    })
    .AddRoles<IdentityRole<int>>()                        // תמיכה בתפקידים (Role-Based Authorization)
    .AddEntityFrameworkStores<PetlyDbContext>();          // המשתמשים נשמרים במסד הנתונים שלנו

// ---------- אימות באמצעות JWT ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,   // בודקים שהטוקן נחתם במפתח הסודי שלנו (כלומר לא זויף)
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
            ValidateIssuer = false,            // לא משתמשים בשדות Issuer/Audience בפרויקט הזה
            ValidateAudience = false,
            ValidateLifetime = true            // טוקן שפג תוקפו נדחה
        };
    });
builder.Services.AddAuthorization();

// ---------- שכבת הלוגיקה העסקית (BLL) ----------
// AddScoped = נוצר מופע חדש של השירות לכל בקשת HTTP
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<PetService>();
builder.Services.AddScoped<VetService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<MedicalService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<BackupService>();
builder.Services.AddHostedService<BackupBackgroundService>();      // גיבוי אוטומטי תקופתי של מסד הנתונים
builder.Services.AddSingleton<IAiClient, AnthropicAiClient>();   // Singleton = מופע אחד לכל חיי השרת

// ---------- הגבלת קצב בקשות לצ'אטבוט ----------
// כל משתמש יכול לשלוח עד 10 הודעות בדקה, כדי להגן על השירות החיצוני (שעולה כסף) מפני שימוש יתר
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;   // 429 = יותר מדי בקשות
    options.AddPolicy("chat", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",   // מונה נפרד לכל משתמש
        factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- שכבת ה-API: Controllers ----------
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // כשבדיקת התקינות האוטומטית של בקשה נכשלת (למשל [Required]),
        // מחזירים את השגיאה הראשונה באותו מבנה כמו שאר השגיאות: { message }
        options.InvalidModelStateResponseFactory = context =>
        {
            string message = context.ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault() ?? "הנתונים שהוזנו אינם תקינים";
            return new BadRequestObjectResult(new { message });
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();   // Swagger - דף אינטרנט לבדיקת ה-API בזמן הפיתוח

var app = builder.Build();

// ---------- נתוני התחלה ----------
// יוצרים Scope זמני כדי לקבל את השירותים הדרושים, ומריצים את ה-Seeder
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await DbSeeder.SeedAsync(
        services.GetRequiredService<PetlyDbContext>(),
        services.GetRequiredService<RoleManager<IdentityRole<int>>>(),
        services.GetRequiredService<UserManager<AppUser>>(),
        config);
}

// ---------- צינור הטיפול בבקשות (הסדר חשוב!) ----------
app.UseMiddleware<ErrorHandlingMiddleware>();   // 1. תפיסת שגיאות - ראשון, כדי לעטוף את כל השאר

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();                           // זמין רק בסביבת פיתוח
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();                      // 2. הפניה מ-HTTP ל-HTTPS (תקשורת מאובטחת)

// הגשת קובצי האתר (Angular) מתוך התיקייה wwwroot - משמש בגרסת ההפצה, שבה השרת מגיש גם את האתר.
// בזמן פיתוח התיקייה לא קיימת ושתי השורות האלה פשוט לא עושות כלום.
app.UseDefaultFiles();                          //    כתובת ריקה ("/") מציגה את index.html
app.UseStaticFiles();                           //    הגשת קובצי ה-JavaScript וה-CSS של האתר

app.UseAuthentication();                        // 3. מי המשתמש? (קריאת ה-JWT)
app.UseAuthorization();                         // 4. האם מותר לו? (בדיקת תפקיד)
app.UseRateLimiter();                           // 5. הגבלת קצב (אחרי האימות, כי היא לפי משתמש)
app.MapControllers();                           // 6. ניתוב הבקשה ל-Controller המתאים
app.MapFallbackToFile("index.html");            // 7. כל כתובת אחרת (למשל /my-pets) מחזירה את האתר, ו-Angular מציג את המסך המתאים

app.Run();
