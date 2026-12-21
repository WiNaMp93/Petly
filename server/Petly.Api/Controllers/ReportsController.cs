using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL.Entities;

namespace Petly.Api.Controllers;

// דוחות וסטטיסטיקות למנהל המרפאה
[Route("api/reports")]
[Authorize(Roles = Roles.Admin)]   // כל ה-Controller למנהל בלבד
public class ReportsController : BaseApiController
{
    private readonly ReportService _reports;

    public ReportsController(ReportService reports)
    {
        _reports = reports;
    }

    [HttpGet("dashboard")]   // GET /api/reports/dashboard - נתוני לוח הבקרה
    public Task<DashboardDto> GetDashboard() => _reports.GetDashboardAsync();
}
