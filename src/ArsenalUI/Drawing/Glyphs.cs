using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// Small vector icons, so a state is carried by a shape as well as by a colour (UI-03). Drawn
/// with lines rather than font glyphs so they need no icon font and scale with the interface.
/// </summary>
internal static class Glyphs
{
    /// <summary>The glyph of a state, the same in badges, state lines, gear marks and legends.</summary>
    public static void State(ImDrawListPtr drawList, BadgeState state, Vector2 min, float size, uint color, float thickness)
    {
        switch (state)
        {
            case BadgeState.Ok:
                Check(drawList, min, size, color, thickness);
                break;
            case BadgeState.Wait:
                Clock(drawList, min, size, color, thickness * 0.85f);
                break;
            case BadgeState.Partly:
                HalfDiamond(drawList, min, size, color, thickness);
                break;
            case BadgeState.Miss:
                Cross(drawList, min, size, color, thickness);
                break;
            case BadgeState.Danger:
                Exclamation(drawList, min, size, color, thickness);
                break;
            case BadgeState.Owned:
                Box(drawList, min, size, color, thickness);
                break;
            case BadgeState.Best:
                Dash(drawList, min, size, color, thickness);
                break;
            default:
                Diamond(drawList, min, size, color, filled: false, thickness);
                break;
        }
    }

    /// <summary>An outlined box: owned, not in use.</summary>
    public static void Box(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var inset = size * 0.18f;
        drawList.AddRect(min + new Vector2(inset), min + new Vector2(size - inset), color, size * 0.08f, ImDrawFlags.None, thickness);
    }

    /// <summary>A dash: already the best, nothing to do.</summary>
    public static void Dash(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        drawList.AddLine(min + new Vector2(size * 0.2f, size * 0.5f), min + new Vector2(size * 0.8f, size * 0.5f), color, thickness * 1.2f);
    }

    /// <summary>A tick inside the square of side <paramref name="size"/> at <paramref name="min"/>.</summary>
    public static void Check(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var a = min + new Vector2(size * 0.14f, size * 0.52f);
        var b = min + new Vector2(size * 0.40f, size * 0.78f);
        var c = min + new Vector2(size * 0.88f, size * 0.22f);
        drawList.AddLine(a, b, color, thickness);
        drawList.AddLine(b, c, color, thickness);
    }

    /// <summary>A cross.</summary>
    public static void Cross(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var inset = size * 0.2f;
        drawList.AddLine(min + new Vector2(inset), min + new Vector2(size - inset), color, thickness);
        drawList.AddLine(min + new Vector2(size - inset, inset), min + new Vector2(inset, size - inset), color, thickness);
    }

    /// <summary>A clock face, for waiting.</summary>
    public static void Clock(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var center = min + new Vector2(size * 0.5f);
        var radius = size * 0.42f;
        drawList.AddCircle(center, radius, color, 16, thickness);
        drawList.AddLine(center, center - new Vector2(0f, radius * 0.6f), color, thickness);
        drawList.AddLine(center, center + new Vector2(radius * 0.45f, 0f), color, thickness);
    }

    /// <summary>The Arsenal state marker: a diamond, filled or hollow.</summary>
    public static void Diamond(ImDrawListPtr drawList, Vector2 min, float size, uint color, bool filled, float thickness)
    {
        var c = min + new Vector2(size * 0.5f);
        var r = size * 0.42f;
        var top = c - new Vector2(0f, r);
        var right = c + new Vector2(r, 0f);
        var bottom = c + new Vector2(0f, r);
        var left = c - new Vector2(r, 0f);
        if (filled)
        {
            drawList.AddQuadFilled(top, right, bottom, left, color);
        }
        else
        {
            drawList.AddQuad(top, right, bottom, left, color, thickness);
        }
    }

    /// <summary>A diamond with its left half filled, for "partly": a shape of its own, not a shade.</summary>
    public static void HalfDiamond(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var c = min + new Vector2(size * 0.5f);
        var r = size * 0.42f;
        var top = c - new Vector2(0f, r);
        var right = c + new Vector2(r, 0f);
        var bottom = c + new Vector2(0f, r);
        var left = c - new Vector2(r, 0f);
        drawList.AddTriangleFilled(top, bottom, left, color);
        drawList.AddQuad(top, right, bottom, left, color, thickness);
    }

    /// <summary>An exclamation mark, for danger.</summary>
    public static void Exclamation(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var x = min.X + (size * 0.5f);
        drawList.AddLine(new(x, min.Y + (size * 0.12f)), new(x, min.Y + (size * 0.62f)), color, thickness * 1.3f);
        drawList.AddCircleFilled(new(x, min.Y + (size * 0.84f)), thickness * 0.9f, color);
    }

    /// <summary>A magnifier, for search.</summary>
    public static void Magnifier(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        var radius = size * 0.36f;
        var center = min + new Vector2(radius + (thickness * 0.5f));
        drawList.AddCircle(center, radius, color, 16, thickness);
        var handle = center + new Vector2(radius * 0.72f);
        drawList.AddLine(handle, min + new Vector2(size), color, thickness * 1.2f);
    }

    /// <summary>A chevron pointing down, for combos.</summary>
    public static void ChevronDown(ImDrawListPtr drawList, Vector2 min, float size, uint color, float thickness)
    {
        drawList.AddLine(min + new Vector2(size * 0.15f, size * 0.35f), min + new Vector2(size * 0.5f, size * 0.7f), color, thickness);
        drawList.AddLine(min + new Vector2(size * 0.5f, size * 0.7f), min + new Vector2(size * 0.85f, size * 0.35f), color, thickness);
    }
}
