using ArsenalUI.Core.Editing;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class SelectionTests
{
    private static readonly int[] Order = [10, 20, 30, 40, 50];

    [Fact]
    public void Click_ctrl_and_shift_work_like_a_file_manager()
    {
        var selection = new MultiSelection<int>();
        selection.Click(20, false, false, Order);
        Assert.Equal([20], selection.Selected.Order().ToArray());

        selection.Click(40, false, true, Order);
        Assert.Equal([20, 30, 40], selection.Selected.Order().ToArray());

        selection.Click(30, true, false, Order);
        Assert.Equal([20, 40], selection.Selected.Order().ToArray());

        selection.Click(50, false, false, Order);
        Assert.Equal([50], selection.Selected.Order().ToArray());

        selection.SelectAll(Order);
        Assert.Equal(5, selection.Count);
        selection.KeepOnly([10, 20]);
        Assert.Equal(2, selection.Count);
    }

    [Fact]
    public void Pinned_entries_come_first_and_the_sort_is_stable()
    {
        var items = new List<string> { "d", "a", "c", "b" };
        Pinning.Sort(items, s => s == "c", string.CompareOrdinal);
        Assert.Equal(["c", "a", "b", "d"], items);
    }
}
