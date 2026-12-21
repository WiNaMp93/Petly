using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL.Services;
using Petly.DAL.Entities;

namespace Petly.Api.Controllers;

// גיבוי ידני של מסד הנתונים (מנהל בלבד). הגיבוי האוטומטי נעשה ב-BackupBackgroundService.
[Route("api/backup")]
[Authorize(Roles = Roles.Admin)]
public class BackupController : BaseApiController
{
    private readonly BackupService _backup;

    public BackupController(BackupService backup)
    {
        _backup = backup;
    }

    [HttpPost]   // POST /api/backup - גיבוי עכשיו. מחזיר את שם הקובץ שנוצר.
    public async Task<object> BackupNow() => new { fileName = await _backup.BackupAsync() };
}
