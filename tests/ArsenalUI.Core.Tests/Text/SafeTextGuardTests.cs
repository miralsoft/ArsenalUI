using System.Text.RegularExpressions;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

/// <summary>
/// Guards the rule that keeps the game alive: the library hands no text to ImGui except through
/// <c>SafeText</c>. Dalamud's bindings pass a span without a pointer to ImGui as NULL, ImGui reads
/// it with strlen, and the game process ends (seen in the game with 1.3.0-preview.9).
/// </summary>
public partial class SafeTextGuardTests
{
    [Fact]
    public void No_text_reaches_ImGui_outside_SafeText()
    {
        var root = RepositoryRoot();
        var library = Path.Combine(root, "src", "ArsenalUI");
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(library, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || file.EndsWith("SafeText.cs", StringComparison.Ordinal))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (DirectText().IsMatch(lines[i]))
                {
                    offenders.Add($"{Path.GetRelativePath(root, file)}:{i + 1}: {lines[i].Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "Text goes to ImGui directly; use SafeText:\n" + string.Join('\n', offenders));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ArsenalUI.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ArsenalUI.slnx not found above the test's directory.");
    }

    [GeneratedRegex(@"\.AddText\(|ImGui\.CalcTextSize\(|ImGui\.TextUnformatted\(|ImGui\.TextColored\(|ImGui\.Text\(|ImGui\.TextWrapped\(")]
    private static partial Regex DirectText();
}
