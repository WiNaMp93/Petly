import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';

// הקומפוננטה הראשית: המסגרת של האתר - סרגל ניווט עליון, ומתחתיו המסך הנוכחי
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
})
export class App {
  private router = inject(Router);
  auth = inject(AuthService);   // ה-HTML משתמש בו כדי לדעת מי מחובר ואילו קישורים להציג

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
