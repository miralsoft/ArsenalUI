using Xunit;

namespace ArsenalUI.Core.Tests.Text;

/// <summary>
/// Guards that a component the settings search leaves out takes a <c>SameLine</c> before it back:
/// it asks <c>LeftOutBySearch</c>. One that only returned left the line open, and the next setting
/// row stood beside the heading (seen in the game with 1.3.0-preview.18).
/// </summary>
public class SearchLineGuardTests
{
    [Fact]
    public void A_component_left_out_by_the_search_leaves_no_open_line()
    {
        var root = RepositoryRoot();
        var components = Path.Combine(root, "src", "ArsenalUI", "Components");
        var offenders = Directory.EnumerateFiles(components, "*.cs", SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(file) != "SearchLine.cs")
            .SelectMany(file => File.ReadAllLines(file).Select((line, index) => (Line: line.Trim(), Where: $"{Path.GetRelativePath(root, file)}:{index + 1}")))
            .Where(entry => entry.Line.StartsWith("if (", StringComparison.Ordinal) && entry.Line.Contains("SuppressedBySearch", StringComparison.Ordinal))
            .Select(entry => $"{entry.Where}: {entry.Line}")
            .ToList();

        Assert.True(offenders.Count == 0, "Left out by the search without taking the line back; use LeftOutBySearch():\n" + string.Join('\n', offenders));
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
