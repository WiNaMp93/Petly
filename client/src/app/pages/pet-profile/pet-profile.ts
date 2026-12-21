import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage, toDateInput, today } from '../../core/utils';
import { MedicalRecord, Pet, Treatment } from '../../models';

// פרופיל של חיית מחמד + התיק הרפואי שלה.
// בעל החיה רואה את המידע בלבד; וטרינר רואה גם טפסים להוספת ביקורים, טיפולים וחיסונים.
@Component({
  selector: 'app-pet-profile',
  imports: [FormsModule, RouterLink, DatePipe],
  templateUrl: './pet-profile.html',
})
export class PetProfile {
  private api = inject(ApiService);
  private router = inject(Router);
  auth = inject(AuthService);

  petId = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));   // מזהה החיה מהכתובת

  pet = signal<Pet | null>(null);
  records = signal<MedicalRecord[]>([]);    // היסטוריית הביקורים
  treatments = signal<Treatment[]>([]);     // טיפולים וחיסונים
  error = signal('');

  isVet = this.auth.role() === 'Vet';       // רק וטרינר רשאי לכתוב בתיק הרפואי
  todayDate = today();

  // טופס ביקור רפואי. editingRecordId != null פירושו שעורכים ביקור קיים.
  editingRecordId: number | null = null;
  recordForm = this.emptyRecord();

  // טופס טיפול / חיסון. editingTreatmentId != null פירושו שעורכים טיפול קיים.
  editingTreatmentId: number | null = null;
  treatmentForm = this.emptyTreatment();

  constructor() {
    // טוענים במקביל את פרטי החיה, הביקורים והטיפולים
    this.api.getPet(this.petId).subscribe({
      next: (pet) => this.pet.set(pet),
      error: (err) => this.error.set(errorMessage(err)),   // למשל: אין הרשאה לצפות בחיה הזו
    });
    this.api.getRecords(this.petId).subscribe((list) => this.records.set(list));
    this.api.getTreatments(this.petId).subscribe((list) => this.treatments.set(list));
  }

  private emptyRecord() {
    return { visitDate: today(), diagnosis: '', notes: '' };
  }

  private emptyTreatment() {
    return { kind: 'Vaccine' as 'Vaccine' | 'Treatment', name: '', datePerformed: today(), nextDueDate: '', notes: '' };
  }

  // חישוב גיל החיה מתאריך הלידה, לתצוגה
  age(birthDate: string): string {
    const months = Math.floor((Date.now() - new Date(birthDate).getTime()) / (1000 * 60 * 60 * 24 * 30.44));
    return months < 12 ? `${months} חודשים` : `${Math.floor(months / 12)} שנים`;
  }

  // ----- ביקורים רפואיים -----

  // לחיצה על "עריכה" - ממלאים את הטופס בפרטי הביקור הקיים
  editRecord(record: MedicalRecord): void {
    this.editingRecordId = record.id;
    this.recordForm = { visitDate: toDateInput(record.visitDate), diagnosis: record.diagnosis, notes: record.notes ?? '' };
  }

  cancelEdit(): void {
    this.editingRecordId = null;
    this.recordForm = this.emptyRecord();
  }

  saveRecord(): void {
    this.error.set('');
    const request = this.editingRecordId === null
      ? this.api.addRecord(this.petId, this.recordForm)               // ביקור חדש
      : this.api.updateRecord(this.editingRecordId, this.recordForm); // עדכון ביקור קיים

    request.subscribe({
      next: () => {
        this.cancelEdit();                                                          // מנקים את הטופס
        this.api.getRecords(this.petId).subscribe((list) => this.records.set(list)); // ומרעננים את הרשימה
      },
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // ----- טיפולים וחיסונים -----

  // לחיצה על "עריכה" בשורה של טיפול - ממלאים את הטופס בפרטים הקיימים (למשל כדי לעדכן את המועד הבא)
  editTreatment(t: Treatment): void {
    this.editingTreatmentId = t.id;
    this.treatmentForm = {
      kind: t.kind as 'Vaccine' | 'Treatment',
      name: t.name,
      datePerformed: toDateInput(t.datePerformed),
      nextDueDate: t.nextDueDate ? toDateInput(t.nextDueDate) : '',
      notes: t.notes ?? '',
    };
  }

  cancelTreatmentEdit(): void {
    this.editingTreatmentId = null;
    this.treatmentForm = this.emptyTreatment();
  }

  saveTreatment(): void {
    this.error.set('');
    const data = { ...this.treatmentForm, nextDueDate: this.treatmentForm.nextDueDate || undefined };
    const request = this.editingTreatmentId === null
      ? this.api.addTreatment(this.petId, data)                     // טיפול חדש
      : this.api.updateTreatment(this.editingTreatmentId, data);    // עדכון טיפול קיים

    request.subscribe({
      next: () => {
        this.cancelTreatmentEdit();                                                         // מנקים את הטופס
        this.api.getTreatments(this.petId).subscribe((list) => this.treatments.set(list));  // ומרעננים את הרשימה
      },
      error: (err) => this.error.set(errorMessage(err)),
    });
  }

  // ----- מחיקת החיה -----

  deletePet(): void {
    if (!confirm('למחוק את חיית המחמד? התורים והתיק הרפואי שלה יימחקו גם הם.')) return;

    this.api.deletePet(this.petId).subscribe({
      next: () => this.router.navigate(['/']),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
