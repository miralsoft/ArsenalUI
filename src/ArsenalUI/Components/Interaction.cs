using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>What the player did with a wizard's buttons this frame.</summary>
public enum WizardResult
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>The player finished the last step.</summary>
    Finished,
}

public sealed partial class ArFrame
{
    private readonly Dictionary<uint, int> wizardSteps = [];
    private uint reorderList;
    private int reorderIndex = -1;
    private uint editingId;
    private string editDraft = string.Empty;
    private bool editFocus;
    private uint kanbanList;
    private int kanbanIndex = -1;

    /// <summary>
    /// A list the player reorders by dragging the handle at the left of a row. The list is changed
    /// in place while dragging.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="items">The items; reordered in place.</param>
    /// <param name="text">The text of an item.</param>
    /// <returns>True on every frame the order changed.</returns>
    public bool ReorderList<T>(string id, IList<T> items, Func<T, string> text)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var listId = ImGui.GetID(id);
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 3.5f);
        var gap = Px(Style.SpaceUnit);
        var start = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var changed = false;
        var dragging = reorderList == listId && reorderIndex >= 0 && reorderIndex < items.Count;

        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            var min = new Vector2(start.X, start.Y + (i * (rowHeight + gap)));
            var grip = new Vector2(rowHeight, rowHeight);
            ImGui.SetCursorScreenPos(min);
            ImGui.PushID(i);
            ImGui.InvisibleButton("##grip", grip);
            var gripHovered = ImGui.IsItemHovered();
            if (ImGui.IsItemActivated())
            {
                reorderList = listId;
                reorderIndex = i;
            }

            ImGui.PopID();
            var lifted = dragging && i == reorderIndex;
            painter.Surface(drawList, min, min + new Vector2(width, rowHeight), Style.Shape, CornersFor(Style.ChipCorner), lifted ? Style.AccentSoft : Style.Card, lifted ? Style.Accent.Fill : Style.CardLine, Px(Style.LineWidth) * (lifted ? 2f : 1f));

            // The grip: two columns of dots.
            var c = min + new Vector2(rowHeight * 0.5f);
            var ink = gripHovered || lifted ? Style.AccentText : Style.TextFaint;
            for (var dx = -1; dx <= 1; dx += 2)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    drawList.AddCircleFilled(c + new Vector2(dx * Px(2.5f), dy * Px(4.5f)), Px(1.4f), ink);
                }
            }

            if (gripHovered && !dragging)
            {
                // A hand: this can be picked up. Not the up-and-down resize arrows, which read as a
                // size handle rather than as something to carry.
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                ShowTooltip(host.Texts.ReorderHint);
            }

            drawList.AddText(new Vector2(min.X + rowHeight, min.Y + ((rowHeight - lineHeight) * 0.5f)), lifted ? Style.AccentText : Style.Text, text(items[i]));
        }

        ImGui.PopID();
        if (dragging)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                var target = Math.Clamp((int)((ImGui.GetIO().MousePos.Y - start.Y) / (rowHeight + gap)), 0, items.Count - 1);
                if (target != reorderIndex)
                {
                    var item = items[reorderIndex];
                    items.RemoveAt(reorderIndex);
                    items.Insert(target, item);
                    reorderIndex = target;
                    changed = true;
                }

                // While carried: the move cursor.
                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            }
            else
            {
                reorderIndex = -1;
                reorderList = 0;
            }
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(width, (items.Count * (rowHeight + gap)) - gap));
        return changed;
    }

    /// <summary>
    /// A node of a tree: a chevron, an optional icon, the label and an optional count. Returns
    /// whether it is open; draw the children then and close with <see cref="TreePop"/>.
    /// </summary>
    public bool TreeNode(string label, FontAwesomeIcon? icon = null, int? count = null, bool defaultOpen = false)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var id = ImGui.GetID(label);
        if (!sections.TryGetValue(id, out var open))
        {
            open = defaultOpen;
            sections[id] = open;
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 2f);
        var width = AvailableWidth();
        var min = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton(label, new Vector2(width, height)))
        {
            open = !open;
            sections[id] = open;
        }

        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, Style.Card);
        }

        var turn = Animate(id, open);
        var size = lineHeight * 0.5f;
        var c = min + new Vector2(Px(Style.SpaceUnit * 2f) + (size * 0.5f), height * 0.5f);
        var angle = turn * MathF.PI * 0.5f;
        Vector2 Rotate(Vector2 v) => new((v.X * MathF.Cos(angle)) - (v.Y * MathF.Sin(angle)), (v.X * MathF.Sin(angle)) + (v.Y * MathF.Cos(angle)));
        drawList.AddTriangleFilled(c + Rotate(new Vector2(-size * 0.3f, -size * 0.45f)), c + Rotate(new Vector2(size * 0.4f, 0f)), c + Rotate(new Vector2(-size * 0.3f, size * 0.45f)), hovered ? Style.Text : Style.TextMuted);
        var x = c.X + size + Px(Style.SpaceUnit * 2f);
        if (icon is { } i)
        {
            DrawIcon(drawList, i, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), Style.House.Fill);
            x += lineHeight + Px(Style.SpaceUnit * 2f);
        }

        drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), open ? Style.Title : Style.Text, label);
        if (count is { } n)
        {
            Span<char> digits = stackalloc char[12];
            n.TryFormat(digits, out var written);
            using var font = Font(FontRole.Small);
            var textSize = ImGui.CalcTextSize(digits[..written]);
            drawList.AddText(new Vector2(min.X + width - textSize.X - Px(Style.SpaceUnit * 2f), min.Y + ((height - textSize.Y) * 0.5f)), Style.TextMuted, digits[..written]);
        }

        if (open)
        {
            ImGui.Indent(Px(Style.SpaceUnit * 5f));
        }

        return open;
    }

    /// <summary>Closes an open <see cref="TreeNode"/>.</summary>
    public void TreePop()
    {
        ThrowIfClosed();
        ImGui.Unindent(Px(Style.SpaceUnit * 5f));
    }

    /// <summary>A leaf of a tree: an optional icon and the label; selected leaves carry a fill and a bar.</summary>
    /// <returns>True on the frame it is clicked.</returns>
    public bool TreeLeaf(string label, bool selected = false, FontAwesomeIcon? icon = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 2f);
        var width = AvailableWidth();
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered || selected)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, selected ? Style.AccentSoft : Style.Card);
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), min + new Vector2(Px(3f), height * 0.8f), Style.Accent.Fill);
        }

        var x = min.X + Px(Style.SpaceUnit * 3f) + (lineHeight * 0.5f);
        Glyphs.Diamond(drawList, new Vector2(x - (lineHeight * 0.15f), min.Y + (height * 0.5f) - (lineHeight * 0.15f)), lineHeight * 0.3f, selected ? Style.Accent.Fill : Style.TextFaint, filled: selected, 1f);
        x += lineHeight * 0.5f;
        if (icon is { } i)
        {
            DrawIcon(drawList, i, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), Style.TextMuted);
            x += lineHeight + Px(Style.SpaceUnit * 2f);
        }

        drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), selected ? Style.AccentText : Style.TextSecondary, label);
        return clicked;
    }

    /// <summary>
    /// A list that draws only the rows in view, for thousands of entries: a scrolling region of
    /// <paramref name="height"/> where each row is exactly <paramref name="rowHeight"/> high.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="count">How many rows there are.</param>
    /// <param name="rowHeight">Each row's height in unscaled pixels.</param>
    /// <param name="height">The region's height in unscaled pixels.</param>
    /// <param name="drawRow">Draws row <c>index</c>; the cursor is at the row's top left.</param>
    public void VirtualList(string id, int count, float rowHeight, float height, Action<int, ArFrame> drawRow)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(drawRow);
        ThrowIfClosed();
        var row = Px(rowHeight);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        var open = ImGui.BeginChild(id, new Vector2(AvailableWidth(), Px(height)), false, ImGuiWindowFlags.None);
        ImGui.PopStyleColor();
        if (open && count > 0)
        {
            var scroll = ImGui.GetScrollY();
            var view = ImGui.GetWindowSize().Y;
            var first = Math.Clamp((int)(scroll / row), 0, count - 1);
            var last = Math.Clamp((int)((scroll + view) / row) + 1, 0, count - 1);
            var top = ImGui.GetCursorScreenPos();
            for (var i = first; i <= last; i++)
            {
                var at = top + new Vector2(0f, i * row);
                ImGui.SetCursorScreenPos(at);
                ImGui.PushID(i);
                ImGui.BeginGroup();
                drawRow(i, this);
                ImGui.EndGroup();
                ImGui.PopID();
            }

            // The full height, so the scrollbar knows the whole list.
            ImGui.SetCursorScreenPos(top);
            ImGui.Dummy(new Vector2(1f, count * row));
        }

        ImGui.EndChild();
    }

    /// <summary>A favourite star: filled in the house colour when on, hollow when off, with a short pop when switched on.</summary>
    /// <returns>True on the frame it changed.</returns>
    public bool Favorite(string id, ref bool on)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var size = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(size));
        if (clicked)
        {
            on = !on;
        }

        var hovered = ImGui.IsItemHovered();
        var lit = Animate(ImGui.GetID(id), on, 0.8f);
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(size * 0.5f);
        if (lit > 0f && lit < 1f)
        {
            drawList.AddCircle(center, size * (0.3f + (0.4f * lit)), PackedColor.Fade(Style.House.Fill, 1f - lit), 24, Px(1.5f));
        }

        // Off is a hollow star and on a filled one, so the state survives greyscale (UI-03).
        var radius = ImGui.GetTextLineHeight() * 0.5f;
        if (on)
        {
            Star(drawList, center, radius, Style.House.Fill, 0u);
        }
        else
        {
            Star(drawList, center, radius, 0u, hovered ? Style.TextSecondary : Style.TextMuted, Px(1.5f));
        }
        if (hovered)
        {
            ShowTooltip(on ? host.Texts.FavoriteRemove : host.Texts.FavoriteAdd);
        }

        return clicked;
    }

    /// <summary>
    /// A text that becomes a field on a double-click: Enter or a click elsewhere keeps the change,
    /// Escape drops it.
    /// </summary>
    /// <returns>True on the frame a change was kept.</returns>
    public bool InlineEdit(string id, ref string value)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        if (editingId != key)
        {
            var size = ImGui.CalcTextSize(value.Length > 0 ? value : " ");
            ImGui.InvisibleButton(id, new Vector2(size.X + lineHeight + Px(Style.SpaceUnit * 2f), lineHeight + Px(Style.SpaceUnit)));
            var hovered = ImGui.IsItemHovered();
            drawList.AddText(min + new Vector2(0f, Px(Style.SpaceUnit * 0.5f)), Style.Text, value);
            if (hovered)
            {
                drawList.AddLine(new Vector2(min.X, min.Y + lineHeight + Px(Style.SpaceUnit * 0.5f)), new Vector2(min.X + size.X, min.Y + lineHeight + Px(Style.SpaceUnit * 0.5f)), Style.AccentLine, Px(1f));
                DrawIcon(drawList, FontAwesomeIcon.Pen, min + new Vector2(size.X + Px(Style.SpaceUnit * 2f) + (lineHeight * 0.4f), (lineHeight * 0.5f) + Px(Style.SpaceUnit * 0.5f)), Style.TextMuted);
                ShowTooltip(host.Texts.EditHint);
            }

            if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            {
                editingId = key;
                editDraft = value;
                editFocus = true;
            }

            return false;
        }

        var width = MathF.Max(Px(160f), ImGui.CalcTextSize(editDraft).X + Px(40f));
        var max = min + new Vector2(width, lineHeight + Px(Style.SpaceUnit * 2f));
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner * 0.6f), Style.Field, Style.Accent.Fill, Px(Style.LineWidth) * 2f);
        ImGui.SetCursorScreenPos(min + new Vector2(Px(Style.SpaceUnit * 2f), Px(Style.SpaceUnit)));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, Vector2.Zero);
        ImGui.PushID(id);
        if (editFocus)
        {
            ImGui.SetKeyboardFocusHere();
            editFocus = false;
        }

        ImGui.SetNextItemWidth(width - Px(Style.SpaceUnit * 4f));
        var draft = editDraft;
        var enter = ImGui.InputText("##inline", ref draft, 256, ImGuiInputTextFlags.EnterReturnsTrue);
        editDraft = draft;
        var deactivated = ImGui.IsItemDeactivated();
        ImGui.PopID();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);

        if (ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            editingId = 0;
            return false;
        }

        if (enter || deactivated)
        {
            editingId = 0;
            var changed = !string.Equals(value, editDraft, StringComparison.Ordinal);
            value = editDraft;
            return changed;
        }

        return false;
    }

    /// <summary>
    /// Starts a wizard: draws its steps and returns the current one; draw that step's content, then
    /// call <see cref="EndWizard"/>. The step is kept with the host.
    /// </summary>
    public int BeginWizard(string id, IReadOnlyList<string> steps)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(steps);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var step = wizardSteps.TryGetValue(key, out var stored) ? Math.Clamp(stored, 0, Math.Max(0, steps.Count - 1)) : 0;
        Steps(steps, step);
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 3f)));
        return step;
    }

    /// <summary>
    /// Ends a wizard step with Back and Next, or Finish on the last step. Next and Finish wait for
    /// <paramref name="canContinue"/>.
    /// </summary>
    public WizardResult EndWizard(string id, int stepCount, bool canContinue = true)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var step = wizardSteps.TryGetValue(key, out var stored) ? stored : 0;
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 3f)));
        Divider();
        ImGui.PushID(id);
        if (step > 0 && Button(host.Texts.TourBack, ButtonKind.Tonal))
        {
            wizardSteps[key] = step - 1;
        }

        if (step > 0)
        {
            ImGui.SameLine();
        }

        var last = step >= stepCount - 1;
        var result = WizardResult.None;
        if (Button(last ? host.Texts.TourDone : host.Texts.TourNext, ButtonKind.Fill, canContinue))
        {
            if (last)
            {
                result = WizardResult.Finished;
            }
            else
            {
                wizardSteps[key] = step + 1;
            }
        }

        ImGui.PopID();
        return result;
    }

    /// <summary>Sets a wizard back to its first step.</summary>
    public void ResetWizard(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        wizardSteps.Remove(ImGui.GetID(id));
    }

    /// <summary>
    /// Kanban columns: cards the player drags from one column to another. The plugin keeps the
    /// items and is told of each move.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="columns">The columns' headings.</param>
    /// <param name="items">The cards.</param>
    /// <param name="columnOf">The column a card is in.</param>
    /// <param name="move">Moves a card to a column.</param>
    /// <param name="title">A card's title.</param>
    /// <param name="subtitle">A card's second line, or null.</param>
    public void Kanban<T>(string id, IReadOnlyList<string> columns, IReadOnlyList<T> items, Func<T, int> columnOf, Action<T, int> move, Func<T, string> title, Func<T, string?>? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(columnOf);
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(title);
        ThrowIfClosed();
        if (columns.Count == 0)
        {
            return;
        }

        var listId = ImGui.GetID(id);
        var start = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var gap = Px(Style.Gap * 0.75f);
        var columnWidth = (width - (gap * (columns.Count - 1))) / columns.Count;
        var lineHeight = ImGui.GetTextLineHeight();
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
        }

        var cardHeight = lineHeight + smallHeight + Px(Style.SpaceUnit * 4f);
        var headerHeight = lineHeight + Px(Style.SpaceUnit * 3f);
        var drawList = ImGui.GetWindowDrawList();
        var dragging = kanbanList == listId && kanbanIndex >= 0 && kanbanIndex < items.Count;
        var mouse = ImGui.GetIO().MousePos;
        var tallest = 0;
        for (var c = 0; c < columns.Count; c++)
        {
            var n = 0;
            foreach (var item in items)
            {
                n += columnOf(item) == c ? 1 : 0;
            }

            tallest = Math.Max(tallest, n);
        }

        var columnHeight = headerHeight + (Math.Max(1, tallest) * (cardHeight + Px(Style.SpaceUnit * 2f))) + Px(Style.SpaceUnit * 3f);
        Span<char> upperBuffer = stackalloc char[MaxStackText];
        ImGui.PushID(id);
        for (var c = 0; c < columns.Count; c++)
        {
            var colMin = new Vector2(start.X + (c * (columnWidth + gap)), start.Y);
            var colMax = colMin + new Vector2(columnWidth, columnHeight);
            var target = dragging && ImGui.IsMouseHoveringRect(colMin, colMax);
            painter.Surface(drawList, colMin, colMax, Style.Shape, CornersFor(Style.CardCorner * 0.6f), target ? Style.AccentSoft : Style.Nav, target ? Style.Accent.Fill : Style.Rule, Px(Style.LineWidth));
            using (Font(FontRole.Small))
            {
                var upper = upperBuffer[..Math.Min(columns[c].Length, MaxStackText)];
                columns[c].AsSpan(0, upper.Length).ToUpperInvariant(upper);
                drawList.AddText(colMin + new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit * 2f)), Style.TextMuted, upper);
            }

            var y = colMin.Y + headerHeight;
            for (var i = 0; i < items.Count; i++)
            {
                if (columnOf(items[i]) != c)
                {
                    continue;
                }

                var cardMin = new Vector2(colMin.X + Px(Style.SpaceUnit * 2f), y);
                var cardSize = new Vector2(columnWidth - Px(Style.SpaceUnit * 4f), cardHeight);
                ImGui.SetCursorScreenPos(cardMin);
                ImGui.PushID(i);
                ImGui.InvisibleButton("##card", cardSize);
                if (ImGui.IsItemActivated())
                {
                    kanbanList = listId;
                    kanbanIndex = i;
                }

                var hovered = ImGui.IsItemHovered();
                ImGui.PopID();
                var lifted = dragging && i == kanbanIndex;
                DrawKanbanCard(drawList, cardMin, cardSize, title(items[i]), subtitle?.Invoke(items[i]), lifted ? 0.35f : 1f, hovered && !dragging);
                y += cardHeight + Px(Style.SpaceUnit * 2f);
            }

            if (dragging && !ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.IsMouseHoveringRect(colMin, colMax) && columnOf(items[kanbanIndex]) != c)
            {
                move(items[kanbanIndex], c);
            }
        }

        ImGui.PopID();
        if (dragging)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                // The card follows the pointer on top of everything while it is carried.
                var ghostSize = new Vector2(columnWidth - Px(Style.SpaceUnit * 4f), cardHeight);
                var ghostMin = mouse - (ghostSize * 0.5f);
                DrawKanbanCard(ImGui.GetForegroundDrawList(), ghostMin, ghostSize, title(items[kanbanIndex]), subtitle?.Invoke(items[kanbanIndex]), 1f, true);
            }
            else
            {
                kanbanIndex = -1;
                kanbanList = 0;
            }
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(width, columnHeight));
    }

    private void DrawKanbanCard(ImDrawListPtr drawList, Vector2 min, Vector2 size, string title, string? subtitle, float alpha, bool hovered)
    {
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), PackedColor.Fade(Style.Card, alpha), PackedColor.Fade(hovered ? Style.Accent.Fill : Style.CardLine, alpha), Px(Style.LineWidth));
        drawList.AddRectFilled(min + new Vector2(0f, Px(4f)), new Vector2(min.X + Px(3f), min.Y + size.Y - Px(4f)), PackedColor.Fade(Style.House.Fill, alpha));
        var lineHeight = ImGui.GetTextLineHeight();
        drawList.PushClipRect(min, min + size, true);
        drawList.AddText(min + new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit * 1.5f)), PackedColor.Fade(Style.Text, alpha), title);
        if (subtitle is not null)
        {
            using var font = Font(FontRole.Small);
            drawList.AddText(min + new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit * 1.5f) + lineHeight), PackedColor.Fade(Style.TextMuted, alpha), subtitle);
        }

        drawList.PopClipRect();
    }
}
