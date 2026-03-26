using System.Collections;

namespace Griddy.Spreadsheet.Model;

/// <summary>
/// A rectangular region storage that wraps <see cref="KCRTree{T}"/>.
///
/// Ported from KDE KCells KCRectStorage (C++) by Stefan Nikolaus / Marijn Kruisselbrink.
///
/// Features added on top of the bare R-Tree:
///   - Point-level lookup cache (LRU dictionary) for fast repeated reads.
///   - Used-area tracking (bounding box of all stored rectangles).
///   - Data deduplication: equal values share the same stored instance.
///   - Undo-data helpers that return the previous state of a region before
///     a mutating operation.
///   - Full row/column insert and remove operations delegated to KCRTree.
///
/// The class is completely self-contained; it does not reference any other
/// project type beyond <see cref="KCRTree{T}"/>.
/// </summary>
/// <typeparam name="T">Type of the per-region data. Must implement <see cref="IEquatable{T}"/>.</typeparam>
public class KCRectStorage<T> : IEnumerable<T> where T : IEquatable<T>
{
    // =========================================================================
    // Cache configuration
    // =========================================================================
    private const int CacheCapacity = 1024;

    // =========================================================================
    // Fields
    // =========================================================================
    private readonly KCRTree<T> _tree = new();
    private readonly List<T> _stored = new();   // deduplicated value pool
    private readonly Dictionary<(int row, int col), T> _cache = new();   // point lookup cache
    private readonly List<(int row, int col)> _cacheKeys = new();   // insertion-order list for LRU eviction

    // Bounding box of all currently stored rectangles.
    private int _usedR1 = int.MaxValue, _usedC1 = int.MaxValue;
    private int _usedR2 = int.MinValue, _usedC2 = int.MinValue;

    // =========================================================================
    // Public API – metadata
    // =========================================================================

    /// <summary>Number of distinct regions stored.</summary>
    public int Count => _tree.Count;

    /// <summary>
    /// Returns the bounding rectangle that covers all stored regions,
    /// or <c>null</c> when the storage is empty.
    /// </summary>
    public (int startRow, int startCol, int endRow, int endCol)? UsedArea =>
        _tree.Count == 0
            ? null
            : (_usedR1, _usedC1, _usedR2, _usedC2);

    // =========================================================================
    // Public API – read
    // =========================================================================

    /// <summary>
    /// Returns the value stored at (<paramref name="row"/>, <paramref name="col"/>),
    /// or <c>default</c> if nothing is assigned there.
    /// Results are cached for fast repeated access.
    /// </summary>
    public T? Contains(int row, int col)
    {
        if (!InsideUsedArea(row, col))
            return default;

        var key = (row, col);
        if (_cache.TryGetValue(key, out T? cached))
            return cached;

        var result = _tree.QueryRegion(row, col);
        T? value = result.HasValue ? result.Value.value : default;

        CacheInsert(key, value);
        return value;
    }

    /// <summary>
    /// Returns the region extent and value at (<paramref name="row"/>, <paramref name="col"/>),
    /// or <c>null</c> if nothing is assigned there.
    /// </summary>
    public (int startRow, int startCol, int endRow, int endCol, T value)?
        ContainedPair(int row, int col) => _tree.QueryRegion(row, col);

    /// <summary>
    /// Returns all region/value pairs that intersect the given rectangle.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)>
        IntersectingPairs(int startRow, int startCol, int endRow, int endCol) =>
        _tree.Intersects(startRow, startCol, endRow, endCol);

    /// <summary>
    /// Returns undo data for the given rectangle: the previous region/value pairs
    /// intersecting that area (with their bounds clipped to the query rect),
    /// prefixed by a sentinel entry with the default value.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)>
        UndoData(int startRow, int startCol, int endRow, int endCol)
    {
        var result = new List<(int, int, int, int, T?)>();

        // Sentinel: covers the full queried rect, default value.
        result.Add((startRow, startCol, endRow, endCol, default));

        var pairs = _tree.Intersects(startRow, startCol, endRow, endCol);
        foreach (var (r1, c1, r2, c2, val) in pairs)
        {
            // Clip the stored rect to the query rect.
            int cr1 = Math.Max(r1, startRow), cc1 = Math.Max(c1, startCol);
            int cr2 = Math.Min(r2, endRow), cc2 = Math.Min(c2, endCol);
            if (cr1 <= cr2 && cc1 <= cc2)
                result.Add((cr1, cc1, cr2, cc2, val));
        }

        return result;
    }

