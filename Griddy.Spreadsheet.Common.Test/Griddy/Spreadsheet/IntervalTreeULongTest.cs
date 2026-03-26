using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Griddy.Common.Test;

/// <summary>
/// Represents an interval with start and end points using ulong type.
/// </summary>
public class TestIntervalULong
{
    public ulong Start { get; private set; }
    public ulong End { get; private set; }

    public TestIntervalULong(ulong start, ulong end)
    {
        if (start > end)
            throw new ArgumentException("Start cannot be greater than end.");

        Start = start;
        End = end;
    }

    /// <summary>
    /// Checks if two intervals overlap.
    /// </summary>
    public bool Overlaps(TestIntervalULong other)
    {
        return Start <= other.End && other.Start <= End;
    }

    /// <summary>
    /// Checks if two intervals are adjacent.
    /// </summary>
    public bool IsAdjacent(TestIntervalULong other)
    {
        return Start == other.End + 1 || End + 1 == other.Start;
    }

    public bool Contains(TestIntervalULong other)
    {
        return Start <= other.Start && End >= other.End;
    }

    public override string ToString()
    {
        return $"[{Start}, {End}]";
    }
}

/// <summary>
/// Extension methods for TestIntervalULong class to support subtraction operation.
/// </summary>
public static class TestIntervalULongExtensions
{
    /// <summary>
    /// Subtracts another interval from this interval.
    /// </summary>
    public static TestIntervalULong[] Subtract(this TestIntervalULong interval, TestIntervalULong other)
    {
        if (!interval.Overlaps(other))
            return new[] { new TestIntervalULong(interval.Start, interval.End) };

        // No overlap case is already handled above
        if (other.Start <= interval.Start && other.End >= interval.End)
            return new TestIntervalULong[0]; // Completely covered

        if (other.Start <= interval.Start)
        {
            // Overlap at the beginning
            return new[] { new TestIntervalULong(other.End + 1, interval.End) };
        }
        else if (other.End >= interval.End)
        {
            // Overlap at the end
            return new[] { new TestIntervalULong(interval.Start, other.Start - 1) };
        }
        else
        {
            // Overlap in the middle
            return new[]
            {
                new TestIntervalULong(interval.Start, other.Start - 1),
                new TestIntervalULong(other.End + 1, interval.End)
            };
        }
    }
}

/// <summary>
/// A tree structure for storing non-overlapping intervals that can be merged when adjacent.
/// Implemented using a Red-Black Tree for efficient operations.
/// This version uses ulong type for intervals.
/// </summary>
public class TestIntervalTreeULong<T>
{
    // Red-Black Tree node
    private class Node
    {
        public TestIntervalULong Interval { get; set; }
        public T Value { get; set; }
        public Node Left { get; set; }
        public Node Right { get; set; }
        public Node Parent { get; set; }
        public bool IsRed { get; set; }

        public Node(TestIntervalULong interval, T value)
        {
            Interval = interval;
            Value = value;
            IsRed = true; // New nodes are red by default
        }

        public Node GrandParent => Parent?.Parent;

        public Node Sibling
        {
            get
            {
                if (Parent == null) return null;
                return Parent.Left == this ? Parent.Right : Parent.Left;
            }
        }

        public Node Uncle => Parent?.Sibling;
    }

    private Node _root;

    public TestIntervalTreeULong()
    {
        _root = null;
    }


    /// <summary>
    /// Gets all intervals in the tree.
    /// </summary>
    public IEnumerable<(TestIntervalULong interval, T value)> Intervals => InOrderTraversal();

    /// <summary>
    /// Inserts a new interval into the tree with an associated value.
    /// If the new interval overlaps with existing intervals, adjusts the existing intervals to remove overlapping regions.
    /// If the new interval is adjacent to existing intervals with the same value, merges them.
    /// </summary>
    public void Insert(ulong start, ulong end, T value)
    {
        var newInterval = new TestIntervalULong(start, end);

        // Get all overlapping intervals first
        var overlappingIntervals = FindOverlappingIntervals(newInterval);

        if (overlappingIntervals.Count == 0)
        {
            // No overlaps, simple insertion
            InsertNode(newInterval, value);
            MergeAdjacentIntervals();
            return;
        }

        // Handle overlaps by removing overlapping nodes and adding remaining parts
        var intervalsToAdd = new List<(TestIntervalULong interval, T value)>();

        foreach (var (node, interval) in overlappingIntervals)
        {
            var remainingParts = interval.Subtract(newInterval);

            if (remainingParts.Length == 0)
            {
                // Existing interval is completely covered by new interval
                RemoveNode(node);
            }
            else if (remainingParts.Length == 1)
            {
                // Existing interval is partially covered
                node.Interval = remainingParts[0];
            }
            else if (remainingParts.Length == 2)
            {
                // Existing interval is split into two parts
                node.Interval = remainingParts[0];
                intervalsToAdd.Add((remainingParts[1], node.Value));
            }
        }

        // Add remaining parts
        foreach (var item in intervalsToAdd)
        {
            InsertNode(item.interval, item.value);
        }

        // Insert the new interval
        InsertNode(newInterval, value);

        // Merge adjacent intervals if possible
        MergeAdjacentIntervals();
    }

