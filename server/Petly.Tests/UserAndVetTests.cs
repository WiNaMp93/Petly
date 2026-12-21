using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.Tests;

// בדיקות יחידה למודול המשתמשים (הרשמה, התחברות, תפקידים), למודול הווטרינרים ולגיבוי.
// השירותים האלה משתמשים ב-UserManager של Identity, ולכן בונים כאן מערך שירותים קטן
// (כמו ב-Program.cs) מעל מסד נתונים בזיכרון. כל בדיקה מקבלת מסד נתונים נקי משלה.
public class UserAndVetTests
{
    private readonly PetlyDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly AuthService _auth;
    private readonly UserService _users;
    private readonly VetService _vets;

    private readonly CurrentUser _admin = new(100, Roles.Admin);   // מנהל שאינו קיים במסד - מספיק לבדיקות ההרשאה

    public UserAndVetTests()
    {
        // ההגדרות שהשירותים קוראים (במקום appsettings.json)
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Key"] = "test-key-for-unit-tests-only-0123456789-abcdef" })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();   // Identity דורש שירות לוגים
        services.AddDbContext<PetlyDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<AppUser>(o => { o.Password.RequireNonAlphanumeric = false; o.Password.RequireUppercase = false; })
            .AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<PetlyDbContext>();
        var provider = services.BuildServiceProvider();

        _db = provider.GetRequiredService<PetlyDbContext>();
        _userManager = provider.GetRequiredService<UserManager<AppUser>>();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var role in new[] { Roles.Owner, Roles.Vet, Roles.Admin })
            roles.CreateAsync(new IdentityRole<int>(role)).GetAwaiter().GetResult();   // יצירת שלושת התפקידים

