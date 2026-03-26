using System.Drawing;

namespace Griddy.Spreadsheet.Common;


/// <summary>
/// 数据更新策略
/// </summary>
public enum UpdateStrategy
{
    /// <summary>
    /// 直接替换旧数据
    /// </summary>
    Replace,

    /// <summary>
    /// 合并新旧数据
    /// </summary>
    Merge,

    /// <summary>
    /// 如果存在则跳过，否则插入
    /// </summary>
    SkipIfExists,

    /// <summary>
    /// 自定义处理逻辑
    /// </summary>
    Custom
}

/// <summary>
/// 数据更新结果
/// </summary>
public readonly struct UpdateResult<T>
{
    /// <summary>
    /// 是否成功更新
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// 更新后的数据
    /// </summary>
    public T? Data { get; }

    /// <summary>
    /// 被替换或合并的旧数据（如果有）
    /// </summary>
    public IReadOnlyList<(Rectangle Rect, T Data)> AffectedData { get; }

    /// <summary>
    /// 更新策略
    /// </summary>
    public UpdateStrategy Strategy { get; }

    public UpdateResult(bool success, T? data, IEnumerable<(Rectangle, T)>? affectedData = null,
        UpdateStrategy strategy = UpdateStrategy.Replace)
    {
        Success = success;
        Data = data;
        AffectedData = affectedData?.ToList().AsReadOnly() ?? new List<(Rectangle, T)>().AsReadOnly();
        Strategy = strategy;
    }
}

/// <summary>
/// 数据合并器委托
/// </summary>
public delegate T? DataMerger<T>(Rectangle newRect, T newData, Rectangle oldRect, T oldData);



/// <summary>
/// R-Tree 节点条目
/// </summary>
internal class RTreeEntry<T>
{
    public Rectangle Bounds { get; set; }
    public T? Data { get; set; }
    public RTreeNode<T>? Child { get; set; }

    public bool IsLeafEntry => Child == null;

    public RTreeEntry(Rectangle bounds, T? data = default)
    {
        Bounds = bounds;
        Data = data;
    }

    public RTreeEntry(Rectangle bounds, RTreeNode<T> child)
    {
        Bounds = bounds;
        Child = child;
    }
}

/// <summary>
/// R-Tree 节点
/// </summary>
internal class RTreeNode<T>
{
    public List<RTreeEntry<T>> Entries { get; } = new();
    public bool IsLeaf { get; }
    public RTreeNode<T>? Parent { get; set; }
    public int Level { get; }

    public RTreeNode(bool isLeaf, int level)
    {
        IsLeaf = isLeaf;
        Level = level;
    }

    public bool IsFull(int maxEntries) => Entries.Count >= maxEntries;
    public bool IsUnderflow(int minEntries) => Entries.Count < minEntries;
}

/// <summary>
/// 基于 R-Tree 实现的不重叠矩形树
/// 保证插入的矩形之间不会重叠，支持高效的插入、删除和查询操作
/// </summary>
public class NonOverlappingRectangleTree<T>
{
    private RTreeNode<T> _root;
    private readonly int _maxEntries;
    private readonly int _minEntries;
    private int _count;


    // 配置参数，在构造时确定，使用过程中不可修改
    private readonly UpdateStrategy _defaultUpdateStrategy;
    private readonly DataMerger<T>? _dataMerger;
    private readonly bool _allowSplit;

    /// <summary>
    /// 树中存储的矩形数量
    /// </summary>
    public int Count => _count;

    /// <summary>
    /// 创建一个新的 NonOverlappingRectangleTree
    /// </summary>
    /// <param name="maxEntries">每个节点的最大条目数，默认为 8</param>
    /// <param name="defaultUpdateStrategy">默认更新策略</param>
    /// <param name="dataMerger">数据合并器（当使用 Merge 或 Custom 策略时必需）</param>
    /// <param name="allowSplit">是否允许分割现有矩形以容纳新矩形</param>
    public NonOverlappingRectangleTree(
        int maxEntries = 8,
        UpdateStrategy defaultUpdateStrategy = UpdateStrategy.Replace,
        DataMerger<T>? dataMerger = null,
        bool allowSplit = true)
    {
        if (maxEntries < 2)
            throw new ArgumentException("maxEntries must be at least 2", nameof(maxEntries));

        // 验证策略和合并器的组合
        if ((defaultUpdateStrategy == UpdateStrategy.Merge || defaultUpdateStrategy == UpdateStrategy.Custom)
            && dataMerger == null)
        {
            throw new ArgumentException($"DataMerger must be provided when using {defaultUpdateStrategy} strategy");
        }

        _maxEntries = maxEntries;
        _minEntries = maxEntries / 2;
        _root = new RTreeNode<T>(true, 0);

        // 配置参数在构造时确定
        _defaultUpdateStrategy = defaultUpdateStrategy;
        _dataMerger = dataMerger;
        _allowSplit = allowSplit;
    }

