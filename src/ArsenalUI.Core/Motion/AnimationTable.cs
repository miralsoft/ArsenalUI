namespace ArsenalUI.Core.Motion;

/// <summary>
/// Per-item animation values, keyed by an item's id, without allocating: a fixed table that the
/// draw path asks every frame for "how far is this item towards its target". Values move at a
/// constant rate set by the duration, so a transition takes as long at 30 frames per second as at
/// 144 (UI-06). Entries not asked for over two seconds are reused.
/// </summary>
public sealed class AnimationTable
{
    private const double StaleSeconds = 2.0;

    private readonly uint[] keys;
    private readonly float[] values;
    private readonly double[] touched;

    /// <summary>Creates a table with room for <paramref name="capacity"/> items animating at once.</summary>
    public AnimationTable(int capacity = 256)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        keys = new uint[capacity];
        values = new float[capacity];
        touched = new double[capacity];
    }

    /// <summary>
    /// Moves the value of <paramref name="key"/> towards <paramref name="target"/> (0 or 1) and
    /// returns it. A new item starts at its target, so nothing animates on first sight. Under
    /// reduced motion, or with a duration of zero, the value is the target at once.
    /// </summary>
    /// <param name="key">The item's id; 0 is reserved and never animates.</param>
    /// <param name="target">Where the value goes, from 0 to 1.</param>
    /// <param name="now">The clock in seconds.</param>
    /// <param name="deltaSeconds">Seconds since the last frame.</param>
    /// <param name="durationSeconds">How long a full change from 0 to 1 takes.</param>
    /// <param name="reducedMotion">Whether motion is off.</param>
    public float Step(uint key, float target, double now, float deltaSeconds, float durationSeconds, bool reducedMotion)
    {
        target = Math.Clamp(target, 0f, 1f);
        if (key == 0)
        {
            return target;
        }

        var slot = Find(key, now, out var found);
        if (slot < 0)
        {
            return target;
        }

        touched[slot] = now;
        if (!found || reducedMotion || durationSeconds <= 0f)
        {
            keys[slot] = key;
            values[slot] = target;
            return target;
        }

        var step = Math.Max(0f, deltaSeconds) / durationSeconds;
        var value = values[slot];
        value = value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
        values[slot] = value;
        return value;
    }

    private int Find(uint key, double now, out bool found)
    {
        var start = (int)(key % (uint)keys.Length);
        var free = -1;
        for (var probe = 0; probe < keys.Length; probe++)
        {
            var slot = (start + probe) % keys.Length;
            if (keys[slot] == key)
            {
                found = true;
                return slot;
            }

            if (free < 0 && (keys[slot] == 0 || now - touched[slot] > StaleSeconds))
            {
                free = slot;
            }

            if (keys[slot] == 0)
            {
                break;
            }
        }

        found = false;
        return free;
    }
}
