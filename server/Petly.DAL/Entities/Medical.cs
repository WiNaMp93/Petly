namespace Petly.DAL.Entities;

// רשומה בתיק הרפואי: ביקור אצל וטרינר, כולל אבחנה והערות
public class MedicalRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }                    // של איזו חיה
    public Pet Pet { get; set; } = null!;
    public int VetId { get; set; }                    // הווטרינר שכתב את הרשומה
    public Vet Vet { get; set; } = null!;

    public DateTime VisitDate { get; set; }           // תאריך הביקור
    public string Diagnosis { get; set; } = "";       // אבחנה
    public string? Notes { get; set; }                // הערות רפואיות
}

// האם מדובר בחיסון או בטיפול אחר
public enum TreatmentKind
{
    Vaccine = 0,     // חיסון
    Treatment = 1    // טיפול
}

// טיפול או חיסון שבוצע לחיה, כולל המועד המומלץ לפעם הבאה
public class Treatment
{
    public int Id { get; set; }
    public int PetId { get; set; }                    // של איזו חיה
    public Pet Pet { get; set; } = null!;
    public int VetId { get; set; }                    // הווטרינר שביצע
    public Vet Vet { get; set; } = null!;

    public TreatmentKind Kind { get; set; }           // חיסון או טיפול
    public string Name { get; set; } = "";            // שם החיסון / הטיפול
    public DateTime DatePerformed { get; set; }       // תאריך הביצוע
    public DateTime? NextDueDate { get; set; }        // המועד המומלץ לפעם הבאה (אם יש)
    public string? Notes { get; set; }                // הערות
}
