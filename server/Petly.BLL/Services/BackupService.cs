using Microsoft.EntityFrameworkCore;
using Petly.DAL;

namespace Petly.BLL.Services;

// גיבוי מסד הנתונים (דרישת "שרידות" בהצעה: ביצוע גיבויים תקופתיים למסד הנתונים).
// הגיבוי נעשה בפקודת SQL Server הרגילה BACKUP DATABASE, שיוצרת קובץ ‎.bak שאפשר לשחזר ממנו ב-SSMS.
// הוא רץ אוטומטית פעם ביום (BackupBackgroundService בפרויקט ה-API), והמנהל יכול גם להפעיל אותו ידנית.
public class BackupService
{
    private readonly PetlyDbContext _db;

    public BackupService(PetlyDbContext db)
    {
        _db = db;
    }

    // מבצע גיבוי ומחזיר את שם הקובץ שנוצר
    public async Task<string> BackupAsync()
    {
        // במצב "מסד נתונים בזיכרון" אין קובץ לגבות - הנתונים ממילא נמחקים בכל סגירה
        if (_db.Database.ProviderName?.Contains("SqlServer") != true)
            throw AppException.BadRequest("גיבוי זמין רק כשהמערכת עובדת מול SQL Server");

        // קובץ אחד לכל יום: גיבוי נוסף באותו יום דורס את הקובץ של אותו יום (WITH INIT),
        // כך שהתיקייה לא מתמלאת בקבצים כשמפעילים את השרת כמה פעמים ביום.
        string fileName = $"PetlyDb_{DateTime.Now:yyyy-MM-dd}.bak";

        // שם קובץ בלי נתיב = SQL Server שומר אותו בתיקיית הגיבויים שלו, שאליה תמיד יש לו הרשאת כתיבה.
        // ב-SQL Server Express זו בדרך כלל:
        // C:\Program Files\Microsoft SQL Server\MSSQL16.SQLEXPRESS\MSSQL\Backup
        // {0} הופך לפרמטר של SQL (ולא להדבקת טקסט), כך שאין חשש ל-SQL Injection.
        // DB_NAME() מחזיר את שם מסד הנתונים שאליו אנחנו מחוברים (לפי ה-Connection String).
        await _db.Database.ExecuteSqlRawAsync(
            "DECLARE @db sysname = DB_NAME(); BACKUP DATABASE @db TO DISK = {0} WITH INIT", fileName);

        return fileName;
    }
}
