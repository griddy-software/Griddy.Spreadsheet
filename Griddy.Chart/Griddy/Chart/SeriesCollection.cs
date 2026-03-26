namespace Griddy.Chart;

/// <summary>
/// Minimal 1-based collection aligned with Excel VBA SeriesCollection.
/// </summary>
public sealed class SeriesCollection : IEnumerable<Series>
{
    private readonly List<Series> _items = new();

    public int Count => _items.Count;

    /// <summary>
    /// Excel uses 1-based indexing.
    /// </summary>
    public Series this[int index]
    {
        get
        {
            if (index < 1 || index > _items.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _items[index - 1];
        }
    }

    public Series Add(Series series)
    {
        ArgumentNullException.ThrowIfNull(series);
        _items.Add(series);
        return series;
    }

    public void Clear() => _items.Clear();

    public IEnumerator<Series> GetEnumerator() => _items.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    internal IReadOnlyList<Series> Items => _items;
}

