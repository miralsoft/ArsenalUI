using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Game;
using ArsenalUI.Core.Search;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;

namespace ArsenalUI;

/// <summary>An option of a filter: a label, and optionally an icon, a game icon and a count.</summary>
/// <param name="Label">The text; also the tooltip of icon-only tiles.</param>
/// <param name="Icon">An icon from Dalamud's FontAwesome set, or null.</param>
/// <param name="GameIcon">A game icon id, for example a job's, or null; drawn when the host has textures.</param>
public sealed record FilterOption(string Label, FontAwesomeIcon? Icon = null, uint? GameIcon = null)
{
    /// <summary>How many entries the option would show, written small after the label; null for none.</summary>
    public int? Count { get; init; }

    /// <summary>A short text for icon tiles when the game icon cannot be drawn, for example a job's abbreviation.</summary>
    public string? ShortText { get; init; }
}

/// <summary>A three-way filter: no matter, only these, or not these.</summary>
public enum FilterState
{
    /// <summary>The option does not filter.</summary>
    Any,

    /// <summary>Only entries with this option.</summary>
    Include,

    /// <summary>No entries with this option.</summary>
    Exclude,
}

/// <summary>Which groups a job picker offers.</summary>
[Flags]
public enum JobGroups
{
    /// <summary>Tanks, healers and damage dealers.</summary>
    Combat = 1,

    /// <summary>Disciples of the Hand.</summary>
    Crafters = 2,

    /// <summary>Disciples of the Land.</summary>
    Gatherers = 4,

    /// <summary>Everything.</summary>
    All = Combat | Crafters | Gatherers,
}

public sealed partial class ArFrame
{
    private readonly Dictionary<string, FilterOption[][]> jobOptions = new(StringComparer.Ordinal);
    private readonly Dictionary<uint, bool[]> jobFlags = [];

    /// <summary>
    /// Filter chips with icons and counts: several can be on; a row that wraps, with "Clear
    /// filters" while any is on.
    /// </summary>
    /// <returns>True on the frame any chip changed.</returns>
    public bool FilterChips(string id, IReadOnlyList<FilterOption> options, bool[] selected)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(selected);
        ThrowIfClosed();
        if (selected.Length < options.Count)
        {
            throw new ArgumentException("One flag per option is needed.", nameof(selected));
        }

        var changed = false;
        var any = false;
        var start = ImGui.GetCursorScreenPos().X;
        var right = start + ImGui.GetContentRegionAvail().X;
        var x = start;
        ImGui.PushID(id);
        for (var i = 0; i < options.Count; i++)
        {
            var state = selected[i] ? FilterState.Include : FilterState.Any;
            x = WrapChip(i, x, start, right, OptionChipWidth(options[i], state));
            if (OptionChip(options[i], i, state))
            {
                selected[i] = !selected[i];
                changed = true;
            }

            any |= selected[i];
        }

