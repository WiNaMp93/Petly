using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Petly.DAL.Entities;

namespace Petly.DAL;

// שכבת הגישה לנתונים (Data Access Layer).
// ה-DbContext הוא ה"גשר" בין הקוד למסד הנתונים: כל DbSet מייצג טבלה.
// יורשים מ-IdentityDbContext כדי לקבל גם את טבלאות המשתמשים והתפקידים של Identity.
public class PetlyDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>
{
    // ה-options מכילים את מחרוזת החיבור וסוג מסד הנתונים; הם מוגדרים ב-Program.cs
    public PetlyDbContext(DbContextOptions<PetlyDbContext> options) : base(options) { }

    public DbSet<Pet> Pets => Set<Pet>();                               // טבלת חיות המחמד
    public DbSet<Vet> Vets => Set<Vet>();                               // טבלת הווטרינרים
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();     // שעות עבודה
    public DbSet<TimeBlock> TimeBlocks => Set<TimeBlock>();             // חסימות זמן
    public DbSet<TreatmentType> TreatmentTypes => Set<TreatmentType>(); // סוגי טיפולים
    public DbSet<Appointment> Appointments => Set<Appointment>();       // תורים
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>(); // רשומות רפואיות
    public DbSet<Treatment> Treatments => Set<Treatment>();             // טיפולים וחיסונים

    // כאן מגדירים את הקשרים בין הטבלאות
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);   // חובה: יוצר את טבלאות ה-Identity

        // חיה שייכת לבעלים אחד. Restrict = אי אפשר למחוק משתמש שיש לו חיות.
        builder.Entity<Pet>()
            .HasOne(p => p.Owner).WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);

        // לכל וטרינר יש חשבון משתמש אחד (קשר אחד-לאחד)
        builder.Entity<Vet>()
            .HasOne(v => v.User).WithOne()
            .HasForeignKey<Vet>(v => v.UserId).OnDelete(DeleteBehavior.Restrict);

        // שעות עבודה וחסימות שייכות לווטרינר
        builder.Entity<WorkingHours>()
            .HasOne<Vet>().WithMany(v => v.WorkingHours).HasForeignKey(w => w.VetId);
        builder.Entity<TimeBlock>()
            .HasOne<Vet>().WithMany(v => v.TimeBlocks).HasForeignKey(b => b.VetId);

        // תור: מחיקת חיה מוחקת גם את התורים שלה (Cascade - ברירת המחדל),
        // אבל אי אפשר למחוק וטרינר שיש לו תורים (Restrict).
        // ה-Restrict גם מונע ב-SQL Server שגיאה של "מסלולי מחיקה מרובים".
        builder.Entity<Appointment>()
            .HasOne(a => a.Pet).WithMany(p => p.Appointments).HasForeignKey(a => a.PetId);
        builder.Entity<Appointment>()
            .HasOne(a => a.Vet).WithMany()
            .HasForeignKey(a => a.VetId).OnDelete(DeleteBehavior.Restrict);

        // אותו עיקרון ברשומות רפואיות ובטיפולים
        builder.Entity<MedicalRecord>()
            .HasOne(r => r.Pet).WithMany(p => p.MedicalRecords).HasForeignKey(r => r.PetId);
        builder.Entity<MedicalRecord>()
            .HasOne(r => r.Vet).WithMany()
            .HasForeignKey(r => r.VetId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Treatment>()
            .HasOne(t => t.Pet).WithMany(p => p.Treatments).HasForeignKey(t => t.PetId);
        builder.Entity<Treatment>()
            .HasOne(t => t.Vet).WithMany()
            .HasForeignKey(t => t.VetId).OnDelete(DeleteBehavior.Restrict);

        // אינדקס שמאיץ את השאילתה הנפוצה ביותר: "התורים של וטרינר X בתאריך Y"
        builder.Entity<Appointment>().HasIndex(a => new { a.VetId, a.Start });
    }
}