    /// <summary>
    /// 插入一个矩形及其关联数据
    /// 使用构造时配置的默认策略
    /// </summary>
    public bool Insert(Rectangle rect, T data)
    {
        var result = InsertOrUpdate(rect, data);
        return result.Success;
    }

    /// <summary>
    /// 插入或更新矩形数据，使用构造时配置的策略
    /// </summary>
    /// <param name="rect">矩形区域</param>
    /// <param name="data">要插入或更新的数据</param>
    /// <returns>更新结果</returns>
    public UpdateResult<T> InsertOrUpdate(Rectangle rect, T data)
    {
        // 查找所有重叠的条目
        var overlappingEntries = FindOverlappingEntries(_root, rect);
        var affectedData = new List<(Rectangle, T)>();

        // 根据构造时配置的策略处理
        switch (_defaultUpdateStrategy)
        {
            case UpdateStrategy.SkipIfExists:
                if (overlappingEntries.Count > 0)
                {
                    return new UpdateResult<T>(false, data, affectedData, _defaultUpdateStrategy);
                }

                break;

            case UpdateStrategy.Replace:
                // 直接替换：删除所有重叠的旧数据，插入新数据
                ProcessReplace(rect, overlappingEntries, affectedData);
                break;

            case UpdateStrategy.Merge:
                // 合并策略：对每个重叠区域，合并新旧数据
                if (overlappingEntries.Count > 0 && _dataMerger != null)
                {
                    var mergeResult = ProcessMerge(rect, data, overlappingEntries, _dataMerger, affectedData);
                    if (!_allowSplit)
                    {
                        // 如果不允许分割，直接返回合并结果
                        return new UpdateResult<T>(true, mergeResult, affectedData, _defaultUpdateStrategy);
                    }

                    // 使用合并后的数据继续插入
                    data = mergeResult!;
                }

                break;

            case UpdateStrategy.Custom:
                // 自定义策略：使用自定义合并逻辑
                if (overlappingEntries.Count > 0 && _dataMerger != null)
                {
                    var customResult = ProcessCustom(rect, data, overlappingEntries, _dataMerger, affectedData);
                    if (customResult == null)
                    {
                        // 自定义逻辑决定不插入
                        return new UpdateResult<T>(false, default, affectedData, _defaultUpdateStrategy);
                    }

                    data = customResult;
                }

                break;
        }

        // 插入新矩形（如果需要且允许分割）
        if (_allowSplit || overlappingEntries.Count == 0)
        {
            // 对于非 Replace 策略，需要处理剩余的分割区域
            // 注意：Merge 和 Custom 策略已经在 ProcessMerge/ProcessCustom 中处理了删除
            if (_defaultUpdateStrategy != UpdateStrategy.Replace &&
                _defaultUpdateStrategy != UpdateStrategy.Merge &&
                _defaultUpdateStrategy != UpdateStrategy.Custom)
            {
                ProcessRemainingRegions(rect, overlappingEntries, affectedData);
            }
            else if (_defaultUpdateStrategy == UpdateStrategy.Replace)
            {
                // Replace 策略已经处理过了，不需要再处理
            }
            else
            {
                // Merge 和 Custom 策略：需要处理分割后的剩余区域
                // 但条目已经被删除，只需要插入剩余部分
                ProcessMergeRemainingRegions(rect, overlappingEntries);
            }

            var entryToInsert = new RTreeEntry<T>(rect, data);
            InsertEntry(entryToInsert);
            _count++;
        }

        return new UpdateResult<T>(true, data, affectedData, _defaultUpdateStrategy);
    }

