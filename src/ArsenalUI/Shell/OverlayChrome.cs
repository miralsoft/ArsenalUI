using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>The frame of an <see cref="ArsenalOverlay"/>: its background, the content, and while unlocked the move outline and menu.</summary>
    internal void DrawOverlay(ArsenalOverlay overlay)
    {
        ThrowIfClosed();
        ImGui.SetWindowFontScale(host.TextScale);
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        overlay.LastSize = size;
        var drawList = ImGui.GetWindowDrawList();
        var pad = Px(Style.SpaceUnit * 3f);
        var opacity = Math.Clamp(overlay.BackgroundOpacity, 0f, 1f);
        if (opacity > 0f)
        {
            painter.Surface(drawList, pos, pos + size, Style.Shape, CornersFor(Style.CardCorner), Core.Colors.PackedColor.Fade(Style.Window, opacity), Core.Colors.PackedColor.Fade(Style.CardLine, opacity), Px(1f));
        }

        ImGui.SetCursorScreenPos(pos + new Vector2(pad));
        ImGui.BeginGroup();
        overlay.DrawContent(this);
        ImGui.EndGroup();
        ImGui.SetCursorScreenPos(ImGui.GetItemRectMax());
        ImGui.Dummy(new Vector2(pad));

        if (overlay.Locked)
        {
            return;
        }

        // Unlocked: an outline in the house colour while the pointer is over it, so it reads as
        // movable, and the menu on a right-click.
        if (ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
        {
            drawList.AddRect(pos, pos + size, Style.House.Fill, Px(Style.CardCorner), ImDrawFlags.None, Px(1.5f));
            var grip = pos + new Vector2(Px(4f));
            for (var i = 0; i < 3; i++)
            {
                for (var j = 0; j < 2; j++)
                {
                    drawList.AddCircleFilled(grip + new Vector2(j * Px(3.5f), i * Px(3.5f)), Px(1.1f), Style.HouseText);
                }
            }

            if (!ImGui.IsAnyItemHovered())
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
                ShowTooltip(host.Texts.OverlayHint);
            }

            if (ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                ImGui.OpenPopup("##overlay-menu");
            }
        }

        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        if (ImGui.BeginPopup("##overlay-menu"))
        {
            ScaleText();
            if (ImGui.MenuItem(host.Texts.OverlayLock))
            {
                overlay.Locked = true;
                overlay.RaiseSettingsChanged();
            }

            var background = overlay.BackgroundOpacity;
            ImGui.SetNextItemWidth(Px(160f));
            if (Slider(host.Texts.OverlayBackground, ref background, 0f, 1f))
            {
                overlay.BackgroundOpacity = background;
                overlay.RaiseSettingsChanged();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
    }
}
