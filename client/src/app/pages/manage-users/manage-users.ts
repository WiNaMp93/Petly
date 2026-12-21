import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/utils';
import { User } from '../../models';

// ניהול משתמשים (מנהל): צפייה בכל המשתמשים, שינוי תפקיד, והפעלה / השבתה של חשבונות
@Component({
  selector: 'app-manage-users',
  imports: [FormsModule],
  templateUrl: './manage-users.html',
})
export class ManageUsers {
  private api = inject(ApiService);
  myId = inject(AuthService).user()?.id;   // כדי לא להציג כפתור השבתה על החשבון של המנהל עצמו

  users = signal<User[]>([]);
  error = signal('');
  message = signal('');   // הודעת הצלחה

  // תרגום שמות התפקידים לעברית
  roleLabels: Record<string, string> = { Owner: 'בעל חיית מחמד', Vet: 'וטרינר', Admin: 'מנהל' };

  constructor() {
    this.load();
  }

  private load(): void {
    this.api.getUsers().subscribe((list) => this.users.set(list));
  }

  // שינוי תפקיד בין "בעל חיית מחמד" ל"מנהל". וטרינרים מנוהלים במסך ניהול וטרינרים.
  changeRole(user: User, role: string): void {
    this.error.set('');
    this.message.set('');
    if (!confirm(`לשנות את התפקיד של ${user.fullName} ל"${this.roleLabels[role]}"?`)) {
      this.load();   // המשתמש התחרט - מחזירים את הבחירה ברשימה לתפקיד הקודם
      return;
    }
    this.api.changeUserRole(user.id, role).subscribe({
      next: () => {
        this.message.set('התפקיד עודכן. השינוי ייכנס לתוקף בהתחברות הבאה של המשתמש.');
        this.load();
      },
      error: (err) => {
        this.error.set(errorMessage(err));
        this.load();
      },
    });
  }

  toggleActive(user: User): void {
    this.error.set('');
    this.message.set('');
    this.api.setUserActive(user.id, !user.isActive).subscribe({
      next: () => this.load(),
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
