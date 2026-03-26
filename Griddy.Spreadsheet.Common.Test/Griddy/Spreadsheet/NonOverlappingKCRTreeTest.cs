using System;
using System.Collections.Generic;
using System.Linq;
using Griddy.Spreadsheet;
using Griddy.Spreadsheet.Common;
using NUnit.Framework;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class NonOverlappingKCRTreeTest
{
    private NonOverlappingKCRTree<string> _tree = null!;

    [SetUp]
    public void SetUp() => _tree = new NonOverlappingKCRTree<string>();

    // -------------------------------------------------------------------------
    // Count / Clear
    // -------------------------------------------------------------------------

    [Test]
    public void Count_Empty_IsZero()
    {
        Assert.That(_tree.Count, Is.EqualTo(0));
        Assert.That(_tree.Entries(), Is.Empty);
    }

    [Test]
    public void Clear_RemovesAllEntries()
    {
        _tree.Insert(1, 1, 3, 3, "A");
        _tree.Insert(10, 10, 12, 12, "B");
        Assert.That(_tree.Count, Is.EqualTo(2));

        _tree.Clear();
        Assert.That(_tree.Count, Is.EqualTo(0));
        Assert.That(_tree.Entries(), Is.Empty);
    }

    // -------------------------------------------------------------------------
    // Insert
    // -------------------------------------------------------------------------

    [Test]
    public void Insert_NoOverlap_AddsSuccessfully()
    {
        _tree.Insert(1, 1, 2, 2, "A");
        _tree.Insert(5, 5, 6, 6, "B");

        Assert.That(_tree.Count, Is.EqualTo(2));
        Assert.That(_tree.QueryRegion(1, 1)!.Value.value, Is.EqualTo("A"));
        Assert.That(_tree.QueryRegion(6, 6)!.Value.value, Is.EqualTo("B"));
        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    [Test]
    public void Insert_SameRect_ReplacesExactMatch()
    {
        _tree.Insert(2, 2, 4, 4, "Old");
        _tree.Insert(2, 2, 4, 4, "New");

        Assert.That(_tree.Count, Is.EqualTo(1));
        Assert.That(_tree.GetValue(2, 2), Is.EqualTo("New"));
        var region = _tree.QueryRegion(3, 3);
        Assert.That(region, Is.Not.Null);
        Assert.That(region!.Value.value, Is.EqualTo("New"));
        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    [Test]
    public void Insert_NewContainsOld_NewIsSplitAroundExisting()
    {
        // Existing smaller region.
        _tree.Insert(2, 2, 3, 3, "Old");

        // New region would overlap the old one; the tree must remain non-overlapping.
        _tree.Insert(1, 1, 4, 4, "New");

        Assert.That(_tree.Count, Is.GreaterThanOrEqualTo(2));

        // Point inside old should still be old (existing area is not overwritten).
        Assert.That(_tree.QueryRegion(2, 2)!.Value.value, Is.EqualTo("Old"));

        // Point in the outer ring should be new.
        Assert.That(_tree.QueryRegion(1, 1)!.Value.value, Is.EqualTo("New"));
        Assert.That(_tree.QueryRegion(4, 4)!.Value.value, Is.EqualTo("New"));

        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    [Test]
    public void Insert_OldContainsNew_NewIsFullySubtracted_AndNotInserted()
    {
        _tree.Insert(1, 1, 10, 10, "Old");
        int before = _tree.Count;

        // This rectangle is completely inside the old one.
        _tree.Insert(3, 3, 4, 4, "New");

        // Current implementation keeps the existing region and subtracts it from the new one,
        // so nothing new gets inserted.
        Assert.That(_tree.Count, Is.EqualTo(before));
        Assert.That(_tree.QueryRegion(3, 3)!.Value.value, Is.EqualTo("Old"));
        Assert.That(_tree.Entries().Any(e => e.value == "New"), Is.False);

        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    [Test]
    public void Insert_OutOfRange_IsClampedToSpreadsheetLimits()
    {
        // Any coords <= 0 are clamped to 1.
        _tree.Insert(0, 0, 2, 2, "Clamped");

        var region = _tree.QueryRegion(1, 1);
        Assert.That(region, Is.Not.Null);
        Assert.That(region!.Value.startRow, Is.EqualTo(1));
        Assert.That(region.Value.startCol, Is.EqualTo(1));
        Assert.That(region.Value.endRow, Is.EqualTo(2));
        Assert.That(region.Value.endCol, Is.EqualTo(2));
        Assert.That(region.Value.value, Is.EqualTo("Clamped"));
    }

    // -------------------------------------------------------------------------
    // Remove
    // -------------------------------------------------------------------------

    [Test]
    public void Remove_ExactMatch_ReturnsTrueAndRemoves()
    {
        _tree.Insert(2, 2, 4, 4, "X");
        bool removed = _tree.Remove(2, 2, 4, 4);

        Assert.That(removed, Is.True);
        Assert.That(_tree.Count, Is.EqualTo(0));
        Assert.That(_tree.QueryRegion(3, 3), Is.Null);
    }

    [Test]
    public void Remove_NonExistent_ReturnsFalse()
    {
        _tree.Insert(2, 2, 4, 4, "X");
        bool removed = _tree.Remove(2, 2, 5, 5); // different extent

        Assert.That(removed, Is.False);
        Assert.That(_tree.Count, Is.EqualTo(1));
    }

    // -------------------------------------------------------------------------
    // QueryRegion / Intersects / ContainedIn
    // -------------------------------------------------------------------------

    [Test]
    public void QueryRegion_PointInside_ReturnsRegion()
    {
        _tree.Insert(5, 6, 10, 12, "Data");
        var hit = _tree.QueryRegion(7, 9);

        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Value.value, Is.EqualTo("Data"));
        Assert.That(hit.Value.startRow, Is.EqualTo(5));
        Assert.That(hit.Value.startCol, Is.EqualTo(6));
        Assert.That(hit.Value.endRow, Is.EqualTo(10));
        Assert.That(hit.Value.endCol, Is.EqualTo(12));
    }

    [Test]
    public void Intersects_ReturnsMatches()
    {
        _tree.Insert(1, 1, 3, 3, "A");
        _tree.Insert(4, 4, 6, 6, "B");
        _tree.Insert(10, 10, 12, 12, "C");

        var hits = _tree.Intersects(2, 2, 5, 5);
        Assert.That(hits.Select(h => h.value), Is.EquivalentTo(new[] { "A", "B" }));
    }

    [Test]
    public void ContainedIn_FullyInside_ReturnsEntries()
    {
        _tree.Insert(2, 2, 4, 4, "Inner");
        _tree.Insert(1, 1, 10, 10, "Outer");

        var contained = _tree.ContainedIn(1, 1, 10, 10);
        Assert.That(contained.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(contained.Any(x => x.value == "Inner"), Is.True);
        Assert.That(contained.Any(x => x.value == "Outer"), Is.True);
        VerifyNoPositiveAreaOverlap(contained.Select(x => (x.startRow, x.startCol, x.endRow, x.endCol, x.value)).ToList());
    }

    // -------------------------------------------------------------------------
    // Row/Column operations (sanity)
    // -------------------------------------------------------------------------

    [Test]
    public void InsertRows_ShiftsDown_AndMaintainsNonOverlapping()
    {
        _tree.Insert(5, 1, 6, 2, "R");
        _tree.InsertRows(3, 2);

        var hit = _tree.QueryRegion(7, 1); // row 5 -> 7
        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Value.value, Is.EqualTo("R"));
        Assert.That(hit.Value.startRow, Is.EqualTo(7));

        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    [Test]
    public void InsertColumns_ShiftsRight_AndMaintainsNonOverlapping()
    {
        _tree.Insert(1, 5, 2, 6, "C");
        _tree.InsertColumns(3, 2);

        var hit = _tree.QueryRegion(1, 7); // col 5 -> 7
        Assert.That(hit, Is.Not.Null);
        Assert.That(hit!.Value.value, Is.EqualTo("C"));
        Assert.That(hit.Value.startCol, Is.EqualTo(7));

        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    // -------------------------------------------------------------------------
    // Stress / invariant
    // -------------------------------------------------------------------------

    [Test]
    public void MixedInsertRemove_ShouldKeepNonOverlappingInvariant()
    {
        _tree.Insert(1, 1, 10, 10, "A");
        _tree.Insert(20, 20, 30, 30, "B");
        _tree.Insert(5, 5, 25, 25, "C");   // overlaps both; should be split to maintain invariant
        _tree.Remove(20, 20, 30, 30);       // remove exact match if still present
        _tree.Insert(2, 2, 3, 3, "D");      // inside A; may be fully subtracted depending on current behavior

        VerifyNoPositiveAreaOverlap(_tree.Entries().ToList());
    }

    private static void VerifyNoPositiveAreaOverlap(
        List<(int startRow, int startCol, int endRow, int endCol, string value)> entries)
    {
        for (int i = 0; i < entries.Count; i++)
        for (int j = i + 1; j < entries.Count; j++)
        {
            if (OverlapsWithPositiveArea(entries[i], entries[j]))
            {
                Assert.Fail(
                    $"Entries overlap with positive area: " +
                    $"[{entries[i].startRow},{entries[i].startCol}..{entries[i].endRow},{entries[i].endCol}] ({entries[i].value}) vs " +
                    $"[{entries[j].startRow},{entries[j].startCol}..{entries[j].endRow},{entries[j].endCol}] ({entries[j].value})");
            }
        }
    }

    private static bool OverlapsWithPositiveArea(
        (int startRow, int startCol, int endRow, int endCol, string value) a,
        (int startRow, int startCol, int endRow, int endCol, string value) b)
    {
        int r1 = Math.Max(a.startRow, b.startRow);
        int c1 = Math.Max(a.startCol, b.startCol);
        int r2 = Math.Min(a.endRow, b.endRow);
        int c2 = Math.Min(a.endCol, b.endCol);
        return r1 <= r2 && c1 <= c2;
    }
}

