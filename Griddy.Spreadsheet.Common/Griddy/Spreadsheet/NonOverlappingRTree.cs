using System.Drawing;
using Rectangle = System.Drawing.Rectangle;
namespace Griddy.Spreadsheet.Common;

/// <summary>
/// 非重叠RTree实现，用于管理spreadsheet样式
/// 特性：
/// 1. Bounds用整形，且不能重叠
/// 2. 删除时，只删除和参数Bounds重叠的部分
/// 3. 插入时，和参数Bounds重叠的Bounds要删除，没有重叠的保留
/// 4. 为了查询高效，尽量保持平衡（基于R*-tree算法）
/// </summary>
/// <typeparam name="TData">与矩形关联的数据类型</typeparam>
public class NonOverlappingRTree<TData>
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
    /// 条目：包含矩形和关联数据
    /// </summary>
    public readonly struct Entry
    {
        public System.Drawing.Rectangle Bounds { get; }
        public TData Data { get; }

        public Entry(System.Drawing.Rectangle bounds, TData data)
        {
            Bounds = bounds;
            Data = data;
        }

        public override string ToString()
        {
            return $"Rect[({Bounds.MinX()}, {Bounds.MinY()}), ({Bounds.MaxX()}, {Bounds.MaxY()})] -> {Data}";
        }
    }

    /// <summary>
    /// RTree节点
    /// </summary>
    private class Node
    {
        public System.Drawing.Rectangle Bounds { get; set; }
        public List<Entry> Entries { get; }
        public List<Node>? Children { get; }
        public Node? Parent { get; set; }
        public bool IsLeaf => Children == null;

        public Node(bool isLeaf)
        {
            Bounds = RectangleExtensions.FromInclusiveBounds(0, 0, 0, 0);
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
                    Bounds = RectangleExtensions.FromInclusiveBounds(0, 0, 0, 0);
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
                    Bounds = RectangleExtensions.FromInclusiveBounds(0, 0, 0, 0);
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
    /// 从包含边界创建 Rect（MinX, MinY, MaxX, MaxY 都是包含的）
    /// </summary>
    public static System.Drawing.Rectangle CreateRectangle(int minX, int minY, int maxX, int maxY)
    {
        return RectangleExtensions.FromInclusiveBounds(minX, minY, maxX, maxY);
    }

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="minEntries">节点最小条目数（默认2）</param>
    /// <param name="maxEntries">节点最大条目数（默认8）</param>
    public NonOverlappingRTree(int minEntries = DefaultMinEntries, int maxEntries = DefaultMaxEntries)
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
    /// 插入时，和参数Bounds重叠的Bounds要删除，没有重叠的保留
    /// </summary>
    public void Insert(System.Drawing.Rectangle bounds, TData data)
    {
        var entry = new Entry(bounds, data);

        // 查找所有重叠的条目
        var overlappingEntries = Query(bounds);

        if (overlappingEntries.Count == 0)
        {
            // 没有重叠，直接插入
            if (_root == null)
            {
                _root = new Node(true);
                _root.Entries.Add(entry);
                _root.UpdateBounds();
                _count = 1;
                return;
            }

            var leaf = ChooseLeaf(_root, bounds);
            leaf.Entries.Add(entry);
            leaf.UpdateBounds();

            Node? newNode = null;
            if (leaf.Entries.Count > _maxEntries)
            {
                newNode = SplitNode(leaf);
            }

            AdjustTree(leaf, newNode);
            _count++;
        }
        else
        {
            // 先收集所有要处理的条目（避免在迭代时修改集合）
            var entriesToProcess = overlappingEntries.ToList();
            var entriesToReinsert = new List<Entry>();
            
            // 处理每个重叠的条目：删除重叠部分，保留不重叠部分
            foreach (var overlappingEntry in entriesToProcess)
            {
                var entryBounds = overlappingEntry.Bounds;
                
                // 如果新条目完全包含旧条目，直接删除旧条目
                if (bounds.Contains(entryBounds))
                {
                    DeleteEntry(entryBounds, overlappingEntry.Data);
                }
                // 如果旧条目完全包含新条目，需要分割旧条目
                else if (entryBounds.Contains(bounds))
                {
                    // 删除原条目
                    if (DeleteEntry(entryBounds, overlappingEntry.Data))
                    {
                        // 创建不重叠的部分（最多4个矩形）
                        var nonOverlappingParts = SplitRectangle(entryBounds, bounds, overlappingEntry.Data);
                        entriesToReinsert.AddRange(nonOverlappingParts);
                    }
                }
                // 部分重叠，需要分割
                else
                {
                    // 删除原条目
                    if (DeleteEntry(entryBounds, overlappingEntry.Data))
                    {
                        // 创建不重叠的部分
                        var nonOverlappingParts = SplitRectangle(entryBounds, bounds, overlappingEntry.Data);
                        entriesToReinsert.AddRange(nonOverlappingParts);
                    }
                }
            }

            // 插入新区间
            if (_root == null)
            {
                _root = new Node(true);
                _root.Entries.Add(entry);
                _root.UpdateBounds();
                _count = 1;
            }
            else
            {
                var leaf = ChooseLeaf(_root, bounds);
                leaf.Entries.Add(entry);
                leaf.UpdateBounds();

                Node? newNode = null;
                if (leaf.Entries.Count > _maxEntries)
                {
                    newNode = SplitNode(leaf);
                }

                AdjustTree(leaf, newNode);
                _count++;
            }

            // 统一插入分割后的部分
            foreach (var part in entriesToReinsert)
            {
                Insert(part.Bounds, part.Data);
                _count--; // 避免重复计数
            }
        }
    }

    /// <summary>
    /// 删除一个矩形
    /// 删除时，只删除和参数Bounds重叠的部分
    /// </summary>
    /// <param name="bounds">要删除的矩形范围</param>
    /// <returns>是否成功删除</returns>
    public bool Delete(System.Drawing.Rectangle bounds)
    {
        if (_root == null)
            return false;

        bool deleted = false;
        var entriesToReinsert = new List<Entry>();

        // 持续查找并删除重叠的条目，直到没有更多重叠
        while (true)
        {
            // 每次重新查询，因为删除操作可能改变树结构
            var overlappingEntries = Query(bounds).ToList();
            if (overlappingEntries.Count == 0)
                break;

            bool foundAny = false;
            // 处理每个重叠的条目
            foreach (var entry in overlappingEntries)
            {
                var entryBounds = entry.Bounds;
                var intersection = entryBounds.Intersection(bounds);

                if (intersection == null)
                    continue;

                // 如果删除范围完全包含条目，直接删除
                if (bounds.Contains(entryBounds))
                {
                    if (DeleteEntry(entryBounds, entry.Data))
                    {
                        deleted = true;
                        foundAny = true;
                    }
                }
                // 如果条目完全包含删除范围，需要分割条目
                else if (entryBounds.Contains(bounds))
                {
                    // 删除原条目
                    if (DeleteEntry(entryBounds, entry.Data))
                    {
                        // 创建不重叠的部分（最多4个矩形）
                        var nonOverlappingParts = SplitRectangle(entryBounds, bounds, entry.Data);
                        entriesToReinsert.AddRange(nonOverlappingParts);
                        deleted = true;
                        foundAny = true;
                    }
                }
                // 部分重叠，需要分割
                else
                {
                    // 删除原条目
                    if (DeleteEntry(entryBounds, entry.Data))
                    {
                        // 创建不重叠的部分
                        var nonOverlappingParts = SplitRectangle(entryBounds, bounds, entry.Data);
                        entriesToReinsert.AddRange(nonOverlappingParts);
                        deleted = true;
                        foundAny = true;
                    }
                }
            }

            // 如果没有找到任何条目可以删除，退出循环（避免无限循环）
            if (!foundAny)
                break;
        }

        // 统一插入分割后的部分
        foreach (var part in entriesToReinsert)
        {
            Insert(part.Bounds, part.Data);
            _count--; // 避免重复计数
        }

        return deleted;
    }

    /// <summary>
    /// 分割矩形，返回不重叠的部分
    /// </summary>
    private List<Entry> SplitRectangle(System.Drawing.Rectangle oldRect, System.Drawing.Rectangle deleteRect, TData data)
    {
        var result = new List<Entry>();

        // 情况1: 删除范围完全包含旧矩形 - 不保留任何部分
        if (deleteRect.Contains(oldRect))
        {
            return result;
        }

        // 情况2: 旧矩形完全包含删除范围 - 分割为最多4个矩形
        if (oldRect.Contains(deleteRect))
        {
            // 上部分
            if (oldRect.MinY() < deleteRect.MinY())
            {
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), oldRect.MinY(), oldRect.MaxX(), deleteRect.MinY() - 1),
                    data));
            }
            // 下部分
            if (oldRect.MaxY() > deleteRect.MaxY())
            {
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), deleteRect.MaxY() + 1, oldRect.MaxX(), oldRect.MaxY()),
                    data));
            }
            // 左部分（排除上下部分）
            if (oldRect.MinX() < deleteRect.MinX())
            {
                int topY = Math.Max(oldRect.MinY(), deleteRect.MinY());
                int bottomY = Math.Min(oldRect.MaxY(), deleteRect.MaxY());
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), topY, deleteRect.MinX() - 1, bottomY),
                    data));
            }
            // 右部分（排除上下部分）
            if (oldRect.MaxX() > deleteRect.MaxX())
            {
                int topY = Math.Max(oldRect.MinY(), deleteRect.MinY());
                int bottomY = Math.Min(oldRect.MaxY(), deleteRect.MaxY());
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(deleteRect.MaxX() + 1, topY, oldRect.MaxX(), bottomY),
                    data));
            }
            return result;
        }

        // 情况3: 部分重叠
        // 计算重叠区域
        int overlapMinX = Math.Max(oldRect.MinX(), deleteRect.MinX());
        int overlapMaxX = Math.Min(oldRect.MaxX(), deleteRect.MaxX());
        int overlapMinY = Math.Max(oldRect.MinY(), deleteRect.MinY());
        int overlapMaxY = Math.Min(oldRect.MaxY(), deleteRect.MaxY());

        // 上部分
        if (oldRect.MinY() < overlapMinY)
        {
            result.Add(new Entry(
                RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), oldRect.MinY(), oldRect.MaxX(), overlapMinY - 1),
                data));
        }
        // 下部分
        if (oldRect.MaxY() > overlapMaxY)
        {
            result.Add(new Entry(
                RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), overlapMaxY + 1, oldRect.MaxX(), oldRect.MaxY()),
                data));
        }
        // 左部分（排除重叠的行范围）
        if (oldRect.MinX() < overlapMinX)
        {
            int topY = Math.Max(oldRect.MinY(), overlapMinY);
            int bottomY = Math.Min(oldRect.MaxY(), overlapMaxY);
            if (topY <= bottomY)
            {
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(oldRect.MinX(), topY, overlapMinX - 1, bottomY),
                    data));
            }
        }
        // 右部分（排除重叠的行范围）
        if (oldRect.MaxX() > overlapMaxX)
        {
            int topY = Math.Max(oldRect.MinY(), overlapMinY);
            int bottomY = Math.Min(oldRect.MaxY(), overlapMaxY);
            if (topY <= bottomY)
            {
                result.Add(new Entry(
                    RectangleExtensions.FromInclusiveBounds(overlapMaxX + 1, topY, oldRect.MaxX(), bottomY),
                    data));
            }
        }

        return result;
    }

    /// <summary>
    /// 删除指定的条目
    /// </summary>
    private bool DeleteEntry(System.Drawing.Rectangle bounds, TData data)
    {
        if (_root == null)
            return false;

        var result = DeleteEntryRecursive(_root, bounds, data);
        if (result.removed)
        {
            _count--;
            CondenseTree(result.leaf!);

            // 如果根节点只有一个子节点，降低树的高度
            if (_root != null && _root.Children != null && _root.Children.Count == 1)
            {
                _root = _root.Children[0];
                _root.Parent = null;
            }
            // 如果根节点是空的（叶子节点且没有条目，或非叶子节点且没有子节点），设置为 null
            else if (_root != null && 
                     ((_root.IsLeaf && _root.Entries.Count == 0) || 
                      (!_root.IsLeaf && _root.Children != null && _root.Children.Count == 0)))
            {
                _root = null;
            }
        }

        return result.removed;
    }

    /// <summary>
    /// 递归删除条目
    /// </summary>
    private (bool removed, Node? leaf) DeleteEntryRecursive(Node node, System.Drawing.Rectangle bounds, TData data)
    {
        if (node.IsLeaf)
        {
            // 从叶子节点删除（使用自定义比较）
            for (int i = node.Entries.Count - 1; i >= 0; i--)
            {
                var e = node.Entries[i];
                if (e.Bounds.Equals(bounds) && EqualityComparer<TData>.Default.Equals(e.Data, data))
                {
                    node.Entries.RemoveAt(i);
                    return (true, node);
                }
            }
            return (false, null);
        }

        // 在非叶子节点中，检查哪些子节点可能包含该条目
        // 我们需要检查所有可能包含该条目的子节点
        foreach (var child in node.Children!)
        {
            // 检查子节点的边界是否包含或重叠目标边界
            // 注意：Contains 会返回 true 如果子节点边界完全包含或等于目标边界
            // Overlaps 会返回 true 如果两个边界有任何重叠
            if (child.Bounds.Contains(bounds) || child.Bounds.Overlaps(bounds))
            {
                var result = DeleteEntryRecursive(child, bounds, data);
                if (result.removed)
                    return result;
            }
        }

        return (false, null);
    }

    /// <summary>
    /// 通过bounds和data查找包含指定条目的叶子节点
    /// </summary>
    private Node? FindLeafByBoundsAndData(Node node, System.Drawing.Rectangle bounds, TData data)
    {
        if (node.IsLeaf)
        {
            // 检查叶子节点中是否有匹配的条目
            foreach (var entry in node.Entries)
            {
                if (entry.Bounds.Equals(bounds) && EqualityComparer<TData>.Default.Equals(entry.Data, data))
                {
                    return node;
                }
            }
            return null;
        }

        // 在非叶子节点中，检查哪些子节点可能包含该条目
        // 我们需要检查所有可能包含该条目的子节点，而不仅仅是重叠的
        foreach (var child in node.Children!)
        {
            // 检查子节点的边界是否包含或重叠目标边界
            if (child.Bounds.Contains(bounds) || child.Bounds.Overlaps(bounds))
            {
                var result = FindLeafByBoundsAndData(child, bounds, data);
                if (result != null)
                    return result;
            }
        }

        return null;
    }

    /// <summary>
    /// 查找与给定矩形重叠的所有条目
    /// </summary>
    public List<Entry> Query(System.Drawing.Rectangle bounds)
    {
        var results = new List<Entry>();
        if (_root != null)
        {
            QueryRecursive(_root, bounds, results);
        }
        return results;
    }

    /// <summary>
    /// 查找包含给定点的所有条目（由于不重叠，最多返回一个）
    /// </summary>
    public Entry? QueryPoint(int x, int y)
    {
        var results = new List<Entry>();
        if (_root != null)
        {
            QueryPointRecursive(_root, x, y, results);
        }
        return results.Count > 0 ? results[0] : null;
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
    private Node ChooseNode(Node node, System.Drawing.Rectangle bounds, bool targetIsLeaf)
    {
        while (!node.IsLeaf)
        {
            if (node.Children == null || node.Children.Count == 0)
                break;

            if (targetIsLeaf && node.Children[0].IsLeaf)
                break;
            if (!targetIsLeaf && !node.Children[0].IsLeaf && node.Children[0].Children != null && node.Children[0].Children.Count > 0 && node.Children[0].Children[0].IsLeaf)
                break;

            Node? bestChild = null;
            long minEnlargement = long.MaxValue;
            long minArea = long.MaxValue;

            foreach (var child in node.Children)
            {
                long enlargement = child.Bounds.Enlargement(bounds);
                long area = child.Bounds.Area();

                if (enlargement < minEnlargement ||
                    (enlargement == minEnlargement && area < minArea))
                {
                    minEnlargement = enlargement;
                    minArea = area;
                    bestChild = child;
                }
            }

            if (bestChild == null)
                break;

            node = bestChild;
        }

        return node;
    }

    /// <summary>
    /// 为重新插入选择目标节点（用于R*-tree的重新插入策略）
    /// </summary>
    private Node ChooseNodeForReinsert(Node node, System.Drawing.Rectangle bounds, bool insertingLeaf)
    {
        while (!node.IsLeaf)
        {
            if (node.Children == null || node.Children.Count == 0)
                break;

            bool shouldStop = insertingLeaf
                ? (node.Children[0].IsLeaf)
                : (!node.Children[0].IsLeaf && (node.Children[0].Children == null || node.Children[0].Children.Count == 0 || node.Children[0].Children[0].IsLeaf));

            if (shouldStop)
                break;

            Node? bestChild = null;
            long minEnlargement = long.MaxValue;
            long minArea = long.MaxValue;

            foreach (var child in node.Children)
            {
                long enlargement = child.Bounds.Enlargement(bounds);
                long area = child.Bounds.Area();

                if (enlargement < minEnlargement ||
                    (enlargement == minEnlargement && area < minArea))
                {
                    minEnlargement = enlargement;
                    minArea = area;
                    bestChild = child;
                }
            }

            if (bestChild == null)
                break;

            node = bestChild;
        }

        return node;
    }

    /// <summary>
    /// 选择插入路径（选择需要最小扩展的叶子节点）
    /// </summary>
    private Node ChooseLeaf(Node node, System.Drawing.Rectangle bounds)
    {
        return ChooseNode(node, bounds, true);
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
                var centerX = node.Bounds.MinX() + (int)(node.Bounds.Width / 2);
                var centerY = node.Bounds.MinY() + (int)(node.Bounds.Height / 2);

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

                // 重新插入
                foreach (var child in toReinsert)
                {
                    child.Parent = null;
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
        System.Drawing.Rectangle bounds;
        if (isLeaf)
            bounds = ((Entry)item).Bounds;
        else
            bounds = ((Node)item).Bounds;

        return axis == 0 ? (bounds.MinX() + bounds.MaxX()) / 2.0 : (bounds.MinY() + bounds.MaxY()) / 2.0;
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
        long minOverlap = long.MaxValue;
        long minArea = long.MaxValue;

        for (int i = _minEntries; i <= items.Count - _minEntries; i++)
        {
            System.Drawing.Rectangle bounds1, bounds2;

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
            long overlap = intersection?.Area() ?? 0;
            long area = bounds1.Area() + bounds2.Area();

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
            }
            else if (!node.IsLeaf && node.Children!.Count < _minEntries)
            {
                // 收集所有子树的条目
                CollectEntries(node, orphans);
                // 从父节点移除
                parent.Children!.Remove(node);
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
    private void QueryRecursive(Node node, System.Drawing.Rectangle bounds, List<Entry> results)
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
                    return; // 由于不重叠，最多只有一个
                }
            }
        }
        else
        {
            foreach (var child in node.Children!)
            {
                QueryPointRecursive(child, x, y, results);
                if (results.Count > 0)
                    return; // 由于不重叠，最多只有一个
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

/// <summary>
/// System.Drawing.Rect 扩展方法，用于提供原 Rect 结构的功能
/// </summary>
public static class RectangleExtensions
{
    /// <summary>
    /// 从 (MinX, MinY, MaxX, MaxY) 创建 System.Drawing.Rect
    /// </summary>
    public static System.Drawing.Rectangle FromInclusiveBounds(int minX, int minY, int maxX, int maxY)
    {
        if (minX > maxX || minY > maxY)
            throw new ArgumentException("Min coordinates must be less than or equal to max coordinates");
        return new System.Drawing.Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    /// <summary>
    /// 获取最小X坐标（包含）
    /// </summary>
    public static int MinX(this System.Drawing.Rectangle rect) => rect.X;

    /// <summary>
    /// 获取最小Y坐标（包含）
    /// </summary>
    public static int MinY(this System.Drawing.Rectangle rect) => rect.Y;

    /// <summary>
    /// 获取最大X坐标（包含）
    /// </summary>
    public static int MaxX(this System.Drawing.Rectangle rect) => rect.X + rect.Width - 1;

    /// <summary>
    /// 获取最大Y坐标（包含）
    /// </summary>
    public static int MaxY(this System.Drawing.Rectangle rect) => rect.Y + rect.Height - 1;

    /// <summary>
    /// 矩形的面积
    /// </summary>
    public static long Area(this System.Drawing.Rectangle rect) => (long)rect.Width * rect.Height;

    /// <summary>
    /// 判断两个矩形是否重叠
    /// </summary>
    public static bool Overlaps(this System.Drawing.Rectangle rect, System.Drawing.Rectangle other)
    {
        return rect.MinX() <= other.MaxX() && rect.MaxX() >= other.MinX() &&
               rect.MinY() <= other.MaxY() && rect.MaxY() >= other.MinY();
    }

    /// <summary>
    /// 判断当前矩形是否完全包含另一个矩形
    /// </summary>
    public static bool Contains(this System.Drawing.Rectangle rect, System.Drawing.Rectangle other)
    {
        return rect.MinX() <= other.MinX() && rect.MaxX() >= other.MaxX() &&
               rect.MinY() <= other.MinY() && rect.MaxY() >= other.MaxY();
    }

    /// <summary>
    /// 判断点是否在矩形内（包含边界）
    /// </summary>
    public static bool Contains(this System.Drawing.Rectangle rect, int x, int y)
    {
        return x >= rect.MinX() && x <= rect.MaxX() && y >= rect.MinY() && y <= rect.MaxY();
    }

    /// <summary>
    /// 计算两个矩形的并集
    /// </summary>
    public static System.Drawing.Rectangle Union(this System.Drawing.Rectangle rect, System.Drawing.Rectangle other)
    {
        int minX = Math.Min(rect.MinX(), other.MinX());
        int minY = Math.Min(rect.MinY(), other.MinY());
        int maxX = Math.Max(rect.MaxX(), other.MaxX());
        int maxY = Math.Max(rect.MaxY(), other.MaxY());
        return FromInclusiveBounds(minX, minY, maxX, maxY);
    }

    /// <summary>
    /// 计算两个矩形的交集
    /// </summary>
    public static System.Drawing.Rectangle? Intersection(this System.Drawing.Rectangle rect, System.Drawing.Rectangle other)
    {
        int minX = Math.Max(rect.MinX(), other.MinX());
        int minY = Math.Max(rect.MinY(), other.MinY());
        int maxX = Math.Min(rect.MaxX(), other.MaxX());
        int maxY = Math.Min(rect.MaxY(), other.MaxY());

        if (minX > maxX || minY > maxY)
            return null;

        return FromInclusiveBounds(minX, minY, maxX, maxY);
    }

    /// <summary>
    /// 计算扩展当前矩形以包含另一个矩形所需的面积增量
    /// </summary>
    public static long Enlargement(this System.Drawing.Rectangle rect, System.Drawing.Rectangle other)
    {
        return rect.Union(other).Area() - rect.Area();
    }

    /// <summary>
    /// 计算到点的最小距离（如果点在矩形内则返回0）
    /// </summary>
    public static double DistanceToPoint(this System.Drawing.Rectangle rect, int x, int y)
    {
        long dx = Math.Max(0, Math.Max(rect.MinX() - x, x - rect.MaxX()));
        long dy = Math.Max(0, Math.Max(rect.MinY() - y, y - rect.MaxY()));
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

