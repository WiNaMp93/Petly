using Petly.BLL.Services;

namespace Petly.Api;

// משימת רקע שרצה כל עוד השרת פועל ומגבה את מסד הנתונים באופן תקופתי.
// הגיבוי הראשון נעשה דקה אחרי שהשרת עולה, ואחר כך כל BackupIntervalHours שעות (ברירת מחדל: 24).
// כדי לבטל גיבויים אוטומטיים מגדירים ב-appsettings.json: "Backup": { "IntervalHours": "0" }
public class BackupBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly IConfiguration _config;
    private readonly ILogger<BackupBackgroundService> _logger;

    public BackupBackgroundService(IServiceProvider services, IConfiguration config, ILogger<BackupBackgroundService> logger)
    {
        _services = services;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int hours = _config.GetValue("Backup:IntervalHours", 24);
        if (hours <= 0 || _config.GetValue<bool>("UseInMemoryDatabase"))
            return;   // גיבוי כבוי, או שאין מסד נתונים אמיתי לגבות

        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);   // נותנים לשרת לסיים לעלות

            using var timer = new PeriodicTimer(TimeSpan.FromHours(hours));
            do
            {
                await RunBackupAsync();
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));      // מחכים לפעם הבאה (או לסגירת השרת)
        }
        catch (OperationCanceledException)
        {
            // השרת נסגר - יוצאים בשקט
        }
    }

    private async Task RunBackupAsync()
    {
        try
        {
            // BackupService משתמש ב-DbContext, שחי רק בתוך Scope - לכן יוצרים Scope זמני לכל גיבוי
            using var scope = _services.CreateScope();
            string file = await scope.ServiceProvider.GetRequiredService<BackupService>().BackupAsync();
            _logger.LogInformation("גיבוי מסד הנתונים הצליח: {File}", file);
        }
        catch (Exception ex)
        {
            // גיבוי שנכשל לא מפיל את השרת - רק נרשם ביומן, וננסה שוב בפעם הבאה
            _logger.LogError(ex, "גיבוי מסד הנתונים נכשל");
        }
    }
}
