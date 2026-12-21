@echo off
chcp 65001 >nul
rem הפעלת Petly מתוך תיקיית ההפצה (publish). לחיצה כפולה על הקובץ מפעילה את המערכת.

rem עוברים לתיקייה של הקובץ, כדי שהשרת ימצא את appsettings.json ואת wwwroot
cd /d "%~dp0"

rem מצב פיתוח: יוצר את המשתמשים לדוגמה (וטרינר ובעל חיה) בהרצה הראשונה
set ASPNETCORE_ENVIRONMENT=Development

rem פותחים את הדפדפן בכתובת האתר (אם הדף ריק - לרענן אחרי כמה שניות)
start "" http://localhost:5000

rem מפעילים את השרת. סגירת החלון הזה עוצרת את המערכת.
Petly.Api.exe --urls http://localhost:5000