    /// <summary>
    /// 处理替换策略：删除所有重叠的旧数据
    /// </summary>
    private void ProcessReplace(Rectangle rect,
        List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> overlappingEntries,
        List<(Rectangle, T)> affectedData)
    {
        // 按节点分组，并从后往前删除以避免索引问题
        var groupedByNode = overlappingEntries
            .GroupBy(e => e.Node)
            .Select(g => new { Node = g.Key, Entries = g.OrderByDescending(e => e.Index).ToList() })
            .ToList();

        foreach (var group in groupedByNode)
        {
            foreach (var (_, index, entry) in group.Entries)
            {
                affectedData.Add((entry.Bounds, entry.Data!));

                var remainingRects = SplitRectangle(entry.Bounds, rect);

                // 删除原条目
                group.Node.Entries.RemoveAt(index);
                _count--;

                // 将分割后的剩余部分重新插入
                foreach (var remainingRect in remainingRects)
                {
                    // 只保留有效的矩形（Width >= 0 且 Height >= 0，且至少有一个维度大于0）
                    if (remainingRect.Width >= 0 && remainingRect.Height >= 0 &&
                        (remainingRect.Width > 0 || remainingRect.Height > 0))
                    {
                        var newEntry = new RTreeEntry<T>(remainingRect, entry.Data!);
                        InsertEntry(newEntry);
                        _count++;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 处理合并策略：合并重叠区域的数据
    /// </summary>
    private T? ProcessMerge(Rectangle rect, T data,
        List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> overlappingEntries,
        DataMerger<T> merger,
        List<(Rectangle, T)> affectedData)
    {
        T? mergedData = data;

        // 按节点分组处理
        var groupedByNode = overlappingEntries
            .GroupBy(e => e.Node)
            .Select(g => new { Node = g.Key, Entries = g.OrderByDescending(e => e.Index).ToList() })
            .ToList();

        foreach (var group in groupedByNode)
        {
            foreach (var (_, index, entry) in group.Entries)
            {
                affectedData.Add((entry.Bounds, entry.Data!));

                // 合并数据
                mergedData = merger(rect, mergedData!, entry.Bounds, entry.Data!);

                // 删除原条目
                group.Node.Entries.RemoveAt(index);
                _count--;
            }
        }

        return mergedData;
    }

    /// <summary>
    /// 处理自定义策略
    /// </summary>
    private T? ProcessCustom(Rectangle rect, T data,
        List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> overlappingEntries,
        DataMerger<T> merger,
        List<(Rectangle, T)> affectedData)
    {
        T? resultData = data;

        var groupedByNode = overlappingEntries
            .GroupBy(e => e.Node)
            .Select(g => new { Node = g.Key, Entries = g.OrderByDescending(e => e.Index).ToList() })
            .ToList();

        foreach (var group in groupedByNode)
        {
            foreach (var (_, index, entry) in group.Entries)
            {
                affectedData.Add((entry.Bounds, entry.Data!));

                // 调用自定义合并逻辑
                resultData = merger(rect, resultData!, entry.Bounds, entry.Data!);

                // 如果合并返回 default，表示取消操作
                if (EqualityComparer<T>.Default.Equals(resultData, default))
                {
                    return default;
                }

                // 删除原条目
                group.Node.Entries.RemoveAt(index);
                _count--;
            }
        }

        return resultData;
    }

    /// <summary>
    /// 处理剩余区域：将原矩形分割后的剩余部分保留
    /// </summary>
    private void ProcessRemainingRegions(Rectangle rect,
        List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> overlappingEntries,
        List<(Rectangle, T)> affectedData)
    {
        var groupedByNode = overlappingEntries
            .GroupBy(e => e.Node)
            .Select(g => new { Node = g.Key, Entries = g.OrderByDescending(e => e.Index).ToList() })
            .ToList();

        foreach (var group in groupedByNode)
        {
            foreach (var (_, index, entry) in group.Entries)
            {
                affectedData.Add((entry.Bounds, entry.Data!));

                var remainingRects = SplitRectangle(entry.Bounds, rect);

                // 删除原条目
                group.Node.Entries.RemoveAt(index);
                _count--;

                // 将分割后的剩余部分重新插入
                foreach (var remainingRect in remainingRects)
                {
                    if (remainingRect.Width * remainingRect.Height > 0)
                    {
                        var newEntry = new RTreeEntry<T>(remainingRect, entry.Data!);
                        InsertEntry(newEntry);
                        _count++;
                    }
                }
            }
        }
    }

    /// <summary>
    /// 处理 Merge/Custom 策略后的剩余区域（条目已被删除，只需插入剩余部分）
    /// </summary>
    private void ProcessMergeRemainingRegions(Rectangle rect,
        List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> overlappingEntries)
    {
        foreach (var (_, _, entry) in overlappingEntries)
        {
            var remainingRects = SplitRectangle(entry.Bounds, rect);

            // 将分割后的剩余部分重新插入
            foreach (var remainingRect in remainingRects)
            {
                if (remainingRect.Width * remainingRect.Height > 0)
                {
                    var newEntry = new RTreeEntry<T>(remainingRect, entry.Data!);
                    InsertEntry(newEntry);
                    _count++;
                }
            }
        }
    }

    /// <summary>
    /// 查找所有与指定矩形重叠的条目
    /// </summary>
    private List<(RTreeNode<T> Node, int Index, RTreeEntry<T> Entry)> FindOverlappingEntries(RTreeNode<T> node,
        Rectangle rect)
    {
        var results = new List<(RTreeNode<T>, int, RTreeEntry<T>)>();
        FindOverlappingEntriesRecursive(node, rect, results);
        return results;
    }

    private void FindOverlappingEntriesRecursive(RTreeNode<T> node, Rectangle rect, List<(RTreeNode<T>, int, RTreeEntry<T>)> results)
    {
        for (int i = 0; i < node.Entries.Count; i++)
        {
            var entry = node.Entries[i];

            if (!entry.Bounds.IntersectsWith(rect))
                continue;

            if (node.IsLeaf)
            {
                if (entry.Bounds.IntersectsWith(rect))
                {
                    results.Add((node, i, entry));
                }
            }
            else
            {
                FindOverlappingEntriesRecursive(entry.Child!, rect, results);
            }
        }
    }

    /// <summary>
    /// 将现有矩形按照新矩形进行分割，返回分割后的剩余区域
    /// </summary>
    private List<Rectangle> SplitRectangle(Rectangle existing, Rectangle cutter)
    {
        var result = new List<Rectangle>();

        // 如果没有实际重叠，返回原矩形
        if (!existing.IntersectsWith(cutter))
        {
            result.Add(existing);
            return result;
        }

        // 计算重叠区域
        int overlapLeft = Math.Max(existing.Left, cutter.Left);
        int overlapTop = Math.Max(existing.Top, cutter.Top);
        int overlapRight = Math.Min(existing.Right, cutter.Right);
        int overlapBottom = Math.Min(existing.Bottom, cutter.Bottom);

        // 左区域 (cutter 的左侧，不包含 cutter 的 X 范围)
        if (existing.Left < overlapLeft)
        {
            // 注意：Rectangle 使用 [Top, Bottom) 半开区间，因此高度应为 overlapBottom - overlapTop
            result.Add(new Rectangle(existing.Left, overlapTop, overlapLeft - existing.Left, overlapBottom - overlapTop));
        }

        // 右区域 (cutter 的右侧，不包含 cutter 的 X 范围)
        if (existing.Right > overlapRight)
        {
            // 同样使用半开区间高度 overlapBottom - overlapTop
            result.Add(new Rectangle(overlapRight, overlapTop, existing.Right - overlapRight, overlapBottom - overlapTop));
        }

        // 上区域 (cutter 的上方，不包含 cutter 的 Y 范围)
        if (existing.Top < overlapTop)
        {
            result.Add(new Rectangle(existing.Left, existing.Top, existing.Width, overlapTop - existing.Top));
        }

        // 下区域 (cutter 的下方，不包含 cutter 的 Y 范围)
        if (existing.Bottom > overlapBottom)
        {
            result.Add(new Rectangle(existing.Left, overlapBottom, existing.Width, existing.Bottom - overlapBottom));
        }

        return result;
    }

    /// <summary>
    /// 检查指定矩形是否与树中任何矩形重叠
    /// </summary>
    public bool HasOverlap(Rectangle rect)
    {
        return HasOverlap(_root, rect);
    }

    private bool HasOverlap(RTreeNode<T> node, Rectangle rect)
    {
        foreach (var entry in node.Entries)
        {
            if (!entry.Bounds.IntersectsWith(rect))
                continue;

            if (node.IsLeaf)
            {
                // 叶子节点：检查实际数据矩形
                if (entry.Bounds.IntersectsWith(rect))
                    return true;
            }
            else
            {
                // 内部节点：递归检查子节点
                if (HasOverlap(entry.Child!, rect))
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 查找与指定矩形重叠的所有条目
    /// </summary>
    public List<(Rectangle Rect, T Data)> Search(Rectangle rect)
    {
        var results = new List<(Rectangle, T)>();
        Search(_root, rect, results);
        return results;
    }

    private void Search(RTreeNode<T> node, Rectangle rect, List<(Rectangle, T)> results)
    {
        foreach (var entry in node.Entries)
        {
            if (!entry.Bounds.IntersectsWith(rect))
                continue;

            if (node.IsLeaf)
            {
                if (entry.Data != null)
                    results.Add((entry.Bounds, entry.Data));
            }
            else
            {
                Search(entry.Child!, rect, results);
            }
        }
    }

    /// <summary>
    /// 查找包含指定点的条目
    /// 由于树中矩形不重叠，最多返回一个结果
    /// </summary>
    /// <returns>包含该点的矩形及其数据，如果没有则返回 null</returns>
    public (Rectangle Rect, T Data)? SearchPoint(int x, int y)
    {
        return SearchPointInternal(_root, x, y);
    }

    private (Rectangle Rect, T Data)? SearchPointInternal(RTreeNode<T> node, int x, int y)
    {
        foreach (var entry in node.Entries)
        {
            // 快速边界检查
            if (x < entry.Bounds.Left || x >= entry.Bounds.Right ||
                y < entry.Bounds.Top || y >= entry.Bounds.Bottom)
                continue;

            if (node.IsLeaf)
            {
                if (entry.Data != null)
                    return (entry.Bounds, entry.Data);
            }
            else
            {
                var result = SearchPointInternal(entry.Child!, x, y);
                if (result.HasValue)
                    return result;
            }
        }

        return null;
    }

    /// <summary>
    /// 删除指定矩形及其关联数据
    /// 只删除与指定矩形重叠的部分
    /// </summary>
    public bool Delete(Rectangle rect)
    {

        // 查找所有与删除矩形重叠的条目
        var overlappingEntries = FindOverlappingLeafEntries(_root, rect);


        if (overlappingEntries.Count == 0)
        {
            return false;
        }

        bool deleted = false;
        var entriesToReinsert = new List<RTreeEntry<T>>();

        // 处理每个重叠的条目
        foreach (var entry in overlappingEntries)
        {
            // 计算减去删除区域后的剩余部分
            var remainingRects = CalculateRemainingRectangles(entry.Bounds, rect);

            // 删除原条目
            if (DeleteEntry(entry.Bounds))
            {
                deleted = true;

                // 插入剩余部分
                foreach (var remainingRect in remainingRects)
                {
                    // 只插入有效的矩形（width >= 0 且 height >= 0，且至少有一个维度 > 0）
                    double width = remainingRect.Right - remainingRect.Left;
                    double height = remainingRect.Bottom - remainingRect.Top;

                    if (width >= 0 && height >= 0 && (width > 0 || height > 0))
                    {
                        entriesToReinsert.Add(new RTreeEntry<T>(remainingRect, entry.Data));
                    }
                }
            }
        }

        // 重新插入剩余部分
        foreach (var entry in entriesToReinsert)
        {
            if (entry.Data != null)
            {
                Insert(entry.Bounds, entry.Data);
            }
        }
        return deleted;
    }

    /// <summary>
    /// 计算矩形减法，返回减去删除区域后的剩余部分
    /// </summary>
    private List<Rectangle> CalculateRemainingRectangles(Rectangle original, Rectangle toDelete)
    {
        var result = new List<Rectangle>();


        // 如果没有重叠，返回原矩形
        if (!original.IntersectsWith(toDelete))
        {
            result.Add(original);
            return result;
        }

        // 如果原矩形完全被删除区域包含，返回空列表
        if (toDelete.Contains(original))
        {
            return result;
        }

        // 计算交集
        int intersectLeft = Math.Max(original.Left, toDelete.Left);
        int intersectTop = Math.Max(original.Top, toDelete.Top);
        int intersectRight = Math.Min(original.Right, toDelete.Right);
        int intersectBottom = Math.Min(original.Bottom, toDelete.Bottom);


        // 左侧剩余部分
        if (original.Left < intersectLeft)
        {
            var leftRect = new Rectangle(original.Left, original.Top, intersectLeft - original.Left, original.Height);
            result.Add(leftRect);
        }

        // 右侧剩余部分
        if (original.Right > intersectRight)
        {
            var rightRect = new Rectangle(intersectRight, original.Top, original.Right - intersectRight, original.Height);
            result.Add(rightRect);
        }

        // 上方剩余部分（X范围为整个original，不包含交集）
        if (original.Top < intersectTop)
        {
            var topRect = new Rectangle(original.Left, original.Top, original.Width, intersectTop - original.Top);
            result.Add(topRect);
        }

        // 下方剩余部分（X范围为整个original，不包含交集）
        if (original.Bottom > intersectBottom)
        {
            var bottomRect = new Rectangle(original.Left, intersectBottom, original.Width, original.Bottom - intersectBottom);
            result.Add(bottomRect);
        }

        return result;
    }

    /// <summary>
    /// 查找与指定矩形重叠的所有叶节点条目
    /// </summary>
    private List<RTreeEntry<T>> FindOverlappingLeafEntries(RTreeNode<T> node, Rectangle rect)
    {
        var results = new List<RTreeEntry<T>>();

        foreach (var entry in node.Entries)
        {
            if (!entry.Bounds.IntersectsWith(rect))
                continue;

            if (node.IsLeaf)
            {
                results.Add(entry);
            }
            else
            {
                results.AddRange(FindOverlappingLeafEntries(entry.Child!, rect));
            }
        }

        return results;
    }

    /// <summary>
    /// 删除指定矩形的条目
    /// </summary>
    private bool DeleteEntry(Rectangle rect)
    {
        // 查找包含指定矩形的条目
        var entryToDelete = FindContainingEntry(_root, rect);

        if (entryToDelete == null)
        {
            return false;
        }


        // 从叶子节点删除条目
        var (leafNode, index) = entryToDelete.Value.path[^1];
        leafNode.Entries.RemoveAt(index);
        _count--;

        // 调整树结构
        AdjustTreeAfterDelete(entryToDelete.Value.path);

        return true;
    }

    /// <summary>
    /// 查找包含指定矩形的条目
    /// </summary>
    private (RTreeEntry<T> entry, List<(RTreeNode<T> Node, int Index)> path)? FindContainingEntry(RTreeNode<T> node, Rectangle rect)
    {
        var path = new List<(RTreeNode<T> Node, int Index)>();
        var result = FindContainingEntryRecursive(node, rect, path);
        return result;
    }

    private (RTreeEntry<T> entry, List<(RTreeNode<T> Node, int Index)> path)? FindContainingEntryRecursive(RTreeNode<T> node, Rectangle rect, List<(RTreeNode<T> Node, int Index)> path)
    {
        for (int i = 0; i < node.Entries.Count; i++)
        {
            var entry = node.Entries[i];

            // 检查当前条目是否包含要删除的矩形
            if (entry.Bounds.Contains(rect))
            {
                var newPath = new List<(RTreeNode<T>, int)>(path);
                newPath.Add((node, i));

                if (node.IsLeaf)
                {
                    return (entry, newPath);
                }
                else
                {
                    var found = FindContainingEntryRecursive(entry.Child!, rect, newPath);
                    if (found != null)
                        return found;
                }
            }

            // 如果当前节点不是叶子节点，继续在子节点中搜索
            if (!node.IsLeaf)
            {
                path.Add((node, i));
                var found = FindContainingEntryRecursive(entry.Child!, rect, path);
                if (found != null)
                    return found;
                path.RemoveAt(path.Count - 1);
            }
        }

        return null;
    }

    private void InsertEntry(RTreeEntry<T> entry)
    {
        var node = ChooseLeaf(_root, entry.Bounds);
        node.Entries.Add(entry);

        if (node.IsFull(_maxEntries))
        {
            SplitNode(node);
        }
        else
        {
            AdjustBoundsUpwards(node);
        }
    }

    private RTreeNode<T> ChooseLeaf(RTreeNode<T> node, Rectangle rect)
    {
        if (node.IsLeaf)
            return node;

        // 选择需要最小面积增加的子节点
        RTreeEntry<T>? bestEntry = null;
        double minAreaIncrease = double.MaxValue;

        foreach (var entry in node.Entries)
        {
            var union = Rectangle.Union(entry.Bounds, rect);
            double areaIncrease = union.Width * union.Height - entry.Bounds.Width * entry.Bounds.Height;

            if (areaIncrease < minAreaIncrease ||
                (areaIncrease == minAreaIncrease && entry.Bounds.Width * entry.Bounds.Height < bestEntry?.Bounds.Width * bestEntry?.Bounds.Height))
            {
                minAreaIncrease = areaIncrease;
                bestEntry = entry;
            }
        }

        return ChooseLeaf(bestEntry!.Child!, rect);
    }

    private void SplitNode(RTreeNode<T> node)
    {
        // 使用线性分裂算法
        var (group1, group2) = LinearSplit(node.Entries);

        node.Entries.Clear();
        node.Entries.AddRange(group1);

        var newNode = new RTreeNode<T>(node.IsLeaf, node.Level)
        {
            Parent = node.Parent
        };
        newNode.Entries.AddRange(group2);

        // 更新子节点的父指针
        if (!newNode.IsLeaf)
        {
            foreach (var entry in newNode.Entries)
            {
                if (entry.Child != null)
                    entry.Child.Parent = newNode;
            }
        }

        if (node == _root)
        {
            // 创建新的根节点
            var newRoot = new RTreeNode<T>(false, node.Level + 1);
            _root.Parent = newRoot;
            newNode.Parent = newRoot;

            newRoot.Entries.Add(new RTreeEntry<T>(CalculateBounds(node), node));
            newRoot.Entries.Add(new RTreeEntry<T>(CalculateBounds(newNode), newNode));

            _root = newRoot;
        }
        else
        {
            // 将新节点添加到父节点
            var parentEntry = new RTreeEntry<T>(CalculateBounds(newNode), newNode);
            node.Parent!.Entries.Add(parentEntry);

            if (node.Parent.IsFull(_maxEntries))
            {
                SplitNode(node.Parent);
            }
            else
            {
                AdjustBoundsUpwards(node.Parent);
            }
        }
    }

    private (List<RTreeEntry<T>>, List<RTreeEntry<T>>) LinearSplit(List<RTreeEntry<T>> entries)
    {
        // 线性选择种子
        var (seed1, seed2) = PickSeeds(entries);

        var group1 = new List<RTreeEntry<T>> { seed1 };
        var group2 = new List<RTreeEntry<T>> { seed2 };

        var remaining = entries.Where(e => e != seed1 && e != seed2).ToList();

        while (remaining.Count > 0)
        {
            // 如果一组太少，将所有剩余条目分配给该组
            int minGroupSize = entries.Count / 2;
            if (group1.Count + remaining.Count <= minGroupSize)
            {
                group1.AddRange(remaining);
                break;
            }

            if (group2.Count + remaining.Count <= minGroupSize)
            {
                group2.AddRange(remaining);
                break;
            }

            // 选择下一个条目分配给需要最小面积增加的组
            var nextEntry = remaining[0];
            var bounds1 = CalculateBounds(group1);
            var bounds2 = CalculateBounds(group2);

            var union1 = Rectangle.Union(bounds1, nextEntry.Bounds);
            var union2 = Rectangle.Union(bounds2, nextEntry.Bounds);

            double increase1 = union1.Width * union1.Height - bounds1.Width * bounds1.Height;
            double increase2 = union2.Width * union2.Height - bounds2.Width * bounds2.Height;

            if (increase1 < increase2)
                group1.Add(nextEntry);
            else if (increase2 < increase1)
                group2.Add(nextEntry);
            else if (bounds1.Width * bounds1.Height < bounds2.Width * bounds2.Height)
                group1.Add(nextEntry);
            else if (bounds2.Width * bounds2.Height < bounds1.Width * bounds1.Height)
                group2.Add(nextEntry);
            else if (group1.Count < group2.Count)
                group1.Add(nextEntry);
            else
                group2.Add(nextEntry);

            remaining.RemoveAt(0);
        }

        return (group1, group2);
    }

    private (RTreeEntry<T>, RTreeEntry<T>) PickSeeds(List<RTreeEntry<T>> entries)
    {
        double maxSeparation = double.MinValue;
        RTreeEntry<T>? seed1 = null, seed2 = null;

        // 在四个维度上寻找分离最大的两个条目
        for (int i = 0; i < entries.Count; i++)
        {
            for (int j = i + 1; j < entries.Count; j++)
            {
                var e1 = entries[i];
                var e2 = entries[j];

                // 计算归一化分离度
                double separation = Math.Abs(e1.Bounds.Left - e2.Bounds.Left) +
                                    Math.Abs(e1.Bounds.Top - e2.Bounds.Top) +
                                    Math.Abs(e1.Bounds.Right - e2.Bounds.Right) +
                                    Math.Abs(e1.Bounds.Bottom - e2.Bounds.Bottom);

                if (separation > maxSeparation)
                {
                    maxSeparation = separation;
                    seed1 = e1;
                    seed2 = e2;
                }
            }
        }

        return (seed1!, seed2!);
    }

    private Rectangle CalculateBounds(List<RTreeEntry<T>> entries)
    {
        if (entries.Count == 0)
            throw new InvalidOperationException("Cannot calculate bounds of empty entry list");

        int minX = entries.Min(e => e.Bounds.Left);
        int minY = entries.Min(e => e.Bounds.Top);
        int maxX = entries.Max(e => e.Bounds.Right);
        int maxY = entries.Max(e => e.Bounds.Bottom);

        return new Rectangle(minX, minY, maxX - minX, maxY - minY);
    }

    private Rectangle CalculateBounds(RTreeNode<T> node)
    {
        return CalculateBounds(node.Entries);
    }

    private void AdjustBoundsUpwards(RTreeNode<T>? node)
    {
        while (node != null)
        {
            if (node.Entries.Count > 0)
            {
                var newBounds = CalculateBounds(node);
                // 更新父节点中的条目边界
                if (node.Parent != null)
                {
                    foreach (var entry in node.Parent.Entries)
                    {
                        if (entry.Child == node)
                        {
                            entry.Bounds = newBounds;
                            break;
                        }
                    }
                }
            }

            node = node.Parent;
        }
    }

    private void AdjustTreeAfterDelete(List<(RTreeNode<T> Node, int Index)> path)
    {
        // 从下往上调整
        for (int i = path.Count - 1; i >= 0; i--)
        {
            var (node, _) = path[i];

            if (node.IsUnderflow(_minEntries) && node != _root)
            {
                // 处理下溢 - 重新插入条目或合并节点
                HandleUnderflow(node);
            }
            else
            {
                // 更新边界
                AdjustBoundsUpwards(node);
            }
        }

        // 如果根节点只有一个子节点，降低树高
        if (!_root.IsLeaf && _root.Entries.Count == 1)
        {
            _root = _root.Entries[0].Child!;
            _root.Parent = null;
        }

        // 如果根节点为空，重置为新的叶子节点
        if (_root.Entries.Count == 0)
        {
            _root = new RTreeNode<T>(true, 0);
        }
    }

    private void HandleUnderflow(RTreeNode<T> node)
    {
        // 简化处理：将节点中的所有条目重新插入
        var entriesToReinsert = new List<RTreeEntry<T>>(node.Entries);
        node.Entries.Clear();

        // 从父节点中移除对该节点的引用
        if (node.Parent != null)
        {
            var parentEntry = node.Parent.Entries.FirstOrDefault(e => e.Child == node);
            if (parentEntry != null)
            {
                node.Parent.Entries.Remove(parentEntry);
            }
        }

        // 重新插入条目
        foreach (var entry in entriesToReinsert)
        {
            if (node.IsLeaf)
            {
                InsertEntry(entry);
            }
            else
            {
                // 对于内部节点，递归处理子节点
                ReinsertSubtree(entry.Child!);
            }
        }
    }

    private void ReinsertSubtree(RTreeNode<T> subtree)
    {
        if (subtree.IsLeaf)
        {
            foreach (var entry in subtree.Entries)
            {
                InsertEntry(entry);
            }
        }
        else
        {
            foreach (var entry in subtree.Entries)
            {
                ReinsertSubtree(entry.Child!);
            }
        }
    }

    /// <summary>
    /// 获取树中所有矩形
    /// </summary>
    public List<(Rectangle Rect, T Data)> GetAll()
    {
        var results = new List<(Rectangle, T)>();
        CollectAll(_root, results);
        return results;
    }

    private void CollectAll(RTreeNode<T> node, List<(Rectangle, T)> results)
    {
        foreach (var entry in node.Entries)
        {
            if (node.IsLeaf)
            {
                if (entry.Data != null)
                    results.Add((entry.Bounds, entry.Data));
            }
            else
            {
                CollectAll(entry.Child!, results);
            }
        }
    }

    /// <summary>
    /// 清空树
    /// </summary>
    public void Clear()
    {
        _root = new RTreeNode<T>(true, 0);
        _count = 0;
    }

    /// <summary>
    /// 获取树的深度
    /// </summary>
    public int GetDepth()
    {
        int depth = 0;
        var node = _root;
        while (node != null && !node.IsLeaf)
        {
            depth++;
            node = node.Entries.Count > 0 ? node.Entries[0].Child : null;
        }

        return depth + 1;
    }
}
