using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Themes;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// Styles the stock ImGui widgets (text input, combo, scrollbar, tooltip, popup, table) from the
/// theme, so a plugin's own native controls follow the theme too. Every push is counted and popped
/// by the frame scope in the same draw call: ImGui's style stack is shared by every plugin, and an
/// unbalanced push restyles the next one that draws (UI-04).
/// </summary>
internal static class NativeStyle
{
    /// <summary>How many colours and variables were pushed.</summary>
    internal readonly record struct Pushes(int Colors, int Vars);

    public static Pushes Push(ThemeStyle style, float scale)
    {
        var colors = 0;
        void C(ImGuiCol slot, uint value)
        {
            ImGui.PushStyleColor(slot, value);
            colors++;
        }

        C(ImGuiCol.Text, style.Text);
        C(ImGuiCol.TextDisabled, style.TextMuted);
        C(ImGuiCol.PopupBg, style.Popup);
        C(ImGuiCol.Border, style.CardLine);
        C(ImGuiCol.FrameBg, style.Field);
        C(ImGuiCol.FrameBgHovered, style.Card);
        C(ImGuiCol.FrameBgActive, style.AccentSoft);
        C(ImGuiCol.TitleBg, style.TitleBar);
        C(ImGuiCol.TitleBgActive, style.TitleBar);
        C(ImGuiCol.TitleBgCollapsed, style.TitleBar);
        C(ImGuiCol.ScrollbarBg, style.Field);
        C(ImGuiCol.ScrollbarGrab, style.Edge);
        C(ImGuiCol.ScrollbarGrabHovered, style.AccentLine);
        C(ImGuiCol.ScrollbarGrabActive, style.Accent.Fill);
        C(ImGuiCol.CheckMark, style.Accent.Fill);
        C(ImGuiCol.SliderGrab, style.Accent.Fill);
        C(ImGuiCol.SliderGrabActive, style.AccentHover);
        C(ImGuiCol.Button, style.Card);
        C(ImGuiCol.ButtonHovered, style.AccentSoft);
        C(ImGuiCol.ButtonActive, style.AccentLine);
        C(ImGuiCol.Header, style.AccentSoft);
        C(ImGuiCol.HeaderHovered, style.AccentSoft);
        C(ImGuiCol.HeaderActive, style.AccentLine);
        C(ImGuiCol.Separator, style.Rule);
        C(ImGuiCol.SeparatorHovered, style.AccentLine);
        C(ImGuiCol.SeparatorActive, style.Accent.Fill);
        C(ImGuiCol.Tab, style.Card);
        C(ImGuiCol.TabHovered, style.AccentSoft);
        C(ImGuiCol.TabActive, style.AccentLine);
        C(ImGuiCol.TableHeaderBg, style.Card);
        C(ImGuiCol.TableBorderStrong, style.Edge);
        C(ImGuiCol.TableBorderLight, style.Rule);
        C(ImGuiCol.TextSelectedBg, style.AccentSoft);
        C(ImGuiCol.NavHighlight, style.Accent.Fill);

        // Native widgets are rectangles with an optional rounding; a cut theme gets square corners,
        // the nearest a stock widget can come to a facet.
        var round = style.Shape == ShapeKind.Round;
        var vars = 0;
        void V(ImGuiStyleVar slot, float value)
        {
            ImGui.PushStyleVar(slot, value);
            vars++;
        }

        V(ImGuiStyleVar.FrameRounding, round ? style.FieldCorner * scale : 0f);
        V(ImGuiStyleVar.PopupRounding, round ? style.CardCorner * scale : 0f);
        V(ImGuiStyleVar.ChildRounding, round ? style.CardCorner * scale : 0f);
        V(ImGuiStyleVar.GrabRounding, round ? style.KnobCorner * scale : 0f);
        V(ImGuiStyleVar.ScrollbarRounding, round ? style.KnobCorner * scale : 0f);
        V(ImGuiStyleVar.TabRounding, round ? style.ChipCorner * scale : 0f);
        V(ImGuiStyleVar.FrameBorderSize, style.LineWidth * scale);
        V(ImGuiStyleVar.PopupBorderSize, style.LineWidth * scale);

        return new Pushes(colors, vars);
    }

    public static void Pop(Pushes pushes)
    {
        if (pushes.Vars > 0)
        {
            ImGui.PopStyleVar(pushes.Vars);
        }

        if (pushes.Colors > 0)
        {
            ImGui.PopStyleColor(pushes.Colors);
        }
    }
}
