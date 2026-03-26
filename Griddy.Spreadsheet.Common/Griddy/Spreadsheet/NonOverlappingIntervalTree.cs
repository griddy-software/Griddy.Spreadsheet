using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 不重叠区间树（基于红黑树）
/// 特性：
/// 1. 区间不能重叠
/// 2. 插入时自动合并相同值的重叠区间
/// 3. 插入时自动调整不同值的重叠区间
/// 4. 删除时自动调整部分重叠的区间
/// </summary>
/// <typeparam name="TKey">区间端点类型，必须是整数类型（int, long等）</typeparam>
/// <typeparam name="TValue">区间关联的值类型</typeparam>
public class NonOverlappingIntervalTree<TKey, TValue> 
    where TKey : struct, IComparable<TKey>
{
    private Node? _root;
    private int _count;
    
    // #region agent log
    private static void LogDebug(string sessionId, string runId, string hypothesisId, string location, string message, string dataJson)
    {
        try
        {
            var logDir = @"d:\Projects\RiderProjects\Griddy.Spreadsheet\.cursor";
            if (!Directory.Exists(logDir))
                Directory.CreateDirectory(logDir);
            var logEntry = $"{{\"sessionId\":\"{sessionId}\",\"runId\":\"{runId}\",\"hypothesisId\":\"{hypothesisId}\",\"location\":\"{location}\",\"message\":\"{message}\",\"data\":{dataJson},\"timestamp\":{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}}}\n";
            File.AppendAllText(Path.Combine(logDir, "debug.log"), logEntry);
        }
        catch { }
    }
    // #endregion

    
    /// <summary>
    /// 获取树中区间的数量
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// 判断树是否为空
    /// </summary>
    public bool IsEmpty => _root == null;

    /// <summary>
    /// 区间结构
    /// </summary>
    public readonly struct Interval : IEquatable<Interval>
    {
        public TKey Low { get; }
        public TKey High { get; }
        public TValue Value { get; }

        public Interval(TKey low, TKey high, TValue value)
        {
            if (low.CompareTo(high) > 0)
                throw new ArgumentException("Low must be less than or equal to High");
            Low = low;
            High = high;
            Value = value;
        }

        /// <summary>
        /// 判断两个区间是否重叠
        /// </summary>
        public bool Overlaps(Interval other)
        {
            return Low.CompareTo(other.High) <= 0 && High.CompareTo(other.Low) >= 0;
        }

        /// <summary>
        /// 判断当前区间是否完全包含另一个区间
        /// </summary>
        public bool Contains(Interval other)
        {
            return Low.CompareTo(other.Low) <= 0 && High.CompareTo(other.High) >= 0;
        }

        public bool Equals(Interval other)
        {
            return Low.Equals(other.Low) &&
                   High.Equals(other.High) &&
                   EqualityComparer<TValue>.Default.Equals(Value, other.Value);
        }

        public override bool Equals(object? obj)
        {
            return obj is Interval other && Equals(other);
        }

        public override int GetHashCode()
        {
            var valueHash = Value == null ? 0 : EqualityComparer<TValue>.Default.GetHashCode(Value);
            return HashCode.Combine(Low, High, valueHash);
        }

        public override string ToString()
        {
            return $"[{Low}, {High}] -> {Value}";
        }
    }

    /// <summary>
    /// 红黑树节点
    /// </summary>
    private class Node
    {
        public Interval Interval { get; set; }
        public TKey Max { get; set; }  // 子树中最大的 High 值
        public Node? Left { get; set; }
        public Node? Right { get; set; }
        public Node? Parent { get; set; }
        public bool IsRed { get; set; }

        public Node(Interval interval)
        {
            Interval = interval;
            Max = interval.High;
            IsRed = true;  // 新节点默认为红色
        }

        public bool IsBlack => !IsRed;

        public void UpdateMax()
        {
            Max = Interval.High;
            if (Left != null && Left.Max.CompareTo(Max) > 0)
                Max = Left.Max;
            if (Right != null && Right.Max.CompareTo(Max) > 0)
                Max = Right.Max;
        }
    }

    /// <summary>
    /// 插入或更新区间
    /// </summary>
    /// <param name="low">区间左端点</param>
    /// <param name="high">区间右端点</param>
    /// <param name="value">区间关联的值</param>
    public void Insert(TKey low, TKey high, TValue value)
    {
        var newInterval = new Interval(low, high, value);
        
        // #region agent log
        LogDebug("debug-session", "run1", "A,B,C", "NonOverlappingIntervalTree.cs:131", "Insert called", $"{{\"low\":{low},\"high\":{high},\"value\":\"{value}\"}}");
        // #endregion
        
        // 查找所有重叠的区间
        var overlappingNodes = FindOverlappingNodes(_root, newInterval);
        
        // #region agent log
        var overlappingInfo = string.Join(",", overlappingNodes.Select(n => $"[{n.Interval.Low},{n.Interval.High}]={n.Interval.Value}"));
        LogDebug("debug-session", "run1", "C", "NonOverlappingIntervalTree.cs:141", "Overlapping nodes found", $"{{\"count\":{overlappingNodes.Count},\"nodes\":\"{overlappingInfo}\"}}");
        // #endregion
        
        if (overlappingNodes.Count == 0)
        {
            // 没有重叠，直接插入
            _root = InsertNode(_root, newInterval, null);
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
            // 处理重叠情况
            ProcessOverlappingInsert(newInterval, overlappingNodes);
        }
        
        // #region agent log
        var allIntervals = GetAllIntervals();
        var allIntervalsInfo = string.Join(",", allIntervals.Select(i => $"[{i.Low},{i.High}]={i.Value}"));
        LogDebug("debug-session", "run1", "D", "NonOverlappingIntervalTree.cs:165", "After Insert - all intervals", $"{{\"count\":{allIntervals.Count},\"intervals\":\"{allIntervalsInfo}\"}}");
        // #endregion
    }

    /// <summary>
    /// 处理重叠插入
    /// </summary>
    private void ProcessOverlappingInsert(Interval newInterval, List<Node> overlappingNodes)
    {
        // 按 Low 排序
        overlappingNodes.Sort((a, b) => a.Interval.Low.CompareTo(b.Interval.Low));

        // 检查是否有值相等的区间可以合并
        var sameValueNodes = overlappingNodes.Where(n => EqualityComparer<TValue>.Default.Equals(n.Interval.Value, newInterval.Value)).ToList();
        
        // #region agent log
        var sameValueInfo = string.Join(",", sameValueNodes.Select(n => $"[{n.Interval.Low},{n.Interval.High}]"));
        LogDebug("debug-session", "run1", "A", "NonOverlappingIntervalTree.cs:196", "Same value nodes", $"{{\"count\":{sameValueNodes.Count},\"nodes\":\"{sameValueInfo}\",\"newValue\":\"{newInterval.Value}\"}}");
        // #endregion
        
        if (sameValueNodes.Count > 0)
        {
            // 合并相同值的区间
            var mergedLow = Min(newInterval.Low, sameValueNodes.Min(n => n.Interval.Low));
            var mergedHigh = Max(newInterval.High, sameValueNodes.Max(n => n.Interval.High));
            var mergedInterval = new Interval(mergedLow, mergedHigh, newInterval.Value);

            // #region agent log
            LogDebug("debug-session", "run1", "A", "NonOverlappingIntervalTree.cs:209", "Merged interval", $"{{\"low\":{mergedLow},\"high\":{mergedHigh},\"value\":\"{mergedInterval.Value}\"}}");
            // #endregion

            // 删除所有相同值的节点
            foreach (var node in sameValueNodes)
            {
                _root = DeleteNode(_root, node);
                _count--;
            }

            // 处理不同值的重叠区间
            var differentValueNodes = overlappingNodes.Except(sameValueNodes).ToList();
            foreach (var node in differentValueNodes)
            {
                AdjustNodeForNewInterval(node.Interval, mergedInterval);
            }

            // 插入合并后的区间
            _root = InsertNode(_root, mergedInterval, null);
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
            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:238", "Entering else branch", $"{{\"overlappingCount\":{overlappingNodes.Count}}}");
            // #endregion
            
            // 没有相同值的区间，需要调整所有重叠区间
            // 先保存所有节点的信息，因为删除节点后节点引用可能失效
            var nodeInfos = overlappingNodes.Select(n => n.Interval).ToList();
            
            // 调整所有重叠区间
            foreach (var info in nodeInfos)
            {
                // 查找节点（可能在删除过程中树结构已改变）
                if (_root == null)
                    break;
                try
                {
                    var node = FindExactNode(_root, info.Low, info.High);
                    if (node != null)
                    {
                        AdjustNodeForNewInterval(info, newInterval);
                    }
                }
                catch (NullReferenceException)
                {
                    // 如果节点已被删除或树结构已改变，跳过
                    continue;
                }
            }
            
            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:248", "After AdjustNodeForNewInterval loop", "{}");
            // #endregion

            // 确保 _root 是正确的根节点（AdjustNodeForNewInterval 可能已经更新了它）
            if (_root != null)
            {
                while (_root.Parent != null)
                    _root = _root.Parent;
            }

            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:263", "About to call InsertNode", $"{{\"newInterval\":\"[{newInterval.Low},{newInterval.High}]={newInterval.Value}\",\"rootIsNull\":{(_root == null)}}}");
            // #endregion
            
            // 插入新区间（此时应该不再有重叠）
            var rootBefore = _root;
            _root = InsertNode(_root, newInterval, null);
            if (_root != null)
            {
                while (_root.Parent != null)
                    _root = _root.Parent;
                _root.IsRed = false;
            }
            _count++;
            
            // #region agent log
            var rootBeforeInfo = rootBefore != null ? $"[{rootBefore.Interval.Low},{rootBefore.Interval.High}]={rootBefore.Interval.Value}" : "null";
            var rootAfterInfo = _root != null ? $"[{_root.Interval.Low},{_root.Interval.High}]={_root.Interval.Value}" : "null";
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:272", "After incrementing count", $"{{\"count\":{_count},\"rootBefore\":\"{rootBeforeInfo}\",\"rootAfter\":\"{rootAfterInfo}\"}}");
            
            // 验证树结构
            var allIntervals = GetAllIntervals();
            var allIntervalsInfo = string.Join(",", allIntervals.Select(i => $"[{i.Low},{i.High}]={i.Value}"));
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:278", "Tree structure after insert", $"{{\"count\":{_count},\"intervals\":\"{allIntervalsInfo}\"}}");
            // #endregion
        }
    }

    /// <summary>
    /// 调整节点以适应新区间（部分覆盖）
    /// </summary>
    private void AdjustNodeForNewInterval(Interval oldInterval, Interval newInterval)
    {
        var adjustments = new List<Interval>();

        // #region agent log
        LogDebug("debug-session", "run1", "B,E", "NonOverlappingIntervalTree.cs:268", "AdjustNodeForNewInterval called", $"{{\"oldInterval\":\"[{oldInterval.Low},{oldInterval.High}]={oldInterval.Value}\",\"newInterval\":\"[{newInterval.Low},{newInterval.High}]={newInterval.Value}\"}}");
        // #endregion

        // 情况1: 新区间完全包含旧区间 - 删除旧区间
        if (newInterval.Contains(oldInterval))
        {
            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:281", "Case 1: new contains old - deleting", "{}");
            // #endregion
            // 查找并删除节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Low, oldInterval.High);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                }
                _count--;
            }
            return;
        }

        // 情况2: 旧区间完全包含新区间 - 分割旧区间
        if (oldInterval.Contains(newInterval))
        {
            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:297", "Case 2: old contains new - splitting", "{}");
            // #endregion
            // 查找并删除旧节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Low, oldInterval.High);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                }
                _count--;
            }

            // 创建左区间（如果存在）
            if (oldInterval.Low.CompareTo(newInterval.Low) < 0)
            {
                var leftLow = oldInterval.Low;
                var leftHigh = Decrement(newInterval.Low);
                adjustments.Add(new Interval(leftLow, leftHigh, oldInterval.Value));
                // #region agent log
                LogDebug("debug-session", "run1", "E", "NonOverlappingIntervalTree.cs:316", "Left adjustment created", $"{{\"low\":{leftLow},\"high\":{leftHigh},\"value\":\"{oldInterval.Value}\"}}");
                // #endregion
            }

            // 创建右区间（如果存在）
            if (oldInterval.High.CompareTo(newInterval.High) > 0)
            {
                var rightLow = Increment(newInterval.High);
                var rightHigh = oldInterval.High;
                adjustments.Add(new Interval(rightLow, rightHigh, oldInterval.Value));
                // #region agent log
                LogDebug("debug-session", "run1", "E", "NonOverlappingIntervalTree.cs:328", "Right adjustment created", $"{{\"low\":{rightLow},\"high\":{rightHigh},\"value\":\"{oldInterval.Value}\"}}");
                // #endregion
            }
        }
        else
        {
            // 情况3: 部分重叠
            // #region agent log
            LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:338", "Case 3: partial overlap", "{}");
            // #endregion
            // 查找并删除旧节点
            if (_root == null)
                return;
            var node = FindExactNode(_root, oldInterval.Low, oldInterval.High);
            if (node != null)
            {
                _root = DeleteNode(_root, node);
                if (_root != null)
                {
                    while (_root.Parent != null)
                        _root = _root.Parent;
                }
                _count--;
            }

            // 保留不重叠的部分
            if (oldInterval.Low.CompareTo(newInterval.Low) < 0)
            {
                // 左部分不重叠
                var leftLow = oldInterval.Low;
                var leftHigh = Decrement(newInterval.Low);
                adjustments.Add(new Interval(leftLow, leftHigh, oldInterval.Value));
                // #region agent log
                LogDebug("debug-session", "run1", "E", "NonOverlappingIntervalTree.cs:357", "Left adjustment created (partial)", $"{{\"low\":{leftLow},\"high\":{leftHigh},\"value\":\"{oldInterval.Value}\"}}");
                // #endregion
            }
            if (oldInterval.High.CompareTo(newInterval.High) > 0)
            {
                // 右部分不重叠
                var rightLow = Increment(newInterval.High);
                var rightHigh = oldInterval.High;
                adjustments.Add(new Interval(rightLow, rightHigh, oldInterval.Value));
                // #region agent log
                LogDebug("debug-session", "run1", "E", "NonOverlappingIntervalTree.cs:368", "Right adjustment created (partial)", $"{{\"low\":{rightLow},\"high\":{rightHigh},\"value\":\"{oldInterval.Value}\"}}");
                // #endregion
            }
        }

        // #region agent log
        var adjustmentsInfo = string.Join(",", adjustments.Select(a => $"[{a.Low},{a.High}]={a.Value}"));
        LogDebug("debug-session", "run1", "B", "NonOverlappingIntervalTree.cs:377", "All adjustments", $"{{\"count\":{adjustments.Count},\"adjustments\":\"{adjustmentsInfo}\"}}");
        // #endregion

        // 插入调整后的区间
        foreach (var adj in adjustments)
        {
            _root = InsertNode(_root, adj, null);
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
    private List<Node> FindOverlappingNodes(Node? node, Interval queryInterval)
    {
        var result = new List<Node>();
        FindOverlappingNodesRecursive(node, queryInterval, result);
        return result;
    }

    private void FindOverlappingNodesRecursive(Node? node, Interval queryInterval, List<Node> result)
    {
        if (node == null)
            return;

        // 如果左子树的最大值小于查询区间的左端点，则左子树不可能有重叠
        if (node.Left != null && node.Left.Max.CompareTo(queryInterval.Low) >= 0)
        {
            FindOverlappingNodesRecursive(node.Left, queryInterval, result);
        }

        // 检查当前节点是否重叠
        if (node.Interval.Overlaps(queryInterval))
        {
            result.Add(node);
        }

        // 如果右子树的最大值大于等于查询区间的左端点，则右子树可能有重叠
        if (node.Right != null && node.Right.Max.CompareTo(queryInterval.Low) >= 0)
        {
            FindOverlappingNodesRecursive(node.Right, queryInterval, result);
        }
    }

    /// <summary>
    /// 插入节点（不处理重叠）
    /// </summary>
    private Node InsertNode(Node? node, Interval interval, Node? parent)
    {
        if (node == null)
        {
            // 创建新节点（默认为红色）
            var newNode = new Node(interval) { Parent = parent };
            // 如果 parent 不为 null，先设置 parent 的子指针
            // 这样可以确保在 FixInsert 进行旋转时，parent 的子指针已经正确设置
            if (parent != null)
            {
                // 需要确定这应该是左子节点还是右子节点
                int parentCmp = interval.Low.CompareTo(parent.Interval.Low);
                if (parentCmp < 0 || (parentCmp == 0 && interval.High.CompareTo(parent.Interval.High) < 0))
                {
                    parent.Left = newNode;
                }
                else
                {
                    parent.Right = newNode;
                }
            }
            // 新插入的节点需要修复红黑树性质
            // FixInsert 从新节点开始向上修复，可能进行旋转
            var fixedNode = FixInsert(newNode);
            // 修复后，找到子树的根
            var rootNode = fixedNode;
            while (rootNode.Parent != null && rootNode.Parent != parent)
            {
                rootNode = rootNode.Parent;
            }
            // 更新 Max 值向上传播
            UpdateMaxUpward(rootNode);
            return rootNode;
        }

        int cmp = interval.Low.CompareTo(node.Interval.Low);
        if (cmp == 0)
        {
            cmp = interval.High.CompareTo(node.Interval.High);
        }
        
        Node subtreeRoot;
        bool shouldBeLeft;
        
        if (cmp < 0)
        {
            subtreeRoot = InsertNode(node.Left, interval, node);
            shouldBeLeft = true;
        }
        else
        {
            subtreeRoot = InsertNode(node.Right, interval, node);
            shouldBeLeft = false;
        }

        // 如果 subtreeRoot 的父节点是 node，需要确保 node 的子指针正确指向 subtreeRoot
        // 这很重要，因为如果 node.Left/node.Right 原本是 null，新节点创建后需要链接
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
    /// 查找根节点并检测父指针环
    /// </summary>
    private Node FindRoot(Node node)
    {
        var slow = node;
        var fast = node;
        // Floyd's cycle detection on parent chain
        while (fast.Parent != null)
        {
            slow = slow.Parent!;
            fast = fast.Parent.Parent ?? fast.Parent;
            if (slow == null || fast == null) break;
            if (ReferenceEquals(slow, fast))
            {
                var errorMessage = $"Parent-pointer cycle detected starting at node [{node.Interval.Low}, {node.Interval.High}]";
                throw new InvalidOperationException(errorMessage);
            }
        }

        // No cycle detected, climb to root
        while (node.Parent != null)
            node = node.Parent;
        return node;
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
                        node = parent;
                        parent = RotateLeft(node);  // parent is now the old node (parent.Right)
                        grand = parent.Parent;  // grand remains the same (parent of the old parent)
                        if (grand == null) break;
                    }
                    // Case 3: Node is left child - rotate grandparent
                    parent.IsRed = false;
                    grand.IsRed = true;
                    // RotateRight returns the new root of the subtree (which is parent)
                    node = RotateRight(grand);
                    // After Case 3 rotation, parent is now black and the root of this subtree
                    // The while loop will exit naturally since node.Parent (if exists) will be black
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
                        node = parent;
                        parent = RotateRight(node);  // parent is now the old node (parent.Left)
                        grand = parent.Parent;  // grand remains the same (parent of the old parent)
                        if (grand == null) break;
                    }
                    // Case 3: Node is right child - rotate grandparent
                    parent.IsRed = false;
                    grand.IsRed = true;
                    // RotateLeft returns the new root of the subtree (which is parent)
                    node = RotateLeft(grand);
                    // After Case 3 rotation, parent is now black and the root of this subtree
                    // The while loop will exit naturally since node.Parent (if exists) will be black
                    break;
                }
            }
        }

        // FixInsert 只修复红黑树性质，返回修复后的节点（不一定是根节点）
        // 根节点的查找和设置由 InsertNode 的调用者负责
        return node;
    }

    /// <summary>
    /// 左旋转
    /// </summary>
    private Node RotateLeft(Node node)
    {
        var right = node.Right!;
        // Perform rotation
        node.Right = right.Left;
        if (right.Left != null)
            right.Left.Parent = node;

        // Link right to parent (attach right where node was)
        right.Parent = node.Parent;
        if (node.Parent == null)
        {
            _root = right;
        }
        else if (node == node.Parent.Left)
        {
            node.Parent.Left = right;
        }
        else
        {
            node.Parent.Right = right;
        }

        // Finish rotation
        right.Left = node;
        node.Parent = right;

        // Update Max values
        node.UpdateMax();
        right.UpdateMax();

        return right;
    }

    /// <summary>
    /// 右旋转
    /// </summary>
    private Node RotateRight(Node node)
    {
        var left = node.Left!;
        // Perform rotation
        node.Left = left.Right;
        if (left.Right != null)
            left.Right.Parent = node;

        // Link left to parent (attach left where node was)
        left.Parent = node.Parent;
        if (node.Parent == null)
        {
            _root = left;
        }
        else if (node == node.Parent.Right)
        {
            node.Parent.Right = left;
        }
        else
        {
            node.Parent.Left = left;
        }

        // Finish rotation
        left.Right = node;
        node.Parent = left;

        // Update Max values
        node.UpdateMax();
        left.UpdateMax();

        return left;
    }

    /// <summary>
    /// 删除区间
    /// </summary>
    /// <param name="low">区间左端点</param>
    /// <param name="high">区间右端点</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(TKey low, TKey high)
    {
        var deleteInterval = new Interval(low, high, default(TValue)!);
        var node = FindExactNode(_root, low, high);
        
        if (node == null)
        {
            // 没有完全匹配的节点，查找部分重叠的节点并调整
            return DeletePartialOverlap(low, high);
        }

        // 完全匹配，直接删除
        _root = DeleteNode(_root, node);
        if (_root != null)
        {
            // DeleteNode 可能返回非根节点，需要查找真正的根节点
            _root = FindRoot(_root);
            _root.IsRed = false;
        }
        _count--;
        return true;
    }

    /// <summary>
    /// 删除部分重叠的区间
    /// </summary>
    private bool DeletePartialOverlap(TKey low, TKey high)
    {
        var deleteInterval = new Interval(low, high, default(TValue)!);
        var overlappingNodes = FindOverlappingNodes(_root, deleteInterval);
        
        if (overlappingNodes.Count == 0)
            return false;

        bool deleted = false;
        foreach (var node in overlappingNodes.ToList()) // ToList 避免迭代时修改集合
        {
            var oldInterval = node.Interval;
            var adjustments = new List<Interval>();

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
                if (oldInterval.Low.CompareTo(deleteInterval.Low) < 0)
                {
                    adjustments.Add(new Interval(oldInterval.Low, Decrement(deleteInterval.Low), oldInterval.Value));
                }

                // 创建右区间（如果存在）
                if (oldInterval.High.CompareTo(deleteInterval.High) > 0)
                {
                    adjustments.Add(new Interval(Increment(deleteInterval.High), oldInterval.High, oldInterval.Value));
                }

                deleted = true;
            }
            // 情况3: 部分重叠
            else
            {
                _root = DeleteNode(_root, node);
                _count--;

                // 保留不重叠的部分
                if (oldInterval.Low.CompareTo(deleteInterval.Low) < 0)
                {
                    // 左部分不重叠
                    adjustments.Add(new Interval(oldInterval.Low, Decrement(deleteInterval.Low), oldInterval.Value));
                }
                else if (oldInterval.High.CompareTo(deleteInterval.High) > 0)
                {
                    // 右部分不重叠
                    adjustments.Add(new Interval(Increment(deleteInterval.High), oldInterval.High, oldInterval.Value));
                }

                deleted = true;
            }

            // 插入调整后的区间
            foreach (var adj in adjustments)
            {
                _root = InsertNode(_root, adj, null);
                if (_root != null)
                {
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
    private Node? FindExactNode(Node? node, TKey low, TKey high)
    {
        while (node != null)
        {
            int cmp = low.CompareTo(node.Interval.Low);
            if (cmp == 0)
            {
                cmp = high.CompareTo(node.Interval.High);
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
        Node? child = null;
        Node? parent = null;
        bool isRed;

        // Find node to delete; if has two children, swap with successor
        if (node.Left != null && node.Right != null)
        {
            var successor = GetMinimum(node.Right);
            node.Interval = successor.Interval;
            node = successor;
        }

        child = node.Left ?? node.Right;
        parent = node.Parent;
        isRed = node.IsRed;

        if (child != null)
        {
            child.Parent = parent;
        }

        if (parent == null)
        {
            root = child;
        }
        else if (parent.Left == node)
        {
            parent.Left = child;
        }
        else
        {
            parent.Right = child;
        }

        // Clear removed node's references
        node.Parent = null;
        node.Left = null;
        node.Right = null;

        if (!isRed && root != null)
        {
            root = FixDelete(root, child, parent);
            // FixDelete may return a node that is not the root of the entire tree
            // Find the root of the entire tree by traversing up
            if (root != null)
            {
                while (root.Parent != null)
                    root = root.Parent;
            }
        }

        // Update max upward from parent
        UpdateMaxUpward(parent);

        // Ensure returned root has no parent
        if (root != null)
            root.Parent = null;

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
                    sibling = parent.Right;
                }

                if (sibling != null &&
                    (sibling.Left == null || sibling.Left.IsBlack) &&
                    (sibling.Right == null || sibling.Right.IsBlack))
                {
                    sibling.IsRed = true;
                    node = parent;
                    parent = node.Parent;
                }
                else
                {
                    if (sibling?.Right == null || sibling.Right.IsBlack)
                    {
                        if (sibling?.Left != null)
                            sibling.Left.IsRed = false;
                        if (sibling != null)
                            sibling.IsRed = true;
                        if (sibling != null)
                            root = RotateRight(sibling);
                        sibling = parent.Right;
                    }

                    if (sibling != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Right != null)
                            sibling.Right.IsRed = false;
                    }
                    parent.IsRed = false;
                    root = RotateLeft(parent);
                    node = root;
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
                    sibling = parent.Left;
                }

                if (sibling != null &&
                    (sibling.Left == null || sibling.Left.IsBlack) &&
                    (sibling.Right == null || sibling.Right.IsBlack))
                {
                    sibling.IsRed = true;
                    node = parent;
                    parent = node.Parent;
                }
                else
                {
                    if (sibling?.Left == null || sibling.Left.IsBlack)
                    {
                        if (sibling?.Right != null)
                            sibling.Right.IsRed = false;
                        if (sibling != null)
                            sibling.IsRed = true;
                        if (sibling != null)
                            root = RotateLeft(sibling);
                        sibling = parent.Left;
                    }

                    if (sibling != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Left != null)
                            sibling.Left.IsRed = false;
                    }
                    parent.IsRed = false;
                    root = RotateRight(parent);
                    node = root;
                }
            }
        }

        if (node != null)
            node.IsRed = false;

        return root;
    }

    /// <summary>
    /// 查询与给定区间重叠的所有区间
    /// </summary>
    public List<Interval> QueryOverlapping(TKey low, TKey high)
    {
        var result = new List<Interval>();
        var queryInterval = new Interval(low, high, default(TValue)!);
        QueryOverlappingRecursive(_root, queryInterval, result);
        // Sort by Low to ensure consistent ordering
        result.Sort((a, b) => a.Low.CompareTo(b.Low));
        return result;
    }

    /// <summary>
    /// 查询与给定区间重叠的所有区间（使用 yield 实现，延迟求值）
    /// </summary>
    public IEnumerable<Interval> QueryOverlappingEnumerable(TKey low, TKey high)
    {
        var queryInterval = new Interval(low, high, default(TValue)!);
        return QueryOverlappingRecursiveEnumerable(_root, queryInterval);
    }

    private void QueryOverlappingRecursive(Node? node, Interval queryInterval, List<Interval> result)
    {
        if (node == null)
            return;

        // 如果左子树的最大值大于等于查询区间的左端点，则左子树可能有重叠
        if (node.Left != null && node.Left.Max.CompareTo(queryInterval.Low) >= 0)
        {
            QueryOverlappingRecursive(node.Left, queryInterval, result);
        }

        // 检查当前节点是否重叠
        if (node.Interval.Overlaps(queryInterval))
        {
            result.Add(node.Interval);
        }

        // 如果右子树的最大值大于等于查询区间的左端点，则右子树可能有重叠
        if (node.Right != null && node.Right.Max.CompareTo(queryInterval.Low) >= 0)
        {
            QueryOverlappingRecursive(node.Right, queryInterval, result);
        }
    }

    private IEnumerable<Interval> QueryOverlappingRecursiveEnumerable(Node? node, Interval queryInterval)
    {
        if (node == null)
            yield break;

        // 如果左子树的最大值大于等于查询区间的左端点，则左子树可能有重叠
        if (node.Left != null && node.Left.Max.CompareTo(queryInterval.Low) >= 0)
        {
            foreach (var interval in QueryOverlappingRecursiveEnumerable(node.Left, queryInterval))
            {
                yield return interval;
            }
        }

        // 检查当前节点是否重叠
        if (node.Interval.Overlaps(queryInterval))
        {
            yield return node.Interval;
        }

        // 如果右子树的最大值大于等于查询区间的左端点，则右子树可能有重叠
        if (node.Right != null && node.Right.Max.CompareTo(queryInterval.Low) >= 0)
        {
            foreach (var interval in QueryOverlappingRecursiveEnumerable(node.Right, queryInterval))
            {
                yield return interval;
            }
        }
    }

    /// <summary>
    /// 查询包含指定点的区间（由于区间不重叠，最多返回一个区间）
    /// </summary>
    public Interval? QueryPoint(TKey point)
    {
        var results = QueryOverlapping(point, point);
        return results.Count > 0 ? results[0] : null;
    }

    /// <summary>
    /// 获取所有区间（中序遍历）
    /// </summary>
    public List<Interval> GetAllIntervals()
    {
        var result = new List<Interval>();
        InOrderTraversal(_root, result);
        return result;
    }

    private void InOrderTraversal(Node? node, List<Interval> result)
    {
        if (node == null)
            return;

        InOrderTraversal(node.Left, result);
        result.Add(node.Interval);
        InOrderTraversal(node.Right, result);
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

    // 辅助方法：整数运算
    private static TKey Min(TKey a, TKey b) => a.CompareTo(b) <= 0 ? a : b;
    private static TKey Max(TKey a, TKey b) => a.CompareTo(b) >= 0 ? a : b;

    /// <summary>
    /// 递减整数（支持 int, long 等）
    /// </summary>
    private static TKey Decrement(TKey value)
    {
        return value switch
        {
            int i => (TKey)(object)(i - 1),
            long l => (TKey)(object)(l - 1),
            short s => (TKey)(object)(short)(s - 1),
            byte b => (TKey)(object)(byte)(b - 1),
            uint ui => (TKey)(object)(ui - 1),
            ulong ul => (TKey)(object)(ul - 1),
            ushort us => (TKey)(object)(ushort)(us - 1),
            sbyte sb => (TKey)(object)(sbyte)(sb - 1),
            _ => throw new NotSupportedException($"Type {typeof(TKey)} is not supported")
        };
    }

    /// <summary>
    /// 递增整数（支持 int, long 等）
    /// </summary>
    private static TKey Increment(TKey value)
    {
        return value switch
        {
            int i => (TKey)(object)(i + 1),
            long l => (TKey)(object)(l + 1),
            short s => (TKey)(object)(short)(s + 1),
            byte b => (TKey)(object)(byte)(b + 1),
            uint ui => (TKey)(object)(ui + 1),
            ulong ul => (TKey)(object)(ul + 1),
            ushort us => (TKey)(object)(ushort)(us + 1),
            sbyte sb => (TKey)(object)(sbyte)(sb + 1),
            _ => throw new NotSupportedException($"Type {typeof(TKey)} is not supported")
        };
    }
}

