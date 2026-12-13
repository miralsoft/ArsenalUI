using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// The theme picker: one tile per theme the plugin offers, each a small picture of a window in
    /// that theme with this plugin's accent, the theme in use marked by a tick and a heavier accent
    /// edge. Shows nothing where the plugin offers no choice. The choice is applied at once; save
    /// <see cref="ArsenalUi.Selection"/> on <see cref="ArsenalUi.ThemeChanged"/>.
    /// </summary>
    /// <returns>True on the frame the player picked another theme or changed the accent option.</returns>
    public bool ThemePicker()
    {
        ThrowIfClosed();
        var themes = host.OfferedThemes;
        if (themes.Count == 0)
        {
            return false;
        }

        var current = host.Selection.ThemeId ?? host.Options.DefaultThemeId;
        var tile = new Vector2(Px(176f), Px(124f));
        var gap = Px(Style.Gap * 0.75f);
        var start = ImGui.GetCursorScreenPos();
        var right = start.X + ImGui.GetContentRegionAvail().X;
        var x = start.X;
        var changed = false;

        float nameHeight;
        using (Font(FontRole.Small))
        {
            nameHeight = ImGui.GetTextLineHeight();
        }

        var cell = tile + new Vector2(0f, nameHeight + Px(Style.SpaceUnit * 2f));
        ImGui.PushID("##theme-picker");
        for (var i = 0; i < themes.Count; i++)
        {
            var id = themes[i];
            if (i > 0)
            {
                if (x + gap + tile.X > right)
                {
                    x = start.X;
                }
                else
                {
                    ImGui.SameLine(0f, gap);
                    x += gap;
                }
            }

            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            var rowId = ImGui.GetID("##tile");
            if (ImGui.InvisibleButton("##tile", cell) && !string.Equals(id, current, StringComparison.Ordinal))
            {
                host.Select(host.Selection with { ThemeId = id });
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var chosen = string.Equals(id, current, StringComparison.Ordinal);
            DrawThemeTile(id, min, tile, chosen, Animate(rowId, hovered));
            x += tile.X;
        }

        ImGui.PopID();

        if (host.Options.PluginOverride is not null && !string.Equals(current, host.Options.DefaultThemeId, StringComparison.Ordinal))
        {
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
            var keep = host.Selection.KeepAccent;
            if (Switch(host.Texts.PickerKeepAccent, ref keep))
            {
                host.Select(host.Selection with { KeepAccent = keep });
                changed = true;
            }
        }

        return changed;
    }

    private void DrawThemeTile(string id, Vector2 min, Vector2 size, bool chosen, float hover)
    {
        var p = host.Preview(id);
        var drawList = ImGui.GetWindowDrawList();
        var max = min + size;
        var line = Px(Style.LineWidth);
        var corner = Px(p.WindowCorner * 0.7f);
        var corners = p.Shape switch
        {
            ShapeKind.Cut => Corners.Diagonal(corner),
            ShapeKind.Round => Corners.All(corner),
            _ => default,
        };

        var edge = chosen ? Style.Accent.Fill : Core.Colors.PackedColor.Lerp(p.Edge, Style.AccentLine, hover);
        painter.Surface(drawList, min, max, p.Shape, corners, p.Window, edge, chosen ? line * 2f : line);

        // The title bar: a strip with a diamond, a stand-in title and the house seam beneath.
        var bar = Px(20f);
        painter.Fill(drawList, min, new Vector2(max.X, min.Y + bar), p.Shape, new Corners(corners.TopLeft, corners.TopRight, 0f, 0f), chosen ? line * 2f : line, p.TitleBar);
        var seamEnd = min.X + (size.X * 0.5f);
        drawList.AddRectFilledMultiColor(new Vector2(min.X + Px(4f), min.Y + bar - Px(1.5f)), new Vector2(seamEnd, min.Y + bar), p.House.Fill, p.House.Fill & 0x00FFFFFFu, p.House.Fill & 0x00FFFFFFu, p.House.Fill);
        Glyphs.Diamond(drawList, min + new Vector2(Px(8f), (bar - Px(7f)) * 0.5f), Px(7f), p.House.Fill, filled: true, line);
        drawList.AddRectFilled(min + new Vector2(Px(19f), (bar * 0.5f) - Px(1.5f)), min + new Vector2(Px(64f), (bar * 0.5f) + Px(1.5f)), p.Title);

        // A card with a primary button, a chip and an ok marker, in the theme's shapes.
        var cardMin = min + new Vector2(Px(10f), bar + Px(10f));
        var cardMax = max - new Vector2(Px(10f), Px(10f));
        var cardCorner = Px(p.CardCorner * 0.5f);
        var cardCorners = p.Shape == ShapeKind.Cut ? Corners.Diagonal(cardCorner) : p.Shape == ShapeKind.Round ? Corners.All(cardCorner) : default;
        painter.Surface(drawList, cardMin, cardMax, p.Shape, cardCorners, p.Card, p.CardLine, line);
        drawList.AddRectFilled(cardMin + new Vector2(Px(8f), Px(9f)), cardMin + new Vector2(Px(11f), Px(17f)), p.House.Fill);
        drawList.AddRectFilled(cardMin + new Vector2(Px(15f), Px(11f)), cardMin + new Vector2(Px(70f), Px(15f)), p.Title);

        var small = Px(p.ButtonCorner * 0.5f);
        var smallCorners = p.Shape == ShapeKind.Cut ? Corners.Diagonal(small) : p.Shape == ShapeKind.Round ? Corners.All(small) : default;
        var row = cardMin + new Vector2(Px(8f), Px(26f));
        painter.Fill(drawList, row, row + new Vector2(Px(44f), Px(16f)), p.Shape, smallCorners, 0f, p.Accent.Fill);
        var chip = row + new Vector2(Px(50f), 0f);
        painter.Surface(drawList, chip, chip + new Vector2(Px(36f), Px(16f)), p.Shape, smallCorners, p.AccentSoft, p.Accent.Fill, line);
        var badge = row + new Vector2(Px(92f), Px(2f));
        painter.Fill(drawList, badge, badge + new Vector2(Px(36f), Px(12f)), p.Shape, smallCorners, 0f, p.Ok.Fill);

        // The name beneath, with a tick and "in use" on the chosen one.
        using (Font(FontRole.Small))
        {
            var name = host.Registry.TryGet(id, out var document) && document.Name.Length > 0 ? document.Name : id;
            var y = max.Y + Px(Style.SpaceUnit * 1.5f);
            var x = min.X;
            if (chosen)
            {
                var mark = ImGui.GetTextLineHeight() * 0.8f;
                Glyphs.Check(drawList, new Vector2(x, y + Px(1f)), mark, Style.AccentText, MathF.Max(1f, line * 1.5f));
                x += mark + Px(Style.SpaceUnit * 1.5f);
            }

            drawList.AddText(new Vector2(x, y), chosen ? Style.AccentText : Style.TextSecondary, name);
            if (chosen)
            {
                var inUse = host.Texts.PickerCurrent;
                var width = ImGui.CalcTextSize(inUse).X;
                drawList.AddText(new Vector2(max.X - width, y), Style.TextMuted, inUse);
            }
        }
    }
}
