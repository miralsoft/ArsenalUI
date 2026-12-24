using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// Where a line stands in ImGui: the cursor, the line it is on and the line before. Kept before
    /// something the settings search leaves out, which is laid out unseen, and put back after it.
    /// </summary>
    internal readonly struct LineState
    {
        private readonly Vector2 cursor;
        private readonly Vector2 previous;
        private readonly Vector2 previousSize;
        private readonly Vector2 size;
        private readonly float previousBase;
        private readonly float lineBase;
        private readonly byte sameLine;

        private LineState(in ImGuiWindowTempData dc)
        {
            cursor = dc.CursorPos;
            previous = dc.CursorPosPrevLine;
            previousSize = dc.PrevLineSize;
            size = dc.CurrLineSize;
            previousBase = dc.PrevLineTextBaseOffset;
            lineBase = dc.CurrLineTextBaseOffset;
            sameLine = dc.IsSameLine;
        }

        internal static LineState Here() => new(in CurrentWindow.Read().DC);

        internal void Restore()
        {
            ref var dc = ref CurrentWindow.Read().DC;
            dc.CursorPos = cursor;
            dc.CursorPosPrevLine = previous;
            dc.PrevLineSize = previousSize;
            dc.CurrLineSize = size;
            dc.PrevLineTextBaseOffset = previousBase;
            dc.CurrLineTextBaseOffset = lineBase;
            dc.IsSameLine = sameLine;
        }
    }

    // Where the cursor stood after the last thing the search left out, and the line before it: the
    // place to return to when a SameLine follows that leads to something left out again.
    private uint leftOutWindow;
    private int leftOutFrame;
    private Vector2 leftOutPrevious;
    private Vector2 leftOutCursor;

    // The heading drawn last, by its rectangle: its "?" stays with it while the settings are searched.
    private Vector2 headingItemMin;
    private Vector2 headingItemMax;

    /// <summary>
    /// Whether the settings search leaves this component out. If so, a <c>SameLine</c> before it is
    /// taken back, so what is drawn next starts on a line of its own, where it would have stood
    /// without the two, and not beside the item before.
    /// </summary>
    private bool LeftOutBySearch()
    {
        if (!SuppressedBySearch)
        {
            return false;
        }

        TakeBackSameLine();
        return true;
    }

    /// <summary>Whether the item before on this line is a heading.</summary>
    private bool AfterHeading() =>
        CurrentWindow.OnSameLine() && ImGui.GetItemRectMin() == headingItemMin && ImGui.GetItemRectMax() == headingItemMax;

    private void TakeBackSameLine()
    {
        var window = CurrentWindow.Read();
        if (window.IsNull)
        {
            return;
        }

        if (shortLine.WindowId == window.ID)
        {
            // Nothing follows the item that began the line, at least not yet.
            shortLine.Continues = false;
        }

        var frame = ImGui.GetFrameCount();
        ref var dc = ref window.DC;
        var known = leftOutFrame == frame && leftOutWindow == window.ID && leftOutPrevious == dc.CursorPosPrevLine;

        // SameLine takes the height of the line it returns to; a group begun after it starts at none,
        // and its first component stands on no line that could be taken back.
        var behindItem = dc.IsSameLine != 0
            && MathF.Abs(dc.CursorPos.Y - dc.CursorPosPrevLine.Y) < 0.5f
            && dc.CurrLineSize.Y >= dc.PrevLineSize.Y
            && (known || dc.PrevLineSize.Y > 0f);
        if (behindItem)
        {
            // What SameLine changed, as ImGui had left it after the item before. NewLine would make
            // the content as wide as the item and the gap, and the next SameLine start after both.
            dc.CursorPos = known
                ? leftOutCursor
                : new Vector2(
                    MathF.Floor(window.Pos.X + dc.Indent.X + dc.ColumnsOffset.X),
                    MathF.Floor(dc.CursorPosPrevLine.Y + dc.PrevLineSize.Y + ImGui.GetStyle().ItemSpacing.Y));
            dc.CurrLineSize = Vector2.Zero;
            dc.CurrLineTextBaseOffset = 0f;
            dc.IsSameLine = 0;
        }

        leftOutFrame = frame;
        leftOutWindow = window.ID;
        leftOutPrevious = dc.CursorPosPrevLine;
        leftOutCursor = dc.CursorPos;
    }
}
