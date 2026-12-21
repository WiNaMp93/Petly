import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Appointment, Pet, Treatment } from '../../models';

// המסך הראשי האישי של בעל חיית מחמד: החיות שלו, התורים הקרובים והחיסונים המתקרבים
@Component({
  selector: 'app-my-pets',
  imports: [RouterLink, DatePipe],   // DatePipe מאפשר לעצב תאריכים ב-HTML
  templateUrl: './my-pets.html',
})
export class MyPets {
  private api = inject(ApiService);
  auth = inject(AuthService);

  pets = signal<Pet[]>([]);                  // החיות שלי
  appointments = signal<Appointment[]>([]);  // התורים העתידיים שלי
  upcoming = signal<Treatment[]>([]);        // חיסונים וטיפולים שהמועד שלהם מתקרב

  // הבנאי רץ כשהמסך נפתח - טוענים את שלושת סוגי הנתונים מהשרת
  constructor() {
    this.api.getPets().subscribe((pets) => this.pets.set(pets));

    this.api.getAppointments({ status: 'Scheduled' }).subscribe((list) => {
      const now = new Date();
      this.appointments.set(list.filter((a) => new Date(a.start) > now));   // רק תורים שעוד לא עברו
    });

    this.api.getUpcomingTreatments().subscribe((list) => this.upcoming.set(list));
  }
}
