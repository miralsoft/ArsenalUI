using System.Globalization;
using System.Text.RegularExpressions;

namespace ArsenalUI.Core.Game;

/// <summary>What <see cref="Macros.Check"/> found in a macro.</summary>
/// <param name="Lines">How many lines it has.</param>
/// <param name="TooLong">The lines, from 0, over the length the game allows.</param>
/// <param name="TotalWait">The waits in it added up, in seconds.</param>
public sealed record MacroCheck(int Lines, IReadOnlyList<int> TooLong, int TotalWait)
{
    /// <summary>Whether it has more lines than the game allows.</summary>
    public bool TooManyLines => Lines > Macros.MaxLines;

    /// <summary>Whether the game takes it as it is.</summary>
    public bool Fits => !TooManyLines && TooLong.Count == 0;
}

/// <summary>The game's macro limits: 15 lines of at most 180 characters, waits as &lt;wait.N&gt; or /wait N.</summary>
public static partial class Macros
{
    /// <summary>Lines a macro may have.</summary>
    public const int MaxLines = 15;

    /// <summary>Characters a line may have.</summary>
    public const int MaxLineLength = 180;

    /// <summary>Counts lines, finds the ones too long and adds up the waits.</summary>
    public static MacroCheck Check(string macro)
    {
        ArgumentNullException.ThrowIfNull(macro);
        var lines = macro.ReplaceLineEndings("\n").Split('\n');
        var count = lines.Length;
        if (count > 0 && lines[^1].Length == 0)
        {
            count--;
        }

        var tooLong = new List<int>();
        var wait = 0;
        for (var i = 0; i < count; i++)
        {
            if (lines[i].Length > MaxLineLength)
            {
                tooLong.Add(i);
            }

            wait += WaitOf(lines[i]);
        }

        return new MacroCheck(count, tooLong, wait);
    }

    /// <summary>The wait a line asks for, in seconds: &lt;wait.N&gt; anywhere or a /wait N line; 0 for none.</summary>
    public static int WaitOf(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var tag = WaitTag().Match(line);
        if (tag.Success)
        {
            return int.Parse(tag.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        var command = WaitCommand().Match(line);
        return command.Success ? int.Parse(command.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
    }

    [GeneratedRegex(@"<wait\.(\d{1,2})>", RegexOptions.IgnoreCase)]
    private static partial Regex WaitTag();

    [GeneratedRegex(@"^\s*/wait\s+(\d{1,2})\b", RegexOptions.IgnoreCase)]
    private static partial Regex WaitCommand();
}

/// <summary>Map coordinates as the game writes them, read from what a player pastes.</summary>
public static partial class MapCoordinates
{
    /// <summary>The smallest coordinate on a map.</summary>
    public const float Min = 1f;

    /// <summary>The largest coordinate on a map.</summary>
    public const float Max = 42f;

    /// <summary>
    /// Reads X and Y from text such as <c>X: 12.3 Y: 4.5</c>, <c>(12.3, 4.5)</c> or a flag line
    /// pasted from the chat; a comma right between digits is a decimal comma. False unless there are
    /// exactly two numbers, both within the map.
    /// </summary>
    public static bool TryParse(string text, out float x, out float y)
    {
        x = 0f;
        y = 0f;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalised = DecimalComma().Replace(text, "$1.$2");
        var numbers = Number().Matches(normalised);
        if (numbers.Count != 2)
        {
            return false;
        }

        x = float.Parse(numbers[0].Value, CultureInfo.InvariantCulture);
        y = float.Parse(numbers[1].Value, CultureInfo.InvariantCulture);
        return x is >= Min and <= Max && y is >= Min and <= Max;
    }

    [GeneratedRegex(@"(\d),(\d)")]
    private static partial Regex DecimalComma();

    [GeneratedRegex(@"\d+(?:\.\d+)?")]
    private static partial Regex Number();
}

/// <summary>Where a hunt mark is in its spawn cycle.</summary>
public enum HuntPhase
{
    /// <summary>Before the window: it cannot spawn yet.</summary>
    Waiting,

    /// <summary>In the window: it may spawn.</summary>
    Window,

    /// <summary>Past the window: it should be up, or was missed.</summary>
    Overdue,
}

/// <summary>A hunt mark's spawn state at a moment.</summary>
/// <param name="Phase">Where it is in the cycle.</param>
/// <param name="Share">How far through the window, 0 to 1; 0 before, 1 after.</param>
/// <param name="UntilOpen">Time until the window opens; zero once open.</param>
/// <param name="UntilClose">Time until the window closes; zero once past.</param>
public readonly record struct HuntSpawn(HuntPhase Phase, float Share, TimeSpan UntilOpen, TimeSpan UntilClose)
{
    /// <summary>The state of a mark killed at <paramref name="lastKill"/> that spawns between <paramref name="minimum"/> and <paramref name="maximum"/> after a kill.</summary>
    public static HuntSpawn At(DateTimeOffset now, DateTimeOffset lastKill, TimeSpan minimum, TimeSpan maximum)
    {
        if (maximum < minimum)
        {
            (minimum, maximum) = (maximum, minimum);
        }

        var open = lastKill + minimum;
        var close = lastKill + maximum;
        if (now < open)
        {
            return new HuntSpawn(HuntPhase.Waiting, 0f, open - now, close - now);
        }

        if (now < close)
        {
            var share = (float)((now - open).TotalSeconds / Math.Max(1.0, (close - open).TotalSeconds));
            return new HuntSpawn(HuntPhase.Window, share, TimeSpan.Zero, close - now);
        }

        return new HuntSpawn(HuntPhase.Overdue, 1f, TimeSpan.Zero, TimeSpan.Zero);
    }
}
