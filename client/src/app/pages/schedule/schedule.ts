import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { DAY_NAMES, errorMessage, today } from '../../core/utils';
import { TimeBlock, Vet, WorkingHours } from '../../models';

// ניהול ימי ושעות העבודה של וטרינר + הפסקות וחסימות זמן.
// וטרינר מנהל כאן את עצמו (/schedule); מנהל יכול לנהל כל וטרינר (/vets/3/schedule).
@Component({
  selector: 'app-schedule',
  imports: [FormsModule, DatePipe],
  templateUrl: './schedule.html',
})
export class Schedule {
  private api = inject(ApiService);
  private idParam = inject(ActivatedRoute).snapshot.paramMap.get('id');   // קיים רק כשהמנהל נכנס

  dayNames = DAY_NAMES;
  minDate = today();

  vetId = 0;                                // מזהה הווטרינר שמנהלים
  vetName = signal('');
  hours = signal<WorkingHours[]>([]);       // שורות שעות העבודה (נערכות ישירות בטבלה)
  blocks = signal<TimeBlock[]>([]);         // חסימות עתידיות
  message = signal('');
  error = signal('');

  // טופס הוספת חסימה
  blockForm = { date: '', from: '12:00', to: '13:00', reason: '' };

  constructor() {
    if (this.idParam) {
      // מנהל: מזהה הווטרינר מגיע מהכתובת
      this.vetId = Number(this.idParam);
      this.api.getVets().subscribe((vets) => this.vetName.set(vets.find((v) => v.id === this.vetId)?.fullName ?? ''));
      this.load();
    } else {
      // וטרינר: קודם מבררים מהשרת מה מזהה הווטרינר של המשתמש המחובר
      this.api.getMyVet().subscribe((vet: Vet) => {
        this.vetId = vet.id;
        this.vetName.set(vet.fullName);
        this.load();
      });
    }
  }

  private load(): void {
    this.api.getWorkingHours(this.vetId).subscribe((list) => this.hours.set(list));
    this.api.getBlocks(this.vetId).subscribe((list) => this.blocks.set(list));
  }

  // ----- שעות עבודה -----

  // הוספת שורה חדשה לטבלה (עדיין לא נשמרת בשרת)
  addRow(): void {
    this.hours.update((list) => [...list, { dayOfWeek: 0, startTime: '09:00', endTime: '17:00' }]);
  }

  // הסרת שורה מהטבלה
  removeRow(index: number): void {
    this.hours.update((list) => list.filter((_, i) => i !== index));
  }

  // שמירת כל הטבלה בשרת. השרת בודק שהשעות תקינות ושאין טווחים חופפים.
  saveHours(): void {
    this.message.set('');
    this.error.set('');
    this.api.setWorkingHours(this.vetId, this.hours()).subscribe({
      next: () => this.message.set('שעות העבודה נשמרו'),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // ----- חסימות זמן -----

  addBlock(): void {
    this.message.set('');
    this.error.set('');

    // מחברים תאריך ושעה לפורמט שהשרת מצפה לו: 2026-12-01T12:00:00
    const start = `${this.blockForm.date}T${this.blockForm.from}:00`;
    const end = `${this.blockForm.date}T${this.blockForm.to}:00`;

    this.api.addBlock(this.vetId, { start, end, reason: this.blockForm.reason || undefined }).subscribe({
      next: (block) => {
        this.blocks.update((list) => [...list, block]);
        this.blockForm.reason = '';
      },
      error: (err) => this.error.set(errorMessage(err)),   // למשל: כבר נקבע תור בזמן הזה
    });
  }

  deleteBlock(block: TimeBlock): void {
    this.api.deleteBlock(block.id).subscribe({
      next: () => this.blocks.update((list) => list.filter((b) => b.id !== block.id)),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
