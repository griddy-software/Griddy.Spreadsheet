using System;
using System.Collections.Generic;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 基于红黑树的自平衡区间树实现
/// 支持高效的区间插入、删除和查询操作
/// </summary>
/// <typeparam name="T">区间端点类型，必须实现 IComparable&lt;T&gt;</typeparam>
/// <typeparam name="TData">区间关联的数据类型</typeparam>
public class IntervalTree<T, TData> where T : IComparable<T>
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
    /// 区间结构
    /// </summary>
    public readonly struct Interval : IEquatable<Interval>
    {
        public T Low { get; }
        public T High { get; }
        public TData Data { get; }

        public Interval(T low, T high, TData data)
        {
            if (low.CompareTo(high) > 0)
                throw new ArgumentException("Low must be less than or equal to High");
            Low = low;
            High = high;
            Data = data;
        }

        /// <summary>
        /// 判断两个区间是否重叠
        /// </summary>
        public bool Overlaps(Interval other)
        {
            return Low.CompareTo(other.High) <= 0 && High.CompareTo(other.Low) >= 0;
        }

        public bool Equals(Interval other)
        {
            return EqualityComparer<T>.Default.Equals(Low, other.Low) &&
                   EqualityComparer<T>.Default.Equals(High, other.High) &&
                   EqualityComparer<TData>.Default.Equals(Data, other.Data);
        }

        public override bool Equals(object? obj)
        {
            return obj is Interval other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Low, High, Data);
        }

        public override string ToString()
        {
            return $"[{Low}, {High}] -> {Data}";
        }
    }

    /// <summary>
    /// 红黑树节点
    /// </summary>
    private class Node
    {
        public Interval Interval { get; set; }
        public T Max { get; set; }  // 子树中最大的 High 值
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
    /// 插入一个区间
    /// </summary>
    /// <param name="low">区间左端点</param>
    /// <param name="high">区间右端点</param>
    /// <param name="data">区间关联的数据</param>
    public void Insert(T low, T high, TData data)
    {
        var interval = new Interval(low, high, data);

        var z = new Node(interval);

        // Standard BST insert (iterative) to avoid recursion issues and ensure
        // we only run red-black fixup on the newly inserted node.
        Node? y = null;
        Node? x = _root;

        while (x != null)
        {
            y = x;
            int cmp = CompareIntervals(interval, x.Interval);
            x = (cmp < 0) ? x.Left : x.Right;
        }

        z.Parent = y;
        if (y == null)
        {
            _root = z;
        }
        else if (CompareIntervals(interval, y.Interval) < 0)
        {
            y.Left = z;
        }
        else
        {
            y.Right = z;
        }

        // Update Max from z up to root.
        UpdateMaxUpward(z);

        FixInsert(z);
        if (_root != null)
            _root.IsRed = false; // Root is always black

        _count++;
    }

    private static int CompareIntervals(Interval a, Interval b)
    {
        int cmp = a.Low.CompareTo(b.Low);
        if (cmp != 0) return cmp;
        // If Low equal, compare High so duplicates still get deterministic ordering.
        return a.High.CompareTo(b.High);
    }

    /// <summary>
    /// 修复插入后的红黑树性质
    /// </summary>
    private void FixInsert(Node node)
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
                    // Case 1: 叔叔节点是红色
                    parent.IsRed = false;
                    uncle.IsRed = false;
                    grand.IsRed = true;
                    node = grand;
                }
                else
                {
                    // Case 2: 叔叔节点是黑色，当前节点是右子节点
                    if (node == parent.Right)
                    {
                        node = parent;
                        RotateLeft(node);
                        parent = node.Parent!;
                        grand = parent.Parent!;
                    }
                    // Case 3: 叔叔节点是黑色，当前节点是左子节点
                    parent.IsRed = false;
                    grand.IsRed = true;
                    RotateRight(grand);
                }
            }
            else
            {
                // 对称情况
                var uncle = grand.Left;
                if (uncle != null && uncle.IsRed)
                {
                    parent.IsRed = false;
                    uncle.IsRed = false;
                    grand.IsRed = true;
                    node = grand;
                }
                else
                {
                    if (node == parent.Left)
                    {
                        node = parent;
                        RotateRight(node);
                        parent = node.Parent!;
                        grand = parent.Parent!;
                    }
                    parent.IsRed = false;
                    grand.IsRed = true;
                    RotateLeft(grand);
                }
            }
        }
    }

    /// <summary>
    /// 左旋转
    /// </summary>
    private void RotateLeft(Node node)
    {
        var right = node.Right!;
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

        // Maintain Max after rotation (node moved down).
        node.UpdateMax();
        right.UpdateMax();
        UpdateMaxUpward(right.Parent);
    }

    /// <summary>
    /// 右旋转
    /// </summary>
    private void RotateRight(Node node)
    {
        var left = node.Left!;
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
        UpdateMaxUpward(left.Parent);
    }

    /// <summary>
    /// 删除一个区间（仅根据端点匹配）
    /// </summary>
    /// <param name="low">区间左端点</param>
    /// <param name="high">区间右端点</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(T low, T high)
    {
        return Delete(low, high, matchData: false, default!);
    }

    /// <summary>
    /// 删除一个区间（根据端点和数据精确匹配）
    /// </summary>
    /// <param name="low">区间左端点</param>
    /// <param name="high">区间右端点</param>
    /// <param name="data">区间关联的数据</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(T low, T high, TData data)
    {
        return Delete(low, high, matchData: true, data);
    }

    private bool Delete(T low, T high, bool matchData, TData data)
    {
        var node = FindNode(_root, low, high, matchData, data);
        if (node == null)
            return false;

        _root = DeleteNode(_root, node);
        if (_root != null)
        {
            // 向上遍历到根节点（旋转可能改变了根节点）
            while (_root.Parent != null)
                _root = _root.Parent;
            _root.IsRed = false;
        }
        _count--;
        return true;
    }

    private Node? FindNode(Node? node, T low, T high, bool matchData, TData data)
    {
        while (node != null)
        {
            int cmp = low.CompareTo(node.Interval.Low);
            if (cmp == 0)
            {
                cmp = high.CompareTo(node.Interval.High);
                if (cmp == 0)
                {
                    // 如果不需要匹配 data，或者 data 匹配，则返回该节点
                    if (!matchData || EqualityComparer<TData>.Default.Equals(data, node.Interval.Data))
                        return node;
                }
            }

            if (cmp < 0)
                node = node.Left;
            else
                node = node.Right;
        }
        return null;
    }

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
            // Max 值会在后续的 UpdateMax 中重新计算
            node = successor;
        }

        child = node.Left ?? node.Right;
        parent = node.Parent;
        isRed = node.IsRed;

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
        }

        // 更新所有祖先节点的 Max 值
        UpdateMaxUpward(parent);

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
                    RotateLeft(parent);
                    root = _root!;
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
                        {
                            RotateRight(sibling);
                            root = _root!;
                        }
                        sibling = parent.Right;
                    }

                    if (sibling != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Right != null)
                            sibling.Right.IsRed = false;
                    }
                    parent.IsRed = false;
                    RotateLeft(parent);
                    root = _root!;
                    node = root;
                }
            }
            else if (parent != null)
            {
                // 对称情况
                var sibling = parent.Left;
                if (sibling != null && sibling.IsRed)
                {
                    sibling.IsRed = false;
                    parent.IsRed = true;
                    RotateRight(parent);
                    root = _root!;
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
                        {
                            RotateLeft(sibling);
                            root = _root!;
                        }
                        sibling = parent.Left;
                    }

                    if (sibling != null)
                    {
                        sibling.IsRed = parent.IsRed;
                        if (sibling.Left != null)
                            sibling.Left.IsRed = false;
                    }
                    parent.IsRed = false;
                    RotateRight(parent);
                    root = _root!;
                    node = root;
                }
            }
        }

        if (node != null)
            node.IsRed = false;

        return root;
    }

    /// <summary>
    /// 查找与给定区间重叠的所有区间
    /// </summary>
    /// <param name="low">查询区间的左端点</param>
    /// <param name="high">查询区间的右端点</param>
    /// <returns>所有重叠的区间列表（包含数据）</returns>
    public List<Interval> QueryOverlapping(T low, T high)
    {
        var result = new List<Interval>();
        QueryOverlapping(_root, low, high, result);
        return result;
    }

    private void QueryOverlapping(Node? node, T queryLow, T queryHigh, List<Interval> result)
    {
        if (node == null)
            return;

        // 如果左子树的最大值小于查询区间的左端点，则左子树不可能有重叠
        if (node.Left != null && node.Left.Max.CompareTo(queryLow) >= 0)
        {
            QueryOverlapping(node.Left, queryLow, queryHigh, result);
        }

        // 检查当前节点是否重叠
        if (node.Interval.Low.CompareTo(queryHigh) <= 0 && node.Interval.High.CompareTo(queryLow) >= 0)
        {
            result.Add(node.Interval);
        }

        // 如果当前节点的 Low 小于等于查询区间的 High，则右子树可能有重叠
        if (node.Right != null && node.Interval.Low.CompareTo(queryHigh) <= 0)
        {
            QueryOverlapping(node.Right, queryLow, queryHigh, result);
        }
    }

    /// <summary>
    /// 查找与给定点重叠的所有区间
    /// </summary>
    /// <param name="point">查询点</param>
    /// <returns>所有包含该点的区间列表（包含数据）</returns>
    public List<Interval> QueryPoint(T point)
    {
        return QueryOverlapping(point, point);
    }

    /// <summary>
    /// 检查是否存在与给定区间重叠的区间
    /// </summary>
    /// <param name="low">查询区间的左端点</param>
    /// <param name="high">查询区间的右端点</param>
    /// <returns>是否存在重叠</returns>
    public bool HasOverlapping(T low, T high)
    {
        return HasOverlapping(_root, low, high);
    }

    private bool HasOverlapping(Node? node, T queryLow, T queryHigh)
    {
        if (node == null)
            return false;

        if (node.Interval.Low.CompareTo(queryHigh) <= 0 && node.Interval.High.CompareTo(queryLow) >= 0)
            return true;

        if (node.Left != null && node.Left.Max.CompareTo(queryLow) >= 0)
        {
            if (HasOverlapping(node.Left, queryLow, queryHigh))
                return true;
        }

        if (node.Right != null && node.Interval.Low.CompareTo(queryHigh) <= 0)
        {
            if (HasOverlapping(node.Right, queryLow, queryHigh))
                return true;
        }

        return false;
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
    /// 获取所有区间（中序遍历）
    /// </summary>
    /// <returns>所有区间的列表</returns>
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
                return -1;  // 红色节点的子节点不能都是红色
        }

        int leftBlackHeight = ValidateNode(node.Left);
        int rightBlackHeight = ValidateNode(node.Right);

        if (leftBlackHeight < 0 || rightBlackHeight < 0)
            return -1;

        if (leftBlackHeight != rightBlackHeight)
            return -1;  // 从任意节点到叶子的黑色节点数必须相同

        return leftBlackHeight + (node.IsBlack ? 1 : 0);
    }
}
