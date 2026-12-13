using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Time;

public class RelativeTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(-30, RelativeUnit.Now, 0, false)]
    [InlineData(-90, RelativeUnit.Minutes, 1, false)]
    [InlineData(-3 * 3600, RelativeUnit.Hours, 3, false)]
    [InlineData(-3 * 86400, RelativeUnit.Days, 3, false)]
    [InlineData(-65 * 86400, RelativeUnit.Months, 2, false)]
    [InlineData(-800 * 86400, RelativeUnit.Years, 2, false)]
    [InlineData(5 * 60, RelativeUnit.Minutes, 5, true)]
    public void Spans_are_rounded_down_to_the_largest_unit(int seconds, RelativeUnit unit, int value, bool future)
    {
        var time = RelativeTime.Between(Now.AddSeconds(seconds), Now);
        Assert.Equal(new RelativeTime(unit, value, future), time);
    }
}
