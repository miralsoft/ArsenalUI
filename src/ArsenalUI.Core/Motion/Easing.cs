namespace ArsenalUI.Core.Motion;

/// <summary>The easing curves themes and components may use.</summary>
public enum EasingKind
{
    /// <summary>Constant speed.</summary>
    Linear,

    /// <summary>Fast start, gentle stop; the default for hover and page transitions.</summary>
    OutCubic,

    /// <summary>Gentle at both ends; for the glint.</summary>
    InOutSine,
}

/// <summary>
/// Easing functions over 0..1. Inputs outside the range are clamped, so a caller computing
/// progress from elapsed time never overshoots on a long frame.
/// </summary>
public static class Easing
{
    /// <summary>Applies the curve to <paramref name="t"/>.</summary>
    public static float Apply(EasingKind kind, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return kind switch
        {
            EasingKind.OutCubic => 1f - MathF.Pow(1f - t, 3f),
            EasingKind.InOutSine => -(MathF.Cos(MathF.PI * t) - 1f) / 2f,
            _ => t,
        };
    }

    /// <summary>
    /// Progress of a transition that started at <paramref name="startSeconds"/>, from elapsed time
    /// rather than frames (UI-06). A duration of zero, which is what reduced motion sets, is
    /// finished at once.
    /// </summary>
    public static float Progress(double nowSeconds, double startSeconds, float durationSeconds, EasingKind kind = EasingKind.OutCubic)
    {
        if (durationSeconds <= 0f)
        {
            return 1f;
        }

        return Apply(kind, (float)((nowSeconds - startSeconds) / durationSeconds));
    }
}
