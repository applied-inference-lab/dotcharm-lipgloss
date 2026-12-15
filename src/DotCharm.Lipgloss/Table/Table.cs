using System.Text;
using DotCharm.Lipgloss.Ansi;

namespace DotCharm.Lipgloss.Table;

/// <summary>
/// Renders formatted, bordered, multi-column terminal tables with per-cell styling and wrapping.
/// </summary>
public sealed class Table
{
    /// <summary>Row index passed to <see cref="StyleFunc"/> for the header row.</summary>
    public const int HeaderRow = -1;

    private readonly List<string> _headers = [];
    private ITableData _data = new StringData();
    private Border _border = Lipgloss.RoundedBorder();
    private Style _borderStyle = new();
    private bool _borderTop = true;
    private bool _borderBottom = true;
    private bool _borderLeft = true;
    private bool _borderRight = true;
    private bool _borderHeader = true;
    private bool _borderColumn = true;
    private bool _borderRow = false;
    private Func<int, int, Style>? _styleFunc;
    private int _width;
    private int _height;
    private int _offset;
    private bool _wrap = true;

    /// <summary>Creates a new <see cref="Table"/>.</summary>
    public static Table New() => new();

    public Table Headers(params string[] headers)
    {
        _headers.Clear();
        _headers.AddRange(headers);
        return this;
    }

    public Table Row(params string[] row)
    {
        if (_data is StringData sd)
        {
            sd.Append(row);
            return this;
        }

        var next = new StringData();
        for (int r = 0; r < _data.Rows; r++)
        {
            var arr = new string[_data.Columns];
            for (int c = 0; c < _data.Columns; c++)
                arr[c] = _data.At(r, c);
            next.Append(arr);
        }
        next.Append(row);
        _data = next;
        return this;
    }

    public Table Rows(params string[][] rows)
    {
        foreach (string[] r in rows)
            Row(r);
        return this;
    }

    public Table Data(ITableData data) { _data = data; return this; }

    public Table ClearRows()
    {
        if (_data is StringData sd)
            sd.Clear();
        else
            _data = new StringData();
        return this;
    }

    public Table Border(Border border) { _border = border; return this; }
    public Table BorderStyle(Style style) { _borderStyle = style; return this; }
    public Table BorderTop(bool v = true) { _borderTop = v; return this; }
    public Table BorderBottom(bool v = true) { _borderBottom = v; return this; }
    public Table BorderLeft(bool v = true) { _borderLeft = v; return this; }
    public Table BorderRight(bool v = true) { _borderRight = v; return this; }
    public Table BorderHeader(bool v = true) { _borderHeader = v; return this; }
    public Table BorderColumn(bool v = true) { _borderColumn = v; return this; }
    public Table BorderRow(bool v = true) { _borderRow = v; return this; }
    public Table StyleFunc(Func<int, int, Style> fn) { _styleFunc = fn; return this; }
    public Table Width(int width) { _width = Math.Max(0, width); return this; }
    public Table Height(int height) { _height = Math.Max(0, height); return this; }
    public Table Offset(int offset) { _offset = Math.Max(0, offset); return this; }
    public Table Wrap(bool wrap = true) { _wrap = wrap; return this; }

    /// <inheritdoc />
    public override string ToString() => Render();

    /// <summary>Renders the table to a styled ANSI string.</summary>
    public string Render()
    {
        int colCount = Math.Max(_headers.Count, _data.Columns);
        if (colCount == 0)
            return string.Empty;

        bool hasHeaders = _headers.Count > 0;
        int totalRows = _data.Rows;
        int startRow = Math.Min(_offset, totalRows);

        int[] colWidths = ComputeColumnWidths(colCount, hasHeaders, startRow, totalRows);
        if (_width > 0)
            FitColumnWidthsToTarget(colWidths, colCount);

        var sb = new StringBuilder();
        string bs(string s) => _borderStyle.Render(s);

        if (_borderTop)
            sb.AppendLine(BuildHorizontalBorder(_border.TopLeft, _border.Top, _border.MiddleTop, _border.TopRight, colWidths, bs));

        if (hasHeaders)
        {
            AppendStyledRow(sb, HeaderRow, colCount, colWidths, c => c < _headers.Count ? _headers[c] : string.Empty, bs);
            if (_borderHeader)
                sb.AppendLine(BuildHorizontalBorder(_border.MiddleLeft, _border.Top, _border.Middle, _border.MiddleRight, colWidths, bs));
        }

        AppendDataRows(sb, startRow, totalRows, colCount, colWidths, bs);
        FinalizeBottomBorder(sb, colWidths, bs);

        return sb.ToString().Replace("\r\n", "\n");
    }

    private int[] ComputeColumnWidths(int colCount, bool hasHeaders, int startRow, int totalRows)
    {
        var colWidths = new int[colCount];
        if (hasHeaders)
        {
            for (int c = 0; c < colCount; c++)
            {
                string h = c < _headers.Count ? _headers[c] : string.Empty;
                Style st = _styleFunc?.Invoke(HeaderRow, c) ?? new Style();
                colWidths[c] = Math.Max(colWidths[c], Lipgloss.Width(st.Render(h)));
            }
        }

        for (int r = startRow; r < totalRows; r++)
        {
            for (int c = 0; c < colCount; c++)
            {
                Style st = _styleFunc?.Invoke(r, c) ?? new Style();
                colWidths[c] = Math.Max(colWidths[c], Lipgloss.Width(st.Render(_data.At(r, c))));
            }
        }

        return colWidths;
    }

