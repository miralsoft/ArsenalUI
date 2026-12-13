using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Charts;

public class DisplayMathTests
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(5, "0:05")]
    [InlineData(754, "12:34")]
    [InlineData(3600, "1:00:00")]
    [InlineData(3723, "1:02:03")]
    [InlineData(-30, "0:00")]
    [InlineData(100 * 3600, "100:00:00")]
    public void Countdowns_read_as_hours_minutes_seconds(int seconds, string expected)
    {
        Span<char> buffer = stackalloc char[16];
        var written = Durations.Format(TimeSpan.FromSeconds(seconds), buffer);
        Assert.Equal(expected, buffer[..written].ToString());
    }

    [Fact]
    public void A_range_spans_the_values_and_bars_start_at_zero()
    {
        float[] values = [3f, 7f, float.NaN, 5f];
        Assert.Equal(new ChartRange(3f, 7f), ChartMath.Range(values));
        Assert.Equal(new ChartRange(0f, 7f), ChartMath.Range(values, fromZero: true));
        Assert.Equal(0.5f, ChartMath.Range(values).Share(5f));
    }

    [Fact]
    public void Flat_and_empty_series_still_draw()
    {
        var flat = ChartMath.Range([4f, 4f, 4f]);
        Assert.True(flat.Max > flat.Min);
        Assert.Equal(0.5f, flat.Share(4f), 3);
        Assert.Equal(new ChartRange(0f, 1f), ChartMath.Range([]));
        Assert.Equal(new ChartRange(-2f, 0f), ChartMath.Range([-2f, -1f], fromZero: true));
    }
}
