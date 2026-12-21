import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/utils';

// עדכון הפרטים האישיים ופרטי הקשר של המשתמש המחובר
@Component({
  selector: 'app-profile',
  imports: [FormsModule],
  templateUrl: './profile.html',
})
export class Profile {
  private api = inject(ApiService);
  auth = inject(AuthService);

  // ממלאים את הטופס בפרטים הנוכחיים של המשתמש
  form = {
    fullName: this.auth.user()?.fullName ?? '',
    phone: this.auth.user()?.phone ?? '',
    address: this.auth.user()?.address ?? '',
  };
  message = signal('');   // הודעת הצלחה
  error = signal('');

  save(): void {
    this.message.set('');
    this.error.set('');

    this.api.updateMe(this.form).subscribe({
      next: (user) => {
        this.auth.updateUser(user);   // מעדכנים גם את השם שמוצג בסרגל העליון
        this.message.set('הפרטים נשמרו');
      },
      error: (err) => this.error.set(errorMessage(err)),
    });
  }
}
