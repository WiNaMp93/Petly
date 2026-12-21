using Microsoft.AspNetCore.Mvc;
using Petly.BLL;
using Petly.BLL.Services;

namespace Petly.Api.Controllers;

// חיות מחמד + התיק הרפואי של כל חיה
[Route("api/pets")]
public class PetsController : BaseApiController
{
    private readonly PetService _pets;
    private readonly MedicalService _medical;

    public PetsController(PetService pets, MedicalService medical)
    {
        _pets = pets;
        _medical = medical;
    }

    [HttpGet]            // GET /api/pets?search=... - רשימת חיות (לפי הרשאה)
    public Task<List<PetDto>> GetAll(string? search) => _pets.GetPetsAsync(Current, search);

    [HttpGet("{id}")]    // GET /api/pets/5 - פרופיל של חיה
    public Task<PetDto> Get(int id) => _pets.GetPetAsync(Current, id);

    [HttpPost]           // POST /api/pets - הוספת חיה
    public Task<PetDto> Add(PetRequest req) => _pets.AddPetAsync(Current, req);

    [HttpPut("{id}")]    // PUT /api/pets/5 - עדכון חיה
    public Task<PetDto> Update(int id, PetRequest req) => _pets.UpdatePetAsync(Current, id, req);

    [HttpDelete("{id}")] // DELETE /api/pets/5 - מחיקת חיה
    public async Task<IActionResult> Delete(int id)
    {
        await _pets.DeletePetAsync(Current, id);
        return NoContent();
    }

    // ----- תיק רפואי -----

    [HttpGet("{id}/records")]      // GET /api/pets/5/records - היסטוריית ביקורים
    public Task<List<MedicalRecordDto>> GetRecords(int id) => _medical.GetRecordsAsync(Current, id);

    [HttpPost("{id}/records")]     // POST /api/pets/5/records - הוספת ביקור (וטרינר)
    public Task<MedicalRecordDto> AddRecord(int id, MedicalRecordRequest req) => _medical.AddRecordAsync(Current, id, req);

    [HttpPut("records/{recordId}")] // PUT /api/pets/records/8 - עדכון ביקור (וטרינר)
    public Task<MedicalRecordDto> UpdateRecord(int recordId, MedicalRecordRequest req) => _medical.UpdateRecordAsync(Current, recordId, req);

    [HttpGet("{id}/treatments")]   // GET /api/pets/5/treatments - טיפולים וחיסונים
    public Task<List<TreatmentDto>> GetTreatments(int id) => _medical.GetTreatmentsAsync(Current, id);

    [HttpPost("{id}/treatments")]  // POST /api/pets/5/treatments - הוספת טיפול / חיסון (וטרינר)
    public Task<TreatmentDto> AddTreatment(int id, TreatmentRequest req) => _medical.AddTreatmentAsync(Current, id, req);

    [HttpPut("treatments/{treatmentId}")] // PUT /api/pets/treatments/4 - עדכון טיפול / חיסון (וטרינר)
    public Task<TreatmentDto> UpdateTreatment(int treatmentId, TreatmentRequest req) => _medical.UpdateTreatmentAsync(Current, treatmentId, req);

    [HttpGet("treatments/upcoming")] // GET /api/pets/treatments/upcoming - חיסונים וטיפולים קרובים
    public Task<List<TreatmentDto>> GetUpcoming() => _medical.GetUpcomingAsync(Current);
}
