import { Injectable, computed, signal } from '@angular/core';
import { AuthResponse, User } from '../models';

// שירות שמחזיק את מצב ההתחברות: מי המשתמש המחובר ומה הטוקן שלו.
// providedIn: 'root' = מופע אחד משותף לכל האפליקציה.
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly storageKey = 'petly-auth';   // המפתח שתחתיו שומרים ב-localStorage

  // signal = משתנה ש-Angular "עוקב" אחריו: כשהערך משתנה, המסכים שמציגים אותו מתעדכנים לבד.
  // הערך ההתחלתי נטען מ-localStorage כדי שהמשתמש יישאר מחובר גם אחרי רענון הדף.
  private readonly auth = signal<AuthResponse | null>(this.load());

  // computed = ערך שמחושב מתוך signal אחר ומתעדכן אוטומטית
  readonly user = computed<User | null>(() => this.auth()?.user ?? null);   // המשתמש המחובר (או null)
  readonly token = computed(() => this.auth()?.token ?? null);              // הטוקן (או null)
  readonly role = computed(() => this.user()?.role ?? null);                // התפקיד (או null)

  // שמירת פרטי ההתחברות אחרי login / register מוצלח
  setSession(response: AuthResponse): void {
    localStorage.setItem(this.storageKey, JSON.stringify(response));
    this.auth.set(response);
  }

  // עדכון פרטי המשתמש (אחרי עריכת פרופיל) בלי לשנות את הטוקן
  updateUser(user: User): void {
    const current = this.auth();
    if (current) this.setSession({ ...current, user });
  }

  // התנתקות: מוחקים את הטוקן מהזיכרון ומהדפדפן
  logout(): void {
    localStorage.removeItem(this.storageKey);
    this.auth.set(null);
  }

  // קריאת פרטי ההתחברות השמורים (אם יש)
  private load(): AuthResponse | null {
    try {
      const saved = localStorage.getItem(this.storageKey);
      return saved ? JSON.parse(saved) : null;
    } catch {
      return null;   // אם המידע השמור פגום - מתייחסים כאילו לא מחוברים
    }
  }
}