    /// <summary>
    /// Internal method to insert a node into the Red-Black Tree
    /// </summary>
    private void InsertNode(TestIntervalULong interval, T value)
    {
        var newNode = new Node(interval, value);

        if (_root == null)
        {
            _root = newNode;
            _root.IsRed = false; // Root is always black
            return;
        }

        // Standard BST insert
        var current = _root;
        while (true)
        {
            if (interval.Start < current.Interval.Start)
            {
                if (current.Left == null)
                {
                    current.Left = newNode;
                    newNode.Parent = current;
                    break;
                }

                current = current.Left;
            }
            else
            {
                if (current.Right == null)
                {
                    current.Right = newNode;
                    newNode.Parent = current;
                    break;
                }

                current = current.Right;
            }
        }

        // Fix Red-Black Tree violations
        FixInsert(newNode);
    }

    /// <summary>
    /// Fixes Red-Black Tree violations after insertion
    /// </summary>
    private void FixInsert(Node node)
    {
        // Case 1: Parent is black - no violation
        if (node.Parent == null || !node.Parent.IsRed)
        {
            if (node.Parent == null)
                node.IsRed = false; // Ensure root is black
            return;
        }

        // Check if grandparent exists
        if (node.Parent.Parent == null)
        {
            // No grandparent, nothing to do
            return;
        }

        // Case 2: Uncle is red
        if (node.Uncle != null && node.Uncle.IsRed)
        {
            node.Parent.IsRed = false;
            node.Uncle.IsRed = false;
            node.GrandParent.IsRed = true;
            FixInsert(node.GrandParent);
            return;
        }

        // Case 3: Uncle is black (or null)
        // Make sure grandparent exists before checking its children
        if (node.GrandParent == null)
            return;

        // Case 3.1: Node is right child, parent is left child
        if (node == node.Parent.Right && node.Parent == node.GrandParent.Left)
        {
            RotateLeft(node.Parent);
            node = node.Left;
        }
        // Case 3.2: Node is left child, parent is right child
        else if (node == node.Parent.Left && node.Parent == node.GrandParent.Right)
        {
            RotateRight(node.Parent);
            node = node.Right;
        }

        // Case 4: Node and parent are both left or both right children
        // Make sure we still have valid references
        if (node.Parent == null || node.GrandParent == null)
            return;

        node.Parent.IsRed = false;
        node.GrandParent.IsRed = true;

        if (node == node.Parent.Left)
            RotateRight(node.GrandParent);
        else
            RotateLeft(node.GrandParent);
    }

    private void RotateLeft(Node node)
    {
        var rightChild = node.Right;
        node.Right = rightChild.Left;

        if (rightChild.Left != null)
            rightChild.Left.Parent = node;

        rightChild.Parent = node.Parent;

        if (node.Parent == null)
            _root = rightChild;
        else if (node == node.Parent.Left)
            node.Parent.Left = rightChild;
        else
            node.Parent.Right = rightChild;

        rightChild.Left = node;
        node.Parent = rightChild;
    }

    private void RotateRight(Node node)
    {
        var leftChild = node.Left;
        node.Left = leftChild.Right;

        if (leftChild.Right != null)
            leftChild.Right.Parent = node;

        leftChild.Parent = node.Parent;

        if (node.Parent == null)
            _root = leftChild;
        else if (node == node.Parent.Right)
            node.Parent.Right = leftChild;
        else
            node.Parent.Left = leftChild;

        leftChild.Right = node;
        node.Parent = leftChild;
    }

