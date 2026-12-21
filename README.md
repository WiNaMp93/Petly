# Petly – החבר הדיגיטלי לבריאות חיית המחמד שלך

מערכת Web לניהול מרפאה וטרינרית: חיות מחמד, תיקים רפואיים, חיסונים וטיפולים, וטרינרים ושעות עבודה, קביעת תורים, צ'אטבוט AI ולוח בקרה למנהל.

## ארכיטקטורה – שלוש שכבות (Three-Tier)

```
Angular (client/)                    שכבת התצוגה – Presentation Layer
      │  REST API + JWT (HTTPS)
      ▼
Petly.Api  (Controllers)             קבלת בקשות HTTP, אימות, הרשאות לפי תפקיד
      ▼
Petly.BLL  (Services)                שכבת הלוגיקה העסקית – Business Logic Layer
      ▼
Petly.DAL  (EF Core DbContext)       שכבת הגישה לנתונים – Data Access Layer
      ▼
SQL Server
```

כל שכבה מכירה רק את השכבה שמתחתיה: ה‑Controllers לא ניגשים למסד הנתונים, והשירותים לא מכירים HTTP.

## מבנה התיקיות

| תיקייה | תוכן |
|---|---|
| `server/Petly.DAL` | הישויות (`Entities/`) ו‑`PetlyDbContext` – הטבלאות והקשרים ביניהן |
| `server/Petly.BLL` | השירותים (`Services/`), ה‑DTOs (`Dtos.cs`), נתוני התחלה (`DbSeeder.cs`) |
| `server/Petly.Api` | `Program.cs` (הגדרות השרת), ה‑Controllers, טיפול מרוכז בשגיאות |
| `server/Petly.Tests` | בדיקות יחידה (xUnit) |
| `client/src/app/core` | שירות ה‑API, התחברות, Interceptor, Guards |
| `client/src/app/pages` | המסכים – תיקייה לכל מסך (קובץ `.ts` + קובץ `.html`) |
| `docs` | תיעוד: תרשים מסד הנתונים (ERD), תיעוד טכני, תסריט הדגמה וצילומי מסך |

### המודולים מהצעת הפרויקט והיכן הם ממומשים

| מודול | צד שרת (BLL) | צד לקוח (pages) |
|---|---|---|
| משתמשים והרשאות | `AuthService`, `UserService` | `login`, `register`, `profile`, `manage-users` |
| בעלי חיות וחיות מחמד | `PetService` | `my-pets`, `pet-form`, `pet-profile`, `pet-list` |
| תיקים רפואיים, חיסונים וטיפולים | `MedicalService` | `pet-profile` |
| וטרינרים, שעות עבודה וחסימות | `VetService` | `manage-vets`, `schedule` |
| תורים + אלגוריתם הזמינות | `AppointmentService` | `book-appointment`, `appointments` |
| צ'אטבוט AI | `ChatService` | `chat` |
| דוחות וסטטיסטיקות | `ReportService` | `dashboard` |
| גיבוי מסד הנתונים | `BackupService` (+ `BackupBackgroundService` ב‑Api) | `dashboard` |

אלגוריתם הזמינות (סעיף 8 בהצעה) נמצא ב‑`AppointmentService.CalculateFreeSlots`, והבדיקה הנוספת בשרת לפני שמירת התור – ב‑`AppointmentService.BookAsync`.

## הרצה

דרישות: ‎.NET 8 SDK, ‏Node.js 22 ומעלה, ‏SQL Server Express.
מחרוזת החיבור ב‑`appsettings.json` מוגדרת ל‑`.\SQLEXPRESS`. עם LocalDB (מגיע עם Visual Studio) משנים אותה ל‑`Server=(localdb)\\MSSQLLocalDB;...`.

**1. השרת**

```bash
cd server/Petly.Api
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

השרת עולה בכתובת `https://localhost:7031` (Swagger: `https://localhost:7031/swagger`).
בהרצה הראשונה מסד הנתונים והטבלאות נוצרים אוטומטית. מחרוזת החיבור נמצאת ב‑`appsettings.json`.

אין SQL Server? אפשר להריץ עם מסד נתונים בזיכרון (הנתונים נמחקים כשהשרת נסגר): לשנות ב‑`appsettings.json` את `UseInMemoryDatabase` ל‑`true`.

**2. הלקוח**

```bash
cd client
npm install
npm start
```

האתר עולה בכתובת `http://localhost:4200`. בקשות ל‑`/api` מועברות לשרת (ראו `proxy.conf.json`).

**3. בדיקות יחידה**

```bash
cd server
dotnet test
```

## העברת המערכת למחשב אחר בלי התקנות

לחיצה כפולה על `publish.bat` (במחשב שבו הפרויקט כבר עובד) יוצרת תיקייה בשם `publish`.
התיקייה כוללת את השרת, את האתר ואת ‎.NET עצמו, כך שבמחשב היעד לא צריך להתקין ‎.NET או Node.js.

במחשב היעד: לחיצה כפולה על `Start-Petly.bat` שבתוך התיקייה. האתר נפתח בכתובת `http://localhost:5000`.

מסד הנתונים: כברירת מחדל המערכת מתחברת ל‑SQL Server לפי `appsettings.json` שבתיקייה.
במחשב בלי SQL Server משנים שם את `UseInMemoryDatabase` ל‑`true` (הנתונים נמחקים בכל סגירה).

## משתמשים לדוגמה (נוצרים אוטומטית בסביבת פיתוח)

| תפקיד | אימייל | סיסמה |
|---|---|---|
| מנהל | admin@petly.local | Admin123! |
| וטרינר | vet@petly.local | Vet123! |
| בעל חיית מחמד | owner@petly.local | Owner123! |

## הפעלת הצ'אטבוט

הצ'אטבוט משתמש ב‑Claude API. המפתח נשמר בצד השרת בלבד ולא נכנס לקוד:

```bash
cd server/Petly.Api
dotnet user-secrets init
dotnet user-secrets set "Ai:ApiKey" "המפתח-שלכם"
```

בלי מפתח המערכת עובדת כרגיל, והצ'אט מציג הודעה ששירות ה‑AI אינו זמין.

## גיבוי מסד הנתונים

השרת מגבה את מסד הנתונים אוטומטית: דקה אחרי שהוא עולה, ואחר כך כל 24 שעות (`Backup:IntervalHours` ב‑`appsettings.json`, ‏`0` מכבה).
המנהל יכול לגבות גם ידנית בכפתור "גיבוי עכשיו" בלוח הבקרה. נוצר קובץ אחד לכל יום, ‏`PetlyDb_yyyy-MM-dd.bak`,
בתיקיית הגיבויים של SQL Server (ב‑SQL Server Express בדרך כלל `C:\Program Files\Microsoft SQL Server\MSSQL16.SQLEXPRESS\MSSQL\Backup`).
שחזור: ב‑SSMS, קליק ימני על Databases ← Restore Database ← Device ← בוחרים את הקובץ.
במצב "מסד נתונים בזיכרון" (`UseInMemoryDatabase`) אין גיבוי.

## בדיקות

```bash
cd server
dotnet test
```

48 בדיקות יחידה, לפי טבלת הבדיקות בסעיף 13 בהצעה. הפירוט ב‑`docs/technical-documentation.md`.

## לפני העלאה לסביבת אירוח

- להחליף את `Jwt:Key` ואת סיסמת המנהל שב‑`appsettings.json` (למשל דרך user-secrets או משתני סביבה).
- לעדכן את טלפון המרפאה ב‑`client/src/app/core/utils.ts` ‏(`CLINIC_PHONE`).
