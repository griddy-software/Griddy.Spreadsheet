using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Griddy.Spreadsheet.Model;

/// <summary>
/// 3层数据管理模型实现
/// 1. 第一层：全局变量（默认值）
/// 2. 第二层：区域范围设置（当单元格数量 > Threshold 时使用）
/// 3. 第三层：单元格设置（单个单元格的设置）
/// </summary>
/// <typeparam name="T">值类型</typeparam>
public class LayeredSheetModel<T> : ILayeredSheetModel<T>, IDisposable where T : IEquatable<T>
{
    private readonly ISheetModel<T> _cellModel;
    private readonly ISheetRangeModel<T> _rangeModel;
    private T _defaultValue;
    private readonly int _rangeThreshold;
    
    // 用于跟踪每个区域范围的使用率（有多少单元格被单独设置了）
    // Key: (startRow, startColumn, endRow, endColumn), Value: 被单独设置的单元格数量
    private readonly ConcurrentDictionary<(int startRow, int startColumn, int endRow, int endColumn), int> _rangeUsageCounts = new();
    
    // 后台任务用于监控区域范围使用率
    private readonly CancellationTokenSource _cancellationTokenSource = new();
    private readonly Task _monitoringTask;
    private readonly object _lockObject = new object();

    /// <summary>
    /// 初始化3层数据管理模型
    /// </summary>
    /// <param name="worksheet">工作表</param>
    /// <param name="rangeThreshold">区域范围阈值，当区域范围内的单元格数量 > Threshold 时才使用区域范围设置</param>
    public LayeredSheetModel(IWorksheet worksheet, int rangeThreshold = 100)
    {
        if (rangeThreshold < 1)
            throw new ArgumentException("Range threshold must be at least 1", nameof(rangeThreshold));

        _cellModel = new DefaultSheetModel<T>(worksheet);
        _rangeModel = new DefaultSheetRangeModel<T>();
        _rangeThreshold = rangeThreshold;
        
        // 启动后台监控任务
        _monitoringTask = Task.Run(() => MonitorRangeUsageAsync(_cancellationTokenSource.Token));
    }

    /// <summary>
    /// 获取或设置全局默认值
    /// </summary>
    public T DefaultValue
    {
        get => _defaultValue;
        set => _defaultValue = value;
    }

    /// <summary>
    /// 获取区域范围阈值
    /// </summary>
    public int RangeThreshold => _rangeThreshold;

    /// <summary>
    /// 获取指定单元格的值（按优先级：单元格设置 > 区域范围设置 > 全局默认值）
    /// </summary>
    public T? GetValue(int row, int column)
    {
        // 第一优先级：单元格设置
        var cellValue = _cellModel.GetValue(row, column);
        if (cellValue != null)
            return cellValue;

        // 第二优先级：区域范围设置
        var rangeValue = _rangeModel.GetValue(row, column);
        if (rangeValue != null)
            return rangeValue;

        // 第三优先级：全局默认值
        return _defaultValue;
    }

    /// <summary>
    /// 设置单个单元格的值
    /// </summary>
    public void SetValue(int row, int column, T value)
    {
        lock (_lockObject)
        {
            // 检查该单元格是否已经被单独设置
            var existingCellValue = _cellModel.GetValue(row, column);
            var wasCellSet = existingCellValue != null;
            
            // 检查该单元格是否属于某个区域范围
            var containingRange = FindContainingRange(row, column);
            if (containingRange.HasValue)
            {
                var (startRow, startColumn, endRow, endColumn) = containingRange.Value;
                var key = (startRow, startColumn, endRow, endColumn);
                var rangeValue = _rangeModel.GetValue(startRow, startColumn);
                
                if (rangeValue != null)
                {
                    // 如果单元格之前没有被单独设置，现在要设置了，增加使用计数
                    if (!wasCellSet && value != null)
                    {
                        _rangeUsageCounts.AddOrUpdate(key, 1, (k, v) => v + 1);
                    }
                    // 如果单元格之前被单独设置，现在要删除，减少使用计数
                    else if (wasCellSet && value == null)
                    {
                        _rangeUsageCounts.AddOrUpdate(key, 0, (k, v) => Math.Max(0, v - 1));
                    }
                    
                    // 检查使用率是否降低到阈值以下
                    var cellCount = GetCellCount(startRow, startColumn, endRow, endColumn);
                    var usageCount = _rangeUsageCounts.GetValueOrDefault(key, 0);
                    var remainingCount = cellCount - usageCount;
                    
                    if (remainingCount <= _rangeThreshold)
                    {
                        // 将区域范围转换为单元格设置
                        ConvertRangeToCells(startRow, startColumn, endRow, endColumn, rangeValue);
                    }
                }
            }

            // 设置单元格值
            _cellModel.SetValue(row, column, value);
        }
    }

    public void DeleteValue(int row, int column)
    {
        
    }

