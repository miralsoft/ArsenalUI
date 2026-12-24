using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // The ImGui id of the field that held the keyboard last frame. The field's shape is drawn
    // before the widget inside it, so its focus colour comes from the previous frame; one frame of
    // delay is invisible and spares a second draw channel, which a card already uses.
    private uint focusedField;

    /// <summary>
    /// A text field with its label above it, so a long label never pushes the field out of the
    /// card. Focus shows as an accent edge and a heavier line, not only as a colour (UI-03).
    /// </summary>
    /// <param name="label">The label; empty or starting with "##" for none.</param>
    /// <param name="value">The text, changed while the player types.</param>
    /// <param name="maxLength">The most characters the field accepts.</param>
    /// <param name="hint">Grey text shown while the field is empty.</param>
    /// <returns>True on every frame the text changed.</returns>
    /// <param name="error">A sentence on what is wrong with the value, shown under the field with a red edge and a mark; null when it is fine.</param>
    public bool TextField(string label, ref string value, int maxLength = 256, string? hint = null, string? error = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }


        FieldLabel(label);
        var (min, max) = FieldRect();
        var padX = Px(Style.SpaceUnit * 3f);
        DrawFieldShape(label, min, max, error is not null);

        var changed = InnerInput(label, ref value, maxLength, hint, new Vector2(min.X + padX, min.Y), max.X - min.X - (padX * 2f), max.Y - min.Y);
        EndField(min, max);
        FieldError(error);
        return changed;
    }

    /// <summary>
    /// A search field: a magnifier inside on the left, and a clear button on the right while it
    /// holds text.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="value">The search text.</param>
    /// <param name="hint">Grey text shown while the field is empty, for example "Search fish".</param>
    /// <returns>True on every frame the text changed, including when it was cleared.</returns>
    public bool SearchField(string id, ref string value, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();

        var (min, max) = FieldRect();
        var height = max.Y - min.Y;
        var icon = height * 0.42f;
        var padX = Px(Style.SpaceUnit * 3f);
        DrawFieldShape(id, min, max);

        var drawList = ImGui.GetWindowDrawList();
        var line = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        var iconMin = new Vector2(min.X + padX, min.Y + ((height - icon) * 0.5f));
        Glyphs.Magnifier(drawList, iconMin, icon, Style.TextMuted, line);

        var textStart = iconMin.X + icon + Px(Style.SpaceUnit * 2f);
        var clearSize = value.Length > 0 ? height : 0f;
        var changed = InnerInput(id, ref value, 256, hint, new Vector2(textStart, min.Y), max.X - textStart - padX - clearSize, height);

        if (clearSize > 0f)
        {
            var clearMin = new Vector2(max.X - clearSize, min.Y);
            ImGui.SetCursorScreenPos(clearMin);
            ImGui.PushID(id);
            if (Clickable("##clear", new Vector2(clearSize)))
            {
                value = string.Empty;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var mark = height * 0.34f;
            Glyphs.Cross(drawList, clearMin + new Vector2((clearSize - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, line);
        }

        EndField(min, max);
        return changed;
    }

    /// <summary>The line under a field that says what is wrong: a mark as well as the colour (UI-03).</summary>
    private void FieldError(string? error)
    {
        if (error is null)
        {
            return;
        }

        using var font = Font(FontRole.Small);
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        Glyphs.Exclamation(drawList, min, lineHeight, Style.Danger.Text, MathF.Max(1f, Px(Style.LineWidth) * 1.3f));
        ImGui.SetCursorScreenPos(min + new Vector2(lineHeight + Px(Style.SpaceUnit), 0f));
        ImGui.PushStyleColor(ImGuiCol.Text, Style.Danger.Text);
        ImGui.PushTextWrapPos(0f);
        SafeText.Unformatted(error);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
    }

    // The width a plugin set for the field with ImGui.SetNextItemWidth, read before the label above
    // the field takes it as its own; -1 when no label came first.
    // It holds only for a field right under its label: a labelled component that draws no field
    // leaves it behind, and the next field elsewhere must not take it (found with the settings search).
    private float pendingFieldWidth = -1f;
    private Vector2 pendingFieldAt;

    // Where the label drawn last starts, for a value on the same row.
    private float fieldLabelTop;

    /// <summary>The space between a label and its own field: the theme's tight step, less than between two fields.</summary>
    private float LabelGap => MathF.Min(Px(Style.SpaceTight), ImGui.GetStyle().ItemSpacing.Y);

    private static void LabelAbove(float space)
    {
        if (space > 0f && ImGuiP.GetCurrentWindow().DC.IsSameLine == 0)
        {
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + space);
        }
    }

    private void LabelBelow() => ImGui.SetCursorPosY(ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + LabelGap);

    private void FieldLabel(string label)
    {
        pendingFieldWidth = ImGui.CalcItemWidth();
        if (!Label.Visible(label).IsEmpty)
        {
            // The room a label takes stands above it, so it reads as its own field's and not as a line
            // under the field before; none where the field is the first thing in its card or window.
            var spacing = ImGui.GetStyle().ItemSpacing.Y;
            LabelAbove(AtTop() ? 0f : (spacing * 2f) + Px(Style.SpaceUnit * 0.5f) - LabelGap);
            fieldLabelTop = ImGui.GetCursorScreenPos().Y;
            Caption(label);
            LabelBelow();
        }

        pendingFieldAt = ImGui.GetCursorScreenPos();
    }

    // The widest entry of a combo's or picker's list, by the control's id, measured again only when
    // the list or the font size changes (UI-05).
    private readonly Dictionary<uint, (object Items, float Font, float Width)> entryWidths = [];

    /// <summary>The width a combo needs for its widest entry and the arrow; 0 outside an auto-sized flow block.</summary>
    private float ComboContent(string id, IReadOnlyList<string> items) => flowAutoWidth ? WidestEntry(id, items) + FieldChrome() : 0f;

    /// <summary>The widest of a combo's entries, kept by the combo's id and measured again only when the list or the font size changes.</summary>
    private float WidestEntry(string id, IReadOnlyList<string> items)
    {
        var key = ImGui.GetID(id);
        var font = ImGui.GetFontSize();
        if (!entryWidths.TryGetValue(key, out var known) || !ReferenceEquals(known.Items, items) || known.Font != font)
        {
            var widest = 0f;
            for (var i = 0; i < items.Count; i++)
            {
                widest = MathF.Max(widest, SafeText.Size(items[i]).X);
            }

            known = (items, font, widest);
            entryWidths[key] = known;
        }

        return known.Width;
    }

    /// <summary>The width a picker needs for its widest entry with its icon and the arrow; 0 outside an auto-sized flow block.</summary>
    private float PickerContent(string id, IReadOnlyList<PickerItem> items)
    {
        if (!flowAutoWidth)
        {
            return 0f;
        }

        var key = ImGui.GetID(id);
        var font = ImGui.GetFontSize();
        if (!entryWidths.TryGetValue(key, out var known) || !ReferenceEquals(known.Items, items) || known.Font != font)
        {
            var widest = 0f;
            for (var i = 0; i < items.Count; i++)
            {
                widest = MathF.Max(widest, SafeText.Size(items[i].Label).X);
            }

            known = (items, font, widest + ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 2.5f));
            entryWidths[key] = known;
        }

        return known.Width + FieldChrome();
    }

    // The padding on both sides of a field's text, the arrow and the gap before it.
    private float FieldChrome() => (Px(Style.SpaceUnit * 3f) * 2f) + (ControlHeight * 0.36f) + Px(Style.SpaceUnit * 2f);

    private (Vector2 Min, Vector2 Max) FieldRect(float content = 0f)
    {
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();
        var underLabel = pendingFieldWidth >= 0f && Vector2.DistanceSquared(min, pendingFieldAt) < 1f;
        var width = MathF.Max(Px(60f), underLabel ? pendingFieldWidth : ImGui.CalcItemWidth());

        // In a flow block without a width, a combo or picker is as wide as its widest entry.
        if (flowAutoWidth && content > 0f)
        {
            width = MathF.Max(Px(60f), MathF.Min(content, AvailableWidth()));
        }

        pendingFieldWidth = -1f;
        return (min, min + new Vector2(width, ControlHeight));
    }

    private void DrawFieldShape(string id, Vector2 min, Vector2 max, bool error = false)
    {
        var focused = focusedField != 0 && focusedField == ImGui.GetID(id);
        var hovered = ImGui.IsMouseHoveringRect(min, max);
        var edge = error ? Style.Danger.Fill : focused ? Style.Accent.Fill : (hovered ? Style.AccentLine : Style.CardLine);
        var width = Px(Style.LineWidth) * (focused || error ? 2f : 1f);
        painter.Surface(ImGui.GetWindowDrawList(), min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, edge, width);
    }

    private bool InnerInput(string id, ref string value, int maxLength, string? hint, Vector2 start, float width, float height)
    {
        var fieldId = ImGui.GetID(id);
        var textHeight = ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(start.X, start.Y + ((height - textHeight) * 0.5f)));

        // The stock input draws only text and caret here; frame and border are the shape above.
        ImGui.PushStyleColor(ImGuiCol.FrameBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushID(id);
        ImGui.SetNextItemWidth(MathF.Max(1f, width));
        var changed = hint is null
            ? ImGui.InputText("##value", ref value, maxLength)
            : ImGui.InputTextWithHint("##value", hint, ref value, maxLength);
        var active = ImGui.IsItemActive();
        ImGui.PopID();
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(3);

        if (active)
        {
            focusedField = fieldId;
        }
        else if (focusedField == fieldId)
        {
            focusedField = 0;
        }

        return changed;
    }

    private static void EndField(Vector2 min, Vector2 max)
    {
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);
    }
}
