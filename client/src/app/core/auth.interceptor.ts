import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

// Interceptor = קוד שרץ על כל בקשת HTTP שיוצאת מהאפליקציה ועל כל תשובה שחוזרת.
// כך לא צריך לזכור לצרף את הטוקן ידנית בכל קריאה לשרת.
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  // 1. אם יש טוקן - מצרפים אותו לכותרת Authorization. השרת מזהה לפיו את המשתמש.
  const token = auth.token();
  if (token) {
    req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  }

  // 2. שולחים את הבקשה, ובודקים אם חזרה שגיאה
  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      // 401 = הטוקן חסר או שפג תוקפו. מנתקים ומעבירים למסך ההתחברות.
      // (חוץ מבקשת ההתחברות עצמה - שם 401 פירושו פשוט "סיסמה שגויה")
      if (err.status === 401 && !req.url.includes('/auth/')) {
        auth.logout();
        router.navigate(['/login']);
      }
      return throwError(() => err);   // מעבירים את השגיאה הלאה, למסך שביצע את הבקשה
    }),
  );
};
