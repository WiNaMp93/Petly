import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage, toDateInput, today } from '../../core/utils';

// טופס הוספה / עריכה של חיית מחמד. אותו מסך משמש לשני המקרים:
// בכתובת /pets/new מוסיפים חיה חדשה, ובכתובת /pets/5/edit עורכים חיה קיימת.
@Component({
  selector: 'app-pet-form',
  imports: [FormsModule],
  templateUrl: './pet-form.html',
})
export class PetForm {
  private api = inject(ApiService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  // מזהה החיה מהכתובת. null = מצב הוספה.
  petId: number | null = this.route.snapshot.paramMap.get('id') ? Number(this.route.snapshot.paramMap.get('id')) : null;

  maxDate = today();   // אי אפשר לבחור תאריך לידה עתידי

  // שדות הטופס
  form = { name: '', species: '', breed: '', gender: '', birthDate: '', weightKg: null as number | null, allergies: '' };
  image = signal<string | null>(null);   // התמונה שנבחרה (כ-data URL), גם לתצוגה מקדימה
  loaded = signal(false);                // האם הנתונים נטענו (במצב עריכה)
  error = signal('');
  saving = signal(false);

  constructor() {
    if (this.petId === null) {
      this.loaded.set(true);   // מצב הוספה - אין מה לטעון
      return;
    }

    // מצב עריכה - טוענים את הפרטים הקיימים וממלאים בהם את הטופס
    this.api.getPet(this.petId).subscribe((pet) => {
      this.form = {
        name: pet.name,
        species: pet.species,
        breed: pet.breed ?? '',
        gender: pet.gender ?? '',
        birthDate: toDateInput(pet.birthDate),
        weightKg: pet.weightKg ?? null,
        allergies: pet.allergies ?? '',
      };
      this.image.set(pet.imageData ?? null);
      this.loaded.set(true);
    });
  }

  // המשתמש בחר קובץ תמונה: קוראים אותו והופכים לטקסט (data URL) שאפשר לשלוח לשרת ב-JSON
  onImageSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;

    if (file.size > 1_000_000) {   // בדיקת גודל בצד הלקוח (יש בדיקה נוספת בשרת)
      this.error.set('התמונה גדולה מדי (עד 1MB)');
      return;
    }

    const reader = new FileReader();
    reader.onload = () => this.image.set(reader.result as string);   // נקרא כשהקריאה מסתיימת
    reader.readAsDataURL(file);
  }

  submit(): void {
    this.error.set('');
    this.saving.set(true);

    // בונים את האובייקט לשליחה. שדות ריקים נשלחים כ-undefined (כלומר לא נשלחים).
    const data = {
      name: this.form.name,
      species: this.form.species,
      breed: this.form.breed || undefined,
      gender: this.form.gender || undefined,
      birthDate: this.form.birthDate || undefined,
      weightKg: this.form.weightKg ?? undefined,
      allergies: this.form.allergies || undefined,
      imageData: this.image() ?? undefined,
    };

    // בוחרים בין עדכון להוספה לפי המצב
    const request = this.petId === null ? this.api.addPet(data) : this.api.updatePet(this.petId, data);

    request.subscribe({
      next: (pet) => this.router.navigate(['/pets', pet.id]),   // אחרי שמירה - לפרופיל החיה
      error: (err) => {
        this.error.set(errorMessage(err));
        this.saving.set(false);
      },
    });
  }
}
