using System.Collections;
using System.Text;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// A self-contained R-Tree for non-overlapping rectangular region storage in a spreadsheet.
///
/// Extends KCRTree with non-overlapping constraint enforcement.
/// When inserting a new rectangle that would overlap existing ones,
/// the overlapping regions are automatically split to maintain the constraint.
///
/// Core constraint: Stored rectangles must not have positive area overlap.
/// Edge contact (touching sides) is allowed.
///
/// Inherits all KCRTree functionality while adding overlap prevention.
/// </summary>
public sealed class NonOverlappingKCRTree<T> : IEnumerable<T>
{
    // =========================================================================
    // Spreadsheet limits
    // =========================================================================
    private const int MaxRow = 1_048_576;
    private const int MaxColumn = 16_384;

    // =========================================================================
    // R-Tree tuning
    // =========================================================================
    private const int MinEntries = 2;
    private const int MaxEntries = 8;

    // =========================================================================
    // Column/row insertion mode  (mirrors KCRTree::InsertMode)
    // =========================================================================

    /// <summary>
    /// Controls how rectangles are adjusted when columns or rows are inserted.
    /// </summary>
    public enum InsertMode
    {
        /// <summary>
        /// Shifts rectangles that start on or after the insertion position.
        /// The inserted space carries data from the column/row that previously
        /// occupied the insertion position (i.e. data is "copied current").
        /// This is the default.
        /// </summary>
        CopyCurrent = 0,

        /// <summary>
        /// Shifts rectangles that start strictly after the insertion position,
        /// so the insertion position itself inherits the preceding column/row data.
        /// </summary>
        CopyPrevious = 1,

        /// <summary>
        /// Splits rectangles at the insertion position so that the new
        /// columns/rows carry no data.
        /// </summary>
        CopyNone = 2,

        /// <summary>Alias for <see cref="CopyCurrent"/>.</summary>
        DefaultInsertMode = CopyCurrent,
    }

    // =========================================================================
    // Internal rectangle  (inclusive integer bounds)
    // =========================================================================

    private readonly struct Rect : IEquatable<Rect>
    {
        public readonly int R1, C1, R2, C2;   // row/col inclusive bounds

        public Rect(int r1, int c1, int r2, int c2)
        {
            R1 = r1; C1 = c1; R2 = r2; C2 = c2;
        }

        /// <summary>
        /// Checks if two rectangles have positive area overlap.
        /// Returns true only if there's actual intersection area (not just edge contact).
        /// </summary>
        public bool OverlapsWithArea(Rect o) =>
            R1 < o.R2 && R2 > o.R1 && C1 < o.C2 && C2 > o.C1;

        /// <summary>
        /// Standard overlap check (includes edge contact).
        /// </summary>
        public bool Overlaps(Rect o) =>
            R1 <= o.R2 && R2 >= o.R1 && C1 <= o.C2 && C2 >= o.C1;

        public bool Contains(Rect o) =>
            R1 <= o.R1 && R2 >= o.R2 && C1 <= o.C1 && C2 >= o.C2;

        public bool ContainsPoint(int row, int col) =>
            row >= R1 && row <= R2 && col >= C1 && col <= C2;

        public Rect Union(Rect o) => new(
            Math.Min(R1, o.R1), Math.Min(C1, o.C1),
            Math.Max(R2, o.R2), Math.Max(C2, o.C2));

        public long Area => (long)(R2 - R1 + 1) * (C2 - C1 + 1);
        public long Enlargement(Rect o) => Union(o).Area - Area;

        public bool Equals(Rect o) => R1 == o.R1 && C1 == o.C1 && R2 == o.R2 && C2 == o.C2;
        public override bool Equals(object? obj) => obj is Rect r && Equals(r);
        public override int GetHashCode() => HashCode.Combine(R1, C1, R2, C2);
        public override string ToString() => $"[{R1},{C1}..{R2},{C2}]";
    }

    // =========================================================================
    // Entry  (leaf payload)
    // =========================================================================

    private sealed class Entry
    {
        public Rect Bounds;
        public T Value;
        public int Id;
        public Entry(Rect b, T v, int id) { Bounds = b; Value = v; Id = id; }
    }

    // =========================================================================
    // Node
    // =========================================================================

