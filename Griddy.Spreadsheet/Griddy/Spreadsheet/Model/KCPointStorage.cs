using System.Collections;
using System.Diagnostics;
using System.Text;

namespace Griddy.Spreadsheet.Model;

/// <summary>
/// A generic pointwise storage backed by a compressed sparse row (CSR) structure.
/// Ported from KDE KCells KCPointStorage (C++) by Stefan Nikolaus.
///
/// Only non-default entries are kept in memory.  Three parallel data stores
/// are maintained:
///
///   _data[i]  – the stored value
///   _cols[i]  – column index (1-based) of that value
///   _rows[r]  – starting offset into _data/_cols for row (r+1)
///
/// Entries within each row are sorted by column, enabling O(log n) lookups.
/// Row offsets are "squeezed" (trailing empty-row sentinels are removed) after
/// every mutating operation.
/// </summary>
/// <typeparam name="T">Type of the per-cell data.</typeparam>
public class KCPointStorage<T> : IEnumerable<T>
{
    private const int MaxRow    = 1_048_576;
    private const int MaxColumn = 16_384;

    // Parallel arrays – index i holds the value and its column.
    private readonly List<T>   _data = new();
    private readonly List<int> _cols = new();

    // _rows[r] = starting index in _data/_cols for row number (r + 1).
    // Only rows up to the last non-empty row are present.
    private readonly List<int> _rows = new();

    // ------------------------------------------------------------------
    // Public surface
    // ------------------------------------------------------------------

    /// <summary>Number of non-default entries in the storage.</summary>
    public int Count => _data.Count;

    /// <summary>Removes all entries.</summary>
    public void Clear()
    {
        _data.Clear();
        _cols.Clear();
        _rows.Clear();
    }

    /// <summary>
    /// Returns the value at (<paramref name="row"/>, <paramref name="col"/>),
    /// or <paramref name="defaultValue"/> when no entry exists.
    /// </summary>
    public T Lookup(int row, int col, T defaultValue = default!)
    {
        Debug.Assert(row >= 1 && row <= MaxRow);
        Debug.Assert(col >= 1 && col <= MaxColumn);

        if (row > _rows.Count)
            return defaultValue;

        int start = _rows[row - 1];
        int end   = RowEnd(row);
        int idx   = BinarySearch(start, end, col);

        return idx >= 0 ? _data[idx] : defaultValue;
    }

    /// <summary>
    /// Stores <paramref name="value"/> at (<paramref name="row"/>, <paramref name="col"/>).
    /// Returns the previous value, or <c>default</c> if the cell was empty.
    /// </summary>
    public T Insert(int row, int col, T value)
    {
        Debug.Assert(row >= 1 && row <= MaxRow);
        Debug.Assert(col >= 1 && col <= MaxColumn);

        // --- Row not yet present: append missing sentinel rows, then append data.
        if (row > _rows.Count)
        {
            int fill    = _data.Count;
            int missing = row - _rows.Count;
            for (int i = 0; i < missing; i++)
                _rows.Add(fill);

            _data.Add(value);
            _cols.Add(col);
            SqueezeRows();
            return default!;
        }

        // --- Row exists.
        int rowStart = _rows[row - 1];
        int rowEnd   = RowEnd(row);
        int lb       = LowerBound(rowStart, rowEnd, col);

        if (lb < rowEnd && _cols[lb] == col)
        {
            // Overwrite existing column entry.
            T old = _data[lb];
            _data[lb] = value;
            return old;
        }

        // Insert new entry at sorted position.
        _data.Insert(lb, value);
        _cols.Insert(lb, col);

        // Shift row offsets for all subsequent rows.
        for (int r = row; r < _rows.Count; r++)
            _rows[r]++;

        SqueezeRows();
        return default!;
    }

