import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { CLINIC_PHONE, errorMessage } from '../../core/utils';
import { ChatMessage } from '../../models';

// מסך הצ'אטבוט. הדפדפן מדבר רק עם השרת שלנו; השרת הוא שפונה לשירות ה-AI החיצוני.
@Component({
  selector: 'app-chat',
  imports: [FormsModule, RouterLink],
  templateUrl: './chat.html',
})
export class Chat {
  private api = inject(ApiService);

  clinicPhone = CLINIC_PHONE;
  messages = signal<ChatMessage[]>([]);   // כל ההודעות בשיחה (נשמרות רק בזיכרון הדפדפן)
  text = '';                              // ההודעה שהמשתמש מקליד כרגע
  sending = signal(false);                // האם ממתינים לתשובת הבוט
  emergency = signal(false);              // האם זוהה מצב חירום - מציג התראה בולטת
  error = signal('');
  lastFailed = signal(false);             // האם השליחה האחרונה נכשלה - מציג כפתור "נסו שוב"

  send(): void {
    const content = this.text.trim();
    if (!content || this.sending()) return;

    this.messages.update((list) => [...list, { role: 'user', content }]);   // מציגים מיד את הודעת המשתמש
    this.text = '';
    this.askServer();
  }

  // שולח את השיחה לשרת. מופרד מ-send כדי שגם "נסו שוב" יוכל לקרוא לו.
  askServer(): void {
    this.sending.set(true);
    this.error.set('');
    this.lastFailed.set(false);

    // שולחים את כל השיחה, כדי שלבוט יהיה ההקשר של ההודעות הקודמות
    this.api.sendChat(this.messages()).subscribe({
      next: (response) => {
        this.messages.update((list) => [...list, { role: 'assistant', content: response.reply }]);
        if (response.isEmergency) this.emergency.set(true);
        this.sending.set(false);
      },
      error: (err) => {
        // שירות ה-AI לא זמין: מציגים הודעה ומאפשרים לנסות שוב (הודעת המשתמש נשארת בשיחה)
        this.error.set(errorMessage(err));
        this.lastFailed.set(true);
        this.sending.set(false);
      },
    });
  }
}