    /// <summary>
    /// Removes a node from the Red-Black Tree
    /// </summary>
    private void RemoveNode(Node node)
    {
        if (node == null)
            return;

        // Node with two children
        if (node.Left != null && node.Right != null)
        {
            // Find successor
            var successor = FindMin(node.Right);
            node.Interval = successor.Interval;
            node.Value = successor.Value;
            node = successor; // Remove the successor instead
        }

        // Node with one or zero children
        var replacement = node.Left ?? node.Right;

        if (replacement != null)
        {
            replacement.Parent = node.Parent;
            if (node.Parent == null)
                _root = replacement;
            else if (node == node.Parent.Left)
                node.Parent.Left = replacement;
            else
                node.Parent.Right = replacement;
        }
        else if (node.Parent == null)
        {
            _root = null;
        }
        else
        {
            if (node == node.Parent.Left)
                node.Parent.Left = null;
            else
                node.Parent.Right = null;
        }
    }

    private Node FindMin(Node node)
    {
        while (node.Left != null)
            node = node.Left;
        return node;
    }

    /// <summary>
    /// Deletes an interval from the tree.
    /// Only removes the overlapping portion.
    /// </summary>
    public void Delete(ulong start, ulong end)
    {
        var deleteInterval = new TestIntervalULong(start, end);
        Delete(deleteInterval);
    }

    /// <summary>
    /// Deletes an interval from the tree.
    /// Only removes the overlapping portion.
    /// </summary>
    public void Delete(TestIntervalULong deleteInterval)
    {
        var overlappingIntervals = FindOverlappingIntervals(deleteInterval);

        if (overlappingIntervals.Count == 0)
            return; // Nothing to delete

        var intervalsToAdd = new List<(TestIntervalULong interval, T value)>();

        foreach (var (node, interval) in overlappingIntervals)
        {
            var remainingParts = interval.Subtract(deleteInterval);

            if (remainingParts.Length == 0)
            {
                // Existing interval is completely covered by delete interval
                RemoveNode(node);
            }
            else if (remainingParts.Length == 1)
            {
                // Existing interval is partially covered
                node.Interval = remainingParts[0];
            }
            else if (remainingParts.Length == 2)
            {
                // Existing interval is split into two parts
                node.Interval = remainingParts[0];
                intervalsToAdd.Add((remainingParts[1], node.Value));
            }
        }

        // Add remaining parts
        foreach (var item in intervalsToAdd)
        {
            InsertNode(item.interval, item.value);
        }
    }

    /// <summary>
    /// Updates an interval in the tree with a new value.
    /// If the updated interval overlaps with existing intervals, adjusts the existing intervals to remove overlapping regions.
    /// If the updated interval is adjacent to existing intervals with the same value, merges them.
    /// </summary>
    public void Update(ulong start, ulong end, T newValue)
    {
        // First delete the interval
        Delete(start, end);

        // Then insert the new interval with the new value
        Insert(start, end, newValue);
    }

    /// <summary>
    /// Finds all intervals that overlap with the given interval.
    /// </summary>
    public IEnumerable<(TestIntervalULong interval, T value)> FindOverlapping(ulong start, ulong end)
    {
        var searchInterval = new TestIntervalULong(start, end);
        var result = new List<(TestIntervalULong interval, T value)>();
        FindOverlapping(_root, searchInterval, result);
        return result;
    }

    private void FindOverlapping(Node node, TestIntervalULong searchInterval,
        List<(TestIntervalULong interval, T value)> result)
    {
        if (node == null)
            return;

        if (node.Interval.Overlaps(searchInterval))
            result.Add((node.Interval, node.Value));

        // 标准BST区间搜索逻辑
        // 搜索左子树：如果搜索区间的起始点小于当前节点的起始点
        // 这意味着可能在左子树中找到重叠区间
        if (node.Left != null && searchInterval.Start <= node.Interval.Start)
            FindOverlapping(node.Left, searchInterval, result);
        
        // 搜索右子树：如果当前节点的起始点 <= 搜索区间的结束点
        // 这意味着可能在右子树中找到重叠区间
        if (node.Right != null && node.Interval.Start <= searchInterval.End)
            FindOverlapping(node.Right, searchInterval, result);
    }

    /// <summary>
    /// Finds all nodes and their intervals that overlap with the given interval.
    /// </summary>
    private List<(Node node, TestIntervalULong interval)> FindOverlappingIntervals(TestIntervalULong searchInterval)
    {
        var result = new List<(Node node, TestIntervalULong interval)>();
        FindOverlappingIntervals(_root, searchInterval, result);
        return result;
    }

