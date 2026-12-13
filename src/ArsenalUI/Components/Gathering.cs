using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Game;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A row of <see cref="ArFrame.GatheringSchedule"/>: a node or fish and its Eorzean window.</summary>
/// <param name="Name">The name.</param>
/// <param name="IconId">The icon, or null.</param>
/// <param name="Start">The hour the window opens, 0 to 23.</param>
/// <param name="End">The hour it closes; before the start when it crosses midnight, equal for all day.</param>
public sealed record ScheduleEntry(string Name, uint? IconId, int Start, int End);

/// <summary>An entry of <see cref="ArFrame.CollectionGrid"/>.</summary>
/// <param name="IconId">The icon.</param>
/// <param name="Name">The name, shown on hover.</param>
/// <param name="Owned">Whether the player has it.</param>
public sealed record CollectionEntry(uint IconId, string Name, bool Owned);

/// <summary>A socket of <see cref="ArFrame.MateriaSlots"/>.</summary>
/// <param name="IconId">The materia icon, or null for an empty socket.</param>
/// <param name="Name">The materia, for example "Gatherer's Guile X", shown on hover; null when empty.</param>
/// <param name="Overmeld">Whether it is an overmeld socket, which can fail.</param>
public sealed record MateriaSlot(uint? IconId, string? Name, bool Overmeld = false);

/// <summary>A step of <see cref="ArFrame.CraftRotation"/>.</summary>
/// <param name="IconId">The action icon.</param>
/// <param name="Name">The action, shown on hover.</param>
public sealed record RotationStep(uint IconId, string Name);

public sealed partial class ArFrame
{
    private const int MaxScheduleRows = 256;

    // Game role colours, ABGR: blue tanks, green healers, red damage. Game meaning, like the job
    // colours, so not theme tokens.
    private const uint TankColor = 0xFFC9783Bu;
    private const uint HealerColor = 0xFF3B9A4Au;
    private const uint DamageColor = 0xFF3C3CB5u;

    private readonly Dictionary<uint, int> rotationDrag = [];

    /// <summary>
    /// A schedule over the Eorzean day: one row per node or fish with its window as a bar on a
    /// 24-hour line, a line at the current time, and when it opens next in real time; open rows
    /// first, then by how soon they open when <paramref name="soonestFirst"/>.
    /// </summary>
    public void GatheringSchedule(IReadOnlyList<ScheduleEntry> entries, bool soonestFirst = true)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ThrowIfClosed();
        var count = Math.Min(entries.Count, MaxScheduleRows);
        var now = EorzeaTime.At(DateTimeOffset.Now);
        var hourNow = now.Hour + (now.Minute / 60f);
        Span<int> order = stackalloc int[count];
        Span<float> wait = stackalloc float[count];
        for (var i = 0; i < count; i++)
        {
            order[i] = i;
            wait[i] = DaySchedule.HoursUntilOpen(hourNow, entries[i].Start, entries[i].End);
        }

        if (soonestFirst)
        {
            for (var i = 1; i < count; i++)
            {
                var item = order[i];
                var j = i - 1;
                while (j >= 0 && wait[order[j]] > wait[item])
                {
                    order[j + 1] = order[j];
                    j--;
                }

                order[j + 1] = item;
            }
        }