    /// <summary>
    /// Removes the entry at (<paramref name="row"/>, <paramref name="col"/>).
    /// Returns the removed value, or <c>default</c> if nothing was there.
    /// </summary>
    public T Take(int row, int col)
    {
        Debug.Assert(row >= 1 && row <= MaxRow);
        Debug.Assert(col >= 1 && col <= MaxColumn);

        if (row > _rows.Count)
            return default!;

        int rowStart = _rows[row - 1];
        int rowEnd   = RowEnd(row);
        int idx      = BinarySearch(rowStart, rowEnd, col);

        if (idx < 0)
            return default!;

        T old = _data[idx];
        _data.RemoveAt(idx);
        _cols.RemoveAt(idx);

        for (int r = row; r < _rows.Count; r++)
            _rows[r]--;

        SqueezeRows();
        return old;
    }

    // ------------------------------------------------------------------
    // Column operations
    // ------------------------------------------------------------------

    /// <summary>
    /// Inserts <paramref name="number"/> empty columns before column
    /// <paramref name="position"/>, shifting existing columns right.
    /// Entries that would shift beyond <see cref="MaxColumn"/> are collected
    /// and returned.
    /// </summary>
    public List<(int col, int row, T value)> InsertColumns(int position, int number)
    {
        Debug.Assert(position >= 1 && position <= MaxColumn);

        var overflow = new List<(int, int, T)>();

        for (int row = _rows.Count; row >= 1; row--)
        {
            int rowStart = _rows[row - 1];
            int rowEnd   = RowEnd(row);

            // Traverse backwards to keep indices stable during removal.
            for (int i = rowEnd - 1; i >= rowStart; i--)
            {
                int c = _cols[i];

                if (c + number > MaxColumn)
                {
                    overflow.Add((c, row, _data[i]));
                    _data.RemoveAt(i);
                    _cols.RemoveAt(i);
                    for (int r = row; r < _rows.Count; r++)
                        _rows[r]--;
                }
                else if (c >= position)
                {
                    _cols[i] = c + number;
                }
            }
        }

        SqueezeRows();
        return overflow;
    }

    /// <summary>
    /// Removes <paramref name="number"/> columns starting at
    /// <paramref name="position"/>, shifting subsequent columns left.
    /// The data from the deleted columns is returned.
    /// </summary>
    public List<(int col, int row, T value)> RemoveColumns(int position, int number)
    {
        Debug.Assert(position >= 1 && position <= MaxColumn);

        var removed = new List<(int, int, T)>();

        for (int row = _rows.Count; row >= 1; row--)
        {
            int rowStart = _rows[row - 1];
            int rowEnd   = RowEnd(row);

            for (int i = rowEnd - 1; i >= rowStart; i--)
            {
                int c = _cols[i];

                if (c >= position)
                {
                    if (c < position + number)
                    {
                        removed.Add((c, row, _data[i]));
                        _data.RemoveAt(i);
                        _cols.RemoveAt(i);
                        for (int r = row; r < _rows.Count; r++)
                            _rows[r]--;
                    }
                    else
                    {
                        _cols[i] = c - number;
                    }
                }
            }
        }

        SqueezeRows();
        return removed;
    }

    // ------------------------------------------------------------------
    // Row operations
    // ------------------------------------------------------------------

    /// <summary>
    /// Inserts <paramref name="number"/> empty rows before row
    /// <paramref name="position"/>, shifting existing rows down.
    /// Entries that would shift beyond <see cref="MaxRow"/> are returned.
    /// </summary>
    public List<(int col, int row, T value)> InsertRows(int position, int number)
    {
        Debug.Assert(position >= 1 && position <= MaxRow);

        if (position > _rows.Count)
            return new List<(int, int, T)>();

        var overflow = new List<(int, int, T)>();

        // Collect and remove data that would be pushed past MaxRow.
        int firstEvicted = MaxRow - number + 1;
        for (int row = Math.Min(_rows.Count, MaxRow); row >= firstEvicted; row--)
        {
            int rowStart = _rows[row - 1];
            int rowEnd   = RowEnd(row);
            int count    = rowEnd - rowStart;

            for (int i = rowStart; i < rowEnd; i++)
                overflow.Add((_cols[i], row, _data[i]));

            if (count > 0)
            {
                _data.RemoveRange(rowStart, count);
                _cols.RemoveRange(rowStart, count);
                for (int r = row - 1; r < _rows.Count; r++)
                    _rows[r] -= count;
            }

            _rows.RemoveAt(row - 1);
        }

        // Insert new empty-row sentinels at the target position.
        int insertAt = _rows[position - 1];
        for (int r = 0; r < number; r++)
            _rows.Insert(position - 1 + r, insertAt);

        SqueezeRows();
        return overflow;
    }

