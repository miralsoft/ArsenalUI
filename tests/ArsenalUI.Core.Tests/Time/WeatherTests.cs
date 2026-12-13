using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Time;

public class WeatherTests
{
    private static readonly WeatherRate[] Rates = [new(20, 1), new(50, 2), new(85, 3), new(100, 4)];

    [Fact]
    public void The_value_stays_within_0_to_99_and_holds_for_a_whole_period()
    {
        var start = EorzeaWeather.PeriodStart(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000));
        for (var p = 0; p < 200; p++)
        {
            var periodStart = start.AddSeconds(p * EorzeaWeather.PeriodSeconds);
            var value = EorzeaWeather.Target(periodStart);
            Assert.InRange(value, 0, 99);
            Assert.Equal(value, EorzeaWeather.Target(periodStart.AddSeconds(EorzeaWeather.PeriodSeconds - 1)));
        }
    }

    [Fact]
    public void Periods_start_at_multiples_of_1400_seconds()
    {
        var start = EorzeaWeather.PeriodStart(DateTimeOffset.FromUnixTimeSeconds(1_700_000_123));
        Assert.Equal(0, start.ToUnixTimeSeconds() % EorzeaWeather.PeriodSeconds);
        Assert.True(start.ToUnixTimeSeconds() <= 1_700_000_123);
    }

    [Theory]
    [InlineData(0, 1u)]
    [InlineData(19, 1u)]
    [InlineData(20, 2u)]
    [InlineData(84, 3u)]
    [InlineData(99, 4u)]
    public void A_rate_table_turns_the_value_into_a_weather(int target, uint expected)
    {
        Assert.Equal(expected, EorzeaWeather.Pick(target, Rates));
    }

    [Fact]
    public void A_forecast_lists_consecutive_periods()
    {
        Span<(DateTimeOffset Start, uint WeatherId)> slots = stackalloc (DateTimeOffset, uint)[4];
        EorzeaWeather.Forecast(DateTimeOffset.FromUnixTimeSeconds(1_700_000_000), Rates, slots);
        for (var i = 1; i < slots.Length; i++)
        {
            Assert.Equal(EorzeaWeather.PeriodSeconds, (slots[i].Start - slots[i - 1].Start).TotalSeconds);
        }

        Assert.Equal(0u, EorzeaWeather.Pick(5, []));
    }
}
