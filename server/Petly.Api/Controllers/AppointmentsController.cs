using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;

namespace Petly.Api.Controllers;

// תורים: שעות פנויות, קביעה, שינוי וביטול
[Route("api/appointments")]
public class AppointmentsController : BaseApiController
{
    private readonly AppointmentService _appointments;

    public AppointmentsController(AppointmentService appointments)
    {
        _appointments = appointments;
    }

    [HttpGet("treatment-types")]   // GET /api/appointments/treatment-types - סוגי הטיפולים
    public Task<List<TreatmentTypeDto>> GetTreatmentTypes() => _appointments.GetTreatmentTypesAsync();

    // GET /api/appointments/available?vetId=1&date=2026-12-01&treatmentTypeId=2 - השעות הפנויות
    [HttpGet("available")]
    public Task<List<DateTime>> GetAvailable(int vetId, DateTime date, int treatmentTypeId)
        => _appointments.GetAvailableSlotsAsync(vetId, date, treatmentTypeId);

    [HttpGet]                      // GET /api/appointments?date=...&status=...&vetId=... - רשימת תורים (לפי הרשאה)
    public Task<List<AppointmentDto>> GetAll(DateTime? date, string? status, int? vetId)
        => _appointments.GetAppointmentsAsync(Current, date, status, vetId);

    [HttpPost]                     // POST /api/appointments - קביעת תור
    public Task<AppointmentDto> Book(BookAppointmentRequest req) => _appointments.BookAsync(Current, req);

    [HttpPut("{id}/reschedule")]   // PUT /api/appointments/7/reschedule - שינוי מועד
    public Task<AppointmentDto> Reschedule(int id, RescheduleRequest req) => _appointments.RescheduleAsync(Current, id, req.Start);

    [HttpPut("{id}/cancel")]       // PUT /api/appointments/7/cancel - ביטול
    public async Task<IActionResult> Cancel(int id)
    {
        await _appointments.CancelAsync(Current, id);
        return NoContent();
    }

    [HttpPut("{id}/complete")]     // PUT /api/appointments/7/complete - סימון שהתור התקיים
    public async Task<IActionResult> Complete(int id)
    {
        await _appointments.CompleteAsync(Current, id);
        return NoContent();
    }
}