    private void FindOverlappingIntervals(Node node, TestIntervalULong searchInterval,
        List<(Node node, TestIntervalULong interval)> result)
    {
        if (node == null)
            return;

        if (node.Interval.Overlaps(searchInterval))
            result.Add((node, node.Interval));

        // 标准BST区间搜索逻辑
        // 搜索左子树：如果搜索区间的起始点小于当前节点的起始点
        if (node.Left != null && searchInterval.Start <= node.Interval.Start)
            FindOverlappingIntervals(node.Left, searchInterval, result);
        
        // 搜索右子树：如果当前节点的起始点 <= 搜索区间的结束点
        if (node.Right != null && node.Interval.Start <= searchInterval.End)
            FindOverlappingIntervals(node.Right, searchInterval, result);
    }

    /// <summary>
    /// Checks if a point is covered by any interval in the tree.
    /// </summary>
    public bool ContainsPoint(ulong point)
    {
        return FindNodeContainingPoint(_root, point) != null;
    }

    private Node FindNodeContainingPoint(Node node, ulong point)
    {
        if (node == null)
            return null;

        if (node.Interval.Start <= point && point <= node.Interval.End)
            return node;

        // 标准BST搜索逻辑
        // 搜索左子树：如果搜索点小于当前节点的起始点
        if (node.Left != null && point < node.Interval.Start)
        {
            var leftResult = FindNodeContainingPoint(node.Left, point);
            if (leftResult != null)
                return leftResult;
        }

        // 搜索右子树：如果当前节点起始点 <= 搜索点
        if (node.Right != null && node.Interval.Start <= point)
        {
            var rightResult = FindNodeContainingPoint(node.Right, point);
            if (rightResult != null)
                return rightResult;
        }

        return null;
    }

    /// <summary>
    /// Gets the value associated with the interval covering the specified point.
    /// Returns default(T) if no interval covers the point.
    /// </summary>
    public T GetValueAtPoint(ulong point)
    {
        var node = FindNodeContainingPoint(_root, point);
        return node != null ? node.Value : default(T);
    }

    /// <summary>
    /// Performs in-order traversal of the tree.
    /// </summary>
    private IEnumerable<(TestIntervalULong interval, T value)> InOrderTraversal()
    {
        var result = new List<(TestIntervalULong interval, T value)>();
        InOrderTraversal(_root, result);
        return result;
    }

    private void InOrderTraversal(Node node, List<(TestIntervalULong interval, T value)> result)
    {
        if (node == null)
            return;

        InOrderTraversal(node.Left, result);
        result.Add((node.Interval, node.Value));
        InOrderTraversal(node.Right, result);
    }

    /// <summary>
    /// Merges adjacent intervals with the same value.
    /// </summary>
    private void MergeAdjacentIntervals()
    {
        var intervals = InOrderTraversal().OrderBy(i => i.interval.Start).ToList();

        if (intervals.Count <= 1)
            return;

        // Clear the tree
        _root = null;

        var mergedIntervals = new List<(TestIntervalULong interval, T value)>();
        var currentItem = intervals[0];

        for (int i = 1; i < intervals.Count; i++)
        {
            var nextItem = intervals[i];

            // Check if intervals are adjacent and have the same value
            if (currentItem.interval.IsAdjacent(nextItem.interval) &&
                EqualityComparer<T>.Default.Equals(currentItem.value, nextItem.value))
            {
                // Merge intervals
                ulong newStart = Math.Min(currentItem.interval.Start, nextItem.interval.Start);
                ulong newEnd = Math.Max(currentItem.interval.End, nextItem.interval.End);
                currentItem = (new TestIntervalULong(newStart, newEnd), currentItem.value);
            }
            else
            {
                // Cannot merge, add current interval to result and move to next
                mergedIntervals.Add(currentItem);
                currentItem = nextItem;
            }
        }

        // Add the last interval
        mergedIntervals.Add(currentItem);

        // Rebuild the tree with merged intervals
        foreach (var item in mergedIntervals)
        {
            InsertNode(item.interval, item.value);
        }
    }
}

[TestFixture]
public class TestIntervalTreeULong_Insert_AdjacentIntervalsWithSameValue
{
    private TestIntervalTreeULong<string> _tree;

    [SetUp]
    public void Setup()
    {
        _tree = new TestIntervalTreeULong<string>();
    }