    private void FitColumnWidthsToTarget(int[] colWidths, int colCount)
    {
        int borderOverhead = (_borderLeft ? 1 : 0) + (_borderRight ? 1 : 0) + (_borderColumn ? Math.Max(0, colCount - 1) : 0);
        int available = Math.Max(colCount, _width - borderOverhead);
        int sum = colWidths.Sum();

        if (sum > available && sum > 0)
            ShrinkColumnWidths(colWidths, colCount, available, sum);
        else if (sum < available)
            ExpandColumnWidths(colWidths, colCount, available - sum);
    }

    private static void ShrinkColumnWidths(int[] colWidths, int colCount, int available, int sum)
    {
        int remaining = available;
        for (int c = 0; c < colCount; c++)
        {
            int scaled = c == colCount - 1
                ? Math.Max(1, remaining)
                : Math.Max(1, (int)Math.Floor((double)colWidths[c] / sum * available));
            colWidths[c] = scaled;
            remaining -= scaled;
        }
    }

    private static void ExpandColumnWidths(int[] colWidths, int colCount, int extra)
    {
        int perCol = extra / colCount;
        int rem = extra % colCount;
        for (int c = 0; c < colCount; c++)
            colWidths[c] += perCol + (c < rem ? 1 : 0);
    }

    private void AppendDataRows(StringBuilder sb, int startRow, int totalRows, int colCount, int[] colWidths, Func<string, string> bs)
    {
        int renderedDataRows = 0;
        for (int r = startRow; r < totalRows; r++)
        {
            if (_height > 0 && renderedDataRows >= _height)
                break;

            if (renderedDataRows > 0 && _borderRow)
                sb.AppendLine(BuildHorizontalBorder(_border.MiddleLeft, _border.Top, _border.Middle, _border.MiddleRight, colWidths, bs));

            int rowIdx = r;
            AppendStyledRow(sb, r, colCount, colWidths, c => _data.At(rowIdx, c), bs);
            renderedDataRows++;
        }
    }

    private void FinalizeBottomBorder(StringBuilder sb, int[] colWidths, Func<string, string> bs)
    {
        if (_borderBottom)
            sb.Append(BuildHorizontalBorder(_border.BottomLeft, _border.Bottom, _border.MiddleBottom, _border.BottomRight, colWidths, bs));
        else if (sb.Length > 0 && sb[^1] == '\n')
            sb.Length -= Environment.NewLine.Length;
    }

    private string BuildHorizontalBorder(string left, string fill, string middle, string right, int[] colWidths, Func<string, string> bs)
    {
        var line = new StringBuilder();
        if (_borderLeft && !string.IsNullOrEmpty(left))
            line.Append(bs(left));

        string hChar = string.IsNullOrEmpty(fill) ? " " : fill;
        for (int c = 0; c < colWidths.Length; c++)
        {
            if (c > 0 && _borderColumn && !string.IsNullOrEmpty(middle))
                line.Append(bs(middle));

            for (int w = 0; w < colWidths[c]; w++)
                line.Append(bs(hChar));
        }

        if (_borderRight && !string.IsNullOrEmpty(right))
            line.Append(bs(right));

        return line.ToString();
    }

    private void AppendStyledRow(StringBuilder sb, int rowIndex, int colCount, int[] colWidths, Func<int, string> getCell, Func<string, string> bs)
    {
        (string[][] cellLines, int maxLines) = BuildRowCellLines(rowIndex, colCount, colWidths, getCell);

        var borders = new RowBorders(
            _borderLeft && !string.IsNullOrEmpty(_border.Left) ? bs(_border.Left) : string.Empty,
            _borderColumn && !string.IsNullOrEmpty(_border.Left) ? bs(_border.Left) : string.Empty,
            _borderRight && !string.IsNullOrEmpty(_border.Right) ? bs(_border.Right) : string.Empty);

        for (int lineIdx = 0; lineIdx < maxLines; lineIdx++)
            WriteRowLine(sb, lineIdx, colWidths, cellLines, borders);
    }

    private readonly record struct RowBorders(string Left, string Mid, string Right);

    private (string[][] CellLines, int MaxLines) BuildRowCellLines(int rowIndex, int colCount, int[] colWidths, Func<int, string> getCell)
    {
        var cellLines = new string[colCount][];
        int maxLines = 1;

        for (int c = 0; c < colCount; c++)
        {
            Style st = (_styleFunc?.Invoke(rowIndex, c) ?? new Style()).Width(colWidths[c]);
            if (!_wrap)
                st = st.MaxWidth(colWidths[c]);
            cellLines[c] = st.Render(getCell(c)).Split('\n');
            maxLines = Math.Max(maxLines, cellLines[c].Length);
        }

        return (cellLines, maxLines);
    }

    private static void WriteRowLine(
        StringBuilder sb, int lineIdx, int[] colWidths,
        string[][] cellLines, RowBorders borders)
    {
        sb.Append(borders.Left);
        for (int c = 0; c < colWidths.Length; c++)
        {
            if (c > 0)
                sb.Append(borders.Mid);

            string text = lineIdx < cellLines[c].Length ? cellLines[c][lineIdx] : string.Empty;
            sb.Append(text);
            int pad = colWidths[c] - AnsiEscape.StringWidth(text);
            if (pad > 0)
                sb.Append(' ', pad);
        }
        sb.Append(borders.Right);
        sb.Append('\n');
    }
}
