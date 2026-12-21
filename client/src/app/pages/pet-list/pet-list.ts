import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { Pet } from '../../models';

// רשימת כל חיות המחמד במרפאה (לווטרינר ולמנהל), עם חיפוש. מכאן נכנסים לתיק הרפואי.
@Component({
  selector: 'app-pet-list',
  imports: [FormsModule, RouterLink],
  templateUrl: './pet-list.html',
})
export class PetList {
  private api = inject(ApiService);

  search = '';                 // טקסט החיפוש
  pets = signal<Pet[]>([]);    // תוצאות החיפוש

  constructor() {
    this.load();
  }

  // טעינת הרשימה מהשרת. החיפוש (לפי שם החיה או שם הבעלים) מתבצע בצד השרת.
  load(): void {
    this.api.getPets(this.search).subscribe((pets) => this.pets.set(pets));
  }
}
