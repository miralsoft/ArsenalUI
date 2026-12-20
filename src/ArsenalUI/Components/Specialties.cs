using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Utility;

namespace ArsenalUI;

/// <summary>What a <see cref="ArFrame.GameTile"/> shows on top of its icon.</summary>
public sealed record GameTileMarks
{
    /// <summary>A short number or text in the bottom right, for example the item level.</summary>
    public string? Corner { get; init; }

    /// <summary>A star in the top left.</summary>
    public bool Favourite { get; init; }

    /// <summary>An outline in the accent: the one in use now.</summary>
    public bool Active { get; init; }

    /// <summary>A colour washed over it on hover and as its outline, for example the role colour.</summary>
    public uint? Wash { get; init; }

    /// <summary>Dimmed but still clickable, for one that cannot be used just now.</summary>
    public bool Unavailable { get; init; }

    /// <summary>Shown on hover.</summary>
    public string? Tooltip { get; init; }
}

/// <summary>How <see cref="ArFrame.TileGrid"/> lays tiles out.</summary>
public enum TileLayout
{
    /// <summary>One row.</summary>
    Row,

    /// <summary>One column.</summary>
    Column,

    /// <summary>Rows of a given number of columns.</summary>
    Grid,
}

/// <summary>A stage of <see cref="ArFrame.StageTrack"/>.</summary>
public enum StageState
{
    /// <summary>Not reached.</summary>
    Missing,

    /// <summary>Done, but the item is not held.</summary>
    Ticked,

    /// <summary>Done and held.</summary>
    Held,
}

/// <summary>A mechanic on a <see cref="ArFrame.MitigationTimeline(string, IReadOnlyList{MitMechanic}, IReadOnlyList{MitLane}, float, MitTimelineOptions)"/>.</summary>
/// <param name="Time">Seconds from the pull.</param>
/// <param name="Name">The mechanic.</param>
/// <param name="Heavy">A raid-wide or tank buster that needs mitigation, drawn stronger.</param>
public sealed record MitMechanic(float Time, string Name, bool Heavy = false)
{
    /// <summary>The phase it belongs to, an index into the timeline's phases; used when its times count from the phase's start.</summary>
    public int Phase { get; init; }

    /// <summary>What kind of mechanic it is, which gives its colour; a heavy one without a kind is a raid-wide.</summary>
    public MechanicKind Kind { get; init; }
}

/// <summary>The kind of a mechanic on a <see cref="ArFrame.MitigationTimeline(string, IReadOnlyList{MitMechanic}, IReadOnlyList{MitLane}, float, MitTimelineOptions)"/>, each in its own colour.</summary>
public enum MechanicKind
{
    /// <summary>Anything else.</summary>
    Other,

    /// <summary>Damage to the whole party.</summary>
    Raidwide,

    /// <summary>A heavy hit on a tank.</summary>
    TankBuster,

    /// <summary>Players spread out.</summary>
    Spread,

    /// <summary>Players stack together.</summary>
    Stack,
}

/// <summary>A phase of a fight, from its start until the next phase, for a mitigation timeline.</summary>
/// <param name="Start">Seconds from the pull.</param>
/// <param name="Name">The phase, for example "P2 Adds".</param>
public sealed record MitPhase(float Start, string Name)
{
    /// <summary>
    /// How long the phase lasts in seconds, or 0 when unknown. With times counted from each phase's
    /// start, a phase without a start of its own follows the one before after this length, or
    /// after that phase's last entry and ten seconds.
    /// </summary>
    public float Length { get; init; }
}

/// <summary>A use of an action on a <see cref="ArFrame.MitigationTimeline(string, IReadOnlyList{MitMechanic}, IReadOnlyList{MitLane}, float, MitTimelineOptions)"/>.</summary>
/// <param name="Time">Seconds from the pull.</param>
/// <param name="IconId">The action icon.</param>
/// <param name="Name">The action.</param>
/// <param name="Duration">How long its effect lasts, in seconds.</param>
/// <param name="Cooldown">How long until it can be used again, in seconds.</param>
public sealed record MitAction(float Time, uint IconId, string Name, float Duration, float Cooldown)
{
    /// <summary>The phase it belongs to, an index into the timeline's phases; used when its times count from the phase's start.</summary>
    public int Phase { get; init; }
}

/// <summary>A row of a <see cref="ArFrame.MitigationTimeline(string, IReadOnlyList{MitMechanic}, IReadOnlyList{MitLane}, float, MitTimelineOptions)"/>, usually one player or job.</summary>
/// <param name="Label">The row's name.</param>
/// <param name="IconId">A job icon, or null.</param>
/// <param name="Actions">The planned uses.</param>
public sealed record MitLane(string Label, uint? IconId, IReadOnlyList<MitAction> Actions);

/// <summary>A step of how to get an item, for <see cref="ArFrame.SourcingSteps(IReadOnlyList{SourceStep}, float)"/>.</summary>
/// <param name="Text">What to do.</param>
/// <param name="IconId">An icon, for example a currency or the item needed, or null.</param>
public sealed record SourceStep(string Text, uint? IconId = null)
{
    /// <summary>How many the player has; with <see cref="Need"/> shows "have/need".</summary>
    public int Have { get; init; }

