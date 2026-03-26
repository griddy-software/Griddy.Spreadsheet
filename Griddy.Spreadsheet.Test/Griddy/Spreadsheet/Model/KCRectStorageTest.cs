using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Test.Model;

[TestFixture]
public class KCRectStorageTest
{
    private KCRectStorage<string> _storage = null!;

    [SetUp]
    public void Setup() => _storage = new KCRectStorage<string>();

    // -------------------------------------------------------------------------
    // Count / Clear / UsedArea
    // -------------------------------------------------------------------------
    #region Count, Clear, UsedArea

    [Test]
    public void Count_InitiallyZero()
    {
        Assert.That(_storage.Count, Is.EqualTo(0));
    }

    [Test]
    public void UsedArea_EmptyStorage_ReturnsNull()
    {
        Assert.That(_storage.UsedArea, Is.Null);
    }

    [Test]
    public void Clear_ResetsEverything()
    {
        _storage.Insert(1, 1, 5, 5, "X");
        _storage.Clear();

        Assert.That(_storage.Count,   Is.EqualTo(0));
        Assert.That(_storage.UsedArea, Is.Null);
        Assert.That(_storage.Contains(3, 3), Is.Null);
    }

    [Test]
    public void UsedArea_UpdatedAfterInsert()
    {
        _storage.Insert(2, 3, 6, 8, "A");
        var ua = _storage.UsedArea;

        Assert.That(ua,               Is.Not.Null);
        Assert.That(ua!.Value.startRow, Is.EqualTo(2));
        Assert.That(ua.Value.startCol,  Is.EqualTo(3));
        Assert.That(ua.Value.endRow,    Is.EqualTo(6));
        Assert.That(ua.Value.endCol,    Is.EqualTo(8));
    }

