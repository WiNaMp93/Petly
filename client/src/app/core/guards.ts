import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from '../models';
import { AuthService } from './auth.service';

// Guards = "שומרים" שרצים לפני כניסה למסך ומחליטים אם מותר להיכנס.
// חשוב: זו הגנה לנוחות המשתמש בלבד. האבטחה האמיתית נעשית בשרת, שבודק הרשאות בכל בקשה.

// דף הבית של כל תפקיד
function homeOf(role: Role): string {
  if (role === 'Admin') return '/dashboard';     // מנהל - לוח הבקרה
  if (role === 'Vet') return '/appointments';    // וטרינר - יומן התורים
  return '/my-pets';                             // בעל חיה - החיות שלי
}

// מאפשר כניסה למסך רק למשתמש מחובר שהתפקיד שלו ברשימה.
// שימוש: canActivate: [roleGuard('Admin')]. בלי פרמטרים = כל משתמש מחובר.
export function roleGuard(...allowed: Role[]): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const role = auth.role();

    if (!role) return router.parseUrl('/login');                                   // לא מחובר - למסך ההתחברות
    if (allowed.length > 0 && !allowed.includes(role)) return router.parseUrl(homeOf(role));   // אין הרשאה - לדף הבית שלו
    return true;                                                                   // מותר להיכנס
  };
}

// לכתובת הראשית של האתר: מפנה כל משתמש לדף הבית המתאים לתפקיד שלו
export const homeRedirectGuard: CanActivateFn = () => {
  const role = inject(AuthService).role();
  return inject(Router).parseUrl(role ? homeOf(role) : '/login');
};
