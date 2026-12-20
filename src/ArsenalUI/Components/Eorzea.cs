using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A weather period of a forecast.</summary>
/// <param name="Start">When it begins in real time.</param>
/// <param name="IconId">The weather's game icon.</param>
/// <param name="Name">The weather's name.</param>
public readonly record struct WeatherSlot(DateTimeOffset Start, uint IconId, string Name);

/// <summary>The equipment slots, in the order of the character window.</summary>
public enum GearSlot
{
    /// <summary>Main hand.</summary>
    MainHand,

    /// <summary>Off hand.</summary>
    OffHand,

    /// <summary>Head.</summary>
    Head,

    /// <summary>Body.</summary>
    Body,

    /// <summary>Hands.</summary>
    Hands,

    /// <summary>Legs.</summary>
    Legs,

    /// <summary>Feet.</summary>
    Feet,

    /// <summary>Earrings.</summary>
    Ears,

    /// <summary>Necklace.</summary>
    Neck,

    /// <summary>Bracelets.</summary>
    Wrists,

    /// <summary>Left ring.</summary>
    RingLeft,

    /// <summary>Right ring.</summary>
    RingRight,

    /// <summary>Soul crystal.</summary>
    SoulCrystal,
}

/// <summary>A piece of gear in a slot.</summary>
/// <param name="IconId">The item's game icon.</param>
/// <param name="Name">The item's name.</param>
/// <param name="ItemLevel">Its item level.</param>
/// <param name="HighQuality">Whether it is high quality.</param>
public sealed record GearPiece(uint IconId, string Name, int ItemLevel, bool HighQuality = false);

public sealed partial class ArFrame
{
    private static readonly GearSlot[] LeftSlots = [GearSlot.MainHand, GearSlot.Head, GearSlot.Body, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet];
    private static readonly GearSlot[] RightSlots = [GearSlot.OffHand, GearSlot.Ears, GearSlot.Neck, GearSlot.Wrists, GearSlot.RingLeft, GearSlot.RingRight];

    /// <summary>A weather with its icon and name on one line.</summary>
    public void WeatherBadge(uint iconId, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        ThrowIfClosed();
        IconLabel(name, gameIcon: iconId);
    }

    /// <summary>
    /// A weather forecast as a strip: one cell per period with its Eorzean start hour, icon and
    /// name; the current one marked "now" with the time until the next.
    /// </summary>
    public void WeatherForecast(ReadOnlySpan<WeatherSlot> slots)
    {
        ThrowIfClosed();
        if (slots.IsEmpty)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var width = ImGui.CalcItemWidth();
        var cell = width / slots.Length;
        var icon = MathF.Min(Px(32f), cell * 0.5f);
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
        }

