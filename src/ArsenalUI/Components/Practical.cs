using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>Why a game action cannot happen now; <c>ArsenalUI.GameUi</c> finds it, <see cref="ArFrame.BlockText"/> says it.</summary>
public enum GameBlock
{
    /// <summary>Nothing blocks it.</summary>
    None,

    /// <summary>No character is logged in.</summary>
    NotLoggedIn,

    /// <summary>In combat.</summary>
    InCombat,

    /// <summary>Watching a cutscene.</summary>
    Cutscene,

    /// <summary>Changing areas or teleporting.</summary>
    BetweenAreas,

    /// <summary>Crafting.</summary>
    Crafting,

    /// <summary>Gathering.</summary>
    Gathering,

    /// <summary>Fishing.</summary>
    Fishing,

    /// <summary>In a dialogue, a shop or another event.</summary>
    Occupied,

    /// <summary>Knocked out.</summary>
    KnockedOut,

    /// <summary>Inside a duty.</summary>
    InDuty,
}

/// <summary>A kind of data an online plugin may share, for <see cref="ArFrame.ConsentPanel(string, IReadOnlyList{ConsentItem})"/>.</summary>
public sealed class ConsentItem
{
    /// <summary>A kind of data with a title and what it is for.</summary>
    public ConsentItem(string title, string description, bool enabled = false)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Enabled = enabled;
    }

    /// <summary>What it is, for example "Retainer inventories".</summary>
    public string Title { get; }

    /// <summary>What it is used for and who sees it.</summary>
    public string Description { get; }

    /// <summary>Whether the player shares it; the panel changes it.</summary>
    public bool Enabled { get; set; }

    /// <summary>An example of what would be sent, shown on request, or null.</summary>
    public string? Preview { get; init; }

    /// <summary>Whether it cannot be switched off because the plugin needs it to work.</summary>
    public bool Required { get; init; }
}

public sealed partial class ArFrame
{
    private readonly Dictionary<string, bool> pendingSaves = new(StringComparer.Ordinal);
    private readonly Dictionary<uint, bool> consentPreviews = [];

    /// <summary>
    /// For saving settings: true once, when something changed and the player has let go of every
    /// control, so a slider dragged across saves once at the end instead of on every frame. Pass
    /// whether anything changed this frame.
    /// </summary>
    /// <example><code>changed |= ar.Slider("Size", ref config.Size, 16, 64); if (ar.SaveWhenSettled("config", changed)) Save();</code></example>
    public bool SaveWhenSettled(string key, bool changedThisFrame)
    {
        ArgumentNullException.ThrowIfNull(key);
        ThrowIfClosed();
        var pending = changedThisFrame || (pendingSaves.TryGetValue(key, out var p) && p);
        if (pending && !ImGui.IsAnyItemActive())
        {
            pendingSaves[key] = false;
            return true;
        }

        pendingSaves[key] = pending;
        return false;
    }

    /// <summary>
    /// A moment said relatively, "5 min ago" or "in 3 h", in the muted text colour; the exact time
    /// on hover. <paramref name="label"/> goes before it.
    /// </summary>
    public void TimeAgo(DateTimeOffset moment, string? label = null)
    {
        ThrowIfClosed();
        Span<char> text = stackalloc char[64];
        var written = 0;
        if (label is not null)
        {
            var length = Math.Min(label.Length, 30);
            label.AsSpan(0, length).CopyTo(text);
            written = length;
            text[written++] = ' ';
        }

        written += FormatRelative(RelativeTime.Between(moment, DateTimeOffset.Now), text[written..]);
        var at = LineBox(SafeText.Size(text[..written]));
        SafeText.Draw(ImGui.GetWindowDrawList(), at, Style.TextMuted, text[..written]);
        if (ImGui.IsItemHovered())
        {
            ShowTooltip(moment.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// A button that can be blocked with a reason: with <paramref name="blockedReason"/> it is
    /// greyed, says why on hover and, with <paramref name="showReason"/>, in a line under it in the
    /// waiting colour.
    /// </summary>
    public bool Button(string label, string? blockedReason, ButtonKind kind = ButtonKind.Fill, bool showReason = false)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var clicked = ButtonCore(label, kind, blockedReason is null, 0f, out _, out _);
        if (blockedReason is not null)
        {
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            {
                ShowTooltip(blockedReason);
            }

            if (showReason)
            {
                using var font = Font(FontRole.Small);
                SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.Wait.Text), blockedReason);
            }
        }

        return clicked;
    }