    private sealed class Node
    {
        public Rect MBR;
        public bool IsLeaf;
        public List<Entry> Entries = new();
        public List<Node> Children = new();
        public Node? Parent;

        public Node(bool isLeaf) { IsLeaf = isLeaf; }

        public int Count => IsLeaf ? Entries.Count : Children.Count;

        public void UpdateMBR()
        {
            if (IsLeaf)
            {
                if (Entries.Count == 0) { MBR = new Rect(0, 0, 0, 0); return; }
                MBR = Entries[0].Bounds;
                for (int i = 1; i < Entries.Count; i++) MBR = MBR.Union(Entries[i].Bounds);
            }
            else
            {
                if (Children.Count == 0) { MBR = new Rect(0, 0, 0, 0); return; }
                MBR = Children[0].MBR;
                for (int i = 1; i < Children.Count; i++) MBR = MBR.Union(Children[i].MBR);
            }
        }
    }

    // =========================================================================
    // Fields
    // =========================================================================

    private Node? _root;
    private int _count;
    private int _nextId;

    // =========================================================================
    // Public API – basic operations
    // =========================================================================

    /// <summary>Number of stored regions.</summary>
    public int Count => _count;

    /// <summary>Removes all regions.</summary>
    public void Clear() { _root = null; _count = 0; _nextId = 0; }

    /// <summary>
    /// Stores <paramref name="value"/> for the given rectangle.
    /// Any existing entry with the exact same rectangle is replaced.
    /// If the new rectangle would overlap existing ones, overlapping regions are split.
    /// Pass <c>value = default</c> / <c>null</c> to only delete.
    /// </summary>
    public void Insert(int startRow, int startCol, int endRow, int endCol, T value)
    {
        var b = Clamp(startRow, startCol, endRow, endCol);
        
        // Remove exact match first
        RemoveExact(b);
        
        // Check for overlaps and split if necessary
        var allEntries = CollectAll();
        var nonOverlappingRegions = SplitOverlappingRegions(b, allEntries);
        
        // Insert all non-overlapping regions
        foreach (var region in nonOverlappingRegions)
        {
            var e = new Entry(region, value, _nextId++);
            InsertEntry(e);
            _count++;
        }
    }

    /// <summary>
    /// Removes the entry whose rectangle exactly matches the given coordinates.
    /// Returns <c>true</c> if an entry was removed.
    /// </summary>
    public bool Remove(int startRow, int startCol, int endRow, int endCol)
    {
        var b = Clamp(startRow, startCol, endRow, endCol);
        return RemoveExact(b);
    }

    /// <summary>
    /// Returns the value of the first region whose rectangle starts at
    /// (<paramref name="startRow"/>, <paramref name="startCol"/>).
    /// </summary>
    public T? GetValue(int startRow, int startCol)
    {
        var results = new List<Entry>();
        var point = new Rect(startRow, startCol, startRow, startCol);
        CollectOverlapping(_root, point, results);
        foreach (var e in results)
            if (e.Bounds.R1 == startRow && e.Bounds.C1 == startCol)
                return e.Value;
        return default;
    }

    /// <summary>
    /// Finds the region that contains the point (<paramref name="row"/>, <paramref name="col"/>)
    /// and returns the full extent plus value, or <c>null</c>.
    /// When multiple regions contain the point the one inserted last wins.
    /// </summary>
    public (int startRow, int startCol, int endRow, int endCol, T value)? QueryRegion(int row, int col)
    {
        var results = new List<Entry>();
        CollectContaining(_root, row, col, results);
        if (results.Count == 0) return null;
        // last-inserted wins (highest Id)
        var best = results[0];
        for (int i = 1; i < results.Count; i++)
            if (results[i].Id > best.Id) best = results[i];
        return (best.Bounds.R1, best.Bounds.C1, best.Bounds.R2, best.Bounds.C2, best.Value);
    }

    /// <summary>
    /// Returns all regions that intersect the given rectangle.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> Intersects(int startRow, int startCol, int endRow, int endCol)
    {
        var b = Clamp(startRow, startCol, endRow, endCol);
        var entries = new List<Entry>();
        CollectOverlapping(_root, b, entries);
        return entries.Select(e =>
            (e.Bounds.R1, e.Bounds.C1, e.Bounds.R2, e.Bounds.C2, e.Value)).ToList();
    }

