using Petly.BLL.Services;

namespace Petly.Tests;

// בדיקות יחידה לאלגוריתם הזמינות (מודול זמינות: שעות עבודה, הפסקות וחסימות)
public class AvailabilityTests
{
    private static readonly DateTime Day = new(2030, 1, 6);          // תאריך עתידי כלשהו
    private static readonly DateTime Now = new(2030, 1, 1);          // "עכשיו" לצורך הבדיקה - לפני התאריך הנבדק

    // פונקציית עזר: בונה תאריך+שעה ביום הנבדק
    private static DateTime At(int hour, int minute = 0) => Day.AddHours(hour).AddMinutes(minute);

    [Fact]   // הדוגמה מסעיף 8 בהצעת הפרויקט
    public void ExampleFromProposal_ReturnsOnlyFreeSlots()
    {
        var work = new[] { (TimeSpan.FromHours(9), TimeSpan.FromHours(13)) };            // שעות עבודה 09:00-13:00
        var busy = new[] { (At(9), At(9, 30)), (At(10), At(10, 30)), (At(11), At(11, 30)) };   // שלושה תורים קיימים

        var slots = AppointmentService.CalculateFreeSlots(Day, 30, work, busy, Now);     // בדיקה כללית: 30 דקות

        Assert.DoesNotContain(At(9), slots);        // 09:00 תפוס
        Assert.DoesNotContain(At(9, 15), slots);    // 09:15 חופף חלקית לתור של 09:00
        Assert.Contains(At(9, 30), slots);          // 09:30 פנוי
        Assert.DoesNotContain(At(9, 45), slots);    // 09:45 היה נגמר ב-10:15 ומתנגש בתור של 10:00
        Assert.Contains(At(10, 30), slots);
        Assert.Contains(At(12, 30), slots);         // התור האחרון האפשרי: נגמר בדיוק ב-13:00
        Assert.DoesNotContain(At(12, 45), slots);   // 12:45 חורג מסוף יום העבודה
    }

    [Fact]   // יום שהווטרינר לא עובד בו - אין שעות פנויות
    public void NoWorkingHours_ReturnsEmpty()
    {
        var slots = AppointmentService.CalculateFreeSlots(Day, 30,
            Array.Empty<(TimeSpan, TimeSpan)>(), Array.Empty<(DateTime, DateTime)>(), Now);

        Assert.Empty(slots);
    }

    [Fact]   // הפסקה / חסימת זמן מסירה את השעות שבתוכה
    public void TimeBlock_RemovesSlots()
    {
        var work = new[] { (TimeSpan.FromHours(9), TimeSpan.FromHours(12)) };
        var busy = new[] { (At(10), At(11)) };   // הפסקה 10:00-11:00

        var slots = AppointmentService.CalculateFreeSlots(Day, 30, work, busy, Now);

        Assert.Contains(At(9, 30), slots);            // נגמר בדיוק כשההפסקה מתחילה - מותר
        Assert.DoesNotContain(At(10, 15), slots);     // בתוך ההפסקה
        Assert.Contains(At(11), slots);               // מיד אחרי ההפסקה
    }

    [Fact]   // טיפול ארוך צריך חלון זמן ארוך מספיק
    public void LongTreatment_NeedsEnoughRoom()
    {
        var work = new[] { (TimeSpan.FromHours(9), TimeSpan.FromHours(11)) };
        var busy = new[] { (At(9, 30), At(10)) };

        var slots = AppointmentService.CalculateFreeSlots(Day, 60, work, busy, Now);   // טיפול של שעה

        Assert.Equal(new[] { At(10) }, slots);   // רק 10:00-11:00 מתאים
    }

    [Fact]   // לא מציעים שעות שכבר עברו
    public void PastSlots_AreNotOffered()
    {
        var work = new[] { (TimeSpan.FromHours(9), TimeSpan.FromHours(11)) };

        var slots = AppointmentService.CalculateFreeSlots(Day, 30, work, Array.Empty<(DateTime, DateTime)>(), now: At(10));

        Assert.All(slots, s => Assert.True(s > At(10)));   // כל השעות שהוחזרו הן אחרי "עכשיו"
        Assert.Contains(At(10, 15), slots);
    }

    [Fact]   // שני טווחי עבודה באותו יום (בוקר ואחר הצהריים) - אין שעות בהפסקה שביניהם
    public void TwoWorkRanges_GapIsNotOffered()
    {
        var work = new[] { (TimeSpan.FromHours(9), TimeSpan.FromHours(10)), (TimeSpan.FromHours(16), TimeSpan.FromHours(17)) };

        var slots = AppointmentService.CalculateFreeSlots(Day, 30, work, Array.Empty<(DateTime, DateTime)>(), Now);

        Assert.Contains(At(9), slots);
        Assert.Contains(At(16, 30), slots);
        Assert.DoesNotContain(At(12), slots);
    }
}
