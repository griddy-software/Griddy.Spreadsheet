using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Test.Model;

[TestFixture]
public class PointStorageTest
{
    private KCPointStorage<string> _storage = null!;

    [SetUp]
    public void Setup()
    {
        _storage = new KCPointStorage<string>();
    }

    // -------------------------------------------------------------------------
    // Count / Clear
    // -------------------------------------------------------------------------

    #region Count and Clear

    [Test]
    public void Count_InitiallyZero()
    {
        Assert.That(_storage.Count, Is.EqualTo(0));
    }

    [Test]
    public void Clear_RemovesAllEntries()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(2, 3, "B");
        _storage.Clear();

        Assert.That(_storage.Count, Is.EqualTo(0));
        Assert.That(_storage.Lookup(1, 1), Is.Null);
        Assert.That(_storage.Lookup(2, 3), Is.Null);
    }

    #endregion

    // -------------------------------------------------------------------------
    // Lookup
    // -------------------------------------------------------------------------

    #region Lookup

    [Test]
    public void Lookup_MissingCell_ReturnsDefault()
    {
        Assert.That(_storage.Lookup(1, 1), Is.Null);
    }

    [Test]
    public void Lookup_MissingCell_ReturnsProvidedDefault()
    {
        Assert.That(_storage.Lookup(1, 1, "X"), Is.EqualTo("X"));
    }

    [Test]
    public void Lookup_RowBeyondStorage_ReturnsDefault()
    {
        _storage.Insert(1, 1, "A");
        Assert.That(_storage.Lookup(100, 1), Is.Null);
    }

    [Test]
    public void Lookup_FoundAfterInsert()
    {
        _storage.Insert(3, 5, "Hello");
        Assert.That(_storage.Lookup(3, 5), Is.EqualTo("Hello"));
    }

    [Test]
    public void Lookup_MultipleRowsAndCols()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(1, 5, "B");
        _storage.Insert(2, 3, "C");
        _storage.Insert(4, 2, "D");

        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
        Assert.That(_storage.Lookup(1, 5), Is.EqualTo("B"));
        Assert.That(_storage.Lookup(2, 3), Is.EqualTo("C"));
        Assert.That(_storage.Lookup(4, 2), Is.EqualTo("D"));
        Assert.That(_storage.Lookup(3, 1), Is.Null);
    }

    #endregion

    // -------------------------------------------------------------------------
    // Insert
    // -------------------------------------------------------------------------

    #region Insert

    [Test]
    public void Insert_NewCell_ReturnsDefaultAndStoresValue()
    {
        string? old = _storage.Insert(2, 4, "V");
        Assert.That(old, Is.Null);
        Assert.That(_storage.Lookup(2, 4), Is.EqualTo("V"));
        Assert.That(_storage.Count, Is.EqualTo(1));
    }

    [Test]
    public void Insert_OverwriteExistingCell_ReturnsOldValue()
    {
        _storage.Insert(1, 1, "First");
        string? old = _storage.Insert(1, 1, "Second");

        Assert.That(old, Is.EqualTo("First"));
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("Second"));
        Assert.That(_storage.Count, Is.EqualTo(1));
    }

    [Test]
    public void Insert_MultipleColumnsInSameRow_SortedCorrectly()
    {
        // Insert out of column order.
        _storage.Insert(1, 5, "E");
        _storage.Insert(1, 2, "B");
        _storage.Insert(1, 8, "H");

        Assert.That(_storage.Lookup(1, 2), Is.EqualTo("B"));
        Assert.That(_storage.Lookup(1, 5), Is.EqualTo("E"));
        Assert.That(_storage.Lookup(1, 8), Is.EqualTo("H"));
        Assert.That(_storage.Count, Is.EqualTo(3));
    }

    [Test]
    public void Insert_NonConsecutiveRows_EmptyRowsSkipped()
    {
        _storage.Insert(1, 1, "R1");
        _storage.Insert(5, 3, "R5");

        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("R1"));
        Assert.That(_storage.Lookup(5, 3), Is.EqualTo("R5"));
        Assert.That(_storage.Lookup(3, 1), Is.Null);
        Assert.That(_storage.Count, Is.EqualTo(2));
    }

    [Test]
    public void Insert_LargeRowNumber_Works()
    {
        _storage.Insert(1_048_576, 16_384, "Max");
        Assert.That(_storage.Lookup(1_048_576, 16_384), Is.EqualTo("Max"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Take
    // -------------------------------------------------------------------------

    #region Take

    [Test]
    public void Take_ExistingCell_ReturnsValueAndRemoves()
    {
        _storage.Insert(2, 3, "ToRemove");
        string? removed = _storage.Take(2, 3);

        Assert.That(removed, Is.EqualTo("ToRemove"));
        Assert.That(_storage.Lookup(2, 3), Is.Null);
        Assert.That(_storage.Count, Is.EqualTo(0));
    }

    [Test]
    public void Take_MissingCell_ReturnsDefault()
    {
        string? removed = _storage.Take(5, 5);
        Assert.That(removed, Is.Null);
    }

    [Test]
    public void Take_RowBeyondStorage_ReturnsDefault()
    {
        _storage.Insert(1, 1, "A");
        string? removed = _storage.Take(999, 1);
        Assert.That(removed, Is.Null);
    }

    [Test]
    public void Take_OneOfSeveralColumnsInRow_OthersUnaffected()
    {
        _storage.Insert(3, 1, "C1");
        _storage.Insert(3, 2, "C2");
        _storage.Insert(3, 3, "C3");

        _storage.Take(3, 2);

        Assert.That(_storage.Lookup(3, 1), Is.EqualTo("C1"));
        Assert.That(_storage.Lookup(3, 2), Is.Null);
        Assert.That(_storage.Lookup(3, 3), Is.EqualTo("C3"));
        Assert.That(_storage.Count, Is.EqualTo(2));
    }

    [Test]
    public void Take_AllCellsInRow_StorageRemainsConsistent()
    {
        _storage.Insert(2, 1, "A");
        _storage.Insert(2, 2, "B");
        _storage.Take(2, 1);
        _storage.Take(2, 2);

        Assert.That(_storage.Count, Is.EqualTo(0));
        _storage.Insert(2, 1, "New");
        Assert.That(_storage.Lookup(2, 1), Is.EqualTo("New"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Entries
    // -------------------------------------------------------------------------

    #region Entries

    [Test]
    public void Entries_Empty_YieldsNothing()
    {
        Assert.That(_storage.Entries(), Is.Empty);
    }

    [Test]
    public void Entries_ReturnsRowMajorOrder()
    {
        _storage.Insert(2, 5, "B5");
        _storage.Insert(1, 3, "A3");
        _storage.Insert(2, 1, "B1");
        _storage.Insert(1, 1, "A1");

        var entries = _storage.Entries().ToList();

        Assert.That(entries.Count, Is.EqualTo(4));
        // Row 1, col 1
        Assert.That(entries[0], Is.EqualTo((1, 1, "A1")));
        // Row 1, col 3
        Assert.That(entries[1], Is.EqualTo((1, 3, "A3")));
        // Row 2, col 1
        Assert.That(entries[2], Is.EqualTo((2, 1, "B1")));
        // Row 2, col 5
        Assert.That(entries[3], Is.EqualTo((2, 5, "B5")));
    }

    #endregion

    // -------------------------------------------------------------------------
    // IEnumerable<T>
    // -------------------------------------------------------------------------

    #region IEnumerable

    [Test]
    public void Enumeration_ReturnsAllValues()
    {
        _storage.Insert(1, 1, "X");
        _storage.Insert(3, 2, "Y");
        _storage.Insert(3, 5, "Z");

        var values = _storage.ToList();
        Assert.That(values, Has.Count.EqualTo(3));
        Assert.That(values, Does.Contain("X"));
        Assert.That(values, Does.Contain("Y"));
        Assert.That(values, Does.Contain("Z"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertColumns
    // -------------------------------------------------------------------------

    #region InsertColumns

    [Test]
    public void InsertColumns_ShiftsColumnsRight()
    {
        _storage.Insert(1, 3, "C3");
        _storage.Insert(1, 5, "C5");
        _storage.Insert(2, 4, "R2C4");

        _storage.InsertColumns(3, 2); // insert 2 cols before col 3

        // col 3 -> col 5, col 5 -> col 7, col 4 -> col 6
        Assert.That(_storage.Lookup(1, 5), Is.EqualTo("C3"));
        Assert.That(_storage.Lookup(1, 7), Is.EqualTo("C5"));
        Assert.That(_storage.Lookup(2, 6), Is.EqualTo("R2C4"));
        // original positions should be empty
        Assert.That(_storage.Lookup(1, 3), Is.Null);
    }

    [Test]
    public void InsertColumns_BeforePosition_NotShifted()
    {
        _storage.Insert(1, 1, "Col1");
        _storage.Insert(1, 2, "Col2");

        _storage.InsertColumns(5, 3); // insert after existing cols

        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("Col1"));
        Assert.That(_storage.Lookup(1, 2), Is.EqualTo("Col2"));
    }

    [Test]
    public void InsertColumns_OverflowReturned()
    {
        _storage.Insert(1, 16_383, "Near");
        _storage.Insert(1, 16_384, "Max");

        var overflow = _storage.InsertColumns(16_383, 2);

        // Both pushed beyond MaxColumn=16384
        Assert.That(overflow.Count, Is.EqualTo(2));
        var overflowCols = overflow.Select(x => x.col).ToHashSet();
        Assert.That(overflowCols, Does.Contain(16_383));
        Assert.That(overflowCols, Does.Contain(16_384));
    }

    #endregion

    // -------------------------------------------------------------------------
    // RemoveColumns
    // -------------------------------------------------------------------------

    #region RemoveColumns

    [Test]
    public void RemoveColumns_DeletesTargetColumns()
    {
        _storage.Insert(1, 2, "C2");
        _storage.Insert(1, 3, "C3");
        _storage.Insert(1, 4, "C4");

        var removed = _storage.RemoveColumns(3, 1); // remove col 3

        Assert.That(removed.Count, Is.EqualTo(1));
        Assert.That(removed[0].value, Is.EqualTo("C3"));
        Assert.That(_storage.Lookup(1, 2), Is.EqualTo("C2"));
        Assert.That(_storage.Lookup(1, 3), Is.EqualTo("C4")); // col 4 shifted left
        Assert.That(_storage.Lookup(1, 4), Is.Null);
    }

    [Test]
    public void RemoveColumns_MultipleColumns()
    {
        _storage.Insert(1, 1, "C1");
        _storage.Insert(1, 2, "C2");
        _storage.Insert(1, 3, "C3");
        _storage.Insert(1, 4, "C4");

        var removed = _storage.RemoveColumns(2, 2); // remove cols 2 and 3

        Assert.That(removed.Count, Is.EqualTo(2));
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("C1"));
        Assert.That(_storage.Lookup(1, 2), Is.EqualTo("C4")); // col 4 -> col 2
        Assert.That(_storage.Count, Is.EqualTo(2));
    }

    [Test]
    public void RemoveColumns_NothingInRange_ReturnsEmpty()
    {
        _storage.Insert(1, 1, "C1");

        var removed = _storage.RemoveColumns(5, 3);

        Assert.That(removed, Is.Empty);
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("C1"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // InsertRows
    // -------------------------------------------------------------------------

    #region InsertRows

    [Test]
    public void InsertRows_ShiftsRowsDown()
    {
        _storage.Insert(1, 1, "R1");
        _storage.Insert(2, 2, "R2");
        _storage.Insert(3, 3, "R3");

        _storage.InsertRows(2, 1); // insert 1 row before row 2

        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("R1"));
        Assert.That(_storage.Lookup(2, 2), Is.Null);       // new empty row
        Assert.That(_storage.Lookup(3, 2), Is.EqualTo("R2"));
        Assert.That(_storage.Lookup(4, 3), Is.EqualTo("R3"));
    }

    [Test]
    public void InsertRows_MultipleRows_ShiftCorrectly()
    {
        _storage.Insert(1, 1, "R1");
        _storage.Insert(2, 1, "R2");

        _storage.InsertRows(1, 3); // insert 3 rows before row 1

        Assert.That(_storage.Lookup(4, 1), Is.EqualTo("R1"));
        Assert.That(_storage.Lookup(5, 1), Is.EqualTo("R2"));
        Assert.That(_storage.Lookup(1, 1), Is.Null);
    }

    [Test]
    public void InsertRows_BeyondStoredRows_ReturnsEmpty()
    {
        _storage.Insert(1, 1, "A");

        var overflow = _storage.InsertRows(100, 5); // no data beyond row 1

        Assert.That(overflow, Is.Empty);
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // RemoveRows
    // -------------------------------------------------------------------------

    #region RemoveRows

    [Test]
    public void RemoveRows_DeletesTargetRows()
    {
        _storage.Insert(1, 1, "R1");
        _storage.Insert(2, 1, "R2");
        _storage.Insert(3, 1, "R3");

        var removed = _storage.RemoveRows(2, 1);

        Assert.That(removed.Count, Is.EqualTo(1));
        Assert.That(removed[0].value, Is.EqualTo("R2"));
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("R1"));
        Assert.That(_storage.Lookup(2, 1), Is.EqualTo("R3")); // row 3 -> row 2
        Assert.That(_storage.Count, Is.EqualTo(2));
    }

    [Test]
    public void RemoveRows_MultipleRows()
    {
        _storage.Insert(1, 1, "R1");
        _storage.Insert(2, 1, "R2");
        _storage.Insert(3, 1, "R3");
        _storage.Insert(4, 1, "R4");

        var removed = _storage.RemoveRows(2, 2); // remove rows 2 and 3

        Assert.That(removed.Count, Is.EqualTo(2));
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("R1"));
        Assert.That(_storage.Lookup(2, 1), Is.EqualTo("R4")); // row 4 -> row 2
        Assert.That(_storage.Count, Is.EqualTo(2));
    }

    [Test]
    public void RemoveRows_BeyondStorage_ReturnsEmpty()
    {
        _storage.Insert(1, 1, "A");

        var removed = _storage.RemoveRows(50, 3);

        Assert.That(removed, Is.Empty);
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
    }

    [Test]
    public void RemoveRows_EmptyRow_NoEffect()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(3, 1, "C");

        var removed = _storage.RemoveRows(2, 1); // row 2 has no data

        Assert.That(removed, Is.Empty);
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
        // row 3 shifts to row 2
        Assert.That(_storage.Lookup(2, 1), Is.EqualTo("C"));
    }

    #endregion

    // -------------------------------------------------------------------------
    // Combined / integration scenarios
    // -------------------------------------------------------------------------

    #region Integration

    [Test]
    public void InsertThenRemoveRow_StorageConsistent()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(2, 2, "B");
        _storage.Insert(3, 3, "C");

        _storage.InsertRows(2, 1);      // push B to row 3, C to row 4
        var removed = _storage.RemoveRows(2, 1); // remove the inserted empty row

        Assert.That(removed, Is.Empty);
        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
        Assert.That(_storage.Lookup(2, 2), Is.EqualTo("B"));
        Assert.That(_storage.Lookup(3, 3), Is.EqualTo("C"));
    }

    [Test]
    public void InsertThenRemoveColumn_StorageConsistent()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(1, 2, "B");
        _storage.Insert(1, 3, "C");

        _storage.InsertColumns(2, 1);      // B->3, C->4; col 2 empty
        _storage.RemoveColumns(2, 1);      // remove the inserted empty column

        Assert.That(_storage.Lookup(1, 1), Is.EqualTo("A"));
        Assert.That(_storage.Lookup(1, 2), Is.EqualTo("B"));
        Assert.That(_storage.Lookup(1, 3), Is.EqualTo("C"));
    }

    [Test]
    public void SequentialInserts_RowWise_CorrectCount()
    {
        for (int row = 1; row <= 10; row++)
            for (int col = 1; col <= 10; col++)
                _storage.Insert(row, col, $"R{row}C{col}");

        Assert.That(_storage.Count, Is.EqualTo(100));

        for (int row = 1; row <= 10; row++)
            for (int col = 1; col <= 10; col++)
                Assert.That(_storage.Lookup(row, col), Is.EqualTo($"R{row}C{col}"));
    }

    [Test]
    public void OverwriteAllCells_CountUnchanged()
    {
        _storage.Insert(1, 1, "Old");
        _storage.Insert(1, 2, "Old");
        _storage.Insert(2, 1, "Old");

        _storage.Insert(1, 1, "New");
        _storage.Insert(1, 2, "New");
        _storage.Insert(2, 1, "New");

        Assert.That(_storage.Count, Is.EqualTo(3));
    }

    [Test]
    public void TakeAllEntries_StorageEmpty()
    {
        _storage.Insert(1, 1, "A");
        _storage.Insert(1, 2, "B");
        _storage.Insert(2, 1, "C");

        _storage.Take(1, 1);
        _storage.Take(1, 2);
        _storage.Take(2, 1);

        Assert.That(_storage.Count, Is.EqualTo(0));
        Assert.That(_storage.Entries(), Is.Empty);
    }

    [Test]
    public void Dump_ContainsEntries()
    {
        _storage.Insert(1, 1, "Hello");
        string dump = _storage.Dump();
        Assert.That(dump, Does.Contain("Hello"));
        Assert.That(dump, Does.Contain("count=1"));
    }

    #endregion
}
