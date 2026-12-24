using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>How the piece in a slot of one set compares with the other set's.</summary>
public enum GearMatch
{
    /// <summary>The same item, melded the same way: a tick.</summary>
    Same,

    /// <summary>The same item with other materia: a half-filled diamond.</summary>
    OtherMateria,

    /// <summary>Another item: a cross.</summary>
    Different,

    /// <summary>One of the two slots is empty: a clock, something is still to get.</summary>
    Missing,
}

/// <summary>How an <see cref="ArFrame.GearCompare(string, IReadOnlyList{GearPiece}, IReadOnlyList{GearPiece}, GearCompareOptions)"/> compares and what it offers.</summary>
public readonly struct GearCompareOptions
{
    /// <summary>How a slot compares, or null to compare by icon and name.</summary>
    public Func<GearSlot, GearMatch>? Match { get; init; }

    /// <summary>Called with the slot of a clicked row; null leaves the rows quiet, without highlight and hand.</summary>
    public Action<GearSlot>? OnClick { get; init; }

    /// <summary>What a slot is called, for a plugin with its own names; null for the library's.</summary>
    public Func<GearSlot, string>? SlotName { get; init; }

    /// <summary>Whether the off-hand row stands when both sets have nothing there, for jobs that carry one.</summary>
    public bool ShowEmptyOffHand { get; init; }
}

public sealed partial class ArFrame
{
    private static readonly GearSlot[] CompareSlots =
    [
        GearSlot.MainHand, GearSlot.OffHand, GearSlot.Head, GearSlot.Body, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet,
        GearSlot.Ears, GearSlot.Neck, GearSlot.Wrists, GearSlot.RingLeft, GearSlot.RingRight,
    ];

    /// <summary>
    /// Two gear sets side by side, slot by slot: the slot, the current piece, a mark for how it
    /// compares, and the target piece. The mark says "same", "other materia", "different" or
    /// "missing" by shape as well as colour. Without <paramref name="match"/> two pieces are the same
    /// when icon and name are; materia is only known to the plugin.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="current">The set worn, one entry per <see cref="GearSlot"/>, null for empty.</param>
    /// <param name="target">The set aimed at, in the same order.</param>
    /// <param name="match">How a slot compares, or null to compare by icon and name.</param>
    /// <returns>The slot whose row was clicked this frame, or null.</returns>
    public GearSlot? GearCompare(string id, IReadOnlyList<GearPiece?> current, IReadOnlyList<GearPiece?> target, Func<GearSlot, GearMatch>? match = null) =>
        GearCompareCore(id, current, target, match, interactive: true, showEmptyOffHand: false, slotNames: null);

    /// <summary>
    /// Two gear sets side by side, as <see cref="GearCompare(string, IReadOnlyList{GearPiece}, IReadOnlyList{GearPiece}, Func{GearSlot, GearMatch})"/>,
    /// quiet unless <see cref="GearCompareOptions.OnClick"/> is given: rows only highlight and show
    /// the hand when a click does something. The off-hand row stands only when either set has an
    /// off hand, or when asked; a shortened name shows in full on hover.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="current">The set worn, one entry per <see cref="GearSlot"/>, null for empty.</param>
    /// <param name="target">The set aimed at, in the same order.</param>
    /// <param name="options">How slots compare, the click and the off-hand row.</param>
    public void GearCompare(string id, IReadOnlyList<GearPiece?> current, IReadOnlyList<GearPiece?> target, GearCompareOptions options)
    {
        var clicked = GearCompareCore(id, current, target, options.Match, options.OnClick is not null, options.ShowEmptyOffHand, options.SlotName);
        if (clicked is { } slot)
        {
            options.OnClick?.Invoke(slot);
        }
    }

