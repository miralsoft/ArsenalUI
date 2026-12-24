using System.Numerics;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>A column of an ArsenalUI table.</summary>
/// <param name="Header">The header text.</param>
/// <param name="Weight">The column's share of the width, relative to the other columns.</param>
public sealed record TableColumn(string Header, float Weight = 1f)
{
    /// <summary>Whether a click on the header sorts by this column.</summary>
    public bool Sortable { get; init; } = true;

    /// <summary>Right-aligns header and cells, for figures.</summary>
    public bool AlignRight { get; init; }

    /// <summary>
    /// Whether the column is as wide as its widest cell or its header, measured as drawn; the room
    /// left goes to the columns sized by weight, or stays free at the end when there are none.
    /// </summary>
    public bool Fit { get; init; }

    /// <summary>A fixed width in unscaled pixels, or 0 to size the column by <see cref="Fit"/> or its weight.</summary>
    public float Width { get; init; }

    /// <summary>Whether the column shares the room by its weight, neither fitted nor fixed.</summary>
    internal bool Stretches => Width <= 0f && !Fit;
}

/// <summary>
/// The open table, returned by <see cref="ArFrame.Table"/>. Add rows with <see cref="Row(bool, float?)"/> and
/// fill each with one cell call per column; dispose it to close the table.
/// </summary>
public readonly struct TableScope : IDisposable
{
    private readonly ArFrame? frame;

    internal TableScope(ArFrame frame, bool sortChanged)
    {
        this.frame = frame;
        SortChanged = sortChanged;
    }

    /// <summary>True on the frame the player clicked a header; sort the data again.</summary>
    public bool SortChanged { get; }

    /// <summary>
    /// Sets the height of the rows that follow, in unscaled pixels, for example two lines for
    /// <see cref="CellWrapped"/>; 0 returns to the theme's row height.
    /// </summary>
    public void RowHeight(float height) => frame?.TableRowHeightSet(height);

    /// <summary>
    /// Starts a row. Returns true on the frame the row is clicked, so the caller can select it.
    /// A selected row has a fill and a bar on its left edge, so selection is not told by colour alone.
    /// </summary>
    /// <param name="selected">Whether the row is the selected one.</param>
    /// <param name="progress">A share from 0 to 1 drawn as a thin bar along the row's bottom edge, or null.</param>
    public bool Row(bool selected = false, float? progress = null) => frame?.TableRow(selected, progress, false, false) ?? false;

    /// <summary>
    /// Starts a row that may be greyed out, for an entry that does not apply now but stays in the
    /// list, or pinned, marked in the house colour, for one kept at the top whatever the sort (put
    /// it first with <c>Pinning.Sort</c>). Returns true on the frame it was clicked.
    /// </summary>
    public bool Row(bool selected, float? progress, bool dimmed, bool pinned = false) => frame?.TableRow(selected, progress, dimmed, pinned) ?? false;

    /// <summary>
    /// The next cell: text, in the body colour or the one given. Text longer than the column ends in
    /// "..." and shows in full as a tooltip on hover; <see cref="CellWrapped"/> wraps it instead.
    /// </summary>
    public void Cell(string text, uint? color = null) => frame?.TableCell(text, color, full: text);

    /// <summary>
    /// The next cell: text wrapped onto as many lines as the row's height holds, for a long name
    /// that should be read in place. What does not fit ends in "..." and shows as a tooltip.
    /// Make the rows taller with <see cref="RowHeight"/> for a second line.
    /// </summary>
    public void CellWrapped(string text, uint? color = null) => frame?.TableWrapped(text, color);

    /// <summary>The next cell: a whole number, formatted without allocating.</summary>
    public void Cell(int value)
    {
        Span<char> digits = stackalloc char[12];
        if (frame is not null && value.TryFormat(digits, out var written, provider: frame.InterfaceCulture()))
        {
            frame.TableCell(digits[..written], null, numeric: true);
        }
    }

    /// <summary>A game icon, or a placeholder, centred in the cell; returns true when it was clicked.</summary>
    public bool CellIcon(uint? iconId, string? tooltip = null) => frame?.TableIcon(iconId, null, tooltip, null) ?? false;

    /// <summary>A FontAwesome icon centred in the cell, in <paramref name="color"/> or the muted text colour; returns true when it was clicked.</summary>
    public bool CellIcon(Dalamud.Interface.FontAwesomeIcon icon, string? tooltip = null, uint? color = null) => frame?.TableIcon(null, icon, tooltip, color) ?? false;

    /// <summary>A small button in the cell; returns true when it was clicked. Clicking it does not click the row.</summary>
    public bool CellButton(string label) => frame?.TableButton(label) ?? false;

    /// <summary>A check box in the cell; returns true when it changed.</summary>
    public bool CellCheckbox(ref bool value) => frame is not null && frame.TableCheck(ref value, false);

    /// <summary>A favourite star in the cell; returns true when it changed.</summary>
    public bool CellStar(ref bool value) => frame is not null && frame.TableCheck(ref value, true);

    /// <summary>A thin bar in the cell with an optional figure beside it.</summary>
    public void CellProgress(float share, string? label = null) => frame?.TableProgress(share, label);

    /// <summary>
    /// The next cell as a place for any component, for example a compass needle: the cursor and
    /// the item width are set to the cell until the scope ends. Keep it to the row's height.
    /// </summary>
    public TableCellScope CellContent() => frame?.TableContent() ?? default;

    public void CellMuted(string text) => frame?.TableCell(text, frame.Style.TextMuted, full: text);

    /// <summary>The next cell: a compact state marker.</summary>
    public void CellBadge(string text, BadgeState state) => frame?.TableBadge(text, state);

    /// <inheritdoc />
    public void Dispose() => frame?.EndTable();
}