        var height = (smallHeight * 2f) + icon + Px(Style.SpaceUnit * 4f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, height));
        var drawList = ImGui.GetWindowDrawList();
        Span<char> text = stackalloc char[16];
        for (var i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            var cellMin = new Vector2(min.X + (i * cell), min.Y);
            var cellMax = cellMin + new Vector2(cell - Px(2f), height);
            var current = now >= slot.Start && now < slot.Start.AddSeconds(EorzeaWeather.PeriodSeconds);
            painter.Fill(drawList, cellMin, cellMax, Style.Shape, CornersFor(Style.BadgeCorner), 0f, current ? Style.AccentSoft : Style.Field);
            if (current)
            {
                drawList.AddRectFilled(new Vector2(cellMin.X, cellMax.Y - Px(3f)), cellMax, Style.Accent.Fill);
            }

            using var font = Font(FontRole.Small);
            var y = cellMin.Y + Px(Style.SpaceUnit);
            scoped ReadOnlySpan<char> top;
            if (current)
            {
                top = host.Texts.TimeNow;
            }
            else
            {
                var et = EorzeaTime.At(slot.Start.AddSeconds(1));
                et.Hour.TryFormat(text, out _, "00");
                text[2] = ':';
                text[3] = '0';
                text[4] = '0';
                top = text[..5];
            }

            var topSize = ImGui.CalcTextSize(top);
            drawList.AddText(new Vector2(cellMin.X + ((cell - topSize.X) * 0.5f), y), current ? Style.AccentText : Style.TextMuted, top);
            y += smallHeight + Px(Style.SpaceUnit);
            DrawGameIcon(drawList, slot.IconId, new Vector2(cellMin.X + ((cell - icon) * 0.5f), y), icon, null);
            y += icon + Px(Style.SpaceUnit);
            drawList.PushClipRect(cellMin, cellMax, true);
            var nameSize = ImGui.CalcTextSize(slot.Name);
            drawList.AddText(new Vector2(cellMin.X + MathF.Max(Px(2f), (cell - nameSize.X) * 0.5f), y), Style.Text, slot.Name);
            drawList.PopClipRect();
            if (ImGui.IsMouseHoveringRect(cellMin, cellMax))
            {
                ShowTooltip(slot.Name);
            }
        }
    }

    /// <summary>
    /// A place as a link: a pin, the zone and its coordinates. Returns true on click; the plugin
    /// opens the map, for example through Dalamud's map link.
    /// </summary>
    public bool MapLink(string zone, float x, float y)
    {
        ArgumentNullException.ThrowIfNull(zone);
        ThrowIfClosed();
        Span<char> coords = stackalloc char[32];
        var written = 0;
        " (".AsSpan().CopyTo(coords);
        written = 2;
        x.TryFormat(coords[written..], out var a, "0.0", CultureInfo.InvariantCulture);
        written += a;
        ", ".AsSpan().CopyTo(coords[written..]);
        written += 2;
        y.TryFormat(coords[written..], out var b, "0.0", CultureInfo.InvariantCulture);
        written += b;
        coords[written++] = ')';

        var lineHeight = ImGui.GetTextLineHeight();
        var zoneSize = ImGui.CalcTextSize(zone);
        var coordSize = ImGui.CalcTextSize(coords[..written]);
        var size = new Vector2(lineHeight + Px(Style.SpaceUnit * 1.5f) + zoneSize.X + coordSize.X, lineHeight);
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(zone, size);
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        var ink = hovered ? Style.AccentText : Style.Accent.Fill;
        DrawIcon(drawList, FontAwesomeIcon.MapMarkerAlt, min + new Vector2(lineHeight * 0.5f), Style.House.Fill);
        var textX = min.X + lineHeight + Px(Style.SpaceUnit * 1.5f);
        drawList.AddText(new Vector2(textX, min.Y), ink, zone);
        drawList.AddText(new Vector2(textX + zoneSize.X, min.Y), Style.TextMuted, coords[..written]);
        if (hovered)
        {
            drawList.AddLine(new Vector2(textX, min.Y + lineHeight), new Vector2(textX + zoneSize.X, min.Y + lineHeight), ink, Px(Style.LineWidth));
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        return clicked;
    }

    /// <summary>A currency: its icon, the amount, and with <paramref name="max"/> the cap and a bar.</summary>
    public void Currency(uint iconId, long amount, long? max = null, string? name = null)
    {
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(Style.SpaceUnit);
        Span<char> text = stackalloc char[48];
        amount.TryFormat(text, out var written, "N0", CultureInfo.CurrentCulture);
        if (max is { } cap)
        {
            " / ".AsSpan().CopyTo(text[written..]);
            written += 3;
            cap.TryFormat(text[written..], out var c, "N0", CultureInfo.CurrentCulture);
            written += c;
        }

        float textWidth;
        using (Font(FontRole.Numeric))
        {
            textWidth = ImGui.CalcTextSize(text[..written]).X;
        }

        var nameWidth = name is null ? 0f : ImGui.CalcTextSize(name).X + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        var barHeight = max is null ? 0f : Px(4f);
        ImGui.Dummy(new Vector2(icon + Px(Style.SpaceUnit * 2f) + nameWidth + textWidth, icon + barHeight));
        var drawList = ImGui.GetWindowDrawList();
        DrawGameIcon(drawList, iconId, min, icon, null);
        var x = min.X + icon + Px(Style.SpaceUnit * 2f);
        if (name is not null)
        {
            drawList.AddText(new Vector2(x, min.Y + ((icon - lineHeight) * 0.5f)), Style.TextSecondary, name);
            x += nameWidth;
        }

        using (Font(FontRole.Numeric))
        {
            var full = max is { } m && amount >= m;
            drawList.AddText(new Vector2(x, min.Y + ((icon - ImGui.GetTextLineHeight()) * 0.5f)), full ? Style.HouseText : Style.Title, text[..written]);
        }

        if (max is { } limit && limit > 0)
        {
            var barMin = new Vector2(x, min.Y + icon + Px(1f));
            var barMax = new Vector2(x + textWidth, barMin.Y + Px(3f));
            drawList.AddRectFilled(barMin, barMax, Style.Field);
            var share = Math.Clamp((float)amount / limit, 0f, 1f);
            drawList.AddRectFilled(barMin, new Vector2(barMin.X + ((barMax.X - barMin.X) * share), barMax.Y), share >= 1f ? Style.House.Fill : Style.Accent.Fill);
        }
    }

    /// <summary>
    /// The equipment as in the character window: two columns of slots and the soul crystal, each
    /// with icon, name and item level; an empty slot shows its frame and name.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="pieces">One entry per <see cref="GearSlot"/>, null for empty.</param>
    /// <returns>The slot clicked this frame, or null.</returns>
    public GearSlot? GearSlots(string id, IReadOnlyList<GearPiece?> pieces) => GearSlots(id, pieces, default);

    /// <summary>
    /// The equipment, with a state per slot shown as a mark on its icon, a tooltip with the item or
    /// "empty" on hover, and the plugin's own menu on a right-click of a slot.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="pieces">One entry per <see cref="GearSlot"/>, null for empty.</param>
    /// <param name="options">States and the slot menu.</param>
    /// <returns>The slot clicked this frame, or null.</returns>
    public GearSlot? GearSlots(string id, IReadOnlyList<GearPiece?> pieces, GearSlotsOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(pieces);
        ThrowIfClosed();
        gearOptions = options;
        var width = AvailableWidth();
        var column = (width - Px(Style.Gap)) * 0.5f;
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight * 2.2f;
        var row = icon + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        GearSlot? clicked = null;
        ImGui.PushID(id);
        for (var side = 0; side < 2; side++)
        {
            var slots = side == 0 ? LeftSlots : RightSlots;
            for (var r = 0; r < slots.Length; r++)
            {
                var at = new Vector2(min.X + (side * (column + Px(Style.Gap))), min.Y + (r * row));
                if (GearCell(slots[r], pieces, at, column, icon))
                {
                    clicked = slots[r];
                }
            }
        }

        var crystalAt = new Vector2(min.X + column + Px(Style.Gap), min.Y + (6 * row));
        if (GearCell(GearSlot.SoulCrystal, pieces, crystalAt, column, icon))
        {
            clicked = GearSlot.SoulCrystal;
        }

        if (options.ContextMenu is { } menu && BeginMenu("##gear-menu"))
        {
            menu(gearMenuSlot);
            EndMenu();
        }

        gearOptions = default;
        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, 7 * row));
        return clicked;
    }

    /// <summary>
    /// An ingredient: icon, name, how many there are against how many are needed, and a tick once
    /// there are enough, a clock while there are not.
    /// </summary>
    public void Ingredient(uint iconId, string name, int have, int need)
    {
        ArgumentNullException.ThrowIfNull(name);
        ThrowIfClosed();

        // Never past the card or window it stands in, also beside an icon on the same line.
        var width = MathF.Min(ImGui.CalcItemWidth(), AvailableWidth());
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(Style.SpaceUnit * 1.5f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, icon + Px(Style.SpaceUnit)));
        var drawList = ImGui.GetWindowDrawList();
        var enough = have >= need;
        DrawGameIcon(drawList, iconId, min, icon, null);

        // The count in the shared form, "0 of 20,000", numbers grouped for the interface language.
        Span<char> text = stackalloc char[48];
        var written = FormatCount(have, need, text);
        var mark = lineHeight * 0.85f;
        var size = FiguresSize(text[..written]);
        var x = min.X + width - size.X;
        var nameLeft = min.X + icon + Px(Style.SpaceUnit * 2.5f);
        drawList.PushClipRect(new Vector2(nameLeft, min.Y), new Vector2(MathF.Max(nameLeft, x - mark - Px(Style.SpaceUnit * 4f)), min.Y + icon), true);
        drawList.AddText(new Vector2(nameLeft, min.Y + ((icon - lineHeight) * 0.5f)), Style.Text, name);
        drawList.PopClipRect();
        {
            DrawFigures(drawList, new Vector2(x, min.Y + ((icon - size.Y) * 0.5f)), enough ? Style.AccentText : Style.Wait.Text, text[..written]);
            var markMin = new Vector2(x - mark - Px(Style.SpaceUnit * 2f), min.Y + ((icon - mark) * 0.5f));
            if (enough)
            {
                Glyphs.Check(drawList, markMin, mark, Style.AccentText, MathF.Max(1f, Px(1.6f)));
            }
            else
            {
                Glyphs.Clock(drawList, markMin, mark, Style.Wait.Text, MathF.Max(1f, Px(1.4f)));
            }
        }

        drawList.AddLine(new Vector2(min.X, min.Y + icon + Px(Style.SpaceUnit * 0.5f)), new Vector2(min.X + width, min.Y + icon + Px(Style.SpaceUnit * 0.5f)), Style.Rule, Px(Style.LineWidth));
    }

    /// <summary>
    /// A time window, for a gathering node or a fish: "in 12:34" before it, "3:12 left" with a
    /// running bar while it is open, "ended" after it.
    /// </summary>
    public void TimeWindow(string title, DateTimeOffset start, DateTimeOffset end, uint? iconId = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ThrowIfClosed();
        var now = DateTimeOffset.UtcNow;
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight * 2f;
        var min = ImGui.GetCursorScreenPos();
        var height = icon + Px(Style.SpaceUnit * 2f);
        ImGui.Dummy(new Vector2(width, height));
        var drawList = ImGui.GetWindowDrawList();
        var active = now >= start && now < end;
        var ended = now >= end;
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), active ? Style.AccentSoft : Style.Card, active ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth));
        var x = min.X + Px(Style.SpaceUnit * 2f);
        if (iconId is { } id)
        {
            DrawGameIcon(drawList, id, new Vector2(x, min.Y + Px(Style.SpaceUnit)), icon, null);
            x += icon + Px(Style.SpaceUnit * 2.5f);
        }

        drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), ended ? Style.TextMuted : Style.Text, title);

        Span<char> duration = stackalloc char[16];
        var written = Durations.Format(active ? end - now : start - now, duration);
        var status = ended ? host.Texts.TimeEnded : string.Format(CultureInfo.CurrentCulture, active ? host.Texts.TimeLeft : host.Texts.TimeIn, duration[..written].ToString());
        using (Font(FontRole.Numeric))
        {
            var size = ImGui.CalcTextSize(status);
            drawList.AddText(new Vector2(min.X + width - size.X - Px(Style.SpaceUnit * 3f), min.Y + ((height - size.Y) * 0.5f)), active ? Style.AccentText : ended ? Style.TextFaint : Style.TextSecondary, status);
        }

        if (active)
        {
            var total = (end - start).TotalSeconds;
            var left = total > 0 ? (float)((end - now).TotalSeconds / total) : 0f;
            drawList.AddRectFilled(new Vector2(min.X + Px(2f), min.Y + height - Px(3f)), new Vector2(min.X + Px(2f) + ((width - Px(4f)) * left), min.Y + height - Px(1f)), Style.Accent.Fill);
        }
    }

    /// <summary>
    /// A character card: a large job icon or portrait, the name, the world, and the job with its
    /// level; for retainers, alts and party members.
    /// </summary>
    public void CharacterCard(string name, string world, uint jobId, int level, string? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(world);
        ThrowIfClosed();
        using (Card())
        {
            var start = ImGui.GetCursorScreenPos();
            var portrait = Px(56f);
            var job = Core.Game.Jobs.Find(jobId);
            DrawGameIcon(ImGui.GetWindowDrawList(), job?.IconId, start, portrait, job?.Abbreviation);
            ImGui.SetCursorScreenPos(start + new Vector2(portrait + Px(Style.SpaceUnit * 4f), 0f));
            ImGui.BeginGroup();
            using (Font(FontRole.Heading))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, Style.Title);
                ImGui.TextUnformatted(name);
                ImGui.PopStyleColor();
            }

            Caption(subtitle is null ? world : $"{world} · {subtitle}");
            JobBadge(jobId, showName: true, level: level);
            ImGui.EndGroup();
        }
    }

    private bool GearCell(GearSlot slot, IReadOnlyList<GearPiece?> pieces, Vector2 min, float width, float icon)
    {
        var piece = (int)slot < pieces.Count ? pieces[(int)slot] : null;
        var size = new Vector2(width, icon);
        ImGui.SetCursorScreenPos(min);
        ImGui.PushID((int)slot);
        var clicked = Clickable("##slot", size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        if (gearOptions.ContextMenu is not null && hovered && ImGui.IsMouseReleased(ImGuiMouseButton.Right))
        {
            gearMenuSlot = slot;
            ImGui.OpenPopup("##gear-menu");
        }

        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), 0f, Style.Card);
        }

        var slotName = host.Texts.GearSlots[(int)slot];
        var lineHeight = ImGui.GetTextLineHeight();
        if (piece is null)
        {
            painter.Surface(drawList, min, min + new Vector2(icon), Style.Shape, CornersFor(Style.BadgeCorner), Style.Field, Style.Rule, Px(Style.LineWidth));
            Glyphs.Diamond(drawList, min + new Vector2(icon * 0.3f), icon * 0.4f, Style.TextFaint, filled: false, Px(1f));
            drawList.AddText(new Vector2(min.X + icon + Px(Style.SpaceUnit * 2.5f), min.Y + ((icon - lineHeight) * 0.5f)), Style.TextFaint, slotName);
            GearStateMark(drawList, slot, min, icon);
            if (hovered)
            {
                GearTooltip(slotName, host.Texts.GearEmpty);
            }

            return clicked;
        }

        DrawGameIcon(drawList, piece.IconId, min, icon, null);
        var x = min.X + icon + Px(Style.SpaceUnit * 2.5f);
        drawList.PushClipRect(min, min + size, true);

        // The name and the item level as one block, centred on the icon beside them.
        float smallLine;
        using (Font(FontRole.Small))
        {
            smallLine = ImGui.GetTextLineHeight();
        }

        var top = min.Y + MathF.Max(0f, MathF.Round((icon - (lineHeight + Px(2f) + smallLine)) * 0.5f));
        drawList.AddText(new Vector2(x, top), Style.Text, piece.Name);
        using (Font(FontRole.Small))
        {
            Span<char> text = stackalloc char[24];
            "iLvl ".AsSpan().CopyTo(text);
            piece.ItemLevel.TryFormat(text[5..], out var written);
            drawList.AddText(new Vector2(x, top + lineHeight + Px(2f)), Style.TextMuted, text[..(5 + written)]);
            if (piece.HighQuality)
            {
                var hq = ImGui.GetTextLineHeight() * 0.8f;
                var at = new Vector2(x + ImGui.CalcTextSize(text[..(5 + written)]).X + Px(Style.SpaceUnit * 2f), top + lineHeight + Px(3f));
                Glyphs.Diamond(drawList, at, hq, Style.House.Fill, filled: false, Px(1.2f));
                Glyphs.Diamond(drawList, at + new Vector2(hq * 0.25f), hq * 0.5f, Style.House.Fill, filled: true, 1f);
            }
        }

        drawList.PopClipRect();
        GearStateMark(drawList, slot, min, icon);
        if (hovered)
        {
            GearTooltip(slotName, piece.Name);
        }

        return clicked;
    }

    private GearSlotsOptions gearOptions;
    private GearSlot gearMenuSlot;

    /// <summary>The slot's state as a small mark in the corner of its icon: the state's fill and its glyph.</summary>
    private void GearStateMark(ImDrawListPtr drawList, GearSlot slot, Vector2 min, float icon)
    {
        if (gearOptions.States?.Invoke(slot) is not { } state)
        {
            return;
        }

        var colors = state switch
        {
            BadgeState.Ok => Style.Ok,
            BadgeState.Wait or BadgeState.Partly => Style.Wait,
            BadgeState.Miss => Style.Miss,
            BadgeState.Danger => Style.Danger,
            _ => Style.Neutral,
        };
        var side = icon * 0.45f;
        var at = min + new Vector2(icon - (side * 0.8f), icon - (side * 0.8f));
        drawList.AddCircleFilled(at + new Vector2(side * 0.5f), side * 0.55f, colors.Fill);
        drawList.AddCircle(at + new Vector2(side * 0.5f), side * 0.55f, Style.Window, 0, Px(1.5f));
        var glyph = at + new Vector2(side * 0.15f);
        var mark = side * 0.7f;
        var thickness = MathF.Max(1f, Px(1.5f));
        switch (state)
        {
            case BadgeState.Ok:
                Glyphs.Check(drawList, glyph, mark, colors.Text, thickness);
                break;
            case BadgeState.Wait:
                Glyphs.Clock(drawList, glyph, mark, colors.Text, thickness);
                break;
            case BadgeState.Partly:
                Glyphs.HalfDiamond(drawList, glyph, mark, colors.Text, thickness);
                break;
            case BadgeState.Miss:
                Glyphs.Cross(drawList, glyph, mark, colors.Text, thickness);
                break;
            case BadgeState.Danger:
                Glyphs.Exclamation(drawList, glyph, mark, colors.Text, thickness);
                break;
            default:
                Glyphs.Diamond(drawList, glyph, mark, colors.Text, filled: false, thickness);
                break;
        }
    }

    private void GearTooltip(string slotName, string what)
    {
        BeginThemedTooltip(320f);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
        ImGui.TextUnformatted(slotName);
        ImGui.PopStyleColor();
        ImGui.TextUnformatted(what);
        EndThemedTooltip();
    }
}

/// <summary>What <see cref="ArFrame.GearSlots(string, IReadOnlyList{GearPiece}, GearSlotsOptions)"/> shows beyond the items.</summary>
public readonly struct GearSlotsOptions
{
    /// <summary>The state of a slot, drawn as a mark on its icon, for example whether it matches the target; null for none.</summary>
    public Func<GearSlot, BadgeState?>? States { get; init; }

    /// <summary>Draws the entries of a slot's menu, opened by a right-click on the slot, with the menu components; null for no menu.</summary>
    public Action<GearSlot>? ContextMenu { get; init; }
}
