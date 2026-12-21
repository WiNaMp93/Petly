import { HttpErrorResponse } from '@angular/common/http';

// פונקציות עזר קטנות שמשמשות כמה מסכים

// פרטי המרפאה שמוצגים בצ'אט במצב חירום - יש להחליף למספר האמיתי
export const CLINIC_PHONE = '08-0000000';

// שמות ימי השבוע; המיקום במערך תואם למספר היום (0 = ראשון)
export const DAY_NAMES = ['ראשון', 'שני', 'שלישי', 'רביעי', 'חמישי', 'שישי', 'שבת'];

// תרגום סטטוס התור לעברית
export const STATUS_LABELS: Record<string, string> = {
  Scheduled: 'נקבע',
  Cancelled: 'בוטל',
  Completed: 'התקיים',
};

// מחלץ הודעת שגיאה מתשובת השרת. השרת תמיד מחזיר שגיאות במבנה { message: "..." }.
export function errorMessage(err: HttpErrorResponse): string {
  if (err.status === 0) return 'אין תקשורת עם השרת. בדקו את החיבור ונסו שוב';   // השרת לא ענה בכלל
  if (err.status === 429) return 'נשלחו יותר מדי בקשות. נסו שוב בעוד דקה';       // הגבלת קצב
  return err.error?.message ?? 'אירעה שגיאה. נסו שוב';
}

// הופך תאריך לטקסט בפורמט YYYY-MM-DD - הפורמט ששדה <input type="date"> מבין
export function toDateInput(value: string | Date | undefined): string {
  if (!value) return '';
  const d = new Date(value);
  const month = String(d.getMonth() + 1).padStart(2, '0');   // החודשים ב-JavaScript מתחילים מ-0
  const day = String(d.getDate()).padStart(2, '0');
  return `${d.getFullYear()}-${month}-${day}`;
}

// התאריך של היום בפורמט YYYY-MM-DD
export function today(): string {
  return toDateInput(new Date());
}