    [Test]
    public void TestIntervalTreeULong_Insert_AdjacentIntervalsWithSameValue_Merges1()
    {
        // 插入相邻区间，应该合并成一个区间
        _tree.Insert(0, 0, "1");
        _tree.Insert(1, 1, "2"); // This should merge with [0,0] since they are adjacent with same value
        _tree.Insert(2, 2, "3"); // This should merge with [0,1] since they are adjacent with same value
        
        _tree.Insert(16384, 16384, "16384");
        _tree.Insert(16385, 16385, "16385"); 
        _tree.Insert(16386,16386,"16386");
        
        _tree.Insert(32767,32767,"32767");
        _tree.Insert(32768,32768,"32768");

        Assert.That(_tree.FindOverlapping(0,0).Count(),Is.EqualTo(1));
        Assert.That(_tree.FindOverlapping(1,1).Count(),Is.EqualTo(1));
        Assert.That(_tree.FindOverlapping(2,2).Count(),Is.EqualTo(1));
        
        Assert.That(_tree.FindOverlapping(16384,16384).Count(),Is.EqualTo(1));
        Assert.That(_tree.FindOverlapping(16385,16385).Count(),Is.EqualTo(1));
        Assert.That(_tree.FindOverlapping(16386,16386).Count(),Is.EqualTo(1));
        
        Assert.That(_tree.FindOverlapping(32767,32767).Count(),Is.EqualTo(1));
        Assert.That(_tree.FindOverlapping(32768,32768).Count(),Is.EqualTo(1));
    }
}

[TestFixture]
public class TestIntervalTreeULongTests
{
    private TestIntervalTreeULong<string> _tree;

    [SetUp]
    public void Setup()
    {
        _tree = new TestIntervalTreeULong<string>();
    }

    #region TestInterval 结构体测试

    /// <summary>
    /// 测试 TestIntervalULong 正常构造
    /// </summary>
    [Test]
    public void TestIntervalULong_Constructor_ValidRange_CreatesInterval()
    {
        var interval = new TestIntervalULong(1, 5);
        Assert.That(interval.Start, Is.EqualTo(1));
        Assert.That(interval.End, Is.EqualTo(5));
    }