    /// <summary>The player-facing sentence for a <see cref="GameBlock"/>, or null for none.</summary>
    public string? BlockText(GameBlock block) => block switch
    {
        GameBlock.None => null,
        GameBlock.NotLoggedIn => host.Texts.BlockNotLoggedIn,
        GameBlock.InCombat => host.Texts.BlockCombat,
        GameBlock.Cutscene => host.Texts.BlockCutscene,
        GameBlock.BetweenAreas => host.Texts.BlockTravel,
        GameBlock.Crafting => host.Texts.BlockCrafting,
        GameBlock.Gathering => host.Texts.BlockGathering,
        GameBlock.Fishing => host.Texts.BlockFishing,
        GameBlock.Occupied => host.Texts.BlockOccupied,
        GameBlock.KnockedOut => host.Texts.BlockKnockedOut,
        _ => host.Texts.BlockDuty,
    };

    /// <summary>
    /// Opens a tooltip in the theme for the previous element while it is hovered, in which any
    /// component may be drawn: headings, badges, rules. Close it with <see cref="EndRichTooltip"/>
    /// only when this returned true.
    /// </summary>
    public bool BeginRichTooltip(float maxWidth = 320f)
    {
        ThrowIfClosed();
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            return false;
        }

        BeginThemedTooltip(maxWidth);
        return true;
    }

    /// <summary>Closes a tooltip opened by <see cref="BeginRichTooltip"/>.</summary>
    public void EndRichTooltip()
    {
        ThrowIfClosed();
        EndThemedTooltip();
    }

    /// <summary>A menu entry with a game icon, for example a role or category; true when chosen.</summary>
    public bool MenuItem(string label, uint gameIcon, bool selected = false)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(6f);
        var width = MathF.Max(Px(180f), SafeText.Size(label).X + icon + Px(Style.SpaceUnit * 8f));
        var size = new Vector2(width, icon + Px(4f));
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(label, size);
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered || selected)
        {
            painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner), 0f, selected ? Style.AccentSoft : RowHover);
        }

        if (selected)
        {
            drawList.AddRect(min, min + size, Style.Accent.Fill, Px(Style.BadgeCorner), ImDrawFlags.None, Px(1f));
        }

        DrawGameIcon(drawList, gameIcon, min + new Vector2(Px(4f), Px(2f)), icon, null);
        SafeText.Draw(drawList, min + new Vector2(icon + Px(Style.SpaceUnit * 3f), (size.Y - lineHeight) * 0.5f), selected ? Style.AccentText : Style.Text, label);
        if (clicked)
        {
            ImGui.CloseCurrentPopup();
        }

        return clicked;
    }

    /// <summary>
    /// Several reorderable lists, each under its heading, for example jobs grouped by role; a
    /// group whose order differs from its default offers a reset.
    /// </summary>
    /// <returns>True on the frame any order changed.</returns>
    public bool GroupedReorder<T>(string id, IReadOnlyList<(string Title, IList<T> Items, IReadOnlyList<T> Default)> groups, Func<T, string> text)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var changed = false;
        ImGui.PushID(id);
        for (var g = 0; g < groups.Count; g++)
        {
            var (title, items, defaults) = groups[g];
            ImGui.PushID(g);
            var differs = items.Count != defaults.Count || items.Where((item, i) => !EqualityComparer<T>.Default.Equals(item, defaults[i])).Any();
            using (Font(FontRole.Small))
            {
                SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.HouseText), title);
            }

            if (differs)
            {
                ImGui.SameLine();
                if (Button(host.Texts.EditorReset, ButtonKind.Text))
                {
                    items.Clear();
                    foreach (var item in defaults)
                    {
                        items.Add(item);
                    }

                    changed = true;
                }
            }

            changed |= ReorderList("##list", items, text);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
            ImGui.PopID();
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A picture from a texture the plugin loaded, for example a downloaded image, fitted to the
    /// width and at most <paramref name="maxHeight"/> high, keeping its proportions. The texture must
    /// be valid in this frame: take the handle from a wrap the plugin owns, or request a shared
    /// texture's wrap in the same frame, never a handle kept from an earlier one.
    /// </summary>
    public void Picture(ImTextureID texture, Vector2 naturalSize, float maxHeight = 0f)
    {
        ThrowIfClosed();
        if (naturalSize.X <= 0f || naturalSize.Y <= 0f)
        {
            return;
        }

        var width = AvailableWidth();
        var scale = MathF.Min(1f, width / naturalSize.X);
        if (maxHeight > 0f)
        {
            scale = MathF.Min(scale, Px(maxHeight) / naturalSize.Y);
        }

        var size = naturalSize * scale;
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddImageRounded(texture, min, min + size, Vector2.Zero, Vector2.One, 0xFFFFFFFFu, Px(Style.CardCorner));
        drawList.AddRect(min, min + size, Style.CardLine, Px(Style.CardCorner), ImDrawFlags.None, Px(1f));
    }

    /// <summary>
    /// What an online plugin may share, each kind with a switch, what it is for, and on request an
    /// example of what is sent; required kinds are marked and cannot be switched off. A line on top
    /// counts what is shared. Each description stands behind a "?" after its name, as on settings rows.
    /// </summary>
    /// <returns>True on the frame a choice changed.</returns>
    public bool ConsentPanel(string id, IReadOnlyList<ConsentItem> items) => ConsentPanel(id, items, descriptionsAsHelp: true);

    /// <summary>
    /// <see cref="ConsentPanel(string, IReadOnlyList{ConsentItem})"/>, with the choice where the
    /// descriptions stand: behind a "?" after each name, or as a line under it.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="items">The kinds of data.</param>
    /// <param name="descriptionsAsHelp">True for the "?", false for a line under the name.</param>
    /// <returns>True on the frame a choice changed.</returns>
    public bool ConsentPanel(string id, IReadOnlyList<ConsentItem> items, bool descriptionsAsHelp)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();
        var shared = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Enabled || items[i].Required)
            {
                shared++;
            }
        }

        Span<char> text = stackalloc char[64];
        shared.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
        text[written++] = ' ';
        host.Texts.ChecklistOf.AsSpan().CopyTo(text[written..]);
        written += host.Texts.ChecklistOf.Length;
        text[written++] = ' ';
        items.Count.TryFormat(text[written..], out var w, provider: CultureInfo.InvariantCulture);
        written += w;
        text[written++] = ' ';
        var tail = host.Texts.ConsentShared.AsSpan(0, Math.Min(host.Texts.ConsentShared.Length, text.Length - written));
        tail.CopyTo(text[written..]);
        written += tail.Length;
        SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextSecondary), text[..written]);

        var changed = false;
        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            ImGui.PushID(i);
            using (descriptionsAsHelp ? SettingRow(item.Title, null, item.Description) : SettingRow(item.Title, item.Description))
            {
                if (item.Required)
                {
                    Badge(host.Texts.ConsentRequired, BadgeState.Neutral, compact: true);
                }
                else
                {
                    var enabled = item.Enabled;
                    if (Switch("##share", ref enabled))
                    {
                        item.Enabled = enabled;
                        changed = true;
                    }
                }

                if (item.Preview is not null)
                {
                    var key = ImGui.GetID("##preview");
                    var open = consentPreviews.TryGetValue(key, out var o) && o;
                    if (Button(open ? host.Texts.ConsentHidePreview : host.Texts.ConsentPreview, ButtonKind.Text))
                    {
                        consentPreviews[key] = !open;
                    }
                }
            }

            if (item.Preview is { } preview && consentPreviews.TryGetValue(ImGui.GetID("##preview"), out var shown) && shown)
            {
                using var font = Font(FontRole.Numeric);
                var min = ImGui.GetCursorScreenPos();
                var width = AvailableWidth();
                var size = WrappedSize(preview, width - Px(Style.SpaceUnit * 6f));
                var box = new Vector2(width, size.Y + Px(Style.SpaceUnit * 4f));
                painter.Surface(ImGui.GetWindowDrawList(), min, min + box, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, Style.Edge, Px(1f));
                DrawWrapped(ImGui.GetWindowDrawList(), min + new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit * 2f)), Style.TextSecondary, preview, width - Px(Style.SpaceUnit * 6f));
                ImGui.Dummy(box);
            }

            ImGui.PopID();
        }

        ImGui.PopID();
        return changed;
    }

    internal bool TableIcon(uint? iconId, FontAwesomeIcon? glyph, string? tooltip, uint? color)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return false;
        }

        var side = MathF.Min(cellMax.Y - cellMin.Y - Px(6f), Px(28f));
        var at = new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((cellMax.Y - cellMin.Y - side) * 0.5f));
        var after = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(at);
        ImGui.PushID(TableCellId());
        var clicked = Clickable("##cell-icon", new Vector2(side));
        TableNatural(side);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (glyph is { } icon)
        {
            DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), tableRowDimmed ? Style.TextFaint : hovered ? Style.Title : color ?? Style.TextMuted);
        }
        else
        {
            DrawGameIcon(drawList, iconId, at, side, null, tableRowDimmed ? 0x70FFFFFFu : 0xFFFFFFFFu);
            if (hovered)
            {
                drawList.AddRect(at, at + new Vector2(side), Style.HouseText, Px(2f), ImDrawFlags.None, Px(1.5f));
            }
        }

        if (hovered && tooltip is not null)
        {
            ShowTooltip(tooltip);
        }

        ImGui.SetCursorScreenPos(after);
        return clicked;
    }

    internal bool TableButton(string label)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return false;
        }

        var after = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();

        TableNatural(SafeText.Size(Label.Visible(label)).X + Px(Style.SpaceUnit * 4f));

        // A label wider than the cell is cut with "..." and shown in full on hover.
        Span<char> buffer = stackalloc char[MaxStackText];
        var room = cellMax.X - cellMin.X - (tableCellPad * 2f) - Px(Style.SpaceUnit * 4f);
        var cut = Ellipsize(Label.Visible(label), MathF.Max(Px(8f), room), buffer, out var shown);
        var size = new Vector2(SafeText.Size(shown).X + Px(Style.SpaceUnit * 4f), lineHeight + Px(Style.SpaceUnit * 1.5f));
        var at = new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((cellMax.Y - cellMin.Y - size.Y) * 0.5f));
        ImGui.PushClipRect(cellMin, cellMax, true);
        ImGui.SetCursorScreenPos(at);
        ImGui.PushID(TableCellId());
        var clicked = Clickable(label, size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (cut && hovered)
        {
            ShowTooltip(Label.Visible(label));
        }

        painter.Surface(drawList, at, at + size, Style.Shape, CornersFor(Style.ButtonCorner * 0.7f), hovered ? Style.AccentHover : Style.AccentSoft, Style.AccentLine, Px(1f));
        SafeText.Draw(drawList, at + new Vector2(Px(Style.SpaceUnit * 2f), (size.Y - lineHeight) * 0.5f), hovered ? Style.Accent.Text : Style.AccentText, shown);
        ImGui.PopClipRect();
        ImGui.SetCursorScreenPos(after);
        return clicked;
    }

    internal bool TableCheck(ref bool value, bool star)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return false;
        }

        var after = ImGui.GetCursorScreenPos();
        var side = ImGui.GetTextLineHeight();
        var at = new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((cellMax.Y - cellMin.Y - side) * 0.5f));
        ImGui.SetCursorScreenPos(at);
        ImGui.PushID(TableCellId());
        var clicked = Clickable("##cell-check", new Vector2(side));
        TableNatural(side);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        if (clicked)
        {
            value = !value;
        }

        var drawList = ImGui.GetWindowDrawList();
        if (star)
        {
            Star(drawList, at + new Vector2(side * 0.5f), side * 0.48f, value ? Style.House.Fill : Style.Field, value ? 0u : hovered ? Style.HouseText : Style.Edge);
        }
        else
        {
            if (value)
            {
                painter.Fill(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Accent.Fill);
                Glyphs.Check(drawList, at + new Vector2(side * 0.15f), side * 0.7f, Style.Accent.Text, Px(1.8f));
            }
            else
            {
                painter.Stroke(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), Px(0.5f), hovered ? Style.HouseText : Style.Edge, Px(1.5f));
            }
        }

        ImGui.SetCursorScreenPos(after);
        return clicked;
    }

    internal void TableProgress(float share, string? label)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var labelWidth = 0f;
        if (label is not null)
        {
            using var font = Font(FontRole.Numeric);
            labelWidth = SafeText.Size(label).X + Px(Style.SpaceUnit * 2f);
            SafeText.Draw(drawList, new Vector2(cellMax.X - tableCellPad - labelWidth + Px(Style.SpaceUnit * 2f), cellMin.Y + ((cellMax.Y - cellMin.Y - ImGui.GetTextLineHeight()) * 0.5f)), tableRowDimmed ? Style.TextFaint : Style.TextSecondary, label);
        }

        var barMin = new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((cellMax.Y - cellMin.Y) * 0.5f) - Px(2f));
        var barMax = new Vector2(cellMax.X - tableCellPad - labelWidth, barMin.Y + Px(4f));
        if (barMax.X <= barMin.X)
        {
            return;
        }

        drawList.AddRectFilled(barMin, barMax, Style.Field, Px(2f));
        drawList.AddRectFilled(barMin, new Vector2(barMin.X + ((barMax.X - barMin.X) * Math.Clamp(share, 0f, 1f)), barMax.Y), tableRowDimmed ? Style.Edge : Style.Accent.Fill, Px(2f));
    }

    internal TableCellScope TableContent()
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return default;
        }

        // Centred in the row by the height the content had last frame, like the text cells beside it.
        var after = ImGui.GetCursorScreenPos();
        ImGui.PushID(TableCellId());
        var key = ImGui.GetID("##content");
        var height = cellContentHeights.GetValueOrDefault(key, cellMax.Y - cellMin.Y - Px(4f));
        var top = cellMin.Y + MathF.Max(Px(2f), MathF.Round((cellMax.Y - cellMin.Y - height) * 0.5f));
        ImGui.SetCursorScreenPos(new Vector2(cellMin.X + tableCellPad, top));
        ImGui.PushItemWidth(cellMax.X - cellMin.X - (tableCellPad * 2f));

        // Kept inside the cell: clipped to it, and its right edge the cell's, so buttons in it wrap
        // onto another line of the cell (the row grows) rather than running past it.
        ImGui.PushClipRect(cellMin, cellMax, true);
        tableContentLeft = cellMin.X + tableCellPad;
        tableContentRight = cellMax.X - tableCellPad;
        tableContentWindow = WindowId();
        tableContentTop = top;
        cellNeed = 0f;
        cellMeasured = false;
        ImGui.BeginGroup();
        return new TableCellScope(this, after, key, Drawing.ScopeMark.Here());
    }

    // The height of each content cell last frame, to centre it in its row.
    private readonly Dictionary<uint, float> cellContentHeights = [];

    internal void EndTableContent(Vector2 after, uint key, Drawing.ScopeMark mark)
    {
        if (!mark.Return())
        {
            tableContentRight = -1f;
            return;
        }

        ImGui.EndGroup();
        cellContentHeights[key] = ImGui.GetItemRectSize().Y;
        tableRowContent = MathF.Max(tableRowContent, ImGui.GetItemRectSize().Y + Px(6f));
        tableContentRight = -1f;
        ImGui.PopClipRect();
        TableNatural(MathF.Max(ImGui.GetItemRectSize().X, cellNeed));
        ImGui.PopItemWidth();
        ImGui.PopID();
        ImGui.SetCursorScreenPos(after);
    }

    private int FormatRelative(RelativeTime time, Span<char> into)
    {
        var texts = host.Texts;
        if (time.Unit == RelativeUnit.Now)
        {
            var now = texts.AgoNow.AsSpan(0, Math.Min(texts.AgoNow.Length, into.Length));
            now.CopyTo(into);
            return now.Length;
        }

        var unit = time.Unit switch
        {
            RelativeUnit.Minutes => texts.UnitMinutes,
            RelativeUnit.Hours => texts.UnitHours,
            RelativeUnit.Days => texts.UnitDays,
            RelativeUnit.Months => texts.UnitMonths,
            _ => texts.UnitYears,
        };
        var (prefix, suffix) = time.Future ? (texts.InPrefix, texts.InSuffix) : (texts.AgoPrefix, texts.AgoSuffix);
        var written = 0;
        void Add(ReadOnlySpan<char> part, Span<char> target)
        {
            var length = Math.Min(part.Length, target.Length - written);
            part[..length].CopyTo(target[written..]);
            written += length;
        }

        Add(prefix, into);
        time.Value.TryFormat(into[written..], out var w, provider: CultureInfo.InvariantCulture);
        written += w;
        Add(" ", into);
        Add(unit, into);
        Add(suffix, into);
        return written;
    }
}
