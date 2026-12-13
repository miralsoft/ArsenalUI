using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Motion;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private readonly AnimationTable animations = new();

    /// <summary>Seconds since the previous frame, from ImGui.</summary>
    public float DeltaSeconds { get; private set; }

    /// <summary>
    /// How far the item <paramref name="id"/> is towards "on", eased, from 0 to 1. Moves over the
    /// theme's transition time; jumps under reduced motion.
    /// </summary>
    internal float Animate(uint id, bool on, float durationScale = 1f)
    {
        var raw = animations.Step(id, on ? 1f : 0f, Now, DeltaSeconds, Style.TransitionSeconds * durationScale, ReducedMotion);
        return Easing.Apply(EasingKind.InOutSine, raw);
    }

    /// <summary>
    /// The glint: a short band of light that crosses a line now and then, on the theme's schedule.
    /// Nothing is drawn under reduced motion, when the theme switches it off, or between glints.
    /// </summary>
    /// <param name="drawList">Where to draw.</param>
    /// <param name="left">The line's start.</param>
    /// <param name="right">The line's end.</param>
    /// <param name="y">The line's height on screen.</param>
    /// <param name="offsetShare">Shifts this line's glints by a share of the interval, so two lines do not glint together.</param>
    internal void Glint(ImDrawListPtr drawList, float left, float right, float y, float offsetShare)
    {
        if (Style.Glint is not { } schedule)
        {
            return;
        }

        var shifted = schedule with { OffsetSeconds = schedule.IntervalSeconds * offsetShare };
        if (shifted.Position(Now, ReducedMotion) is not { } position)
        {
            return;
        }

        var band = MathF.Min(Px(110f), (right - left) * 0.4f);
        var center = left - (band * 0.5f) + ((right - left + band) * position);
        var core = Style.HouseText;
        var clear = core & 0x00FFFFFFu;
        var halo = PackedColor.Fade(Style.House.Fill, 0.35f);
        var haloClear = halo & 0x00FFFFFFu;
        var a = MathF.Max(left, center - (band * 0.5f));
        var b = MathF.Min(right, center + (band * 0.5f));
        if (b <= a)
        {
            return;
        }

        var m = Math.Clamp(center, a, b);
        var thin = Px(1.5f);
        var soft = Px(5f);
        drawList.AddRectFilledMultiColor(new Vector2(a, y - soft), new Vector2(m, y + soft), haloClear, halo, halo, haloClear);
        drawList.AddRectFilledMultiColor(new Vector2(m, y - soft), new Vector2(b, y + soft), halo, haloClear, haloClear, halo);
        drawList.AddRectFilledMultiColor(new Vector2(a, y - thin), new Vector2(m, y + thin), clear, core, core, clear);
        drawList.AddRectFilledMultiColor(new Vector2(m, y - thin), new Vector2(b, y + thin), core, clear, clear, core);
    }

    /// <summary>The theme's background particles inside a region; none under reduced motion.</summary>
    internal void Particles(ImDrawListPtr drawList, Vector2 min, Vector2 max, float alpha)
    {
        if (ReducedMotion || Style.Particles is "none")
        {
            return;
        }

        var count = ParticleField.Count(Style.ParticleDensity);
        var size = max - min;
        for (var i = 0; i < count; i++)
        {
            if (ParticleField.Sample(Style.Particles, i, Now) is not { } p)
            {
                return;
            }

            var at = min + (p.Position * size);
            var fade = p.Alpha * alpha;
            switch (Style.Particles)
            {
                case "embers":
                    {
                        var r = Px(1f + (p.Size * 1.6f));
                        drawList.AddCircleFilled(at, r * 2.6f, PackedColor.Fade(Style.House.Fill, fade * 0.12f), 12);
                        drawList.AddCircleFilled(at, r, PackedColor.Fade(i % 3 == 0 ? Style.HouseText : Style.House.Fill, fade * 0.85f), 8);
                        break;
                    }

                case "shards":
                    {
                        var r = Px(2.5f + (p.Size * 3.5f));
                        var dir = new Vector2(MathF.Cos(p.Rotation), MathF.Sin(p.Rotation));
                        var side = new Vector2(-dir.Y, dir.X) * 0.45f;
                        var color = PackedColor.Fade(i % 2 == 0 ? Style.House.Fill : Style.Accent.Fill, fade * 0.55f);
                        drawList.AddQuadFilled(at + (dir * r), at + (side * r), at - (dir * r), at - (side * r), color);
                        break;
                    }

                case "bubbles":
                    drawList.AddCircle(at, Px(2f + (p.Size * 4f)), PackedColor.Fade(Style.AccentText, fade * 0.5f), 12, Px(1f));
                    break;

                default:
                    drawList.AddCircleFilled(at, Px(0.8f + p.Size), PackedColor.Fade(Style.TextSecondary, fade * 0.5f), 6);
                    break;
            }
        }
    }
}
