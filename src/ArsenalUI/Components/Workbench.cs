using System.Globalization;
using System.Numerics;
using System.Reflection;
using ArsenalUI.Core.Search;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>A field error for <see cref="ArFrame.FormErrors"/>: the anchor of the field and what is wrong.</summary>
/// <param name="Anchor">The key the field was marked with by <see cref="ArFrame.FormAnchor"/>.</param>
/// <param name="Message">What is wrong.</param>
public sealed record FormError(string Anchor, string Message);

public sealed partial class ArFrame
{
    private static readonly FontAwesomeIcon[] AllIcons = Enum.GetValues<FontAwesomeIcon>().Where(i => (int)i > 0).Distinct().ToArray();
    private static readonly string[] AllIconNames = AllIcons.Select(i => i.ToString()).ToArray();
    private static readonly Dictionary<Type, PropertyInfo[]> PropertyCache = [];

    private readonly Dictionary<uint, string> iconSearch = [];
    private readonly Dictionary<uint, CarouselState> carousels = [];
    private readonly Dictionary<uint, (string Query, ParsedQuery Parsed)> tokenSearches = [];
    private readonly Dictionary<string, float> formAnchors = new(StringComparer.Ordinal);
    private readonly Dictionary<uint, int> tabDrag = [];
    private readonly Dictionary<uint, bool> actionMenus = [];
    private readonly Dictionary<uint, uint> gameIconPage = [];