    /// <summary>
    /// Returns all regions that are entirely contained within the given rectangle.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> ContainedIn(int startRow, int startCol, int endRow, int endCol)
    {
        var b = Clamp(startRow, startCol, endRow, endCol);
        var entries = new List<Entry>();
        CollectContainedIn(_root, b, entries);
        return entries.Select(e =>
            (e.Bounds.R1, e.Bounds.C1, e.Bounds.R2, e.Bounds.C2, e.Value)).ToList();
    }

    // =========================================================================
    // Public API – row operations
    // =========================================================================

    /// <summary>
    /// Inserts <paramref name="number"/> rows at <paramref name="position"/>.
    /// Rectangles are extended or shifted according to <paramref name="mode"/>.
    /// Returns the rectangle/value pairs that were pushed beyond <see cref="MaxRow"/>.
    /// Maintains non-overlapping constraint after transformation.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> InsertRows(int position, int number, InsertMode mode = InsertMode.DefaultInsertMode)
    {
        var overflow = new List<(int, int, int, int, T)>();
        var all = CollectAll();
        var toAppend = new List<Entry>();

        for (int ei = 0; ei < all.Count; ei++)
        {
            var e = all[ei];
            var b = e.Bounds;

            // Determine the boundary for shifting depending on mode.
            int shiftFrom = (mode == InsertMode.CopyPrevious) ? b.R1 + 1 : b.R1;

            if (b.R2 < position)
            {
                // Rectangle is entirely above the insertion point – unchanged.
                continue;
            }

            if (shiftFrom > position || (mode == InsertMode.CopyNone && b.R1 >= position))
            {
                // Entire rectangle is at or below the insertion row – shift down.
                int newR1 = b.R1 + number;
                int newR2 = b.R2 + number;
                if (newR1 > MaxRow)
                {
                    overflow.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                    e.Bounds = new Rect(-1, -1, -1, -1); // mark for removal
                }
                else
                {
                    e.Bounds = new Rect(newR1, b.C1, Math.Min(newR2, MaxRow), b.C2);
                }
            }
            else if (mode == InsertMode.CopyNone && b.R1 < position && b.R2 >= position)
            {
                // Rectangle straddles insertion – split into two.
                // Upper part stays, lower part is shifted.
                int newR2Upper = position - 1;
                int newR1Lower = position + number;
                int newR2Lower = b.R2 + number;

                e.Bounds = new Rect(b.R1, b.C1, newR2Upper, b.C2);

                if (newR1Lower <= MaxRow)
                {
                    // Defer to toAppend so we don't mutate 'all' while iterating.
                    var lower = new Entry(
                        new Rect(newR1Lower, b.C1, Math.Min(newR2Lower, MaxRow), b.C2),
                        e.Value, _nextId++);
                    toAppend.Add(lower);
                    _count++;
                }
            }
            else
            {
                // Rectangle starts above and ends at or below insertion – extend downward.
                int newR2 = b.R2 + number;
                e.Bounds = new Rect(b.R1, b.C1, Math.Min(newR2, MaxRow), b.C2);
            }
        }

        all.AddRange(toAppend);
        RebuildTree(all);
        return overflow;
    }

    /// <summary>
    /// Removes <paramref name="number"/> rows at <paramref name="position"/>.
    /// Shrinks or shifts rectangles accordingly.
    /// Returns the data that fell inside the removed rows.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> RemoveRows(int position, int number)
    {
        var removed = new List<(int, int, int, int, T)>();
        var all = CollectAll();
        int last = position + number - 1;

        foreach (var e in all)
        {
            var b = e.Bounds;

            if (b.R2 < position)
            {
                // Entirely above removed range – unchanged.
                continue;
            }

            if (b.R1 > last)
            {
                // Entirely below removed range – shift up.
                e.Bounds = new Rect(b.R1 - number, b.C1, b.R2 - number, b.C2);
                continue;
            }

            // Overlaps the removed range.
            if (b.R1 >= position && b.R2 <= last)
            {
                // Entirely within removed rows.
                removed.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                e.Bounds = new Rect(-1, -1, -1, -1); // mark for removal
                continue;
            }

            if (b.R1 < position && b.R2 > last)
            {
                // Straddles entirely – shrink.
                e.Bounds = new Rect(b.R1, b.C1, b.R2 - number, b.C2);
                continue;
            }

            if (b.R1 >= position)
            {
                // Top is inside removed range, bottom is below – shift & clip top.
                int newR1 = position;
                int newR2 = b.R2 - number;
                e.Bounds = new Rect(newR1, b.C1, newR2, b.C2);
            }
            else
            {
                // Top is above, bottom is inside removed range – clip bottom.
                e.Bounds = new Rect(b.R1, b.C1, position - 1, b.C2);
            }
        }

        RebuildTree(all);
        return removed;
    }

