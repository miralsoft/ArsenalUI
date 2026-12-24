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
    private int metricPushes;
    private FontScope bodyFont;
    private int cardDepth;

    // Cards below this depth belong to the window under an open tooltip: their width limits do not
    // reach into the tooltip, and a card drawn there starts its own channel split.
    private int cardFloor;
    private long startTimestamp;
    private bool open;

    internal ArFrame(ArsenalUi host)
    {
        this.host = host;
        style = host.Style;
    }

    /// <summary>
    /// The active theme for this frame; inside ImGui's <c>BeginDisabled</c> its faded form, so every
    /// component there looks as disabled as it is. A tooltip that says why keeps the full colours.
    /// </summary>
    public ThemeStyle Style => tooltipDepth == 0 && open && InDisabled ? style.Disabled ?? style : style;

    private ThemeStyle style;
    private ImGuiContextPtr context;

    /// <summary>Whether what is drawn now stands inside ImGui's <c>BeginDisabled</c>.</summary>
    private bool InDisabled => (context.CurrentItemFlags & ImGuiItemFlags.Disabled) != 0;

    /// <summary>Dalamud's global interface scale; every theme size is multiplied by it.</summary>
    public float Scale { get; private set; } = 1f;

    /// <summary>ImGui's clock in seconds; every motion is a function of it, never of frame counts (UI-06).</summary>
    public double Now { get; private set; }

    /// <summary>Whether effects are off for this frame.</summary>
    public bool ReducedMotion { get; private set; }

    /// <summary>The consuming plugin's internal name.</summary>
    public string PluginId => host.PluginId;

    /// <summary>
    /// The padding of a window that fits its content, in whole pixels: ImGui cuts such a window to
    /// whole pixels, and a fraction of padding would then stand over and bring up a scrollbar.
    /// </summary>
    internal Vector2 WindowPad(float x, float y) => new(MathF.Round(Px(x)), MathF.Round(Px(y)));

    internal Vector2 WindowPad(float all) => WindowPad(all, all);

    /// <summary>A theme size in unscaled pixels, scaled for this frame.</summary>
    public float Px(float unscaled) => unscaled * Scale;

    /// <summary>
    /// The width a component may fill from the cursor: the space to the right, but not past the
    /// inner edge of the open card or setting row, since ImGui's available width runs to the
    /// window edge and would carry a component over a card's right padding.
    /// </summary>
    internal float AvailableWidth() => MathF.Max(1f, RightEdge() - ImGui.GetCursorScreenPos().X);

    // The edges of the table cell whose content is drawn now; -1 outside one.
    private float tableContentLeft;
    private float tableContentRight = -1f;

    /// <summary>
    /// The fill of a row under the pointer: the card colour on the page, and inside a card, whose
    /// own colour that is, a step lighter towards the text, so the hover shows in both places.
    /// </summary>
    internal uint RowHover => cardDepth > cardFloor ? Core.Colors.PackedColor.Lerp(Style.Card, Style.Text, 0.08f) : Style.Card;

    /// <summary>Starts a new line when an element of <paramref name="width"/> placed after <c>SameLine</c> would not fit.</summary>
    internal void WrapIfNeeded(float width)
    {
        var x = ImGui.GetCursorScreenPos().X;
        var lineStart = LineStart();
        if (x > lineStart + 1f && x + width > RightEdge())
        {
            ImGui.NewLine();
        }
    }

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

        CloseSearchHeading();
        CloseShortLines();

        if (metricPushes > 0)
        {
            ImGui.PopStyleVar(metricPushes);
            metricPushes = 0;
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
        this.style = style;
        context = ImGui.GetCurrentContext();
        Scale = ImGuiHelpers.GlobalScale * host.TextScale;
        Now = ImGui.GetTime();
        settingsQuery = string.Empty;
        pendingFieldWidth = -1f;
        DeltaSeconds = ImGui.GetIO().DeltaTime;
        ReducedMotion = reducedMotion;
        cardDepth = 0;
        cardFloor = 0;
        roomDepth = 0;
        cardOrdinal = 0;
        headingOrdinal = 0;
        besideOrdinal = 0;
        flowOrdinal = 0;
        splitStage = 0;
        flowBlockTop = float.MinValue;
        tableContentRight = -1f;
        DropShortLines();
        openHeading = -1;
        settingsBlockDepth = 0;
        dependentIndent = 0f;
        tooltipDepth = 0;
        pushes = NativeStyle.Push(style, Scale);

        // The body face, when the theme names one, for everything drawn in this scope.
        host.Fonts.Update(style);
        bodyFont = new FontScope(host.Fonts.For(FontRole.Body));

        // One row height for every inline control, native ones included: the frame padding makes a
        // stock field as tall as ArsenalUI's controls, so ImGui.AlignTextToFramePadding centres
        // plain text on them. The vertical item spacing is the theme's normal step.
        var padding = MathF.Max(0f, (ControlHeight - ImGui.GetFontSize()) * 0.5f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X, padding));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, Px(style.SpaceItem)));
        metricPushes = 2;
    }

    /// <summary>
    /// The height every inline control of a row shares: buttons, switches, chips, segmented
    /// controls, combos and fields, so a row has one centre line.
    /// </summary>
    public float ControlHeight => MathF.Max(Px(MathF.Max(Style.FieldHeight, Style.ButtonHeight)), ImGui.GetFontSize() + Px(Style.SpaceUnit * 2f));

    private void ThrowIfClosed()
    {
        if (!open)
        {
            throw new InvalidOperationException("Components are drawn inside a frame scope: using var ar = ui.BeginFrame();");
        }

        // Every component passes here first, with the cursor still on the line it was called on.
        NoteShortLine();
    }

    /// <summary>The corners a component of this theme gets: two diagonal facets for a cut, all four otherwise.</summary>
    private Corners CornersFor(float unscaled) => Style.Shape == ShapeKind.Cut
        ? Corners.Diagonal(Px(unscaled))
        : Corners.All(Px(unscaled));

    private struct CardState
    {
        public Vector2 Min;
        public LineState Line;
        public Drawing.ScopeMark Mark;
        public float Width;
        public uint Window;
        public bool Emphasis;
        public bool Split;
        public bool Hidden;
        public int Key;
        public int ShownAtStart;
    }
}
