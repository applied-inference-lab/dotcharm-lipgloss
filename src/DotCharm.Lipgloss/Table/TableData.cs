namespace DotCharm.Lipgloss.Table;

/// <summary>
/// Data source abstraction for <see cref="Table"/>.
/// </summary>
public interface ITableData
{
    /// <summary>Returns the cell text at (<paramref name="row"/>, <paramref name="col"/>).</summary>
    string At(int row, int col);

    /// <summary>Total number of data rows.</summary>
    int Rows { get; }

    /// <summary>Total number of columns.</summary>
    int Columns { get; }
}

/// <summary>
/// In-memory string table data source.
/// </summary>
public sealed class StringData : ITableData
{
    private readonly List<string[]> _rows = [];
    private int _columns;

    /// <summary>Creates an empty <see cref="StringData"/> or initializes with rows.</summary>
    public StringData(params string[][] rows)
    {
        foreach (string[] row in rows)
            Append(row);
    }

    /// <summary>Appends a row.</summary>
    public StringData Append(params string[] row)
    {
        _rows.Add(row);
        if (row.Length > _columns)
            _columns = row.Length;
        return this;
    }

    /// <summary>Clears all rows.</summary>
    public void Clear()
    {
        _rows.Clear();
        _columns = 0;
    }

    /// <inheritdoc />
    public int Rows => _rows.Count;

    /// <inheritdoc />
    public int Columns => _columns;

    /// <inheritdoc />
    public string At(int row, int col)
    {
        if (row < 0 || row >= _rows.Count)
            return string.Empty;
        string[] r = _rows[row];
        return col >= 0 && col < r.Length ? r[col] : string.Empty;
    }
}

/// <summary>
/// Filtered view over an <see cref="ITableData"/> source.
/// </summary>
public sealed class Filter : ITableData
{
    private readonly ITableData _data;
    private readonly Func<int, bool> _predicate;

    /// <summary>Creates a filtered view where <paramref name="predicate"/> receives the row index.</summary>
    public Filter(ITableData data, Func<int, bool> predicate)
    {
        _data = data;
        _predicate = predicate;
    }

    private List<int> MatchingIndices()
    {
        var indices = new List<int>();
        for (int i = 0; i < _data.Rows; i++)
        {
            if (_predicate(i))
                indices.Add(i);
        }
        return indices;
    }

    /// <inheritdoc />
    public int Rows => MatchingIndices().Count;

    /// <inheritdoc />
    public int Columns => _data.Columns;

    /// <inheritdoc />
    public string At(int row, int col)
    {
        var indices = MatchingIndices();
        if (row < 0 || row >= indices.Count)
            return string.Empty;
        return _data.At(indices[row], col);
    }
}
