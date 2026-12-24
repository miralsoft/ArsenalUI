using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // A short item, a label or a small icon lower than a control, that begins a line cannot know
    // what follows on it. So the tallest item that followed it last frame is remembered, and the
    // short item takes that height and stands on its centre. A line of nothing but labels has no
    // taller item and stays as tight as it was. Kept by the item's place in its id scope, and only
    // for lines that hold something taller.
    private readonly Dictionary<uint, float> tallerOnLine = [];
    private readonly Dictionary<uint, (int Frame, int Count)> shortInScope = [];

    private struct ShortLineState
    {
        public uint Key;
        public ImGuiWindowPtr Window;
        public uint WindowId;
        public Vector2 Min;
        public Vector2 Max;
        public float Height;
        public float Tallest;
        public bool Open;
        public bool Continues;
    }

    private const int MaxShortLines = 8;

    // The line begun last, and the lines of the windows around it: a tooltip or popover drawn in the
    // middle of a line has lines of its own, and the line around it goes on afterwards.
    private readonly ShortLineState[] shortOuter = new ShortLineState[MaxShortLines];
    private int shortOuterCount;
    private ShortLineState shortLine;

    /// <summary>
    /// Claims an inline item lower than a control: after an item on the same line, or first in a
    /// table's cell with an item left of it on the row, on that item's centre; first on a line, on
    /// the centre of the tallest item that follows it. Alone on its line, or among others of its
    /// kind, it takes only its own height. Returns where the content starts.
    /// </summary>
    internal Vector2 ShortBox(Vector2 content)
    {
        NoteShortLine();
        var sameLine = CurrentWindow.OnSameLine();

        // The content of the library's own table cells is centred in its row as a whole.
        var cellCentres = !sameLine && InTableCell && MathF.Abs(ImGui.GetCursorScreenPos().Y - tableContentTop) < 1f;
        if (sameLine || (!cellCentres && ItemLeftOfCursor()))
        {
            CentreOnLine(content.Y);
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(content);
            return at;
        }

        var window = CurrentWindow.Read();
        BeginShortLine(window.ID);
        var scope = ImGui.GetID("##short");
        var frame = ImGui.GetFrameCount();
        var seen = shortInScope.GetValueOrDefault(scope);
        var count = seen.Frame == frame ? seen.Count : 0;
        shortInScope[scope] = (frame, count + 1);
        var key = (uint)HashCode.Combine(scope, count);
        var height = MathF.Max(content.Y, tallerOnLine.GetValueOrDefault(key));
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(content.X, height));
        shortLine = new ShortLineState
        {
            Key = key,
            Window = window,
            WindowId = window.ID,
            Min = min,
            Max = min + new Vector2(content.X, height),
            Height = content.Y,
            Open = true,
        };
        return min + new Vector2(0f, MathF.Round((height - content.Y) * 0.5f));
    }

    /// <summary>
    /// Looks whether the line a short item began goes on, and how tall what followed was. Called at
    /// the start of every component, which is where the cursor still tells the line apart. Reads the
    /// current window only, so it may be called outside of every window.
    /// </summary>
    private void NoteShortLine()
    {
        if (!shortLine.Open && shortOuterCount == 0)
        {
            return;
        }

        var window = CurrentWindow.Id();
        if (!shortLine.Open || window != shortLine.WindowId)
        {
            ReturnToOuterLine(window);
            if (!shortLine.Open || window != shortLine.WindowId)
            {
                return;
            }
        }

        var itemMin = ImGui.GetItemRectMin();
        if (shortLine.Continues && itemMin.X >= shortLine.Max.X - 0.5f && itemMin.Y < shortLine.Max.Y)
        {
            shortLine.Tallest = MathF.Max(shortLine.Tallest, ImGui.GetItemRectMax().Y - itemMin.Y);
            shortLine.Continues = false;
        }

        shortLine.Continues |= CurrentWindow.OnSameLine()
            && MathF.Abs(ImGui.GetCursorScreenPos().Y - shortLine.Min.Y) < 1f
            && ImGui.GetCursorScreenPos().X >= shortLine.Max.X - 0.5f;
    }

    /// <summary>Ends the line before a new one in the same window, or sets it aside when the new one stands in another window.</summary>
    private void BeginShortLine(uint window)
    {
        if (shortLine.Open && shortLine.WindowId != window && shortOuterCount < MaxShortLines)
        {
            shortOuter[shortOuterCount++] = shortLine;
        }
        else
        {
            KeepShortLine();
        }

        shortLine = default;
    }

    /// <summary>Takes up the line set aside in <paramref name="window"/>, if there is one; the lines of windows drawn since have ended.</summary>
    private void ReturnToOuterLine(uint window)
    {
        for (var i = shortOuterCount - 1; i >= 0; i--)
        {
            if (shortOuter[i].WindowId != window)
            {
                continue;
            }

            while (shortOuterCount > i)
            {
                KeepShortLine();
                shortLine = shortOuter[--shortOuterCount];
            }

            return;
        }
    }

    /// <summary>Ends every line still open, at the end of the frame scope, which may stand outside of every window.</summary>
    private void CloseShortLines()
    {
        NoteShortLine();
        KeepShortLine();
        while (shortOuterCount > 0)
        {
            shortLine = shortOuter[--shortOuterCount];
            KeepShortLine();
        }
    }

    /// <summary>Ends the line a short item began, here and now: what follows stands under it, whatever its place.</summary>
    private void EndShortLine()
    {
        if (shortLine.Open && shortLine.WindowId == CurrentWindow.Id())
        {
            shortLine.Continues = false;
            KeepShortLine();
        }
    }

    /// <summary>Forgets every open line, when a frame scope begins or a page threw.</summary>
    private void DropShortLines()
    {
        shortLine = default;
        shortOuterCount = 0;
    }

    /// <summary>Ends the line a short item began and keeps what it needs next frame.</summary>
    private void KeepShortLine()
    {
        if (!shortLine.Open)
        {
            return;
        }

        if (shortLine.Continues)
        {
            // Its window ended right after the last item, with no component to look at that item: the
            // window still knows how high its last line was.
            var last = shortLine.Window.DC;
            if (MathF.Abs(last.CursorPosPrevLine.Y - shortLine.Min.Y) < 1f)
            {
                shortLine.Tallest = MathF.Max(shortLine.Tallest, last.PrevLineSize.Y);
            }
        }

        if (shortLine.Tallest > shortLine.Height + 0.5f)
        {
            tallerOnLine[shortLine.Key] = shortLine.Tallest;
        }
        else
        {
            tallerOnLine.Remove(shortLine.Key);
        }

        shortLine = default;
    }
}
