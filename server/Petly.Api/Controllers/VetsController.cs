using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;
using Petly.DAL.Entities;

namespace Petly.Api.Controllers;

// וטרינרים, שעות עבודה וחסימות זמן
[Route("api/vets")]
public class VetsController : BaseApiController
{
    private readonly VetService _vets;

    public VetsController(VetService vets)
    {
        _vets = vets;
    }

    [HttpGet]          // GET /api/vets - רשימת הווטרינרים
    public Task<List<VetDto>> GetAll() => _vets.GetVetsAsync(Current);

    [HttpGet("me")]    // GET /api/vets/me - פרופיל הווטרינר המחובר
    [Authorize(Roles = Roles.Vet)]
    public Task<VetDto> GetMe() => _vets.GetMyVetAsync(Current);

    [HttpPost]         // POST /api/vets - הוספת וטרינר (מנהל בלבד)
    [Authorize(Roles = Roles.Admin)]
    public Task<VetDto> Create(CreateVetRequest req) => _vets.CreateVetAsync(req);

    [HttpPut("{id}")]  // PUT /api/vets/3 - עדכון פרטי וטרינר
    public Task<VetDto> Update(int id, UpdateVetRequest req) => _vets.UpdateVetAsync(Current, id, req);

    [HttpGet("{id}/working-hours")]   // GET /api/vets/3/working-hours - שעות העבודה
    public Task<List<WorkingHoursDto>> GetWorkingHours(int id) => _vets.GetWorkingHoursAsync(id);

    [HttpPut("{id}/working-hours")]   // PUT /api/vets/3/working-hours - שמירת שעות העבודה
    public async Task<IActionResult> SetWorkingHours(int id, List<WorkingHoursDto> items)
    {
        await _vets.SetWorkingHoursAsync(Current, id, items);
        return NoContent();
    }

    [HttpGet("{id}/blocks")]          // GET /api/vets/3/blocks - חסימות זמן עתידיות
    public Task<List<TimeBlockDto>> GetBlocks(int id) => _vets.GetTimeBlocksAsync(Current, id);

    [HttpPost("{id}/blocks")]         // POST /api/vets/3/blocks - הוספת חסימה
    public Task<TimeBlockDto> AddBlock(int id, TimeBlockRequest req) => _vets.AddTimeBlockAsync(Current, id, req);

    [HttpDelete("blocks/{blockId}")]  // DELETE /api/vets/blocks/9 - מחיקת חסימה
    public async Task<IActionResult> DeleteBlock(int blockId)
    {
        await _vets.DeleteTimeBlockAsync(Current, blockId);
        return NoContent();
    }
}
