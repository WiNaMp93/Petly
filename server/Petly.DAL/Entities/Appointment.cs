namespace Petly.DAL.Entities;

// סוג טיפול שאפשר לקבוע אליו תור. משך הטיפול קובע את אורך התור.
public class TreatmentType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";            // שם הטיפול (בדיקה כללית, חיסון...)
    public int DurationMinutes { get; set; }          // משך הטיפול בדקות
}

// מצב התור
public enum AppointmentStatus
{
    Scheduled = 0,   // נקבע (תור פעיל)
    Cancelled = 1,   // בוטל
    Completed = 2    // התקיים
}

// תור במרפאה
public class Appointment
{
    public int Id { get; set; }
    public int PetId { get; set; }                    // לאיזו חיה התור
    public Pet Pet { get; set; } = null!;
    public int VetId { get; set; }                    // אצל איזה וטרינר
    public Vet Vet { get; set; } = null!;
    public int TreatmentTypeId { get; set; }          // סוג הטיפול
    public TreatmentType TreatmentType { get; set; } = null!;

    public DateTime Start { get; set; }               // שעת התחלה
    public DateTime End { get; set; }                 // שעת סיום (התחלה + משך הטיפול)
    public AppointmentStatus Status { get; set; }     // מצב התור
    public string? Notes { get; set; }                // הערות של בעל החיה
}