    [Test]
    public void UsedArea_ExpandsWithMultipleInserts()
    {
        _storage.Insert(5, 5, 8, 8, "A");
        _storage.Insert(1, 1, 3, 3, "B");

        var ua = _storage.UsedArea!.Value;
        Assert.That(ua.startRow, Is.EqualTo(1));
        Assert.That(ua.startCol, Is.EqualTo(1));
        Assert.That(ua.endRow,   Is.EqualTo(8));
        Assert.That(ua.endCol,   Is.EqualTo(8));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Insert / Contains
    // -------------------------------------------------------------------------
    #region Insert and Contains

    [Test]
    public void Contains_PointInsideRegion_ReturnsValue()
    {
        _storage.Insert(2, 3, 6, 9, "Hello");
        Assert.That(_storage.Contains(4, 6), Is.EqualTo("Hello"));
    }

    [Test]
    public void Contains_PointOutsideRegion_ReturnsNull()
    {
        _storage.Insert(2, 3, 6, 9, "Hello");
        Assert.That(_storage.Contains(7, 6), Is.Null);
        Assert.That(_storage.Contains(4, 1), Is.Null);
    }

    [Test]
    public void Contains_PointAtCorner_ReturnsValue()
    {
        _storage.Insert(1, 1, 5, 5, "Corner");
        Assert.That(_storage.Contains(1, 1), Is.EqualTo("Corner"));
        Assert.That(_storage.Contains(5, 5), Is.EqualTo("Corner"));
        Assert.That(_storage.Contains(6, 5), Is.Null);
    }

    [Test]
    public void Contains_CachesResult_SecondCallFast()
    {
        _storage.Insert(1, 1, 10, 10, "Cached");
        // First call populates cache.
        Assert.That(_storage.Contains(5, 5), Is.EqualTo("Cached"));
        // Second call should hit cache and still return correct value.
        Assert.That(_storage.Contains(5, 5), Is.EqualTo("Cached"));
    }

    [Test]
    public void Insert_SameValue_Deduplicated()
    {
        // Inserting the same logical value twice should keep Count == 2
        // (two separate regions) but share the stored instance.
        _storage.Insert(1, 1, 2, 2, "Shared");
        _storage.Insert(5, 5, 6, 6, "Shared");

        Assert.That(_storage.Count, Is.EqualTo(2));
        Assert.That(_storage.Contains(1, 1), Is.EqualTo("Shared"));
        Assert.That(_storage.Contains(5, 5), Is.EqualTo("Shared"));
    }

    [Test]
    public void Insert_MultipleRegions_AllRetrievable()
    {
        var regions = new (int, int, int, int)[]
        {
            (1, 1, 2, 2),
            (5, 5, 7, 7),
            (10, 10, 15, 15),
        };
        _storage.Insert(regions, "Batch");

        Assert.That(_storage.Count, Is.EqualTo(3));
        Assert.That(_storage.Contains(1, 1),   Is.EqualTo("Batch"));
        Assert.That(_storage.Contains(6, 6),   Is.EqualTo("Batch"));
        Assert.That(_storage.Contains(12, 12), Is.EqualTo("Batch"));
    }

    [Test]
    public void Insert_OverwriteSameRect_ReplacesEntry()
    {
        _storage.Insert(1, 1, 5, 5, "Old");
        _storage.Insert(1, 1, 5, 5, "New");

        Assert.That(_storage.Count,          Is.EqualTo(1));
        Assert.That(_storage.Contains(3, 3), Is.EqualTo("New"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // ContainedPair / IntersectingPairs
    // -------------------------------------------------------------------------
    #region ContainedPair and IntersectingPairs

    [Test]
    public void ContainedPair_ReturnsFullExtent()
    {
        _storage.Insert(2, 3, 8, 9, "Extent");
        var pair = _storage.ContainedPair(4, 5);

        Assert.That(pair,                Is.Not.Null);
        Assert.That(pair!.Value.startRow, Is.EqualTo(2));
        Assert.That(pair.Value.startCol,  Is.EqualTo(3));
        Assert.That(pair.Value.endRow,    Is.EqualTo(8));
        Assert.That(pair.Value.endCol,    Is.EqualTo(9));
        Assert.That(pair.Value.value,     Is.EqualTo("Extent"));
    }

    [Test]
    public void ContainedPair_OutsideRegion_ReturnsNull()
    {
        _storage.Insert(2, 2, 4, 4, "X");
        Assert.That(_storage.ContainedPair(10, 10), Is.Null);
    }

    [Test]
    public void IntersectingPairs_OverlappingQuery_ReturnsMatches()
    {
        _storage.Insert(1, 1, 5, 5, "A");
        _storage.Insert(4, 4, 8, 8, "B");
        _storage.Insert(10, 10, 12, 12, "C");

        var hits = _storage.IntersectingPairs(3, 3, 6, 6);
        Assert.That(hits.Count, Is.EqualTo(2));
        Assert.That(hits.Select(h => h.value), Is.EquivalentTo(new[] { "A", "B" }));
    }

    [Test]
    public void IntersectingPairs_NoOverlap_ReturnsEmpty()
    {
        _storage.Insert(1, 1, 3, 3, "Z");
        Assert.That(_storage.IntersectingPairs(5, 5, 8, 8), Is.Empty);
    }

    #endregion

    // -------------------------------------------------------------------------
    // UndoData
    // -------------------------------------------------------------------------
    #region UndoData

    [Test]
    public void UndoData_EmptyStorage_ReturnsSentinelOnly()
    {
        var undo = _storage.UndoData(1, 1, 5, 5);
        Assert.That(undo.Count, Is.EqualTo(1));
        Assert.That(undo[0].value, Is.Null);
    }

    [Test]
    public void UndoData_WithIntersectingRegion_ReturnsSentinelAndClipped()
    {
        _storage.Insert(1, 1, 10, 10, "Big");

        var undo = _storage.UndoData(3, 3, 7, 7);
        Assert.That(undo.Count, Is.EqualTo(2));
        // First entry is the sentinel (default value).
        Assert.That(undo[0].value, Is.Null);
        // Second entry is clipped to the query rect.
        var clipped = undo[1];
        Assert.That(clipped.startRow, Is.EqualTo(3));
        Assert.That(clipped.startCol, Is.EqualTo(3));
        Assert.That(clipped.endRow,   Is.EqualTo(7));
        Assert.That(clipped.endCol,   Is.EqualTo(7));
        Assert.That(clipped.value,    Is.EqualTo("Big"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertRows / RemoveRows
    // -------------------------------------------------------------------------
    #region Row operations

    [Test]
    public void InsertRows_ShiftsRegionDown()
    {
        _storage.Insert(5, 1, 8, 10, "Data");
        _storage.InsertRows(3, 2);

        // row 5 → 7
        Assert.That(_storage.Contains(7, 5), Is.EqualTo("Data"));
        Assert.That(_storage.Contains(5, 5), Is.Null);
    }

    [Test]
    public void InsertRows_CacheInvalidated()
    {
        _storage.Insert(5, 1, 8, 10, "Data");
        // Warm cache.
        _ = _storage.Contains(6, 5);
        _storage.InsertRows(3, 2);

        // After shift, the old cache entry for row 6 should be gone.
        // Row 6 now contains nothing (it's in the inserted empty rows).
        Assert.That(_storage.Contains(6, 5), Is.Null);
    }

    [Test]
    public void InsertRows_ReturnsUndoDataWithSentinel()
    {
        _storage.Insert(1, 1, 5, 5, "A");
        var undo = _storage.InsertRows(3, 2);

        // First entry is sentinel.
        Assert.That(undo[0].value, Is.Null);
    }

    [Test]
    public void RemoveRows_ShiftsRegionUp()
    {
        _storage.Insert(8, 1, 10, 5, "Below");
        _storage.RemoveRows(3, 2);

        // row 8 → 6
        Assert.That(_storage.Contains(6, 3), Is.EqualTo("Below"));
    }

    [Test]
    public void RemoveRows_DeletesRegionInsideRemovedRange()
    {
        _storage.Insert(4, 1, 6, 5, "Inside");
        var undo = _storage.RemoveRows(3, 5); // rows 3-7 deleted

        Assert.That(_storage.Count, Is.EqualTo(0));
        // Undo data contains removed entry.
        Assert.That(undo.Any(u => u.value != null && u.value.Equals("Inside")), Is.True);
    }

    [Test]
    public void RemoveRows_UsedAreaRebuildCorrectly()
    {
        _storage.Insert(1, 1, 3, 3, "Top");
        _storage.Insert(8, 1, 10, 3, "Bottom");
        _storage.RemoveRows(8, 3); // remove "Bottom" rows

        var ua = _storage.UsedArea!.Value;
        Assert.That(ua.endRow, Is.EqualTo(3));  // used area shrunk
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertColumns / RemoveColumns
    // -------------------------------------------------------------------------
    #region Column operations

    [Test]
    public void InsertColumns_ShiftsRegionRight()
    {
        _storage.Insert(1, 5, 3, 8, "Cols");
        _storage.InsertColumns(3, 2);

        // col 5 → 7
        Assert.That(_storage.Contains(2, 7), Is.EqualTo("Cols"));
        Assert.That(_storage.Contains(2, 5), Is.Null);
    }

    [Test]
    public void RemoveColumns_ShiftsRegionLeft()
    {
        _storage.Insert(1, 8, 3, 10, "RightCols");
        _storage.RemoveColumns(3, 3);

        // col 8 → 5
        Assert.That(_storage.Contains(2, 5), Is.EqualTo("RightCols"));
    }

    [Test]
    public void RemoveColumns_UsedAreaRebuild()
    {
        _storage.Insert(1, 1, 3, 3, "Left");
        _storage.Insert(1, 8, 3, 10, "Right");
        _storage.RemoveColumns(8, 3);

        var ua = _storage.UsedArea!.Value;
        Assert.That(ua.endCol, Is.EqualTo(3));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Shift operations
    // -------------------------------------------------------------------------
    #region Shift operations

    [Test]
    public void InsertShiftRight_ShiftsColumnsInRowRange()
    {
        _storage.Insert(2, 5, 4, 8, "Shifted");
        _storage.Insert(8, 5, 10, 8, "Unaffected");

        _storage.InsertShiftRight(2, 3, 4, 4); // width = 2

        // col 5 → 7 for rows 2-4
        Assert.That(_storage.Contains(2, 7), Is.EqualTo("Shifted"));
        // row 8 unaffected
        Assert.That(_storage.Contains(8, 5), Is.EqualTo("Unaffected"));
    }

    [Test]
    public void InsertShiftDown_ShiftsRowsInColRange()
    {
        _storage.Insert(5, 2, 8, 4, "Shifted");
        _storage.InsertShiftDown(3, 2, 4, 4); // height = 2

        // row 5 → 7 for cols 2-4
        Assert.That(_storage.Contains(7, 2), Is.EqualTo("Shifted"));
    }

    [Test]
    public void RemoveShiftLeft_ShiftsColumnsLeft()
    {
        _storage.Insert(1, 8, 3, 10, "Right");
        _storage.RemoveShiftLeft(1, 3, 3, 5); // remove cols 3-5 in rows 1-3

        Assert.That(_storage.Contains(1, 5), Is.EqualTo("Right")); // col 8 → 5
    }

    [Test]
    public void RemoveShiftUp_ShiftsRowsUp()
    {
        _storage.Insert(8, 1, 10, 3, "Bottom");
        _storage.RemoveShiftUp(3, 1, 5, 3); // remove rows 3-5 in cols 1-3

        Assert.That(_storage.Contains(5, 1), Is.EqualTo("Bottom")); // row 8 → 5
    }

    #endregion

    // -------------------------------------------------------------------------
    // Enumeration / Entries
    // -------------------------------------------------------------------------
    #region Enumeration

    [Test]
    public void Enumeration_ReturnsAllValues()
    {
        _storage.Insert(1, 1, 2, 2, "X");
        _storage.Insert(5, 5, 6, 6, "Y");
        _storage.Insert(9, 9, 10, 10, "Z");

        var values = _storage.ToList();
        Assert.That(values, Has.Count.EqualTo(3));
        Assert.That(values, Is.EquivalentTo(new[] { "X", "Y", "Z" }));
    }

    [Test]
    public void Entries_ReturnsAllRegions()
    {
        _storage.Insert(2, 3, 4, 5, "A");
        var entries = _storage.Entries().ToList();

        Assert.That(entries.Count, Is.EqualTo(1));
        Assert.That(entries[0].startRow, Is.EqualTo(2));
        Assert.That(entries[0].startCol, Is.EqualTo(3));
        Assert.That(entries[0].endRow,   Is.EqualTo(4));
        Assert.That(entries[0].endCol,   Is.EqualTo(5));
        Assert.That(entries[0].value,    Is.EqualTo("A"));
    }

    #endregion
}
