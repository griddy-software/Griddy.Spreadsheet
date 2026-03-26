using Griddy.Common;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class NonOverlappingIntervalSetTest
{
    private NonOverlappingIntervalSet<string> set;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        set = new NonOverlappingIntervalSet<string>();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        set.Clear();
    }

    [SetUp]
    public void Setup()
    {
        // 每个测试前清空
    }

    [TearDown]
    public void TearDown()
    {
        set.Clear();
    }

    [Test]
    public void InsertTest()
    {
        // 插入区间
        set.Insert(10, 20, "A");
        set.Insert(15, 25, "A"); // 值相同，自动合并为 [10, 25]

        List<IntervalWithValue<string>> results = set.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Start, Is.EqualTo(10));
        Assert.That(results[0].End, Is.EqualTo(25));
        Assert.That(results[0].Value, Is.EqualTo("A"));

        set.Insert(12, 18, "B"); // 值不同，会调整原有区间
        results = set.QueryOverlapping(1, 100);
        results.Sort((a, b) => a.Start.CompareTo(b.Start));
        Assert.That(results.Count, Is.EqualTo(3));
        {
            Assert.That(results[0].Start, Is.EqualTo(10));
            Assert.That(results[0].End, Is.EqualTo(11));
            Assert.That(results[0].Value, Is.EqualTo("A"));
        }
        {
            Assert.That(results[1].Start, Is.EqualTo(12));
            Assert.That(results[1].End, Is.EqualTo(18));
            Assert.That(results[1].Value, Is.EqualTo("B"));
        }
        {
            Assert.That(results[2].Start, Is.EqualTo(19));
            Assert.That(results[2].End, Is.EqualTo(25));
            Assert.That(results[2].Value, Is.EqualTo("A"));
        }
    }

    [Test]
    public void InsertTest1() {
        set.Insert(11, 15, "A");
        set.Insert(16, 20, "A");
        set.Insert(21, 25, "A");
        set.Insert(26, 30, "A");
        Assert.That(set.Count, Is.EqualTo(1));

        set.Insert(11, 15, "B");
        Assert.That(set.Count, Is.EqualTo(2));
        set.Insert(16, 20, "B");
        Assert.That(set.Count, Is.EqualTo(2));

        set.Insert(21, 25, "B");
        Assert.That(set.Count, Is.EqualTo(2));

        set.Insert(26, 30, "B");
        Assert.That(set.Count, Is.EqualTo(1));


    }
    [Test]
    public void DeleteTest()
    {
        // 插入区间
        set.Insert(10, 20, "A");
        set.Delete(10, 10);
        List<IntervalWithValue<string>> results = set.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Start, Is.EqualTo(11));
        Assert.That(results[0].End, Is.EqualTo(20));
        Assert.That(results[0].Value, Is.EqualTo("A"));
    }

    [Test]
    public void QueryPointTest()
    {
        set.Insert(10, 20, "A");
        {
            var result = set.QueryPoint(1);
            Assert.That(result, Is.Null);
        }
        {
            var result = set.QueryPoint(10);
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Start, Is.EqualTo(10));
            Assert.That(result.End, Is.EqualTo(20));
            Assert.That(result.Value, Is.EqualTo("A"));
        }
        {
            var result = set.QueryPoint(20);
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Start, Is.EqualTo(10));
            Assert.That(result.End, Is.EqualTo(20));
            Assert.That(result.Value, Is.EqualTo("A"));
        }
    }

    [Test]
    public void QueryOverlappingTest()
    {
        set.Insert(10, 20, "A");
        {
            List<IntervalWithValue<string>> results = set.QueryOverlapping(1, 100);
            Assert.That(results.Count, Is.EqualTo(1));
        }
        {
            List<IntervalWithValue<string>> results = set.QueryOverlapping(1, 10);
            Assert.That(results.Count, Is.EqualTo(1));
        }
        {
            List<IntervalWithValue<string>> results = set.QueryOverlapping(20, 90);
            Assert.That(results.Count, Is.EqualTo(1));
        }
    }

    [Test]
    public void ClearTest()
    {
        set.Insert(10, 20, "A");
        set.Insert(30, 40, "B");
        Assert.That(set.Count, Is.EqualTo(2));
        Assert.IsFalse(set.IsEmpty);

        set.Clear();
        Assert.That(set.GetAllIntervals().Count, Is.EqualTo(0));
        Assert.IsTrue(set.IsEmpty);
        Assert.That(set.Count, Is.EqualTo(0));
    }

    [Test]
    public void CountTest()
    {
        Assert.That(set.Count, Is.EqualTo(0));
        set.Insert(10, 20, "A");
        Assert.That(set.Count, Is.EqualTo(1));
        set.Insert(30, 40, "B");
        Assert.That(set.Count, Is.EqualTo(2));
        set.Insert(15, 25, "A"); // 合并，数量应该还是2
        Assert.That(set.Count, Is.EqualTo(2));
    }

    [Test]
    public void IsEmptyTest()
    {
        Assert.IsTrue(set.IsEmpty);
        set.Insert(10, 20, "A");
        Assert.IsFalse(set.IsEmpty);
        set.Clear();
        Assert.IsTrue(set.IsEmpty);
    }

    [Test]
    public void GetAllIntervalsTest()
    {
        set.Insert(10, 20, "A");
        set.Insert(30, 40, "B");
        set.Insert(50, 60, "C");

        var all = set.GetAllIntervals();
        Assert.That(all.Count, Is.EqualTo(3));
        all.Sort((a, b) => a.Start.CompareTo(b.Start));
        Assert.That(all[0].Start, Is.EqualTo(10));
        Assert.That(all[0].Value, Is.EqualTo("A"));
        Assert.That(all[1].Start, Is.EqualTo(30));
        Assert.That(all[1].Value, Is.EqualTo("B"));
        Assert.That(all[2].Start, Is.EqualTo(50));
        Assert.That(all[2].Value, Is.EqualTo("C"));
    }

    [Test]
    public void QueryOverlappingEnumerableTest()
    {
        set.Insert(10, 20, "A");
        set.Insert(30, 40, "B");

        var results = set.QueryOverlappingEnumerable(1, 100).ToList();
        Assert.That(results.Count, Is.EqualTo(2));

        var results2 = set.QueryOverlappingEnumerable(15, 35).ToList();
        Assert.That(results2.Count, Is.EqualTo(2));
    }

    [Test]
    public void InsertSameValueMergeTest()
    {
        set.Insert(10, 20, "A");
        set.Insert(15, 25, "A");
        set.Insert(5, 12, "A");

        var results = set.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Start, Is.EqualTo(5));
        Assert.That(results[0].End, Is.EqualTo(25));
        Assert.That(results[0].Value, Is.EqualTo("A"));
    }

    [Test]
    public void InsertDifferentValueSplitTest()
    {
        set.Insert(10, 20, "A");
        set.Insert(12, 18, "B");

        var results = set.QueryOverlapping(1, 100);
        results.Sort((a, b) => a.Start.CompareTo(b.Start));
        Assert.That(results.Count, Is.EqualTo(3));
        Assert.That(results[0].Start, Is.EqualTo(10));
        Assert.That(results[0].End, Is.EqualTo(11));
        Assert.That(results[0].Value, Is.EqualTo("A"));
        Assert.That(results[1].Start, Is.EqualTo(12));
        Assert.That(results[1].End, Is.EqualTo(18));
        Assert.That(results[1].Value, Is.EqualTo("B"));
        Assert.That(results[2].Start, Is.EqualTo(19));
        Assert.That(results[2].End, Is.EqualTo(20));
        Assert.That(results[2].Value, Is.EqualTo("A"));
    }

    [Test]
    public void DeletePartialOverlapTest()
    {
        set.Insert(10, 20, "A");
        set.Delete(15, 25);

        var results = set.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Start, Is.EqualTo(10));
        Assert.That(results[0].End, Is.EqualTo(14));
        Assert.That(results[0].Value, Is.EqualTo("A"));
    }

    [Test]
    public void DeleteCompleteOverlapTest()
    {
        set.Insert(10, 20, "A");
        set.Delete(5, 25);

        var results = set.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(0));
    }

    [Test]
    public void InsertAdjacentIntervalsMergeTest()
    {
        // 插入两个相邻的区间（值相同），应该合并成一条
        set.Insert(147457, 163840, "Value1");
        set.Insert(163841, 180224, "Value1");

        var results = set.QueryOverlapping(1, 200000);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Start, Is.EqualTo(147457));
        Assert.That(results[0].End, Is.EqualTo(180224));
        Assert.That(results[0].Value, Is.EqualTo("Value1"));
    }

    [Test]
    public void InsertAdjacentIntervalsDifferentValuesTest()
    {
        // 插入两个相邻的区间（值不同），不应该合并
        set.Insert(10, 20, "A");
        set.Insert(21, 30, "B");

        var results = set.QueryOverlapping(1, 100);
        results.Sort((a, b) => a.Start.CompareTo(b.Start));
        Assert.That(results.Count, Is.EqualTo(2));
        Assert.That(results[0].Start, Is.EqualTo(10));
        Assert.That(results[0].End, Is.EqualTo(20));
        Assert.That(results[0].Value, Is.EqualTo("A"));
        Assert.That(results[1].Start, Is.EqualTo(21));
        Assert.That(results[1].End, Is.EqualTo(30));
        Assert.That(results[1].Value, Is.EqualTo("B"));
    }
}

