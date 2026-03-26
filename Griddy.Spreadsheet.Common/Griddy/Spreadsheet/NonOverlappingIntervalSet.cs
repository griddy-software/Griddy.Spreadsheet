using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 不重叠区间集合（基于红黑树）
/// 特性：
/// 1. 区间不能重叠
/// 2. 插入时自动合并相同值的重叠区间
/// 3. 插入时自动调整不同值的重叠区间
/// 4. 删除时自动调整部分重叠的区间
/// </summary>
/// <typeparam name="TValue">区间关联的值类型</typeparam>
public class NonOverlappingIntervalSet<TValue>
{
    private Node? _root;
    private int _count;

    /// <summary>
    /// 获取树中区间的数量
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// 判断树是否为空
    /// </summary>
    public bool IsEmpty => _root == null;

    /// <summary>
    /// 红黑树节点
    /// </summary>
    private class Node
    {
        public IntervalULong Interval { get; set; }
        public TValue Value { get; set; }
        public ulong Max { get; set; } // 子树中最大的 End 值
        public Node? Left { get; set; }
        public Node? Right { get; set; }
        public Node? Parent { get; set; }
        public bool IsRed { get; set; }

        public Node(IntervalULong interval, TValue value)
        {
            Interval = interval;
            Value = value;
            Max = interval.End;
            IsRed = true; // 新节点默认为红色
        }

        public bool IsBlack => !IsRed;

        public void UpdateMax()
        {
            Max = Interval.End;
            if (Left != null && Left.Max > Max)
                Max = Left.Max;
            if (Right != null && Right.Max > Max)
                Max = Right.Max;
        }
    }