    /// <summary>How many are needed; 0 shows no count.</summary>
    public int Need { get; init; }

    /// <summary>A link on the right, for example "Show on map", or null.</summary>
    public string? ActionLabel { get; init; }

    /// <summary>Done, without a count: a tick in place of the number.</summary>
    public bool Done { get; init; }

    /// <summary>No longer possible, for example a vendor that is gone: a cross and the text struck through.</summary>
    public bool Unavailable { get; init; }

    /// <summary>Further counts beside the first, each with an optional icon, for a step that needs several things; null for none.</summary>
    public IReadOnlyList<SourceCount>? Counts { get; init; }
}

/// <summary>A further "have/need" count of a <see cref="SourceStep"/>.</summary>
/// <param name="Have">How many the player has.</param>
/// <param name="Need">How many are needed.</param>
/// <param name="IconId">The thing counted, for example a currency, or null.</param>
public readonly record struct SourceCount(int Have, int Need, uint? IconId = null);

/// <summary>Where an account connection stands, for <see cref="ArFrame.AccountConnect"/>.</summary>
public enum AccountStatus
{
    /// <summary>Not connected.</summary>
    Disconnected,

    /// <summary>A code is shown and the player confirms it in the browser.</summary>
    AwaitingCode,

    /// <summary>Connected.</summary>
    Connected,

    /// <summary>The last attempt failed.</summary>
    Failed,
}

/// <summary>What the player asked for in <see cref="ArFrame.AccountConnect"/>.</summary>
public enum AccountAction
{
    /// <summary>Nothing this frame.</summary>
    None,

    /// <summary>Start connecting.</summary>
    Connect,

    /// <summary>Stop waiting for the code.</summary>
    Cancel,

    /// <summary>End the connection.</summary>
    Disconnect,
}

/// <summary>The state an <see cref="ArFrame.AccountConnect"/> panel shows; the plugin runs the connection.</summary>
/// <param name="Status">Where it stands.</param>
public sealed record AccountState(AccountStatus Status)
{
    /// <summary>The code to confirm, while waiting.</summary>
    public string? UserCode { get; init; }

    /// <summary>The page that takes the code.</summary>
    public string? VerificationUrl { get; init; }

    /// <summary>When the code runs out.</summary>
    public DateTimeOffset? CodeExpires { get; init; }

    /// <summary>The account connected to.</summary>
    public string? AccountName { get; init; }

    /// <summary>Why the last attempt failed.</summary>
    public string? Error { get; init; }
}

public sealed partial class ArFrame
{
    private readonly Dictionary<uint, double> armedUntil = [];
    private readonly Dictionary<uint, string> armedLabels = [];
    private readonly Dictionary<uint, bool> secretShown = [];
    private readonly Dictionary<uint, bool> paintValue = [];

    /// <summary>
    /// A compass needle pointing to a target: <paramref name="relativeAngle"/> in radians from
    /// straight ahead, clockwise; it turns from grey to the ok colour as it points ahead. Arrived,
    /// it shows a ring with a dot.
    /// </summary>
    public void CompassNeedle(float relativeAngle, float size = 22f, bool arrived = false)
    {
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(side * 0.5f);
        if (arrived)
        {
            drawList.AddCircle(center, side * 0.4f, Style.Ok.Text, 24, Px(2f));
            drawList.AddCircleFilled(center, side * 0.14f, Style.Ok.Text, 12);
            return;
        }

        var angle = MathF.IEEERemainder(relativeAngle, MathF.Tau);
        var onCourse = 1f - (MathF.Abs(angle) / MathF.PI);
        var ink = PackedColor.Lerp(Style.TextMuted, Style.Ok.Text, MathF.Pow(onCourse, 3f));
        var forward = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
        var sideways = new Vector2(-forward.Y, forward.X);
        var r = side * 0.45f;
        var tip = center + (forward * r);
        var left = center - (forward * r * 0.6f) + (sideways * r * 0.6f);
        var right = center - (forward * r * 0.6f) - (sideways * r * 0.6f);
        var notch = center - (forward * r * 0.2f);

        // An arrowhead with a notch, filled as two triangles, outlined so it reads on any ground.
        drawList.AddTriangleFilled(tip, left, notch, ink);
        drawList.AddTriangleFilled(tip, notch, right, ink);
        drawList.AddLine(tip, left, Style.Window, Px(1f));
        drawList.AddLine(left, notch, Style.Window, Px(1f));
        drawList.AddLine(notch, right, Style.Window, Px(1f));
        drawList.AddLine(right, tip, Style.Window, Px(1f));
    }

    /// <summary>
    /// A game icon as a tile with marks on it: a number in the corner (item level), a star for a
    /// favourite, the accent outline for the one in use, a colour wash on hover, dimmed when not
    /// available but still clickable, and a tooltip.
    /// </summary>
    /// <returns>True on the frame it was clicked; open a context menu on the item after it.</returns>
    public bool GameTile(string id, uint? iconId, GameTileMarks marks, float size = 48f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(marks);
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(side));
        var hovered = ImGui.IsItemHovered();
        var max = min + new Vector2(side);
        var drawList = ImGui.GetWindowDrawList();
        DrawGameIcon(drawList, iconId, min, side, null, marks.Unavailable ? 0x70FFFFFFu : 0xFFFFFFFFu);
        if (hovered && marks.Wash is { } wash)
        {
            drawList.AddRectFilled(min, max, (wash & 0x00FFFFFFu) | 0x40000000u, Px(3f));
        }

