# Petly – תיעוד טכני

המסמך מתאר איך המערכת בנויה בפועל, ומקשר כל דרישה מהצעת הפרויקט למקום שבו היא ממומשת בקוד.
אפשר להעתיק ממנו חלקים לספר הפרויקט.

---

## 1. ארכיטקטורה

המערכת בנויה בארכיטקטורת Client-Server ובשלוש שכבות (Three-Tier), כמו שתואר בסעיף 5 בהצעה:

| שכבה | פרויקט | אחריות |
|---|---|---|
| תצוגה (Presentation) | `client` – Angular + TypeScript | מסכים, טפסים, בדיקות תקינות בצד הלקוח, קריאות REST לשרת |
| ממשק API | `server/Petly.Api` – ASP.NET Core Web API | קבלת בקשות HTTP, אימות JWT, הרשאות לפי תפקיד, הגבלת קצב, טיפול מרוכז בשגיאות |
| לוגיקה עסקית (BLL) | `server/Petly.BLL` – C# | השירותים: אלגוריתם הזמינות, בדיקות הרשאה לרמת הרשומה, ניהול טיפולים, צ'אטבוט, דוחות, גיבוי |
| גישה לנתונים (DAL) | `server/Petly.DAL` – Entity Framework Core | הישויות (טבלאות), הקשרים ביניהן, ה-DbContext |
| מסד נתונים | SQL Server | שמירת כל הנתונים |

**כלל התלות:** כל שכבה מכירה רק את השכבה שמתחתיה. ה-Controllers לא ניגשים למסד הנתונים, והשירותים לא מכירים HTTP.
שירות שנכשל זורק `AppException` עם קוד סטטוס והודעה בעברית, וה-`ErrorHandlingMiddleware` הופך אותה לתשובת JSON אחידה: `{ "message": "..." }`.

### מהלך של בקשה – דוגמה: קביעת תור

1. המשתמש בוחר וטרינר, סוג טיפול, תאריך ושעה במסך `book-appointment` (Angular).
2. `ApiService.bookAppointment` שולח `POST /api/appointments`, וה-`authInterceptor` מצרף את טוקן ה-JWT.
3. ASP.NET Core מאמת את הטוקן, ו-`AppointmentsController` מעביר את הבקשה ל-`AppointmentService.BookAsync`.
4. השירות בודק שהחיה שייכת למשתמש, נועל את קטע הבדיקה והשמירה (`SemaphoreSlim`), מחשב מחדש את השעות הפנויות, ושומר דרך `PetlyDbContext`.
5. אם השעה נתפסה בינתיים, חוזרת שגיאה 409 עם ההודעה "השעה שנבחרה כבר אינה פנויה. יש לבחור שעה אחרת".

---

## 2. מסד הנתונים

![ERD](ERD.png)