    // =========================================================================
    // Public API – column operations
    // =========================================================================

    /// <summary>
    /// Inserts <paramref name="number"/> columns at <paramref name="position"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> InsertColumns(int position, int number, InsertMode mode = InsertMode.DefaultInsertMode)
    {
        var overflow = new List<(int, int, int, int, T)>();
        var all = CollectAll();
        var toAppend = new List<Entry>();

        for (int ei = 0; ei < all.Count; ei++)
        {
            var e = all[ei];
            var b = e.Bounds;
            int shiftFrom = (mode == InsertMode.CopyPrevious) ? b.C1 + 1 : b.C1;

            if (b.C2 < position) continue;

            if (shiftFrom > position || (mode == InsertMode.CopyNone && b.C1 >= position))
            {
                int newC1 = b.C1 + number;
                int newC2 = b.C2 + number;
                if (newC1 > MaxColumn)
                {
                    overflow.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                    e.Bounds = new Rect(-1, -1, -1, -1);
                }
                else
                {
                    e.Bounds = new Rect(b.R1, newC1, b.R2, Math.Min(newC2, MaxColumn));
                }
            }
            else if (mode == InsertMode.CopyNone && b.C1 < position && b.C2 >= position)
            {
                e.Bounds = new Rect(b.R1, b.C1, b.R2, position - 1);
                int newC1Lower = position + number;
                int newC2Lower = b.C2 + number;
                if (newC1Lower <= MaxColumn)
                {
                    var right = new Entry(
                        new Rect(b.R1, newC1Lower, b.R2, Math.Min(newC2Lower, MaxColumn)),
                        e.Value, _nextId++);
                    toAppend.Add(right);
                    _count++;
                }
            }
            else
            {
                int newC2 = b.C2 + number;
                e.Bounds = new Rect(b.R1, b.C1, b.R2, Math.Min(newC2, MaxColumn));
            }
        }

        all.AddRange(toAppend);
        RebuildTree(all);
        return overflow;
    }

    /// <summary>
    /// Removes <paramref name="number"/> columns at <paramref name="position"/>.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> RemoveColumns(int position, int number)
    {
        var removed = new List<(int, int, int, int, T)>();
        var all = CollectAll();
        int last = position + number - 1;

        foreach (var e in all)
        {
            var b = e.Bounds;
            if (b.C2 < position) continue;

            if (b.C1 > last)
            {
                e.Bounds = new Rect(b.R1, b.C1 - number, b.R2, b.C2 - number);
                continue;
            }

            if (b.C1 >= position && b.C2 <= last)
            {
                removed.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                e.Bounds = new Rect(-1, -1, -1, -1);
                continue;
            }

            if (b.C1 < position && b.C2 > last)
            {
                e.Bounds = new Rect(b.R1, b.C1, b.R2, b.C2 - number);
                continue;
            }

            if (b.C1 >= position)
            {
                e.Bounds = new Rect(b.R1, position, b.R2, b.C2 - number);
            }
            else
            {
                e.Bounds = new Rect(b.R1, b.C1, b.R2, position - 1);
            }
        }

        RebuildTree(all);
        return removed;
    }

    // =========================================================================
    // Public API – single-rect shift operations
    // =========================================================================

