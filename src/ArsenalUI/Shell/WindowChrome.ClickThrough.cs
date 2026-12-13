using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const string ClickThroughOffText = "Click-through is on: clicks reach the game. Click here to turn it off.";

    private const ImGuiWindowFlags HandleFlags =
        ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings |
        ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;

    /// <summary>
    /// While click-through is on, the window takes no input at all, including its own title bar.
    /// This small window of its own sits where the close button is and stays clickable: a hand that
    /// turns click-through off again (Dalamud profile, reachability). Its name carries the plugin's
    /// id like every root-level window of the library.
    /// </summary>
    private void DrawClickThroughHandle(ArsenalWindow window)
    {
        if (!window.ClickThrough || window.CloseButtonSize <= 0f)
        {
            return;
        }

        var size = window.CloseButtonSize;
        ImGui.SetNextWindowPos(window.CloseButtonMin);
        ImGui.SetNextWindowSize(new Vector2(size));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        if (ImGui.Begin(window.HandleName, HandleFlags))
        {
            var min = ImGui.GetWindowPos();
            var clicked = ImGui.InvisibleButton("##hand", new Vector2(size));
            var hovered = ImGui.IsItemHovered();
            var drawList = ImGui.GetWindowDrawList();
            painter.Fill(drawList, min, min + new Vector2(size), Style.Shape, CornersFor(Style.ButtonCorner), 0f, hovered ? Style.Accent.Fill : Style.AccentSoft);
            DrawIcon(drawList, FontAwesomeIcon.HandPointer, min + new Vector2(size * 0.5f), hovered ? Style.Accent.Text : Style.AccentText);
            if (hovered)
            {
                ShowTooltip(ClickThroughOffText);
            }

            if (clicked)
            {
                window.ClickThrough = false;
            }
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
    }
}
