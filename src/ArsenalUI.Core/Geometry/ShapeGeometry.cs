using System.Numerics;

namespace ArsenalUI.Core.Geometry;

/// <summary>The corner treatment shared by every component (token <c>shape.kind</c>).</summary>
public enum ShapeKind
{
    /// <summary>Corners cut at 45 degrees, the Arsenal facet.</summary>
    Cut,

    /// <summary>Rounded corners.</summary>
    Round,

    /// <summary>Square corners; corner sizes are ignored.</summary>
    Square,
}

/// <summary>Corner sizes, clockwise from the top left, in pixels.</summary>
public readonly record struct Corners(float TopLeft, float TopRight, float BottomRight, float BottomLeft)
{
    /// <summary>The same size on all four corners.</summary>
    public static Corners All(float size) => new(size, size, size, size);

    /// <summary>The Arsenal default: top left and bottom right only, like a ground blade.</summary>
    public static Corners Diagonal(float size) => new(size, 0f, size, 0f);
}

/// <summary>
/// Outlines for the shape painter. Pure arithmetic so it can be tested and cached: the ImGui
/// layer fills the returned polygon (always convex) and strokes it, and keeps the result per size
/// until the theme or the size changes.
/// </summary>
public static class ShapeGeometry
{
    private static readonly float CutInsetFactor = 2f - MathF.Sqrt(2f);

    /// <summary>Parses the <c>shape.kind</c> token; anything unknown reads as the default, cut.</summary>
    public static ShapeKind ParseKind(string? text) => text switch
    {
        "round" => ShapeKind.Round,
        "square" => ShapeKind.Square,
        _ => ShapeKind.Cut,
    };

    /// <summary>
    /// The outline of a rectangle with the given corners, clockwise from the top edge's start,
    /// optionally inset (for the fill inside an edge). Where two corners on one side would overlap,
    /// all four are scaled down by the same factor, as CSS does for border radii, so a deep corner
    /// on a short shape cannot fold it over itself while a single deep corner stays as asked.
    /// </summary>
    /// <param name="min">Top-left of the outer rectangle.</param>
    /// <param name="max">Bottom-right of the outer rectangle.</param>
    /// <param name="kind">The corner treatment.</param>
    /// <param name="corners">Corner sizes of the outer outline.</param>
    /// <param name="inset">How far inside the outer outline this one runs; 0 for the outline itself.</param>
    /// <param name="arcSegments">Segments per rounded corner.</param>
    public static Vector2[] Outline(Vector2 min, Vector2 max, ShapeKind kind, Corners corners, float inset = 0f, int arcSegments = 4)
    {
        var buffer = new Vector2[MaxPoints(kind, arcSegments)];
        var count = Outline(buffer, min, max, kind, corners, inset, arcSegments);
        return buffer[..count];
    }

    /// <summary>
    /// The largest number of points <see cref="Outline(Span{Vector2}, Vector2, Vector2, ShapeKind, Corners, float, int)"/>
    /// writes for this kind, so a caller can size one buffer once and reuse it every frame.
    /// </summary>
    public static int MaxPoints(ShapeKind kind, int arcSegments = 4) => kind switch
    {
        ShapeKind.Square => 4,
        ShapeKind.Cut => 8,
        _ => 4 * (Math.Max(1, arcSegments) + 1),
    };

