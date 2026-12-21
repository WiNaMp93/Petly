import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { STATUS_LABELS, errorMessage, today } from '../../core/utils';
import { Appointment, Vet } from '../../models';

// רשימת תורים - מסך אחד שמשמש את שלושת התפקידים:
// בעל חיה רואה את התורים שלו (עתידיים והיסטוריה), וטרינר רואה את היומן שלו, מנהל רואה את כל התורים.
// הסינון לפי תפקיד נעשה בשרת; כאן רק מציגים את מה שחזר.
@Component({
  selector: 'app-appointments',
  imports: [FormsModule, RouterLink, DatePipe],
  templateUrl: './appointments.html',
})
export class Appointments {
  private api = inject(ApiService);
  role = inject(AuthService).role();

  statusLabels = STATUS_LABELS;   // תרגום הסטטוסים לעברית

  // מסננים. וטרינר רואה כברירת מחדל את היומן של היום.
  date = this.role === 'Vet' ? today() : '';
  status = '';
  vetId: number | null = null;

  appointments = signal<Appointment[]>([]);
  vets = signal<Vet[]>([]);   // לרשימת הסינון של המנהל
  error = signal('');

  constructor() {
    this.load();
    if (this.role === 'Admin') {
      this.api.getVets().subscribe((list) => this.vets.set(list));
    }
  }

  // טעינת התורים לפי המסננים שנבחרו
  load(): void {
    this.api.getAppointments({ date: this.date, status: this.status, vetId: this.vetId ?? undefined }).subscribe({
      next: (list) => this.appointments.set(list),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // ביטול תור. השעה מתפנה ביומן הווטרינר.
  cancel(a: Appointment): void {
    if (!confirm(`לבטל את התור של ${a.petName}?`)) return;
    this.api.cancelAppointment(a.id).subscribe({
      next: () => this.load(),   // מרעננים את הרשימה כדי לראות את הסטטוס החדש
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // סימון שהתור התקיים (וטרינר / מנהל)
  complete(a: Appointment): void {
    this.api.completeAppointment(a.id).subscribe({
      next: () => this.load(),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
