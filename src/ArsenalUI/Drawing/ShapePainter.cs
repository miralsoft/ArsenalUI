using System.Numerics;
using ArsenalUI.Core.Geometry;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// Draws every surface of every component, which is what makes a change of shape reach all of
/// them. A surface is an edge plus an inset fill, so the edge keeps its width along cut and
/// rounded corners alike. One buffer per painter, reused, so drawing allocates nothing (UI-05).
/// </summary>
internal sealed class ShapePainter
{
    private const int ArcSegments = 5;

    private readonly Vector2[] buffer = new Vector2[ShapeGeometry.MaxPoints(ShapeKind.Round, ArcSegments)];

    /// <summary>Fills a shape, with an edge of <paramref name="edgeWidth"/> where the edge colour is visible.</summary>
    public void Surface(ImDrawListPtr drawList, Vector2 min, Vector2 max, ShapeKind kind, Corners corners, uint fill, uint edge, float edgeWidth)
    {
        var hasEdge = Alpha(edge) > 0 && edgeWidth > 0f;
        var hasFill = Alpha(fill) > 0;

        if (hasEdge && hasFill && Alpha(fill) == 0xFF)
        {
            // Opaque fill: the edge colour fills the whole shape and the fill covers all but a
            // parallel band of edgeWidth. Crisper than a stroke on a facet corner.
            Fill(drawList, min, max, kind, corners, 0f, edge);
            Fill(drawList, min, max, kind, corners, edgeWidth, fill);
            return;
        }

        if (hasFill)
        {
            Fill(drawList, min, max, kind, corners, hasEdge ? edgeWidth : 0f, fill);
        }

        if (hasEdge)
        {
            Stroke(drawList, min, max, kind, corners, edgeWidth * 0.5f, edge, edgeWidth);
        }
    }

    /// <summary>Fills the outline running <paramref name="inset"/> inside the shape.</summary>
    public void Fill(ImDrawListPtr drawList, Vector2 min, Vector2 max, ShapeKind kind, Corners corners, float inset, uint color)
    {
        var count = ShapeGeometry.Outline(buffer, min, max, kind, corners, inset, ArcSegments);
        if (count >= 3)
        {
            drawList.AddConvexPolyFilled(ref buffer[0], count, color);
        }
    }

    /// <summary>Strokes the outline running <paramref name="inset"/> inside the shape.</summary>
    public void Stroke(ImDrawListPtr drawList, Vector2 min, Vector2 max, ShapeKind kind, Corners corners, float inset, uint color, float thickness)
    {
        var count = ShapeGeometry.Outline(buffer, min, max, kind, corners, inset, ArcSegments);
        if (count >= 2)
        {
            drawList.AddPolyline(ref buffer[0], count, color, ImDrawFlags.Closed, thickness);
        }
    }

    private static uint Alpha(uint abgr) => abgr >> 24;
}
