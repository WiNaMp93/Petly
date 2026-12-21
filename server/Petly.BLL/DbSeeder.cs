using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Petly.DAL;
using Petly.DAL.Entities;

namespace Petly.BLL;

// נתוני התחלה: רץ פעם אחת בכל עליית שרת ומוודא שקיימים הנתונים הבסיסיים שהמערכת צריכה
public static class DbSeeder
{
    public static async Task SeedAsync(
        PetlyDbContext db,
        RoleManager<IdentityRole<int>> roleManager,
        UserManager<AppUser> userManager,
        IConfiguration config)
    {
        // יוצר את מסד הנתונים ואת כל הטבלאות אם הם עדיין לא קיימים
        await db.Database.EnsureCreatedAsync();

        // 1. שלושת התפקידים במערכת
        foreach (var role in new[] { Roles.Owner, Roles.Vet, Roles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<int>(role));
        }

        // 2. מנהל מערכת ראשון - בלעדיו אף אחד לא יוכל להוסיף וטרינרים. הפרטים מגיעים מ-appsettings.json
        string adminEmail = config["Admin:Email"]!;
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new AppUser { UserName = adminEmail, Email = adminEmail, FullName = "מנהל המרפאה" };
            await userManager.CreateAsync(admin, config["Admin:Password"]!);
            await userManager.AddToRoleAsync(admin, Roles.Admin);
        }

        // 3. סוגי הטיפולים ומשך כל אחד מהם
        if (!await db.TreatmentTypes.AnyAsync())
        {
            db.TreatmentTypes.AddRange(
                new TreatmentType { Name = "בדיקה כללית", DurationMinutes = 30 },
                new TreatmentType { Name = "חיסון", DurationMinutes = 15 },
                new TreatmentType { Name = "טיפול שיניים", DurationMinutes = 45 },
                new TreatmentType { Name = "ניתוח קטן", DurationMinutes = 60 },
                new TreatmentType { Name = "ביקורת לאחר טיפול", DurationMinutes = 15 });
            await db.SaveChangesAsync();
        }

        // 4. נתוני הדגמה (וטרינר ובעל חיה לדוגמה) - רק אם הופעל בהגדרות, ורק אם אין עדיין וטרינרים
        if (config["Seed:DemoData"] == "True" && !await db.Vets.AnyAsync())
        {
            var vetUser = new AppUser { UserName = "vet@petly.local", Email = "vet@petly.local", FullName = "ד\"ר דנה כהן", PhoneNumber = "050-1111111" };
            await userManager.CreateAsync(vetUser, "Vet123!");
            await userManager.AddToRoleAsync(vetUser, Roles.Vet);

            var vet = new Vet { UserId = vetUser.Id, Specialty = "רפואה כללית", LicenseNumber = "12345" };
            for (var day = DayOfWeek.Sunday; day <= DayOfWeek.Thursday; day++)   // ראשון עד חמישי, 09:00-17:00
                vet.WorkingHours.Add(new WorkingHours { DayOfWeek = day, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(17) });
            db.Vets.Add(vet);

            var owner = new AppUser { UserName = "owner@petly.local", Email = "owner@petly.local", FullName = "יוסי לוי", PhoneNumber = "050-2222222" };
            await userManager.CreateAsync(owner, "Owner123!");
            await userManager.AddToRoleAsync(owner, Roles.Owner);

            db.Pets.Add(new Pet
            {
                OwnerId = owner.Id, Name = "רקס", Species = "כלב", Breed = "לברדור", Gender = "זכר",
                BirthDate = DateTime.Today.AddYears(-3), WeightKg = 28
            });
            await db.SaveChangesAsync();
        }
    }
}