    // =========================================================================
    // Public API – write
    // =========================================================================

    /// <summary>
    /// Stores <paramref name="value"/> for every rectangle in
    /// <paramref name="regions"/>.
    /// </summary>
    public void Insert(IEnumerable<(int startRow, int startCol, int endRow, int endCol)> regions,
                       T value)
    {
        T stored = Deduplicate(value);
        foreach (var (r1, c1, r2, c2) in regions)
        {
            _tree.Insert(r1, c1, r2, c2, stored);
            RegionChanged(r1, c1, r2, c2);
        }
    }

    /// <summary>
    /// Stores <paramref name="value"/> for the single rectangle
    /// [<paramref name="startRow"/>..<paramref name="endRow"/>] × [<paramref name="startCol"/>..<paramref name="endCol"/>].
    /// </summary>
    public void Insert(int startRow, int startCol, int endRow, int endCol, T value)
    {
        T stored = Deduplicate(value);
        _tree.Insert(startRow, startCol, endRow, endCol, stored);
        RegionChanged(startRow, startCol, endRow, endCol);
    }

    /// <summary>
    /// Removes <paramref name="value"/> from every rectangle in
    /// <paramref name="regions"/>.
    /// </summary>
    public void Remove(IEnumerable<(int startRow, int startCol, int endRow, int endCol)> regions, T value)
    {
        // if (!_stored.Contains(value)) return;
        foreach (var (r1, c1, r2, c2) in regions)
        {
            _tree.Remove(r1, c1, r2, c2);
            RegionChanged(r1, c1, r2, c2);
        }
    }

    /// <summary>Removes all stored regions.</summary>
    public void Clear()
    {
        _tree.Clear();
        _stored.Clear();
        _cache.Clear();
        _cacheKeys.Clear();
        ResetUsedArea();
    }

    // =========================================================================
    // Public API – row / column operations
    // =========================================================================