    /// <summary>
    /// A choice of FontAwesome icon: a button with the current icon; a click opens a search over
    /// every icon by name as a grid.
    /// </summary>
    /// <returns>True on the frame the icon changed.</returns>
    public bool IconPicker(string label, ref FontAwesomeIcon icon)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        FieldLabel(label);
        ImGui.PushID(label);
        var key = ImGui.GetID("##icon-picker");
        var side = Px(Style.FieldHeight);
        var min = ImGui.GetCursorScreenPos();
        if (Clickable("##current", new Vector2(side * 4f, side)))
        {
            ImGui.OpenPopup("##icons");
        }

        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(side * 4f, side), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, hovered ? Style.HouseText : Style.Edge, Px(1f));
        DrawIcon(drawList, icon, min + new Vector2(side * 0.5f), Style.Title);
        using (Font(FontRole.Small))
        {
            drawList.PushClipRect(min, min + new Vector2(side * 4f, side), true);
            SafeText.Draw(drawList, min + new Vector2(side, (side - ImGui.GetTextLineHeight()) * 0.5f), Style.TextMuted, AllIconNames[Math.Max(0, Array.IndexOf(AllIcons, icon))]);
            drawList.PopClipRect();
        }

        var changed = false;
        ImGui.SetNextWindowPos(min + new Vector2(0f, side + Px(4f)));
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        if (ImGui.BeginPopup("##icons"))
        {
            ScaleText();
            var search = iconSearch.TryGetValue(key, out var s) ? s : string.Empty;
            ImGui.PushItemWidth(Px(340f));
            if (SearchField("##search", ref search))
            {
                iconSearch[key] = search;
            }

            ImGui.PopItemWidth();
            var cell = Px(30f);
            ImGui.BeginChild("##grid", new Vector2(Px(340f), Px(240f)), false, ImGuiWindowFlags.None);
            var perRow = Math.Max(1, (int)(ImGui.GetContentRegionAvail().X / cell));
            var shown = 0;
            var gridMin = ImGui.GetCursorScreenPos();
            var gridList = ImGui.GetWindowDrawList();
            var query = search.Trim();
            for (var i = 0; i < AllIcons.Length && shown < 600; i++)
            {
                if (query.Length > 0 && !AllIconNames[i].Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var at = gridMin + new Vector2((shown % perRow) * cell, (shown / perRow) * cell);
                ImGui.SetCursorScreenPos(at);
                ImGui.PushID(i);
                if (Clickable("##i", new Vector2(cell)))
                {
                    icon = AllIcons[i];
                    changed = true;
                    ImGui.CloseCurrentPopup();
                }

                var over = ImGui.IsItemHovered();
                ImGui.PopID();
                if (over || AllIcons[i] == icon)
                {
                    gridList.AddRectFilled(at, at + new Vector2(cell), AllIcons[i] == icon ? Style.AccentSoft : Style.Card, Px(3f));
                }

                DrawIcon(gridList, AllIcons[i], at + new Vector2(cell * 0.5f), over ? Style.Title : Style.TextSecondary);
                if (over)
                {
                    ShowTooltip(AllIconNames[i]);
                }

                shown++;
            }

            ImGui.SetCursorScreenPos(gridMin);
            ImGui.Dummy(new Vector2(perRow * cell, MathF.Max(1f, ((shown + perRow - 1) / perRow) * cell)));
            ImGui.EndChild();
            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// Browses game icons by id, a page of 50 at a time from <paramref name="iconId"/>: previous
    /// and next page, the grid, and a click to choose; missing ids are left blank.
    /// </summary>
    /// <returns>True on the frame the icon changed.</returns>
    public bool GameIconBrowser(string id, ref uint iconId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        const uint PageSize = 50;
        var key = ImGui.GetID(id);
        if (!gameIconPage.TryGetValue(key, out var start))
        {
            start = iconId / PageSize * PageSize;
        }

        ImGui.PushID(id);
        if (ToolIcon("##prev", FontAwesomeIcon.ChevronLeft, host.Texts.PagePrevious, start >= PageSize))
        {
            start -= PageSize;
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        if (ToolIcon("##next", FontAwesomeIcon.ChevronRight, host.Texts.PageNext, true))
        {
            start += PageSize;
        }

        gameIconPage[key] = start;
        ImGui.SameLine(0f, Px(Style.Gap));
        Span<char> text = stackalloc char[24];
        start.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
        text[written++] = '-';
        (start + PageSize - 1).TryFormat(text[written..], out var w, provider: CultureInfo.InvariantCulture);
        written += w;
        using (Font(FontRole.Numeric))
        {
            ImGui.AlignTextToFramePadding();
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), text[..written]);
        }

        var cell = Px(40f);
        var perRow = Math.Max(1, (int)(AvailableWidth() / (cell + Px(3f))));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var changed = false;
        for (uint i = 0; i < PageSize; i++)
        {
            var at = min + new Vector2((i % perRow) * (cell + Px(3f)), (i / perRow) * (cell + Px(3f)));
            ImGui.SetCursorScreenPos(at);
            ImGui.PushID((int)i);
            if (Clickable("##g", new Vector2(cell)))
            {
                iconId = start + i;
                changed = true;
            }

            var over = ImGui.IsItemHovered();
            ImGui.PopID();
            if (TryGameIcon(start + i, false, out var handle))
            {
                drawList.AddImage(handle, at, at + new Vector2(cell));
            }
            else
            {
                drawList.AddRect(at, at + new Vector2(cell), Style.Rule, 0f, ImDrawFlags.None, Px(1f));
            }

            if (start + i == iconId)
            {
                drawList.AddRect(at, at + new Vector2(cell), Style.Accent.Fill, 0f, ImDrawFlags.None, Px(2f));
            }
            else if (over)
            {
                drawList.AddRect(at, at + new Vector2(cell), Style.HouseText, 0f, ImDrawFlags.None, Px(1.5f));
            }

            if (over)
            {
                (start + i).TryFormat(text, out written, provider: CultureInfo.InvariantCulture);
                ShowTooltip(text[..written]);
            }
        }

        var rows = (int)((PageSize + perRow - 1) / perRow);
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(perRow * (cell + Px(3f)), rows * (cell + Px(3f))));
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// The public settable properties of an object as setting rows with a fitting editor: a switch
    /// for true and false, a number field, a slider from 0 to 1 for fractions, a text field, a
    /// choice for an enumeration. For debug and expert settings; reads and writes by reflection.
    /// </summary>
    /// <returns>True on the frame a value changed.</returns>
    public bool PropertyGrid(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        ThrowIfClosed();
        var type = target.GetType();
        if (!PropertyCache.TryGetValue(type, out var properties))
        {
            properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0
                    && (p.PropertyType == typeof(bool) || p.PropertyType == typeof(int) || p.PropertyType == typeof(float)
                        || p.PropertyType == typeof(string) || p.PropertyType.IsEnum))
                .ToArray();
            PropertyCache[type] = properties;
        }

        var changed = false;
        ImGui.PushID(type.FullName ?? type.Name);
        foreach (var property in properties)
        {
            using var row = SettingRow(SplitWords(property.Name));
            var id = "##" + property.Name;
            var value = property.GetValue(target);
            switch (value)
            {
                case bool flag:
                    if (Switch(id, ref flag))
                    {
                        property.SetValue(target, flag);
                        changed = true;
                    }

                    break;
                case int number:
                    if (NumberField(id, ref number))
                    {
                        property.SetValue(target, number);
                        changed = true;
                    }

                    break;
                case float fraction:
                    if (Slider(id, ref fraction, 0f, 1f))
                    {
                        property.SetValue(target, fraction);
                        changed = true;
                    }

                    break;
                case Enum choice:
                    var names = Enum.GetNames(property.PropertyType);
                    var index = Array.IndexOf(names, choice.ToString());
                    if (Combo(id, ref index, names))
                    {
                        property.SetValue(target, Enum.Parse(property.PropertyType, names[index]));
                        changed = true;
                    }

                    break;
                default:
                    var text = value as string ?? string.Empty;
                    if (TextField(id, ref text))
                    {
                        property.SetValue(target, text);
                        changed = true;
                    }

                    break;
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// Pages of content to leaf through, for news or tips: the current page drawn by
    /// <paramref name="drawPage"/> in a frame of fixed height, arrows at the sides, dots below; it
    /// turns on by itself every <paramref name="autoSeconds"/> when above 0, not while the pointer is
    /// over it, and then goes round from the last page to the first.
    /// </summary>
    /// <returns>The page shown.</returns>
    public int Carousel(string id, int count, Action<int> drawPage, float height = 140f, float autoSeconds = 0f) =>
        Carousel(id, count, drawPage, new CarouselOptions { Height = height, AutoSeconds = autoSeconds });

    /// <summary>
    /// Pages of content to leaf through: the current page in a frame as tall as the page, or of a
    /// fixed height with a scrollbar when the page is taller; arrows at the sides that stop at the
    /// first and the last page unless the pages go round; dots below, each a way to its page.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="count">How many pages there are.</param>
    /// <param name="drawPage">Draws page n.</param>
    /// <param name="options">Height, turning and going round.</param>
    /// <returns>The page shown.</returns>
    public int Carousel(string id, int count, Action<int> drawPage, CarouselOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(drawPage);
        ThrowIfClosed();
        if (count <= 0)
        {
            return 0;
        }

        var key = ImGui.GetID(id);
        if (!carousels.TryGetValue(key, out var state))
        {
            state = new CarouselState { Changed = Now };
            carousels[key] = state;
        }

        var index = Math.Clamp(state.Index, 0, count - 1);
        var wraps = options.Wrap || options.AutoSeconds > 0f;
        var width = AvailableWidth();
        var inset = Px(Style.SpaceUnit * 3f);
        var arrow = Px(28f);

        // As tall as the page drawn last frame, or the height given with a scrollbar for more.
        var fixedHeight = options.Height > 0f;
        var frameHeight = fixedHeight ? Px(options.Height) : MathF.Max(Px(48f), state.Measured + (inset * 2f));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, frameHeight), Style.Shape, CornersFor(Style.CardCorner), Style.Field, Style.CardLine, Px(1f));
        ImGui.PushID(id);

        // The page, faded in after a turn.
        var fade = ReducedMotion ? 1f : Core.Motion.Easing.Progress(Now, state.Changed, 0.25f);
        ImGui.SetCursorScreenPos(min + new Vector2(arrow + Px(Style.SpaceUnit * 2f), inset));
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, MathF.Max(0.05f, fade) * ImGui.GetStyle().Alpha);
        var pageSize = new Vector2(width - ((arrow + Px(Style.SpaceUnit * 2f)) * 2f), frameHeight - (inset * 2f));
        ImGui.BeginChild("##page", pageSize, false, ImGuiWindowFlags.NoBackground | (fixedHeight ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar));
        var top = ImGui.GetCursorPosY();
        drawPage(index);
        state.Measured = ImGui.GetCursorPosY() - top - ImGui.GetStyle().ItemSpacing.Y;
        ImGui.EndChild();
        ImGui.PopStyleVar();
        var hovered = ImGui.IsMouseHoveringRect(min, min + new Vector2(width, frameHeight));

        var step = 0;
        for (var side = 0; side < 2; side++)
        {
            var possible = wraps || (side == 0 ? index > 0 : index < count - 1);
            if (!possible)
            {
                continue;
            }

            ImGui.SetCursorScreenPos(new Vector2(side == 0 ? min.X + Px(4f) : min.X + width - arrow - Px(4f), min.Y + ((frameHeight - arrow) * 0.5f)));
            if (ArrowButton(side == 0 ? "##previous" : "##next", side == 0 ? FontAwesomeIcon.ChevronLeft : FontAwesomeIcon.ChevronRight))
            {
                step = side == 0 ? -1 : 1;
            }
        }

        if (options.AutoSeconds > 0f && !hovered && Now - state.Changed >= options.AutoSeconds)
        {
            step = 1;
        }

        // The dots, each one a way to its page.
        var dot = Px(7f);
        var dotsWidth = (count * dot * 2f) - dot;
        var dotsMin = new Vector2(min.X + ((width - dotsWidth) * 0.5f), min.Y + frameHeight + Px(Style.SpaceUnit * 2f));
        for (var i = 0; i < count; i++)
        {
            var center = dotsMin + new Vector2((i * dot * 2f) + (dot * 0.5f), dot * 0.5f);
            ImGui.SetCursorScreenPos(center - new Vector2(dot));
            ImGui.PushID(i);
            if (Clickable("##dot", new Vector2(dot * 2f)) && i != index)
            {
                index = i;
                state.Changed = Now;
            }

            ImGui.PopID();
            drawList.AddCircleFilled(center, dot * 0.5f, i == index ? Style.Accent.Fill : Style.Edge, 12);
        }

        if (step != 0)
        {
            index = wraps ? (index + count + step) % count : Math.Clamp(index + step, 0, count - 1);
            state.Changed = Now;
        }

        state.Index = index;
        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, frameHeight + (dot * 2f) + Px(Style.SpaceUnit * 2f)));
        return index;
    }

    /// <summary>Shows page <paramref name="index"/> of the carousel <paramref name="id"/>, for example to open it at a chosen page.</summary>
    public void SetCarouselPage(string id, int index)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        if (!carousels.TryGetValue(key, out var state))
        {
            state = new CarouselState();
            carousels[key] = state;
        }

        state.Index = Math.Max(0, index);
        state.Changed = Now;
    }

    private sealed class CarouselState
    {
        public int Index { get; set; }

        public double Changed { get; set; }

        public float Measured { get; set; }
    }

    /// <summary>
    /// A search with filters: <c>key:value</c> for the keys given become chips under the field, a
    /// cross on a chip takes it out, and the keys are named as a hint. Returns the search read into
    /// filters and free text, parsed once per change.
    /// </summary>
    public ParsedQuery TokenSearch(string id, ref string query, IReadOnlyList<string> keys, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(keys);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        SearchField(id, ref query, hint);
        if (!tokenSearches.TryGetValue(key, out var state) || !string.Equals(state.Query, query, StringComparison.Ordinal))
        {
            state = (query, QueryTokens.Parse(query, (IReadOnlyCollection<string>)keys));
            tokenSearches[key] = state;
        }

        var parsed = state.Parsed;
        ImGui.PushID(id);
        var remove = -1;
        var lineHeight = ImGui.GetTextLineHeight();
        for (var i = 0; i < parsed.Tokens.Count; i++)
        {
            var token = parsed.Tokens[i];
            var keyWidth = SafeText.Size(token.Key).X;
            var valueWidth = SafeText.Size(token.Value).X;
            var size = new Vector2(Px(8f) + keyWidth + Px(4f) + valueWidth + Px(6f) + lineHeight * 0.8f, lineHeight + Px(6f));
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 1.5f));
            }

            WrapIfNeeded(size.X);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (Clickable("##token", size))
            {
                remove = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var drawList = ImGui.GetWindowDrawList();
            painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), Style.AccentSoft, hovered ? Style.Accent.Fill : Style.AccentLine, Px(1f));
            var y = min.Y + Px(3f);
            SafeText.Draw(drawList, new Vector2(min.X + Px(8f), y), Style.TextMuted, token.Key);
            SafeText.Draw(drawList, new Vector2(min.X + Px(8f) + keyWidth + Px(4f), y), Style.AccentText, token.Value);
            var c = new Vector2(min.X + size.X - Px(6f) - (lineHeight * 0.4f), min.Y + (size.Y * 0.5f));
            var s = lineHeight * 0.18f;
            var cross = hovered ? Style.Text : Style.TextMuted;
            drawList.AddLine(c - new Vector2(s), c + new Vector2(s), cross, Px(1.3f));
            drawList.AddLine(c + new Vector2(-s, s), c + new Vector2(s, -s), cross, Px(1.3f));
        }

        if (remove >= 0)
        {
            var kept = parsed.Tokens.Where((_, i) => i != remove);
            query = QueryTokens.Compose(kept, parsed.Text);
        }

        using (Font(FontRole.Small))
        {
            Span<char> text = stackalloc char[160];
            var written = 0;
            foreach (var name in keys)
            {
                if (written + name.Length + 3 >= text.Length)
                {
                    break;
                }

                if (written > 0)
                {
                    text[written++] = ' ';
                    text[written++] = ' ';
                }

                name.AsSpan().CopyTo(text[written..]);
                written += name.Length;
                text[written++] = ':';
            }

            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextFaint), text[..written]);
        }

        ImGui.PopID();
        return parsed;
    }

    /// <summary>Marks the previous field with <paramref name="key"/>, so <see cref="FormErrors"/> can scroll to it.</summary>
    public void FormAnchor(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        ThrowIfClosed();
        formAnchors[key] = ImGui.GetItemRectMin().Y - ImGui.GetWindowPos().Y + ImGui.GetScrollY();
    }

    /// <summary>
    /// What is wrong with a form, above it: a box in the danger colour with one line per error; a
    /// click on a line scrolls to the field marked by <see cref="FormAnchor"/>. Nothing when there
    /// are no errors.
    /// </summary>
    public void FormErrors(IReadOnlyList<FormError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        ThrowIfClosed();
        if (errors.Count == 0)
        {
            return;
        }

        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var pad = Px(Style.SpaceUnit * 3f);
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 1.5f);
        var height = (pad * 2f) + lineHeight + Px(Style.SpaceUnit) + (errors.Count * rowHeight);
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.CardCorner), (Style.Danger.Fill & 0x00FFFFFFu) | 0x30000000u, Style.Danger.Text, Px(1f));
        Span<char> text = stackalloc char[48];
        var written = Compose(text, host.Texts.FormErrorsTitle, errors.Count);
        SafeText.Draw(drawList, min + new Vector2(pad), Style.Danger.Text, text[..written]);
        ImGui.PushID("##form-errors");
        for (var i = 0; i < errors.Count; i++)
        {
            var at = min + new Vector2(pad, pad + lineHeight + Px(Style.SpaceUnit) + (i * rowHeight));
            ImGui.SetCursorScreenPos(at);
            ImGui.PushID(i);
            var clicked = Clickable("##error", new Vector2(width - (pad * 2f), rowHeight));
            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var known = formAnchors.TryGetValue(errors[i].Anchor, out var y);
            if (clicked && known)
            {
                ImGui.SetScrollY(MathF.Max(0f, y - Px(Style.Gap * 2f)));
            }

            if (hovered && known)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            drawList.AddCircleFilled(at + new Vector2(Px(4f), rowHeight * 0.45f), Px(2.5f), Style.Danger.Text);
            SafeText.Draw(drawList, at + new Vector2(Px(14f), 0f), hovered && known ? Style.Title : Style.Text, errors[i].Message);
            if (hovered && known)
            {
                var messageWidth = SafeText.Size(errors[i].Message).X;
                drawList.AddLine(at + new Vector2(Px(14f), lineHeight), at + new Vector2(Px(14f) + messageWidth, lineHeight), Style.Title, Px(1f));
            }
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, height));
    }

    /// <summary>
    /// Tabs that can be closed and moved, for documents or characters: a cross on the chosen or
    /// hovered tab closes it, dragging a tab moves it.
    /// </summary>
    /// <returns>True on the frame the tabs or the choice changed.</returns>
    public bool DocumentTabs(string id, IList<string> tabs, ref int index)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(tabs);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var dragging = tabDrag.TryGetValue(key, out var d) ? d : -1;
        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 4f);
        var pad = Px(Style.SpaceUnit * 3f);
        var close = lineHeight * 0.9f;
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddLine(new Vector2(min.X, min.Y + height), new Vector2(min.X + width, min.Y + height), Style.Rule, Px(Style.LineWidth));
        var changed = false;
        var closeIndex = -1;
        var x = min.X;
        var mouse = ImGui.GetIO().MousePos;
        var dropAt = -1;
        ImGui.PushID(id);
        for (var i = 0; i < tabs.Count; i++)
        {
            var textWidth = SafeText.Size(tabs[i]).X;
            var tabSize = new Vector2(pad + textWidth + Px(Style.SpaceUnit * 2f) + close + pad, height);
            var tabMin = new Vector2(x, min.Y);
            ImGui.SetCursorScreenPos(tabMin);
            ImGui.PushID(i);
            ImGui.InvisibleButton("##tab", tabSize);
            var hovered = ImGui.IsItemHovered();
            if (ImGui.IsItemActivated() && i != index)
            {
                index = i;
                changed = true;
            }

            if (dragging < 0 && ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 6f))
            {
                dragging = i;
                tabDrag[key] = i;
            }

            var chosen = i == index;
            if (chosen || hovered)
            {
                // The cross: its own button on the right of the tab.
                var closeMin = new Vector2(tabMin.X + tabSize.X - pad - close, tabMin.Y + ((height - close) * 0.5f));
                ImGui.SetCursorScreenPos(closeMin);
                if (Clickable("##close", new Vector2(close)))
                {
                    closeIndex = i;
                }

                var closeHovered = ImGui.IsItemHovered();
                var c = closeMin + new Vector2(close * 0.5f);
                var s = close * 0.22f;
                if (closeHovered)
                {
                    drawList.AddRectFilled(closeMin, closeMin + new Vector2(close), Style.Card, Px(2f));
                }

                drawList.AddLine(c - new Vector2(s), c + new Vector2(s), closeHovered ? Style.Text : Style.TextMuted, Px(1.3f));
                drawList.AddLine(c + new Vector2(-s, s), c + new Vector2(s, -s), closeHovered ? Style.Text : Style.TextMuted, Px(1.3f));
            }

            ImGui.PopID();
            if (chosen)
            {
                painter.Fill(drawList, tabMin + new Vector2(0f, Px(2f)), tabMin + tabSize, Style.Shape, CornersFor(Style.ChipCorner * 0.5f), 0f, Style.Card);
                drawList.AddRectFilled(new Vector2(tabMin.X, min.Y + height - Px(2.5f)), new Vector2(tabMin.X + tabSize.X, min.Y + height), Style.Accent.Fill);
            }

            SafeText.Draw(drawList, new Vector2(tabMin.X + pad, min.Y + ((height - lineHeight) * 0.5f)), chosen ? Style.AccentText : hovered ? Style.Text : Style.TextMuted, tabs[i]);
            if (dragging >= 0 && mouse.X >= tabMin.X && mouse.X < tabMin.X + tabSize.X)
            {
                dropAt = i;
            }

            x += tabSize.X;
        }

        if (dragging >= 0)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
            if (dropAt >= 0 && dropAt != dragging)
            {
                var edge = min.X;
                for (var i = 0; i < dropAt + (dropAt > dragging ? 1 : 0); i++)
                {
                    edge += pad + SafeText.Size(tabs[i]).X + Px(Style.SpaceUnit * 2f) + close + pad;
                }

                drawList.AddLine(new Vector2(edge, min.Y + Px(3f)), new Vector2(edge, min.Y + height - Px(3f)), Style.Accent.Fill, Px(3f));
            }

            if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                if (dropAt >= 0 && dropAt != dragging && dragging < tabs.Count)
                {
                    var moved = tabs[dragging];
                    var wasChosen = index == dragging;
                    tabs.RemoveAt(dragging);
                    tabs.Insert(dropAt, moved);
                    if (wasChosen)
                    {
                        index = dropAt;
                    }

                    changed = true;
                }

                tabDrag.Remove(key);
            }
        }

        if (closeIndex >= 0)
        {
            tabs.RemoveAt(closeIndex);
            if (index >= closeIndex && index > 0)
            {
                index--;
            }

            index = Math.Clamp(index, 0, Math.Max(0, tabs.Count - 1));
            changed = true;
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, height + Px(Style.SpaceUnit * 2f)));
        return changed;
    }

    /// <summary>
    /// A round action button at the bottom right of the visible content, above whatever scrolls
    /// under it; a click fans out the actions upwards with their names. Call it last in the page.
    /// </summary>
    /// <returns>The index of the action chosen this frame, or -1.</returns>
    public int FloatingActions(string id, IReadOnlyList<ToolbarItem> actions)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(actions);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var open = actionMenus.TryGetValue(key, out var o) && o;
        var after = ImGui.GetCursorScreenPos();
        var size = Px(46f);
        var margin = Px(Style.Gap);
        var windowMin = ImGui.GetWindowPos();
        var windowMax = windowMin + ImGui.GetWindowSize();
        var center = windowMax - new Vector2(margin + (size * 0.5f));
        var drawList = ImGui.GetForegroundDrawList();
        drawList.PushClipRect(windowMin, windowMax, true);
        var chosen = -1;
        ImGui.PushID(id);

        var reveal = ReducedMotion ? (open ? 1f : 0f) : Animate(key, open, 1.6f);
        if (reveal > 0.01f)
        {
            var small = size * 0.8f;
            for (var i = 0; i < actions.Count; i++)
            {
                var itemCenter = center - new Vector2(0f, (size * 0.5f) + ((i + 0.5f) * (small + Px(8f)) * reveal) + Px(4f));
                ImGui.SetCursorScreenPos(itemCenter - new Vector2(small * 0.5f));
                ImGui.PushID(i);
                if (Clickable("##action", new Vector2(small)) && open)
                {
                    chosen = i;
                    open = false;
                }

                var hovered = ImGui.IsItemHovered();
                ImGui.PopID();
                var alpha = reveal;
                drawList.AddCircleFilled(itemCenter, small * 0.5f, Core.Colors.PackedColor.Fade(hovered ? Style.Card : Style.Popup, alpha), 24);
                drawList.AddCircle(itemCenter, small * 0.5f, Core.Colors.PackedColor.Fade(Style.Edge, alpha), 24, Px(1f));
                DrawIcon(drawList, actions[i].Icon, itemCenter, Core.Colors.PackedColor.Fade(hovered ? Style.Title : Style.TextSecondary, alpha));
                var label = actions[i].Tooltip;
                var labelSize = SafeText.Size(label);
                var labelMin = itemCenter - new Vector2((small * 0.5f) + Px(8f) + labelSize.X + Px(12f), labelSize.Y * 0.5f + Px(3f));
                drawList.AddRectFilled(labelMin, labelMin + labelSize + new Vector2(Px(12f), Px(6f)), Core.Colors.PackedColor.Fade(Style.Popup, alpha * 0.95f), Px(4f));
                SafeText.Draw(drawList, labelMin + new Vector2(Px(6f), Px(3f)), Core.Colors.PackedColor.Fade(Style.Text, alpha), label);
            }
        }

        ImGui.SetCursorScreenPos(center - new Vector2(size * 0.5f));
        if (Clickable("##main", new Vector2(size)))
        {
            open = !open;
        }

        var mainHovered = ImGui.IsItemHovered();
        drawList.AddCircleFilled(center + new Vector2(0f, Px(2f)), size * 0.5f, 0x40000000u, 32);
        drawList.AddCircleFilled(center, size * 0.5f, mainHovered ? Style.AccentHover : Style.Accent.Fill, 32);

        // A plus that turns into a cross as the menu opens.
        var angle = reveal * MathF.PI * 0.25f;
        var arm = size * 0.2f;
        var a = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * arm;
        var b = new Vector2(-a.Y, a.X);
        drawList.AddLine(center - a, center + a, Style.Accent.Text, Px(2.5f));
        drawList.AddLine(center - b, center + b, Style.Accent.Text, Px(2.5f));
        drawList.PopClipRect();

        if (open && ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            open = false;
        }

        actionMenus[key] = open;
        ImGui.PopID();
        ImGui.SetCursorScreenPos(after);
        return chosen;
    }

    private static string SplitWords(string name)
    {
        var builder = new System.Text.StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
            {
                builder.Append(' ');
                builder.Append(char.ToLowerInvariant(name[i]));
            }
            else
            {
                builder.Append(name[i]);
            }
        }

        return builder.ToString();
    }
}

/// <summary>How a <see cref="ArFrame.Carousel(string, int, Action{int}, CarouselOptions)"/> behaves.</summary>
public readonly struct CarouselOptions
{
    /// <summary>The defaults: as tall as the page, no turning by itself, stopping at the ends.</summary>
    public CarouselOptions()
    {
    }

    /// <summary>The frame's height in unscaled pixels, with a scrollbar for a taller page; 0 for as tall as the page.</summary>
    public float Height { get; init; }

    /// <summary>Seconds after which it turns by itself, not while the pointer is over it; 0 for never.</summary>
    public float AutoSeconds { get; init; }

    /// <summary>Goes round from the last page to the first and back; always so while it turns by itself.</summary>
    public bool Wrap { get; init; }
}