        _auth = new AuthService(_userManager, config);
        _users = new UserService(_db, _userManager);
        _vets = new VetService(_db, _userManager);
    }

    private Task<AuthResponse> RegisterDana() => _auth.RegisterAsync(new RegisterRequest
        { FullName = "דנה", Email = "dana@test.com", Password = "Dana123" });

    // ----- הרשמה והתחברות -----

    [Fact]   // משתמש חדש מקבל תפקיד "בעל חיית מחמד" וטוקן, והסיסמה לא נשמרת כטקסט גלוי
    public async Task Register_CreatesOwner_WithTokenAndHashedPassword()
    {
        var result = await RegisterDana();

        Assert.Equal(Roles.Owner, result.User.Role);
        Assert.False(string.IsNullOrEmpty(result.Token));
        var saved = await _userManager.FindByEmailAsync("dana@test.com");
        Assert.NotEqual("Dana123", saved!.PasswordHash);   // נשמר רק ה-Hash
    }

    [Fact]   // מניעת הרשמה עם כתובת דוא"ל קיימת
    public async Task Register_DuplicateEmail_ThrowsConflict()
    {
        await RegisterDana();

        var ex = await Assert.ThrowsAsync<AppException>(RegisterDana);
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]   // אימות נתונים: סיסמה שלא עומדת במדיניות (בלי ספרה) נדחית
    public async Task Register_WeakPassword_ThrowsBadRequest()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _auth.RegisterAsync(new RegisterRequest
            { FullName = "דנה", Email = "dana@test.com", Password = "abcdefg" }));
        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]   // פרטי התחברות נכונים מצליחים, שגויים נדחים
    public async Task Login_CorrectAndWrongPassword()
    {
        await RegisterDana();

        var ok = await _auth.LoginAsync(new LoginRequest { Email = "dana@test.com", Password = "Dana123" });
        Assert.Equal("דנה", ok.User.FullName);

        var ex = await Assert.ThrowsAsync<AppException>(() => _auth.LoginAsync(new LoginRequest { Email = "dana@test.com", Password = "Wrong123" }));
        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]   // חשבון שהמנהל השבית לא יכול להתחבר
    public async Task Login_DeactivatedUser_ThrowsForbidden()
    {
        var dana = await RegisterDana();
        await _users.SetActiveAsync(_admin, dana.User.Id, false);

        var ex = await Assert.ThrowsAsync<AppException>(() => _auth.LoginAsync(new LoginRequest { Email = "dana@test.com", Password = "Dana123" }));
        Assert.Equal(403, ex.StatusCode);
    }

    // ----- תפקידים -----

    [Fact]   // מנהל משנה תפקיד של משתמש, והתפקיד החדש מופיע בהתחברות הבאה
    public async Task ChangeRole_OwnerToAdmin_TakesEffectOnNextLogin()
    {
        var dana = await RegisterDana();

        await _users.ChangeRoleAsync(_admin, dana.User.Id, Roles.Admin);

        var login = await _auth.LoginAsync(new LoginRequest { Email = "dana@test.com", Password = "Dana123" });
        Assert.Equal(Roles.Admin, login.User.Role);
    }

    [Fact]   // אי אפשר להפוך משתמש לווטרינר דרך שינוי תפקיד, ואי אפשר לשנות את התפקיד של עצמך
    public async Task ChangeRole_InvalidCases_ThrowBadRequest()
    {
        var dana = await RegisterDana();

        var toVet = await Assert.ThrowsAsync<AppException>(() => _users.ChangeRoleAsync(_admin, dana.User.Id, Roles.Vet));
        Assert.Equal(400, toVet.StatusCode);

        var self = await Assert.ThrowsAsync<AppException>(() => _users.ChangeRoleAsync(_admin, _admin.Id, Roles.Owner));
        Assert.Equal(400, self.StatusCode);
    }

    [Fact]   // אי אפשר לשנות תפקיד של וטרינר (יש לו יומן ופרופיל מקצועי)
    public async Task ChangeRole_OfVet_ThrowsBadRequest()
    {
        var vet = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "ד\"ר כהן", Email = "vet@test.com", Password = "Vet1234" });

        var ex = await Assert.ThrowsAsync<AppException>(() => _users.ChangeRoleAsync(_admin, vet.UserId, Roles.Owner));
        Assert.Equal(400, ex.StatusCode);
    }

    // ----- מודול וטרינרים -----

    [Fact]   // וטרינר חדש נוצר עם תפקיד "וטרינר" ושעות עבודה התחלתיות (ראשון-חמישי)
    public async Task CreateVet_HasVetRoleAndDefaultHours()
    {
        var vet = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "ד\"ר כהן", Email = "vet@test.com", Password = "Vet1234" });

        var user = await _userManager.FindByIdAsync(vet.UserId.ToString());
        Assert.Contains(Roles.Vet, await _userManager.GetRolesAsync(user!));
        Assert.Equal(5, (await _vets.GetWorkingHoursAsync(vet.Id)).Count);
    }

    [Fact]   // שעות עבודה: טווחים חופפים באותו יום נדחים, ושעת סיום לפני שעת התחלה נדחית
    public async Task SetWorkingHours_InvalidRanges_ThrowBadRequest()
    {
        var vet = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "ד\"ר כהן", Email = "vet@test.com", Password = "Vet1234" });

        var overlapping = new List<WorkingHoursDto>
        {
            new() { DayOfWeek = 1, StartTime = "09:00", EndTime = "13:00" },
            new() { DayOfWeek = 1, StartTime = "12:00", EndTime = "16:00" }   // חופף ל-12:00-13:00
        };
        var ex1 = await Assert.ThrowsAsync<AppException>(() => _vets.SetWorkingHoursAsync(_admin, vet.Id, overlapping));
        Assert.Equal(400, ex1.StatusCode);

        var reversed = new List<WorkingHoursDto> { new() { DayOfWeek = 1, StartTime = "17:00", EndTime = "09:00" } };
        var ex2 = await Assert.ThrowsAsync<AppException>(() => _vets.SetWorkingHoursAsync(_admin, vet.Id, reversed));
        Assert.Equal(400, ex2.StatusCode);
    }

    [Fact]   // שני טווחים נפרדים באותו יום (בוקר וערב) הם תקינים ונשמרים
    public async Task SetWorkingHours_SplitDay_IsSaved()
    {
        var vet = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "ד\"ר כהן", Email = "vet@test.com", Password = "Vet1234" });

        await _vets.SetWorkingHoursAsync(_admin, vet.Id, new List<WorkingHoursDto>
        {
            new() { DayOfWeek = 1, StartTime = "09:00", EndTime = "13:00" },
            new() { DayOfWeek = 1, StartTime = "16:00", EndTime = "19:00" }
        });

        Assert.Equal(2, (await _vets.GetWorkingHoursAsync(vet.Id)).Count);   // הרשימה הישנה (5 ימים) הוחלפה
    }

    [Fact]   // וטרינר לא יכול לשנות שעות עבודה של וטרינר אחר
    public async Task SetWorkingHours_OtherVet_ThrowsForbidden()
    {
        var vetA = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "א", Email = "a@test.com", Password = "Vet1234" });
        var vetB = await _vets.CreateVetAsync(new CreateVetRequest { FullName = "ב", Email = "b@test.com", Password = "Vet1234" });
        var vetAUser = new CurrentUser(vetA.UserId, Roles.Vet);

        var ex = await Assert.ThrowsAsync<AppException>(() => _vets.SetWorkingHoursAsync(vetAUser, vetB.Id, new List<WorkingHoursDto>()));
        Assert.Equal(403, ex.StatusCode);
    }

    // ----- גיבוי -----

    [Fact]   // במצב מסד נתונים בזיכרון אין מה לגבות - מקבלים הודעה ברורה ולא קריסה
    public async Task Backup_WithoutSqlServer_ThrowsBadRequest()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => new BackupService(_db).BackupAsync());
        Assert.Equal(400, ex.StatusCode);
    }
}
