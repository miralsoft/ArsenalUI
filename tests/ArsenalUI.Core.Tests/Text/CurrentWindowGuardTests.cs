using Xunit;

namespace ArsenalUI.Core.Tests.Text;

/// <summary>
/// Guards how the library asks for ImGui's current window: only through <c>CurrentWindow</c>, which
/// reads it. ImGui's own <c>GetCurrentWindow</c> marks it as written to, and outside of every window
/// ImGui then shows its empty "Debug" window (seen in the game with 1.3.0-preview.17).
/// </summary>
public class CurrentWindowGuardTests
{
    [Fact]
    public void The_current_window_is_only_read()
    {
        var root = RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        var offenders = Directory.EnumerateFiles(Path.Combine(root, "src", "ArsenalUI"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
                && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
            .SelectMany(file => File.ReadAllLines(file).Select((line, index) => (Line: line.Trim(), Where: $"{Path.GetRelativePath(root, file)}:{index + 1}")))
            .Where(entry => !entry.Line.StartsWith("//", StringComparison.Ordinal) && entry.Line.Contains("GetCurrentWindow(", StringComparison.Ordinal))
            .Select(entry => $"{entry.Where}: {entry.Line}")
            .ToList();

        Assert.True(offenders.Count == 0, "ImGui's current window is asked for directly; use CurrentWindow:\n" + string.Join('\n', offenders));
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
}
