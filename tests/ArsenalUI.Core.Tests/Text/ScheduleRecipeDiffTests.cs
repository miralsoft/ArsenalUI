using ArsenalUI.Core.Game;
using ArsenalUI.Core.Text;
using ArsenalUI.Core.Time;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class ScheduleRecipeDiffTests
{
    [Fact]
    public void A_window_across_midnight_is_two_segments()
    {
        Span<DaySegment> segments = stackalloc DaySegment[2];
        Assert.Equal(2, DaySchedule.Segments(22, 2, segments));
        Assert.Equal(new DaySegment(22, 24), segments[0]);
        Assert.Equal(new DaySegment(0, 2), segments[1]);
        Assert.Equal(1, DaySchedule.Segments(8, 12, segments));
        Assert.Equal(1, DaySchedule.Segments(5, 5, segments));
        Assert.Equal(new DaySegment(0, 24), segments[0]);
        Assert.Equal(1, DaySchedule.Segments(20, 0, segments));
        Assert.Equal(new DaySegment(20, 24), segments[0]);
    }

    [Fact]
    public void Hours_until_open_wrap_around_the_day()
    {
        Assert.Equal(0f, DaySchedule.HoursUntilOpen(23, 22, 2));
        Assert.Equal(0f, DaySchedule.HoursUntilOpen(1, 22, 2));
        Assert.Equal(19f, DaySchedule.HoursUntilOpen(3, 22, 2));
        Assert.Equal(4f, DaySchedule.HoursUntilOpen(20, 0, 4));
    }

    [Fact]
    public void Recipe_totals_respect_yield_and_sum_materials()
    {
        var ingot = new RecipeNode("Ingot", null, 2)
        {
            Yield = 3,
            Ingredients = [new RecipeNode("Ore", null, 4), new RecipeNode("Shard", null, 1)],
        };
        var rod = new RecipeNode("Rod", null, 2)
        {
            Ingredients = [ingot, new RecipeNode("Shard", null, 2)],
        };

        var total = Recipes.Expand(rod);
        Assert.Equal(2, total.Crafts);
        var ingots = total.Children[0];
        Assert.Equal(4, ingots.Needed);
        Assert.Equal(2, ingots.Crafts);
        Assert.Equal(8, ingots.Children[0].Needed);

        var materials = Recipes.Materials(total);
        Assert.Equal([("Ore", 8), ("Shard", 6)], materials.Select(m => (m.Material.Name, m.Needed)).ToArray());
    }

    [Fact]
    public void Diff_keeps_common_lines_and_marks_changes()
    {
        var lines = LineDiff.Compare(["Head: A", "Body: B", "Hands: C"], ["Head: A", "Body: X", "Hands: C", "Legs: D"]);
        Assert.Equal(
            [
                new DiffLine(DiffKind.Same, "Head: A"),
                new DiffLine(DiffKind.Removed, "Body: B"),
                new DiffLine(DiffKind.Added, "Body: X"),
                new DiffLine(DiffKind.Same, "Hands: C"),
                new DiffLine(DiffKind.Added, "Legs: D"),
            ],
            lines);
    }
}