        if (marks.Active)
        {
            drawList.AddRect(min - new Vector2(Px(1.5f)), max + new Vector2(Px(1.5f)), Style.Accent.Fill, Px(3f), ImDrawFlags.None, Px(2.5f));
        }
        else if (hovered)
        {
            drawList.AddRect(min, max, marks.Wash ?? Style.HouseText, Px(3f), ImDrawFlags.None, Px(1.5f));
        }

        // Marks scale with the tile, so they stay readable on a big one and small on a small one.
        var fontScale = Math.Clamp(side / Px(48f), 0.7f, 1.6f);
        var font = ImGui.GetFont();
        var fontSize = ImGui.GetFontSize() * 0.85f * fontScale;
        if (marks.Corner is { } corner)
        {
            var textSize = ImGui.CalcTextSize(corner) * (fontSize / ImGui.GetFontSize());
            var at = max - textSize - new Vector2(Px(2f), Px(1f));
            for (var dx = -1; dx <= 1; dx++)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    if (dx != 0 || dy != 0)
                    {
                        drawList.AddText(font, fontSize, at + new Vector2(dx, dy), 0xE0000000u, corner);
                    }
                }
            }

            drawList.AddText(font, fontSize, at, marks.Unavailable ? Style.TextMuted : Style.Title, corner);
        }

        if (marks.Favourite)
        {
            Star(drawList, min + new Vector2(side * 0.18f), side * 0.14f, Style.House.Fill, 0xE0000000u);
        }

        if (hovered && marks.Tooltip is { } tooltip)
        {
            ShowTooltip(tooltip);
        }

        return clicked;
    }

    /// <summary>
    /// Lays out <paramref name="count"/> tiles drawn by <paramref name="drawTile"/>: in one row, one
    /// column, or a grid of <paramref name="columns"/>; in a grid, 0 fits as many as the width takes.
    /// </summary>
    public void TileGrid(int count, Action<int> drawTile, TileLayout layout = TileLayout.Grid, int columns = 0, float tileSize = 48f)
    {
        ArgumentNullException.ThrowIfNull(drawTile);
        ThrowIfClosed();
        var gap = Px(Style.SpaceUnit);
        var perRow = layout switch
        {
            TileLayout.Row => Math.Max(1, count),
            TileLayout.Column => 1,
            _ => columns > 0 ? columns : Math.Max(1, (int)((AvailableWidth() + gap) / (Px(tileSize) + gap))),
        };
        for (var i = 0; i < count; i++)
        {
            if (i % perRow != 0)
            {
                ImGui.SameLine(0f, gap);
            }

            ImGui.PushID(i);
            ImGui.BeginGroup();
            drawTile(i);
            ImGui.EndGroup();
            ImGui.PopID();
        }
    }

    /// <summary>
    /// Tiles in a horizontally scrolling strip, each <paramref name="tileWidth"/> wide and drawn by
    /// <paramref name="drawTile"/> in its own area; the last <paramref name="pinnedRight"/> tiles stay
    /// at the right edge behind a rule and do not scroll, for example inactive entries.
    /// </summary>
    public void TileStrip(string id, int count, Action<int> drawTile, float tileWidth = 110f, float height = 150f, int pinnedRight = 0)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(drawTile);
        ThrowIfClosed();
        var width = AvailableWidth();
        var tile = Px(tileWidth);
        var gap = Px(Style.SpaceUnit * 2f);
        var tall = Px(height);
        pinnedRight = Math.Clamp(pinnedRight, 0, count);
        var pinnedWidth = pinnedRight > 0 ? (pinnedRight * (tile + gap)) + gap : 0f;
        var stripWidth = MathF.Max(tile, width - pinnedWidth);
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(id);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        if (ImGui.BeginChild("##strip", new Vector2(stripWidth, tall), false, ImGuiWindowFlags.HorizontalScrollbar))
        {
            for (var i = 0; i < count - pinnedRight; i++)
            {
                StripTile(i, new Vector2(i * (tile + gap), 0f), tile, tall - Px(14f), drawTile);
            }
        }

        ImGui.EndChild();
        if (pinnedRight > 0)
        {
            var ruleX = min.X + stripWidth + (gap * 0.5f);
            ImGui.GetWindowDrawList().AddLine(new Vector2(ruleX, min.Y + Px(4f)), new Vector2(ruleX, min.Y + tall - Px(4f)), Style.Edge, Px(1f));
            ImGui.SetCursorScreenPos(new Vector2(min.X + stripWidth + gap, min.Y));
            if (ImGui.BeginChild("##pinned", new Vector2(pinnedWidth - gap, tall), false, ImGuiWindowFlags.NoScrollbar))
            {
                for (var p = 0; p < pinnedRight; p++)
                {
                    StripTile(count - pinnedRight + p, new Vector2(p * (tile + gap), 0f), tile, tall - Px(14f), drawTile);
                }
            }

            ImGui.EndChild();
        }

        ImGui.PopStyleColor();
        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, tall));
    }

    /// <summary>
    /// An icon built from layers: a game icon as the ground, a rounded colour fill inset on it, and
    /// a second icon, or a FontAwesome glyph, inset on top. For category marks such as "crafters".
    /// </summary>
    public void LayeredIcon(uint baseIcon, uint? fill = null, uint? overlayIcon = null, FontAwesomeIcon? overlayGlyph = null, float size = 32f)
    {
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        var drawList = ImGui.GetWindowDrawList();
        DrawGameIcon(drawList, baseIcon, min, side, null);
        var inset = side * 0.18f;
        if (fill is { } color)
        {
            drawList.AddRectFilled(min + new Vector2(inset), min + new Vector2(side - inset), color, side * 0.18f);
        }

        if (overlayIcon is { } top)
        {
            DrawGameIcon(drawList, top, min + new Vector2(inset * 1.2f), side - (inset * 2.4f), null);
        }
        else if (overlayGlyph is { } glyph)
        {
            DrawIcon(drawList, glyph, min + new Vector2(side * 0.5f), Style.Title);
        }
    }

    /// <summary>
    /// Numbered stages joined by a line, for example the steps of a relic: held is filled in the
    /// house colour, ticked is a ring with a tick, missing is a grey ring; the name on hover.
    /// </summary>
    /// <returns>The stage clicked this frame, or -1.</returns>
    public int StageTrack(string id, IReadOnlyList<StageState> stages, IReadOnlyList<string>? names = null, float size = 26f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(stages);
        ThrowIfClosed();
        var side = Px(size);
        var gap = Px(Style.SpaceUnit * 3f);
        var lineHeight = MathF.Max(ControlHeight, side);
        CentreOnLine(lineHeight);
        var origin = ImGui.GetCursorScreenPos();
        var min = origin + new Vector2(0f, MathF.Round((lineHeight - side) * 0.5f));
        var drawList = ImGui.GetWindowDrawList();
        var clicked = -1;
        Span<char> number = stackalloc char[4];
        ImGui.PushID(id);
        for (var i = 0; i < stages.Count; i++)
        {
            var center = min + new Vector2((i * (side + gap)) + (side * 0.5f), side * 0.5f);
            if (i > 0)
            {
                var done = stages[i - 1] != StageState.Missing && stages[i] != StageState.Missing;
                drawList.AddLine(center - new Vector2(side + gap - (side * 0.5f), 0f), center - new Vector2(side * 0.5f, 0f), done ? Style.House.Fill : Style.Edge, Px(2f));
            }

            ImGui.SetCursorScreenPos(center - new Vector2(side * 0.5f));
            ImGui.PushID(i);
            if (Clickable("##stage", new Vector2(side)))
            {
                clicked = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var r = (side * 0.5f) - Px(1f);
            switch (stages[i])
            {
                case StageState.Held:
                    drawList.AddCircleFilled(center, r, Style.House.Fill, 24);
                    break;
                case StageState.Ticked:
                    drawList.AddCircleFilled(center, r, Style.Window, 24);
                    drawList.AddCircle(center, r, Style.House.Fill, 24, Px(2f));
                    break;
                default:
                    drawList.AddCircleFilled(center, r, Style.Field, 24);
                    drawList.AddCircle(center, r, Style.Edge, 24, Px(1.5f));
                    break;
            }

            if (hovered)
            {
                drawList.AddCircle(center, r + Px(2f), Style.HouseText, 24, Px(1.5f));
                if (names is not null && i < names.Count)
                {
                    ShowTooltip(names[i]);
                }
            }

            if (stages[i] == StageState.Ticked)
            {
                Glyphs.Check(drawList, center - new Vector2(r * 0.5f), r, Style.HouseText, Px(1.6f));
            }
            else
            {
                (i + 1).TryFormat(number, out var written, provider: CultureInfo.InvariantCulture);
                using var font = Font(FontRole.Small);
                var textSize = ImGui.CalcTextSize(number[..written]);
                drawList.AddText(center - (textSize * 0.5f), stages[i] == StageState.Held ? Style.House.Text : Style.TextMuted, number[..written]);
            }
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(new Vector2(MathF.Max(0f, (stages.Count * (side + gap)) - gap), lineHeight));
        return clicked;
    }

    /// <summary>
    /// An availability grid as in a meeting poll: days across, half hours down from
    /// <paramref name="firstHalfHour"/>; drag over cells to mark or unmark them. With
    /// <paramref name="others"/> the counts of everyone else show as a heat behind the cells.
    /// </summary>
    /// <returns>True on the frame a cell changed.</returns>
    public bool AvailabilityGrid(string id, bool[,] slots, IReadOnlyList<string> days, int firstHalfHour = 36, int[,]? others = null) =>
        AvailabilityGrid(id, slots, days, firstHalfHour, others, readOnly: false);

    /// <summary>
    /// The availability grid, read only when <paramref name="readOnly"/> is set: it shows the cells
    /// and the counts on hover, and a drag changes nothing, for a plan that is shown, not edited.
    /// </summary>
    /// <returns>True on the frame a cell changed; never while read only.</returns>
    public bool AvailabilityGrid(string id, bool[,] slots, IReadOnlyList<string> days, int firstHalfHour, int[,]? others, bool readOnly)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slots);
        ArgumentNullException.ThrowIfNull(days);
        ThrowIfClosed();
        var dayCount = Math.Min(days.Count, slots.GetLength(0));
        var rows = slots.GetLength(1);
        var othersMax = 1;
        if (others is not null)
        {
            foreach (var value in others)
            {
                othersMax = Math.Max(othersMax, value);
            }
        }

        var lineHeight = ImGui.GetTextLineHeight();
        float labelWidth;
        using (Font(FontRole.Small))
        {
            labelWidth = ImGui.CalcTextSize("00:00").X + Px(Style.SpaceUnit * 2f);
        }

        var width = AvailableWidth();
        var cellWidth = MathF.Max(Px(24f), (width - labelWidth) / Math.Max(1, dayCount));
        var cellHeight = Px(12f);
        var min = ImGui.GetCursorScreenPos();
        var gridMin = min + new Vector2(labelWidth, lineHeight + Px(4f));
        var gridSize = new Vector2(dayCount * cellWidth, rows * cellHeight);
        var key = ImGui.GetID(id);
        var drawList = ImGui.GetWindowDrawList();
        var changed = false;

        using (Font(FontRole.Small))
        {
            for (var d = 0; d < dayCount; d++)
            {
                var size = ImGui.CalcTextSize(days[d]);
                drawList.AddText(new Vector2(gridMin.X + (d * cellWidth) + ((cellWidth - size.X) * 0.5f), min.Y), Style.TextSecondary, days[d]);
            }

            Span<char> time = stackalloc char[5];
            for (var r = 0; r < rows; r += 2)
            {
                var halfHour = (firstHalfHour + r) % 48;
                Two(time, 0, halfHour / 2);
                time[2] = ':';
                Two(time, 3, halfHour % 2 * 30);
                drawList.AddText(new Vector2(min.X, gridMin.Y + (r * cellHeight) - (ImGui.GetTextLineHeight() * 0.5f)), Style.TextMuted, time);
            }
        }

        ImGui.SetCursorScreenPos(gridMin);
        ImGui.InvisibleButton(id, Vector2.Max(gridSize, Vector2.One));
        var active = ImGui.IsItemActive();
        var mouse = ImGui.GetIO().MousePos;
        var hoverDay = (int)MathF.Floor((mouse.X - gridMin.X) / cellWidth);
        var hoverRow = (int)MathF.Floor((mouse.Y - gridMin.Y) / cellHeight);
        var inside = hoverDay >= 0 && hoverDay < dayCount && hoverRow >= 0 && hoverRow < rows;
        if (!readOnly && inside && ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        if (!readOnly && ImGui.IsItemActivated() && inside)
        {
            paintValue[key] = !slots[hoverDay, hoverRow];
        }

        if (!readOnly && active && inside && paintValue.TryGetValue(key, out var paint) && slots[hoverDay, hoverRow] != paint)
        {
            slots[hoverDay, hoverRow] = paint;
            changed = true;
        }

        for (var d = 0; d < dayCount; d++)
        {
            for (var r = 0; r < rows; r++)
            {
                var cellMin = gridMin + new Vector2(d * cellWidth, r * cellHeight);
                var cellMax = cellMin + new Vector2(cellWidth - Px(1f), cellHeight - Px(1f));
                var heat = others is null ? 0f : others[Math.Min(d, others.GetLength(0) - 1), Math.Min(r, others.GetLength(1) - 1)] / (float)othersMax;
                drawList.AddRectFilled(cellMin, cellMax, heat > 0f ? PackedColor.Lerp(Style.Field, Style.House.Fill, heat * 0.7f) : Style.Field);
                if (slots[d, r])
                {
                    drawList.AddRectFilled(cellMin + new Vector2(Px(2f)), cellMax - new Vector2(Px(2f)), Style.Accent.Fill, Px(2f));
                }

                if (r % 2 == 0)
                {
                    drawList.AddLine(cellMin, new Vector2(cellMax.X, cellMin.Y), Style.Rule, 1f);
                }
            }
        }

        if (inside && ImGui.IsItemHovered() && others is not null)
        {
            var count = others[Math.Min(hoverDay, others.GetLength(0) - 1), Math.Min(hoverRow, others.GetLength(1) - 1)];
            Span<char> text = stackalloc char[8];
            count.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
            ShowTooltip(text[..written]);
        }

        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, (gridMin.Y - min.Y) + gridSize.Y));
        return changed;
    }

    /// <summary>
    /// How to get an item, step by step: a number that becomes a tick when the step is done, an
    /// icon, what to do, "have/need" and a link such as "Show on map".
    /// </summary>
    /// <returns>The index of the step whose link was clicked this frame, or -1.</returns>
    public int SourcingSteps(IReadOnlyList<SourceStep> steps) => SourcingSteps(steps, 0f);

    /// <summary>
    /// How to get an item, step by step: a number that becomes a tick when the step is done, with or
    /// without a count; a cross and struck-through text for a step that is no longer possible; an
    /// icon, what to do, one or more "have/need" counts and a link such as "Show on map". At least
    /// <paramref name="minWidth"/> wide, so it keeps its shape inside a tooltip that sizes itself.
    /// </summary>
    /// <param name="steps">The steps.</param>
    /// <param name="minWidth">The least width in unscaled pixels; 0 for the available width, or 300 inside a tooltip.</param>
    /// <returns>The index of the step whose link was clicked this frame, or -1.</returns>
    public int SourcingSteps(IReadOnlyList<SourceStep> steps, float minWidth)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ThrowIfClosed();
        var clicked = -1;
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        var floor = minWidth > 0f ? Px(minWidth) : tooltipDepth > 0 ? Px(300f) : 0f;
        Span<char> text = stackalloc char[32];
        ImGui.PushID("##sourcing");
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var done = step.Done || StepCovered(step);
            var gone = step.Unavailable && !done;
            var min = ImGui.GetCursorScreenPos();
            var width = MathF.Max(AvailableWidth(), floor);
            var circle = lineHeight + Px(4f);
            var center = min + new Vector2(circle * 0.5f, circle * 0.5f);
            drawList.AddCircleFilled(center, circle * 0.5f, done ? Style.Ok.Fill : gone ? Style.Miss.Fill : Style.Field, 20);
            if (done)
            {
                Glyphs.Check(drawList, center - new Vector2(circle * 0.3f), circle * 0.6f, Style.Ok.Text, Px(1.6f));
            }
            else if (gone)
            {
                Glyphs.Cross(drawList, center - new Vector2(circle * 0.3f), circle * 0.6f, Style.Miss.Text, Px(1.6f));
            }
            else
            {
                (i + 1).TryFormat(text, out var n, provider: CultureInfo.InvariantCulture);
                using var font = Font(FontRole.Small);
                var size = ImGui.CalcTextSize(text[..n]);
                drawList.AddText(center - (size * 0.5f), Style.TextSecondary, text[..n]);
            }

            var x = min.X + circle + Px(Style.SpaceUnit * 3f);
            if (step.IconId is { } icon)
            {
                DrawGameIcon(drawList, icon, new Vector2(x, min.Y + Px(2f)), lineHeight, null);
                x += lineHeight + Px(Style.SpaceUnit * 2f);
            }

            // The right side, the counts and the link, measured first: where it would leave the
            // text too narrow, it goes to a line of its own under the text, flush right.
            var linkWidth = step.ActionLabel is { } actionLabel && !gone
                ? (lineHeight * 0.8f) + Px(Style.SpaceUnit * 1.5f) + ImGui.CalcTextSize(actionLabel).X
                : 0f;
            var countsWidth = SourceCountsWidth(step, text);
            var rightWidth = (linkWidth > 0f ? linkWidth + Px(Style.Gap) : 0f) + countsWidth;
            var right = min.X + width;
            var stacked = rightWidth > 0f && right - rightWidth - x < Px(180f);
            var textWidth = MathF.Max(Px(60f), stacked ? right - x : right - rightWidth - x);
            var textSize = ImGui.CalcTextSize(step.Text, false, textWidth);
            var textAt = new Vector2(x, min.Y + Px(2f));
            drawList.AddText(ImGui.GetFont(), ImGui.GetFontSize(), textAt, done || gone ? Style.TextMuted : Style.Text, step.Text, textWidth);
            if (gone)
            {
                // Struck through as well as greyed and crossed: no longer possible, by shape too.
                var firstLine = MathF.Min(textWidth, ImGui.CalcTextSize(step.Text).X);
                drawList.AddLine(textAt + new Vector2(0f, lineHeight * 0.55f), textAt + new Vector2(firstLine, lineHeight * 0.55f), Style.TextMuted, Px(1f));
            }

            var sideTop = stacked ? textAt.Y + textSize.Y + Px(Style.SpaceUnit) : min.Y + Px(2f);
            if (linkWidth > 0f)
            {
                var after = ImGui.GetCursorScreenPos();

                // The link is as tall as a control with its text centred; lifted so its text stands on the line.
                ImGui.SetCursorScreenPos(new Vector2(right - linkWidth, sideTop - ((ControlHeight - lineHeight) * 0.5f)));
                ImGui.PushID(i);
                if (Link(step.ActionLabel!, LinkKind.Internal))
                {
                    clicked = i;
                }

                ImGui.PopID();
                ImGui.SetCursorScreenPos(after);
                right -= linkWidth + Px(Style.Gap);
            }

            using (Font(FontRole.Numeric))
            {
                if (step.Need > 0)
                {
                    right = SourceCount(drawList, step.Have, step.Need, null, right, sideTop, text);
                }

                if (step.Counts is { } counts)
                {
                    for (var c = counts.Count - 1; c >= 0; c--)
                    {
                        right = SourceCount(drawList, counts[c].Have, counts[c].Need, counts[c].IconId, right, sideTop, text);
                    }
                }
            }

            var used = stacked ? (sideTop - min.Y) + lineHeight + Px(2f) : textSize.Y + Px(4f);
            var rowHeight = MathF.Max(circle, used) + Px(Style.SpaceUnit * 3f);

            // The line joins this step's circle to the next one's, however tall the step grew.
            if (i < steps.Count - 1)
            {
                var nextTop = min.Y + rowHeight + ImGui.GetStyle().ItemSpacing.Y;
                drawList.AddLine(center + new Vector2(0f, circle * 0.5f), new Vector2(center.X, nextTop), Style.Edge, Px(1f));
            }

            ImGui.SetCursorScreenPos(min);
            ImGui.Dummy(new Vector2(width, rowHeight));
        }

        ImGui.PopID();
        return clicked;
    }

    /// <summary>The width the counts of a step take on their line, gaps included.</summary>
    private float SourceCountsWidth(SourceStep step, Span<char> text)
    {
        using var figures = Font(FontRole.Numeric);
        var width = 0f;
        if (step.Need > 0)
        {
            width += CountWidth(step.Have, step.Need, false, text);
        }

        if (step.Counts is { } counts)
        {
            for (var c = 0; c < counts.Count; c++)
            {
                width += CountWidth(counts[c].Have, counts[c].Need, counts[c].IconId is not null, text);
            }
        }

        return width;
    }

    private float CountWidth(int have, int need, bool icon, Span<char> text)
    {
        have.TryFormat(text, out var w, "N0", CultureInfo.CurrentCulture);
        text[w++] = '/';
        need.TryFormat(text[w..], out var w2, "N0", CultureInfo.CurrentCulture);
        var size = ImGui.CalcTextSize(text[..(w + w2)]);
        return size.X + (icon ? size.Y + Px(Style.SpaceUnit) : 0f) + Px(Style.Gap);
    }

    /// <summary>One "have/need" count right-aligned at <paramref name="right"/>, with an optional icon; returns the new right edge.</summary>
    private float SourceCount(ImDrawListPtr drawList, int have, int need, uint? iconId, float right, float top, Span<char> text)
    {
        have.TryFormat(text, out var w, "N0", CultureInfo.CurrentCulture);
        text[w++] = '/';
        need.TryFormat(text[w..], out var w2, "N0", CultureInfo.CurrentCulture);
        w += w2;
        var size = ImGui.CalcTextSize(text[..w]);
        var enough = have >= need;
        drawList.AddText(new Vector2(right - size.X, top), enough ? Style.Ok.Text : Style.Wait.Text, text[..w]);
        right -= size.X;
        if (iconId is { } icon)
        {
            var side = size.Y;
            right -= side + Px(Style.SpaceUnit);
            DrawGameIcon(drawList, icon, new Vector2(right, top), side, null);
        }

        return right - Px(Style.Gap);
    }

    /// <summary>
    /// The account connection of an online plugin: a connect button; while waiting, the code to
    /// confirm in large letters with copy, the page to open, the time left and cancel; connected,
    /// the account with a disconnect that asks twice; failed, the reason and retry. The plugin
    /// runs the connection and passes its state in.
    /// </summary>
    public AccountAction AccountConnect(string id, AccountState state)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(state);
        ThrowIfClosed();
        var action = AccountAction.None;
        ImGui.PushID(id);
        switch (state.Status)
        {
            case AccountStatus.AwaitingCode:
                Paragraph(host.Texts.AccountEnterCode);
                if (state.UserCode is { } code)
                {
                    using (Font(FontRole.Display))
                    {
                        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.HouseText), code);
                    }

                    if (Button(host.Texts.Copy, ButtonKind.Tonal))
                    {
                        ImGui.SetClipboardText(code);
                        currentWindow?.ShowToast(host.Texts.Copied, ToastKind.Success);
                    }

                    if (state.VerificationUrl is { } url)
                    {
                        ImGui.SameLine();
                        if (Button(host.Texts.AccountOpenPage))
                        {
                            Util.OpenLink(url);
                        }
                    }
                }

                Spinner(16f);
                ImGui.SameLine();
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), host.Texts.AccountWaiting);
                if (state.CodeExpires is { } expires)
                {
                    ImGui.SameLine();
                    Span<char> text = stackalloc char[16];
                    var written = Core.Time.Durations.Format(expires - DateTimeOffset.Now, text);
                    ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextFaint), text[..written]);
                }

                if (Button(host.Texts.Cancel, ButtonKind.Text))
                {
                    action = AccountAction.Cancel;
                }

                break;

            case AccountStatus.Connected:
                StatusDot(StatusKind.Online, state.AccountName ?? host.Texts.AccountConnected);
                // A far-reaching action: a real button in the danger colour that asks a second click.
                if (ArmButton(host.Texts.AccountDisconnect, 4f, ButtonKind.Danger))
                {
                    action = AccountAction.Disconnect;
                }

                break;

            case AccountStatus.Failed:
                Callout(host.Texts.AccountFailed, state.Error ?? string.Empty, CalloutKind.Error);
                if (Button(host.Texts.AccountRetry))
                {
                    action = AccountAction.Connect;
                }

                break;

            default:
                StatusDot(StatusKind.Offline, host.Texts.AccountNotConnected);
                if (Button(host.Texts.AccountConnect))
                {
                    action = AccountAction.Connect;
                }

                break;
        }

        ImGui.PopID();
        return action;
    }

    /// <summary>
    /// A secret such as an API key: hidden as dots, with an eye to show it for a moment and a
    /// button to paste it from the clipboard.
    /// </summary>
    /// <returns>True on the frame it changed.</returns>
    public bool SecretField(string label, ref string value, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();
        FieldLabel(label);
        var key = ImGui.GetID(label);
        var shown = secretShown.TryGetValue(key, out var s) && s;
        var button = ImGui.GetFrameHeight();
        ImGui.PushID(label);
        ImGui.SetNextItemWidth(MathF.Max(Px(80f), AvailableWidth() - ((button + Px(Style.SpaceUnit)) * 2f)));
        var flags = shown ? ImGuiInputTextFlags.None : ImGuiInputTextFlags.Password;
        var changed = ImGui.InputTextWithHint("##secret", hint ?? string.Empty, ref value, 512, flags);
        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        if (ToolIcon("##show", shown ? FontAwesomeIcon.EyeSlash : FontAwesomeIcon.Eye, shown ? host.Texts.SecretHide : host.Texts.SecretShow, true))
        {
            secretShown[key] = !shown;
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        if (ToolIcon("##paste", FontAwesomeIcon.Paste, host.Texts.SecretPaste, true))
        {
            var pasted = ImGui.GetClipboardText();
            if (!string.IsNullOrWhiteSpace(pasted))
            {
                value = pasted.Trim();
                changed = true;
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A button that asks twice: the first click arms it, it then says "Click again to confirm"
    /// with a bar running down for <paramref name="seconds"/>, and only a second click in that time
    /// acts. For a destructive action where a dialog would be too much. The button keeps its size
    /// and place in both states, as wide as the longer text, so nothing beside it moves.
    /// </summary>
    public bool ArmButton(string label, float seconds = 4f, ButtonKind kind = ButtonKind.Fill) => ArmButton(label, true, seconds, kind);

    /// <summary>The arm-to-confirm button, greyed and never armed while <paramref name="enabled"/> is false.</summary>
    public bool ArmButton(string label, bool enabled, float seconds = 4f, ButtonKind kind = ButtonKind.Fill)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }
        var key = ImGui.GetID(label);
        var armed = armedUntil.TryGetValue(key, out var until) && Now < until;
        if (!armedLabels.TryGetValue(key, out var armedLabel))
        {
            armedLabel = $"{host.Texts.ArmShort}###{label}";
            armedLabels[key] = armedLabel;
        }

        if (!enabled)
        {
            armedUntil.Remove(key);
            armed = false;
        }

        // One width for both texts, so arming changes what the button says, not its size; the short
        // question keeps a rare action at its own width, the full hint stands in its tooltip.
        var width = MathF.Max(ImGui.CalcTextSize(Label.Visible(label)).X, ImGui.CalcTextSize(host.Texts.ArmShort).X) + (Px(Style.ButtonPaddingX) * 2f);
        var clicked = ButtonCore(armed ? armedLabel : label, kind, enabled, 0f, out var min, out var max, width);
        if (armed)
        {
            var share = (float)Math.Clamp((until - Now) / seconds, 0.0, 1.0);
            ImGui.GetWindowDrawList().AddRectFilled(new Vector2(min.X, max.Y - Px(2.5f)), new Vector2(min.X + ((max.X - min.X) * share), max.Y), Style.Danger.Text);
            if (ImGui.IsItemHovered())
            {
                ShowTooltip(host.Texts.ArmConfirm);
            }
        }

        if (!clicked)
        {
            return false;
        }

        if (armed)
        {
            armedUntil.Remove(key);
            return true;
        }

        armedUntil[key] = Now + seconds;
        return false;
    }

    private static int FormatSeconds(float seconds, Span<char> into)
    {
        var whole = (int)MathF.Max(0f, seconds);
        (whole / 60).TryFormat(into, out var w, provider: CultureInfo.InvariantCulture);
        into[w++] = ':';
        Two(into, w, whole % 60);
        return w + 2;
    }

    private void StripTile(int index, Vector2 at, float width, float height, Action<int> drawTile)
    {
        ImGui.SetCursorPos(at);
        ImGui.PushID(index);
        if (ImGui.BeginChild("##tile", new Vector2(width, height), false, ImGuiWindowFlags.NoScrollbar))
        {
            var min = ImGui.GetWindowPos();
            ImGui.GetWindowDrawList().AddRectFilled(min, min + ImGui.GetWindowSize(), Style.Field, Px(Style.CardCorner));
            ImGui.SetCursorPos(new Vector2(Px(Style.SpaceUnit * 2f)));
            ImGui.PushItemWidth(width - Px(Style.SpaceUnit * 4f));
            ImGui.BeginGroup();
            drawTile(index);
            ImGui.EndGroup();
            ImGui.PopItemWidth();
        }

        ImGui.EndChild();
        ImGui.PopID();
    }
}

public sealed partial class ArFrame
{
    /// <summary>Whether every count of a sourcing step is covered: its own and each further one.</summary>
    private static bool StepCovered(SourceStep step)
    {
        if (step.Need <= 0 && (step.Counts is null || step.Counts.Count == 0))
        {
            return false;
        }

        if (step.Need > 0 && step.Have < step.Need)
        {
            return false;
        }

        if (step.Counts is { } counts)
        {
            for (var i = 0; i < counts.Count; i++)
            {
                if (counts[i].Need > 0 && counts[i].Have < counts[i].Need)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