    /// <summary>
    /// The same outline as <see cref="Outline(Vector2, Vector2, ShapeKind, Corners, float, int)"/>,
    /// written into <paramref name="destination"/> without allocating, for the draw path (UI-05).
    /// </summary>
    /// <returns>The number of points written.</returns>
    /// <exception cref="ArgumentException">The destination is shorter than <see cref="MaxPoints"/>.</exception>
    public static int Outline(Span<Vector2> destination, Vector2 min, Vector2 max, ShapeKind kind, Corners corners, float inset = 0f, int arcSegments = 4)
    {
        if (destination.Length < MaxPoints(kind, arcSegments))
        {
            throw new ArgumentException("The destination is too short for this shape.", nameof(destination));
        }

        // Fit the corners to the outer rectangle first, then inset them: fitting the inner corners
        // on their own would let a deep cut lose its parallel edge.
        var outer = Fit(corners, max.X - min.X, max.Y - min.Y);
        min += new Vector2(inset);
        max -= new Vector2(inset);
        if (max.X < min.X)
        {
            max.X = min.X;
        }

        if (max.Y < min.Y)
        {
            max.Y = min.Y;
        }

        if (kind == ShapeKind.Square)
        {
            destination[0] = min;
            destination[1] = new(max.X, min.Y);
            destination[2] = max;
            destination[3] = new(min.X, max.Y);
            return 4;
        }

        var inner = Fit(
            new Corners(
                InsetCorner(kind, outer.TopLeft, inset),
                InsetCorner(kind, outer.TopRight, inset),
                InsetCorner(kind, outer.BottomRight, inset),
                InsetCorner(kind, outer.BottomLeft, inset)),
            max.X - min.X,
            max.Y - min.Y);

        var count = 0;
        AddCorner(destination, ref count, kind, new(min.X, min.Y), inner.TopLeft, 180f, arcSegments);
        AddCorner(destination, ref count, kind, new(max.X, min.Y), inner.TopRight, 270f, arcSegments);
        AddCorner(destination, ref count, kind, new(max.X, max.Y), inner.BottomRight, 0f, arcSegments);
        AddCorner(destination, ref count, kind, new(min.X, max.Y), inner.BottomLeft, 90f, arcSegments);
        return count;
    }

    /// <summary>
    /// The corner size of an outline running <paramref name="inset"/> inside one with
    /// <paramref name="outer"/>, so edge and fill stay parallel. For a cut the inner chamfer is
    /// shorter by inset times (2 minus root 2); for a round corner the radius shrinks by the inset.
    /// </summary>
    public static float InsetCorner(ShapeKind kind, float outer, float inset) => kind switch
    {
        ShapeKind.Cut => MathF.Max(0f, outer - (inset * CutInsetFactor)),
        ShapeKind.Round => MathF.Max(0f, outer - inset),
        _ => 0f,
    };

    /// <summary>
    /// Scales all four corners by one factor so that no side carries more corner than its length.
    /// Negative sizes read as zero.
    /// </summary>
    public static Corners Fit(Corners corners, float width, float height)
    {
        var tl = MathF.Max(0f, corners.TopLeft);
        var tr = MathF.Max(0f, corners.TopRight);
        var br = MathF.Max(0f, corners.BottomRight);
        var bl = MathF.Max(0f, corners.BottomLeft);

        var factor = 1f;
        factor = MathF.Min(factor, Ratio(width, tl + tr));
        factor = MathF.Min(factor, Ratio(width, bl + br));
        factor = MathF.Min(factor, Ratio(height, tl + bl));
        factor = MathF.Min(factor, Ratio(height, tr + br));
        return new Corners(tl * factor, tr * factor, br * factor, bl * factor);

        static float Ratio(float side, float sum) => sum > 0f ? MathF.Max(0f, side) / sum : 1f;
    }

    private static void AddCorner(Span<Vector2> points, ref int count, ShapeKind kind, Vector2 corner, float size, float startDegrees, int segments)
    {
        if (size <= 0f)
        {
            points[count++] = corner;
            return;
        }

        // The corner's two edge directions, derived from the start angle: the outline leaves the
        // previous edge at `from` and joins the next edge at `to`.
        var startRad = startDegrees * MathF.PI / 180f;
        var inward = new Vector2(-MathF.Cos(startRad + (MathF.PI / 4f)), -MathF.Sin(startRad + (MathF.PI / 4f)));
        var center = corner + (new Vector2(MathF.Sign(inward.X), MathF.Sign(inward.Y)) * size);

        if (kind == ShapeKind.Cut)
        {
            points[count++] = center + (new Vector2(MathF.Cos(startRad), MathF.Sin(startRad)) * size);
            var endRad = startRad + (MathF.PI / 2f);
            points[count++] = center + (new Vector2(MathF.Cos(endRad), MathF.Sin(endRad)) * size);
            return;
        }

        var steps = Math.Max(1, segments);
        for (var i = 0; i <= steps; i++)
        {
            var angle = startRad + (MathF.PI / 2f * i / steps);
            points[count++] = center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * size);
        }
    }
}
