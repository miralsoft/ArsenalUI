using System.Numerics;
using Dalamud.Bindings.ImGui;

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
}

/// <summary>
/// The open table, returned by <see cref="ArFrame.Table"/>. Add rows with <see cref="Row"/> and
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
    /// Starts a row. Returns true on the frame the row is clicked, so the caller can select it.
    /// A selected row has a fill and a bar on its left edge, so selection is not told by colour alone.
    /// </summary>
    /// <param name="selected">Whether the row is the selected one.</param>
    /// <param name="progress">A share from 0 to 1 drawn as a thin bar along the row's bottom edge, or null.</param>
    public bool Row(bool selected = false, float? progress = null) => frame?.TableRow(selected, progress) ?? false;

    /// <summary>The next cell: text, in the body colour or the one given.</summary>
    public void Cell(string text, uint? color = null) => frame?.TableCell(text, color);

    /// <summary>The next cell: a whole number, formatted without allocating.</summary>
    public void Cell(int value)
    {
        Span<char> digits = stackalloc char[12];
        if (value.TryFormat(digits, out var written, provider: System.Globalization.CultureInfo.CurrentCulture))
        {
            frame?.TableCell(digits[..written], null, numeric: true);
        }
    }

    /// <summary>The next cell: muted text, for secondary facts.</summary>
    public void CellMuted(string text) => frame?.TableCell(text, frame.Style.TextMuted);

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
    private float tableRowHeight;
    private float tableCellPad;
    private bool tableInChild;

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
        var width = ImGui.CalcItemWidth();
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
            Span<char> headerBuffer = stackalloc char[MaxStackText];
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
                    if (ImGui.InvisibleButton("##header", cellSize))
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

                var textSize = ImGui.CalcTextSize(header);
                var arrow = lineHeight * 0.32f;
                var arrowSpace = sorted ? arrow + Px(Style.SpaceUnit * 1.5f) : 0f;
                var x = column.AlignRight
                    ? cellMin.X + cellSize.X - tableCellPad - textSize.X - arrowSpace
                    : cellMin.X + tableCellPad;
                var y = cellMin.Y + ((headerHeight - lineHeight) * 0.5f);
                drawList.AddText(new Vector2(x, y), ink, header);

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
        tableCell = columns.Count;
        tableRowHeight = Px(Style.TableRowHeight);
        tableInChild = bodyHeight > 0f;
        if (tableInChild)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
            ImGui.BeginChild("##body", new Vector2(width, Px(bodyHeight)), false, ImGuiWindowFlags.None);
            ImGui.PopStyleColor();

            // Inside the child the columns are laid out again: a scrollbar may take some width.
            LayoutColumns(columns, ImGui.GetCursorScreenPos().X, ImGui.GetContentRegionAvail().X);
        }

        return new TableScope(this, sortChanged);
    }

    internal bool TableRow(bool selected, float? progress)
    {
        if (tableColumns is null)
        {
            return false;
        }

        var min = ImGui.GetCursorScreenPos();
        var width = columnLeft[tableColumns.Count] - columnLeft[0];
        var size = new Vector2(width, tableRowHeight);
        ImGui.PushID(tableRows++);
        var clicked = ImGui.InvisibleButton("##row", size);
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();

        var drawList = ImGui.GetWindowDrawList();
        var max = min + size;
        if (selected || hovered)
        {
            drawList.AddRectFilled(min, max, selected ? Style.AccentSoft : Style.Card);
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, tableRowHeight * 0.2f), new Vector2(min.X + Px(3f), max.Y - (tableRowHeight * 0.2f)), Style.Accent.Fill);
        }

        var line = Px(Style.LineWidth);
        drawList.AddLine(new Vector2(min.X, max.Y - (line * 0.5f)), new Vector2(max.X, max.Y - (line * 0.5f)), Style.Rule, line);
        if (progress is { } share)
        {
            var end = min.X + (width * Math.Clamp(share, 0f, 1f));
            drawList.AddRectFilled(new Vector2(min.X, max.Y - Px(2f)), new Vector2(end, max.Y), Style.AccentLine);
        }

        tableRowMin = min;
        tableCell = 0;
        return clicked;
    }

    internal void TableCell(ReadOnlySpan<char> text, uint? color, bool numeric = false)
    {
        if (!NextCell(out var cellMin, out var cellMax, out var column))
        {
            return;
        }

        using var figures = numeric ? Font(FontRole.Numeric) : default;

        var drawList = ImGui.GetWindowDrawList();
        var textSize = ImGui.CalcTextSize(text);
        var x = column.AlignRight ? cellMax.X - tableCellPad - textSize.X : cellMin.X + tableCellPad;
        drawList.PushClipRect(cellMin, cellMax - new Vector2(tableCellPad * 0.5f, 0f), true);
        drawList.AddText(new Vector2(x, cellMin.Y + ((tableRowHeight - textSize.Y) * 0.5f)), color ?? Style.Text, text);
        drawList.PopClipRect();
    }

    internal void TableBadge(string text, BadgeState state)
    {
        if (!NextCell(out var cellMin, out _, out _))
        {
            return;
        }

        var after = ImGui.GetCursorScreenPos();
        var badgeHeight = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 1.5f);
        ImGui.SetCursorScreenPos(new Vector2(cellMin.X + tableCellPad, cellMin.Y + ((tableRowHeight - badgeHeight) * 0.5f)));
        Badge(text, state, compact: true);
        ImGui.SetCursorScreenPos(after);
    }

    internal void EndTable()
    {
        if (tableColumns is null)
        {
            return;
        }

        if (tableInChild)
        {
            ImGui.EndChild();
        }

        tableColumns = null;
        tableInChild = false;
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
        cellMax = new Vector2(columnLeft[i + 1], tableRowMin.Y + tableRowHeight);
        return true;
    }

    private void LayoutColumns(IReadOnlyList<TableColumn> columns, float left, float width)
    {
        var total = 0f;
        for (var i = 0; i < columns.Count; i++)
        {
            total += MathF.Max(0.01f, columns[i].Weight);
        }

        columnLeft[0] = left;
        for (var i = 0; i < columns.Count; i++)
        {
            columnLeft[i + 1] = columnLeft[i] + (width * MathF.Max(0.01f, columns[i].Weight) / total);
        }
    }
}
