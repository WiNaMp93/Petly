import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth.interceptor';

// ההגדרות הכלליות של האפליקציה
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),                    // רישום שגיאות לא צפויות ל-console
    provideRouter(routes),                                   // הפעלת הניווט בין המסכים
    provideHttpClient(withInterceptors([authInterceptor])),  // HttpClient לקריאות לשרת + ה-Interceptor שמצרף את הטוקן
  ],
};
