namespace ArsenalUI.Core.Time;

/// <summary>A weather a zone can have, from a cumulative chance threshold on, as the game's WeatherRate sheet lists them.</summary>
/// <param name="Below">The weather applies while the forecast value is below this, 0 to 100.</param>
/// <param name="WeatherId">The plugin's id for the weather, for example the game's Weather row id.</param>
public readonly record struct WeatherRate(int Below, uint WeatherId);

/// <summary>
/// The game's weather forecast as arithmetic: every eight Eorzean hours (1400 real seconds) a value
/// from 0 to 99 is drawn from the time, and a zone's rate table turns it into a weather. The rate
/// tables are game data and come from the plugin; this class needs none.
/// </summary>
public static class EorzeaWeather
{
    /// <summary>Real seconds per weather period: eight Eorzean hours.</summary>
    public const long PeriodSeconds = 1400;

    /// <summary>The forecast value, 0 to 99, for the period that contains <paramref name="real"/>.</summary>
    public static int Target(DateTimeOffset real)
    {
        var unix = real.ToUnixTimeSeconds();
        var bell = unix / 175;
        var increment = (uint)((bell + 8 - (bell % 8)) % 24);
        var totalDays = (uint)(unix / 4200);
        var calcBase = (totalDays * 100) + increment;
        var step1 = (calcBase << 11) ^ calcBase;
        var step2 = (step1 >> 8) ^ step1;
        return (int)(step2 % 100);
    }

    /// <summary>The start of the period that contains <paramref name="real"/>.</summary>
    public static DateTimeOffset PeriodStart(DateTimeOffset real) =>
        DateTimeOffset.FromUnixTimeSeconds(real.ToUnixTimeSeconds() / PeriodSeconds * PeriodSeconds);

    /// <summary>The weather a rate table gives for a forecast value; the last entry when none matches.</summary>
    public static uint Pick(int target, ReadOnlySpan<WeatherRate> rates)
    {
        if (rates.IsEmpty)
        {
            return 0;
        }

        foreach (var rate in rates)
        {
            if (target < rate.Below)
            {
                return rate.WeatherId;
            }
        }

        return rates[^1].WeatherId;
    }

    /// <summary>
    /// Fills <paramref name="destination"/> with the weather of the current and the following
    /// periods; returns how many were written.
    /// </summary>
    public static int Forecast(DateTimeOffset now, ReadOnlySpan<WeatherRate> rates, Span<(DateTimeOffset Start, uint WeatherId)> destination)
    {
        var start = PeriodStart(now);
        for (var i = 0; i < destination.Length; i++)
        {
            var at = start.AddSeconds(i * PeriodSeconds);
            destination[i] = (at, Pick(Target(at), rates));
        }

        return destination.Length;
    }
}
