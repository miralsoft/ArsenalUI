using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using ArsenalUI.Drawing;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A whole-number field with minus and plus buttons on its right, the label above it.
    /// Typing is possible too; the value is kept within the range.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="value">The value.</param>
    /// <param name="min">The smallest value.</param>
    /// <param name="max">The largest value.</param>
    /// <param name="step">How far one click moves it.</param>
    /// <returns>True on the frame the value changed.</returns>
    /// <param name="error">A sentence on what is wrong, shown under the field; null when it is fine.</param>
    public bool NumberField(string label, ref int value, int min = int.MinValue, int max = int.MaxValue, int step = 1, string? error = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        FieldLabel(label);
        var (fieldMin, fieldMax) = FieldRect();
        var height = fieldMax.Y - fieldMin.Y;
        DrawFieldShape(label, fieldMin, fieldMax, error is not null);

        var old = value;
        var padX = Px(Style.SpaceUnit * 3f);
        var buttons = height * 2f;
        var textHeight = ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(fieldMin.X + padX, fieldMin.Y + ((height - textHeight) * 0.5f)));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, 0u);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushID(label);
        ImGui.SetNextItemWidth(MathF.Max(1f, fieldMax.X - fieldMin.X - buttons - (padX * 2f)));
        using (Font(FontRole.Numeric))
        {
            ImGui.InputInt("##value", ref value, 0, 0);
        }

        var active = ImGui.IsItemActive();
        var fieldId = ImGui.GetID(label);
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor(3);

        var drawList = ImGui.GetWindowDrawList();
        var line = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        var mark = height * 0.32f;
        for (var i = 0; i < 2; i++)
        {
            var bMin = new Vector2(fieldMax.X - (height * (2 - i)), fieldMin.Y);
            ImGui.SetCursorScreenPos(bMin);
            ImGui.PushID(i);
            if (Clickable("##step", new Vector2(height)))
            {
                value = i == 0 ? SaturatingAdd(value, -step) : SaturatingAdd(value, step);
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            if (hovered)
            {
                drawList.AddRectFilled(bMin + new Vector2(Px(3f)), bMin + new Vector2(height - Px(3f)), Style.Card);
            }

            var c = bMin + new Vector2(height * 0.5f);
            var ink = hovered ? Style.AccentText : Style.TextSecondary;
            drawList.AddLine(c - new Vector2(mark * 0.5f, 0f), c + new Vector2(mark * 0.5f, 0f), ink, line);
            if (i == 1)
            {
                drawList.AddLine(c - new Vector2(0f, mark * 0.5f), c + new Vector2(0f, mark * 0.5f), ink, line);
            }
        }

        drawList.AddLine(new Vector2(fieldMax.X - buttons, fieldMin.Y + Px(6f)), new Vector2(fieldMax.X - buttons, fieldMax.Y - Px(6f)), Style.Rule, Px(Style.LineWidth));
        ImGui.PopID();

        if (active)
        {
            focusedField = fieldId;
        }
        else if (focusedField == fieldId)
        {
            focusedField = 0;
        }

        value = Math.Clamp(value, min, max);
        EndField(fieldMin, fieldMax);
        FieldError(error);
        return value != old;

        static int SaturatingAdd(int a, int b) => (int)Math.Clamp((long)a + b, int.MinValue, int.MaxValue);
    }

    /// <summary>
    /// One row of a key and value list: the key muted on the left, the value on the right, a rule
    /// beneath. Call once per row.
    /// </summary>
    public void KeyValue(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();

        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 3f);
        ImGui.Dummy(new Vector2(width, height));

        var drawList = ImGui.GetWindowDrawList();
        var y = min.Y + ((height - lineHeight) * 0.5f);
        SafeText.Draw(drawList, new Vector2(min.X, y), Style.TextMuted, key);
        // The value in the figure face, as list values and table numbers; words in it in the body face.
        var valueSize = FiguresSize(value);
        DrawFigures(drawList, new Vector2(min.X + width - valueSize.X, min.Y + ((height - valueSize.Y) * 0.5f)), Style.Text, value);
        drawList.AddLine(new Vector2(min.X, min.Y + height), new Vector2(min.X + width, min.Y + height), Style.Rule, Px(Style.LineWidth));
    }

    /// <summary>
    /// What a view shows when it has nothing to show: an icon in a quiet ring, a heading and a line
    /// that says what to do next. Centred in the available width.
    /// </summary>
    public void EmptyState(string title, string text, FontAwesomeIcon icon = FontAwesomeIcon.Inbox)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();

        // Always from the start of a line, centred in the whole content area, whatever stood on the
        // line before (after hidden setting rows the cursor can be left at the right).
        if (ImGui.GetCursorScreenPos().X > LineStart() + 1f)
        {
            ImGui.NewLine();
        }

        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var ring = Px(64f);
        var drawList = ImGui.GetWindowDrawList();
        var center = new Vector2(min.X + (width * 0.5f), min.Y + Px(Style.SpaceUnit * 3f) + (ring * 0.5f));
        drawList.AddCircleFilled(center, ring * 0.5f, Style.HouseSoft, 48);
        drawList.AddCircle(center, ring * 0.5f, Style.House.Fill & 0x66FFFFFFu, 48, Px(Style.LineWidth));
        DrawIcon(drawList, icon, center, Style.HouseText);

        var y = center.Y + (ring * 0.5f) + Px(Style.SpaceUnit * 4f);
        var wrap = MathF.Min(width, Px(420f));
        using (Font(FontRole.Heading))
        {
            // The title in full, wrapped where the room is short, never cut by the window.
            var size = WrappedSize(title, wrap);
            DrawWrapped(drawList, new Vector2(center.X - (size.X * 0.5f), y), Style.Title, title, wrap);
            y += size.Y + Px(Style.SpaceUnit * 2f);
        }

        var textSize = SafeText.Size(text, false, wrap);
        ImGui.SetCursorScreenPos(new Vector2(center.X - (MathF.Min(textSize.X, wrap) * 0.5f), y));
        ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + wrap);
        SafeText.Unformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
        ImGui.Dummy(new Vector2(width, Px(Style.SpaceUnit * 3f)));
    }
}
