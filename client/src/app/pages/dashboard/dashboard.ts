import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/utils';
import { Dashboard as DashboardData, NameCount, Treatment } from '../../models';

// לוח הבקרה של מנהל המרפאה: נתונים סטטיסטיים וגרפים
@Component({
  selector: 'app-dashboard',
  imports: [DatePipe],
  templateUrl: './dashboard.html',
})
export class Dashboard {
  private api = inject(ApiService);

  data = signal<DashboardData | null>(null);   // הנתונים המסכמים
  upcoming = signal<Treatment[]>([]);          // פירוט הטיפולים והחיסונים הקרובים
  backupMessage = signal('');                  // תוצאת הגיבוי האחרון
  backupFailed = signal(false);
  backingUp = signal(false);                   // כדי לנטרל את הכפתור בזמן שהגיבוי רץ

  constructor() {
    this.api.getDashboard().subscribe((d) => this.data.set(d));
    this.api.getUpcomingTreatments().subscribe((list) => this.upcoming.set(list));
  }

  // גיבוי ידני של מסד הנתונים (בנוסף לגיבוי האוטומטי היומי שהשרת מבצע לבד)
  backup(): void {
    this.backingUp.set(true);
    this.backupMessage.set('');
    this.api.backupNow().subscribe({
      next: (res) => {
        this.backupFailed.set(false);
        this.backupMessage.set(`הגיבוי נשמר בקובץ ${res.fileName} בתיקיית הגיבויים של SQL Server`);
        this.backingUp.set(false);
      },
      error: (err) => {
        this.backupFailed.set(true);
        this.backupMessage.set(errorMessage(err));
        this.backingUp.set(false);
      },
    });
  }

  // מחשב את רוחב העמודה בגרף באחוזים: הערך הגדול ביותר מקבל 100%, והשאר ביחס אליו
  barWidth(item: NameCount, all: NameCount[]): number {
    const max = Math.max(...all.map((x) => x.count));
    return max === 0 ? 0 : (item.count / max) * 100;
  }
}