    /// <summary>
    /// Inserts <paramref name="number"/> rows at <paramref name="position"/>,
    /// shifting rectangles down.
    /// Returns undo data (sentinel + displaced entries).
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> InsertRows(int position, int number)
    {
        InvalidateCache(position, 1, int.MaxValue, int.MaxValue);
        var displaced = _tree.InsertRows(position, number);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((MaxRow - number + 1, 1, MaxRow, MaxColumn, default)); // sentinel
        foreach (var (r1, c1, r2, c2, v) in displaced)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Inserts <paramref name="number"/> columns at <paramref name="position"/>,
    /// shifting rectangles right.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> InsertColumns(int position, int number)
    {
        InvalidateCache(1, position, int.MaxValue, int.MaxValue);
        var displaced = _tree.InsertColumns(position, number);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((1, MaxColumn - number + 1, MaxRow, MaxColumn, default));
        foreach (var (r1, c1, r2, c2, v) in displaced)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Removes <paramref name="number"/> rows at <paramref name="position"/>,
    /// shifting remaining rows up.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> RemoveRows(int position, int number)
    {
        InvalidateCache(position, 1, int.MaxValue, int.MaxValue);
        var removed = _tree.RemoveRows(position, number);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((position, 1, position + number - 1, MaxColumn, default));
        foreach (var (r1, c1, r2, c2, v) in removed)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Removes <paramref name="number"/> columns at <paramref name="position"/>,
    /// shifting remaining columns left.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> RemoveColumns(int position, int number)
    {
        InvalidateCache(1, position, int.MaxValue, int.MaxValue);
        var removed = _tree.RemoveColumns(position, number);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((1, position, MaxRow, position + number - 1, default));
        foreach (var (r1, c1, r2, c2, v) in removed)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Shifts columns to the right of <paramref name="rect"/> rightward by the
    /// width of <paramref name="rect"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> InsertShiftRight(int startRow, int startCol, int endRow, int endCol)
    {
        InvalidateCache(startRow, startCol, endRow, int.MaxValue);
        var displaced = _tree.InsertShiftRight(startRow, startCol, endRow, endCol);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((startRow, startCol, endRow, endCol, default));
        foreach (var (r1, c1, r2, c2, v) in displaced)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Shifts rows below <paramref name="rect"/> downward by the height of
    /// <paramref name="rect"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> InsertShiftDown(int startRow, int startCol, int endRow, int endCol)
    {
        InvalidateCache(startRow, startCol, int.MaxValue, endCol);
        var displaced = _tree.InsertShiftDown(startRow, startCol, endRow, endCol);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((startRow, startCol, endRow, endCol, default));
        foreach (var (r1, c1, r2, c2, v) in displaced)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Shifts columns to the left of <paramref name="rect"/> leftward by the
    /// width of <paramref name="rect"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> RemoveShiftLeft(int startRow, int startCol, int endRow, int endCol)
    {
        InvalidateCache(startRow, startCol, endRow, endCol);
        var removed = _tree.RemoveShiftLeft(startRow, startCol, endRow, endCol);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((startRow, startCol, endRow, endCol, default));
        foreach (var (r1, c1, r2, c2, v) in removed)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    /// <summary>
    /// Shifts rows above <paramref name="rect"/> upward by the height of
    /// <paramref name="rect"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T? value)> RemoveShiftUp(int startRow, int startCol, int endRow, int endCol)
    {
        InvalidateCache(startRow, startCol, endRow, endCol);
        var removed = _tree.RemoveShiftUp(startRow, startCol, endRow, endCol);
        RebuildUsedArea();

        var undo = new List<(int, int, int, int, T?)>();
        undo.Add((startRow, startCol, endRow, endCol, default));
        foreach (var (r1, c1, r2, c2, v) in removed)
            undo.Add((r1, c1, r2, c2, v));
        return undo;
    }

    // =========================================================================
    // IEnumerable<T>
    // =========================================================================

    public IEnumerator<T> GetEnumerator() => _tree.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Enumerates all stored (startRow, startCol, endRow, endCol, value) tuples.</summary>
    public IEnumerable<(int startRow, int startCol, int endRow, int endCol, T value)> Entries() => _tree.Entries();

    // =========================================================================
    // Private – deduplication
    // =========================================================================

    private T Deduplicate(T value)
    {
        int idx = _stored.FindIndex(v => v.Equals(value));
        if (idx >= 0) return _stored[idx];
        _stored.Add(value);
        return value;
    }

    // =========================================================================
    // Private – cache management
    // =========================================================================

    private void CacheInsert((int row, int col) key, T? value)
    {
        if (value is null) return;

        // Evict oldest entry when cache is full.
        if (_cacheKeys.Count >= CacheCapacity)
        {
            var oldest = _cacheKeys[0];
            _cacheKeys.RemoveAt(0);
            _cache.Remove(oldest);
        }

        _cache[key] = value;
        _cacheKeys.Add(key);
    }

    /// <summary>Removes all cache entries whose key falls within the given rect.</summary>
    private void InvalidateCache(int r1, int c1, int r2, int c2)
    {
        var toRemove = _cacheKeys
            .Where(k => k.row >= r1 && k.row <= r2 && k.col >= c1 && k.col <= c2)
            .ToList();
        foreach (var k in toRemove)
        {
            _cache.Remove(k);
            _cacheKeys.Remove(k);
        }
    }

    // =========================================================================
    // Private – used area
    // =========================================================================

    private const int MaxRow = 1_048_576;
    private const int MaxColumn = 16_384;

    private void RegionChanged(int r1, int c1, int r2, int c2)
    {
        InvalidateCache(r1, c1, r2, c2);
        ExpandUsedArea(r1, c1, r2, c2);
    }

    private void ExpandUsedArea(int r1, int c1, int r2, int c2)
    {
        _usedR1 = Math.Min(_usedR1, r1);
        _usedC1 = Math.Min(_usedC1, c1);
        _usedR2 = Math.Max(_usedR2, r2);
        _usedC2 = Math.Max(_usedC2, c2);
    }

    private void ResetUsedArea()
    {
        _usedR1 = int.MaxValue; _usedC1 = int.MaxValue;
        _usedR2 = int.MinValue; _usedC2 = int.MinValue;
    }

    /// <summary>
    /// Recomputes the used area from scratch by scanning all tree entries.
    /// Called after row/column mutations that may shrink the used area.
    /// </summary>
    private void RebuildUsedArea()
    {
        ResetUsedArea();
        foreach (var (r1, c1, r2, c2, _) in _tree.Entries())
            ExpandUsedArea(r1, c1, r2, c2);
    }

    private bool InsideUsedArea(int row, int col)
    {
        if (_tree.Count == 0) return false;
        return row >= _usedR1 && row <= _usedR2 && col >= _usedC1 && col <= _usedC2;
    }
}