public sealed partial class ArFrame
{
    private const int MaxColumns = 16;

    private readonly float[] columnLeft = new float[MaxColumns + 1];
    private IReadOnlyList<TableColumn>? tableColumns;
    private int tableCell;
    private int tableRows;
    private Vector2 tableRowMin;
    private bool tableRowDimmed;
    private float tableRowHeight;

    // The height of the row drawn now, the tallest content of it so far, and by table and row the
    // height each row's content needed last frame.
    private float tableRowNow;
    private float tableRowContent;
    private readonly Dictionary<uint, float> tableRowGrown = [];
    private float tableCellPad;
    private bool tableInChild;
    private Drawing.ScopeMark tableMark;
    private float[]? tableWeights;

    // The table drawn now, the widest cell of each of its columns so far, and by table the widths
    // measured last frame for fitted columns; the room the stretching columns share, the full width.
    private uint tableKey;
    private readonly float[] tableFit = new float[MaxColumns];
    private readonly Dictionary<uint, float[]> tableFitWidths = [];
    private float tableFlexWidth;
    private float tableWidth;

    // Column widths the player dragged, per table id; created on the first drag, kept with the host.
    private readonly Dictionary<uint, float[]> resizedColumns = [];

    /// <summary>
    /// Opens a table: a header row whose sortable columns sort on click, then the rows the caller
    /// adds. Rows are drawn by the library, not by ImGui's table API, so the look follows the theme
    /// and nothing is allocated per row.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="columns">The columns, at most sixteen.</param>
    /// <param name="sortColumn">The column the data is sorted by; changed by a header click.</param>
    /// <param name="ascending">The sort direction; a second click on the same header flips it.</param>
    /// <param name="bodyHeight">The height of the scrolling body in unscaled pixels; 0 lets the table grow with its rows.</param>
    /// <example>
    /// <code>
    /// using (var table = ar.Table("fish", columns, ref sortColumn, ref ascending, 320f))
    /// {
    ///     if (table.SortChanged) { Sort(); }
    ///     foreach (var fish in rows)
    ///     {
    ///         if (table.Row(fish == selected)) { selected = fish; }
    ///         table.Cell(fish.Name);
    ///         table.CellBadge("ready", BadgeState.Ok);
    ///     }
    /// }
    /// </code>
    /// </example>
    public TableScope Table(string id, IReadOnlyList<TableColumn> columns, ref int sortColumn, ref bool ascending, float bodyHeight = 0f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(columns);
        ThrowIfClosed();
        if (columns.Count is 0 or > MaxColumns)
        {
            throw new ArgumentException($"A table has between 1 and {MaxColumns} columns.", nameof(columns));
        }

        if (tableColumns is not null)
        {
            throw new InvalidOperationException("Tables do not nest. Close the open table first.");
        }

        var min = ImGui.GetCursorScreenPos();
        // Never past the room it has: an indent or a column narrows it.
        var width = MathF.Min(ImGui.CalcItemWidth(), AvailableWidth());
        var tableId = ImGui.GetID(id);
        tableWeights = resizedColumns.TryGetValue(tableId, out var stored) && stored.Length == columns.Count ? stored : null;
        tableKey = tableId;
        Array.Clear(tableFit);
        LayoutColumns(columns, min.X, width);

        tableCellPad = Px(Style.SpaceUnit * 3f);
        var drawList = ImGui.GetWindowDrawList();
        var sortChanged = false;
        float headerHeight;
        ImGui.PushID(id);
        using (Font(FontRole.Small))
        {
            var lineHeight = ImGui.GetTextLineHeight();
            headerHeight = lineHeight + Px(Style.SpaceUnit * 4f);
            ResizeHandles(columns, tableId, min.Y, headerHeight, width);
            Span<char> headerBuffer = stackalloc char[MaxStackText];
            Span<char> fitBuffer = stackalloc char[MaxStackText];
            for (var i = 0; i < columns.Count; i++)
            {
                var column = columns[i];
                var cellMin = new Vector2(columnLeft[i], min.Y);
                var cellSize = new Vector2(columnLeft[i + 1] - columnLeft[i], headerHeight);
                var hovered = false;
                if (column.Sortable)
                {
                    ImGui.SetCursorScreenPos(cellMin);
                    ImGui.PushID(i);
                    if (Clickable("##header", cellSize))
                    {
                        ascending = sortColumn != i || !ascending;
                        sortColumn = i;
                        sortChanged = true;
                    }

                    hovered = ImGui.IsItemHovered();
                    ImGui.PopID();
                }

                var sorted = column.Sortable && sortColumn == i;
                var ink = sorted ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted);
                var upper = headerBuffer[..Math.Min(column.Header.Length, MaxStackText)];
                scoped ReadOnlySpan<char> header = column.Header;
                if (column.Header.Length <= MaxStackText)
                {
                    column.Header.AsSpan().ToUpperInvariant(upper);
                    header = upper;
                }

                var arrow = lineHeight * 0.32f;
                var arrowSpace = sorted ? arrow + Px(Style.SpaceUnit * 1.5f) : 0f;

                // A header wider than its column ends in "..." and shows in full on hover, rather than
                // running into the next one.
                var headerCut = Ellipsize(header, cellSize.X - (tableCellPad * 2f) - arrowSpace, fitBuffer, out header);
                var textSize = SafeText.Size(header);
                if (headerCut && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(cellMin, cellMin + cellSize))
                {
                    ShowTooltip(column.Header);
                }

                var x = column.AlignRight
                    ? cellMin.X + cellSize.X - tableCellPad - textSize.X - arrowSpace
                    : cellMin.X + tableCellPad;
                var y = cellMin.Y + ((headerHeight - lineHeight) * 0.5f);
                SafeText.Draw(drawList, new Vector2(x, y), ink, header);

                if (sorted)
                {
                    // The direction as a triangle, so sorting is told by shape and not only by the accent.
                    var c = new Vector2(x + textSize.X + Px(Style.SpaceUnit * 1.5f) + (arrow * 0.5f), y + (lineHeight * 0.5f));
                    if (ascending)
                    {
                        drawList.AddTriangleFilled(c + new Vector2(-arrow * 0.5f, arrow * 0.35f), c + new Vector2(arrow * 0.5f, arrow * 0.35f), c + new Vector2(0f, -arrow * 0.45f), ink);
                    }
                    else
                    {
                        drawList.AddTriangleFilled(c + new Vector2(-arrow * 0.5f, -arrow * 0.35f), c + new Vector2(0f, arrow * 0.45f), c + new Vector2(arrow * 0.5f, -arrow * 0.35f), ink);
                    }
                }
            }
        }

