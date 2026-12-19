using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Geometry;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// The one frame of everything that floats over a window, tooltips, popovers, menus, dialogs and
    /// the tour's card: a soft shadow, the surface in the theme's shape, the two cut corners traced
    /// in the accent, and, for a panel that belongs to an element, a small pointer towards it.
    /// </summary>
    /// <param name="drawList">The floating window's draw list.</param>
    /// <param name="min">The panel's top left.</param>
    /// <param name="max">The panel's bottom right.</param>
    /// <param name="pointTo">The point of the element it belongs to, or null for no pointer.</param>
    /// <param name="accent">The colour of the traced corners, or null for the accent.</param>
    internal void FloatingFrame(ImDrawListPtr drawList, Vector2 min, Vector2 max, Vector2? pointTo = null, uint? accent = null)
    {
        var corner = Px(Style.CardCorner * 0.7f);
        var corners = Style.Shape switch
        {
            ShapeKind.Cut => Corners.Diagonal(corner),
            ShapeKind.Round => Corners.All(corner),
            _ => default,
        };

        // Shadow and pointer reach past the window, so the clip is widened for them.
        var reach = Px(14f);
        drawList.PushClipRect(min - new Vector2(reach), max + new Vector2(reach), false);

        // The shadow: a few widening, fading layers below and to the right.
        for (var layer = 3; layer >= 1; layer--)
        {
            var spread = Px(2f * layer);
            var shift = new Vector2(Px(1f), Px(2f + layer));
            painter.Fill(drawList, min - new Vector2(spread * 0.5f) + shift, max + new Vector2(spread * 0.5f) + shift, Style.Shape, corners, 0f, PackedColor.Fade(0xFF000000u, 0.12f));
        }

        painter.Surface(drawList, min, max, Style.Shape, corners, Style.Popup, Style.Edge, Px(Style.LineWidth));

        var ink = accent ?? Style.Accent.Fill;
        var thickness = Px(1.6f);
        var arm = MathF.Max(corner * 1.6f, Px(14f));
        if (Style.Shape == ShapeKind.Cut)
        {
            // Along each cut facet and a little way along the edges either side of it.
            drawList.AddLine(new Vector2(min.X, min.Y + corner + arm), new Vector2(min.X, min.Y + corner), ink, thickness);
            drawList.AddLine(new Vector2(min.X, min.Y + corner), new Vector2(min.X + corner, min.Y), ink, thickness);
            drawList.AddLine(new Vector2(min.X + corner, min.Y), new Vector2(min.X + corner + arm, min.Y), ink, thickness);
            drawList.AddLine(new Vector2(max.X, max.Y - corner - arm), new Vector2(max.X, max.Y - corner), ink, thickness);
            drawList.AddLine(new Vector2(max.X, max.Y - corner), new Vector2(max.X - corner, max.Y), ink, thickness);
            drawList.AddLine(new Vector2(max.X - corner, max.Y), new Vector2(max.X - corner - arm, max.Y), ink, thickness);
        }
        else
        {
            // Round and square shapes: brackets at the same two corners.
            drawList.AddLine(new Vector2(min.X, min.Y + arm), new Vector2(min.X, min.Y + (corner * 0.5f)), ink, thickness);
            drawList.AddLine(new Vector2(min.X + (corner * 0.5f), min.Y), new Vector2(min.X + arm, min.Y), ink, thickness);
            drawList.AddLine(new Vector2(max.X, max.Y - arm), new Vector2(max.X, max.Y - (corner * 0.5f)), ink, thickness);
            drawList.AddLine(new Vector2(max.X - (corner * 0.5f), max.Y), new Vector2(max.X - arm, max.Y), ink, thickness);
        }

        if (pointTo is { } target)
        {
            // A small pointer on the edge facing the element, clear of the cut corners.
            var size = Px(7f);
            var x = Math.Clamp(target.X, min.X + corner + arm + size, max.X - corner - arm - size);
            if (target.Y < min.Y)
            {
                var tip = new Vector2(x, min.Y - size);
                drawList.AddTriangleFilled(new Vector2(x - size, min.Y + Px(1f)), tip, new Vector2(x + size, min.Y + Px(1f)), Style.Popup);
                drawList.AddLine(new Vector2(x - size, min.Y), tip, Style.Edge, Px(Style.LineWidth));
                drawList.AddLine(tip, new Vector2(x + size, min.Y), Style.Edge, Px(Style.LineWidth));
            }
            else if (target.Y > max.Y)
            {
                var tip = new Vector2(x, max.Y + size);
                drawList.AddTriangleFilled(new Vector2(x - size, max.Y - Px(1f)), new Vector2(x + size, max.Y - Px(1f)), tip, Style.Popup);
                drawList.AddLine(new Vector2(x - size, max.Y), tip, Style.Edge, Px(Style.LineWidth));
                drawList.AddLine(tip, new Vector2(x + size, max.Y), Style.Edge, Px(Style.LineWidth));
            }
        }

        drawList.PopClipRect();
    }
}
