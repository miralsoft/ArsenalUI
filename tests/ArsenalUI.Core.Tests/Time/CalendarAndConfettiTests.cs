using ArsenalUI.Core.Motion;
using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Time;

public class CalendarAndConfettiTests
{
    [Fact]
    public void A_month_starts_in_its_weekday_column_from_Monday()
    {
        // December 2026 begins on a Tuesday.
        var december = CalendarMath.Month(new DateOnly(2026, 12, 13));
        Assert.Equal(new DateOnly(2026, 12, 1), december.First);
        Assert.Equal(1, december.Offset);
        Assert.Equal(31, december.Days);
        Assert.Equal(5, december.Weeks);
        Assert.Null(december.DateAt(0));
        Assert.Equal(new DateOnly(2026, 12, 1), december.DateAt(1));
        Assert.Equal(new DateOnly(2026, 12, 31), december.DateAt(31));
        Assert.Null(december.DateAt(32));
    }

    [Fact]
    public void February_on_a_Monday_takes_four_weeks_and_a_late_start_six()
    {
        Assert.Equal(4, CalendarMath.Month(new DateOnly(2027, 2, 1)).Weeks);
        Assert.Equal(6, CalendarMath.Month(new DateOnly(2026, 8, 1)).Weeks);
    }

    [Fact]
    public void Confetti_flies_up_first_falls_later_and_ends()
    {
        for (var i = 0; i < Confetti.Count; i++)
        {
            var early = Confetti.Sample(i, 0.2f);
            var late = Confetti.Sample(i, 2.4f);
            Assert.NotNull(early);
            Assert.NotNull(late);
            Assert.True(late.Value.Offset.Y > early.Value.Offset.Y);
            Assert.InRange(late.Value.Alpha, 0f, 1f);
            Assert.InRange(early.Value.Tint, 0, 3);
            Assert.Equal(early, Confetti.Sample(i, 0.2f));
        }

        Assert.Null(Confetti.Sample(0, Confetti.Duration));
        Assert.Null(Confetti.Sample(0, -1f));
    }
}
