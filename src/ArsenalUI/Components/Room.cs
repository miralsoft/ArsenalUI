using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // The room given to what is drawn now, where it is not the window's: a tooltip's width, or the
    // whole width of a flow for a block in it. Limits of the page (its cards, a table cell, a
    // setting row) that were in force when the room opened do not reach into it.
    private struct Room
    {
        public uint Window;
        public float Left;
        public float Right;
        public int Cards;
        public bool InCell;
        public bool InSetting;
    }

    private const int MaxRooms = 16;

    private readonly Room[] rooms = new Room[MaxRooms];
    private int roomDepth;

    // The windows the open table cell and setting row were drawn in. A limit only holds in its own
    // window: a tooltip, popover, menu or list opened from a cell has the room of its own window.
    private uint tableContentWindow;
    private float tableContentTop;
    private uint settingWindow;

    /// <summary>The ImGui id of the window drawn into now.</summary>
    private static uint WindowId() => ImGuiP.GetCurrentWindow().ID;

    /// <summary>Gives what follows the room from <paramref name="left"/> to <paramref name="right"/> in this window; close with <see cref="CloseRoom"/>.</summary>
    private void OpenRoom(float left, float right)
    {
        if (roomDepth < MaxRooms)
        {
            rooms[roomDepth] = new Room
            {
                Window = WindowId(),
                Left = left,
                Right = right,
                Cards = cardDepth,
                InCell = tableContentRight > 0f,
                InSetting = settingOpen,
            };
        }

        roomDepth++;
    }

    /// <summary>Ends the room opened last; the limits outside it are in force again.</summary>
    private void CloseRoom() => roomDepth = Math.Max(0, roomDepth - 1);

    /// <summary>The room in force in the window drawn into now, if there is one.</summary>
    private bool TryRoom(uint window, out Room room)
    {
        room = default;
        if (roomDepth is 0 or > MaxRooms || rooms[roomDepth - 1].Window != window)
        {
            return false;
        }

        room = rooms[roomDepth - 1];
        return true;
    }

    /// <summary>The right edge content may reach here: the window's or the room's, the open card's inner edge, the cell's or the setting row's.</summary>
    internal float RightEdge()
    {
        var window = WindowId();
        var given = TryRoom(window, out var room);
        var right = given ? room.Right : ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        if (CardLimits(window, given ? room.Cards : 0))
        {
            var card = cards[cardDepth - 1];
            right = MathF.Min(right, card.Min.X + card.Width - Px(Style.CardPadding));
        }

        if (CellLimits(window, given && room.InCell))
        {
            right = MathF.Min(right, tableContentRight);
        }

        if (settingOpen && settingWindow == window && !(given && room.InSetting))
        {
            right = MathF.Min(right, settingMin.X + settingWidth);
        }

        return right;
    }

    /// <summary>Where a line starts here: the window's content, the room's, the open card's inner edge or the table cell's.</summary>
    internal float LineStart()
    {
        var window = WindowId();
        var given = TryRoom(window, out var room);
        var lineStart = given ? room.Left : ImGui.GetWindowPos().X + ImGui.GetCursorStartPos().X - ImGui.GetScrollX();
        if (CardLimits(window, given ? room.Cards : 0))
        {
            lineStart = cards[cardDepth - 1].Min.X + Px(Style.CardPadding);
        }

        if (CellLimits(window, given && room.InCell))
        {
            lineStart = tableContentLeft;
        }

        return lineStart;
    }

    private bool CardLimits(uint window, int outside) =>
        cardDepth > Math.Max(cardFloor, outside) && cards[cardDepth - 1].Window == window;

    private bool CellLimits(uint window, bool outside) =>
        tableContentRight > 0f && tableContentWindow == window && !outside;

    // What the content of the open cell needs on one line, as if nothing in it were cut or wrapped, and
    // the item measured last, so a fitted column learns the width that shows everything.
    private float cellNeed;
    private float cellLine;
    private Vector2 cellItem;
    private bool cellMeasured;

    /// <summary>
    /// Notes for a fitted column how wide the item about to be drawn in a cell would be in full, before
    /// it is cut or wrapped to the cell. After it is drawn, call <see cref="CellItemDrawn"/>.
    /// </summary>
    private void CellItemNeeds(float full)
    {
        if (!InTableCell)
        {
            return;
        }

        var x = ImGui.GetCursorScreenPos().X;
        if (ImGuiP.GetCurrentWindow().DC.IsSameLine == 0)
        {
            cellLine = x - tableContentLeft + full;
        }
        else
        {
            // After another item: what that one needed, not what it was cut to, the gap, and this one.
            var before = ImGui.GetItemRectMax().X;
            var line = cellMeasured && ImGui.GetItemRectMin() == cellItem ? cellLine : before - tableContentLeft;
            cellLine = line + (x - before) + full;
        }

        cellNeed = MathF.Max(cellNeed, cellLine);
    }

    private void CellItemDrawn()
    {
        cellItem = ImGui.GetItemRectMin();
        cellMeasured = true;
    }

    /// <summary>Whether what is drawn now stands in a table cell's content, not in a tooltip or popover opened from one.</summary>
    private bool InTableCell => tableContentRight > 0f && tableContentWindow == WindowId();
}
