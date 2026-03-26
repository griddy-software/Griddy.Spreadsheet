using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Test.Model;

[TestFixture]
public class KCRTreeTest
{
    private KCRTree<string> _tree = null!;

    [SetUp]
    public void Setup() => _tree = new KCRTree<string>();

    // -------------------------------------------------------------------------
    // Count / Clear
    // -------------------------------------------------------------------------
    #region Count and Clear

    [Test]
    public void Count_InitiallyZero()
    {
        Assert.That(_tree.Count, Is.EqualTo(0));
    }

    [Test]
    public void Clear_RemovesAllEntries()
    {
        _tree.Insert(1, 1, 3, 3, "A");
        _tree.Insert(5, 5, 10, 10, "B");
        _tree.Clear();

        Assert.That(_tree.Count, Is.EqualTo(0));
        Assert.That(_tree.Entries(), Is.Empty);
    }

    #endregion

    // -------------------------------------------------------------------------
    // Insert / GetValue
    // -------------------------------------------------------------------------
    #region Insert and GetValue

    [Test]
    public void Insert_SingleRegion_CanBeRetrieved()
    {
        _tree.Insert(2, 3, 5, 7, "Hello");
        Assert.That(_tree.GetValue(2, 3), Is.EqualTo("Hello"));
        Assert.That(_tree.Count, Is.EqualTo(1));
    }

    [Test]
    public void Insert_Overwrite_SameRect_ReplacesEntry()
    {
        _tree.Insert(1, 1, 4, 4, "Old");
        _tree.Insert(1, 1, 4, 4, "New");

        Assert.That(_tree.Count, Is.EqualTo(1));
        Assert.That(_tree.GetValue(1, 1), Is.EqualTo("New"));
    }

    [Test]
    public void Insert_MultipleNonOverlapping_AllRetrievable()
    {
        _tree.Insert(1, 1, 2, 2, "A");
        _tree.Insert(5, 5, 6, 6, "B");
        _tree.Insert(10, 10, 12, 12, "C");

        Assert.That(_tree.Count, Is.EqualTo(3));
        Assert.That(_tree.GetValue(1, 1), Is.EqualTo("A"));
        Assert.That(_tree.GetValue(5, 5), Is.EqualTo("B"));
        Assert.That(_tree.GetValue(10, 10), Is.EqualTo("C"));
    }

