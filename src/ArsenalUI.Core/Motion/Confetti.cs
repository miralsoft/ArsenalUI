using System.Numerics;

namespace ArsenalUI.Core.Motion;

/// <summary>One piece of confetti at one moment, relative to where the burst started, in pixels before scaling.</summary>
/// <param name="Offset">Where it is relative to the origin.</param>
/// <param name="Rotation">Its rotation in radians.</param>
/// <param name="Alpha">Its opacity, 0 to 1.</param>
/// <param name="Tint">Which of the theme's colours it takes, 0 to 3.</param>
public readonly record struct ConfettiPiece(Vector2 Offset, float Rotation, float Alpha, int Tint);

/// <summary>
/// A confetti burst as pure functions of the piece's index and the time since the burst: pieces
/// fly up and out, fall with gravity, turn and fade. Nothing is stored or allocated.
/// </summary>
public static class Confetti
{
    /// <summary>How long a burst lasts, in seconds.</summary>
    public const float Duration = 2.6f;

    /// <summary>Pieces in a burst.</summary>
    public const int Count = 70;

    /// <summary>The piece <paramref name="index"/> at <paramref name="seconds"/> after the burst, or null once the burst is over.</summary>
    public static ConfettiPiece? Sample(int index, float seconds)
    {
        if (seconds < 0f || seconds >= Duration)
        {
            return null;
        }

        var a = Unit(index, 1);
        var b = Unit(index, 2);
        var angle = (-MathF.PI / 2f) + ((a - 0.5f) * 2.2f);
        var speed = 260f + (b * 340f);
        var velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
        var gravity = new Vector2(0f, 520f);
        var drag = 1f - (0.35f * (seconds / Duration));
        var offset = ((velocity * seconds) + (gravity * (0.5f * seconds * seconds))) * drag;
        offset.X += MathF.Sin((seconds * 6f) + (index * 1.7f)) * 10f;
        var fade = seconds < Duration - 0.6f ? 1f : (Duration - seconds) / 0.6f;
        return new ConfettiPiece(offset, (seconds * (4f + (a * 8f))) + index, Math.Clamp(fade, 0f, 1f), index % 4);
    }

    private static float Unit(int index, int salt)
    {
        var x = ((uint)index * 0x9E3779B1u) ^ ((uint)salt * 0x85EBCA77u);
        x ^= x >> 15;
        x *= 0x2C1B3C6Du;
        x ^= x >> 12;
        return (x & 0xFFFFFF) / (float)0x1000000;
    }
}