        var line = Px(Style.LineWidth);
        drawList.AddLine(new Vector2(min.X, min.Y + headerHeight), new Vector2(min.X + width, min.Y + headerHeight), Style.Edge, line);
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, headerHeight + line));

        tableColumns = columns;
        tableRows = 0;
        tableRowNow = Px(Style.TableRowHeight);
        tableCell = columns.Count;
        tableRowHeight = Px(Style.TableRowHeight);
        tableInChild = bodyHeight > 0f;
        if (tableInChild)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
            ImGui.BeginChild("##body", new Vector2(width, Px(bodyHeight)), false, ImGuiWindowFlags.None);
            ImGui.PopStyleColor();

            // Inside the child the columns are laid out again: a scrollbar may take some width.
            LayoutColumns(columns, ImGui.GetCursorScreenPos().X, AvailableWidth());
        }

        tableMark = Drawing.ScopeMark.Here();
        return new TableScope(this, sortChanged);
    }

    internal bool TableRow(bool selected, float? progress, bool dimmed, bool pinned)
    {
        if (tableColumns is null)
        {
            return false;
        }

        // A row as tall as its tallest content cell was last frame, at least the row height, so
        // buttons that wrap inside a cell stay in it.
        TableRowDone();
        tableRowNow = MathF.Max(tableRowHeight, tableRowGrown.GetValueOrDefault((uint)HashCode.Combine(tableKey, tableRows)));
        tableRowContent = 0f;

        var min = ImGui.GetCursorScreenPos();
        var width = tableWidth;
        var size = new Vector2(width, tableRowNow);
        var rowKey = (uint)HashCode.Combine(tableKey, tableRows);
        tableRows++;

        // The row's own click area is submitted after its cells (in TableRowDone), so a button or
        // check box in a cell takes the pointer first: ImGui gives a press to the first item under
        // it. A click on the row itself therefore reaches the plugin one frame later.
        ImGui.Dummy(size);
        var clicked = tableRowClickKey == rowKey && tableRowClickFrame == ImGui.GetFrameCount() - 1;
        if (clicked)
        {
            tableRowClickKey = 0;
        }

        var hovered = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + size);

        var drawList = ImGui.GetWindowDrawList();
        var max = min + size;
        if (selected || hovered)
        {
            drawList.AddRectFilled(min, max, selected ? Style.AccentSoft : RowHover);
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, tableRowNow * 0.2f), new Vector2(min.X + Px(3f), max.Y - (tableRowNow * 0.2f)), Style.Accent.Fill);
        }

        var line = Px(Style.LineWidth);
        drawList.AddLine(new Vector2(min.X, max.Y - (line * 0.5f)), new Vector2(max.X, max.Y - (line * 0.5f)), Style.Rule, line);
        if (progress is { } share)
        {
            var end = min.X + (width * Math.Clamp(share, 0f, 1f));
            drawList.AddRectFilled(new Vector2(min.X, max.Y - Px(2f)), new Vector2(end, max.Y), Style.AccentLine);
        }

        if (pinned)
        {
            drawList.AddRectFilled(min, max, (Style.House.Fill & 0x00FFFFFFu) | 0x22000000u);
            drawList.AddRectFilled(new Vector2(max.X - Px(3f), min.Y + (tableRowNow * 0.2f)), new Vector2(max.X, max.Y - (tableRowNow * 0.2f)), Style.House.Fill);
        }

        tableRowDimmed = dimmed;
        tableRowMin = min;
        tableCell = 0;
        return clicked;
    }

    internal void TableCell(ReadOnlySpan<char> text, uint? color, bool numeric = false, string? full = null)
    {
        if (!NextCell(out var cellMin, out var cellMax, out var column))
        {
            return;
        }

        using var figures = numeric ? Font(FontRole.Numeric) : default;

        var drawList = ImGui.GetWindowDrawList();
        Span<char> buffer = stackalloc char[MaxStackText];
        var room = cellMax.X - cellMin.X - (tableCellPad * 2f);
        var cut = Ellipsize(text, room, buffer, out var shown);
        var textSize = SafeText.Size(shown);
        if (column.Fit)
        {
            TableNatural(cut ? SafeText.Size(text).X : textSize.X);
        }

        var x = column.AlignRight ? cellMax.X - tableCellPad - textSize.X : cellMin.X + tableCellPad;
        drawList.PushClipRect(cellMin, cellMax - new Vector2(tableCellPad * 0.5f, 0f), true);
        SafeText.Draw(drawList, new Vector2(x, cellMin.Y + ((tableRowNow - textSize.Y) * 0.5f)), tableRowDimmed ? Style.TextFaint : color ?? Style.Text, shown);
        drawList.PopClipRect();
        if (cut && full is not null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(cellMin, cellMax))
        {
            ShowTooltip(full);
        }
    }

    internal void TableRowHeightSet(float height) =>
        tableRowHeight = height > 0f ? Px(height) : Px(Style.TableRowHeight);

    internal void TableWrapped(string text, uint? color)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var lineHeight = ImGui.GetTextLineHeight();
        var room = cellMax.X - cellMin.X - (tableCellPad * 2f);
        var lines = Math.Max(1, (int)((tableRowNow - Px(Style.SpaceUnit)) / lineHeight));
        Span<char> buffer = stackalloc char[MaxStackText];
        ReadOnlySpan<char> rest = text;
        var y = cellMin.Y + ((tableRowNow - (lineHeight * Math.Min(lines, CountLines(text, room, lines)))) * 0.5f);
        var ink = tableRowDimmed ? Style.TextFaint : color ?? Style.Text;
        var cut = false;
        for (var line = 0; line < lines && !rest.IsEmpty; line++)
        {
            var take = line == lines - 1 ? rest.Length : WrapAt(rest, room);
            scoped ReadOnlySpan<char> piece = rest[..take].TrimEnd();
            if (line == lines - 1)
            {
                cut = Ellipsize(piece, room, buffer, out piece);
            }

            SafeText.Draw(drawList, new Vector2(cellMin.X + tableCellPad, y), ink, piece);
            rest = rest[take..].TrimStart();
            y += lineHeight;
        }

        if (cut && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(cellMin, cellMax))
        {
            ShowTooltip(text);
        }
    }

    /// <summary>How many characters of <paramref name="text"/> fit on one line of <paramref name="room"/>, broken at a space where there is one.</summary>
    private static int WrapAt(ReadOnlySpan<char> text, float room)
    {
        if (SafeText.Size(text).X <= room)
        {
            return text.Length;
        }

        var fit = FitLength(text, room);
        // At a space, or after a hyphen, within what fits.
        var head = text[..Math.Min(text.Length, fit + 1)];
        var space = head.LastIndexOf(' ');
        var hyphen = head[..Math.Max(0, head.Length - 1)].LastIndexOf('-');
        var at = Math.Max(space, hyphen);
        return at > 0 ? at + 1 : Math.Max(1, fit);
    }

    private static int CountLines(ReadOnlySpan<char> text, float room, int max)
    {
        var count = 0;
        while (!text.IsEmpty && count < max)
        {
            text = text[WrapAt(text, room)..].TrimStart();
            count++;
        }

        return Math.Max(1, count);
    }

    /// <summary>The longest prefix of <paramref name="text"/> no wider than <paramref name="room"/>.</summary>
    private static int FitLength(ReadOnlySpan<char> text, float room)
    {
        int low = 0, high = text.Length;
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            if (SafeText.Size(text[..mid]).X <= room)
            {
                low = mid;
            }
            else
            {
                high = mid - 1;
            }
        }

        return low;
    }

    /// <summary>
    /// <paramref name="text"/> as it fits into <paramref name="room"/>: whole, or cut and ended with
    /// "..." written into <paramref name="buffer"/>. Returns true when it was cut.
    /// </summary>
    private static bool Ellipsize(ReadOnlySpan<char> text, float room, Span<char> buffer, out ReadOnlySpan<char> shown)
    {
        shown = text;
        if (SafeText.Size(text).X <= room)
        {
            return false;
        }

        const string Dots = "...";
        var keep = FitLength(text, MathF.Max(0f, room - SafeText.Size(Dots).X));
        keep = Math.Min(keep, buffer.Length - Dots.Length);
        text[..keep].TrimEnd().CopyTo(buffer);
        var length = text[..keep].TrimEnd().Length;
        Dots.AsSpan().CopyTo(buffer[length..]);
        shown = buffer[..(length + Dots.Length)];
        return true;
    }

    internal void TableBadge(string text, BadgeState state)
    {
        if (!NextCell(out var cellMin, out var cellMax, out _))
        {
            return;
        }

        var after = ImGui.GetCursorScreenPos();
        var badgeHeight = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 1.5f);
        ImGui.SetCursorScreenPos(new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((tableRowNow - MathF.Max(ControlHeight, badgeHeight)) * 0.5f)));
        ImGui.PushClipRect(cellMin, cellMax, true);
        Badge(text, state, compact: true);
        ImGui.PopClipRect();
        TableNatural(ImGui.GetItemRectSize().X);
        ImGui.SetCursorScreenPos(after);
    }

    internal void EndTable()
    {
        if (tableColumns is null)
        {
            return;
        }

        if (!tableMark.Return())
        {
            tableColumns = null;
            tableInChild = false;
            return;
        }

        // The last row's click area, still inside the body it was drawn in.
        TableRowDone();
        if (tableInChild)
        {
            ImGui.EndChild();
        }

        // The table's own id scope, pushed in Table() around its header, rows and cells.
        ImGui.PopID();

        // The widest cell of each column, for fitted columns next frame.
        if (!tableFitWidths.TryGetValue(tableKey, out var widths) || widths.Length != tableColumns.Count)
        {
            widths = new float[tableColumns.Count];
            tableFitWidths[tableKey] = widths;
        }

        for (var i = 0; i < widths.Length; i++)
        {
            widths[i] = tableFit[i];
        }

        tableColumns = null;
        tableInChild = false;
    }

    /// <summary>
    /// The id of the cell drawn now, by its row and column, the same every frame, so a control in it
    /// keeps its click from press to release and content keeps its measured height.
    /// </summary>
    internal int TableCellId() => (Math.Max(0, tableRows - 1) * MaxColumns) + Math.Max(0, tableCell - 1);

    /// <summary>Keeps the height the row just drawn needed, for that row next frame.</summary>
    private void TableRowDone()
    {
        if (tableRows == 0 || tableColumns is null)
        {
            return;
        }

        var rowKey = (uint)HashCode.Combine(tableKey, tableRows - 1);
        tableRowGrown[rowKey] = tableRowContent;

        // The row's click area, behind the cells drawn before it.
        var after = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(tableRowMin);
        ImGui.PushID(tableRows - 1);
        if (ImGui.InvisibleButton("##row", new Vector2(tableWidth, tableRowNow)))
        {
            tableRowClickKey = rowKey;
            tableRowClickFrame = ImGui.GetFrameCount();
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(after);
    }

    // The row clicked last frame, by table and row, handed to the plugin by that row's Row() call.
    private uint tableRowClickKey;
    private int tableRowClickFrame;

    /// <summary>Notes the width the cell just drawn needs, its padding included, for a fitted column.</summary>
    private void TableNatural(float content)
    {
        var i = tableCell - 1;
        if (i >= 0 && i < MaxColumns)
        {
            tableFit[i] = MathF.Max(tableFit[i], content + (tableCellPad * 2f));
        }
    }

    private bool NextCell(out Vector2 cellMin, out Vector2 cellMax, out TableColumn column)
    {
        if (tableColumns is null || tableCell >= tableColumns.Count)
        {
            cellMin = cellMax = default;
            column = null!;
            return false;
        }

        var i = tableCell++;
        column = tableColumns[i];
        cellMin = new Vector2(columnLeft[i], tableRowMin.Y);
        cellMax = new Vector2(columnLeft[i + 1], tableRowMin.Y + tableRowNow);
        return true;
    }

    private float Weight(IReadOnlyList<TableColumn> columns, int i) => MathF.Max(0.01f, tableWeights?[i] ?? columns[i].Weight);

    private void LayoutColumns(IReadOnlyList<TableColumn> columns, float left, float width)
    {
        // Fixed and fitted columns first, at their width (all shrunk alike where they do not fit
        // together), then the room left shared by weight among the others.
        Span<float> sized = stackalloc float[MaxColumns];
        tableFitWidths.TryGetValue(tableKey, out var measured);
        var pad = Px(Style.SpaceUnit * 3f);
        var fixedTotal = 0f;
        var total = 0f;
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            if (column.Width > 0f)
            {
                sized[i] = Px(column.Width);
            }
            else if (column.Fit)
            {
                var cells = measured is not null && i < measured.Length ? measured[i] : 0f;
                sized[i] = MathF.Max(HeaderWidth(column.Header, pad), cells);
            }
            else
            {
                sized[i] = -1f;
                total += Weight(columns, i);
                continue;
            }

            fixedTotal += sized[i];
        }

        // The stretching columns keep a minimum, the fitted and fixed ones shrink alike to leave it;
        // their text is then cut with "..." and shown in full on hover, never drawn over the next.
        var stretching = 0;
        for (var i = 0; i < columns.Count; i++)
        {
            stretching += sized[i] < 0f ? 1 : 0;
        }

        var room = MathF.Max(0f, width - (stretching * Px(48f)));
        var shrink = fixedTotal > room ? room / fixedTotal : 1f;
        tableFlexWidth = MathF.Max(0f, width - (fixedTotal * shrink));
        columnLeft[0] = left;
        for (var i = 0; i < columns.Count; i++)
        {
            var columnWidth = sized[i] >= 0f ? sized[i] * shrink : tableFlexWidth * Weight(columns, i) / MathF.Max(0.01f, total);
            columnLeft[i + 1] = columnLeft[i] + columnWidth;
        }

        tableWidth = width;
    }

    /// <summary>The width a column's header needs: its text as drawn, upper case, the sort arrow and the padding.</summary>
    private float HeaderWidth(string header, float pad)
    {
        using var small = Font(FontRole.Small);
        Span<char> upper = stackalloc char[MaxStackText];
        var length = Math.Min(header.Length, MaxStackText);
        header.AsSpan(0, length).ToUpperInvariant(upper);
        var lineHeight = ImGui.GetTextLineHeight();
        return SafeText.Size(upper[..length]).X + (lineHeight * 0.32f) + Px(Style.SpaceUnit * 1.5f) + (pad * 2f);
    }

    /// <summary>
    /// Handles on the header between two columns: drag to move width from one column to its
    /// neighbour, double-click to go back to the plugin's widths. Submitted before the header
    /// cells, so the handle wins the hover where the two overlap.
    /// </summary>
    private void ResizeHandles(IReadOnlyList<TableColumn> columns, uint tableId, float top, float height, float width)
    {
        var grip = Px(6f);
        for (var i = 0; i < columns.Count - 1; i++)
        {
            // Only between two columns that share the room by weight: a fitted or fixed one keeps its width.
            if (!columns[i].Stretches || !columns[i + 1].Stretches)
            {
                continue;
            }

            var x = columnLeft[i + 1];
            ImGui.SetCursorScreenPos(new Vector2(x - (grip * 0.5f), top));
            ImGui.PushID(1000 + i);
            ImGui.InvisibleButton("##resize", new Vector2(grip, height));
            var hovered = ImGui.IsItemHovered();
            var active = ImGui.IsItemActive();
            if (hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            {
                resizedColumns.Remove(tableId);
                tableWeights = null;
            }
            else if (active && ImGui.GetIO().MouseDelta.X != 0f)
            {
                if (tableWeights is null)
                {
                    tableWeights = new float[columns.Count];
                    for (var c = 0; c < columns.Count; c++)
                    {
                        tableWeights[c] = MathF.Max(0.01f, columns[c].Weight);
                    }

                    resizedColumns[tableId] = tableWeights;
                }

                var total = 0f;
                for (var c = 0; c < columns.Count; c++)
                {
                    total += columns[c].Stretches ? tableWeights[c] : 0f;
                }

                var shift = total * ImGui.GetIO().MouseDelta.X / MathF.Max(1f, tableFlexWidth);
                var floor = total * Px(40f) / MathF.Max(1f, tableFlexWidth);
                shift = Math.Clamp(shift, floor - tableWeights[i], tableWeights[i + 1] - floor);
                tableWeights[i] += shift;
                tableWeights[i + 1] -= shift;
            }

            ImGui.PopID();
            if (hovered || active)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
                ImGui.GetWindowDrawList().AddLine(new Vector2(x, top + Px(4f)), new Vector2(x, top + height - Px(4f)), active ? Style.Accent.Fill : Style.AccentLine, Px(2f));
            }
        }
    }
}

/// <summary>Ends a <see cref="TableScope.CellContent"/>: puts the cursor back for the next cell.</summary>
public readonly struct TableCellScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly Vector2 after;
    private readonly uint key;
    private readonly Drawing.ScopeMark mark;

    internal TableCellScope(ArFrame frame, Vector2 after, uint key, Drawing.ScopeMark mark)
    {
        this.mark = mark;
        this.frame = frame;
        this.after = after;
        this.key = key;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (frame is not null)
        {
            frame.EndTableContent(after, key, mark);
        }
    }
}
