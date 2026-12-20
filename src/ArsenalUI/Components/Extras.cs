using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Editing;
using ArsenalUI.Core.Motion;
using ArsenalUI.Core.Search;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A member of <see cref="ArFrame.PartyList"/>.</summary>
/// <param name="Name">The name.</param>
/// <param name="JobId">The ClassJob id, for the icon.</param>
/// <param name="Health">The health share, 0 to 1.</param>
/// <param name="Level">The level; 0 shows none.</param>
public sealed record PartyMember(string Name, uint JobId, float Health, int Level = 0);

/// <summary>A marker on <see cref="ArFrame.MapView"/>.</summary>
/// <param name="Position">Where on the map, 0 to 1 across and down.</param>
/// <param name="Label">The name, shown on hover.</param>
/// <param name="GameIcon">A game icon such as a map symbol, or null for a pin.</param>
public sealed record MapMarker(Vector2 Position, string Label, uint? GameIcon = null);

/// <summary>A button of <see cref="ArFrame.IconToolbar"/>.</summary>
/// <param name="Icon">The icon.</param>
/// <param name="Tooltip">What it does, shown on hover.</param>
public sealed record ToolbarItem(FontAwesomeIcon Icon, string Tooltip);

/// <summary>A picture for <see cref="ArFrame.ImageGallery"/>: a game icon, a game texture path or a file.</summary>
/// <param name="Caption">The caption.</param>
public sealed record GalleryImage(string Caption)
{
    /// <summary>A game icon id.</summary>
    public uint? GameIcon { get; init; }

    /// <summary>A path inside the game's files, for example a map texture.</summary>
    public string? GamePath { get; init; }

    /// <summary>A file on disk, for example a screenshot.</summary>
    public string? FilePath { get; init; }

    /// <summary>
    /// A texture the plugin loaded itself, for example a downloaded image; used before the other
    /// sources. It must stay valid while the gallery shows it: a texture the plugin owns, not a handle
    /// kept from a shared texture, which Dalamud frees after a few seconds without a request.
    /// </summary>
    public ImTextureID? Texture { get; init; }
}

public sealed partial class ArFrame
{
    private const uint GilIcon = 65002;

    private readonly Dictionary<uint, double> copiedAt = [];
    private readonly Dictionary<uint, (double From, double To, double Start)> counters = [];
    private readonly Dictionary<uint, (float Zoom, Vector2 Offset)> maps = [];
    private readonly Dictionary<uint, int> galleryOpen = [];

