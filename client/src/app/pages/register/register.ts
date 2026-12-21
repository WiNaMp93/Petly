import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/utils';

// מסך הרשמה של בעל חיית מחמד חדש
@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
})
export class Register {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);

  form = { fullName: '', email: '', phone: '', password: '' };   // שדות הטופס
  error = signal('');
  loading = signal(false);

  submit(): void {
    this.error.set('');
    this.loading.set(true);

    this.api.register(this.form).subscribe({
      next: (response) => {
        this.auth.setSession(response);   // אחרי הרשמה המשתמש כבר מחובר
        this.router.navigate(['/']);
      },
      error: (err) => {                   // למשל: האימייל כבר רשום
        this.error.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }
}
