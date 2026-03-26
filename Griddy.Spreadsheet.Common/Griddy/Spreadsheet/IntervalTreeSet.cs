namespace Griddy.Spreadsheet.Common;

/// <summary>
/// Represents an interval with start and end points.
/// </summary>
public class Interval
{
    public int Start { get; private set; }
    public int End { get; private set; }

    public Interval(int start, int end)
    {
        if (start > end)
            throw new ArgumentException("Start cannot be greater than end.");

        Start = start;
        End = end;
    }

    /// <summary>
    /// Checks if two intervals overlap.
    /// </summary>
    public bool Overlaps(Interval other)
    {
        return Start <= other.End && other.Start <= End;
    }

    /// <summary>
    /// Checks if two intervals are adjacent.
    /// </summary>
    public bool IsAdjacent(Interval other)
    {
        return Start == other.End + 1 || End + 1 == other.Start;
    }
    
    public bool Contains(Interval other)
    {
         return Start <= other.Start && End >= other.End;
    }

    public override string ToString()
    {
        return $"[{Start}, {End}]";
    }
}

/// <summary>
/// A tree structure for storing non-overlapping intervals that can be merged when adjacent.
/// Implemented using a Red-Black Tree for efficient operations.
/// </summary>
public class IntervalTreeSet<T>
{
    // Red-Black Tree node
    private class Node
    {
        public Interval Interval { get; set; }
        public T Value { get; set; }
        public Node Left { get; set; }
        public Node Right { get; set; }
        public Node Parent { get; set; }
        public bool IsRed { get; set; }

        public Node(Interval interval, T value)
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

    public IntervalTreeSet()
    {
        _root = null;
    }

    /// <summary>
    /// Gets all intervals in the tree.
    /// </summary>
    public IEnumerable<(Interval interval, T value)> Intervals => InOrderTraversal();

