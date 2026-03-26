namespace Griddy.Spreadsheet.Common;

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