        var width = ImGui.GetContentRegionAvail().X;
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 3f);
        var nameWidth = MathF.Min(width * 0.32f, Px(200f));
        var waitWidth = Px(70f);
        var min = ImGui.GetCursorScreenPos();
        var lineMin = min.X + nameWidth;
        var lineMax = min.X + width - waitWidth;
        float X(float hour) => lineMin + ((lineMax - lineMin) * hour / 24f);

        // The hour scale.
        var drawList = ImGui.GetWindowDrawList();
        Span<char> text = stackalloc char[12];
        float headerHeight;
        using (Font(FontRole.Small))
        {
            headerHeight = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit);
            for (var h = 0; h <= 24; h += 6)
            {
                h.TryFormat(text, out var written, "00", CultureInfo.InvariantCulture);
                var size = ImGui.CalcTextSize(text[..written]);
                drawList.AddText(new Vector2(Math.Clamp(X(h) - (size.X * 0.5f), lineMin, lineMax - size.X), min.Y), Style.TextMuted, text[..written]);
            }
        }

        var top = min.Y + headerHeight;
        var height = headerHeight + (count * rowHeight);
        ImGui.Dummy(new Vector2(width, height));
        var hoveredRows = ImGui.IsItemHovered();
        var mouse = ImGui.GetIO().MousePos;
        for (var h = 0; h <= 24; h += 6)
        {
            drawList.AddLine(new Vector2(X(h), top), new Vector2(X(h), min.Y + height), Style.Rule, Px(1f));
        }

        Span<DaySegment> segments = stackalloc DaySegment[2];
        for (var r = 0; r < count; r++)
        {
            var entry = entries[order[r]];
            var rowTop = top + (r * rowHeight);
            var open = wait[order[r]] <= 0f;
            if (hoveredRows && mouse.Y >= rowTop && mouse.Y < rowTop + rowHeight)
            {
                drawList.AddRectFilled(new Vector2(min.X, rowTop), new Vector2(min.X + width, rowTop + rowHeight), Style.Card);
            }

            var iconSide = lineHeight;
            var textX = min.X;
            if (entry.IconId is { } icon)
            {
                DrawGameIcon(drawList, icon, new Vector2(min.X, rowTop + ((rowHeight - iconSide) * 0.5f)), iconSide, null);
                textX += iconSide + Px(Style.SpaceUnit * 2f);
            }

            drawList.PushClipRect(new Vector2(min.X, rowTop), new Vector2(lineMin - Px(Style.SpaceUnit * 2f), rowTop + rowHeight), true);
            drawList.AddText(new Vector2(textX, rowTop + ((rowHeight - lineHeight) * 0.5f)), open ? Style.Title : Style.Text, entry.Name);
            drawList.PopClipRect();

            var barTop = rowTop + (rowHeight * 0.25f);
            var barBottom = rowTop + (rowHeight * 0.75f);
            var segmentCount = DaySchedule.Segments(entry.Start, entry.End, segments);
            for (var s = 0; s < segmentCount; s++)
            {
                drawList.AddRectFilled(new Vector2(X(segments[s].From), barTop), new Vector2(X(segments[s].To), barBottom), open ? Style.House.Fill : Style.HouseSoft, Px(2f));
            }

            // When it opens, in real time: an Eorzean hour is 175 real seconds.
            using var font = Font(FontRole.Numeric);
            int written;
            if (open)
            {
                var label = host.Texts.Open;
                written = Math.Min(label.Length, text.Length);
                label.AsSpan(0, written).CopyTo(text);
            }
            else
            {
                written = Durations.Format(TimeSpan.FromSeconds(wait[order[r]] * EorzeaTime.RealSecondsPerHour), text);
            }

            var size = ImGui.CalcTextSize(text[..written]);
            drawList.AddText(new Vector2(min.X + width - size.X, rowTop + ((rowHeight - size.Y) * 0.5f)), open ? Style.Ok.Text : Style.TextMuted, text[..written]);
        }

        var nowX = X(hourNow);
        drawList.AddLine(new Vector2(nowX, top - Px(2f)), new Vector2(nowX, min.Y + height), Style.Accent.Fill, Px(2f));
        drawList.AddTriangleFilled(new Vector2(nowX - Px(4f), top - Px(5f)), new Vector2(nowX + Px(4f), top - Px(5f)), new Vector2(nowX, top + Px(1f)), Style.Accent.Fill);
    }

    /// <summary>
    /// A recipe as a tree: each level indented with guide lines, the icon, the name, how many are
    /// needed and how many times it is crafted; with <paramref name="have"/> also what the player
    /// has, a check when it is enough.
    /// </summary>
    public void RecipeTree(RecipeTotal recipe, Func<string, int>? have = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ThrowIfClosed();
        var width = ImGui.GetContentRegionAvail().X;
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 3f);
        var indent = lineHeight * 1.3f;
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var row = 0;
        Span<char> text = stackalloc char[32];

        void Draw(RecipeTotal node, int depth, ref int rowIndex, Span<char> buffer)
        {
            var top = min.Y + (rowIndex * rowHeight);
            var left = min.X + (depth * indent);
            if (depth > 0)
            {
                var guide = left - (indent * 0.55f);
                drawList.AddLine(new Vector2(guide, top - (rowHeight * 0.5f)), new Vector2(guide, top + (rowHeight * 0.5f)), Style.Edge, Px(1f));
                drawList.AddLine(new Vector2(guide, top + (rowHeight * 0.5f)), new Vector2(left - Px(3f), top + (rowHeight * 0.5f)), Style.Edge, Px(1f));
            }

            DrawGameIcon(drawList, node.Node.IconId, new Vector2(left, top + ((rowHeight - lineHeight) * 0.5f)), lineHeight, null);
            var craftable = node.Children.Count > 0;
            drawList.AddText(new Vector2(left + lineHeight + Px(Style.SpaceUnit * 2f), top + ((rowHeight - lineHeight) * 0.5f)), craftable ? Style.Title : Style.Text, node.Node.Name);

            using (Font(FontRole.Numeric))
            {
                var x = min.X + width;
                var owned = have?.Invoke(node.Node.Name) ?? -1;
                var written = 0;
                if (owned >= 0)
                {
                    owned.TryFormat(buffer, out written, "N0", CultureInfo.CurrentCulture);
                    buffer[written++] = '/';
                }

                node.Needed.TryFormat(buffer[written..], out var w, "N0", CultureInfo.CurrentCulture);
                written += w;
                var enough = owned >= node.Needed;
                var size = ImGui.CalcTextSize(buffer[..written]);
                x -= size.X;
                drawList.AddText(new Vector2(x, top + ((rowHeight - size.Y) * 0.5f)), owned < 0 ? Style.Text : enough ? Style.Ok.Text : Style.Wait.Text, buffer[..written]);
                if (owned >= 0)
                {
                    var mark = lineHeight * 0.7f;
                    var at = new Vector2(x - mark - Px(Style.SpaceUnit * 2f), top + ((rowHeight - mark) * 0.5f));
                    if (enough)
                    {
                        Glyphs.Check(drawList, at, mark, Style.Ok.Text, Px(1.6f));
                    }
                    else
                    {
                        Glyphs.Clock(drawList, at, mark, Style.Wait.Text, Px(1.3f));
                    }

                    x = at.X;
                }

                if (craftable)
                {
                    buffer[0] = '×';
                    node.Crafts.TryFormat(buffer[1..], out var c, provider: CultureInfo.InvariantCulture);
                    using var small = Font(FontRole.Small);
                    var craftSize = ImGui.CalcTextSize(buffer[..(c + 1)]);
                    drawList.AddText(new Vector2(x - craftSize.X - Px(Style.SpaceUnit * 3f), top + ((rowHeight - craftSize.Y) * 0.5f)), Style.HouseText, buffer[..(c + 1)]);
                }
            }

            drawList.AddLine(new Vector2(left, top + rowHeight), new Vector2(min.X + width, top + rowHeight), Style.Rule, Px(1f));
            rowIndex++;
            foreach (var child in node.Children)
            {
                Draw(child, depth + 1, ref rowIndex, buffer);
            }
        }

        Draw(recipe, 0, ref row, text);
        ImGui.Dummy(new Vector2(width, row * rowHeight));
    }

    /// <summary>
    /// A collection as an icon grid, for mounts, minions or fish: what is missing is dimmed, a
    /// count and a bar on top, the name on hover.
    /// </summary>
    /// <returns>The entry clicked this frame, or null.</returns>
    public CollectionEntry? CollectionGrid(string id, IReadOnlyList<CollectionEntry> entries, float cell = 40f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(entries);
        ThrowIfClosed();
        var owned = 0;
        foreach (var entry in entries)
        {
            owned += entry.Owned ? 1 : 0;
        }

        Span<char> text = stackalloc char[32];
        owned.TryFormat(text, out var written, "N0", CultureInfo.CurrentCulture);
        text[written++] = ' ';
        text[written++] = '/';
        text[written++] = ' ';
        entries.Count.TryFormat(text[written..], out var w, "N0", CultureInfo.CurrentCulture);
        written += w;
        using (Font(FontRole.Numeric))
        {
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(owned == entries.Count && owned > 0 ? Style.Ok.Text : Style.Title), text[..written]);
        }

        ProgressMeter(entries.Count == 0 ? 0f : (float)owned / entries.Count);
        var side = Px(cell);
        var gap = Px(Style.SpaceUnit);
        var perRow = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (side + gap)));
        var rows = (entries.Count + perRow - 1) / perRow;
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2((perRow * (side + gap)) - gap, MathF.Max(1f, (rows * (side + gap)) - gap)));
        var hovered = ImGui.IsItemHovered();
        var clickedNow = ImGui.IsItemClicked();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        CollectionEntry? clicked = null;
        for (var i = 0; i < entries.Count; i++)
        {
            var at = min + new Vector2((i % perRow) * (side + gap), (i / perRow) * (side + gap));
            var entry = entries[i];
            DrawGameIcon(drawList, entry.IconId, at, side, null, entry.Owned ? 0xFFFFFFFFu : 0x40FFFFFFu);
            var over = hovered && mouse.X >= at.X && mouse.X < at.X + side && mouse.Y >= at.Y && mouse.Y < at.Y + side;
            if (!entry.Owned)
            {
                drawList.AddRect(at, at + new Vector2(side), Style.Rule, 0f, ImDrawFlags.None, Px(1f));
            }

            if (over)
            {
                drawList.AddRect(at, at + new Vector2(side), Style.HouseText, 0f, ImDrawFlags.None, Px(2f));
                ShowTooltip(entry.Name);
                if (clickedNow)
                {
                    clicked = entry;
                }
            }
        }

        return clicked;
    }

    /// <summary>
    /// The materia sockets of an item: filled ones with the materia icon, empty ones as a ring,
    /// overmeld sockets ringed in the waiting colour; the materia on hover.
    /// </summary>
    public void MateriaSlots(IReadOnlyList<MateriaSlot> slots, float size = 26f)
    {
        ArgumentNullException.ThrowIfNull(slots);
        ThrowIfClosed();
        var side = Px(size);
        var gap = Px(Style.SpaceUnit * 1.5f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(MathF.Max(0f, (slots.Count * (side + gap)) - gap), side));
        var hovered = ImGui.IsItemHovered();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var center = min + new Vector2((i * (side + gap)) + (side * 0.5f), side * 0.5f);
            var r = side * 0.5f;
            drawList.AddCircleFilled(center, r, Style.Field, 24);
            if (slot.IconId is { } icon && TryGameIcon(icon, false, out var handle))
            {
                drawList.AddImageRounded(handle, center - new Vector2(r - Px(2f)), center + new Vector2(r - Px(2f)), Vector2.Zero, Vector2.One, 0xFFFFFFFFu, r);
            }

            drawList.AddCircle(center, r, slot.Overmeld ? Style.Wait.Text : slot.IconId is null ? Style.Edge : Style.HouseText, 24, Px(slot.Overmeld ? 2f : 1.5f));
            if (hovered && Vector2.Distance(mouse, center) <= r)
            {
                ShowTooltip(slot.Name ?? (slot.Overmeld ? host.Texts.MateriaOvermeld : host.Texts.MateriaEmpty));
            }
        }
    }

    /// <summary>
    /// An item named in running text: a small chip with its icon and the name in its rarity colour
    /// that shows the item card on hover. Use <c>ImGui.SameLine()</c> around it to place it in a line.
    /// </summary>
    /// <returns>True on the frame it was clicked.</returns>
    public bool ItemLink(ItemCardInfo item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight * 0.95f;
        var nameWidth = ImGui.CalcTextSize(item.Name).X;
        var size = new Vector2(Px(3f) + icon + Px(4f) + nameWidth + Px(6f), lineHeight + Px(2f));
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(item.Name);
        var clicked = ImGui.InvisibleButton("##item", size);
        ImGui.PopID();
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        var color = RarityColors[Math.Clamp((int)item.Rarity, 0, RarityColors.Length - 1)];
        painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), 0f, hovered ? Style.Card : Style.Field);
        DrawGameIcon(drawList, item.IconId, min + new Vector2(Px(3f), (size.Y - icon) * 0.5f), icon, null);
        var textAt = min + new Vector2(Px(3f) + icon + Px(4f), Px(1f));
        drawList.AddText(textAt, color, item.Name);
        if (hovered)
        {
            drawList.AddLine(textAt + new Vector2(0f, lineHeight), textAt + new Vector2(nameWidth, lineHeight), color, Px(1f));
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        ItemTooltip(item);
        return clicked;
    }

    /// <summary>
    /// A time of day: hour and minute, each with buttons and the mouse wheel, wrapping round. With
    /// <paramref name="eorzea"/> it is an Eorzean time and says when it comes next in real time.
    /// </summary>
    /// <returns>True on the frame it changed.</returns>
    public bool TimePicker(string label, ref int hour, ref int minute, bool eorzea = false, int minuteStep = 5)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        FieldLabel(label);
        ImGui.PushID(label);
        var changed = false;
        if (eorzea)
        {
            using var font = Font(FontRole.Numeric);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.HouseText), "ET");
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
        }

        changed |= TimeSpinner("##hour", ref hour, 24, 1);
        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        using (Font(FontRole.Numeric))
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(":");
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        changed |= TimeSpinner("##minute", ref minute, 60, Math.Max(1, minuteStep));
        if (eorzea)
        {
            // Next time the Eorzean clock shows it: to the hour, plus the minutes in real seconds.
            var until = EorzeaTime.UntilHour(DateTimeOffset.Now, hour) + TimeSpan.FromSeconds(minute * EorzeaTime.RealSecondsPerHour / 60.0);
            if (until.TotalSeconds > 24 * EorzeaTime.RealSecondsPerHour)
            {
                until -= TimeSpan.FromSeconds(24 * EorzeaTime.RealSecondsPerHour);
            }

            Span<char> text = stackalloc char[16];
            var written = Durations.Format(until, text);
            ImGui.SameLine(0f, Px(Style.Gap));
            using var font = Font(FontRole.Small);
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), host.Texts.NextIn);
            ImGui.SameLine(0f, Px(Style.SpaceUnit));
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextSecondary), text[..written]);
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A crafting rotation: the actions in order as icons with their step number, wrapping; drag
    /// one to move it, right-click to take it out.
    /// </summary>
    /// <returns>True on the frame the list changed.</returns>
    public bool CraftRotation(string id, IList<RotationStep> steps, float size = 40f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(steps);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var dragging = rotationDrag.TryGetValue(key, out var from) ? from : -1;
        var side = Px(size);
        var gap = Px(Style.SpaceUnit * 2f);
        var perRow = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + gap) / (side + gap)));
        var rows = Math.Max(1, (steps.Count + perRow - 1) / perRow);
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2((perRow * (side + gap)) - gap, (rows * (side + gap)) - gap));
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        var changed = false;

        int IndexAt(Vector2 point)
        {
            var column = Math.Clamp((int)((point.X - min.X + (gap * 0.5f)) / (side + gap)), 0, perRow - 1);
            var row = Math.Clamp((int)((point.Y - min.Y + (gap * 0.5f)) / (side + gap)), 0, rows - 1);
            return Math.Clamp((row * perRow) + column, 0, Math.Max(0, steps.Count - 1));
        }

        var under = hovered || active ? IndexAt(mouse) : -1;
        if (dragging < 0 && active && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 4f) && steps.Count > 1)
        {
            dragging = IndexAt(ImGui.GetIO().MouseClickedPos[0]);
            rotationDrag[key] = dragging;
        }

        if (dragging >= 0 && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            var to = IndexAt(mouse);
            if (to != dragging && dragging < steps.Count)
            {
                var step = steps[dragging];
                steps.RemoveAt(dragging);
                steps.Insert(to, step);
                changed = true;
            }

            rotationDrag.Remove(key);
            dragging = -1;
        }

        if (hovered && dragging < 0 && ImGui.IsMouseClicked(ImGuiMouseButton.Right) && under >= 0 && under < steps.Count)
        {
            steps.RemoveAt(under);
            changed = true;
        }

        Span<char> number = stackalloc char[4];
        using var font = Font(FontRole.Small);
        for (var i = 0; i < steps.Count; i++)
        {
            var at = min + new Vector2((i % perRow) * (side + gap), (i / perRow) * (side + gap));
            var carried = i == dragging;
            DrawGameIcon(drawList, steps[i].IconId, at, side, null, carried ? 0x60FFFFFFu : 0xFFFFFFFFu);
            if (dragging >= 0 && i == under && !carried)
            {
                var edge = under < dragging ? at.X - (gap * 0.5f) : at.X + side + (gap * 0.5f);
                drawList.AddLine(new Vector2(edge, at.Y - Px(2f)), new Vector2(edge, at.Y + side + Px(2f)), Style.Accent.Fill, Px(3f));
            }
            else if (dragging < 0 && i == under && hovered)
            {
                drawList.AddRect(at, at + new Vector2(side), Style.HouseText, 0f, ImDrawFlags.None, Px(2f));
                ShowTooltip(steps[i].Name);
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            (i + 1).TryFormat(number, out var written, provider: CultureInfo.InvariantCulture);
            var textSize = ImGui.CalcTextSize(number[..written]);
            var badgeMin = at + new Vector2(-Px(3f), -Px(3f));
            var badgeMax = badgeMin + new Vector2(MathF.Max(textSize.Y, textSize.X + Px(6f)), textSize.Y);
            drawList.AddRectFilled(badgeMin, badgeMax, Style.House.Fill, textSize.Y * 0.5f);
            drawList.AddText(badgeMin + new Vector2((badgeMax.X - badgeMin.X - textSize.X) * 0.5f, 0f), Style.House.Text, number[..written]);
        }

        if (dragging >= 0 && dragging < steps.Count)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            DrawGameIcon(ImGui.GetForegroundDrawList(), steps[dragging].IconId, mouse - new Vector2(side * 0.5f), side, null, 0xD0FFFFFFu);
        }

        return changed;
    }

    /// <summary>
    /// A resource such as GP, CP or MP like the game's gauge: the name, a bar with marks every
    /// <paramref name="tick"/> points, and the value over the maximum.
    /// </summary>
    public void ResourceBar(string name, int current, int max, int tick = 0)
    {
        ArgumentNullException.ThrowIfNull(name);
        ThrowIfClosed();
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var barHeight = Px(8f);
        ImGui.Dummy(new Vector2(width, lineHeight + Px(2f) + barHeight));
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(min, Style.HouseText, name);
        Span<char> text = stackalloc char[24];
        current.TryFormat(text, out var written, "N0", CultureInfo.CurrentCulture);
        text[written++] = ' ';
        text[written++] = '/';
        text[written++] = ' ';
        max.TryFormat(text[written..], out var w, "N0", CultureInfo.CurrentCulture);
        written += w;
        using (Font(FontRole.Numeric))
        {
            var size = ImGui.CalcTextSize(text[..written]);
            drawList.AddText(new Vector2(min.X + width - size.X, min.Y), Style.Title, text[..written]);
        }

        var barMin = new Vector2(min.X, min.Y + lineHeight + Px(2f));
        var barMax = barMin + new Vector2(width, barHeight);
        drawList.AddRectFilled(barMin, barMax, Style.Field, barHeight * 0.5f);
        var share = max <= 0 ? 0f : Math.Clamp(current / (float)max, 0f, 1f);
        if (share > 0f)
        {
            drawList.AddRectFilledMultiColor(barMin, new Vector2(barMin.X + (width * share), barMax.Y), Style.HouseSoft, Style.House.Fill, Style.House.Fill, Style.HouseSoft);
        }

        if (tick > 0 && max > tick)
        {
            for (var t = tick; t < max; t += tick)
            {
                var x = barMin.X + (width * t / max);
                drawList.AddLine(new Vector2(x, barMin.Y), new Vector2(x, barMax.Y), Style.Window, Px(1.5f));
            }
        }

        drawList.AddRect(barMin, barMax, Style.Edge, barHeight * 0.5f, ImDrawFlags.None, Px(1f));
    }

    /// <summary>
    /// Role slots as in the duty finder: a shield per tank, a cross per healer, a blade per damage
    /// dealer, filled for each taken place, hollow for each open one.
    /// </summary>
    public void RoleSlots(int tanks, int tanksNeeded, int healers, int healersNeeded, int damage, int damageNeeded)
    {
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var side = lineHeight + Px(6f);
        var gap = Px(Style.SpaceUnit);
        var total = tanksNeeded + healersNeeded + damageNeeded;
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2((total * (side + gap)) + (Px(Style.Gap) * 2f), side));
        var drawList = ImGui.GetWindowDrawList();
        var x = min.X;
        void Group(int filled, int needed, uint color, FontAwesomeIcon icon)
        {
            for (var i = 0; i < needed; i++)
            {
                var at = new Vector2(x, min.Y);
                var taken = i < filled;
                if (taken)
                {
                    drawList.AddRectFilled(at, at + new Vector2(side), color, Px(3f));
                }
                else
                {
                    drawList.AddRect(at, at + new Vector2(side), color, Px(3f), ImDrawFlags.None, Px(1.5f));
                }

                DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), taken ? 0xFFFFFFFFu : color);
                x += side + gap;
            }

            x += Px(Style.Gap) - gap;
        }

        Group(tanks, tanksNeeded, TankColor, FontAwesomeIcon.ShieldAlt);
        Group(healers, healersNeeded, HealerColor, FontAwesomeIcon.Plus);
        Group(damage, damageNeeded, DamageColor, FontAwesomeIcon.Khanda);
    }

    private bool TimeSpinner(string id, ref int value, int modulo, int step)
    {
        var height = ImGui.GetFrameHeight();
        var digits = ImGui.CalcTextSize("00").X;
        var width = digits + Px(Style.SpaceUnit * 4f);
        var min = ImGui.GetCursorScreenPos();
        var changed = false;
        ImGui.InvisibleButton(id, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var wheel = ImGui.GetIO().MouseWheel;
        if (hovered && wheel != 0f)
        {
            value += wheel > 0f ? step : -step;
            changed = true;
        }

        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, hovered ? Style.HouseText : Style.Edge, Px(1f));
        ImGui.SameLine(0f, Px(2f));
        ImGui.BeginGroup();
        var small = height * 0.5f;
        if (ToolArrow(id + "up", FontAwesomeIcon.ChevronUp, small))
        {
            value += step;
            changed = true;
        }

        if (ToolArrow(id + "down", FontAwesomeIcon.ChevronDown, small))
        {
            value -= step;
            changed = true;
        }

        ImGui.EndGroup();
        value = ((value % modulo) + modulo) % modulo;
        Span<char> text = stackalloc char[2];
        text[0] = (char)('0' + (value / 10));
        text[1] = (char)('0' + (value % 10));
        using var font = Font(FontRole.Numeric);
        var size = ImGui.CalcTextSize(text);
        drawList.AddText(min + ((new Vector2(width, height) - size) * 0.5f), Style.Title, text);
        return changed;
    }

    private bool ToolArrow(string id, FontAwesomeIcon icon, float height)
    {
        var at = ImGui.GetCursorScreenPos();
        var size = new Vector2(height * 1.4f, height);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            drawList.AddRectFilled(at, at + size, Style.Card, Px(2f));
        }

        using var font = new FontScope(host.Fonts.Icons);
        Span<char> glyph = stackalloc char[1];
        glyph[0] = (char)(int)icon;
        var glyphSize = ImGui.CalcTextSize(glyph) * 0.6f;
        drawList.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.6f, at + ((size - glyphSize) * 0.5f), hovered ? Style.Text : Style.TextMuted, glyph);
        return clicked;
    }
}
