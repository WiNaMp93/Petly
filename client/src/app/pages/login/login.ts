import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/utils';

// מסך התחברות
@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],   // FormsModule מאפשר להשתמש ב-ngModel בטופס
  templateUrl: './login.html',
})
export class Login {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);

  email = '';                 // שדות הטופס - מקושרים ל-HTML עם ngModel
  password = '';
  error = signal('');         // הודעת שגיאה להצגה (ריק = אין שגיאה)
  loading = signal(false);    // האם ממתינים לתשובה מהשרת (כדי לנטרל את הכפתור)

  submit(): void {
    this.error.set('');
    this.loading.set(true);

    this.api.login(this.email, this.password).subscribe({
      next: (response) => {                 // ההתחברות הצליחה
        this.auth.setSession(response);     // שומרים את הטוקן ואת פרטי המשתמש
        this.router.navigate(['/']);        // עוברים לדף הבית (ה-Guard יפנה לפי התפקיד)
      },
      error: (err) => {                     // ההתחברות נכשלה
        this.error.set(errorMessage(err));
        this.loading.set(false);
      },
    });
  }
}
