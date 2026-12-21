using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Configuration;

namespace Petly.BLL.Services;

// ממשק (interface) לשירות ה-AI החיצוני.
// בזכותו ChatService לא תלוי בספק מסוים, ובבדיקות יחידה אפשר להחליף אותו ב"שירות מזויף".
public interface IAiClient
{
    // שולח את השיחה ל-AI ומחזיר את טקסט התשובה
    Task<string> AskAsync(string systemPrompt, List<ChatMessageDto> messages);
}

// המימוש האמיתי: פנייה ל-Claude API דרך ה-SDK הרשמי של Anthropic
public class AnthropicAiClient : IAiClient
{
    private readonly AnthropicClient? _client;   // נשאר null אם לא הוגדר מפתח API
    private readonly string _model;              // שם המודל, מתוך ההגדרות

    public AnthropicAiClient(IConfiguration config)
    {
        // אבטחת מידע: המפתח נשמר בצד השרת בלבד (User Secrets / משתנה סביבה) ולעולם לא נשלח לדפדפן
        var apiKey = config["Ai:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

        _model = config["Ai:Model"] ?? "claude-opus-5-5";

        if (!string.IsNullOrWhiteSpace(apiKey))
            _client = new AnthropicClient { ApiKey = apiKey };
    }

    public async Task<string> AskAsync(string systemPrompt, List<ChatMessageDto> messages)
    {
        if (_client == null)
            throw new InvalidOperationException("לא הוגדר מפתח API לשירות ה-AI");

        var response = await _client.Messages.Create(new MessageCreateParams
        {
            Model = _model,
            MaxTokens = 16000,                                           // תקרה לאורך התשובה
            System = systemPrompt,                                       // ההנחיות הקבועות לבוט
            OutputConfig = new OutputConfig { Effort = Effort.Low },     // "מאמץ" נמוך = תשובות מהירות, מתאים לצ'אט
            Messages = messages.Select(ToSdkMessage).ToList()            // המרת ההודעות שלנו לפורמט של ה-SDK
        });

        // התשובה מגיעה כרשימת "בלוקים"; לוקחים רק את בלוקי הטקסט ומחברים אותם
        var texts = response.Content.Select(block => block.Value).OfType<TextBlock>().Select(t => t.Text);
        return string.Join("\n", texts);
    }

    // ממיר הודעה אחת לסוג המתאים ב-SDK: הודעת משתמש או הודעת עוזר (הבוט)
    private static MessageParam ToSdkMessage(ChatMessageDto m)
    {
        if (m.Role == "assistant")
            return new AssistantMessageParam { Content = m.Content };
        return new UserMessageParam { Content = m.Content };
    }
}

// מודול צ'אטבוט AI - הלוגיקה העסקית של הצ'אט
public class ChatService
{
    // ההנחיות הקבועות לצ'אטבוט. הן מגבילות את תחום התשובות, כנדרש בהצעת הפרויקט:
    // הבוט לא מאבחן, לא ממליץ על תרופות ולא מחליף בדיקה של וטרינר.
    public const string SystemPrompt = """
        אתה העוזר הדיגיטלי של Petly, מערכת לניהול מרפאה וטרינרית.
        תפקידך לתת לבעלי חיות מחמד מידע כללי והכוונה ראשונית בנושאי טיפול בחיות מחמד.

        כללים שחובה לשמור עליהם:
        - אינך וטרינר. אל תאבחן מחלות ואל תקבע מה הבעיה הרפואית של החיה.
        - אל תמליץ על תרופות, מינונים או טיפול תרופתי כלשהו.
        - הבהר שהמידע כללי בלבד ואינו מחליף בדיקה של וטרינר.
        - אם מתואר מצב שעלול להיות דחוף (קושי בנשימה, דימום, הרעלה, פרכוסים, אובדן הכרה,
          תאונה, נפיחות בבטן וכדומה) - אמור בבירור שיש לפנות מיד לטיפול וטרינרי דחוף.
        - כשמתאים, הצע לקבוע תור במרפאה דרך מסך "קביעת תור" באתר או ליצור קשר עם המרפאה.
        - ענה רק על שאלות שקשורות לחיות מחמד ולמרפאה. על שאלות אחרות השב בנימוס שאינך יכול לעזור בהן.
        - ענה בעברית, בקצרה ובבהירות, בטקסט רגיל בלי סימני עיצוב.
        """;

    // מילות מפתח שמצביעות על מצב חירום אפשרי. הזיהוי נעשה בקוד שלנו (ולא רק ב-AI),
    // כדי שההפניה לטיפול דחוף תוצג תמיד - גם אם שירות ה-AI לא זמין.
    private static readonly string[] EmergencyKeywords =
    {
        "דימום", "מדמם", "לא נושם", "קושי בנשימה", "קשיי נשימה", "מתקשה לנשום", "נחנק", "חנק",
        "הרעלה", "הורעל", "רעל", "בלע", "פרכוס", "מפרכס", "התעלף", "איבד הכרה", "אובדן הכרה",
        "לא מגיב", "נדרס", "דריסה", "תאונה", "שבר", "הכשת נחש", "הכיש", "מכת חום", "בטן נפוחה",
        "חירום", "דחוף", "bleeding", "poison", "seizure", "emergency", "not breathing"
    };

    private const int MaxMessages = 20;         // כמה הודעות אחרונות שולחים ל-AI
    private const int MaxMessageLength = 2000;  // אורך מקסימלי להודעה אחת

    private readonly IAiClient _ai;

    public ChatService(IAiClient ai)
    {
        _ai = ai;
    }

    // מקבל את השיחה עד כה ומחזיר את תשובת הבוט
    public async Task<ChatResponse> SendAsync(ChatRequest req)
    {
        // בדיקות תקינות: חייבת להיות הודעה אחרונה של המשתמש, לא ריקה ולא ארוכה מדי
        var last = req.Messages.LastOrDefault();
        if (last == null || last.Role != "user" || string.IsNullOrWhiteSpace(last.Content))
            throw AppException.BadRequest("יש לכתוב הודעה");
        if (req.Messages.Any(m => m.Content.Length > MaxMessageLength))
            throw AppException.BadRequest($"ההודעה ארוכה מדי (עד {MaxMessageLength} תווים)");

        // שולחים רק את ההודעות האחרונות, והראשונה חייבת להיות של המשתמש (דרישה של ה-API)
        var recent = req.Messages.TakeLast(MaxMessages).SkipWhile(m => m.Role != "user").ToList();

        bool isEmergency = IsEmergency(last.Content);

        try
        {
            string reply = await _ai.AskAsync(SystemPrompt, recent);
            if (string.IsNullOrWhiteSpace(reply))
                throw new InvalidOperationException("התקבלה תשובה ריקה משירות ה-AI");

            return new ChatResponse { Reply = reply, IsEmergency = isEmergency };
        }
        catch (Exception)
        {
            // כל תקלה מול השירות החיצוני (אין רשת, אין מפתח, עומס...) הופכת להודעה ברורה למשתמש.
            // במצב חירום ההודעה כוללת בכל זאת את ההפניה לטיפול דחוף.
            string message = "שירות ה-AI אינו זמין כרגע. אפשר לנסות שוב בעוד כמה רגעים.";
            if (isEmergency)
                message = "ייתכן שמדובר במצב חירום - יש לפנות מיד לטיפול וטרינרי דחוף! " + message;

            throw new AppException(503, message);   // 503 = השירות אינו זמין
        }
    }

    // האם ההודעה מכילה אחת ממילות החירום?
    public static bool IsEmergency(string text)
    {
        return EmergencyKeywords.Any(keyword => text.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}