    /// <summary>
    /// Shifts cells to the right of <paramref name="rect"/> rightward by the
    /// width of <paramref name="rect"/>, affecting only rows inside the rect.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> InsertShiftRight(int startRow, int startCol, int endRow, int endCol,
                         InsertMode mode = InsertMode.DefaultInsertMode)
    {
        int width = endCol - startCol + 1;
        var overflow = new List<(int, int, int, int, T)>();
        var all = CollectAll();

        foreach (var e in all)
        {
            var b = e.Bounds;
            // Only affect rows that overlap the rect's row range.
            if (b.R2 < startRow || b.R1 > endRow) continue;

            int shiftFrom = (mode == InsertMode.CopyPrevious) ? startCol + 1 : startCol;

            if (b.C1 >= shiftFrom)
            {
                int newC1 = b.C1 + width;
                int newC2 = b.C2 + width;
                if (newC1 > MaxColumn)
                {
                    overflow.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                    e.Bounds = new Rect(-1, -1, -1, -1);
                }
                else
                {
                    e.Bounds = new Rect(b.R1, newC1, b.R2, Math.Min(newC2, MaxColumn));
                }
            }
            else if (b.C2 >= shiftFrom && mode != InsertMode.CopyNone)
            {
                e.Bounds = new Rect(b.R1, b.C1, b.R2, Math.Min(b.C2 + width, MaxColumn));
            }
        }

        RebuildTree(all);
        return overflow;
    }

    /// <summary>
    /// Shifts cells below <paramref name="rect"/> downward by the height of
    /// <paramref name="rect"/>, affecting only columns inside the rect.
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> InsertShiftDown(int startRow, int startCol, int endRow, int endCol,
                        InsertMode mode = InsertMode.DefaultInsertMode)
    {
        int height = endRow - startRow + 1;
        var overflow = new List<(int, int, int, int, T)>();
        var all = CollectAll();

        foreach (var e in all)
        {
            var b = e.Bounds;
            if (b.C2 < startCol || b.C1 > endCol) continue;

            int shiftFrom = (mode == InsertMode.CopyPrevious) ? startRow + 1 : startRow;

            if (b.R1 >= shiftFrom)
            {
                int newR1 = b.R1 + height;
                int newR2 = b.R2 + height;
                if (newR1 > MaxRow)
                {
                    overflow.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                    e.Bounds = new Rect(-1, -1, -1, -1);
                }
                else
                {
                    e.Bounds = new Rect(newR1, b.C1, Math.Min(newR2, MaxRow), b.C2);
                }
            }
            else if (b.R2 >= shiftFrom && mode != InsertMode.CopyNone)
            {
                e.Bounds = new Rect(b.R1, b.C1, Math.Min(b.R2 + height, MaxRow), b.C2);
            }
        }

        RebuildTree(all);
        return overflow;
    }

    /// <summary>
    /// Shifts cells to the left of <paramref name="rect"/> leftward (delete shift).
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> RemoveShiftLeft(int startRow, int startCol, int endRow, int endCol)
    {
        int width = endCol - startCol + 1;
        var removed = new List<(int, int, int, int, T)>();
        var all = CollectAll();

        foreach (var e in all)
        {
            var b = e.Bounds;
            if (b.R2 < startRow || b.R1 > endRow) continue;

            if (b.C1 >= startCol && b.C2 <= endCol)
            {
                removed.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                e.Bounds = new Rect(-1, -1, -1, -1);
            }
            else if (b.C1 > endCol)
            {
                e.Bounds = new Rect(b.R1, b.C1 - width, b.R2, b.C2 - width);
            }
            else if (b.C2 >= startCol)
            {
                e.Bounds = new Rect(b.R1, b.C1, b.R2, Math.Max(b.C2 - width, startCol - 1));
            }
        }

        RebuildTree(all);
        return removed;
    }

    /// <summary>
    /// Shifts cells above <paramref name="rect"/> upward (delete shift).
    /// </summary>
    public List<(int startRow, int startCol, int endRow, int endCol, T value)> RemoveShiftUp(int startRow, int startCol, int endRow, int endCol)
    {
        int height = endRow - startRow + 1;
        var removed = new List<(int, int, int, int, T)>();
        var all = CollectAll();

        foreach (var e in all)
        {
            var b = e.Bounds;
            if (b.C2 < startCol || b.C1 > endCol) continue;

            if (b.R1 >= startRow && b.R2 <= endRow)
            {
                removed.Add((b.R1, b.C1, b.R2, b.C2, e.Value));
                e.Bounds = new Rect(-1, -1, -1, -1);
            }
            else if (b.R1 > endRow)
            {
                e.Bounds = new Rect(b.R1 - height, b.C1, b.R2 - height, b.C2);
            }
            else if (b.R2 >= startRow)
            {
                e.Bounds = new Rect(b.R1, b.C1, Math.Max(b.R2 - height, startRow - 1), b.C2);
            }
        }

        RebuildTree(all);
        return removed;
    }

    // =========================================================================
    // IEnumerable<T>
    // =========================================================================

    public IEnumerator<T> GetEnumerator() => CollectAll().Select(e => e.Value).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Enumerates all stored (startRow, startCol, endRow, endCol, value) tuples.</summary>
    public IEnumerable<(int startRow, int startCol, int endRow, int endCol, T value)> Entries() => CollectAll().Select(e => (e.Bounds.R1, e.Bounds.C1, e.Bounds.R2, e.Bounds.C2, e.Value));

    // =========================================================================
    // Debug
    // =========================================================================

    public string Dump()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"NonOverlappingKCRTree  count={Count}");
        foreach (var (r1, c1, r2, c2, v) in Entries())
            sb.AppendLine($"  [{r1},{c1}..{r2},{c2}] = {v}");
        return sb.ToString();
    }

    // =========================================================================
    // Non-overlapping specific methods
    // =========================================================================

    /// <summary>
    /// Splits a new rectangle against existing entries to ensure no area overlap.
    /// Returns list of non-overlapping regions that cover the original rectangle.
    /// </summary>
    private List<Rect> SplitOverlappingRegions(Rect newRect, List<Entry> existingEntries)
    {
        var result = new List<Rect> { newRect };
        
        foreach (var existing in existingEntries)
        {
            var existingRect = existing.Bounds;
            
            // Skip if no area overlap
            if (!newRect.OverlapsWithArea(existingRect))
                continue;
                
            // Process each region in result against the existing rectangle
            var newResult = new List<Rect>();
            foreach (var region in result)
            {
                // Skip if no area overlap with current region
                if (!region.OverlapsWithArea(existingRect))
                {
                    newResult.Add(region);
                    continue;
                }
                
                // Split the region around the existing rectangle
                var splits = SplitRegionByRectangle(region, existingRect);
                newResult.AddRange(splits);
            }
            result = newResult;
        }
        
        return result.Where(r => r.R1 <= r.R2 && r.C1 <= r.C2).ToList();
    }

    /// <summary>
    /// Splits a region by subtracting another rectangle from it.
    /// Returns up to 4 non-overlapping rectangles that cover the original region minus the subtracted area.
    /// </summary>
    private List<Rect> SplitRegionByRectangle(Rect region, Rect subtract)
    {
        var result = new List<Rect>();
        
        // Check if there's actual area overlap
        if (!region.OverlapsWithArea(subtract))
        {
            result.Add(region);
            return result;
        }
        
        int r1 = region.R1, c1 = region.C1, r2 = region.R2, c2 = region.C2;
        int sr1 = subtract.R1, sc1 = subtract.C1, sr2 = subtract.R2, sc2 = subtract.C2;
        
        // Left part (if exists)
        if (c1 < sc1)
            result.Add(new Rect(r1, c1, r2, Math.Min(sc1 - 1, c2)));
            
        // Right part (if exists)
        if (c2 > sc2)
            result.Add(new Rect(r1, Math.Max(sc2 + 1, c1), r2, c2));
            
        // Top part (if exists) - only in the horizontal overlap region
        if (r1 < sr1)
            result.Add(new Rect(r1, Math.Max(c1, sc1), Math.Min(sr1 - 1, r2), Math.Min(c2, sc2)));
            
        // Bottom part (if exists) - only in the horizontal overlap region
        if (r2 > sr2)
            result.Add(new Rect(Math.Max(sr2 + 1, r1), Math.Max(c1, sc1), r2, Math.Min(c2, sc2)));
            
        return result.Where(r => r.R1 <= r.R2 && r.C1 <= r.C2).ToList();
    }

    // =========================================================================
    // R-Tree internals (same as KCRTree)
    // =========================================================================

    // --- Insert one entry into the tree.
    private void InsertEntry(Entry e)
    {
        if (_root == null)
        {
            _root = new Node(true);
        }

        var leaf = ChooseLeaf(_root, e.Bounds);
        leaf.Entries.Add(e);
        leaf.UpdateMBR();
        PropagateUp(leaf);

        if (leaf.Count > MaxEntries)
        {
            var (n1, n2) = SplitLeaf(leaf);
            GrowTree(n1, n2, leaf);
        }
    }

    // --- Walk down to the best leaf.
    private static Node ChooseLeaf(Node node, Rect b)
    {
        while (!node.IsLeaf)
        {
            Node best = node.Children[0];
            long bestEnl = best.MBR.Enlargement(b);
            long bestArea = best.MBR.Area;

            for (int i = 1; i < node.Children.Count; i++)
            {
                var c = node.Children[i];
                long enl = c.MBR.Enlargement(b);
                if (enl < bestEnl || (enl == bestEnl && c.MBR.Area < bestArea))
                {
                    best = c;
                    bestEnl = enl;
                    bestArea = c.MBR.Area;
                }
            }
            node = best;
        }
        return node;
    }

    // --- Propagate MBR updates up to root.
    private static void PropagateUp(Node node)
    {
        var cur = node.Parent;
        while (cur != null)
        {
            cur.UpdateMBR();
            cur = cur.Parent;
        }
    }

    // --- Split an over-full leaf using linear split heuristic.
    private static (Node left, Node right) SplitLeaf(Node leaf)
    {
        var entries = leaf.Entries;
        var (seed1, seed2) = PickSeeds(entries);

        var left = new Node(true) { Parent = leaf.Parent };
        var right = new Node(true) { Parent = leaf.Parent };

        left.Entries.Add(entries[seed1]);
        right.Entries.Add(entries[seed2]);

        var remaining = entries
            .Select((e, i) => (e, i))
            .Where(x => x.i != seed1 && x.i != seed2)
            .Select(x => x.e)
            .ToList();

        foreach (var e in remaining)
        {
            // Assign to whichever group enlarges less (tie-break: smaller area).
            left.UpdateMBR();
            right.UpdateMBR();
            long enlL = left.MBR.Enlargement(e.Bounds);
            long enlR = right.MBR.Enlargement(e.Bounds);
            if (enlL < enlR || (enlL == enlR && left.MBR.Area <= right.MBR.Area))
                left.Entries.Add(e);
            else
                right.Entries.Add(e);
        }

        left.UpdateMBR();
        right.UpdateMBR();
        return (left, right);
    }

    // --- Pick the two seeds furthest apart (linear heuristic).
    private static (int, int) PickSeeds(List<Entry> entries)
    {
        int s1 = 0, s2 = 1;
        long maxWaste = long.MinValue;

        for (int i = 0; i < entries.Count; i++)
            for (int j = i + 1; j < entries.Count; j++)
            {
                var combined = entries[i].Bounds.Union(entries[j].Bounds);
                long waste = combined.Area - entries[i].Bounds.Area - entries[j].Bounds.Area;
                if (waste > maxWaste) { maxWaste = waste; s1 = i; s2 = j; }
            }
        return (s1, s2);
    }

    // --- Grow the tree height when root overflows.
    private void GrowTree(Node n1, Node n2, Node oldLeaf)
    {
        if (oldLeaf == _root)
        {
            _root = new Node(false);
            _root.Children.Add(n1);
            _root.Children.Add(n2);
            n1.Parent = _root;
            n2.Parent = _root;
            _root.UpdateMBR();
            return;
        }

        var parent = oldLeaf.Parent!;
        parent.Children.Remove(oldLeaf);
        parent.Children.Add(n1);
        parent.Children.Add(n2);
        n1.Parent = parent;
        n2.Parent = parent;
        parent.UpdateMBR();
        PropagateUp(parent);

        if (parent.Count > MaxEntries)
        {
            // Split internal node.
            var (p1, p2) = SplitInternal(parent);
            GrowTree(p1, p2, parent);
        }
    }

    // --- Split an over-full internal node.
    private static (Node left, Node right) SplitInternal(Node node)
    {
        var children = node.Children;

        // Pick seeds by max waste.
        int s1 = 0, s2 = 1;
        long maxWaste = long.MinValue;
        for (int i = 0; i < children.Count; i++)
            for (int j = i + 1; j < children.Count; j++)
            {
                var combined = children[i].MBR.Union(children[j].MBR);
                long waste = combined.Area - children[i].MBR.Area - children[j].MBR.Area;
                if (waste > maxWaste) { maxWaste = waste; s1 = i; s2 = j; }
            }

        var left = new Node(false) { Parent = node.Parent };
        var right = new Node(false) { Parent = node.Parent };

        left.Children.Add(children[s1]);
        right.Children.Add(children[s2]);
        children[s1].Parent = left;
        children[s2].Parent = right;

        var remaining = children
            .Select((c, i) => (c, i))
            .Where(x => x.i != s1 && x.i != s2)
            .Select(x => x.c)
            .ToList();

        foreach (var c in remaining)
        {
            left.UpdateMBR();
            right.UpdateMBR();
            long enlL = left.MBR.Enlargement(c.MBR);
            long enlR = right.MBR.Enlargement(c.MBR);
            if (enlL < enlR || (enlL == enlR && left.MBR.Area <= right.MBR.Area))
            {
                left.Children.Add(c);
                c.Parent = left;
            }
            else
            {
                right.Children.Add(c);
                c.Parent = right;
            }
        }

        left.UpdateMBR();
        right.UpdateMBR();
        return (left, right);
    }

    // --- Remove entry with exact bounds match.
    private bool RemoveExact(Rect b)
    {
        var all = CollectAll();
        int before = all.Count;
        var keep = all.Where(e => !e.Bounds.Equals(b)).ToList();
        if (keep.Count == before) return false;
        _count -= (before - keep.Count);
        RebuildFromList(keep);
        return true;
    }

    // --- Collect all leaf entries.
    private List<Entry> CollectAll()
    {
        var result = new List<Entry>(_count);
        CollectAll(_root, result);
        return result;
    }

    private static void CollectAll(Node? node, List<Entry> result)
    {
        if (node == null) return;
        if (node.IsLeaf) { result.AddRange(node.Entries); return; }
        foreach (var c in node.Children) CollectAll(c, result);
    }

    // --- Collect entries whose MBR overlaps the query rect.
    private static void CollectOverlapping(Node? node, Rect q, List<Entry> result)
    {
        if (node == null) return;
        if (!node.MBR.Overlaps(q) && node != GetRoot(node)) return;

        if (node.IsLeaf)
        {
            foreach (var e in node.Entries)
                if (e.Bounds.Overlaps(q)) result.Add(e);
            return;
        }
        foreach (var c in node.Children)
            if (c.MBR.Overlaps(q)) CollectOverlapping(c, q, result);
    }

    private static Node GetRoot(Node n)
    {
        while (n.Parent != null) n = n.Parent;
        return n;
    }

    // --- Collect entries that contain the given point.
    private static void CollectContaining(Node? node, int row, int col, List<Entry> result)
    {
        if (node == null) return;
        if (!node.MBR.ContainsPoint(row, col)) return;

        if (node.IsLeaf)
        {
            foreach (var e in node.Entries)
                if (e.Bounds.ContainsPoint(row, col)) result.Add(e);
            return;
        }
        foreach (var c in node.Children)
            CollectContaining(c, row, col, result);
    }

    // --- Collect entries fully inside the query rect.
    private static void CollectContainedIn(Node? node, Rect q, List<Entry> result)
    {
        if (node == null) return;
        if (!node.MBR.Overlaps(q)) return;

        if (node.IsLeaf)
        {
            foreach (var e in node.Entries)
                if (q.Contains(e.Bounds)) result.Add(e);
            return;
        }
        foreach (var c in node.Children)
            CollectContainedIn(c, q, result);
    }

    // --- Rebuild tree from a mutated entry list (after row/col operations).
    private void RebuildTree(List<Entry> entries)
    {
        var valid = entries.Where(e => e.Bounds.R1 >= 1).ToList();
        _count = valid.Count;
        RebuildFromList(valid);
    }

    private void RebuildFromList(List<Entry> entries)
    {
        _root = null;
        foreach (var e in entries) InsertEntry(e);
    }

    // --- Clamp rectangle to spreadsheet limits.
    private static Rect Clamp(int r1, int c1, int r2, int c2) => new(
        Math.Clamp(r1, 1, MaxRow),
        Math.Clamp(c1, 1, MaxColumn),
        Math.Clamp(r2, 1, MaxRow),
        Math.Clamp(c2, 1, MaxColumn));

    // --- Ensure MBR is updated on a freshly loaded/constructed node.
    private static void UpdateMBRChain(Node? node)
    {
        if (node == null) return;
        node.UpdateMBR();
        UpdateMBRChain(node.Parent);
    }
}