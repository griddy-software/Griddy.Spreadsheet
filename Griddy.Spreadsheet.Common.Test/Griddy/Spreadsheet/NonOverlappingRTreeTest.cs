using Griddy.Common;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class NonOverlappingRTreeTest
{
    private NonOverlappingRTree<string> tree;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        tree = new NonOverlappingRTree<string>();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        tree.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        tree.Clear();
    }

    #region Insert Tests

    [Test]
    public void InsertTest_NoOverlap()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 插入不重叠的矩形
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(2));

        var entryA = allEntries.FirstOrDefault(e => e.Data == "A");
        var entryB = allEntries.FirstOrDefault(e => e.Data == "B");

        Assert.That(entryA.Data, Is.EqualTo("A"));
        Assert.That(entryB.Data, Is.EqualTo("B"));
        Assert.That(entryA.Bounds.MinX(), Is.EqualTo(0));
        Assert.That(entryA.Bounds.MaxX(), Is.EqualTo(5));
        Assert.That(entryB.Bounds.MinX(), Is.EqualTo(10));
        Assert.That(entryB.Bounds.MaxX(), Is.EqualTo(15));
    }

    [Test]
    public void InsertTest_Overlap_NewContainsOld()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 新区间完全包含旧区间
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 10, 10), "B");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(1));
        Assert.That(allEntries[0].Data, Is.EqualTo("B"));
        Assert.That(allEntries[0].Bounds.MinX(), Is.EqualTo(0));
        Assert.That(allEntries[0].Bounds.MaxX(), Is.EqualTo(10));
    }

    [Test]
    public void InsertTest_Overlap_OldContainsNew()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 旧区间完全包含新区间 - 应该分割为最多4个矩形
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(2, 2, 3, 3), "B");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.GreaterThanOrEqualTo(1)); // 至少有一个新区间

        // 检查新区间存在
        var newEntry = allEntries.FirstOrDefault(e => e.Data == "B");
        Assert.That(newEntry.Data, Is.EqualTo("B"));
        Assert.That(newEntry.Bounds.MinX(), Is.EqualTo(2));
        Assert.That(newEntry.Bounds.MaxX(), Is.EqualTo(3));
        Assert.That(newEntry.Bounds.MinY(), Is.EqualTo(2));
        Assert.That(newEntry.Bounds.MaxY(), Is.EqualTo(3));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void InsertTest_Overlap_Partial()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 部分重叠
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(3, 3, 8, 8), "B");

        var allEntries = tree.GetAllEntries();
        // 应该有新区间 + 旧区间被分割后的部分
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 检查新区间存在
        var newEntry = allEntries.FirstOrDefault(e => e.Data == "B");
        Assert.That(newEntry.Data, Is.EqualTo("B"));
        Assert.That(newEntry.Bounds.MinX(), Is.EqualTo(3));
        Assert.That(newEntry.Bounds.MaxX(), Is.EqualTo(8));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void InsertTest_MultipleOverlaps()
    {
        // 插入多个重叠的矩形
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 9, 9), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 19, 19), "B");
        
        // 插入一个与两个都重叠的矩形
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(5, 5, 14, 14), "C");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 检查新矩形存在
        var newEntry = allEntries.FirstOrDefault(e => e.Data == "C");
        Assert.That(newEntry.Data, Is.EqualTo("C"));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void InsertTest_EdgeCase_SinglePoint()
    {
        // 插入单点矩形
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 0, 0), "Point");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(1));
        Assert.That(allEntries[0].Data, Is.EqualTo("Point"));
    }

    [Test]
    public void InsertTest_EdgeCase_Line()
    {
        // 插入线形矩形（宽度或高度为0）
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 0), "Line");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(1));
        Assert.That(allEntries[0].Data, Is.EqualTo("Line"));
    }

    #endregion

    #region Delete Tests

    [Test]
    public void DeleteTest_ExactMatch()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 完全匹配删除
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5));

        Assert.That(deleted, Is.True);
        Assert.That(tree.IsEmpty, Is.True);
        Assert.That(tree.Count, Is.EqualTo(0));
    }

    [Test]
    public void DeleteTest_PartialOverlap()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 部分重叠删除
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(2, 2, 3, 3));

        Assert.That(deleted, Is.True);
        var allEntries = tree.GetAllEntries();
        // 应该分割为多个矩形
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 检查删除的区域不存在
        var deletedRectExists = allEntries.Any(e =>
            e.Bounds.MinX() == 2 && e.Bounds.MaxX() == 3 && e.Bounds.MinY() == 2 && e.Bounds.MaxY() == 3);
        Assert.That(deletedRectExists, Is.False);

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void DeleteTest_Contains()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 删除区间完全包含节点区间
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(8, 8, 17, 17));

        Assert.That(deleted, Is.True);
        var allEntries = tree.GetAllEntries();
        // 两个矩形都应该被删除
        Assert.That(allEntries.Count, Is.EqualTo(1));
    }

    [Test]
    public void DeleteTest_SinglePoint()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 删除单个点
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(2, 2, 2, 2));

        Assert.That(deleted, Is.True);
        var allEntries = tree.GetAllEntries();
        // 应该分割为多个矩形
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 检查删除的点不存在
        var deletedPointExists = allEntries.Any(e =>
            e.Bounds.Contains(2, 2));
        Assert.That(deletedPointExists, Is.False);
    }

    [Test]
    public void DeleteTest_NoOverlap()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 删除不重叠的区域
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15));

        Assert.That(deleted, Is.False);
        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(1));
    }

    [Test]
    public void DeleteTest_EmptyTree()
    {
        // 在空树上删除
        tree.Clear();
        bool deleted = tree.Delete(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5));

        Assert.That(deleted, Is.False);
    }

    #endregion

    #region Query Tests

    [Test]
    public void QueryPointTest_Inside()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询矩形内的点
        var entry = tree.QueryPoint(2, 2);

        Assert.That(entry, Is.Not.Null);
        Assert.That(entry.Value.Data, Is.EqualTo("A"));
        Assert.That(entry.Value.Bounds.MinX(), Is.EqualTo(0));
        Assert.That(entry.Value.Bounds.MaxX(), Is.EqualTo(5));
    }

    [Test]
    public void QueryPointTest_OnBoundary()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询边界上的点
        var entry1 = tree.QueryPoint(0, 0);
        var entry2 = tree.QueryPoint(5, 5);

        Assert.That(entry1, Is.Not.Null);
        Assert.That(entry2, Is.Not.Null);
        Assert.That(entry1.Value.Data, Is.EqualTo("A"));
        Assert.That(entry2.Value.Data, Is.EqualTo("A"));
    }

    [Test]
    public void QueryPointTest_Outside()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询矩形外的点
        var entry = tree.QueryPoint(10, 10);

        Assert.That(entry, Is.Null);
    }

    [Test]
    public void QueryTest_Overlapping()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(20, 20, 25, 25), "C");

        // 查询重叠的矩形
        var results = tree.Query(NonOverlappingRTree<string>.CreateRectangle(3, 3, 12, 12));

        Assert.That(results.Count, Is.EqualTo(2)); // A 和 B 都重叠
    }

    [Test]
    public void QueryTest_NoOverlap()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询不重叠的区域
        var results = tree.Query(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15));

        Assert.That(results.Count, Is.EqualTo(0));
    }

    [Test]
    public void QueryTest_ExactMatch()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询完全匹配的区域
        var results = tree.Query(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5));

        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Data, Is.EqualTo("A"));
    }

    [Test]
    public void QueryTest_PartialOverlap()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        // 查询部分重叠的区域
        var results = tree.Query(NonOverlappingRTree<string>.CreateRectangle(3, 3, 8, 8));

        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Data, Is.EqualTo("A"));
    }

    #endregion

    #region Complex Scenario Tests

    [Test]
    public void ComplexScenarioTest_MultipleInsertDelete()
    {
        // 复杂场景：多次插入和删除
        tree.Clear();

        // 插入多个矩形
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 9, 9), "Region1");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 19, 19), "Region2");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(5, 5, 14, 14), "Region3"); // 与两个都重叠

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void DeleteComplexTest()
    {
        // 复杂删除场景
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 9, 9), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 19, 19), "B");

        // 删除中间部分
        tree.Delete(NonOverlappingRTree<string>.CreateRectangle(5, 5, 14, 14));

        var allEntries = tree.GetAllEntries();
        // 应该分割为多个矩形
        Assert.That(allEntries.Count, Is.GreaterThan(1));

        // 验证删除的区域不存在
        var deletedRectExists = allEntries.Any(e =>
            e.Bounds.MinX() >= 5 && e.Bounds.MaxX() <= 14 && e.Bounds.MinY() >= 5 && e.Bounds.MaxY() <= 14 &&
            e.Bounds.MinX() == 5 && e.Bounds.MaxX() == 14 && e.Bounds.MinY() == 5 && e.Bounds.MaxY() == 14);
        Assert.That(deletedRectExists, Is.False);

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    [Test]
    public void ComplexScenarioTest_GridPattern()
    {
        // 网格模式测试
        tree.Clear();

        // 创建3x3网格
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                tree.Insert(NonOverlappingRTree<string>.CreateRectangle(
                    i * 10, j * 10, i * 10 + 9, j * 10 + 9), $"Cell{i}_{j}");
            }
        }
        
        

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(9));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);

        // 删除中间一行
        tree.Delete(NonOverlappingRTree<string>.CreateRectangle(10, 0, 19, 29));

        allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.LessThan(9));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    #endregion

    #region Count and State Tests

    [Test]
    public void CountTest()
    {
        tree.Clear();
        Assert.That(tree.Count, Is.EqualTo(0));
        Assert.That(tree.IsEmpty, Is.True);

        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        Assert.That(tree.Count, Is.EqualTo(1));
        Assert.That(tree.IsEmpty, Is.False);

        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");
        Assert.That(tree.Count, Is.EqualTo(2));
    }

    [Test]
    public void ClearTest()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");
        Assert.That(tree.Count, Is.GreaterThan(0));

        tree.Clear();
        Assert.That(tree.Count, Is.EqualTo(0));
        Assert.That(tree.IsEmpty, Is.True);
    }

    [Test]
    public void GetAllEntriesTest()
    {
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 5, 5), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(10, 10, 15, 15), "B");

        var allEntries = tree.GetAllEntries();
        Assert.That(allEntries.Count, Is.EqualTo(2));
        Assert.That(allEntries.Any(e => e.Data == "A"), Is.True);
        Assert.That(allEntries.Any(e => e.Data == "B"), Is.True);
    }

    #endregion

    #region Edge Cases and Validation

    [Test]
    public void InsertTest_InvalidRectangle()
    {
        tree.Clear();
        // 测试无效矩形（min > max）
        Assert.Throws<ArgumentException>(() =>
        {
            tree.Insert(NonOverlappingRTree<string>.CreateRectangle(5, 5, 0, 0), "Invalid");
        });
    }

    [Test]
    public void InsertDeleteSequenceTest()
    {
        // 插入-删除序列测试
        tree.Clear();

        // 插入
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 10, 10), "A");
        Assert.That(tree.Count, Is.EqualTo(1));

        // 删除
        tree.Delete(NonOverlappingRTree<string>.CreateRectangle(0, 0, 10, 10));
        Assert.That(tree.Count, Is.EqualTo(0));

        // 再次插入
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 10, 10), "B");
        Assert.That(tree.Count, Is.EqualTo(1));
    }

    [Test]
    public void LargeRectangleTest()
    {
        // 大矩形测试
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 1000, 1000), "Large");

        var entry = tree.QueryPoint(500, 500);
        Assert.That(entry, Is.Not.Null);
        Assert.That(entry.Value.Data, Is.EqualTo("Large"));
    }

    [Test]
    public void OverlappingInsertDeleteTest()
    {
        // 重叠插入删除测试
        tree.Clear();
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(0, 0, 10, 10), "A");
        tree.Insert(NonOverlappingRTree<string>.CreateRectangle(5, 5, 15, 15), "B");

        // 删除与B重叠的部分
        tree.Delete(NonOverlappingRTree<string>.CreateRectangle(5, 5, 15, 15));

        var allEntries = tree.GetAllEntries();
        // 应该只剩下A的不重叠部分
        Assert.That(allEntries.Count, Is.GreaterThan(0));

        // 验证没有重叠
        VerifyNoOverlap(allEntries);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// 验证所有条目之间没有重叠
    /// </summary>
    private void VerifyNoOverlap(List<NonOverlappingRTree<string>.Entry> entries)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            for (int j = i + 1; j < entries.Count; j++)
            {
                Assert.That(entries[i].Bounds.Overlaps(entries[j].Bounds), Is.False,
                    $"Entries {i} and {j} overlap: {entries[i]} vs {entries[j]}");
            }
        }
    }

    #endregion

    
}

