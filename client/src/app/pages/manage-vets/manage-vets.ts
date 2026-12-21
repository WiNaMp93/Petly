import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/utils';
import { Vet } from '../../models';

// ניהול וטרינרים (מנהל): הוספה, עריכת פרטים, הפעלה / השבתה, ומעבר לשעות העבודה
@Component({
  selector: 'app-manage-vets',
  imports: [FormsModule, RouterLink],
  templateUrl: './manage-vets.html',
})
export class ManageVets {
  private api = inject(ApiService);

  vets = signal<Vet[]>([]);
  error = signal('');

  editingId: number | null = null;   // null = מוסיפים וטרינר חדש; אחרת עורכים וטרינר קיים
  form = this.emptyForm();

  constructor() {
    this.load();
  }

  private emptyForm() {
    return { fullName: '', email: '', password: '', phone: '', specialty: '', licenseNumber: '' };
  }

  private load(): void {
    this.api.getVets().subscribe((list) => this.vets.set(list));
  }

  // לחיצה על "עריכה" - ממלאים את הטופס בפרטי הווטרינר
  edit(vet: Vet): void {
    this.editingId = vet.id;
    this.form = {
      fullName: vet.fullName, email: vet.email, password: '',
      phone: vet.phone ?? '', specialty: vet.specialty ?? '', licenseNumber: vet.licenseNumber ?? '',
    };
  }

  cancelEdit(): void {
    this.editingId = null;
    this.form = this.emptyForm();
  }

  save(): void {
    this.error.set('');
    const request = this.editingId === null
      ? this.api.createVet(this.form)                  // וטרינר חדש (כולל אימייל וסיסמה להתחברות)
      : this.api.updateVet(this.editingId, this.form); // עדכון פרטים של וטרינר קיים

    request.subscribe({
      next: () => {
        this.cancelEdit();
        this.load();
      },
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // הפעלה / השבתה של חשבון הווטרינר. וטרינר מושבת לא יכול להתחבר ואי אפשר לקבוע אליו תורים.
  toggleActive(vet: Vet): void {
    this.api.setUserActive(vet.userId, !vet.isActive).subscribe({
      next: () => this.load(),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
