using Griddy.Common;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class NonOverlappingIntervalTreeTest
{
    private NonOverlappingIntervalTree<int, string> tree;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        tree = new NonOverlappingIntervalTree<int, string>();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        tree.Clear();
    }

    [SetUp]
    public void Setup()
    {
        // tree.Insert(10, 20, "A");
    }


    [TearDown]
    public void TearDown()
    {
        tree.Clear();
    }

    [Test]
    public void InsertTest()
    {
        // 插入区间
        tree.Insert(10, 20, "A");
        tree.Insert(15, 25, "A"); // 值相同，自动合并为 [10, 25]

        List<NonOverlappingIntervalTree<int, string>.Interval> results = tree.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Low, Is.EqualTo(10));
        Assert.That(results[0].High, Is.EqualTo(25));
        tree.Insert(12, 18, "B"); // 值不同，会调整原有区间
        results = tree.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(3));
        {
            Assert.That(results[0].Low, Is.EqualTo(10));
            Assert.That(results[0].High, Is.EqualTo(11));
            Assert.That(results[0].Value, Is.EqualTo("A"));
        }
        {
            Assert.That(results[1].Low, Is.EqualTo(12));
            Assert.That(results[1].High, Is.EqualTo(18));
            Assert.That(results[1].Value, Is.EqualTo("B"));
        }
        {
            Assert.That(results[2].Low, Is.EqualTo(19));
            Assert.That(results[2].High, Is.EqualTo(25));
            Assert.That(results[2].Value, Is.EqualTo("A"));
        }
        //
        // // 删除区间
        // tree.Delete(14, 16); // 部分删除，自动调整
        //
        // // 查询
        // var results = tree.QueryOverlapping(10, 15);
    }

    [Test]
    public void DeleteTest()
    {
        // 插入区间
        tree.Insert(10, 20, "A");
        tree.Delete(10, 10);
        List<NonOverlappingIntervalTree<int, string>.Interval> results = tree.QueryOverlapping(1, 100);
        Assert.That(results.Count, Is.EqualTo(1));
        Assert.That(results[0].Low, Is.EqualTo(11));
        Assert.That(results[0].High, Is.EqualTo(20));
        Assert.That(results[0].Value, Is.EqualTo("A"));
    }

    [Test]
    public void QueryPointTest()
    {
        tree.Insert(10, 20, "A");
        {
            var result = tree.QueryPoint(1);
            Assert.That(result, Is.Null);
        }
        {
            var result = tree.QueryPoint(10);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value.Low, Is.EqualTo(10));
            Assert.That(result.Value.High, Is.EqualTo(20));
            Assert.That(result.Value.Value, Is.EqualTo("A"));
        }
        {
            var result = tree.QueryPoint(20);
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Value.Low, Is.EqualTo(10));
            Assert.That(result.Value.High, Is.EqualTo(20));
            Assert.That(result.Value.Value, Is.EqualTo("A"));
        }
    }

    [Test]
    public void QueryOverlappingTest()
    {
        tree.Insert(10, 20, "A");
        {
            List<NonOverlappingIntervalTree<int, string>.Interval> results = tree.QueryOverlapping(1, 100);
            Assert.That(results.Count, Is.EqualTo(1));
        }
        {
            List<NonOverlappingIntervalTree<int, string>.Interval> results = tree.QueryOverlapping(1, 10);
            Assert.That(results.Count, Is.EqualTo(1));
        }
        {
            List<NonOverlappingIntervalTree<int, string>.Interval> results = tree.QueryOverlapping(20, 90);
            Assert.That(results.Count, Is.EqualTo(1));
        }
    }

    [Test]
    public void ClearTest()
    {
        tree.Clear();
        Assert.That(tree.GetAllIntervals().Count, Is.EqualTo(0));
        Assert.IsTrue(tree.IsEmpty);
    }
}