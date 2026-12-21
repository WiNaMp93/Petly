import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage, today } from '../../core/utils';
import { Pet, TreatmentType, Vet } from '../../models';

// מסך קביעת תור - הצד של הלקוח באלגוריתם הזמינות:
// המשתמש בוחר חיה, וטרינר, סוג טיפול ותאריך -> השרת מחזיר את השעות הפנויות -> המשתמש בוחר שעה.
// אותו מסך משמש גם לשינוי מועד של תור קיים (כשבכתובת יש appointmentId).
@Component({
  selector: 'app-book-appointment',
  imports: [FormsModule, DatePipe],
  templateUrl: './book-appointment.html',
})
export class BookAppointment {
  private api = inject(ApiService);
  private router = inject(Router);
  private query = inject(ActivatedRoute).snapshot.queryParamMap;   // הפרמטרים שאחרי ה-? בכתובת

  // במצב "שינוי מועד" מגיע מזהה התור בכתובת; החיה, הווטרינר וסוג הטיפול נעולים
  rescheduleId: number | null = this.query.get('appointmentId') ? Number(this.query.get('appointmentId')) : null;

  // רשימות הבחירה
  pets = signal<Pet[]>([]);
  vets = signal<Vet[]>([]);
  types = signal<TreatmentType[]>([]);

  // הבחירות של המשתמש. אפשר להגיע עם ערכים מוכנים מהכתובת (למשל מפרופיל החיה).
  petId: number | null = this.numberParam('petId');
  vetId: number | null = this.numberParam('vetId');
  typeId: number | null = this.numberParam('typeId');
  date = '';
  notes = '';
  minDate = today();   // אי אפשר לקבוע תור לתאריך שעבר

  slots = signal<string[]>([]);                  // השעות הפנויות שהשרת החזיר
  slotsLoaded = signal(false);                   // האם כבר ביקשנו שעות (כדי להציג "אין שעות פנויות")
  selectedSlot = signal<string | null>(null);    // השעה שהמשתמש בחר
  error = signal('');
  saving = signal(false);

  constructor() {
    this.api.getPets().subscribe((list) => this.pets.set(list));
    this.api.getVets().subscribe((list) => this.vets.set(list));
    this.api.getTreatmentTypes().subscribe((list) => this.types.set(list));
  }

  // קורא פרמטר מספרי מהכתובת (או null אם אינו קיים)
  private numberParam(name: string): number | null {
    return this.query.get(name) ? Number(this.query.get(name)) : null;
  }

  // נקרא בכל שינוי של וטרינר / סוג טיפול / תאריך: מבקש מהשרת את השעות הפנויות
  loadSlots(): void {
    this.selectedSlot.set(null);
    this.slotsLoaded.set(false);
    this.slots.set([]);
    this.error.set('');

    if (!this.vetId || !this.typeId || !this.date) return;   // עוד לא נבחרו כל הפרטים

    this.api.getAvailableSlots(this.vetId, this.date, this.typeId).subscribe({
      next: (slots) => {
        this.slots.set(slots);
        this.slotsLoaded.set(true);
      },
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  submit(): void {
    const start = this.selectedSlot();
    if (!start || !this.petId || !this.vetId || !this.typeId) return;

    this.error.set('');
    this.saving.set(true);

    // שינוי מועד של תור קיים, או קביעת תור חדש
    const request = this.rescheduleId !== null
      ? this.api.rescheduleAppointment(this.rescheduleId, start)
      : this.api.bookAppointment({ petId: this.petId, vetId: this.vetId, treatmentTypeId: this.typeId, start, notes: this.notes || undefined });

    request.subscribe({
      next: () => this.router.navigate(['/appointments']),
      error: (err) => {
        // אם השעה נתפסה בינתיים על ידי מישהו אחר, השרת מחזיר שגיאה (409).
        // מציגים את ההודעה ומרעננים את רשימת השעות כדי שהמשתמש יבחר שעה אחרת.
        this.saving.set(false);
        this.loadSlots();
        this.error.set(errorMessage(err));
      },
    });
  }
}