        if (any)
        {
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            if (Button(host.Texts.ClearFilters, ButtonKind.Text))
            {
                Array.Clear(selected, 0, options.Count);
                changed = true;
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>Chips of which exactly one is on, for example a category; a row that wraps.</summary>
    /// <returns>True on the frame the choice changed.</returns>
    public bool ChoiceChips(string id, IReadOnlyList<FilterOption> options, ref int index)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(options);
        ThrowIfClosed();
        var changed = false;
        var start = ImGui.GetCursorScreenPos().X;
        var right = start + ImGui.GetContentRegionAvail().X;
        var x = start;
        ImGui.PushID(id);
        for (var i = 0; i < options.Count; i++)
        {
            var state = i == index ? FilterState.Include : FilterState.Any;
            x = WrapChip(i, x, start, right, OptionChipWidth(options[i], state));
            if (OptionChip(options[i], i, state) && i != index)
            {
                index = i;
                changed = true;
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// Three-way chips: a click goes from no matter to "only these" (a tick) to "not these" (a
    /// cross, struck through) and back. For filters such as "caught" or "big fish".
    /// </summary>
    /// <returns>True on the frame any chip changed.</returns>
    public bool TriStateChips(string id, IReadOnlyList<FilterOption> options, FilterState[] states)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(states);
        ThrowIfClosed();
        if (states.Length < options.Count)
        {
            throw new ArgumentException("One state per option is needed.", nameof(states));
        }

        var changed = false;
        var start = ImGui.GetCursorScreenPos().X;
        var right = start + ImGui.GetContentRegionAvail().X;
        var x = start;
        ImGui.PushID(id);
        for (var i = 0; i < options.Count; i++)
        {
            x = WrapChip(i, x, start, right, OptionChipWidth(options[i], states[i]));
            if (OptionChip(options[i], i, states[i]))
            {
                states[i] = states[i] switch
                {
                    FilterState.Any => FilterState.Include,
                    FilterState.Include => FilterState.Exclude,
                    _ => FilterState.Any,
                };
                changed = true;
            }

            if (ImGui.IsItemHovered() && states[i] != FilterState.Any)
            {
                ShowTooltip(states[i] == FilterState.Include ? host.Texts.FiltersInclude : host.Texts.FiltersExclude);
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A grid of icon tiles that toggle, for example jobs: an on tile has an accent edge and a tick
    /// in its corner, an off tile is dimmed. The label shows as a tooltip.
    /// </summary>
    /// <returns>True on the frame any tile changed.</returns>
    public bool IconToggleGrid(string id, IReadOnlyList<FilterOption> options, bool[] selected, float iconSize = 40f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(selected);
        ThrowIfClosed();
        var side = Px(iconSize);
        var gap = Px(Style.SpaceUnit * 1.5f);
        var start = ImGui.GetCursorScreenPos().X;
        var right = start + ImGui.GetContentRegionAvail().X;
        var x = start;
        var changed = false;
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushID(id);
        for (var i = 0; i < options.Count; i++)
        {
            if (i > 0)
            {
                if (x + gap + side > right)
                {
                    x = start;
                }
                else
                {
                    ImGui.SameLine(0f, gap);
                    x += gap;
                }
            }

            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            var tileId = ImGui.GetID("##tile");
            if (ImGui.InvisibleButton("##tile", new Vector2(side)))
            {
                selected[i] = !selected[i];
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var on = Animate(tileId, selected[i]);
            var max = min + new Vector2(side);
            var corners = CornersFor(Style.BadgeCorner);
            painter.Surface(drawList, min, max, Style.Shape, corners, Style.Field, PackedColor.Lerp(hovered ? Style.AccentLine : Style.Edge, Style.Accent.Fill, on), Px(Style.LineWidth) * (1f + on));
            var option = options[i];
            var inset = new Vector2(Px(3f));
            var tint = PackedColor.Lerp(0x73FFFFFFu, 0xFFFFFFFFu, MathF.Max(on, hovered ? 0.6f : 0f));
            if (option.GameIcon is { } gameIcon && host.Textures is { } textures)
            {
                var wrap = textures.GetFromGameIcon(new GameIconLookup(gameIcon)).GetWrapOrEmpty();
                drawList.AddImage(wrap.Handle, min + inset, max - inset, Vector2.Zero, Vector2.One, tint);
            }
            else if (option.Icon is { } icon)
            {
                DrawIcon(drawList, icon, min + new Vector2(side * 0.5f), PackedColor.Lerp(Style.TextMuted, Style.AccentText, on));
            }
            else
            {
                using var font = Font(FontRole.Small);
                var text = option.ShortText ?? option.Label;
                var size = ImGui.CalcTextSize(text);
                drawList.AddText(min + ((new Vector2(side) - size) * 0.5f), PackedColor.Lerp(Style.TextMuted, Style.AccentText, on), text);
            }

            if (on > 0.05f)
            {
                var badge = side * 0.36f;
                var badgeMin = new Vector2(max.X - badge + Px(2f), min.Y - Px(2f));
                Glyphs.Diamond(drawList, badgeMin, badge, PackedColor.Fade(Style.Accent.Fill, on), filled: true, 1f);
                var tick = badge * 0.5f;
                Glyphs.Check(drawList, badgeMin + new Vector2((badge - tick) * 0.5f), tick, PackedColor.Fade(Style.Accent.Text, on), MathF.Max(1f, Px(1.4f)));
            }

            if (hovered)
            {
                ShowTooltip(option.Label);
            }

            x += side;
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A job picker: the game's jobs as icon tiles, grouped by role, with "all" and "none" for
    /// every group offered at the top and for each group at its heading. Names follow the library's language; the icons need <see cref="ArsenalUi.Textures"/>,
    /// otherwise the tiles show the abbreviations.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="selected">The chosen jobs' ids; changed in place.</param>
    /// <param name="groups">Which groups to offer.</param>
    /// <param name="iconSize">The tile size in unscaled pixels.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool JobPicker(string id, ISet<uint> selected, JobGroups groups = JobGroups.All, float iconSize = 36f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(selected);
        ThrowIfClosed();
        var options = JobOptions();
        var changed = false;
        ImGui.PushID(id);

        // All and none across every group offered, before the groups' own.
        var allJobs = SmallLink(host.Texts.FiltersAll);
        ImGui.SameLine(0f, Px(Style.SpaceUnit * 3f));
        var noJobs = SmallLink(host.Texts.FiltersNone);
        if (allJobs || noJobs)
        {
            foreach (var job in Jobs.All)
            {
                var group = job.Role switch
                {
                    JobRole.Crafter => JobGroups.Crafters,
                    JobRole.Gatherer => JobGroups.Gatherers,
                    _ => JobGroups.Combat,
                };
                if ((groups & group) == 0)
                {
                    continue;
                }

                if (allJobs)
                {
                    selected.Add(job.Id);
                }
                else
                {
                    selected.Remove(job.Id);
                }
            }

            changed = true;
        }

        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
        foreach (var role in Enum.GetValues<JobRole>())
        {
            var group = role switch
            {
                JobRole.Crafter => JobGroups.Crafters,
                JobRole.Gatherer => JobGroups.Gatherers,
                _ => JobGroups.Combat,
            };
            if ((groups & group) == 0)
            {
                continue;
            }

            var jobs = RoleJobs(role);
            var roleOptions = options[(int)role];
            ImGui.PushID((int)role);
            var flagsKey = ImGui.GetID("##flags");
            if (!jobFlags.TryGetValue(flagsKey, out var flags) || flags.Length != jobs.Count)
            {
                flags = new bool[jobs.Count];
                jobFlags[flagsKey] = flags;
            }

            for (var j = 0; j < jobs.Count; j++)
            {
                flags[j] = selected.Contains(jobs[j].Id);
            }

            using (Font(FontRole.Small))
            {
                Styled(host.Texts.RoleNames[(int)role], Style.TextMuted, upper: true);
            }

            ImGui.SameLine(0f, Px(Style.SpaceUnit * 3f));
            var all = SmallLink(host.Texts.FiltersAll);
            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            var none = SmallLink(host.Texts.FiltersNone);
            if (IconToggleGrid("##grid", roleOptions, flags, iconSize) || all || none)
            {
                for (var j = 0; j < jobs.Count; j++)
                {
                    var on = all || (!none && flags[j]);
                    if (on)
                    {
                        selected.Add(jobs[j].Id);
                    }
                    else
                    {
                        selected.Remove(jobs[j].Id);
                    }
                }

                changed = true;
            }

            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            ImGui.PopID();
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A dropdown of many options with checkboxes, a search over them, and "all" and "none". The
    /// field shows the choice in a few words.
    /// </summary>
    /// <returns>True on the frame the choice changed.</returns>
    public bool MultiSelect(string label, IReadOnlyList<FilterOption> options, bool[] selected, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(selected);
        ThrowIfClosed();
        FieldLabel(label);
        var (min, max) = FieldRect();
        var size = max - min;
        ImGui.PushID(label);
        if (ImGui.InvisibleButton("##field", size))
        {
            ImGui.OpenPopup("##options");
        }

        var hovered = ImGui.IsItemHovered();
        var open = ImGui.IsPopupOpen("##options");
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, open ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth) * (open ? 2f : 1f));

        var count = 0;
        var first = -1;
        for (var i = 0; i < options.Count; i++)
        {
            if (selected[i])
            {
                count++;
                first = first < 0 ? i : first;
            }
        }

        var padX = Px(Style.SpaceUnit * 3f);
        var textHeight = ImGui.GetTextLineHeight();
        var chevron = size.Y * 0.36f;
        var textMax = new Vector2(max.X - padX - chevron - Px(Style.SpaceUnit * 2f), max.Y);
        drawList.PushClipRect(min, textMax, true);
        var textPos = new Vector2(min.X + padX, min.Y + ((size.Y - textHeight) * 0.5f));
        if (count == 0)
        {
            drawList.AddText(textPos, Style.TextMuted, hint ?? host.Texts.FiltersNothing);
        }
        else if (count == 1)
        {
            drawList.AddText(textPos, Style.Text, options[first].Label);
        }
        else
        {
            drawList.AddText(textPos, Style.Text, string.Format(CultureInfo.CurrentCulture, host.Texts.FiltersSelected, count));
        }

        drawList.PopClipRect();
        Glyphs.ChevronDown(drawList, new Vector2(max.X - padX - chevron, min.Y + ((size.Y - chevron) * 0.5f)), chevron, open ? Style.Accent.Fill : Style.TextMuted, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));

        var changed = false;
        ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
        ImGui.SetNextWindowSizeConstraints(new Vector2(size.X, 0f), new Vector2(MathF.Max(size.X, Px(320f)), Px(420f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 2.5f)));
        if (ImGui.BeginPopup("##options"))
        {
            var key = ImGui.GetID("##search");
            var search = drafts.TryGetValue(key, out var stored) ? stored : string.Empty;
            ImGui.PushItemWidth(-1f);
            SearchField("##search", ref search);
            ImGui.PopItemWidth();
            if (search.Length > 0)
            {
                drafts[key] = search;
            }
            else
            {
                drafts.Remove(key);
            }

            if (SmallLink(host.Texts.FiltersAll))
            {
                Array.Fill(selected, true, 0, options.Count);
                changed = true;
            }

            ImGui.SameLine(0f, Px(Style.SpaceUnit * 3f));
            if (SmallLink(host.Texts.FiltersNone))
            {
                Array.Clear(selected, 0, options.Count);
                changed = true;
            }

            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            Span<char> digits = stackalloc char[12];
            for (var i = 0; i < options.Count; i++)
            {
                if (search.Length > 0 && FuzzyMatch.Score(search, options[i].Label) is null)
                {
                    continue;
                }

                ImGui.PushID(i);
                var rowMin = ImGui.GetCursorScreenPos();
                var on = selected[i];
                if (Checkbox("##check", ref on))
                {
                    selected[i] = on;
                    changed = true;
                }

                var box = ImGui.GetItemRectSize().Y;
                ImGui.PopID();
                var list = ImGui.GetWindowDrawList();
                var x = rowMin.X + box + Px(Style.SpaceUnit * 2f);
                var option = options[i];
                if (option.GameIcon is { } gameIcon && host.Textures is { } textures)
                {
                    var wrap = textures.GetFromGameIcon(new GameIconLookup(gameIcon)).GetWrapOrEmpty();
                    list.AddImage(wrap.Handle, new Vector2(x, rowMin.Y), new Vector2(x + box, rowMin.Y + box));
                    x += box + Px(Style.SpaceUnit * 2f);
                }
                else if (option.Icon is { } icon)
                {
                    DrawIcon(list, icon, new Vector2(x + (box * 0.5f), rowMin.Y + (box * 0.5f)), Style.TextMuted);
                    x += box + Px(Style.SpaceUnit * 2f);
                }

                list.AddText(new Vector2(x, rowMin.Y + ((box - textHeight) * 0.5f)), Style.Text, option.Label);
                if (option.Count is { } c)
                {
                    c.TryFormat(digits, out var written);
                    using var font = Font(FontRole.Small);
                    var countSize = ImGui.CalcTextSize(digits[..written]);
                    list.AddText(new Vector2(rowMin.X + ImGui.GetContentRegionAvail().X - countSize.X, rowMin.Y + ((box - countSize.Y) * 0.5f)), Style.TextMuted, digits[..written]);
                }
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopID();
        EndField(min, max);
        return changed;
    }

    /// <summary>
    /// The filters in force, as chips with a cross each, and "Clear filters" at the end. The plugin
    /// builds the texts, for example "Place: Lake" or "Level 50 to 90".
    /// </summary>
    /// <returns>The index of the filter removed this frame, -2 when all were cleared, -1 otherwise.</returns>
    public int ActiveFilters(string id, IReadOnlyList<string> labels)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(labels);
        ThrowIfClosed();
        if (labels.Count == 0)
        {
            return -1;
        }

        var result = -1;
        var drawList = ImGui.GetWindowDrawList();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 2f);
        var pad = Px(Style.SpaceUnit * 2.5f);
        var cross = height * 0.36f;
        var start = ImGui.GetCursorScreenPos().X;
        var right = start + ImGui.GetContentRegionAvail().X;
        var x = start;
        ImGui.PushID(id);
        for (var i = 0; i < labels.Count; i++)
        {
            var textWidth = ImGui.CalcTextSize(labels[i]).X;
            var width = pad + textWidth + Px(Style.SpaceUnit * 2f) + cross + pad;
            x = WrapChip(i, x, start, right, width);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (ImGui.InvisibleButton("##remove", new Vector2(width, height)))
            {
                result = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.7f), Style.HouseSoft, hovered ? Style.House.Fill : Style.Edge, Px(Style.LineWidth));
            drawList.AddText(new Vector2(min.X + pad, min.Y + ((height - lineHeight) * 0.5f)), Style.HouseText, labels[i]);
            Glyphs.Cross(drawList, new Vector2(min.X + pad + textWidth + Px(Style.SpaceUnit * 2f), min.Y + ((height - cross) * 0.5f)), cross, hovered ? Style.Text : Style.HouseText, MathF.Max(1f, Px(1.3f)));
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
        if (Button(host.Texts.ClearFilters, ButtonKind.Text))
        {
            result = -2;
        }

        ImGui.PopID();
        return result;
    }

    private float WrapChip(int index, float x, float start, float right, float width)
    {
        if (index == 0)
        {
            return x + width;
        }

        var gap = Px(Style.SpaceUnit * 2f);
        if (x + gap + width > right)
        {
            return start + width;
        }

        ImGui.SameLine(0f, gap);
        return x + gap + width;
    }

    private float OptionChipWidth(FilterOption option, FilterState state)
    {
        var textSize = ImGui.CalcTextSize(option.Label);
        var unit = Px(Style.SpaceUnit);
        var width = (unit * 6f) + textSize.X;
        if (state != FilterState.Any)
        {
            width += (textSize.Y * 0.8f) + unit;
        }

        if (option.Icon is not null || option.GameIcon is not null)
        {
            width += textSize.Y + (unit * 1.5f);
        }

        if (option.Count is { } count)
        {
            Span<char> digits = stackalloc char[12];
            count.TryFormat(digits, out var written);
            using var font = Font(FontRole.Small);
            width += ImGui.CalcTextSize(digits[..written]).X + (unit * 2f);
        }

        return width;
    }

    private bool OptionChip(FilterOption option, int index, FilterState state)
    {
        var textSize = ImGui.CalcTextSize(option.Label);
        var unit = Px(Style.SpaceUnit);
        var height = MathF.Max(Px(Style.ChipHeight), textSize.Y + unit);
        var size = new Vector2(OptionChipWidth(option, state), height);
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(index);
        var chipId = ImGui.GetID("##chip");
        var clicked = ImGui.InvisibleButton("##chip", size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();

        var on = Animate(chipId, state != FilterState.Any);
        var exclude = state == FilterState.Exclude;
        var drawList = ImGui.GetWindowDrawList();
        var onFill = exclude ? PackedColor.Fade(Style.Danger.Fill, 0.35f) : Style.AccentSoft;
        var onEdge = exclude ? Style.Danger.Fill : Style.Accent.Fill;
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), PackedColor.Lerp(Style.Card, onFill, on),
            PackedColor.Lerp(hovered ? Style.AccentLine : Style.CardLine, onEdge, on), Px(Style.LineWidth));

        var ink = state == FilterState.Any ? Style.TextSecondary : exclude ? Style.Danger.Text : Style.AccentText;
        var x = min.X + (unit * 3f);
        var lineHeight = textSize.Y;
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.6f);
        if (state != FilterState.Any)
        {
            var mark = lineHeight * 0.8f;
            var markMin = new Vector2(x, min.Y + ((height - mark) * 0.5f));
            if (exclude)
            {
                Glyphs.Cross(drawList, markMin, mark, ink, thickness);
            }
            else
            {
                Glyphs.Check(drawList, markMin, mark, ink, thickness);
            }

            x += mark + unit;
        }

        if (option.GameIcon is { } gameIcon && host.Textures is { } textures)
        {
            var wrap = textures.GetFromGameIcon(new GameIconLookup(gameIcon)).GetWrapOrEmpty();
            drawList.AddImage(wrap.Handle, new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), new Vector2(x + lineHeight, min.Y + ((height + lineHeight) * 0.5f)));
            x += lineHeight + (unit * 1.5f);
        }
        else if (option.Icon is { } icon)
        {
            DrawIcon(drawList, icon, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), ink);
            x += lineHeight + (unit * 1.5f);
        }
        else if (option.GameIcon is not null)
        {
            x += lineHeight + (unit * 1.5f);
        }

        var textY = min.Y + ((height - lineHeight) * 0.5f);
        drawList.AddText(new Vector2(x, textY), ink, option.Label);
        if (exclude)
        {
            // Struck through as well as red: "not these" does not rest on colour.
            drawList.AddLine(new Vector2(x, textY + (lineHeight * 0.55f)), new Vector2(x + textSize.X, textY + (lineHeight * 0.55f)), ink, Px(1.2f));
        }

        if (option.Count is { } count)
        {
            Span<char> digits = stackalloc char[12];
            count.TryFormat(digits, out var written);
            using var font = Font(FontRole.Small);
            var countSize = ImGui.CalcTextSize(digits[..written]);
            drawList.AddText(new Vector2(x + textSize.X + (unit * 2f), min.Y + ((height - countSize.Y) * 0.5f)), Style.TextMuted, digits[..written]);
        }

        return clicked;
    }

    private bool SmallLink(string text)
    {
        using var font = Font(FontRole.Small);
        var size = ImGui.CalcTextSize(text);
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(text, size);
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(min, hovered ? Style.AccentText : Style.Accent.Fill, text);
        if (hovered)
        {
            drawList.AddLine(new Vector2(min.X, min.Y + size.Y), new Vector2(min.X + size.X, min.Y + size.Y), Style.AccentText, Px(1f));
        }

        return clicked;
    }

    private FilterOption[][] JobOptions()
    {
        var language = host.Texts.Language;
        if (!jobOptions.TryGetValue(language, out var options))
        {
            options = new FilterOption[Enum.GetValues<JobRole>().Length][];
            foreach (var role in Enum.GetValues<JobRole>())
            {
                options[(int)role] = [.. RoleJobs(role).Select(j => new FilterOption($"{j.Name(language)} ({j.Abbreviation})", null, j.IconId) { ShortText = j.Abbreviation })];
            }

            jobOptions[language] = options;
        }

        return options;
    }

    private static List<JobInfo> RoleJobs(JobRole role) => RoleCache[(int)role];

    private static readonly List<JobInfo>[] RoleCache = [.. Enum.GetValues<JobRole>().Select(r => Jobs.All.Where(j => j.Role == r).ToList())];
}