    private GearSlot? GearCompareCore(string id, IReadOnlyList<GearPiece?> current, IReadOnlyList<GearPiece?> target, Func<GearSlot, GearMatch>? match, bool interactive, bool showEmptyOffHand, Func<GearSlot, string>? slotNames)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(target);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight * 1.6f;
        var rowHeight = icon + Px(Style.SpaceUnit * 2f);
        var slotColumn = SlotColumn(slotNames, width * 0.3f);
        var markColumn = lineHeight * 2f;
        var pieceColumn = (width - slotColumn - markColumn) * 0.5f;
        GearSlot? clicked = null;
        Span<char> slotText = stackalloc char[MaxStackText];
        ImGui.PushID(id);
        for (var r = 0; r < CompareSlots.Length; r++)
        {
            var slot = CompareSlots[r];
            var left = (int)slot < current.Count ? current[(int)slot] : null;
            var right = (int)slot < target.Count ? target[(int)slot] : null;
            if (slot == GearSlot.OffHand && left is null && right is null && !showEmptyOffHand)
            {
                // Jobs without an off hand: no "empty / empty" row unless asked.
                continue;
            }

            var state = match?.Invoke(slot) ?? DefaultMatch(left, right);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(r);
            var hovered = false;
            if (interactive)
            {
                if (Clickable("##compare", new Vector2(width, rowHeight)))
                {
                    clicked = slot;
                }

                hovered = ImGui.IsItemHovered();
            }
            else
            {
                ImGui.Dummy(new Vector2(width, rowHeight));
            }

            ImGui.PopID();
            var drawList = ImGui.GetWindowDrawList();
            if (hovered)
            {
                painter.Fill(drawList, min, min + new Vector2(width, rowHeight), Style.Shape, CornersFor(Style.ChipCorner), 0f, RowHover);
            }

            using (Font(FontRole.Small))
            {
                Ellipsize(SlotName(slot, slotNames), slotColumn - Px(Style.SpaceUnit * 4f), slotText, out var shownSlot);
                SafeText.Draw(drawList, new Vector2(min.X + Px(Style.SpaceUnit * 2f), min.Y + ((rowHeight - ImGui.GetTextLineHeight()) * 0.5f)), Style.TextMuted, shownSlot);
            }

            var middle = min.Y + (rowHeight * 0.5f);
            ComparePiece(drawList, left, new Vector2(min.X + slotColumn, middle - (icon * 0.5f)), pieceColumn - Px(Style.SpaceUnit * 2f), icon);
            var mark = lineHeight;
            var markMin = new Vector2(min.X + slotColumn + pieceColumn + ((markColumn - mark) * 0.5f), middle - (mark * 0.5f));
            var thickness = MathF.Max(1f, Px(1.8f));
            switch (state)
            {
                case GearMatch.Same:
                    Glyphs.Check(drawList, markMin, mark, Style.Ok.Text, thickness);
                    break;
                case GearMatch.OtherMateria:
                    Glyphs.HalfDiamond(drawList, markMin, mark, Style.Wait.Text, thickness);
                    break;
                case GearMatch.Missing:
                    Glyphs.Clock(drawList, markMin, mark, Style.Miss.Text, thickness * 0.8f);
                    break;
                default:
                    Glyphs.Cross(drawList, markMin, mark, Style.Danger.Text, thickness);
                    break;
            }

            ComparePiece(drawList, right, new Vector2(min.X + slotColumn + pieceColumn + markColumn, middle - (icon * 0.5f)), pieceColumn - Px(Style.SpaceUnit * 2f), icon);
            drawList.AddLine(new Vector2(min.X, min.Y + rowHeight), new Vector2(min.X + width, min.Y + rowHeight), Style.Rule, Px(Style.LineWidth));
        }

        ImGui.PopID();
        return clicked;
    }

    private string SlotName(GearSlot slot, Func<GearSlot, string>? names) => names?.Invoke(slot) ?? host.Texts.GearSlots[(int)slot];

    /// <summary>The slot column as wide as its longest name, at least as wide as ever, at most <paramref name="most"/>.</summary>
    private float SlotColumn(Func<GearSlot, string>? names, float most)
    {
        using var font = Font(FontRole.Small);
        var widest = 0f;
        foreach (var slot in CompareSlots)
        {
            widest = MathF.Max(widest, SafeText.Size(SlotName(slot, names)).X);
        }

        return MathF.Max(Px(90f), MathF.Min(widest + Px(Style.SpaceUnit * 4f), most));
    }

    private static GearMatch DefaultMatch(GearPiece? left, GearPiece? right)
    {
        if (left is null && right is null)
        {
            return GearMatch.Same;
        }

        if (left is null || right is null)
        {
            return GearMatch.Missing;
        }

        return left.IconId == right.IconId && string.Equals(left.Name, right.Name, StringComparison.Ordinal) ? GearMatch.Same : GearMatch.Different;
    }

    private void ComparePiece(ImDrawListPtr drawList, GearPiece? piece, Vector2 min, float width, float icon)
    {
        Span<char> text = stackalloc char[MaxStackText];
        if (piece is null)
        {
            painter.Surface(drawList, min, min + new Vector2(icon), Style.Shape, CornersFor(Style.BadgeCorner), Style.Field, Style.Rule, Px(Style.LineWidth));
            SafeText.Draw(drawList, new Vector2(min.X + icon + Px(Style.SpaceUnit * 2f), min.Y + ((icon - ImGui.GetTextLineHeight()) * 0.5f)), Style.TextFaint, host.Texts.GearEmpty);
            return;
        }

        DrawGameIcon(drawList, piece.IconId, min, icon, null);
        var room = width - icon - Px(Style.SpaceUnit * 2f);
        Ellipsize(piece.Name, room, text, out var shown);
        SafeText.Draw(drawList, new Vector2(min.X + icon + Px(Style.SpaceUnit * 2f), min.Y + ((icon - ImGui.GetTextLineHeight()) * 0.5f)), Style.Text, shown);
        if (shown.Length < piece.Name.Length && tooltipDepth == 0 && ImGui.IsMouseHoveringRect(min, min + new Vector2(width, icon)) && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
        {
            // Shortened: the full name on hover.
            ShowTooltip(piece.Name);
        }
    }
}