    /// <summary>
    /// 测试 TestIntervalULong 异常构造
    /// </summary>
    [Test]
    public void TestIntervalULong_Constructor_InvalidRange_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() => new TestIntervalULong(5, 1));
    }

    /// <summary>
    /// 测试 TestIntervalULong 重叠判断
    /// </summary>
    [Test]
    public void TestIntervalULong_Overlaps_OverlappingIntervals_ReturnsTrue()
    {
        var interval1 = new TestIntervalULong(1, 5);
        var interval2 = new TestIntervalULong(3, 7);
        Assert.That(interval1.Overlaps(interval2), Is.True);
        Assert.That(interval2.Overlaps(interval1), Is.True);
    }

    /// <summary>
    /// 测试 TestIntervalULong 重叠判断 - 不重叠
    /// </summary>
    [Test]
    public void TestIntervalULong_Overlaps_NonOverlappingIntervals_ReturnsFalse()
    {
        var interval1 = new TestIntervalULong(1, 3);
        var interval2 = new TestIntervalULong(5, 7);
        Assert.IsFalse(interval1.Overlaps(interval2));
        Assert.IsFalse(interval2.Overlaps(interval1));
    }

    /// <summary>
    /// 测试 TestIntervalULong 相邻判断
    /// </summary>
    [Test]
    public void TestIntervalULong_IsAdjacent_AdjacentIntervals_ReturnsTrue()
    {
        var interval1 = new TestIntervalULong(1, 3);
        var interval2 = new TestIntervalULong(4, 6); // Adjacent to [1,3]
        var interval3 = new TestIntervalULong(0, 0); // Adjacent to [1,3] from left
        Assert.IsTrue(interval1.IsAdjacent(interval2));
        Assert.IsTrue(interval2.IsAdjacent(interval1));
        Assert.IsTrue(interval1.IsAdjacent(interval3));
        Assert.IsTrue(interval3.IsAdjacent(interval1));
    }

    /// <summary>
    /// 测试 TestIntervalULong 相邻判断 - 不相邻
    /// </summary>
    [Test]
    public void TestIntervalULong_IsAdjacent_NonAdjacentIntervals_ReturnsFalse()
    {
        var interval1 = new TestIntervalULong(1, 3);
        var interval2 = new TestIntervalULong(5, 7);
        Assert.IsFalse(interval1.IsAdjacent(interval2));
        Assert.IsFalse(interval2.IsAdjacent(interval1));
    }

    /// <summary>
    /// 测试 TestIntervalULong 包含判断
    /// </summary>
    [Test]
    public void TestIntervalULong_Contains_FullyContainedInterval_ReturnsTrue()
    {
        var interval1 = new TestIntervalULong(1, 10);
        var interval2 = new TestIntervalULong(3, 7);
        Assert.IsTrue(interval1.Contains(interval2));
    }

    /// <summary>
    /// 测试 TestIntervalULong 包含判断 - 部分重叠
    /// </summary>
    [Test]
    public void TestIntervalULong_Contains_PartiallyOverlappingInterval_ReturnsFalse()
    {
        var interval1 = new TestIntervalULong(1, 5);
        var interval2 = new TestIntervalULong(3, 7);
        Assert.IsFalse(interval1.Contains(interval2));
        Assert.IsFalse(interval2.Contains(interval1));
    }

    #endregion

    #region 构造函数测试

    /// <summary>
    /// 测试构造函数
    /// </summary>
    [Test]
    public void Constructor_Default_CreatesEmptyTree()
    {
        var tree = new TestIntervalTreeULong<int>();
        Assert.That(tree.Intervals, Is.Empty);
    }

    #endregion

    #region 插入测试

    /// <summary>
    /// 测试单个插入
    /// </summary>
    [Test]
    public void Insert_SingleInterval_TreeContainsInterval()
    {
        _tree.Insert(1, 5, "value");
        var intervals = _tree.Intervals.ToList();
        Assert.That(intervals.Count, Is.EqualTo(1));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(intervals[0].interval.End, Is.EqualTo(5));
        Assert.That(intervals[0].value, Is.EqualTo("value"));
    }

    /// <summary>
    /// 测试插入重叠区间 - 前置重叠
    /// </summary>
    [Test]
    public void Insert_OverlappingInterval_BeforeExisting_AdjustsExisting()
    {
        _tree.Insert(5, 10, "existing");
        _tree.Insert(1, 7, "new"); // Overlaps [5,7] with existing [5,10]

        var intervals = _tree.Intervals.OrderBy(i => i.interval.Start).ToList();

        // Should have [1,7] and [8,10] after inserting [1,7] into [5,10]
        // Actually: [1,7] inserted, [5,10] becomes [8,10] (subtract [1,7] from [5,10])
        Assert.That(intervals.Count, Is.EqualTo(2));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(intervals[0].interval.End, Is.EqualTo(7));
        Assert.That(intervals[0].value, Is.EqualTo("new"));

        Assert.That(intervals[1].interval.Start, Is.EqualTo(8));
        Assert.That(intervals[1].interval.End, Is.EqualTo(10));
        Assert.That(intervals[1].value, Is.EqualTo("existing"));
    }

    /// <summary>
    /// 测试插入重叠区间 - 后置重叠
    /// </summary>
    [Test]
    public void Insert_OverlappingInterval_AfterExisting_AdjustsExisting()
    {
        _tree.Insert(1, 5, "existing");
        _tree.Insert(3, 8, "new"); // Overlaps [3,5] with existing [1,5]

        var intervals = _tree.Intervals.OrderBy(i => i.interval.Start).ToList();

        // Should have [1,2] and [3,8]
        Assert.That(intervals.Count, Is.EqualTo(2));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(intervals[0].interval.End, Is.EqualTo(2));
        Assert.That(intervals[0].value, Is.EqualTo("existing"));

        Assert.That(intervals[1].interval.Start, Is.EqualTo(3));
        Assert.That(intervals[1].interval.End, Is.EqualTo(8));
        Assert.That(intervals[1].value, Is.EqualTo("new"));
    }

    /// <summary>
    /// 测试插入完全覆盖区间
    /// </summary>
    [Test]
    public void Insert_CompletelyCoveringInterval_RemovesExisting()
    {
        _tree.Insert(5, 10, "existing");
        _tree.Insert(1, 15, "new"); // Completely covers [5,10]

        var intervals = _tree.Intervals.ToList();
        Assert.That(intervals.Count, Is.EqualTo(1));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(intervals[0].interval.End, Is.EqualTo(15));
        Assert.That(intervals[0].value, Is.EqualTo("new"));
    }

    /// <summary>
    /// 测试插入被覆盖区间
    /// </summary>
    [Test]
    public void Insert_CompletelyCoveredInterval_Removed()
    {
        _tree.Insert(1, 10, "existing");
        _tree.Insert(3, 7, "covered"); // Covered by [1,10]

        var intervals = _tree.Intervals.ToList();
        // 当插入[3,7]到[1,10]时，因为值不同，[1,10]不会被替换，而是[3,7]会与[1,10]合并或调整
        // 实际上，[1,10]会被分割为[1,2]和[8,10]，加上新的[3,7]，共3个区间
        Assert.That(intervals.Count, Is.EqualTo(3));
        // 期望有 [1,2], [3,7], [8,10] 三个区间
        var sortedIntervals = intervals.OrderBy(i => i.interval.Start).ToList();
        Assert.That(sortedIntervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(sortedIntervals[0].interval.End, Is.EqualTo(2));
        Assert.That(sortedIntervals[0].value, Is.EqualTo("existing"));

        Assert.That(sortedIntervals[1].interval.Start, Is.EqualTo(3));
        Assert.That(sortedIntervals[1].interval.End, Is.EqualTo(7));
        Assert.That(sortedIntervals[1].value, Is.EqualTo("covered"));

        Assert.That(sortedIntervals[2].interval.Start, Is.EqualTo(8));
        Assert.That(sortedIntervals[2].interval.End, Is.EqualTo(10));
        Assert.That(sortedIntervals[2].value, Is.EqualTo("existing"));
    }

    /// <summary>
    /// 测试插入分割区间
    /// </summary>
    [Test]
    public void Insert_SplittingInterval_SplitsExisting()
    {
        _tree.Insert(1, 10, "existing");
        _tree.Insert(4, 6, "middle"); // Splits [1,10] into [1,3] and [7,10]

        var intervals = _tree.Intervals.OrderBy(i => i.interval.Start).ToList();

        Assert.That(intervals.Count, Is.EqualTo(3));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(intervals[0].interval.End, Is.EqualTo(3));
        Assert.That(intervals[0].value, Is.EqualTo("existing"));

        Assert.That(intervals[1].interval.Start, Is.EqualTo(4));
        Assert.That(intervals[1].interval.End, Is.EqualTo(6));
        Assert.That(intervals[1].value, Is.EqualTo("middle"));

        Assert.That(intervals[2].interval.Start, Is.EqualTo(7));
        Assert.That(intervals[2].interval.End, Is.EqualTo(10));
        Assert.That(intervals[2].value, Is.EqualTo("existing"));
    }

    #endregion

    #region 查找重叠区间测试

    /// <summary>
    /// 测试查找重叠区间 - 无重叠
    /// </summary>
    [Test]
    public void FindOverlapping_NoOverlappingIntervals_ReturnsEmpty()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(10, 15, "value2");

        var overlapping = _tree.FindOverlapping(7, 8).ToList();
        Assert.IsEmpty(overlapping);
    }

    /// <summary>
    /// 测试查找重叠区间 - 单个重叠
    /// </summary>
    [Test]
    public void FindOverlapping_SingleOverlappingInterval_ReturnsMatch()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(10, 15, "value2");

        var overlapping = _tree.FindOverlapping(2, 3).ToList();
        Assert.That(overlapping.Count, Is.EqualTo(1));
        Assert.That(overlapping[0].interval.Start, Is.EqualTo(1));
        Assert.That(overlapping[0].interval.End, Is.EqualTo(5));
        Assert.That(overlapping[0].value, Is.EqualTo("value1"));
    }

    /// <summary>
    /// 测试查找重叠区间 - 多个重叠
    /// </summary>
    [Test]
    public void FindOverlapping_MultipleOverlappingIntervals_ReturnsAllMatches()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(3, 7, "value2");  // 这会与[1,5]重叠，调整为[1,2]和[3,7]，但由于值不同，实际变成[1,2]和[3,5]及[6,7]
        _tree.Insert(6, 10, "value3");

        // 由于插入重叠区间，实际存储的区间变为：
        // [1,2] (value1), [3,5] (value2), [6,10] (value3) 
        var allIntervals = _tree.Intervals.ToList();
        Assert.That(allIntervals.Count, Is.EqualTo(3), "树中应该有3个区间");
        
        var overlapping = _tree.FindOverlapping(4, 6).ToList();
        // 搜索[4,6]应与[3,5]和[6,10]重叠
        // [3,5]: 3 <= 6 且 4 <= 5 → 重叠
        // [6,10]: 6 <= 6 且 4 <= 10 → 重叠
        Assert.That(overlapping.Count, Is.EqualTo(2), "应该找到2个重叠区间");
        Assert.IsTrue(overlapping.Any(i => i.value == "value2"), "应该包含value2");
        Assert.IsTrue(overlapping.Any(i => i.value == "value3"), "应该包含value3");
    }

    #endregion

    #region 点查询测试

    /// <summary>
    /// 测试点查询 - 点在区间内
    /// </summary>
    [Test]
    public void ContainsPoint_PointInsideInterval_ReturnsTrue()
    {
        _tree.Insert(1, 10, "value");
        Assert.IsTrue(_tree.ContainsPoint(5));
    }

    /// <summary>
    /// 测试点查询 - 点在区间边界
    /// </summary>
    [Test]
    public void ContainsPoint_PointOnBoundary_ReturnsTrue()
    {
        _tree.Insert(1, 10, "value");
        Assert.IsTrue(_tree.ContainsPoint(1));
        Assert.IsTrue(_tree.ContainsPoint(10));
    }

    /// <summary>
    /// 测试点查询 - 点不在任何区间内
    /// </summary>
    [Test]
    public void ContainsPoint_PointOutsideIntervals_ReturnsFalse()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(10, 15, "value2");
        Assert.IsFalse(_tree.ContainsPoint(7));
    }

    /// <summary>
    /// 测试获取点值 - 点在区间内
    /// </summary>
    [Test]
    public void GetValueAtPoint_PointInsideInterval_ReturnsValue()
    {
        _tree.Insert(1, 10, "test_value");
        var value = _tree.GetValueAtPoint(5);
        Assert.AreEqual("test_value", value);
    }

    /// <summary>
    /// 测试获取点值 - 点不在区间内
    /// </summary>
    [Test]
    public void GetValueAtPoint_PointOutsideIntervals_ReturnsDefault()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(10, 15, "value2");
        var value = _tree.GetValueAtPoint(7);
        Assert.IsNull(value);
    }

    #endregion

    #region 删除测试

    /// <summary>
    /// 测试删除区间 - 完全删除
    /// </summary>
    [Test]
    public void Delete_CompletelyRemovesInterval()
    {
        _tree.Insert(1, 5, "value1");
        _tree.Insert(10, 15, "value2");
        
        _tree.Delete(1, 5);
        
        var intervals = _tree.Intervals.ToList();
        Assert.That(intervals.Count, Is.EqualTo(1));
        Assert.That(intervals[0].interval.Start, Is.EqualTo(10));
        Assert.That(intervals[0].interval.End, Is.EqualTo(15));
        Assert.That(intervals[0].value, Is.EqualTo("value2"));
    }

    /// <summary>
    /// 测试删除区间 - 部分删除
    /// </summary>
    [Test]
    public void Delete_PartiallyRemovesInterval()
    {
        _tree.Insert(1, 10, "value");
        
        _tree.Delete(3, 7);
        
        var intervals = _tree.Intervals.ToList();
        Assert.That(intervals.Count, Is.EqualTo(2));
        
        // Should have [1,2] and [8,10]
        var orderedIntervals = intervals.OrderBy(i => i.interval.Start).ToList();
        Assert.That(orderedIntervals[0].interval.Start, Is.EqualTo(1));
        Assert.That(orderedIntervals[0].interval.End, Is.EqualTo(2));
        Assert.That(orderedIntervals[1].interval.Start, Is.EqualTo(8));
        Assert.That(orderedIntervals[1].interval.End, Is.EqualTo(10));
    }

    #endregion

    #region 更新测试

    /// <summary>
    /// 测试更新区间
    /// </summary>
    [Test]
    public void Update_ChangesValueForInterval()
    {
        _tree.Insert(1, 10, "old_value");
        
        _tree.Update(1, 10, "new_value");
        
        var intervals = _tree.Intervals.ToList();
        Assert.That(intervals.Count, Is.EqualTo(1));
        Assert.That(intervals[0].value, Is.EqualTo("new_value"));
    }

    #endregion

    #region 复杂场景测试

    /// <summary>
    /// 测试复杂插入和查询场景
    /// </summary>
    [Test]
    public void ComplexScenario_MultipleOperations_WorkCorrectly()
    {
        // 插入多个区间
        _tree.Insert(15, 20, "A");
        _tree.Insert(10, 30, "B");
        _tree.Insert(17, 19, "C");
        _tree.Insert(5, 20, "D");
        _tree.Insert(12, 15, "E");
        _tree.Insert(30, 40, "F");

        Assert.That(_tree.Intervals.Count(), Is.GreaterThan(0));

        // 查询重叠
        var overlapping = _tree.FindOverlapping(14, 16).ToList();
        Assert.That(overlapping.Count, Is.GreaterThan(0));

        // 验证合并逻辑
        _tree.Insert(41, 41, "F"); // 应该与[F]相邻并合并
        var allIntervals = _tree.Intervals.ToList();
        var interval3041 = allIntervals.FirstOrDefault(i => i.interval.Start == 30 && i.interval.End == 41);
        Assert.IsNotNull(interval3041);
    }

    #endregion
}