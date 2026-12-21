@echo off
chcp 65001 >nul
rem ============================================================
rem  יוצר תיקיית "publish" שאפשר להעביר למחשב אחר ולהריץ בה את
rem  המערכת בלי להתקין .NET ובלי Node.js.
rem  מריצים את הקובץ הזה פעם אחת, במחשב שבו הפרויקט כבר עובד.
rem ============================================================

rem עוברים לתיקייה שבה נמצא הקובץ הזה (שורש הפרויקט)
cd /d "%~dp0"

rem 1. בניית האתר (Angular) לקבצים סטטיים
cd client
call npm install || goto :error
call npm run build || goto :error
cd ..

rem 2. בניית השרת כקובץ exe שכולל בתוכו את .NET (self-contained)
if exist publish rmdir /s /q publish
dotnet publish server\Petly.Api -c Release -r win-x64 --self-contained true -o publish || goto :error

rem 3. העתקת קובצי האתר לתיקייה wwwroot - משם השרת מגיש אותם
xcopy /E /I /Y client\dist\client\browser publish\wwwroot >nul || goto :error

rem 4. העתקת קובץ ההפעלה
copy /Y Start-Petly.bat publish\ >nul

echo.
echo הסתיים בהצלחה. התיקייה "publish" מוכנה להעברה.
pause
exit /b 0

:error
echo.
echo הבנייה נכשלה - ראו את השגיאה למעלה.
pause
exit /b 1
