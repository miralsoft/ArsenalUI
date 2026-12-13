using ArsenalUI.Core.Game;
using ArsenalUI.Core.Search;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class QueryMacroHuntTests
{
    private static readonly string[] Keys = ["lvl", "type"];

    [Fact]
    public void Known_keys_become_filters_and_the_rest_stays_text()
    {
        var parsed = QueryTokens.Parse("lvl:90 type:\"big fish\" crimson kelp note:x", Keys);
        Assert.Equal([new QueryToken("lvl", "90"), new QueryToken("type", "big fish")], parsed.Tokens);
        Assert.Equal("crimson kelp note:x", parsed.Text);
    }

    [Fact]
    public void Compose_writes_filters_back_and_quotes_spaces()
    {
        var text = QueryTokens.Compose([new QueryToken("type", "big fish"), new QueryToken("lvl", "90")], "kelp");
        Assert.Equal("type:\"big fish\" lvl:90 kelp", text);
        Assert.Equal(2, QueryTokens.Parse(text, Keys).Tokens.Count);
    }

    [Fact]
    public void Macro_check_counts_lines_long_lines_and_waits()
    {
        var macro = "/ac \"Muscle Memory\" <wait.3>\n/wait 2\n" + new string('a', 181) + "\n";
        var check = Macros.Check(macro);
        Assert.Equal(3, check.Lines);
        Assert.Equal([2], check.TooLong);
        Assert.Equal(5, check.TotalWait);
        Assert.False(check.Fits);

        var sixteen = string.Join('\n', Enumerable.Repeat("/echo hi", 16));
        Assert.True(Macros.Check(sixteen).TooManyLines);
    }

    [Theory]
    [InlineData("X: 12.3 Y: 4.5", 12.3f, 4.5f)]
    [InlineData("( 21.4  , 17.8 )", 21.4f, 17.8f)]
    [InlineData("x 12,3 y 4,5", 12.3f, 4.5f)]
    [InlineData("12, 30", 12f, 30f)]
    public void Coordinates_are_read_from_pasted_text(string text, float x, float y)
    {
        Assert.True(MapCoordinates.TryParse(text, out var px, out var py));
        Assert.Equal(x, px, 3);
        Assert.Equal(y, py, 3);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12.3")]
    [InlineData("X: 50 Y: 4")]
    [InlineData("1 2 3")]
    public void Coordinates_out_of_the_map_or_not_two_numbers_are_refused(string text) =>
        Assert.False(MapCoordinates.TryParse(text, out _, out _));

    [Fact]
    public void Hunt_spawn_moves_from_waiting_through_the_window_to_overdue()
    {
        var kill = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
        var min = TimeSpan.FromHours(4);
        var max = TimeSpan.FromHours(6);
        var waiting = HuntSpawn.At(kill.AddHours(3), kill, min, max);
        Assert.Equal(HuntPhase.Waiting, waiting.Phase);
        Assert.Equal(TimeSpan.FromHours(1), waiting.UntilOpen);

        var window = HuntSpawn.At(kill.AddHours(5), kill, min, max);
        Assert.Equal(HuntPhase.Window, window.Phase);
        Assert.Equal(0.5f, window.Share, 3);

        Assert.Equal(HuntPhase.Overdue, HuntSpawn.At(kill.AddHours(7), kill, min, max).Phase);
    }
}
