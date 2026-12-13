using ArsenalUI.Core.Text;
using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class ResetAndLogTests
{
    [Fact]
    public void Daily_reset_is_the_next_15_utc()
    {
        var before = new DateTimeOffset(2026, 12, 13, 14, 59, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 15, 0, 0, TimeSpan.Zero), ResetTimes.NextDaily(before));
        var at = new DateTimeOffset(2026, 12, 13, 15, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 15, 0, 0, TimeSpan.Zero), ResetTimes.NextDaily(at));

        // Local times are read as the same moment in UTC.
        var berlin = new DateTimeOffset(2026, 12, 13, 15, 30, 0, TimeSpan.FromHours(1));
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 15, 0, 0, TimeSpan.Zero), ResetTimes.NextDaily(berlin));
    }

    [Fact]
    public void Weekly_reset_is_tuesday_08_utc()
    {
        // 13 December 2026 is a Sunday.
        var sunday = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero), ResetTimes.NextWeekly(sunday));
        var tuesdayLate = new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero), ResetTimes.NextWeekly(tuesdayLate));
        var tuesdayEarly = new DateTimeOffset(2026, 12, 15, 7, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero), ResetTimes.NextWeekly(tuesdayEarly));
    }

    [Fact]
    public void Grand_company_reset_is_20_utc()
    {
        var now = new DateTimeOffset(2026, 12, 13, 21, 0, 0, TimeSpan.Zero);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 20, 0, 0, TimeSpan.Zero), ResetTimes.NextGrandCompany(now));
    }

    [Fact]
    public void Log_buffer_keeps_the_newest_lines_oldest_first()
    {
        var log = new LogBuffer(3);
        for (var i = 1; i <= 5; i++)
        {
            log.Add(LogLevel.Info, $"line {i}");
        }

        Assert.Equal(3, log.Count);
        Assert.Equal("line 3", log[0].Text);
        Assert.Equal("line 5", log[2].Text);
        Assert.Equal(5, log.Version);
        Assert.Throws<ArgumentOutOfRangeException>(() => log[3]);

        log.Clear();
        Assert.Equal(0, log.Count);
        log.Add(LogLevel.Error, "after clear");
        Assert.Equal("after clear", log[0].Text);
    }
}