    [Test]
    public void Insert_ManyRegions_TreeRemainsConsistent()
    {
        for (int r = 1; r <= 20; r++)
            _tree.Insert(r, r, r + 2, r + 2, $"R{r}");

        Assert.That(_tree.Count, Is.EqualTo(20));
        for (int r = 1; r <= 20; r++)
            Assert.That(_tree.GetValue(r, r), Is.EqualTo($"R{r}"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Remove
    // -------------------------------------------------------------------------
    #region Remove

    [Test]
    public void Remove_ExistingRect_ReturnsTrueAndRemoves()
    {
        _tree.Insert(2, 2, 5, 5, "X");
        bool removed = _tree.Remove(2, 2, 5, 5);

        Assert.That(removed, Is.True);
        Assert.That(_tree.Count, Is.EqualTo(0));
        Assert.That(_tree.GetValue(2, 2), Is.Null);
    }

    [Test]
    public void Remove_NonExistentRect_ReturnsFalse()
    {
        _tree.Insert(1, 1, 3, 3, "Y");
        bool removed = _tree.Remove(1, 1, 4, 4); // different extent

        Assert.That(removed, Is.False);
        Assert.That(_tree.Count, Is.EqualTo(1));
    }

    #endregion

    // -------------------------------------------------------------------------
    // QueryRegion
    // -------------------------------------------------------------------------
    #region QueryRegion

    [Test]
    public void QueryRegion_PointInsideRect_ReturnsRegion()
    {
        _tree.Insert(1, 1, 10, 10, "Big");
        var result = _tree.QueryRegion(5, 5);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.value, Is.EqualTo("Big"));
        Assert.That(result.Value.startRow, Is.EqualTo(1));
        Assert.That(result.Value.endRow,   Is.EqualTo(10));
    }

    [Test]
    public void QueryRegion_PointOutside_ReturnsNull()
    {
        _tree.Insert(1, 1, 5, 5, "Small");
        Assert.That(_tree.QueryRegion(6, 6), Is.Null);
    }

    [Test]
    public void QueryRegion_CornerPoint_ReturnsRegion()
    {
        _tree.Insert(3, 3, 7, 7, "Corner");
        Assert.That(_tree.QueryRegion(3, 3), Is.Not.Null);
        Assert.That(_tree.QueryRegion(7, 7), Is.Not.Null);
        Assert.That(_tree.QueryRegion(2, 3), Is.Null);
    }

    [Test]
    public void QueryRegion_OverlappingRects_LastInsertedWins()
    {
        _tree.Insert(1, 1, 10, 10, "First");
        _tree.Insert(1, 1, 10, 10, "Second");

        // same rect → overwrite, only "Second" remains
        var result = _tree.QueryRegion(5, 5);
        Assert.That(result!.Value.value, Is.EqualTo("Second"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Intersects / ContainedIn
    // -------------------------------------------------------------------------
    #region Intersects and ContainedIn

    [Test]
    public void Intersects_OverlappingQuery_ReturnsMatches()
    {
        _tree.Insert(1, 1, 5, 5, "A");
        _tree.Insert(4, 4, 8, 8, "B");
        _tree.Insert(10, 10, 15, 15, "C");

        var hits = _tree.Intersects(3, 3, 6, 6);
        Assert.That(hits.Count, Is.EqualTo(2));
        Assert.That(hits.Select(h => h.value), Is.EquivalentTo(new[] { "A", "B" }));
    }

    [Test]
    public void Intersects_NoOverlap_ReturnsEmpty()
    {
        _tree.Insert(1, 1, 3, 3, "X");
        Assert.That(_tree.Intersects(5, 5, 8, 8), Is.Empty);
    }

    [Test]
    public void ContainedIn_FullyInsideQuery_ReturnsEntry()
    {
        _tree.Insert(2, 2, 4, 4, "Inner");
        _tree.Insert(1, 1, 10, 10, "Outer");

        var contained = _tree.ContainedIn(1, 1, 10, 10);
        Assert.That(contained.Count, Is.EqualTo(2));
    }

    [Test]
    public void ContainedIn_PartialOverlap_NotReturned()
    {
        _tree.Insert(1, 1, 5, 5, "Partial");
        var contained = _tree.ContainedIn(3, 3, 8, 8);
        Assert.That(contained, Is.Empty);
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertRows
    // -------------------------------------------------------------------------
    #region InsertRows

    [Test]
    public void InsertRows_BelowRect_ShiftsDown()
    {
        _tree.Insert(5, 1, 8, 5, "Data");
        _tree.InsertRows(3, 2);

        var result = _tree.QueryRegion(7, 3);  // row 5 → 7
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.value, Is.EqualTo("Data"));
        Assert.That(result.Value.startRow, Is.EqualTo(7));
        Assert.That(result.Value.endRow,   Is.EqualTo(10));
    }

    [Test]
    public void InsertRows_AboveRect_Unchanged()
    {
        _tree.Insert(1, 1, 3, 3, "Above");
        _tree.InsertRows(5, 2);

        var result = _tree.QueryRegion(1, 1);
        Assert.That(result!.Value.startRow, Is.EqualTo(1));
        Assert.That(result.Value.endRow,    Is.EqualTo(3));
    }

    [Test]
    public void InsertRows_StraddlingRect_Extended_CopyCurrent()
    {
        _tree.Insert(3, 1, 7, 5, "Straddle");
        _tree.InsertRows(5, 3, KCRTree<string>.InsertMode.CopyCurrent);

        // rect starts at 3, ends at 7 → extended to 7+3=10
        var result = _tree.QueryRegion(3, 1);
        Assert.That(result!.Value.startRow, Is.EqualTo(3));
        Assert.That(result.Value.endRow,    Is.EqualTo(10));
    }

    [Test]
    public void InsertRows_StraddlingRect_Split_CopyNone()
    {
        _tree.Insert(3, 1, 7, 5, "Split");
        _tree.InsertRows(5, 2, KCRTree<string>.InsertMode.CopyNone);

        // upper part: rows 3..4, lower part: rows 7..9
        var upper = _tree.QueryRegion(3, 1);
        var lower = _tree.QueryRegion(7, 1);
        Assert.That(upper, Is.Not.Null);
        Assert.That(upper!.Value.endRow, Is.EqualTo(4));
        Assert.That(lower, Is.Not.Null);
        Assert.That(lower!.Value.startRow, Is.EqualTo(7));
    }

    #endregion

    // -------------------------------------------------------------------------
    // RemoveRows
    // -------------------------------------------------------------------------
    #region RemoveRows

    [Test]
    public void RemoveRows_EntirelyBelow_ShiftsUp()
    {
        _tree.Insert(8, 1, 10, 3, "Below");
        _tree.RemoveRows(3, 2);

        var result = _tree.QueryRegion(6, 1); // row 8 → 6
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startRow, Is.EqualTo(6));
    }

    [Test]
    public void RemoveRows_EntirelyInside_ReturnsRemovedData()
    {
        _tree.Insert(4, 1, 6, 3, "Inside");
        var removed = _tree.RemoveRows(3, 5); // rows 3-7 deleted

        Assert.That(removed.Count, Is.EqualTo(1));
        Assert.That(removed[0].value, Is.EqualTo("Inside"));
        Assert.That(_tree.Count, Is.EqualTo(0));
    }

    [Test]
    public void RemoveRows_PartialOverlapTop_ClipsRect()
    {
        _tree.Insert(2, 1, 6, 3, "ClipTop");
        _tree.RemoveRows(4, 3); // remove rows 4-6

        var result = _tree.QueryRegion(2, 1);
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.endRow, Is.EqualTo(3));
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertColumns
    // -------------------------------------------------------------------------
    #region InsertColumns

    [Test]
    public void InsertColumns_ShiftsRight()
    {
        _tree.Insert(1, 5, 3, 8, "Cols");
        _tree.InsertColumns(3, 2);

        var result = _tree.QueryRegion(1, 7); // col 5 → 7
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startCol, Is.EqualTo(7));
        Assert.That(result.Value.endCol,    Is.EqualTo(10));
    }

    [Test]
    public void InsertColumns_StraddlingRect_Extended()
    {
        _tree.Insert(1, 2, 3, 8, "Wide");
        _tree.InsertColumns(5, 2, KCRTree<string>.InsertMode.CopyCurrent);

        var result = _tree.QueryRegion(1, 2);
        Assert.That(result!.Value.startCol, Is.EqualTo(2));
        Assert.That(result.Value.endCol,    Is.EqualTo(10));
    }

    #endregion

    // -------------------------------------------------------------------------
    // RemoveColumns
    // -------------------------------------------------------------------------
    #region RemoveColumns

    [Test]
    public void RemoveColumns_ShiftsLeft()
    {
        _tree.Insert(1, 8, 3, 10, "RightCols");
        _tree.RemoveColumns(3, 3); // remove cols 3-5

        var result = _tree.QueryRegion(1, 5); // col 8 → 5
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startCol, Is.EqualTo(5));
    }

    [Test]
    public void RemoveColumns_EntirelyInside_Removed()
    {
        _tree.Insert(1, 4, 3, 6, "Inside");
        var removed = _tree.RemoveColumns(3, 5); // remove cols 3-7

        Assert.That(removed.Count, Is.EqualTo(1));
        Assert.That(removed[0].value, Is.EqualTo("Inside"));
        Assert.That(_tree.Count, Is.EqualTo(0));
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertShiftRight / InsertShiftDown
    // -------------------------------------------------------------------------
    #region Shift operations

    [Test]
    public void InsertShiftRight_ShiftsColumnsInRowRange()
    {
        _tree.Insert(2, 5, 4, 8, "Shifted");
        _tree.Insert(8, 5, 10, 8, "Unaffected"); // outside row range

        _tree.InsertShiftRight(2, 3, 4, 4); // shift within rows 2-4, width=2

        var shifted    = _tree.QueryRegion(2, 7); // col 5 → 7
        var unaffected = _tree.QueryRegion(8, 5);

        Assert.That(shifted,    Is.Not.Null);
        Assert.That(unaffected, Is.Not.Null);
        Assert.That(unaffected!.Value.startCol, Is.EqualTo(5)); // unchanged
    }

    [Test]
    public void InsertShiftDown_ShiftsRowsInColRange()
    {
        _tree.Insert(5, 2, 8, 4, "Shifted");
        _tree.InsertShiftDown(3, 2, 4, 4); // shift within cols 2-4, height=2

        var result = _tree.QueryRegion(7, 2); // row 5 → 7
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startRow, Is.EqualTo(7));
    }

    #endregion

    // -------------------------------------------------------------------------
    // RemoveShiftLeft / RemoveShiftUp
    // -------------------------------------------------------------------------
    #region Remove shift operations

    [Test]
    public void RemoveShiftLeft_ShiftsRemainingColumnsLeft()
    {
        _tree.Insert(1, 8, 3, 10, "Right");
        _tree.RemoveShiftLeft(1, 3, 3, 5); // remove cols 3-5 in rows 1-3

        var result = _tree.QueryRegion(1, 5); // col 8 → 5
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startCol, Is.EqualTo(5));
    }

    [Test]
    public void RemoveShiftUp_ShiftsRemainingRowsUp()
    {
        _tree.Insert(8, 1, 10, 3, "Bottom");
        _tree.RemoveShiftUp(3, 1, 5, 3); // remove rows 3-5 in cols 1-3

        var result = _tree.QueryRegion(5, 1); // row 8 → 5
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.startRow, Is.EqualTo(5));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Enumeration / Dump
    // -------------------------------------------------------------------------
    #region Enumeration

    [Test]
    public void Enumeration_ReturnsAllValues()
    {
        _tree.Insert(1, 1, 2, 2, "X");
        _tree.Insert(5, 5, 6, 6, "Y");
        _tree.Insert(9, 9, 10, 10, "Z");

        var values = _tree.ToList();
        Assert.That(values, Has.Count.EqualTo(3));
        Assert.That(values, Is.EquivalentTo(new[] { "X", "Y", "Z" }));
    }

    [Test]
    public void Entries_ReturnsAllRegions()
    {
        _tree.Insert(2, 3, 4, 5, "A");
        var entries = _tree.Entries().ToList();
        Assert.That(entries.Count, Is.EqualTo(1));
        Assert.That(entries[0].startRow, Is.EqualTo(2));
        Assert.That(entries[0].startCol, Is.EqualTo(3));
        Assert.That(entries[0].endRow,   Is.EqualTo(4));
        Assert.That(entries[0].endCol,   Is.EqualTo(5));
        Assert.That(entries[0].value,    Is.EqualTo("A"));
    }

    [Test]
    public void Dump_ContainsEntries()
    {
        _tree.Insert(1, 1, 3, 3, "DumpMe");
        string dump = _tree.Dump();
        Assert.That(dump, Does.Contain("DumpMe"));
        Assert.That(dump, Does.Contain("count=1"));
    }

    #endregion
}