    /// <summary>
    /// A market price line: the world, the normal and the high-quality price in gil and the change
    /// since the last look, in the danger colour when it rose, in the accent when it fell. The data
    /// comes from the plugin, for example from Universalis.
    /// </summary>
    public void MarketPrice(string world, long normal, long? highQuality = null, float trendPercent = 0f)
    {
        ArgumentNullException.ThrowIfNull(world);
        ThrowIfClosed();
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, height));
        var drawList = ImGui.GetWindowDrawList();
        var y = min.Y + ((height - lineHeight) * 0.5f);
        SafeText.Draw(drawList, new Vector2(min.X, y), Style.TextSecondary, world);
        Span<char> text = stackalloc char[24];
        var x = min.X + width;

        if (trendPercent != 0f)
        {
            var up = trendPercent > 0f;
            var ink = up ? Style.Danger.Text : Style.AccentText;
            var written = 0;
            text[written++] = up ? '+' : '-';
            MathF.Abs(trendPercent).TryFormat(text[written..], out var w, "0.#", CultureInfo.CurrentCulture);
            written += w;
            text[written++] = '%';
            using (Font(FontRole.Small))
            {
                var size = SafeText.Size(text[..written]);
                x -= size.X;
                SafeText.Draw(drawList, new Vector2(x, y + Px(1f)), ink, text[..written]);
            }

            var tri = lineHeight * 0.25f;
            var c = new Vector2(x - Px(4f) - tri, y + (lineHeight * 0.5f));
            if (up)
            {
                drawList.AddTriangleFilled(c + new Vector2(-tri, tri * 0.6f), c + new Vector2(tri, tri * 0.6f), c + new Vector2(0f, -tri * 0.8f), ink);
            }
            else
            {
                drawList.AddTriangleFilled(c + new Vector2(-tri, -tri * 0.6f), c + new Vector2(0f, tri * 0.8f), c + new Vector2(tri, -tri * 0.6f), ink);
            }

            x = c.X - tri - Px(Style.SpaceUnit * 3f);
        }

        using var font = Font(FontRole.Numeric);
        if (highQuality is { } hqPrice)
        {
            x = Price(drawList, hqPrice, true, x, y, lineHeight, text);
        }

        Price(drawList, normal, false, x, y, lineHeight, text);
        drawList.AddLine(new Vector2(min.X, min.Y + height), new Vector2(min.X + width, min.Y + height), Style.Rule, Px(Style.LineWidth));
    }

    /// <summary>
    /// A small party list: job icon, name, level and a health bar that turns from the ok colour to
    /// waiting to danger as it empties.
    /// </summary>
    public void PartyList(IReadOnlyList<PartyMember> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(6f);
        var rowHeight = icon + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, members.Count * rowHeight));
        var drawList = ImGui.GetWindowDrawList();
        Span<char> text = stackalloc char[8];
        for (var i = 0; i < members.Count; i++)
        {
            var member = members[i];
            var top = min.Y + (i * rowHeight);
            DrawGameIcon(drawList, 62100 + member.JobId, new Vector2(min.X, top + Px(Style.SpaceUnit)), icon, null);
            var textX = min.X + icon + Px(Style.SpaceUnit * 3f);
            var health = Math.Clamp(member.Health, 0f, 1f);
            SafeText.Draw(drawList, new Vector2(textX, top + Px(2f)), health <= 0f ? Style.TextFaint : Style.Text, member.Name);
            if (member.Level > 0)
            {
                using var font = Font(FontRole.Small);
                member.Level.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                var size = SafeText.Size(text[..written]);
                SafeText.Draw(drawList, new Vector2(min.X + width - size.X, top + Px(3f)), Style.TextMuted, text[..written]);
            }

            var barMin = new Vector2(textX, top + lineHeight + Px(4f));
            var barMax = new Vector2(min.X + width, barMin.Y + Px(4f));
            drawList.AddRectFilled(barMin, barMax, Style.Field, Px(2f));
            var ink = health > 0.5f ? Style.Ok.Fill : health > 0.25f ? Style.Wait.Fill : Style.Danger.Fill;
            if (health > 0f)
            {
                drawList.AddRectFilled(barMin, new Vector2(barMin.X + ((barMax.X - barMin.X) * health), barMax.Y), PackedColor.Lerp(ink, Style.Title, 0.15f), Px(2f));
            }
        }
    }

    /// <summary>
    /// A map: a texture from the game's files with markers on it, dragged to pan and scrolled to
    /// zoom, double-clicked to reset. A grid stands in while there is no texture.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="gamePath">The map texture inside the game's files, or null.</param>
    /// <param name="markers">The markers.</param>
    /// <param name="height">The height, unscaled.</param>
    /// <returns>The marker clicked this frame, or null.</returns>
    public MapMarker? MapView(string id, string? gamePath, IReadOnlyList<MapMarker> markers, float height = 280f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(markers);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var (zoom, offset) = maps.TryGetValue(key, out var state) ? state : (1f, Vector2.Zero);
        var size = new Vector2(AvailableWidth(), Px(height));
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var io = ImGui.GetIO();
        var baseSide = MathF.Max(size.X, size.Y);
        var center = min + (size * 0.5f);
        if (hovered && io.MouseWheel != 0f)
        {
            // Zoom about the pointer, so the spot under it stays put.
            var origin = center - new Vector2(baseSide * zoom * 0.5f) + offset;
            var before = (io.MousePos - origin) / (baseSide * zoom);
            zoom = Math.Clamp(zoom * (io.MouseWheel > 0f ? 1.2f : 1f / 1.2f), 1f, 8f);
            var after = io.MousePos - (before * baseSide * zoom);
            offset = after - (center - new Vector2(baseSide * zoom * 0.5f));
        }

        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 2f))
        {
            offset += io.MouseDelta;
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        }

        if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
        {
            zoom = 1f;
            offset = Vector2.Zero;
        }

        // Keep the map covering the view.
        var side = baseSide * zoom;
        var slack = new Vector2(MathF.Max(0f, (side - size.X) * 0.5f), MathF.Max(0f, (side - size.Y) * 0.5f));
        offset = Vector2.Clamp(offset, -slack, slack);
        maps[key] = (zoom, offset);
        var mapMin = center - new Vector2(side * 0.5f) + offset;

        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRect(min, min + size, true);
        drawList.AddRectFilled(min, min + size, Style.Field);
        if (gamePath is not null && TryGamePath(gamePath, out var handle))
        {
            drawList.AddImage(handle, mapMin, mapMin + new Vector2(side));
        }
        else
        {
            var step = side / 8f;
            for (var i = 0; i <= 8; i++)
            {
                drawList.AddLine(mapMin + new Vector2(i * step, 0f), mapMin + new Vector2(i * step, side), Style.Rule, Px(1f));
                drawList.AddLine(mapMin + new Vector2(0f, i * step), mapMin + new Vector2(side, i * step), Style.Rule, Px(1f));
            }
        }

        MapMarker? clicked = null;
        var pin = Px(22f);
        foreach (var marker in markers)
        {
            var at = mapMin + (marker.Position * side);
            var over = hovered && Vector2.Distance(io.MousePos, at) < pin * 0.6f;
            if (marker.GameIcon is { } icon)
            {
                DrawGameIcon(drawList, icon, at - new Vector2(pin * 0.5f), pin, null);
            }
            else
            {
                var head = at - new Vector2(0f, pin * 0.5f);
                drawList.AddTriangleFilled(head + new Vector2(-pin * 0.24f, pin * 0.12f), head + new Vector2(pin * 0.24f, pin * 0.12f), at, Style.House.Fill);
                drawList.AddCircleFilled(head, pin * 0.28f, Style.House.Fill, 16);
                drawList.AddCircleFilled(head, pin * 0.11f, Style.Window, 12);
            }

            if (over)
            {
                drawList.AddCircle(at, pin * 0.6f, Style.Title, 24, Px(1.5f));
                ShowTooltip(marker.Label);
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    clicked = marker;
                }
            }
        }

        drawList.PopClipRect();
        drawList.AddRect(min, min + size, Style.Edge, 0f, ImDrawFlags.None, Px(1f));
        return clicked;
    }

    /// <summary>
    /// A text to copy, for example a command or an export: the text in a field and a copy button
    /// that says "Copied" for two seconds.
    /// </summary>
    /// <returns>True on the frame it was copied.</returns>
    public bool CopyField(string id, string text)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var justCopied = copiedAt.TryGetValue(key, out var at) && Now - at < 2.0;
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = Px(Style.FieldHeight);
        var label = justCopied ? host.Texts.Copied : host.Texts.Copy;
        var buttonWidth = MathF.Max(SafeText.Size(host.Texts.Copied).X, SafeText.Size(host.Texts.Copy).X) + lineHeight + Px(Style.SpaceUnit * 6f);
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, Style.Edge, Px(1f));
        drawList.PushClipRect(min, min + new Vector2(width - buttonWidth - Px(4f), height), true);
        using (Font(FontRole.Numeric))
        {
            SafeText.Draw(drawList, min + new Vector2(Px(Style.SpaceUnit * 3f), (height - ImGui.GetTextLineHeight()) * 0.5f), Style.Text, text);
        }

        drawList.PopClipRect();
        var buttonMin = min + new Vector2(width - buttonWidth, 0f);
        ImGui.SetCursorScreenPos(buttonMin);
        var copied = Clickable(id, new Vector2(buttonWidth, height));
        var hovered = ImGui.IsItemHovered();
        var inset = new Vector2(Px(2f));
        painter.Fill(drawList, buttonMin + inset, buttonMin + new Vector2(buttonWidth, height) - inset, Style.Shape, CornersFor(Style.FieldCorner), 0f, justCopied ? Style.Ok.Fill : hovered ? Style.AccentHover : Style.Accent.Fill);
        var ink = justCopied ? Style.Ok.Text : Style.Accent.Text;
        DrawIcon(drawList, justCopied ? FontAwesomeIcon.Check : FontAwesomeIcon.Copy, buttonMin + new Vector2(Px(Style.SpaceUnit * 3f) + (lineHeight * 0.5f), height * 0.5f), ink);
        SafeText.Draw(drawList, buttonMin + new Vector2(Px(Style.SpaceUnit * 4f) + lineHeight, (height - lineHeight) * 0.5f), ink, label);
        if (copied)
        {
            ImGui.SetClipboardText(text);
            copiedAt[key] = Now;
        }

        return copied;
    }

    /// <summary>
    /// A line with the letters a search matched set in the accent colour, for search results.
    /// Plain when it does not match.
    /// </summary>
    public void HighlightedText(string text, string query)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(query);
        ThrowIfClosed();
        var size = SafeText.Size(text);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        Span<bool> marks = stackalloc bool[256];
        if (text.Length == 0 || text.Length > marks.Length || query.Length == 0 || !FuzzyMatch.Positions(query, text, marks))
        {
            SafeText.Draw(drawList, min, Style.Text, text);
            return;
        }

        var x = min.X;
        var runStart = 0;
        for (var i = 1; i <= text.Length; i++)
        {
            if (i < text.Length && marks[i] == marks[runStart])
            {
                continue;
            }

            var run = text.AsSpan(runStart, i - runStart);
            var runWidth = SafeText.Size(run).X;
            if (marks[runStart])
            {
                drawList.AddRectFilled(new Vector2(x, min.Y), new Vector2(x + runWidth, min.Y + size.Y), Style.AccentSoft, Px(2f));
                SafeText.Draw(drawList, new Vector2(x, min.Y), Style.AccentText, run);
                SafeText.Draw(drawList, new Vector2(x + MathF.Max(1f, Px(0.6f)), min.Y), Style.AccentText, run);
            }
            else
            {
                SafeText.Draw(drawList, new Vector2(x, min.Y), Style.Text, run);
            }

            x += runWidth;
            runStart = i;
        }
    }

    /// <summary>
    /// One bar made of several shares, for example caught, available and locked, with a legend of
    /// counts below; a share under the pointer shows its name.
    /// </summary>
    public void StackedBar(string id, ReadOnlySpan<float> values, IReadOnlyList<string> labels, float height = 14f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(labels);
        ThrowIfClosed();
        var total = 0f;
        foreach (var v in values)
        {
            total += MathF.Max(0f, v);
        }

        var width = AvailableWidth();
        var barHeight = Px(height);
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2(width, barHeight));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Fill(drawList, min, min + new Vector2(width, barHeight), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Field);
        var x = min.X;
        var mouse = ImGui.GetIO().MousePos;
        for (var i = 0; i < values.Length && total > 0f; i++)
        {
            var w = width * MathF.Max(0f, values[i]) / total;
            if (w <= 0f)
            {
                continue;
            }

            drawList.AddRectFilled(new Vector2(x, min.Y), new Vector2(x + w, min.Y + barHeight), SliceColor(i));
            if (x > min.X)
            {
                drawList.AddLine(new Vector2(x, min.Y), new Vector2(x, min.Y + barHeight), Style.Window, Px(1.5f));
            }

            if (hovered && mouse.X >= x && mouse.X < x + w && i < labels.Count)
            {
                ShowTooltip(labels[i]);
            }

            x += w;
        }

        // The legend: a square, the label and the count, on one line.
        ImGui.Dummy(new Vector2(0f, Px(2f)));
        Span<char> text = stackalloc char[16];
        using var font = Font(FontRole.Small);
        var lineHeight = ImGui.GetTextLineHeight();
        for (var i = 0; i < Math.Min(values.Length, labels.Count); i++)
        {
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.Gap));
            }

            values[i].TryFormat(text, out var written, "N0", CultureInfo.CurrentCulture);
            var labelWidth = SafeText.Size(labels[i]).X;
            var numberWidth = SafeText.Size(text[..written]).X;
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(lineHeight + labelWidth + Px(4f) + numberWidth, lineHeight));
            var mark = lineHeight * 0.6f;
            drawList.AddRectFilled(at + new Vector2(0f, (lineHeight - mark) * 0.5f), at + new Vector2(mark, (lineHeight + mark) * 0.5f), SliceColor(i), Px(1f));
            SafeText.Draw(drawList, at + new Vector2(lineHeight, 0f), Style.TextSecondary, labels[i]);
            SafeText.Draw(drawList, at + new Vector2(lineHeight + labelWidth + Px(4f), 0f), Style.Title, text[..written]);
        }
    }

    /// <summary>
    /// A number that counts to its new value when it changes, over half a second, in the house
    /// colour while it counts; at once under reduced motion.
    /// </summary>
    public void CountUp(string id, double value, string format = "N0", FontRole role = FontRole.Display)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(format);
        ThrowIfClosed();
        const float Seconds = 0.6f;
        var key = ImGui.GetID(id);
        if (!counters.TryGetValue(key, out var state))
        {
            state = (value, value, Now);
        }
        else if (state.To != value)
        {
            var current = state.From + ((state.To - state.From) * Easing.Progress(Now, state.Start, Seconds));
            state = (current, value, Now);
        }

        counters[key] = state;
        var counting = !ReducedMotion && Now - state.Start < Seconds;
        var shown = counting ? state.From + ((state.To - state.From) * Easing.Progress(Now, state.Start, Seconds)) : value;
        Span<char> text = stackalloc char[32];
        if (shown.TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
        {
            using var font = Font(role);
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(counting ? Style.HouseText : Style.Title), text[..written]);
        }
    }

    /// <summary>A row of icon buttons of which one is chosen, for views or tools; the name on hover.</summary>
    /// <returns>True on the frame the choice changed.</returns>
    public bool IconToolbar(string id, IReadOnlyList<ToolbarItem> items, ref int selected)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();
        var changed = false;
        var side = Px(Style.ButtonHeight);
        var min = ImGui.GetCursorScreenPos();
        var total = new Vector2((items.Count * side) + Px(4f), side + Px(4f));
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + total, Style.Shape, CornersFor(Style.ButtonCorner), Style.Field, Style.Edge, Px(1f));
        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            var at = min + new Vector2(Px(2f) + (i * side), Px(2f));
            ImGui.SetCursorScreenPos(at);
            ImGui.PushID(i);
            if (Clickable("##tool", new Vector2(side)))
            {
                changed |= selected != i;
                selected = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            if (i == selected)
            {
                painter.Fill(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.ButtonCorner * 0.8f), 0f, Style.Accent.Fill);
            }
            else if (hovered)
            {
                painter.Fill(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.ButtonCorner * 0.8f), 0f, Style.Card);
            }

            DrawIcon(drawList, items[i].Icon, at + new Vector2(side * 0.5f), i == selected ? Style.Accent.Text : hovered ? Style.Text : Style.TextMuted);
            if (hovered)
            {
                ShowTooltip(items[i].Tooltip);
            }
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(total);
        return changed;
    }

    /// <summary>
    /// Pictures as thumbnails; a click opens one large with its caption and previous and next (also
    /// the arrow keys); a click outside or Escape closes it.
    /// </summary>
    public void ImageGallery(string id, IReadOnlyList<GalleryImage> images, float thumbnail = 96f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(images);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var side = Px(thumbnail);
        var gap = Px(Style.SpaceUnit * 2f);
        var perRow = Math.Max(1, (int)((AvailableWidth() + gap) / (side + gap)));
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushID(id);
        for (var i = 0; i < images.Count; i++)
        {
            if (i % perRow != 0)
            {
                ImGui.SameLine(0f, gap);
            }

            var at = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (Clickable("##thumb", new Vector2(side)))
            {
                galleryOpen[key] = i;
                ImGui.OpenPopup("##viewer");
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            DrawPicture(drawList, images[i], at, new Vector2(side));
            painter.Stroke(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.BadgeCorner), Px(0.5f), hovered ? Style.HouseText : Style.Edge, Px(hovered ? 2f : 1f));
            if (hovered)
            {
                ShowTooltip(images[i].Caption);
            }
        }

        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        if (ImGui.BeginPopup("##viewer", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings))
        {
            ScaleText();
            if (galleryOpen.TryGetValue(key, out var index) && index < images.Count)
            {
                var big = MathF.Min(Px(520f), MathF.Min(viewport.Size.X, viewport.Size.Y) * 0.7f);
                var at = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(big));
                DrawPicture(ImGui.GetWindowDrawList(), images[index], at, new Vector2(big));
                var step = 0;
                if (images.Count > 1 && ArrowButton("##previous", FontAwesomeIcon.ChevronLeft))
                {
                    step = -1;
                }

                ImGui.SameLine();
                SafeText.Unformatted(images[index].Caption);
                if (images.Count > 1)
                {
                    ImGui.SameLine(big - ImGui.GetFrameHeight() + ImGui.GetStyle().WindowPadding.X);
                    if (ArrowButton("##next", FontAwesomeIcon.ChevronRight))
                    {
                        step = 1;
                    }
                }

                if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, false))
                {
                    step = -1;
                }
                else if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, false))
                {
                    step = 1;
                }

                if (step != 0)
                {
                    galleryOpen[key] = (index + images.Count + step) % images.Count;
                }
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleColor();
        ImGui.PopID();
    }

    /// <summary>
    /// Undo and redo buttons over an <see cref="UndoHistory{T}"/>, with Ctrl+Z and Ctrl+Y while
    /// the window has focus, and the history to jump back to any step.
    /// </summary>
    /// <returns>True on the frame the state changed; then <paramref name="apply"/> has run.</returns>
    public bool UndoBar<T>(string id, UndoHistory<T> history, Action<T> apply)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(apply);
        ThrowIfClosed();
        var changed = false;
        var io = ImGui.GetIO();
        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !io.WantTextInput;
        ImGui.PushID(id);
        var undo = ToolIcon("##undo", FontAwesomeIcon.Undo, host.Texts.Undo, history.CanUndo)
            || (focused && history.CanUndo && io.KeyCtrl && !io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Z));
        if (undo)
        {
            apply(history.Undo());
            changed = true;
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        var redo = ToolIcon("##redo", FontAwesomeIcon.Redo, host.Texts.Redo, history.CanRedo)
            || (focused && history.CanRedo && io.KeyCtrl && (ImGui.IsKeyPressed(ImGuiKey.Y) || (io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Z))));
        if (redo)
        {
            apply(history.Redo());
            changed = true;
        }

        ImGui.SameLine(0f, Px(Style.SpaceUnit));
        if (ToolIcon("##history", FontAwesomeIcon.History, host.Texts.History, history.Entries.Count > 1))
        {
            ImGui.OpenPopup("##entries");
        }

        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        if (ImGui.BeginPopup("##entries"))
        {
            ScaleText();
            for (var i = history.Entries.Count - 1; i >= 0; i--)
            {
                ImGui.PushID(i);
                if (ImGui.Selectable(history.Entries[i].Label, i == history.Position))
                {
                    apply(history.JumpTo(i));
                    changed = true;
                }

                ImGui.PopID();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleColor();
        ImGui.PopID();
        return changed;
    }

    /// <summary>A star rating: the stars under the pointer light up, a click sets it, a click on the current value clears it.</summary>
    /// <returns>True on the frame it changed.</returns>
    public bool StarRating(string id, ref int rating, int max = 5, float size = 20f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2(side * max, side));
        var hovered = ImGui.IsItemHovered();
        var hoverValue = hovered ? Math.Clamp((int)((ImGui.GetIO().MousePos.X - min.X) / side) + 1, 1, max) : 0;
        var changed = false;
        if (ImGui.IsItemClicked() && hoverValue > 0)
        {
            rating = hoverValue == rating ? 0 : hoverValue;
            changed = true;
        }

        var drawList = ImGui.GetWindowDrawList();
        var shown = hoverValue > 0 ? hoverValue : rating;
        for (var i = 0; i < max; i++)
        {
            var center = min + new Vector2((i + 0.5f) * side, side * 0.5f);
            var lit = i < shown;
            Star(drawList, center, side * 0.45f, lit ? (hoverValue > 0 ? Style.HouseText : Style.House.Fill) : Style.Field, lit ? 0u : Style.Edge);
        }

        return changed;
    }

    private static void Star(ImDrawListPtr drawList, Vector2 center, float radius, uint fill, uint outline, float thickness = 1f)
    {
        Span<Vector2> points = stackalloc Vector2[10];
        for (var i = 0; i < 10; i++)
        {
            var angle = (-MathF.PI / 2f) + (i * MathF.PI / 5f);
            var r = i % 2 == 0 ? radius : radius * 0.45f;
            points[i] = center + new Vector2(MathF.Cos(angle) * r, MathF.Sin(angle) * r);
        }

        // A star is not convex: filled as five tips around its inner pentagon.
        if (fill != 0u)
        {
            for (var i = 0; i < 10; i += 2)
            {
                drawList.AddTriangleFilled(points[i], points[(i + 1) % 10], points[(i + 9) % 10], fill);
            }

            drawList.AddTriangleFilled(points[1], points[3], points[5], fill);
            drawList.AddTriangleFilled(points[1], points[5], points[7], fill);
            drawList.AddTriangleFilled(points[1], points[7], points[9], fill);
        }

        if (outline != 0u)
        {
            for (var i = 0; i < 10; i++)
            {
                drawList.AddLine(points[i], points[(i + 1) % 10], outline, thickness);
            }
        }
    }

    private float Price(ImDrawListPtr drawList, long value, bool hq, float x, float y, float lineHeight, Span<char> text)
    {
        value.TryFormat(text, out var written, "N0", CultureInfo.CurrentCulture);
        var size = SafeText.Size(text[..written]);
        x -= size.X;
        SafeText.Draw(drawList, new Vector2(x, y), hq ? Style.HouseText : Style.Title, text[..written]);
        x -= lineHeight + Px(2f);
        if (hq)
        {
            var d = lineHeight * 0.7f;
            var at = new Vector2(x + ((lineHeight - d) * 0.5f), y + ((lineHeight - d) * 0.5f));
            Glyphs.Diamond(drawList, at, d, Style.House.Fill, filled: false, Px(1.2f));
            Glyphs.Diamond(drawList, at + new Vector2(d * 0.25f), d * 0.5f, Style.House.Fill, filled: true, 1f);
        }
        else
        {
            DrawGameIcon(drawList, GilIcon, new Vector2(x, y), lineHeight, null);
        }

        return x - Px(Style.SpaceUnit * 4f);
    }

    /// <summary>A small square icon button with a tooltip; dimmed and inert when not enabled.</summary>
    private bool ToolIcon(string id, FontAwesomeIcon icon, string tooltip, bool enabled)
    {
        var side = ImGui.GetFrameHeight();
        var at = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(side)) && enabled;
        var hovered = ImGui.IsItemHovered() && enabled;
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.ButtonCorner), hovered ? Style.Card : Style.Field, Style.Edge, Px(1f));
        DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), !enabled ? Style.TextFaint : hovered ? Style.Text : Style.TextSecondary);
        if (ImGui.IsItemHovered())
        {
            ShowTooltip(tooltip);
        }

        return clicked;
    }

    private bool ArrowButton(string id, FontAwesomeIcon icon)
    {
        var side = ImGui.GetFrameHeight();
        var at = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(side));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, at, at + new Vector2(side), Style.Shape, CornersFor(Style.ButtonCorner), 0f, Style.Card);
        }

        DrawIcon(drawList, icon, at + new Vector2(side * 0.5f), hovered ? Style.Text : Style.TextMuted);
        return clicked;
    }

    private void DrawPicture(ImDrawListPtr drawList, GalleryImage image, Vector2 min, Vector2 size)
    {
        ImTextureID handle = image.Texture ?? default;
        var found = image.Texture is not null || (image.GameIcon is { } icon && TryGameIcon(icon, true, out handle))
            || (image.GamePath is { } path && TryGamePath(path, out handle))
            || (image.FilePath is { } file && TryFile(file, out handle));
        if (found)
        {
            drawList.AddImage(handle, min, min + size);
            return;
        }

        painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Field);
        DrawIcon(drawList, FontAwesomeIcon.Image, min + (size * 0.5f), Style.TextFaint);
    }
}