    /// <summary>
    /// Removes <paramref name="number"/> rows starting at
    /// <paramref name="position"/>, shifting subsequent rows up.
    /// The data from the deleted rows is returned.
    /// </summary>
    public List<(int col, int row, T value)> RemoveRows(int position, int number)
    {
        Debug.Assert(position >= 1 && position <= MaxRow);

        if (position > _rows.Count)
            return new List<(int, int, T)>();

        var removed = new List<(int, int, T)>();

        int last = Math.Min(position + number - 1, _rows.Count);

        for (int row = last; row >= position; row--)
        {
            int rowStart = _rows[row - 1];
            int rowEnd   = RowEnd(row);
            int count    = rowEnd - rowStart;

            for (int i = rowStart; i < rowEnd; i++)
                removed.Add((_cols[i], row, _data[i]));

            if (count > 0)
            {
                _data.RemoveRange(rowStart, count);
                _cols.RemoveRange(rowStart, count);
                for (int r = row - 1; r < _rows.Count; r++)
                    _rows[r] -= count;
            }

            _rows.RemoveAt(row - 1);
        }

        SqueezeRows();
        return removed;
    }

    // ------------------------------------------------------------------
    // Enumeration
    // ------------------------------------------------------------------

    /// <summary>
    /// Enumerates all non-default values in row-major order.
    /// </summary>
    public IEnumerator<T> GetEnumerator() => _data.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Enumerates all non-default (row, col, value) triples in row-major order.
    /// </summary>
    public IEnumerable<(int row, int col, T value)> Entries()
    {
        for (int r = 0; r < _rows.Count; r++)
        {
            int start = _rows[r];
            int end   = (r + 1 < _rows.Count) ? _rows[r + 1] : _data.Count;
            for (int i = start; i < end; i++)
                yield return (r + 1, _cols[i], _data[i]);
        }
    }

    // ------------------------------------------------------------------
    // Debug helper
    // ------------------------------------------------------------------

    /// <summary>Returns a human-readable dump of the internal state.</summary>
    public string Dump()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PointStorage  count={Count}  rows={_rows.Count}");
        foreach (var (row, col, val) in Entries())
            sb.AppendLine($"  [{row},{col}] = {val}");
        return sb.ToString();
    }

    // ------------------------------------------------------------------
    // Private helpers
    // ------------------------------------------------------------------

    /// <summary>Returns the exclusive end index of <paramref name="row"/> in _data.</summary>
    private int RowEnd(int row) =>
        (row < _rows.Count) ? _rows[row] : _data.Count;

    /// <summary>
    /// Removes trailing sentinel entries from _rows whose offset equals the
    /// total data count (i.e. empty rows at the end of the storage).
    /// </summary>
    private void SqueezeRows()
    {
        while (_rows.Count > 0 && _rows[^1] == _data.Count)
            _rows.RemoveAt(_rows.Count - 1);
    }

    /// <summary>
    /// Binary search within the slice [<paramref name="start"/>, <paramref name="end"/>).
    /// Returns the index if found, -1 otherwise.
    /// </summary>
    private int BinarySearch(int start, int end, int value)
    {
        int lo = start, hi = end - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            int c   = _cols[mid];
            if (c == value) return mid;
            if (c < value)  lo = mid + 1;
            else            hi = mid - 1;
        }
        return -1;
    }

    /// <summary>
    /// Returns the first index in [<paramref name="start"/>, <paramref name="end"/>)
    /// where _cols[index] &gt;= <paramref name="value"/> (lower-bound / insertion point).
    /// </summary>
    private int LowerBound(int start, int end, int value)
    {
        int lo = start, hi = end;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (_cols[mid] < value) lo = mid + 1;
            else                    hi = mid;
        }
        return lo;
    }
}
