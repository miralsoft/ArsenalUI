using System.Numerics;
using ArsenalUI.Core.Geometry;
using Xunit;

namespace ArsenalUI.Core.Tests.Geometry;

public class ShapeGeometryTests
{
    private static readonly Vector2 Min = new(10f, 20f);
    private static readonly Vector2 Max = new(110f, 50f);

    public static TheoryData<ShapeKind, float, float, float, float> Cases => new()
    {
        { ShapeKind.Square, 8f, 8f, 8f, 8f },
        { ShapeKind.Cut, 12f, 0f, 12f, 0f },
        { ShapeKind.Cut, 5f, 5f, 5f, 5f },
        { ShapeKind.Round, 14f, 14f, 14f, 14f },
        { ShapeKind.Round, 6f, 0f, 3f, 0f },
        { ShapeKind.Cut, 100f, 100f, 100f, 100f },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_outline_stays_inside_its_rectangle(ShapeKind kind, float tl, float tr, float br, float bl)
    {
        var points = ShapeGeometry.Outline(Min, Max, kind, new Corners(tl, tr, br, bl));
        Assert.All(points, p =>
        {
            Assert.InRange(p.X, Min.X - 0.001f, Max.X + 0.001f);
            Assert.InRange(p.Y, Min.Y - 0.001f, Max.Y + 0.001f);
        });
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_outline_is_convex_and_clockwise_so_imgui_can_fill_it(ShapeKind kind, float tl, float tr, float br, float bl)
    {
        var points = Distinct(ShapeGeometry.Outline(Min, Max, kind, new Corners(tl, tr, br, bl)));
        for (var i = 0; i < points.Count; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Count];
            var c = points[(i + 2) % points.Count];
            var cross = ((b.X - a.X) * (c.Y - b.Y)) - ((b.Y - a.Y) * (c.X - b.X));
            Assert.True(cross >= -0.001f, $"Turn at point {i + 1} is not clockwise ({cross}).");
        }
    }

    [Fact]
    public void A_square_has_four_points_whatever_the_corner_sizes()
    {
        Assert.Equal(4, ShapeGeometry.Outline(Min, Max, ShapeKind.Square, Corners.All(9f)).Length);
    }

    [Fact]
    public void The_diagonal_cut_has_two_points_per_cut_corner_and_one_per_sharp_corner()
    {
        var points = ShapeGeometry.Outline(Min, Max, ShapeKind.Cut, Corners.Diagonal(12f));
        Assert.Equal(6, points.Length);
        AssertNear(new Vector2(Min.X, Min.Y + 12f), points[0]);
        AssertNear(new Vector2(Min.X + 12f, Min.Y), points[1]);
        AssertNear(new Vector2(Max.X, Min.Y), points[2]);
    }

    [Fact]
    public void A_corner_larger_than_half_the_short_side_is_clamped()
    {
        var points = ShapeGeometry.Outline(Min, Max, ShapeKind.Cut, Corners.All(100f));
        Assert.Contains(points, p => Vector2.Distance(p, new Vector2(Min.X, Min.Y + 15f)) < 0.001f);
    }

    private static void AssertNear(Vector2 expected, Vector2 actual) =>
        Assert.True(Vector2.Distance(expected, actual) < 0.001f, $"Expected {expected}, got {actual}.");

    [Fact]
    public void Round_corner_points_lie_on_the_arc()
    {
        var points = ShapeGeometry.Outline(Min, Max, ShapeKind.Round, Corners.All(10f), arcSegments: 6);
        var center = new Vector2(Min.X + 10f, Min.Y + 10f);
        foreach (var p in points.Take(7))
        {
            Assert.Equal(10f, Vector2.Distance(center, p), 3);
        }
    }

    [Theory]
    [InlineData(12f, 1f)]
    [InlineData(8f, 2f)]
    [InlineData(20f, 3.5f)]
    public void An_inset_cut_runs_parallel_to_the_outer_one_at_the_inset_distance(float cut, float inset)
    {
        var outer = ShapeGeometry.Outline(Min, Max, ShapeKind.Cut, Corners.Diagonal(cut));
        var inner = ShapeGeometry.Outline(Min, Max, ShapeKind.Cut, Corners.Diagonal(cut), inset);

        // The top-left chamfer of each outline is the segment between its first two points. The
        // lines x + y = k are parallel; their distance is the difference in k over root two.
        var kOuter = outer[0].X + outer[0].Y;
        var kInner = inner[0].X + inner[0].Y;
        Assert.Equal(kOuter, outer[1].X + outer[1].Y, 3);
        Assert.Equal(kInner, inner[1].X + inner[1].Y, 3);
        Assert.Equal(inset, (kInner - kOuter) / MathF.Sqrt(2f), 3);
    }

    [Fact]
    public void An_inset_round_corner_shrinks_by_the_inset()
    {
        Assert.Equal(13f, ShapeGeometry.InsetCorner(ShapeKind.Round, 14f, 1f));
        Assert.Equal(0f, ShapeGeometry.InsetCorner(ShapeKind.Round, 1f, 3f));
    }

    [Theory]
    [InlineData("cut", ShapeKind.Cut)]
    [InlineData("round", ShapeKind.Round)]
    [InlineData("square", ShapeKind.Square)]
    [InlineData("wavy", ShapeKind.Cut)]
    [InlineData(null, ShapeKind.Cut)]
    public void The_kind_token_parses_and_unknown_words_read_as_cut(string? text, ShapeKind expected)
    {
        Assert.Equal(expected, ShapeGeometry.ParseKind(text));
    }

    [Theory]
    [InlineData(ShapeKind.Cut, 4)]
    [InlineData(ShapeKind.Round, 4)]
    [InlineData(ShapeKind.Round, 1)]
    [InlineData(ShapeKind.Square, 4)]
    public void The_span_form_writes_the_same_points_as_the_array_form_within_its_announced_size(ShapeKind kind, int segments)
    {
        var corners = new Corners(9f, 3f, 12f, 0f);
        var expected = ShapeGeometry.Outline(Min, Max, kind, corners, 1.5f, segments);

        Span<Vector2> buffer = stackalloc Vector2[ShapeGeometry.MaxPoints(kind, segments)];
        var count = ShapeGeometry.Outline(buffer, Min, Max, kind, corners, 1.5f, segments);

        Assert.Equal(expected, buffer[..count].ToArray());
    }

    [Fact]
    public void A_destination_too_short_is_refused_before_anything_is_written()
    {
        var buffer = new Vector2[3];
        Assert.Throws<ArgumentException>(() => ShapeGeometry.Outline(buffer, Min, Max, ShapeKind.Cut, Corners.All(4f)));
    }

    private static List<Vector2> Distinct(Vector2[] points)
    {
        var result = new List<Vector2>();
        foreach (var p in points)
        {
            if (result.Count == 0 || Vector2.Distance(result[^1], p) > 0.001f)
            {
                result.Add(p);
            }
        }

        if (result.Count > 1 && Vector2.Distance(result[0], result[^1]) <= 0.001f)
        {
            result.RemoveAt(result.Count - 1);
        }

        return result;
    }
}
