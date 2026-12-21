using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Petly.BLL;
using Petly.BLL.Services;

namespace Petly.Api.Controllers;

// צ'אטבוט AI. הדפדפן פונה רק לשרת שלנו, והשרת הוא שפונה לשירות ה-AI (כך המפתח נשאר סודי).
[Route("api/chat")]
public class ChatController : BaseApiController
{
    private readonly ChatService _chat;

    public ChatController(ChatService chat)
    {
        _chat = chat;
    }

    [HttpPost]                      // POST /api/chat - שליחת הודעה וקבלת תשובה
    [EnableRateLimiting("chat")]    // מוגבל ל-10 הודעות בדקה למשתמש (הוגדר ב-Program.cs)
    public Task<ChatResponse> Send(ChatRequest req) => _chat.SendAsync(req);
}
