using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>The action bar for a multiple selection, sliding up from the bottom of the content.</summary>
    private void DrawBulkBar(ArsenalWindow window, Vector2 contentMin, Vector2 contentMax)
    {
        ImGui.PushID("##bulk");
        var shown = Animate(ImGui.GetID("##bulk-bar"), window.BulkRequested, 1.2f);
        ImGui.PopID();
        window.BulkRequested = false;
        if (shown <= 0.01f || window.BulkActions is not { } actions)
        {
            return;
        }

        var height = Px(Style.ButtonHeight) + Px(Style.SpaceUnit * 4f);
        var width = MathF.Min(Px(620f), contentMax.X - contentMin.X - Px(40f));
        var x = contentMin.X + ((contentMax.X - contentMin.X - width) * 0.5f);
        var y = contentMax.Y - ((height + Px(Style.Gap)) * shown);
        ImGui.SetCursorScreenPos(new Vector2(x, y));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("##bulk", new Vector2(width, height), false, OverlayFlags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        var min = ImGui.GetWindowPos();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.CardCorner * 0.6f), PackedColor.Fade(Style.Popup, shown), Style.Accent.Fill, Px(Style.LineWidth) * 1.5f);

        var pad = Px(Style.SpaceUnit * 3f);
        var lineHeight = ImGui.GetTextLineHeight();
        var label = string.Format(CultureInfo.CurrentCulture, host.Texts.FiltersSelected, window.BulkCount);
        using (Font(FontRole.Numeric))
        {
            SafeText.Draw(drawList, min + new Vector2(pad, (height - lineHeight) * 0.5f), Style.AccentText, label);
        }

        var buttonY = min.Y + ((height - Px(Style.ButtonHeight)) * 0.5f);
        ImGui.SetCursorScreenPos(new Vector2(min.X + pad + SafeText.Size(label).X + Px(Style.Gap), buttonY));
        for (var i = 0; i < actions.Count; i++)
        {
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            }

            ImGui.PushID(i);
            if (Button(actions[i].Title, i == 0 ? ButtonKind.Fill : ButtonKind.Tonal))
            {
                actions[i].Run();
            }

            ImGui.PopID();
        }

        var close = Px(Style.ButtonHeight) * 0.8f;
        var closeMin = new Vector2(min.X + width - pad - close, min.Y + ((height - close) * 0.5f));
        if (TitleBarButton("##bulk-clear", closeMin, close, host.Texts.ClearFilters, out var hovered))
        {
            window.BulkClear?.Invoke();
        }

        var mark = close * 0.4f;
        Glyphs.Cross(drawList, closeMin + new Vector2((close - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, MathF.Max(1f, Px(1.5f)));
        ImGui.EndChild();
    }
}
