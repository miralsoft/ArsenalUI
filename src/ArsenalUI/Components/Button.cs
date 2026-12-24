using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>The kinds of button, from the strongest to the quietest.</summary>
public enum ButtonKind
{
    /// <summary>Filled with the plugin's accent: the one primary action of a view.</summary>
    Fill,

    /// <summary>A quiet accent fill with an accent edge: secondary actions.</summary>
    Tonal,

    /// <summary>In the theme's house colour: actions about the plugin itself rather than the task.</summary>
    House,

    /// <summary>Text only: the quietest action, for example "show more".</summary>
    Text,

    /// <summary>Destructive: deleting, resetting, leaving.</summary>
    Danger,
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A button. Returns true on the frame it is clicked. A disabled button keeps its place, loses
    /// its fill (so it reads as disabled by shape, not only by colour) and never returns true.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="kind">How strong the button is.</param>
    /// <param name="enabled">Whether it can be clicked.</param>
    public bool Button(string label, ButtonKind kind = ButtonKind.Fill, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }

        return ButtonCore(label, kind, enabled, 0f, out _, out _);
    }

    /// <summary>
    /// A button with an icon before its text and a description shown on hover, for example what a
    /// tool does. Otherwise as <see cref="Button(string, ButtonKind, bool)"/>.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only; empty for an icon button.</param>
    /// <param name="icon">The icon, from Dalamud's FontAwesome set.</param>
    /// <param name="kind">How strong the button is.</param>
    /// <param name="enabled">Whether it can be clicked.</param>
    /// <param name="description">What it does, shown on hover; null for none.</param>
    public bool Button(string label, FontAwesomeIcon icon, ButtonKind kind = ButtonKind.Fill, bool enabled = true, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }

        var clicked = ButtonCore(label, kind, enabled, 0f, out _, out _, 0f, icon);
        if (description is not null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ShowTooltip(description);
        }

        return clicked;
    }

    /// <summary>
    /// The button, with room for a mark on its right (a menu chevron), at least
    /// <paramref name="minWidth"/> wide, with an optional icon before the text; empty text makes it square.
    /// </summary>
    private bool ButtonCore(string label, ButtonKind kind, bool enabled, float extraRight, out Vector2 min, out Vector2 max, float minWidth = 0f, FontAwesomeIcon? icon = null)
    {
        enabled &= !InDisabled;
        scoped ReadOnlySpan<char> text = Label.Visible(label);
        var textSize = SafeText.Size(text);
        var height = MathF.Max(ControlHeight, textSize.Y + Px(Style.SpaceUnit));
        Span<char> cutBuffer = stackalloc char[MaxStackText];
        var iconWidth = icon is null ? 0f : ImGui.GetTextLineHeight() + (text.IsEmpty ? 0f : Px(Style.SpaceUnit * 2f));
        var size = text.IsEmpty && icon is null
            ? new Vector2(height, height)
            : text.IsEmpty
                ? new Vector2(height, height)
                : new Vector2(MathF.Max(minWidth, iconWidth + textSize.X + (Px(Style.ButtonPaddingX) * 2f) + extraRight), height);
        if (sameWidthOpen && !text.IsEmpty)
        {
            // In a SameWidth group: noted for the group, drawn at the widest of last frame.
            sameWidthNow = MathF.Max(sameWidthNow, size.X);
            size.X = MathF.Max(size.X, sameWidthTarget);
        }

        // In a table cell: a button wider than the whole cell shows its icon only, or its label cut
        // with "...", the full label on hover; one that would pass the cell's edge beside the one
        // before it goes to the cell's next line.
        CellItemNeeds(size.X);
        var cut = false;
        if (InTableCell && !text.IsEmpty)
        {
            var cell = tableContentRight - tableContentLeft;
            if (size.X > cell + 0.5f)
            {
                cut = true;
                if (icon is not null)
                {
                    text = default;
                    textSize = Vector2.Zero;
                    iconWidth = ImGui.GetTextLineHeight();
                    size = new Vector2(height, height);
                }
                else
                {
                    Ellipsize(text, MathF.Max(Px(8f), cell - (Px(Style.ButtonPaddingX) * 2f) - extraRight), cutBuffer, out text);
                    textSize = SafeText.Size(text);
                    size.X = MathF.Max(height, cell);
                }
            }

            WrapIfNeeded(size.X);
        }

        ImGui.AlignTextToFramePadding();
        min = ImGui.GetCursorScreenPos();

        if (!enabled)
        {
            ImGui.BeginDisabled();
        }

        var clicked = Clickable(label, size) && enabled;
        var hovered = enabled && ImGui.IsItemHovered();
        CellItemDrawn();
        var held = enabled && ImGui.IsItemActive();
        var hover = Animate(ImGui.GetID(label), hovered);

        if (!enabled)
        {
            ImGui.EndDisabled();
        }

        max = min + size;
        if (cut && ImGui.IsItemHovered())
        {
            ShowTooltip(Label.Visible(label));
        }

        var press = held ? new Vector2(0f, Px(1f)) : Vector2.Zero;
        var (fill, edge, ink) = ButtonColors(kind, enabled, false);
        var (hoverFill, hoverEdge, hoverInk) = ButtonColors(kind, enabled, true);
        fill = PackedColor.Lerp(fill, hoverFill, hover);
        edge = PackedColor.Lerp(edge == 0u ? hoverEdge & 0x00FFFFFFu : edge, hoverEdge == 0u ? edge & 0x00FFFFFFu : hoverEdge, hover);
        ink = PackedColor.Lerp(ink, hoverInk, hover);
        var drawList = ImGui.GetWindowDrawList();

        if (kind != ButtonKind.Text || !enabled)
        {
            painter.Surface(drawList, min + press, max + press, Style.Shape, CornersFor(Style.ButtonCorner), fill, edge, Px(Style.LineWidth));
        }

        var textPos = min + press + ((size - new Vector2(extraRight - iconWidth, 0f) - textSize) * 0.5f);
        if (icon is { } glyph)
        {
            var iconCentre = text.IsEmpty
                ? min + press + (size * 0.5f)
                : new Vector2(textPos.X - iconWidth + (ImGui.GetTextLineHeight() * 0.5f), min.Y + press.Y + (size.Y * 0.5f));
            DrawIcon(drawList, glyph, iconCentre, ink);
        }

        SafeText.Draw(drawList, textPos, ink, text);

        if (kind == ButtonKind.Text && hover > 0f)
        {
            // Hover on a text button is an underline as well as a colour change (UI-03); it grows from the middle.
            var y = textPos.Y + textSize.Y + Px(1f);
            var half = textSize.X * 0.5f * hover;
            var mid = textPos.X + (textSize.X * 0.5f);
            drawList.AddLine(new(mid - half, y), new(mid + half, y), ink, Px(Style.LineWidth));
        }

        return clicked;
    }

    private (uint Fill, uint Edge, uint Ink) ButtonColors(ButtonKind kind, bool enabled, bool hovered)
    {
        if (!enabled)
        {
            // One disabled look, whether through the parameter or inside ImGui's BeginDisabled.
            return (0u, style.Rule, style.TextMuted);
        }

        return kind switch
        {
            ButtonKind.Fill => (hovered ? Style.AccentHover : Style.Accent.Fill, 0u, Style.Accent.Text),
            ButtonKind.Tonal => (Style.AccentSoft, hovered ? Style.Accent.Fill : Style.AccentLine, Style.AccentText),
            ButtonKind.House => (Style.HouseSoft, hovered ? Style.House.Fill : Style.Edge, Style.HouseText),
            ButtonKind.Danger => (Style.Danger.Fill, hovered ? Style.Danger.Text : 0u, Style.Danger.Text),
            _ => (0u, 0u, LinkInk),
        };
    }
}
