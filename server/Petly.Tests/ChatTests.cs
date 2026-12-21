using Petly.BLL;
using Petly.BLL.Services;

namespace Petly.Tests;

// בדיקות יחידה למודול ה-AI: טיפול בתשובות ובשגיאות תקשורת.
// במקום השירות האמיתי משתמשים ב"שירות מזויף", כך שהבדיקות לא תלויות באינטרנט ולא עולות כסף.
public class ChatTests
{
    // שירות AI מזויף: מחזיר תשובה קבועה, או זורק שגיאה אם ביקשנו לדמות תקלה
    private class FakeAiClient : IAiClient
    {
        public bool ShouldFail { get; set; }                  // לדמות שירות לא זמין?
        public string? ReceivedSystemPrompt { get; private set; }   // מה ChatService שלח אלינו

        public Task<string> AskAsync(string systemPrompt, List<ChatMessageDto> messages)
        {
            ReceivedSystemPrompt = systemPrompt;
            if (ShouldFail)
                throw new HttpRequestException("אין חיבור");
            return Task.FromResult("תשובה לדוגמה");
        }
    }

    // בונה בקשת צ'אט עם הודעת משתמש אחת
    private static ChatRequest Ask(string text) => new()
    {
        Messages = { new ChatMessageDto { Role = "user", Content = text } }
    };

    [Fact]   // שאלה רגילה מקבלת תשובה, וההנחיות הקבועות נשלחות ל-AI
    public async Task Send_ReturnsReply_AndUsesFixedInstructions()
    {
        var ai = new FakeAiClient();

        var response = await new ChatService(ai).SendAsync(Ask("כמה פעמים ביום להאכיל גור?"));

        Assert.Equal("תשובה לדוגמה", response.Reply);
        Assert.False(response.IsEmergency);
        Assert.Equal(ChatService.SystemPrompt, ai.ReceivedSystemPrompt);
    }

    [Fact]   // הודעה שמתארת מצב חירום מסומנת, כדי שהלקוח יציג הפניה לטיפול דחוף
    public async Task Send_EmergencyMessage_IsFlagged()
    {
        var response = await new ChatService(new FakeAiClient()).SendAsync(Ask("הכלב שלי מדמם ולא מגיב"));

        Assert.True(response.IsEmergency);
    }

    [Fact]   // תקלת תקשורת מול שירות ה-AI הופכת לשגיאה ברורה (503) ולא מפילה את השרת
    public async Task Send_WhenAiFails_ThrowsServiceUnavailable()
    {
        var service = new ChatService(new FakeAiClient { ShouldFail = true });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.SendAsync(Ask("שלום")));

        Assert.Equal(503, ex.StatusCode);
    }

    [Fact]   // הודעה ריקה נדחית עוד לפני הפנייה ל-AI
    public async Task Send_EmptyMessage_ThrowsBadRequest()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => new ChatService(new FakeAiClient()).SendAsync(Ask("  ")));

        Assert.Equal(400, ex.StatusCode);
    }

    [Theory]   // זיהוי מילות חירום
    [InlineData("החתול בלע משהו ויש חשד להרעלה", true)]
    [InlineData("יש לו קושי בנשימה", true)]
    [InlineData("איזה אוכל מתאים לחתול מבוגר?", false)]
    public void IsEmergency_DetectsKeywords(string text, bool expected)
    {
        Assert.Equal(expected, ChatService.IsEmergency(text));
    }
}