קובץ המקור של התרשים: `erd.mmd` (Mermaid). אפשר לפתוח ולערוך אותו ב-[mermaid.live](https://mermaid.live).

| טבלה | תוכן | קשרים עיקריים |
|---|---|---|
| `AspNetUsers` | כל המשתמשים: בעלי חיות, וטרינרים ומנהלים. הסיסמה נשמרת כ-Hash בלבד | – |
| `AspNetRoles`, `AspNetUserRoles` | שלושת התפקידים (Owner, Vet, Admin) והשיוך של כל משתמש לתפקיד | רבים-לרבים בין משתמשים לתפקידים |
| `Pets` | חיות המחמד, כולל תמונה (Base64), משקל ואלרגיות | כל חיה שייכת למשתמש אחד (`OwnerId`) |
| `Vets` | פרופיל מקצועי של וטרינר (התמחות, מספר רישיון) | אחד-לאחד עם משתמש (`UserId`) |
| `WorkingHours` | טווחי שעות עבודה לפי יום בשבוע. אפשר כמה טווחים ביום | שייך לווטרינר |
| `TimeBlocks` | הפסקות וחסימות זמן בתאריך מסוים | שייך לווטרינר |
| `TreatmentTypes` | סוגי טיפולים ומשך כל אחד בדקות | – |
| `Appointments` | תורים: חיה, וטרינר, סוג טיפול, התחלה, סיום וסטטוס | אינדקס על (`VetId`, `Start`) לחיפוש מהיר ביומן |
| `MedicalRecords` | ביקורים רפואיים: תאריך, אבחנה והערות | שייך לחיה, נכתב על ידי וטרינר |
| `Treatments` | חיסונים וטיפולים: תאריך ביצוע ומועד מומלץ הבא | שייך לחיה, בוצע על ידי וטרינר |

**הערות תכנון:**
- מחיקת חיה מוחקת גם את התורים והתיק הרפואי שלה (Cascade).
- וטרינר לא נמחק אלא מושבת (`IsActive`), כדי שההיסטוריה הרפואית שהוא כתב תישמר. לכן הקשרים אל `Vets` מוגדרים כ-Restrict.
- מסד הנתונים והטבלאות נוצרים אוטומטית בהרצה הראשונה (`EnsureCreated`), יחד עם התפקידים, חשבון המנהל וסוגי הטיפולים (`DbSeeder`).

---

## 3. ממשק ה-API (REST)

כל הכתובות מתחילות ב-`/api`. חוץ מהרשמה והתחברות, כל בקשה דורשת טוקן JWT בכותרת `Authorization: Bearer ...`.
בסביבת פיתוח אפשר לנסות את כל הכתובות בדף Swagger: `https://localhost:7031/swagger`.

| שיטה | כתובת | מי רשאי | תיאור |
|---|---|---|---|
| POST | `/auth/register` | כולם | הרשמה (מקבל תפקיד "בעל חיית מחמד") |
| POST | `/auth/login` | כולם | התחברות, מחזיר JWT |
| GET / PUT | `/users/me` | מחובר | צפייה ועדכון של הפרטים האישיים |
| GET | `/users` | מנהל | כל המשתמשים |
| PUT | `/users/{id}/active` | מנהל | הפעלה / השבתה של חשבון |
| PUT | `/users/{id}/role` | מנהל | שינוי תפקיד (בעל חיית מחמד ↔ מנהל) |
| GET | `/pets?search=` | מחובר | בעלים: החיות שלו. וטרינר ומנהל: כל החיות, עם חיפוש |
| GET / POST / PUT / DELETE | `/pets`, `/pets/{id}` | בעלים (שלו), וטרינר, מנהל | ניהול חיות מחמד |
| GET / POST | `/pets/{id}/records` | צפייה: לפי הרשאה. הוספה: וטרינר | היסטוריית ביקורים |
| PUT | `/pets/records/{recordId}` | וטרינר | עדכון ביקור |
| GET / POST | `/pets/{id}/treatments` | צפייה: לפי הרשאה. הוספה: וטרינר | טיפולים וחיסונים |
| PUT | `/pets/treatments/{treatmentId}` | וטרינר | עדכון טיפול / חיסון (למשל המועד הבא) |
| GET | `/pets/treatments/upcoming` | מחובר | טיפולים וחיסונים ב-30 הימים הקרובים |
| GET | `/vets`, `/vets/me` | מחובר | רשימת וטרינרים / הפרופיל שלי |
| POST / PUT | `/vets`, `/vets/{id}` | מנהל (עדכון: גם הווטרינר עצמו) | הוספה ועדכון של וטרינר |
| GET / PUT | `/vets/{id}/working-hours` | מנהל או הווטרינר עצמו | שעות עבודה |
| GET / POST / DELETE | `/vets/{id}/blocks`, `/vets/blocks/{blockId}` | מנהל או הווטרינר עצמו | הפסקות וחסימות זמן |
| GET | `/appointments/treatment-types` | מחובר | סוגי טיפולים |
| GET | `/appointments/available?vetId=&date=&treatmentTypeId=` | מחובר | השעות הפנויות (אלגוריתם הזמינות) |
| GET | `/appointments?date=&status=&vetId=` | מחובר | תורים לפי הרשאה |
| POST | `/appointments` | מחובר (בעלים – רק לחיה שלו) | קביעת תור |
| PUT | `/appointments/{id}/reschedule` / `cancel` / `complete` | לפי הרשאה | שינוי מועד, ביטול, סימון שהתקיים |
| POST | `/chat` | מחובר | הודעה לצ'אטבוט (עד 10 בדקה למשתמש) |
| GET | `/reports/dashboard` | מנהל | נתוני לוח הבקרה |
| POST | `/backup` | מנהל | גיבוי מסד הנתונים עכשיו |

---

## 4. אלגוריתם הזמינות (סעיף 8 בהצעה)

ממומש ב-`AppointmentService.CalculateFreeSlots`, פונקציה טהורה (בלי גישה למסד הנתונים), ולכן קל לבדוק אותה בבדיקות יחידה.

**קלט:** שעות העבודה של הווטרינר באותו יום, משך הטיפול, התורים הקיימים (בלי תורים שבוטלו), החסימות באותו תאריך, והשעה הנוכחית.

**שלבים:**
1. עוברים על כל טווח שעות עבודה של אותו יום בשבוע.
2. בכל טווח בודקים שעות התחלה אפשריות בקפיצות של 15 דקות (`SlotStepMinutes`).
3. שעה נחשבת פנויה רק אם הטיפול כולו נגמר לפני סוף הטווח, היא לא בעבר, ואין לה חפיפה עם תור קיים או עם חסימה.
4. חפיפה בין שני פרקי זמן: `start1 < end2 && start2 < end1`.

**הבדיקה הנוספת בשרת (שלבים 8–10 בהצעה):** `BookAsync` ו-`RescheduleAsync` מחשבים את השעות הפנויות מחדש רגע לפני השמירה, בתוך נעילה (`SemaphoreSlim`), כך ששתי בקשות מקבילות לאותה שעה לא יכולות להצליח שתיהן.
בשינוי מועד מתעלמים מהתור עצמו, כדי שאפשר יהיה להזיז תור ברבע שעה.

**הדוגמה מההצעה:** שעות עבודה 09:00–13:00, בדיקה של 30 דקות, ותורים ב-09:00, 10:00 ו-11:00.
התוצאה: 09:30, 10:30, 11:30, 11:45, 12:00, 12:15, 12:30. הבדיקה `ExampleFromProposal_ReturnsOnlyFreeSlots` מוודאת את זה.

---

## 5. אבטחת מידע (סעיף 10 בהצעה)

| דרישה | מימוש |
|---|---|
| ניהול משתמשים, Password Hashing | ASP.NET Core Identity (`UserManager`). הסיסמה נשמרת כ-Hash בלבד. מדיניות: לפחות 6 תווים וספרה |
| JWT Authentication | `AuthService.CreateToken`, טוקן חתום (HMAC-SHA256) ל-8 שעות. מאומת בכל בקשה (`AddJwtBearer`) |
| Role-Based Authorization | `[Authorize(Roles = ...)]` על ה-Controllers. בצד הלקוח, `roleGuard` מסתיר מסכים שאינם שייכים לתפקיד |
| מניעת גישה לתיקים של אחרים | `PetService.GetPetWithAccessCheckAsync`: בעלים מקבל 403 על חיה שאינה שלו. כל פעולה על תיק רפואי, טיפול או תור עוברת דרכה |
| רק וטרינר כותב בתיק הרפואי | `MedicalService.GetVetIdAsync` |
| הגנה מפני SQL Injection | כל השאילתות עוברות דרך EF Core עם פרמטרים, גם פקודת הגיבוי |
| Validation בשני הצדדים | בשרת: DataAnnotations ב-`Dtos.cs` ובדיקות בשירותים. בלקוח: `required`, `min`/`max` בטפסים |
| מפתח ה-AI בצד השרת בלבד | נקרא מ-user-secrets או ממשתנה סביבה ולא נשלח ללקוח |
| הגבלת קצב לשירות חיצוני | `AddRateLimiter`: עד 10 הודעות צ'אט בדקה לכל משתמש (מעבר לזה: 429) |
| HTTPS | `UseHttpsRedirection` ופרופיל `https` בהרצת פיתוח |
| גיבויים תקופתיים | `BackupService` + `BackupBackgroundService` (פעם ביום) + כפתור ידני למנהל |
| חשבון מושבת | לא יכול להתחבר (403) |

---

## 6. הצ'אטבוט

- **שירות:** Claude API דרך ה-SDK הרשמי (`Anthropic` NuGet), מוסתר מאחורי הממשק `IAiClient`, כך שבבדיקות אפשר להחליף אותו בתחליף.
- **הנחיות קבועות** (`ChatService.SystemPrompt`): עונה רק בנושאי טיפול בחיות מחמד, לא מאבחן, לא ממליץ על תרופות או מינונים, ומפנה לווטרינר.
- **זיהוי מצב חירום** בקוד ולא רק במודל: מילות מפתח כמו "דימום", "הרעלה", "לא נושם" (`ChatService.IsEmergency`). במקרה כזה מוצגת הודעת חירום עם טלפון המרפאה.
- **שגיאת שירות:** אם השירות החיצוני לא זמין, השרת מחזיר 503 עם הודעה בעברית, והמסך מציג כפתור "נסו שוב".
- מתחת לצ'אט יש תמיד קישור לקביעת תור וטלפון המרפאה.

---

## 7. דוחות וסטטיסטיקות (סעיף 9 בהצעה)

`ReportService.GetDashboardAsync` מחשב: תורים היום, חיות רשומות, סך התורים, תורים שבוטלו, שיעור ביטולים (`CalculateRate`, בלי חלוקה באפס), חיסונים וטיפולים ב-30 הימים הקרובים, תורים לפי וטרינר והתפלגות סוגי הטיפולים.
הגרפים במסך `dashboard` הם גרפי עמודות ב-CSS: רוחב כל עמודה מחושב ביחס לערך הגדול ביותר.

---

## 8. בדיקות (סעיף 13 בהצעה)

### בדיקות יחידה – 48 בדיקות, כולן עוברות (`cd server && dotnet test`)

| מודול (לפי ההצעה) | נדרש בהצעה | הבדיקות |
|---|---|---|
| משתמשים | אימות נתונים, הרשאות ותפקידים | `Register_CreatesOwner_WithTokenAndHashedPassword`, `Register_DuplicateEmail_ThrowsConflict`, `Register_WeakPassword_ThrowsBadRequest`, `Login_CorrectAndWrongPassword`, `Login_DeactivatedUser_ThrowsForbidden`, `ChangeRole_OwnerToAdmin_TakesEffectOnNextLogin`, `ChangeRole_InvalidCases_ThrowBadRequest`, `ChangeRole_OfVet_ThrowsBadRequest`, `Owner_CannotAccessOtherOwnersPet`, `Owner_CannotBookForOtherOwnersPet`, `Owner_CannotCancelOtherOwnersAppointment` |
| חיות מחמד | תקינות פרטים וקישור לבעלים | `AddPet_IsLinkedToOwner`, `AddPet_FutureBirthDate_ThrowsBadRequest` |
| תיק רפואי | שמירת רשומה ושליפת היסטוריה | `Vet_AddsRecord_OwnerSeesHistory`, `Owner_CannotAddMedicalRecord` |
| חיסונים | חישוב מועד טיפול עתידי | `UpcomingTreatments_ReturnsOnlyNearDueDates`, `IsDueSoon_ChecksThirtyDayWindow` (4 מקרים), `UpdateTreatment_ChangesNextDueDate`, `UpdateTreatment_InvalidCases` |
| וטרינרים | (תהליך: הוספה, עדכון, שעות עבודה) | `CreateVet_HasVetRoleAndDefaultHours`, `SetWorkingHours_InvalidRanges_ThrowBadRequest`, `SetWorkingHours_SplitDay_IsSaved`, `SetWorkingHours_OtherVet_ThrowsForbidden` |
| זמינות | שעות עבודה, הפסקות וחסימות | `ExampleFromProposal_ReturnsOnlyFreeSlots`, `NoWorkingHours_ReturnsEmpty`, `TimeBlock_RemovesSlots`, `LongTreatment_NeedsEnoughRoom`, `PastSlots_AreNotOffered`, `TwoWorkRanges_GapIsNotOffered` |
| תורים | מניעת חפיפות ובדיקת משך הטיפול | `Book_FreeSlot_Succeeds`, `Book_SameSlotTwice_ThrowsConflict`, `Book_PartialOverlap_ThrowsConflict`, `Book_OutsideWorkingHours_ThrowsConflict`, `Cancel_FreesTheSlot`, `Reschedule_MovesAppointment` |
| AI | טיפול בתשובות ובשגיאות תקשורת | `Send_ReturnsReply_AndUsesFixedInstructions`, `Send_EmergencyMessage_IsFlagged`, `Send_WhenAiFails_ThrowsServiceUnavailable`, `Send_EmptyMessage_ThrowsBadRequest`, `IsEmergency_DetectsKeywords` |
| דוחות | חישוב נתונים סטטיסטיים | `CancellationRate_IsCalculatedCorrectly`, `Dashboard_CountsAppointments` |
| גיבוי | – | `Backup_WithoutSqlServer_ThrowsBadRequest` |

### בדיקות תהליכיות (Full Flow)

התהליכים מטבלת ההצעה נבדקו בדפדפן מול המערכת הרצה: הרשמה (כולל אימייל קיים), התחברות נכונה ושגויה, הוספה, עריכה ומחיקה של חיה, הוספה ועריכה של ביקור וחיסון, הוספת וטרינר ושעות עבודה, קביעת תור מהשעות הפנויות, ניסיון לתפוס שעה תפוסה, ביטול תור ושחרור השעה, והרשאות (בעלים לא רואה חיה של בעלים אחר).
תסריט שאפשר לחזור עליו בהדגמה נמצא ב-`demo-script.md`.

**מה לא נבדק בסביבת הפיתוח שלנו ודורש בדיקה לפני ההגשה:**
- שיחה אמיתית מול שירות ה-AI (נדרש מפתח API).
- גיבוי מול SQL Server אמיתי (כפתור "גיבוי עכשיו" בלוח הבקרה).

---

## 9. החלטות פשטות ומגבלות ידועות

- **קפיצות של 15 דקות** בהצגת שעות פנויות. זה מספיק למרפאה, ופשוט יותר מחישוב רציף.
- **`EnsureCreated` במקום Migrations:** מסד הנתונים נוצר אוטומטית. שינוי במבנה הטבלאות אחרי שיש נתונים מחייב מחיקה ויצירה מחדש של המסד, או מעבר ל-Migrations.
- **שינוי תפקיד** נכנס לתוקף בהתחברות הבאה, כי התפקיד שמור בתוך הטוקן. מאותה סיבה, משתמש שהושבת יכול להמשיך לעבוד עם הטוקן הקיים עד שתוקפו יפוג (עד 8 שעות).
- **וטרינרים לא עוברים שינוי תפקיד** ממסך המשתמשים, כי יש להם פרופיל, שעות עבודה ויומן. מוסיפים ומשביתים אותם במסך ניהול הווטרינרים.
- **תמונות** נשמרות כטקסט Base64 בטבלה, בגודל של עד 1MB. זה פשוט, ומתאים למרפאה אחת.
- **תזכורות** לחיסונים מוצגות במערכת (לבעלים, לווטרינר ולמנהל), אבל לא נשלחות במייל או ב-SMS. ההצעה לא דרשה שליחה.
