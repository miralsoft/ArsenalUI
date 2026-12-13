using ArsenalUI.Core.Search;
using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Time;

public class TimeAndSearchTests
{
    [Fact]
    public void The_unix_epoch_is_midnight_in_Eorzea_and_175_seconds_are_an_hour()
    {
        var epoch = DateTimeOffset.FromUnixTimeSeconds(0);
        Assert.Equal(new EorzeaTime(0, 0), EorzeaTime.At(epoch));
        Assert.Equal(new EorzeaTime(1, 0), EorzeaTime.At(epoch.AddSeconds(175)));
        Assert.Equal(new EorzeaTime(0, 0), EorzeaTime.At(epoch.AddMinutes(70)));
        Assert.Equal("13:30", EorzeaTime.At(epoch.AddSeconds((13.5 * 175) + 1)).ToString());
    }

    [Fact]
    public void Time_until_an_hour_is_in_real_time_and_never_zero()
    {
        var epoch = DateTimeOffset.FromUnixTimeSeconds(0);
        Assert.Equal(TimeSpan.FromSeconds(175 * 6), EorzeaTime.UntilHour(epoch, 6));
        Assert.Equal(TimeSpan.FromMinutes(70), EorzeaTime.UntilHour(epoch, 0));
    }

    [Theory]
    [InlineData(5, 4, 8, true)]
    [InlineData(8, 4, 8, false)]
    [InlineData(23, 22, 2, true)]
    [InlineData(1, 22, 2, true)]
    [InlineData(12, 22, 2, false)]
    [InlineData(12, 0, 0, true)]
    public void Windows_may_cross_midnight(int hour, int start, int end, bool expected)
    {
        Assert.Equal(expected, EorzeaTime.InWindow(hour, start, end));
    }

    [Fact]
    public void Fuzzy_matching_wants_the_letters_in_order_and_ranks_word_starts_higher()
    {
        Assert.Null(FuzzyMatch.Score("xyz", "GatherBuddy Reborn"));
        Assert.Null(FuzzyMatch.Score("rbg", "GatherBuddy Reborn"));
        Assert.Equal(0, FuzzyMatch.Score("", "anything"));

        var initials = FuzzyMatch.Score("gbr", "GatherBuddy Reborn");
        var scattered = FuzzyMatch.Score("gbr", "Abgabe Bericht");
        Assert.NotNull(initials);
        Assert.NotNull(scattered);
        Assert.True(initials > scattered);
        Assert.True(FuzzyMatch.Score("open", "Open settings") > FuzzyMatch.Score("open", "Reopen the log"));
    }
}