    /// <summary>
    /// 设置区域范围的值
    /// </summary>
    public void SetValue(int startRow, int startColumn, int endRow, int endColumn, T? value)
    {
        lock (_lockObject)
        {
            var cellCount = GetCellCount(startRow, startColumn, endRow, endColumn);
            var key = (startRow, startColumn, endRow, endColumn);

            if (value == null)
            {
                // 删除区域范围设置
                _rangeModel.SetValue(startRow, startColumn, endRow, endColumn, default(T?));
                _rangeUsageCounts.TryRemove(key, out _);
            }
            else if (cellCount <= _rangeThreshold)
            {
                // 单元格数量 <= Threshold，使用单元格设置
                // 清空该区域内的单元格设置（如果有的话）
                ClearCellValuesInRange(startRow, startColumn, endRow, endColumn);
                
                // 设置所有单元格的值
                for (int row = startRow; row <= endRow; row++)
                {
                    for (int col = startColumn; col <= endColumn; col++)
                    {
                        _cellModel.SetValue(row, col, value);
                    }
                }
                
                // 移除该区域范围的使用计数（如果存在）
                _rangeUsageCounts.TryRemove(key, out _);
            }
            else
            {
                // 单元格数量 > Threshold，使用区域范围设置
                // 计算该区域内已经被单独设置的单元格数量
                int existingCellCount = 0;
                for (int row = startRow; row <= endRow; row++)
                {
                    for (int col = startColumn; col <= endColumn; col++)
                    {
                        if (_cellModel.GetValue(row, col) != null)
                        {
                            existingCellCount++;
                        }
                    }
                }
                
                // 清空该区域内的单元格设置
                ClearCellValuesInRange(startRow, startColumn, endRow, endColumn);
                
                // 设置区域范围值
                _rangeModel.SetValue(startRow, startColumn, endRow, endColumn, value);
                
                // 初始化该区域范围的使用计数（设置为之前被单独设置的单元格数量）
                _rangeUsageCounts.AddOrUpdate(key, existingCellCount, (k, v) => existingCellCount);
            }
        }
    }
    
    public void DeleteValue(int startRow, int startColumn, int endRow, int endColumn)
    {
        
    }
    /// <summary>
    /// 获取指定范围内的所有值
    /// </summary>
    public IEnumerable<(int row, int column, T? value)> GetValues(int startRow, int startColumn, int endRow, int endColumn)
    {
        for (int row = startRow; row <= endRow; row++)
        {
            for (int col = startColumn; col <= endColumn; col++)
            {
                var value = GetValue(row, col);
                yield return (row, col, value);
            }
        }
    }

    /// <summary>
    /// 计算区域范围内的单元格数量
    /// </summary>
    private long GetCellCount(int startRow, int startColumn, int endRow, int endColumn)
    {
        return (long)(endRow - startRow + 1) * (endColumn - startColumn + 1);
    }

    /// <summary>
    /// 清空指定区域内的单元格设置
    /// </summary>
    private void ClearCellValuesInRange(int startRow, int startColumn, int endRow, int endColumn)
    {
        for (int row = startRow; row <= endRow; row++)
        {
            for (int col = startColumn; col <= endColumn; col++)
            {
                _cellModel.SetValue(row, col, default(T?));
            }
        }
    }

    /// <summary>
    /// 查找包含指定单元格的区域范围
    /// </summary>
    private (int startRow, int startColumn, int endRow, int endColumn)? FindContainingRange(int row, int column)
    {
        var rectangle = _rangeModel.QueryPoint(row, column);
        if (rectangle.HasValue)
        {
            return (rectangle.Value.startRow, rectangle.Value.startColumn, rectangle.Value.endRow, rectangle.Value.endColumn);
        }
        return null;
    }

    /// <summary>
    /// 将区域范围转换为单元格设置
    /// </summary>
    private void ConvertRangeToCells(int startRow, int startColumn, int endRow, int endColumn, T rangeValue)
    {
        // 删除区域范围设置
        _rangeModel.SetValue(startRow, startColumn, endRow, endColumn, default(T?));
        _rangeUsageCounts.TryRemove((startRow, startColumn, endRow, endColumn), out _);

        // 为区域内的所有单元格设置值（除了已经被单独设置的单元格）
        for (int row = startRow; row <= endRow; row++)
        {
            for (int col = startColumn; col <= endColumn; col++)
            {
                // 如果单元格还没有被单独设置，则设置它
                if (_cellModel.GetValue(row, col) == null)
                {
                    _cellModel.SetValue(row, col, rangeValue);
                }
            }
        }
    }

    /// <summary>
    /// 后台监控任务：定期检查区域范围的使用率
    /// </summary>
    private async Task MonitorRangeUsageAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken); // 每5秒检查一次
                
                lock (_lockObject)
                {
                    CheckAndConvertRanges();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                // 忽略异常，继续监控
            }
        }
    }

    /// <summary>
    /// 检查并转换使用率过低的区域范围
    /// </summary>
    private void CheckAndConvertRanges()
    {
        // 遍历使用计数字典中的所有区域范围
        var keysToCheck = _rangeUsageCounts.Keys.ToList();
        
        foreach (var key in keysToCheck)
        {
            var (startRow, startColumn, endRow, endColumn) = key;
            
            // 验证该区域范围是否仍然存在
            var rectangle = _rangeModel.QueryPoint(startRow, startColumn);
            if (!rectangle.HasValue || 
                rectangle.Value.startRow != startRow || 
                rectangle.Value.startColumn != startColumn ||
                rectangle.Value.endRow != endRow || 
                rectangle.Value.endColumn != endColumn)
            {
                // 区域范围已不存在或已改变，移除使用计数
                _rangeUsageCounts.TryRemove(key, out _);
                continue;
            }
            
            var cellCount = GetCellCount(startRow, startColumn, endRow, endColumn);
            var usageCount = _rangeUsageCounts.GetValueOrDefault(key, 0);
            var remainingCount = cellCount - usageCount;
            
            if (remainingCount <= _rangeThreshold)
            {
                // 获取区域范围的值
                var rangeValue = rectangle.Value.value;
                if (rangeValue != null)
                {
                    ConvertRangeToCells(startRow, startColumn, endRow, endColumn, rangeValue);
                }
            }
        }
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        _cancellationTokenSource.Cancel();
        try
        {
            _monitoringTask.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException)
        {
            // 忽略取消异常
        }
        _cancellationTokenSource.Dispose();
    }
}