    /// <summary>
    /// Inserts a new interval into the tree with an associated value.
    /// If the new interval overlaps with existing intervals, adjusts the existing intervals to remove overlapping regions.
    /// If the new interval is adjacent to existing intervals with the same value, merges them.
    /// </summary>
    public void Insert(int start, int end, T value)
    {
        var newInterval = new Interval(start, end);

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
        var intervalsToAdd = new List<(Interval interval, T value)>();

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
    private void InsertNode(Interval interval, T value)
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
    public void Delete(int start, int end)
    {
        var deleteInterval = new Interval(start, end);
        Delete(deleteInterval);
    }

    /// <summary>
    /// Deletes an interval from the tree.
    /// Only removes the overlapping portion.
    /// </summary>
    public void Delete(Interval deleteInterval)
    {
        var overlappingIntervals = FindOverlappingIntervals(deleteInterval);

        if (overlappingIntervals.Count == 0)
            return; // Nothing to delete

        var intervalsToAdd = new List<(Interval interval, T value)>();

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
    public void Update(int start, int end, T newValue)
    {
        // First delete the interval
        Delete(start, end);

        // Then insert the new interval with the new value
        Insert(start, end, newValue);
    }

    /// <summary>
    /// Finds all intervals that overlap with the given interval.
    /// </summary>
    public IEnumerable<(Interval interval, T value)> FindOverlapping(int start, int end)
    {
        var searchInterval = new Interval(start, end);
        var result = new List<(Interval interval, T value)>();
        FindOverlapping(_root, searchInterval, result);
        return result;
    }

    private void FindOverlapping(Node node, Interval searchInterval, List<(Interval interval, T value)> result)
    {
        if (node == null)
            return;

        if (node.Interval.Overlaps(searchInterval))
            result.Add((node.Interval, node.Value));

        // Check left subtree if it might contain overlapping intervals
        if (node.Left != null && node.Left.Interval.Start <= searchInterval.End)
            FindOverlapping(node.Left, searchInterval, result);

        // Check right subtree if it might contain overlapping intervals
        if (node.Right != null && node.Right.Interval.Start <= searchInterval.End)
            FindOverlapping(node.Right, searchInterval, result);
    }

    /// <summary>
    /// Finds all nodes and their intervals that overlap with the given interval.
    /// </summary>
    private List<(Node node, Interval interval)> FindOverlappingIntervals(Interval searchInterval)
    {
        var result = new List<(Node node, Interval interval)>();
        FindOverlappingIntervals(_root, searchInterval, result);
        return result;
    }

    private void FindOverlappingIntervals(Node node, Interval searchInterval,
        List<(Node node, Interval interval)> result)
    {
        if (node == null)
            return;

        if (node.Interval.Overlaps(searchInterval))
            result.Add((node, node.Interval));

        // Check left subtree if it might contain overlapping intervals
        if (node.Left != null && node.Left.Interval.Start <= searchInterval.End)
            FindOverlappingIntervals(node.Left, searchInterval, result);

        // Check right subtree if it might contain overlapping intervals
        if (node.Right != null && node.Right.Interval.Start <= searchInterval.End)
            FindOverlappingIntervals(node.Right, searchInterval, result);
    }

    /// <summary>
    /// Checks if a point is covered by any interval in the tree.
    /// </summary>
    public bool ContainsPoint(int point)
    {
        return FindNodeContainingPoint(_root, point) != null;
    }

    private Node FindNodeContainingPoint(Node node, int point)
    {
        if (node == null)
            return null;

        if (node.Interval.Start <= point && point <= node.Interval.End)
            return node;

        if (node.Left != null && node.Left.Interval.Start <= point)
        {
            var leftResult = FindNodeContainingPoint(node.Left, point);
            if (leftResult != null)
                return leftResult;
        }

        if (node.Right != null && node.Right.Interval.Start <= point)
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
    public T GetValueAtPoint(int point)
    {
        var node = FindNodeContainingPoint(_root, point);
        return node != null ? node.Value : default(T);
    }

    /// <summary>
    /// Performs in-order traversal of the tree.
    /// </summary>
    private IEnumerable<(Interval interval, T value)> InOrderTraversal()
    {
        var result = new List<(Interval interval, T value)>();
        InOrderTraversal(_root, result);
        return result;
    }

    private void InOrderTraversal(Node node, List<(Interval interval, T value)> result)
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

        var mergedIntervals = new List<(Interval interval, T value)>();
        var currentItem = intervals[0];

        for (int i = 1; i < intervals.Count; i++)
        {
            var nextItem = intervals[i];

            // Check if intervals are adjacent and have the same value
            if (currentItem.interval.IsAdjacent(nextItem.interval) &&
                EqualityComparer<T>.Default.Equals(currentItem.value, nextItem.value))
            {
                // Merge intervals
                int newStart = Math.Min(currentItem.interval.Start, nextItem.interval.Start);
                int newEnd = Math.Max(currentItem.interval.End, nextItem.interval.End);
                currentItem = (new Interval(newStart, newEnd), currentItem.value);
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

/// <summary>
/// Extension methods for Interval class to support subtraction operation.
/// </summary>
public static class IntervalExtensions
{
    /// <summary>
    /// Subtracts another interval from this interval.
    /// </summary>
    public static Interval[] Subtract(this Interval interval, Interval other)
    {
        if (!interval.Overlaps(other))
            return new[] { new Interval(interval.Start, interval.End) };

        // No overlap case is already handled above
        if (other.Start <= interval.Start && other.End >= interval.End)
            return new Interval[0]; // Completely covered

        if (other.Start <= interval.Start)
        {
            // Overlap at the beginning
            return new[] { new Interval(other.End + 1, interval.End) };
        }
        else if (other.End >= interval.End)
        {
            // Overlap at the end
            return new[] { new Interval(interval.Start, other.Start - 1) };
        }
        else
        {
            // Overlap in the middle
            return new[]
            {
                new Interval(interval.Start, other.Start - 1),
                new Interval(other.End + 1, interval.End)
            };
        }
    }

    /// <summary>
    /// Subtracts another interval from this interval.
    /// </summary>
    public static IntervalLong[] Subtract(this IntervalLong interval, IntervalLong other)
    {
        if (!interval.Overlaps(other))
            return new[] { new IntervalLong(interval.Start, interval.End) };

        // No overlap case is already handled above
        if (other.Start <= interval.Start && other.End >= interval.End)
            return new IntervalLong[0]; // Completely covered

        if (other.Start <= interval.Start)
        {
            // Overlap at the beginning
            return new[] { new IntervalLong(other.End + 1, interval.End) };
        }
        else if (other.End >= interval.End)
        {
            // Overlap at the end
            return new[] { new IntervalLong(interval.Start, other.Start - 1) };
        }
        else
        {
            // Overlap in the middle
            return new[]
            {
                new IntervalLong(interval.Start, other.Start - 1),
                new IntervalLong(other.End + 1, interval.End)
            };
        }
    }

    /// <summary>
    /// Subtracts another interval from this interval.
    /// </summary>
    public static IntervalShort[] Subtract(this IntervalShort interval, IntervalShort other)
    {
        if (!interval.Overlaps(other))
            return new[] { new IntervalShort(interval.Start, interval.End) };

        // No overlap case is already handled above
        if (other.Start <= interval.Start && other.End >= interval.End)
            return new IntervalShort[0]; // Completely covered

        if (other.Start <= interval.Start)
        {
            // Overlap at the beginning
            return new[] { new IntervalShort((short)(other.End + 1), interval.End) };
        }
        else if (other.End >= interval.End)
        {
            // Overlap at the end
            return new[] { new IntervalShort(interval.Start, (short)(other.Start - 1)) };
        }
        else
        {
            // Overlap in the middle
            return new[]
            {
                new IntervalShort(interval.Start, (short)(other.Start - 1)),
                new IntervalShort((short)(other.End + 1), interval.End)
            };
        }
    }
}