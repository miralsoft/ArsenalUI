using System.Numerics;

namespace ArsenalUI.Core.Motion;

/// <summary>One particle at one moment, in the unit square of the area it fills.</summary>
/// <param name="Position">Where it is, 0 to 1 on both axes, top left at 0.</param>
/// <param name="Size">Its size, 0 to 1 of the kind's largest.</param>
/// <param name="Alpha">Its opacity, 0 to 1.</param>
/// <param name="Rotation">Its rotation in radians, for shapes that turn.</param>
public readonly record struct Particle(Vector2 Position, float Size, float Alpha, float Rotation);

/// <summary>
/// Background particles as pure functions of an index and the clock: nothing is stored, nothing is
/// allocated, and the same index at the same time is always in the same place. Each kind has its
/// own motion: embers rise and flicker, shards drift and turn, bubbles rise and sway, dust floats.
/// </summary>
public static class ParticleField
{
    /// <summary>The most particles one area draws at full density.</summary>
    public const int MaxCount = 36;

    /// <summary>How many particles to draw at a density from 0 to 1.</summary>
    public static int Count(float density) => (int)MathF.Round(Math.Clamp(density, 0f, 1f) * MaxCount);

    /// <summary>The particle with this index at this time, for the given kind; null for "none" or an unknown kind.</summary>
    public static Particle? Sample(string kind, int index, double now)
    {
        var seed = Hash(index);
        var speed = 0.5f + (Unit(seed, 1) * 0.8f);
        var offset = Unit(seed, 2);
        var x0 = Unit(seed, 3);
        var size = 0.35f + (Unit(seed, 4) * 0.65f);
        switch (kind)
        {
            case "embers":
                {
                    var life = Cycle(now, 9.0 / speed, offset);
                    var x = x0 + (MathF.Sin((float)(now * 0.8) + (offset * 6.28f)) * 0.03f);
                    var flicker = 0.75f + (0.25f * MathF.Sin((float)(now * 9.0) + (offset * 20f)));
                    return new Particle(new Vector2(Wrap(x), 1f - life), size, Fade(life) * flicker, 0f);
                }

            case "shards":
                {
                    var life = Cycle(now, 16.0 / speed, offset);
                    var y = 1f - life;
                    var x = x0 + (life * 0.12f) - 0.06f;
                    return new Particle(new Vector2(Wrap(x), y), size, Fade(life) * 0.8f, (float)(now * 0.6 * speed) + (offset * 6.28f));
                }

            case "bubbles":
                {
                    var life = Cycle(now, 11.0 / speed, offset);
                    var x = x0 + (MathF.Sin((float)(now * 1.6 * speed) + (offset * 6.28f)) * 0.02f);
                    return new Particle(new Vector2(Wrap(x), 1f - life), size, Fade(life) * 0.6f, 0f);
                }

            case "dust":
                {
                    var t = (float)(now * 0.03 * speed);
                    var x = x0 + (MathF.Sin(t + (offset * 6.28f)) * 0.08f);
                    var y = Unit(seed, 5) + (MathF.Cos((t * 0.7f) + (offset * 3f)) * 0.06f);
                    var pulse = 0.5f + (0.5f * MathF.Sin((float)(now * 0.5) + (offset * 6.28f)));
                    return new Particle(new Vector2(Wrap(x), Wrap(y)), size * 0.6f, 0.25f + (pulse * 0.35f), 0f);
                }

            default:
                return null;
        }
    }

    /// <summary>Fades in at the start of a life and out at its end.</summary>
    private static float Fade(float life) => MathF.Min(1f, MathF.Min(life * 5f, (1f - life) * 3f));

    private static float Cycle(double now, double period, float offset)
    {
        var t = (now / period) + offset;
        return (float)(t - Math.Floor(t));
    }

    private static float Wrap(float value) => value - MathF.Floor(value);

    private static uint Hash(int index)
    {
        var x = (uint)index * 0x9E3779B1u;
        x ^= x >> 15;
        x *= 0x85EBCA77u;
        x ^= x >> 13;
        return x;
    }

    private static float Unit(uint seed, int salt)
    {
        var x = seed ^ ((uint)salt * 0xC2B2AE3Du);
        x ^= x >> 16;
        x *= 0x7FEB352Du;
        x ^= x >> 15;
        return (x & 0xFFFFFF) / (float)0x1000000;
    }
}
