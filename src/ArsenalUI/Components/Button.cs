using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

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

        var text = Label.Visible(label);
        var textSize = ImGui.CalcTextSize(text);
        var size = new Vector2(textSize.X + (Px(Style.ButtonPaddingX) * 2f), MathF.Max(Px(Style.ButtonHeight), textSize.Y + Px(Style.SpaceUnit)));
        var min = ImGui.GetCursorScreenPos();

        if (!enabled)
        {
            ImGui.BeginDisabled();
        }

        var clicked = ImGui.InvisibleButton(label, size) && enabled;
        var hovered = enabled && ImGui.IsItemHovered();
        var held = enabled && ImGui.IsItemActive();

        if (!enabled)
        {
            ImGui.EndDisabled();
        }

        var max = min + size;
        var press = held ? new Vector2(0f, Px(1f)) : Vector2.Zero;
        var (fill, edge, ink) = ButtonColors(kind, enabled, hovered);
        var drawList = ImGui.GetWindowDrawList();

        if (kind != ButtonKind.Text || !enabled)
        {
            painter.Surface(drawList, min + press, max + press, Style.Shape, CornersFor(Style.ButtonCorner), fill, edge, Px(Style.LineWidth));
        }

        var textPos = min + press + ((size - textSize) * 0.5f);
        drawList.AddText(textPos, ink, text);

        if (kind == ButtonKind.Text && hovered)
        {
            // Hover on a text button is an underline as well as a colour change (UI-03).
            var y = textPos.Y + textSize.Y + Px(1f);
            drawList.AddLine(new(textPos.X, y), new(textPos.X + textSize.X, y), ink, Px(Style.LineWidth));
        }

        return clicked;
    }

    private (uint Fill, uint Edge, uint Ink) ButtonColors(ButtonKind kind, bool enabled, bool hovered)
    {
        if (!enabled)
        {
            return (0u, Style.Rule, Style.TextMuted);
        }

        return kind switch
        {
            ButtonKind.Fill => (hovered ? Style.AccentHover : Style.Accent.Fill, 0u, Style.Accent.Text),
            ButtonKind.Tonal => (Style.AccentSoft, hovered ? Style.Accent.Fill : Style.AccentLine, Style.AccentText),
            ButtonKind.House => (Style.HouseSoft, hovered ? Style.House.Fill : Style.Edge, Style.HouseText),
            ButtonKind.Danger => (Style.Danger.Fill, hovered ? Style.Danger.Text : 0u, Style.Danger.Text),
            _ => (0u, 0u, hovered ? Style.AccentText : Style.Accent.Fill),
        };
    }
}
