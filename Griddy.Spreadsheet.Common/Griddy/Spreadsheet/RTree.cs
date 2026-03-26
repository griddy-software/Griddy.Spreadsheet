using System;
using System.Collections.Generic;
using System.Linq;

namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 高效的二维RTree实现
/// 基于R*-tree算法，支持矩形范围查询和最近邻搜索
/// </summary>
/// <typeparam name="TData">与矩形关联的数据类型</typeparam>
public class RTree<TData>
{
    private const int DefaultMinEntries = 2;
    private const int DefaultMaxEntries = 8;
    private const double ReinsertRatio = 0.3; // R*-tree重新插入比例

    private readonly int _minEntries;
    private readonly int _maxEntries;
    private Node? _root;
    private int _count;

    /// <summary>
    /// 获取树中矩形的数量
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// 判断树是否为空
    /// </summary>
    public bool IsEmpty => _root == null;

    /// <summary>
    /// 二维矩形结构（MBR - Minimum Bounding Rect）
    /// </summary>
    public readonly struct Rectangle : IEquatable<Rectangle>
    {
        public int MinX { get; }
        public int MinY { get; }
        public int MaxX { get; }
        public int MaxY { get; }

        public Rectangle(int minX, int minY, int maxX, int maxY)
        {
            if (minX > maxX || minY > maxY)
                throw new ArgumentException("Min coordinates must be less than or equal to max coordinates");
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        /// <summary>
        /// 矩形的宽度
        /// </summary>
        public double Width => MaxX - MinX;

        /// <summary>
        /// 矩形的高度
        /// </summary>
        public double Height => MaxY - MinY;

        /// <summary>
        /// 矩形的面积
        /// </summary>
        public double Area => Width * Height;

        /// <summary>
        /// 矩形的周长
        /// </summary>
        public double Perimeter => 2 * (Width + Height);

        /// <summary>
        /// 判断两个矩形是否重叠
        /// </summary>
        public bool Overlaps(Rectangle other)
        {
            return MinX <= other.MaxX && MaxX >= other.MinX &&
                   MinY <= other.MaxY && MaxY >= other.MinY;
        }

        /// <summary>
        /// 判断当前矩形是否完全包含另一个矩形
        /// </summary>
        public bool Contains(Rectangle other)
        {
            return MinX <= other.MinX && MaxX >= other.MaxX &&
                   MinY <= other.MinY && MaxY >= other.MaxY;
        }

        /// <summary>
        /// 判断点是否在矩形内
        /// </summary>
        public bool Contains(int x, int y)
        {
            return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        }

        /// <summary>
        /// 计算两个矩形的并集
        /// </summary>
        public Rectangle Union(Rectangle other)
        {
            return new Rectangle(
                Math.Min(MinX, other.MinX),
                Math.Min(MinY, other.MinY),
                Math.Max(MaxX, other.MaxX),
                Math.Max(MaxY, other.MaxY)
            );
        }

        /// <summary>
        /// 计算两个矩形的交集
        /// </summary>
        public Rectangle? Intersection(Rectangle other)
        {
            int minX = Math.Max(MinX, other.MinX);
            int minY = Math.Max(MinY, other.MinY);
            int maxX = Math.Min(MaxX, other.MaxX);
            int maxY = Math.Min(MaxY, other.MaxY);

            if (minX > maxX || minY > maxY)
                return null;

            return new Rectangle(minX, minY, maxX, maxY);
        }

        /// <summary>
        /// 计算扩展当前矩形以包含另一个矩形所需的面积增量
        /// </summary>
        public double Enlargement(Rectangle other)
        {
            return Union(other).Area - Area;
        }

        /// <summary>
        /// 计算到点的最小距离（如果点在矩形内则返回0）
        /// </summary>
        public double DistanceToPoint(int x, int y)
        {
            double dx = Math.Max(0, Math.Max(MinX - x, x - MaxX));
            double dy = Math.Max(0, Math.Max(MinY - y, y - MaxY));
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public bool Equals(Rectangle other)
        {
            return MinX.Equals(other.MinX) && MinY.Equals(other.MinY) &&
                   MaxX.Equals(other.MaxX) && MaxY.Equals(other.MaxY);
        }

        public override bool Equals(object? obj)
        {
            return obj is Rectangle other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(MinX, MinY, MaxX, MaxY);
        }

        public override string ToString()
        {
            return $"Rect[({MinX}, {MinY}), ({MaxX}, {MaxY})]";
        }
    }

    /// <summary>
    /// 条目：包含矩形和关联数据
    /// </summary>
    public readonly struct Entry
    {
        public Rectangle Bounds { get; }
        public TData Data { get; }

        public Entry(Rectangle bounds, TData data)
        {
            Bounds = bounds;
            Data = data;
        }

        public override string ToString()
        {
            return $"{Bounds} -> {Data}";
        }
    }

    /// <summary>
    /// RTree节点
    /// </summary>
    private class Node
    {
        public Rectangle Bounds { get; set; }
        public List<Entry> Entries { get; }
        public List<Node>? Children { get; }
        public Node? Parent { get; set; }
        public bool IsLeaf => Children == null;

        public Node(bool isLeaf)
        {
            Bounds = new Rectangle(0, 0, 0, 0);
            Entries = new List<Entry>();
            Children = isLeaf ? null : new List<Node>();
            Parent = null;
        }

        /// <summary>
        /// 更新节点的边界框
        /// </summary>
        public void UpdateBounds()
        {
            if (IsLeaf)
            {
                if (Entries.Count == 0)
                {
                    Bounds = new Rectangle(0, 0, 0, 0);
                    return;
                }

                Bounds = Entries[0].Bounds;
                for (int i = 1; i < Entries.Count; i++)
                {
                    Bounds = Bounds.Union(Entries[i].Bounds);
                }
            }
            else
            {
                if (Children!.Count == 0)
                {
                    Bounds = new Rectangle(0, 0, 0, 0);
                    return;
                }

                Bounds = Children[0].Bounds;
                for (int i = 1; i < Children.Count; i++)
                {
                    Bounds = Bounds.Union(Children[i].Bounds);
                }
            }
        }
    }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="minEntries">节点最小条目数（默认2）</param>
    /// <param name="maxEntries">节点最大条目数（默认8）</param>
    public RTree(int minEntries = DefaultMinEntries, int maxEntries = DefaultMaxEntries)
    {
        if (minEntries < 1 || minEntries > maxEntries / 2)
            throw new ArgumentException("minEntries must be at least 1 and at most maxEntries/2");
        if (maxEntries < 2)
            throw new ArgumentException("maxEntries must be at least 2");

        _minEntries = minEntries;
        _maxEntries = maxEntries;
    }

    /// <summary>
    /// 插入一个矩形及其关联数据
    /// </summary>
    public void Insert(Rectangle bounds, TData data)
    {
        var entry = new Entry(bounds, data);
        
        if (_root == null)
        {
            _root = new Node(true);
            _root.Entries.Add(entry);
            _root.UpdateBounds();
            _count = 1;
            return;
        }

        // 选择插入路径
        var leaf = ChooseLeaf(_root, bounds);
        
        // 插入到叶子节点
        leaf.Entries.Add(entry);
        leaf.UpdateBounds();
        
        // 设置父指针（叶子节点不需要，但保持一致性）

        // 如果节点溢出，进行分裂
        Node? newNode = null;
        if (leaf.Entries.Count > _maxEntries)
        {
            newNode = SplitNode(leaf);
        }

        // 调整树结构
        AdjustTree(leaf, newNode);
        _count++;
    }

    /// <summary>
    /// 删除一个矩形
    /// </summary>
    /// <param name="bounds">要删除的矩形</param>
    /// <param name="data">关联的数据（用于精确匹配）</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(Rectangle bounds, TData data)
    {
        if (_root == null)
            return false;

        var entry = new Entry(bounds, data);
        var leaf = FindLeaf(_root, entry);
        
        if (leaf == null)
            return false;

        // 从叶子节点删除
        if (!leaf.Entries.Remove(entry))
            return false;

        _count--;
        CondenseTree(leaf);
        
        // 如果根节点只有一个子节点，降低树的高度
        if (_root.Children != null && _root.Children.Count == 1)
        {
            _root = _root.Children[0];
        }
        else if (_root.Entries.Count == 0 && _root.Children != null && _root.Children.Count == 0)
        {
            _root = null;
        }

        return true;
    }

    /// <summary>
    /// 查找与给定矩形重叠的所有条目
    /// </summary>
    public List<Entry> Query(Rectangle bounds)
    {
        var results = new List<Entry>();
        if (_root != null)
        {
            QueryRecursive(_root, bounds, results);
        }
        return results;
    }

    /// <summary>
    /// 查找包含给定点的所有条目
    /// </summary>
    public List<Entry> QueryPoint(int x, int y)
    {
        var results = new List<Entry>();
        if (_root != null)
        {
            QueryPointRecursive(_root, x, y, results);
        }
        return results;
    }

    /// <summary>
    /// 查找最近的k个条目
    /// </summary>
    public List<Entry> NearestNeighbors(int x, int y, int k = 1)
    {
        if (_root == null || k <= 0)
            return new List<Entry>();

        var results = new List<(Entry entry, double distance)>();
        NearestNeighborsRecursive(_root, x, y, k, results);
        
        return results
            .OrderBy(r => r.distance)
            .Take(k)
            .Select(r => r.entry)
            .ToList();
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
    /// 获取所有条目
    /// </summary>
    public List<Entry> GetAllEntries()
    {
        var results = new List<Entry>();
        if (_root != null)
        {
            GetAllEntriesRecursive(_root, results);
        }
        return results;
    }

    #region 私有方法

    /// <summary>
    /// 选择插入路径（选择需要最小扩展的节点）
    /// </summary>
    /// <param name="targetIsLeaf">目标节点是否为叶子节点</param>
    private Node ChooseNode(Node node, Rectangle bounds, bool targetIsLeaf)
    {
        while (!node.IsLeaf)
        {
            // 检查子节点列表是否为空
            if (node.Children == null || node.Children.Count == 0)
                break;

            // 如果目标是叶子节点，继续向下直到叶子
            // 如果目标不是叶子节点，继续向下直到找到与目标同层的节点
            if (targetIsLeaf && node.Children[0].IsLeaf)
                break;
            if (!targetIsLeaf && !node.Children[0].IsLeaf && node.Children[0].Children != null && node.Children[0].Children.Count > 0 && node.Children[0].Children[0].IsLeaf)
                break;

            Node? bestChild = null;
            double minEnlargement = double.MaxValue;
            double minArea = double.MaxValue;

            foreach (var child in node.Children)
            {
                double enlargement = child.Bounds.Enlargement(bounds);
                double area = child.Bounds.Area;

                if (enlargement < minEnlargement || 
                    (enlargement == minEnlargement && area < minArea))
                {
                    minEnlargement = enlargement;
                    minArea = area;
                    bestChild = child;
                }
            }

            // 如果没有找到最佳子节点，退出循环
            if (bestChild == null)
                break;

            node = bestChild;
        }

        return node;
    }

    /// <summary>
    /// 为重新插入选择目标节点（用于R*-tree的重新插入策略）
    /// </summary>
    private Node ChooseNodeForReinsert(Node node, Rectangle bounds, bool insertingLeaf)
    {
        // 找到应该包含此节点的父节点（与要插入的节点类型匹配）
        while (!node.IsLeaf)
        {
            // 检查子节点列表是否为空
            if (node.Children == null || node.Children.Count == 0)
                break;

            // 如果要插入的是叶子节点，找到叶子节点的父节点
            // 如果要插入的是非叶子节点，找到非叶子节点的父节点
            bool shouldStop = insertingLeaf 
                ? (node.Children[0].IsLeaf) 
                : (!node.Children[0].IsLeaf && (node.Children[0].Children == null || node.Children[0].Children.Count == 0 || node.Children[0].Children[0].IsLeaf));

            if (shouldStop)
                break;

            Node? bestChild = null;
            double minEnlargement = double.MaxValue;
            double minArea = double.MaxValue;

            foreach (var child in node.Children)
            {
                double enlargement = child.Bounds.Enlargement(bounds);
                double area = child.Bounds.Area;

                if (enlargement < minEnlargement || 
                    (enlargement == minEnlargement && area < minArea))
                {
                    minEnlargement = enlargement;
                    minArea = area;
                    bestChild = child;
                }
            }

            // 如果没有找到最佳子节点，退出循环
            if (bestChild == null)
                break;

            node = bestChild;
        }

        return node;
    }

    /// <summary>
    /// 选择插入路径（选择需要最小扩展的叶子节点）
    /// </summary>
    private Node ChooseLeaf(Node node, Rectangle bounds)
    {
        return ChooseNode(node, bounds, true);
    }

    /// <summary>
    /// 查找包含指定条目的叶子节点及其父节点路径
    /// </summary>
    private (Node? leaf, List<Node> path) FindLeafWithPath(Node node, Entry entry)
    {
        var path = new List<Node>();
        var current = node;

        while (!current.IsLeaf)
        {
            path.Add(current);
            bool found = false;
            foreach (var child in current.Children!)
            {
                if (child.Bounds.Overlaps(entry.Bounds))
                {
                    current = child;
                    found = true;
                    break;
                }
            }
            if (!found)
                return (null, path);
        }

        if (current.Entries.Contains(entry))
        {
            return (current, path);
        }

        return (null, path);
    }

    /// <summary>
    /// 查找包含指定条目的叶子节点
    /// </summary>
    private Node? FindLeaf(Node node, Entry entry)
    {
        if (node.IsLeaf)
        {
            if (node.Entries.Contains(entry))
                return node;
            return null;
        }

        foreach (var child in node.Children!)
        {
            if (child.Bounds.Overlaps(entry.Bounds))
            {
                var result = FindLeaf(child, entry);
                if (result != null)
                    return result;
            }
        }

        return null;
    }

    /// <summary>
    /// 分裂节点（使用R*-tree的二次分裂策略）
    /// </summary>
    private Node SplitNode(Node node, bool allowReinsert = true)
    {
        // R*-tree: 尝试重新插入部分条目（仅对非叶子节点，且仅尝试一次）
        if (allowReinsert && !node.IsLeaf && node.Children!.Count > _maxEntries)
        {
            int reinsertCount = (int)(node.Children.Count * ReinsertRatio);
            if (reinsertCount > 0 && reinsertCount < node.Children.Count)
            {
                var toReinsert = new List<Node>();
                
                // 按距离中心点的距离排序，选择距离最远的条目重新插入
                var centerX = node.Bounds.MinX + (int)(node.Bounds.Width / 2);
                var centerY = node.Bounds.MinY + (int)(node.Bounds.Height / 2);
                
                var sorted = node.Children
                    .Select((child, idx) => new { child, idx, dist = child.Bounds.DistanceToPoint(centerX, centerY) })
                    .OrderByDescending(x => x.dist)
                    .Take(reinsertCount)
                    .ToList();

                foreach (var item in sorted)
                {
                    toReinsert.Add(node.Children[item.idx]);
                }

                // 从原节点移除（从后往前删除以避免索引问题）
                foreach (var item in sorted.OrderByDescending(x => x.idx))
                {
                    node.Children.RemoveAt(item.idx);
                }

                // 重新插入（选择需要最小扩展的非叶子节点，因为要插入的是子节点）
                foreach (var child in toReinsert)
                {
                    child.Parent = null;
                    // 找到应该包含此子节点的非叶子节点（与child同层）
                    var targetNode = ChooseNodeForReinsert(_root!, child.Bounds, child.IsLeaf);
                    targetNode.Children!.Add(child);
                    child.Parent = targetNode;
                    child.UpdateBounds();
                    targetNode.UpdateBounds();
                    
                    // 如果目标节点溢出，继续分裂（但不允许再次尝试reinsert，避免无限递归）
                    if (targetNode.Children.Count > _maxEntries)
                    {
                        var splitNode = SplitNode(targetNode, allowReinsert: false);
                        if (splitNode != null)
                        {
                            AdjustTree(targetNode, splitNode);
                        }
                    }
                }

                node.UpdateBounds();
                
                // 如果节点仍然溢出，继续分裂（但不允许再次尝试reinsert，避免无限递归）
                if (node.Children.Count > _maxEntries)
                {
                    return SplitNode(node, allowReinsert: false);
                }
                
                return null;
            }
        }

        // 使用二次分裂算法
        var allItems = node.IsLeaf 
            ? node.Entries.Select(e => (object)e).ToList()
            : node.Children!.Select(c => (object)c).ToList();

        // 选择分裂轴（选择方差最大的轴）
        int splitAxis = ChooseSplitAxis(allItems, node.IsLeaf);
        
        // 沿选定轴排序
        SortByAxis(allItems, splitAxis, node.IsLeaf);
        
        // 选择分裂点
        int splitIndex = ChooseSplitIndex(allItems, node.IsLeaf);

        // 创建新节点
        var newNode = new Node(node.IsLeaf);
        newNode.Parent = node.Parent;
        
        if (node.IsLeaf)
        {
            // 分裂条目
            var entries = allItems.Cast<Entry>().ToList();
            newNode.Entries.AddRange(entries.Skip(splitIndex));
            node.Entries.Clear();
            node.Entries.AddRange(entries.Take(splitIndex));
        }
        else
        {
            // 分裂子节点
            var children = allItems.Cast<Node>().ToList();
            newNode.Children!.AddRange(children.Skip(splitIndex));
            // 更新新节点中所有子节点的父指针
            foreach (var child in newNode.Children)
            {
                child.Parent = newNode;
            }
            
            node.Children!.Clear();
            node.Children.AddRange(children.Take(splitIndex));
            // 确保原节点中所有子节点的父指针正确
            foreach (var child in node.Children)
            {
                child.Parent = node;
            }
        }

        node.UpdateBounds();
        newNode.UpdateBounds();

        return newNode;
    }

    /// <summary>
    /// 选择分裂轴（选择方差最大的轴）
    /// </summary>
    private int ChooseSplitAxis(List<object> items, bool isLeaf)
    {
        double maxVariance = -1;
        int bestAxis = 0;

        for (int axis = 0; axis < 2; axis++) // 0=X轴, 1=Y轴
        {
            double sum = 0;
            double sumSq = 0;
            int count = 0;

            foreach (var item in items)
            {
                double center = GetCenter(item, axis, isLeaf);
                sum += center;
                sumSq += center * center;
                count++;
            }

            double variance = (sumSq / count) - (sum / count) * (sum / count);
            if (variance > maxVariance)
            {
                maxVariance = variance;
                bestAxis = axis;
            }
        }

        return bestAxis;
    }

    /// <summary>
    /// 获取矩形在指定轴上的中心点
    /// </summary>
    private double GetCenter(object item, int axis, bool isLeaf)
    {
        Rectangle bounds;
        if (isLeaf)
            bounds = ((Entry)item).Bounds;
        else
            bounds = ((Node)item).Bounds;

        return axis == 0 ? (bounds.MinX + bounds.MaxX) / 2.0 : (bounds.MinY + bounds.MaxY) / 2.0;
    }

    /// <summary>
    /// 按指定轴排序
    /// </summary>
    private void SortByAxis(List<object> items, int axis, bool isLeaf)
    {
        items.Sort((a, b) =>
        {
            double centerA = GetCenter(a, axis, isLeaf);
            double centerB = GetCenter(b, axis, isLeaf);
            return centerA.CompareTo(centerB);
        });
    }

    /// <summary>
    /// 选择分裂点（选择最小化重叠和面积的点）
    /// </summary>
    private int ChooseSplitIndex(List<object> items, bool isLeaf)
    {
        int bestIndex = _minEntries;
        double minOverlap = double.MaxValue;
        double minArea = double.MaxValue;

        for (int i = _minEntries; i <= items.Count - _minEntries; i++)
        {
            Rectangle bounds1, bounds2;

            if (isLeaf)
            {
                var entries = items.Cast<Entry>().ToList();
                bounds1 = entries.Take(i).Select(e => e.Bounds).Aggregate((a, b) => a.Union(b));
                bounds2 = entries.Skip(i).Select(e => e.Bounds).Aggregate((a, b) => a.Union(b));
            }
            else
            {
                var children = items.Cast<Node>().ToList();
                bounds1 = children.Take(i).Select(c => c.Bounds).Aggregate((a, b) => a.Union(b));
                bounds2 = children.Skip(i).Select(c => c.Bounds).Aggregate((a, b) => a.Union(b));
            }

            var intersection = bounds1.Intersection(bounds2);
            double overlap = intersection?.Area ?? 0;
            double area = bounds1.Area + bounds2.Area;

            if (overlap < minOverlap || (overlap == minOverlap && area < minArea))
            {
                minOverlap = overlap;
                minArea = area;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    /// <summary>
    /// 调整树结构（向上传播分裂）
    /// </summary>
    private void AdjustTree(Node node, Node? newNode)
    {
        while (node != _root)
        {
            node.UpdateBounds();
            
            if (newNode != null)
            {
                // 将新节点添加到父节点
                var parent = node.Parent;
                if (parent != null)
                {
                    parent.Children!.Add(newNode);
                    newNode.Parent = parent;
                    parent.UpdateBounds();
                    
                    // 如果父节点溢出，继续分裂
                    if (parent.Children.Count > _maxEntries)
                    {
                        newNode = SplitNode(parent);
                        node = parent;
                    }
                    else
                    {
                        newNode = null;
                        node = parent;
                    }
                }
                else
                {
                    // 节点是根节点，创建新根
                    break;
                }
            }
            else
            {
                node = node.Parent!;
            }
        }

        // 处理根节点分裂
        if (newNode != null && node == _root)
        {
            // 根节点分裂，创建新根
            var newRoot = new Node(false);
            newRoot.Children!.Add(_root);
            _root.Parent = newRoot;
            newRoot.Children.Add(newNode);
            newNode.Parent = newRoot;
            newRoot.UpdateBounds();
            _root = newRoot;
        }
        else if (_root != null)
        {
            _root.UpdateBounds();
        }
    }

    /// <summary>
    /// 压缩树（删除后向上调整）
    /// </summary>
    private void CondenseTree(Node leaf)
    {
        var orphans = new List<Entry>();
        var nodesToRemove = new List<Node>();
        var node = leaf;

        while (node != _root && node.Parent != null)
        {
            var parent = node.Parent;
            
            if (node.IsLeaf && node.Entries.Count < _minEntries)
            {
                // 收集孤儿条目
                orphans.AddRange(node.Entries);
                // 从父节点移除
                parent.Children!.Remove(node);
                nodesToRemove.Add(node);
            }
            else if (!node.IsLeaf && node.Children!.Count < _minEntries)
            {
                // 收集所有子树的条目
                CollectEntries(node, orphans);
                // 从父节点移除
                parent.Children!.Remove(node);
                nodesToRemove.Add(node);
            }
            else
            {
                node.UpdateBounds();
            }

            node = parent;
        }

        // 更新所有受影响节点的边界
        node = leaf.Parent;
        while (node != null)
        {
            node.UpdateBounds();
            node = node.Parent;
        }

        // 重新插入孤儿条目
        foreach (var orphan in orphans)
        {
            Insert(orphan.Bounds, orphan.Data);
            _count--; // 避免重复计数
        }
    }

    /// <summary>
    /// 收集节点及其子树的所有条目
    /// </summary>
    private void CollectEntries(Node node, List<Entry> entries)
    {
        if (node.IsLeaf)
        {
            entries.AddRange(node.Entries);
        }
        else
        {
            foreach (var child in node.Children!)
            {
                CollectEntries(child, entries);
            }
        }
    }

    /// <summary>
    /// 递归查询
    /// </summary>
    private void QueryRecursive(Node node, Rectangle bounds, List<Entry> results)
    {
        if (!node.Bounds.Overlaps(bounds))
            return;

        if (node.IsLeaf)
        {
            foreach (var entry in node.Entries)
            {
                if (entry.Bounds.Overlaps(bounds))
                {
                    results.Add(entry);
                }
            }
        }
        else
        {
            foreach (var child in node.Children!)
            {
                QueryRecursive(child, bounds, results);
            }
        }
    }

    /// <summary>
    /// 递归点查询
    /// </summary>
    private void QueryPointRecursive(Node node, int x, int y, List<Entry> results)
    {
        if (!node.Bounds.Contains(x, y))
            return;

        if (node.IsLeaf)
        {
            foreach (var entry in node.Entries)
            {
                if (entry.Bounds.Contains(x, y))
                {
                    results.Add(entry);
                }
            }
        }
        else
        {
            foreach (var child in node.Children!)
            {
                QueryPointRecursive(child, x, y, results);
            }
        }
    }

    /// <summary>
    /// 递归最近邻搜索
    /// </summary>
    private void NearestNeighborsRecursive(Node node, int x, int y, int k, 
        List<(Entry entry, double distance)> results)
    {
        if (node.IsLeaf)
        {
            foreach (var entry in node.Entries)
            {
                double dist = entry.Bounds.DistanceToPoint(x, y);
                results.Add((entry, dist));
            }
        }
        else
        {
            // 按距离排序子节点，优先搜索较近的
            var sortedChildren = node.Children!
                .Select(child => new { child, dist = child.Bounds.DistanceToPoint(x, y) })
                .OrderBy(item => item.dist)
                .ToList();

            foreach (var item in sortedChildren)
            {
                // 如果已有k个结果且当前节点距离大于最远结果，可以剪枝
                if (results.Count >= k)
                {
                    double maxDist = results.Max(r => r.distance);
                    if (item.dist > maxDist)
                        continue;
                }

                NearestNeighborsRecursive(item.child, x, y, k, results);
            }
        }
    }

    /// <summary>
    /// 递归获取所有条目
    /// </summary>
    private void GetAllEntriesRecursive(Node node, List<Entry> results)
    {
        if (node.IsLeaf)
        {
            results.AddRange(node.Entries);
        }
        else
        {
            foreach (var child in node.Children!)
            {
                GetAllEntriesRecursive(child, results);
            }
        }
    }

    #endregion
}

