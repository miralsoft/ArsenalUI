using System.Diagnostics;
using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Themes;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace ArsenalUI;

/// <summary>
/// The frame scope: every component is a method on it. Obtained from
/// <see cref="ArsenalUi.BeginFrame"/> and disposed at the end of the same draw call.
/// </summary>
/// <remarks>
/// One instance per host, reused every frame, so opening a scope allocates nothing (UI-05).
/// Components are methods here rather than on a static class because a static facade would need a
/// static "current host", which the library does not keep (UI-01).
/// </remarks>
public sealed partial class ArFrame : IDisposable
{
    private const int MaxCardDepth = 8;

    private readonly ArsenalUi host;
    private readonly ShapePainter painter = new();
    private readonly CardState[] cards = new CardState[MaxCardDepth];
    private NativeStyle.Pushes pushes;
    private FontScope bodyFont;
    private int cardDepth;
    private long startTimestamp;
    private bool open;

    internal ArFrame(ArsenalUi host)
    {
        this.host = host;
        Style = host.Style;
    }

    /// <summary>The active theme for this frame.</summary>
    public ThemeStyle Style { get; private set; }

    /// <summary>Dalamud's global interface scale; every theme size is multiplied by it.</summary>
    public float Scale { get; private set; } = 1f;

    /// <summary>ImGui's clock in seconds; every motion is a function of it, never of frame counts (UI-06).</summary>
    public double Now { get; private set; }

    /// <summary>Whether effects are off for this frame.</summary>
    public bool ReducedMotion { get; private set; }

    /// <summary>The consuming plugin's internal name.</summary>
    public string PluginId => host.PluginId;

    /// <summary>A theme size in unscaled pixels, scaled for this frame.</summary>
    public float Px(float unscaled) => unscaled * Scale;

    /// <inheritdoc />
    public void Dispose()
    {
        if (!open)
        {
            return;
        }

        // A card left open by an exception in the plugin's own drawing is closed here, so the
        // draw list's channels and ImGui's group stack are balanced before another plugin draws.
        EndTable();
        EndSettingRow();
        while (cardDepth > 0)
        {
            EndCard();
        }

        bodyFont.Dispose();
        bodyFont = default;
        NativeStyle.Pop(pushes);
        currentWindow = null;
        open = false;
        host.RecordFrame(startTimestamp);
    }

    internal void Open(ThemeStyle style, bool reducedMotion)
    {
        if (open)
        {
            throw new InvalidOperationException("A frame scope of this ArsenalUi is already open. Dispose it at the end of the draw call that opened it.");
        }

        startTimestamp = Stopwatch.GetTimestamp();
        open = true;
        Style = style;
        Scale = ImGuiHelpers.GlobalScale;
        Now = ImGui.GetTime();
        settingsQuery = string.Empty;
        DeltaSeconds = ImGui.GetIO().DeltaTime;
        ReducedMotion = reducedMotion;
        cardDepth = 0;
        pushes = NativeStyle.Push(style, Scale);

        // The body face, when the theme names one, for everything drawn in this scope.
        host.Fonts.Update(style);
        bodyFont = new FontScope(host.Fonts.For(FontRole.Body));
    }

    private void ThrowIfClosed()
    {
        if (!open)
        {
            throw new InvalidOperationException("Components are drawn inside a frame scope: using var ar = ui.BeginFrame();");
        }
    }

    /// <summary>The corners a component of this theme gets: two diagonal facets for a cut, all four otherwise.</summary>
    private Corners CornersFor(float unscaled) => Style.Shape == ShapeKind.Cut
        ? Corners.Diagonal(Px(unscaled))
        : Corners.All(Px(unscaled));

    private struct CardState
    {
        public Vector2 Min;
        public float Width;
        public bool Emphasis;
        public bool Split;
    }
}