    /// <summary>
    /// 插入或更新区间
    /// </summary>
    /// <param name="start">区间起始点</param>
    /// <param name="end">区间结束点</param>
    /// <param name="value">区间关联的值</param>
    public void Insert(ulong start, ulong end, TValue value)
    {
        var newInterval = new IntervalULong(start, end);

        // 查找所有重叠的区间
        var overlappingNodes = FindOverlappingNodes(_root, newInterval);

        if (overlappingNodes.Count == 0)
        {
            // 没有重叠，检查是否有相邻且值相等的区间可以合并
            var adjacentNodes = FindAdjacentNodes(_root, newInterval);
            var mergeableNodes = adjacentNodes.Where(n => n.Value.Equals(value)).ToList();

            if (mergeableNodes.Count > 0)
            {
                // 合并相邻且值相等的区间
                var mergedStart = Math.Min(newInterval.Start, mergeableNodes.Min(n => n.Interval.Start));
                var mergedEnd = Math.Max(newInterval.End, mergeableNodes.Max(n => n.Interval.End));
                var mergedInterval = new IntervalULong(mergedStart, mergedEnd);

                // 删除所有可合并的相邻节点
                foreach (var node in mergeableNodes)
                {
                    _root = DeleteNode(_root, node);
                    _count--;
                    // 确保 _root 正确更新
                    if (_root != null)
                    {
                        while (_root.Parent != null)
                            _root = _root.Parent;
                    }
                }

                // 插入合并后的区间
                _root = InsertNode(_root, mergedInterval, value, null);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                    _root.IsRed = false;
                }

                _count++;
            }
            else
            {
                // 没有可合并的相邻区间，直接插入
                _root = InsertNode(_root, newInterval, value, null);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                    _root.IsRed = false;
                }

                _count++;
            }
        }
        else
        {
            // 处理重叠情况
            ProcessOverlappingInsert(newInterval, value, overlappingNodes);
        }
    }

    /// <summary>
    /// 处理重叠插入
    /// </summary>
    private void ProcessOverlappingInsert(IntervalULong newInterval, TValue newValue, List<Node> overlappingNodes)
    {
        // 先保存所有节点的信息，因为删除节点后节点引用可能失效
        var nodeInfos = overlappingNodes.Select(n => (Interval: n.Interval, Value: n.Value)).ToList();

        // 按 Start 排序
        nodeInfos.Sort((a, b) => a.Interval.Start.CompareTo(b.Interval.Start));

        // 检查是否有值相等的区间可以合并
        var sameValueInfos = nodeInfos.Where(n => n.Value.Equals(newValue)).ToList();

        if (sameValueInfos.Count > 0)
        {
            // 合并相同值的区间
            var mergedStart = Math.Min(newInterval.Start, sameValueInfos.Min(n => n.Interval.Start));
            var mergedEnd = Math.Max(newInterval.End, sameValueInfos.Max(n => n.Interval.End));
            var mergedInterval = new IntervalULong(mergedStart, mergedEnd);

            // 删除所有相同值的节点（通过查找节点来删除）
            foreach (var info in sameValueInfos)
            {
                var node = FindExactNode(_root, info.Interval.Start, info.Interval.End);
                if (node != null)
                {
                    _root = DeleteNode(_root, node);
                    _count--;
                }
            }

            // 处理不同值的重叠区间
            var differentValueInfos = nodeInfos.Except(sameValueInfos).ToList();
            foreach (var info in differentValueInfos)
            {
                // 查找节点（可能在删除过程中树结构已改变）
                var node = FindExactNode(_root, info.Interval.Start, info.Interval.End);
                if (node != null)
                {
                    AdjustNodeForNewInterval(info.Interval, info.Value, mergedInterval);
                }
            }

            // 插入合并后的区间
            _root = InsertNode(_root, mergedInterval, newValue, null);
            if (_root != null)
            {
                while (_root.Parent != null)
                    _root = _root.Parent;
                _root.IsRed = false;
            }

            _count++;
            // Check for adjacent intervals with same value after insertion and merge them
            var finalInterval = mergedInterval;
            var adjacentAfterInsert = FindAdjacentNodes(_root, finalInterval);
            var mergeableAfterInsert = adjacentAfterInsert.Where(n => n.Value.Equals(newValue)).ToList();
            if (mergeableAfterInsert.Count > 0)
            {
                // Merge with adjacent intervals
                var finalMergedStart = Math.Min(finalInterval.Start, mergeableAfterInsert.Min(n => n.Interval.Start));
                var finalMergedEnd = Math.Max(finalInterval.End, mergeableAfterInsert.Max(n => n.Interval.End));
                var finalMergedInterval = new IntervalULong(finalMergedStart, finalMergedEnd);

                // Delete all mergeable adjacent nodes
                foreach (var node in mergeableAfterInsert)
                {
                    _root = DeleteNode(_root, node);
                    _count--;
                    if (_root != null)
                    {
                        while (_root.Parent != null)
                            _root = _root.Parent;
                    }
                }

                // Delete the current merged interval node
                var currentNode = FindExactNode(_root, finalInterval.Start, finalInterval.End);
                if (currentNode != null)
                {
                    _root = DeleteNode(_root, currentNode);
                    _count--;
                    if (_root != null)
                    {
                        while (_root.Parent != null)
                            _root = _root.Parent;
                    }
                }

                // Insert the final merged interval
                _root = InsertNode(_root, finalMergedInterval, newValue, null);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                    _root.IsRed = false;
                }

                _count++;
            }
        }
        else
        {
            // 没有相同值的区间，需要调整所有重叠区间
            foreach (var info in nodeInfos)
            {
                // 查找节点（可能在删除过程中树结构已改变）
                if (_root == null)
                    break;
                try
                {
                    var node = FindExactNode(_root, info.Interval.Start, info.Interval.End);
                    if (node != null)
                    {
                        AdjustNodeForNewInterval(info.Interval, info.Value, newInterval);
                    }
                }
                catch (NullReferenceException)
                {
                    // 如果节点已被删除或树结构已改变，跳过
                    continue;
                }
            }

            // 插入新区间
            _root = InsertNode(_root, newInterval, newValue, null);
            if (_root != null)
            {
                while (_root.Parent != null)
                    _root = _root.Parent;
                _root.IsRed = false;
            }

            _count++;
            // Check for adjacent intervals with same value after insertion and merge them
            var adjacentAfterInsert = FindAdjacentNodes(_root, newInterval);
            var mergeableAfterInsert = adjacentAfterInsert.Where(n => n.Value.Equals(newValue)).ToList();
            if (mergeableAfterInsert.Count > 0)
            {
                // Merge with adjacent intervals
                var finalMergedStart = Math.Min(newInterval.Start, mergeableAfterInsert.Min(n => n.Interval.Start));
                var finalMergedEnd = Math.Max(newInterval.End, mergeableAfterInsert.Max(n => n.Interval.End));
                var finalMergedInterval = new IntervalULong(finalMergedStart, finalMergedEnd);

                // Delete all mergeable adjacent nodes
                foreach (var node in mergeableAfterInsert)
                {
                    _root = DeleteNode(_root, node);
                    _count--;
                    if (_root != null)
                    {
                        while (_root.Parent != null)
                            _root = _root.Parent;
                    }
                }

                // Delete the current new interval node
                var currentNode = FindExactNode(_root, newInterval.Start, newInterval.End);
                if (currentNode != null)
                {
                    _root = DeleteNode(_root, currentNode);
                    _count--;
                    if (_root != null)
                    {
                        while (_root.Parent != null)
                            _root = _root.Parent;
                    }
                }

                // Insert the final merged interval
                _root = InsertNode(_root, finalMergedInterval, newValue, null);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                    _root.IsRed = false;
                }

                _count++;
            }
        }
    }

    /// <summary>
    /// 调整节点以适应新区间（部分覆盖）
    /// </summary>
    private void AdjustNodeForNewInterval(IntervalULong oldInterval, TValue oldValue, IntervalULong newInterval)
    {
        var adjustments = new List<(IntervalULong interval, TValue value)>();

        // 情况1: 新区间完全包含旧区间 - 删除旧区间
        if (newInterval.Contains(oldInterval))
        {
            // 查找并删除节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Start, oldInterval.End);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                _count--;
            }

            return;
        }

        // 情况2: 旧区间完全包含新区间 - 分割旧区间
        if (oldInterval.Contains(newInterval))
        {
            // 查找并删除旧节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Start, oldInterval.End);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                _count--;
            }

            // 创建左区间（如果存在）
            if (oldInterval.Start < newInterval.Start)
            {
                adjustments.Add((new IntervalULong(oldInterval.Start, newInterval.Start - 1), oldValue));
            }

            // 创建右区间（如果存在）
            if (oldInterval.End > newInterval.End)
            {
                adjustments.Add((new IntervalULong(newInterval.End + 1, oldInterval.End), oldValue));
            }
        }
        else
        {
            // 情况3: 部分重叠
            // 查找并删除旧节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Start, oldInterval.End);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                _count--;
            }

            // 保留不重叠的部分
            if (oldInterval.Start < newInterval.Start)
            {
                // 左部分不重叠
                adjustments.Add((new IntervalULong(oldInterval.Start, newInterval.Start - 1), oldValue));
            }

            if (oldInterval.End > newInterval.End)
            {
                // 右部分不重叠
                adjustments.Add((new IntervalULong(newInterval.End + 1, oldInterval.End), oldValue));
            }
        }

        // 插入调整后的区间
        foreach (var (interval, value) in adjustments)
        {
            _root = InsertNode(_root, interval, value, null);
            if (_root != null)
            {
                while (_root.Parent != null)
                    _root = _root.Parent;
                _root.IsRed = false;
            }

            _count++;
        }
    }

    /// <summary>
    /// 查找所有重叠的节点
    /// </summary>
    private List<Node> FindOverlappingNodes(Node? node, IntervalULong queryInterval)
    {
        var result = new List<Node>();
        FindOverlappingNodesRecursive(node, queryInterval, result);
        return result;
    }

    /// <summary>
    /// 查找所有相邻的节点（无缝隙且可能值相等）
    /// </summary>
    private List<Node> FindAdjacentNodes(Node? node, IntervalULong queryInterval)
    {
        var result = new List<Node>();
        if (node == null)
            return result;

        // 遍历所有节点，查找相邻的节点
        var stack = new Stack<Node>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            // 检查当前节点是否相邻
            // 上节点：End + 1 == queryInterval.Start（当前节点在新区间上方）
            // 下节点：queryInterval.End + 1 == Start（当前节点在新区间下方）
            if (current.Interval.End + 1 == queryInterval.Start || queryInterval.End + 1 == current.Interval.Start)
            {
                result.Add(current);
            }

            // 继续遍历子树
            if (current.Left != null)
            {
                stack.Push(current.Left);
            }

            if (current.Right != null)
            {
                stack.Push(current.Right);
            }
        }

        return result;
    }

    private void FindOverlappingNodesRecursive(Node? node, IntervalULong queryInterval, List<Node> result)
    {
        if (node == null)
            return;

        var stack = new Stack<Node>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current.Left != null && current.Left.Max >= queryInterval.Start)
            {
                stack.Push(current.Left);
            }

            if (current.Interval.Overlaps(queryInterval))
            {
                result.Add(current);
            }

            if (current.Right != null && current.Right.Max >= queryInterval.Start)
            {
                stack.Push(current.Right);
            }
        }
    }

    /// <summary>
    /// 插入节点（不处理重叠）
    /// </summary>
    private Node InsertNode(Node? node, IntervalULong interval, TValue value, Node? parent)
    {
        int cmp;
        if (node == null)
        {
            var newNode = new Node(interval, value) { Parent = parent };
            // Set parent's child pointer before calling FixInsert
            if (parent != null)
            {
                // We need to determine if this should be left or right child
                // This will be corrected after FixInsert if rotation occurs
                cmp = interval.Start.CompareTo(parent.Interval.Start);
                if (cmp < 0 || (cmp == 0 && interval.End.CompareTo(parent.Interval.End) < 0))
                {
                    parent.Left = newNode;
                }
                else
                {
                    parent.Right = newNode;
                }
            }

            var fixedNode = FixInsert(newNode);
            var rootNode = fixedNode;
            while (rootNode.Parent != null && rootNode.Parent != parent)
            {
                rootNode = rootNode.Parent;
            }

            UpdateMaxUpward(rootNode);
            return rootNode;
        }

        cmp = interval.Start.CompareTo(node.Interval.Start);
        Node subtreeRoot;
        bool shouldBeLeft;

        if (cmp < 0)
        {
            subtreeRoot = InsertNode(node.Left, interval, value, node);
            shouldBeLeft = true;
        }
        else if (cmp > 0)
        {
            subtreeRoot = InsertNode(node.Right, interval, value, node);
            shouldBeLeft = false;
        }
        else
        {
            // 如果 Start 相同，按 End 比较
            cmp = interval.End.CompareTo(node.Interval.End);
            if (cmp < 0)
            {
                subtreeRoot = InsertNode(node.Left, interval, value, node);
                shouldBeLeft = true;
            }
            else
            {
                subtreeRoot = InsertNode(node.Right, interval, value, node);
                shouldBeLeft = false;
            }
        }

        // 如果 subtreeRoot 的父节点是 node，需要确保 node 的子指针正确指向 subtreeRoot
        if (subtreeRoot.Parent == node)
        {
            if (shouldBeLeft)
            {
                node.Left = subtreeRoot;
            }
            else
            {
                node.Right = subtreeRoot;
            }
        }

        // 更新当前节点的 Max 值
        node.UpdateMax();

        // 如果子树根的父亲是当前节点，返回当前节点（当前节点是子树的根）
        // 否则，旋转使子树根提升到了 node 之上，返回子树根（旋转已更新父节点的指针）
        if (subtreeRoot.Parent == node)
        {
            // subtreeRoot 是 node 的子节点，所以 node 仍然是子树的根
            // 如果 parent 是 null，node 应该是整个树的根，直接返回
            // 如果 parent 不是 null，node 是子树的根（parent 是 node 的父节点），也直接返回
            // 但是，为了确保正确性，如果 parent 是 null，我们需要验证 node 确实是整个树的根
            if (parent == null && node.Parent != null)
            {
                // node 不是整个树的根，向上查找
                var result = node;
                while (result.Parent != null)
                {
                    result = result.Parent;
                }

                return result;
            }

            return node;
        }
        else
        {
            // 旋转使子树根提升，subtreeRoot 成为了新的子树根
            // 向上查找直到找到以 parent 为父节点的节点（如果 parent 是 null，则找到整个树的根）
            var result = subtreeRoot;
            if (parent == null)
            {
                // 需要找到整个树的根
                while (result.Parent != null)
                {
                    result = result.Parent;
                }
            }
            else
            {
                // 需要找到以 parent 为父节点的节点
                while (result.Parent != null && result.Parent != parent)
                {
                    result = result.Parent;
                }
            }

            return result;
        }
    }

    /// <summary>
    /// 修复插入后的红黑树性质
    /// </summary>
    private Node FixInsert(Node node)
    {
        while (node.Parent != null && node.Parent.IsRed)
        {
            var parent = node.Parent;
            var grand = parent.Parent;
            if (grand == null) break;

            if (parent == grand.Left)
            {
                var uncle = grand.Right;
                if (uncle != null && uncle.IsRed)
                {
                    // Case 1: Uncle is red - recolor
                    parent.IsRed = false;
                    uncle.IsRed = false;
                    grand.IsRed = true;
                    node = grand;
                }
                else
                {
                    // Case 2 & 3: Uncle is black
                    if (node == parent.Right)
                    {
                        // Case 2: Node is right child - convert to Case 3
                        // Rotate left on parent; the old node becomes the new parent
                        // Save the original node before reassigning
                        var originalNode = node;
                        node = parent;
                        // Ensure parent.Right is set to originalNode before rotation
                        if (node.Right != originalNode)
                        {
                            node.Right = originalNode;
                        }

                        parent = RotateLeft(node);
                        grand = parent.Parent;
                        if (grand == null) break;
                    }

                    // Case 3: Node is left child - rotate grandparent
                    parent.IsRed = false;
                    grand.IsRed = true;
                    node = RotateRight(grand);
                    break;
                }
            }
            else
            {
                var uncle = grand.Left;
                if (uncle != null && uncle.IsRed)
                {
                    // Case 1: Uncle is red - recolor
                    parent.IsRed = false;
                    uncle.IsRed = false;
                    grand.IsRed = true;
                    node = grand;
                }
                else
                {
                    // Case 2 & 3: Uncle is black
                    if (node == parent.Left)
                    {
                        // Case 2: Node is left child - convert to Case 3
                        // Rotate right on parent; the old node becomes the new parent
                        // Save the original node before reassigning
                        var originalNode = node;
                        node = parent;
                        // Ensure parent.Left is set to originalNode before rotation
                        if (node.Left != originalNode)
                        {
                            node.Left = originalNode;
                        }

                        parent = RotateRight(node);
                        grand = parent.Parent;
                        if (grand == null) break;
                    }

                    // Case 3: Node is right child - rotate grandparent
                    parent.IsRed = false;
                    grand.IsRed = true;
                    node = RotateLeft(grand);
                    break;
                }
            }
        }

        return node;
    }

    /// <summary>
    /// 左旋转
    /// </summary>
    private Node RotateLeft(Node node)
    {
        var right = node.Right;
        node.Right = right.Left;
        if (right.Left != null)
            right.Left.Parent = node;

        right.Parent = node.Parent;
        if (node.Parent == null)
            _root = right;
        else if (node == node.Parent.Left)
            node.Parent.Left = right;
        else
            node.Parent.Right = right;

        right.Left = node;
        node.Parent = right;

        node.UpdateMax();
        right.UpdateMax();

        return right;
    }

    /// <summary>
    /// 右旋转
    /// </summary>
    private Node RotateRight(Node node)
    {
        var left = node.Left;
        node.Left = left.Right;
        if (left.Right != null)
            left.Right.Parent = node;

        left.Parent = node.Parent;
        if (node.Parent == null)
            _root = left;
        else if (node == node.Parent.Right)
            node.Parent.Right = left;
        else
            node.Parent.Left = left;

        left.Right = node;
        node.Parent = left;

        node.UpdateMax();
        left.UpdateMax();

        return left;
    }

    /// <summary>
    /// 删除区间
    /// </summary>
    /// <param name="start">区间起始点</param>
    /// <param name="end">区间结束点</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(ulong start, ulong end)
    {
        var deleteInterval = new IntervalULong(start, end);
        var node = FindExactNode(_root, start, end);

        if (node == null)
        {
            // 没有完全匹配的节点，查找部分重叠的节点并调整
            return DeletePartialOverlap(start, end);
        }

        // 完全匹配，直接删除
        _root = DeleteNode(_root, node);
        if (_root != null)
        {
            while (_root.Parent != null)
                _root = _root.Parent;
            _root.IsRed = false;
        }

        _count--;
        return true;
    }

    /// <summary>
    /// 删除部分重叠的区间
    /// </summary>
    private bool DeletePartialOverlap(ulong start, ulong end)
    {
        var deleteInterval = new IntervalULong(start, end);
        var overlappingNodes = FindOverlappingNodes(_root, deleteInterval);

        if (overlappingNodes.Count == 0)
            return false;

        bool deleted = false;
        foreach (var node in overlappingNodes.ToList()) // ToList 避免迭代时修改集合
        {
            var oldInterval = node.Interval;
            var oldValue = node.Value;
            var adjustments = new List<(IntervalULong interval, TValue value)>();

            // 情况1: 删除区间完全包含节点区间 - 删除节点
            if (deleteInterval.Contains(oldInterval))
            {
                _root = DeleteNode(_root, node);
                _count--;
                deleted = true;
            }
            // 情况2: 节点区间完全包含删除区间 - 分割节点
            else if (oldInterval.Contains(deleteInterval))
            {
                _root = DeleteNode(_root, node);
                _count--;

                // 创建左区间（如果存在）
                if (oldInterval.Start < deleteInterval.Start)
                {
                    adjustments.Add((new IntervalULong(oldInterval.Start, deleteInterval.Start - 1), oldValue));
                }

                // 创建右区间（如果存在）
                if (oldInterval.End > deleteInterval.End)
                {
                    adjustments.Add((new IntervalULong(deleteInterval.End + 1, oldInterval.End), oldValue));
                }

                deleted = true;
            }
            // 情况3: 部分重叠
            else
            {
                _root = DeleteNode(_root, node);
                _count--;

                // 保留不重叠的部分
                if (oldInterval.Start < deleteInterval.Start)
                {
                    // 左部分不重叠
                    adjustments.Add((new IntervalULong(oldInterval.Start, deleteInterval.Start - 1), oldValue));
                }
                else if (oldInterval.End > deleteInterval.End)
                {
                    // 右部分不重叠
                    adjustments.Add((new IntervalULong(deleteInterval.End + 1, oldInterval.End), oldValue));
                }

                deleted = true;
            }

            // 插入调整后的区间
            foreach (var (interval, value) in adjustments)
            {
                _root = InsertNode(_root, interval, value, null);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                    _root.IsRed = false;
                }

                _count++;
            }
        }

        return deleted;
    }

    /// <summary>
    /// 查找完全匹配的节点
    /// </summary>
    private Node? FindExactNode(Node? node, ulong start, ulong end)
    {
        while (node != null)
        {
            int cmp = start.CompareTo(node.Interval.Start);
            if (cmp == 0)
            {
                cmp = end.CompareTo(node.Interval.End);
                if (cmp == 0)
                    return node;
            }

            if (cmp < 0)
                node = node.Left;
            else
                node = node.Right;
        }

        return null;
    }

    /// <summary>
    /// 删除节点
    /// </summary>
    private Node? DeleteNode(Node? root, Node node)
    {
        Node? child;
        Node? parent;
        bool isRed;

        // 节点有两个子节点
        if (node.Left != null && node.Right != null)
        {
            var successor = GetMinimum(node.Right);
            node.Interval = successor.Interval;
            node.Value = successor.Value;
            node = successor;
        }

        child = node.Left ?? node.Right;
        parent = node.Parent;
        isRed = node.IsRed;

        // Clear node's references to prevent cycles
        node.Left = null;
        node.Right = null;
        node.Parent = null;

        if (child != null)
            child.Parent = parent;

        if (parent == null)
        {
            root = child;
        }
        else
        {
            if (node == parent.Left)
                parent.Left = child;
            else
                parent.Right = child;
        }

        if (!isRed && root != null)
        {
            root = FixDelete(root, child, parent);
            // FixDelete already updates Max for rotated nodes
        }
        else
        {
            UpdateMaxUpward(parent);
        }

        return root;
    }

    private void UpdateMaxUpward(Node? node)
    {
        while (node != null)
        {
            node.UpdateMax();
            node = node.Parent;
        }
    }

    private Node GetMinimum(Node node)
    {
        while (node.Left != null)
            node = node.Left;
        return node;
    }

    /// <summary>
    /// 修复删除后的红黑树性质
    /// </summary>
    private Node FixDelete(Node root, Node? node, Node? parent)
    {
        while (node != root && (node == null || node.IsBlack))
        {
            if (parent != null && node == parent.Left)
            {
                var sibling = parent.Right;
                if (sibling != null && sibling.IsRed)
                {
                    sibling.IsRed = false;
                    parent.IsRed = true;
                    root = RotateLeft(parent);
                    // After rotation, update parent reference - parent is now the left child of root
                    if (root.Left != null)
                    {
                        parent = root.Left;
                        sibling = parent.Right;
                    }
                    else
                    {
                        break;
                    }
                }

                if (sibling != null &&
                    (sibling.Left == null || sibling.Left.IsBlack) &&
                    (sibling.Right == null || sibling.Right.IsBlack))
                {
                    sibling.IsRed = true;
                    node = parent;
                    parent = node?.Parent;
                    // Update Max after moving up
                    if (node != null)
                        node.UpdateMax();
                }
                else
                {
                    if (sibling?.Right == null || sibling.Right.IsBlack)
                    {
                        if (sibling?.Left != null)
                            sibling.Left.IsRed = false;
                        if (sibling != null)
                            sibling.IsRed = true;
                        if (sibling != null && parent != null)
                            root = RotateRight(sibling);
                        // After rotation, update sibling reference
                        if (parent != null)
                            sibling = parent.Right;
                    }

                    if (sibling != null && parent != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Right != null)
                            sibling.Right.IsRed = false;
                    }

                    if (parent != null)
                        parent.IsRed = false;
                    if (parent != null)
                        root = RotateLeft(parent);
                    node = root;
                    break; // Exit loop after final rotation
                }
            }
            else if (parent != null)
            {
                var sibling = parent.Left;
                if (sibling != null && sibling.IsRed)
                {
                    sibling.IsRed = false;
                    parent.IsRed = true;
                    root = RotateRight(parent);
                    // After rotation, update parent reference - parent is now the right child of root
                    if (root.Right != null)
                    {
                        parent = root.Right;
                        sibling = parent.Left;
                    }
                    else
                    {
                        break;
                    }
                }

                if (sibling != null &&
                    (sibling.Left == null || sibling.Left.IsBlack) &&
                    (sibling.Right == null || sibling.Right.IsBlack))
                {
                    sibling.IsRed = true;
                    node = parent;
                    parent = node?.Parent;
                    // Update Max after moving up
                    if (node != null)
                        node.UpdateMax();
                }
                else
                {
                    if (sibling?.Left == null || sibling.Left.IsBlack)
                    {
                        if (sibling?.Right != null)
                            sibling.Right.IsRed = false;
                        if (sibling != null)
                            sibling.IsRed = true;
                        if (sibling != null && parent != null)
                            root = RotateLeft(sibling);
                        // After rotation, update sibling reference
                        if (parent != null)
                            sibling = parent.Left;
                    }

                    if (sibling != null && parent != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Left != null)
                            sibling.Left.IsRed = false;
                    }

                    if (parent != null)
                        parent.IsRed = false;
                    if (parent != null)
                        root = RotateRight(parent);
                    node = root;
                    break; // Exit loop after final rotation
                }
            }
            else
            {
                break;
            }
        }

        if (node != null)
        {
            node.IsRed = false;
            node.UpdateMax();
        }

        // Update Max for all nodes that were rotated
        if (root != null)
        {
            UpdateMaxUpward(root);
        }

        return root;
    }

    /// <summary>
    /// 查询与给定区间重叠的所有区间
    /// </summary>
    public List<IntervalWithValue<TValue>> QueryOverlapping(ulong start, ulong end)
    {
        var result = new List<IntervalWithValue<TValue>>();
        var queryInterval = new IntervalULong(start, end);
        QueryOverlappingRecursive(_root, queryInterval, result);
        return result;
    }

    /// <summary>
    /// 查询与给定区间重叠的所有区间（使用 yield 实现，延迟求值）
    /// </summary>
    public IEnumerable<IntervalWithValue<TValue>> QueryOverlappingEnumerable(UInt32 start, UInt32 end)
    {
        var queryInterval = new IntervalULong(start, end);
        return QueryOverlappingRecursiveEnumerable(_root, queryInterval);
    }

    private void QueryOverlappingRecursive(Node? node, IntervalULong queryInterval,
        List<IntervalWithValue<TValue>> result)
    {
        if (node == null)
            return;

        var stack = new Stack<Node>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current.Left != null && current.Left.Max >= queryInterval.Start)
            {
                stack.Push(current.Left);
            }

            if (current.Interval.Overlaps(queryInterval))
            {
                result.Add(new IntervalWithValue<TValue>(current.Interval, current.Value));
            }

            if (current.Right != null && current.Right.Max >= queryInterval.Start)
            {
                stack.Push(current.Right);
            }
        }
    }

    private IEnumerable<IntervalWithValue<TValue>> QueryOverlappingRecursiveEnumerable(Node? node,
        IntervalULong queryInterval)
    {
        if (node == null)
            yield break;

        var stack = new Stack<Node>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current.Left != null && current.Left.Max >= queryInterval.Start)
            {
                stack.Push(current.Left);
            }

            if (current.Interval.Overlaps(queryInterval))
            {
                yield return new IntervalWithValue<TValue>(current.Interval, current.Value);
            }

            if (current.Right != null && current.Right.Max >= queryInterval.Start)
            {
                stack.Push(current.Right);
            }
        }
    }

    /// <summary>
    /// 查询包含指定点的区间（由于区间不重叠，最多返回一个区间）
    /// </summary>
    public IntervalWithValue<TValue>? QueryPoint(ulong point)
    {
        var results = QueryOverlapping(point, point);
        return results.Count > 0 ? results[0] : null;
    }

    /// <summary>
    /// 获取所有区间（中序遍历）
    /// </summary>
    public List<IntervalWithValue<TValue>> GetAllIntervals()
    {
        var result = new List<IntervalWithValue<TValue>>();
        InOrderTraversal(_root, result);
        return result;
    }

    private void InOrderTraversal(Node? node, List<IntervalWithValue<TValue>> result)
    {
        if (node == null)
            return;

        var stack = new Stack<Node>();
        var current = node;

        while (current != null || stack.Count > 0)
        {
            while (current != null)
            {
                stack.Push(current);
                current = current.Left;
            }

            current = stack.Pop();
            result.Add(new IntervalWithValue<TValue>(current.Interval, current.Value));
            current = current.Right;
        }
    }

    /// <summary>
    /// 清空树
    /// </summary>
    public void Clear()
    {
        _root = null;
        _count = 0;
    }

    /// <summary>
    /// 验证红黑树的性质（用于调试）
    /// </summary>
    public bool Validate()
    {
        if (_root == null)
            return true;

        if (_root.IsRed)
            return false;

        return ValidateNode(_root) >= 0;
    }

    private int ValidateNode(Node? node)
    {
        if (node == null)
            return 0;

        if (node.IsRed)
        {
            if ((node.Left != null && node.Left.IsRed) ||
                (node.Right != null && node.Right.IsRed))
                return -1;
        }

        int leftBlackHeight = ValidateNode(node.Left);
        int rightBlackHeight = ValidateNode(node.Right);

        if (leftBlackHeight < 0 || rightBlackHeight < 0)
            return -1;

        if (leftBlackHeight != rightBlackHeight)
            return -1;

        return leftBlackHeight + (node.IsBlack ? 1 : 0);
    }
}