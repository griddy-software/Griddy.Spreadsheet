using System.Drawing;
using System.Collections.Generic;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet;

public class FiveLayeredSheetModel<T> : ILayeredSheetModel<T>, IDisposable
{
    internal IWorksheet Worksheet { get; }

    //second layer  style
    private SortedDictionary<int, T> RowStyles;

    //third layer style
    private SortedDictionary<int, T> ColumnStyles;

    //fourth layer style
    private NonOverlappingRTree<T> RectangleStyles;

    //fifth layer style
    private Dictionary<(int, int), T> CellStyles;

    private T _defaultValue;

    //first layer style
    public T DefaultValue
    {
        get { return _defaultValue; }
        set
        {
            if (EqualityComparer<T>.Default.Equals(value, _defaultValue))
            {
                return;
            }

            _defaultValue = value;
            CellStyles.Clear();
            RectangleStyles.Clear();
            RowStyles.Clear();
            ColumnStyles.Clear();
        }
    }

    public int RangeThreshold { get; }

    public FiveLayeredSheetModel(IWorksheet worksheet, int rangeThreshold = 100)
    {
        if (rangeThreshold < 1)
            throw new ArgumentException("Range threshold must be at least 1", nameof(rangeThreshold));

        Worksheet = worksheet;
        RangeThreshold = rangeThreshold;
        RowStyles = new SortedDictionary<int, T>();
        ColumnStyles = new SortedDictionary<int, T>();
        RectangleStyles = new NonOverlappingRTree<T>();
        CellStyles = new Dictionary<(int, int), T>();
    }

    public T? GetValue(int row, int column)
    {
        // 优先级：Cell > Rect > Column > Row > Default
        // 第五层：单个单元格
        if (CellStyles.TryGetValue((row, column), out var cellValue))
        {
            return cellValue;
        }

        // 第四层：矩形区域
        var rectangleEntry = RectangleStyles.QueryPoint(column, row);
        if (rectangleEntry.HasValue)
        {
            return rectangleEntry.Value.Data;
        }

        // 第三层：列样式
        if (ColumnStyles.TryGetValue(column, out var columnValue))
        {
            return columnValue;
        }

        // 第二层：行样式
        if (RowStyles.TryGetValue(row, out var rowValue))
        {
            return rowValue;
        }

        // 第一层：默认值
        return DefaultValue;
    }

    public void SetValue(int row, int column, T? value)
    {
        if (row < 0 || column < 0 || row >= Worksheet.MaxRowCount || column >= Worksheet.MaxColumnCount)
        {
            throw new ArgumentException("Row or column index out of range");
        }

        var key = (row, column);

        if (value == null)
        {
            // 删除单元格值
            CellStyles.Remove(key);
        }
        else
        {
            // 设置单元格值
            CellStyles[key] = value;
        }
    }

    public void SetValue(int startRow, int startColumn, int endRow, int endColumn, T? value)
    {
        if (startRow < 0 || startColumn < 0 || endRow >= Worksheet.MaxRowCount || endColumn >= Worksheet.MaxColumnCount)
        {
            throw new ArgumentException("Row or column index out of range");
        }

        if (startRow > endRow || startColumn > endColumn)
        {
            throw new ArgumentException("Start coordinates must be less than or equal to end coordinates");
        }

        // 确保范围在有效范围内
        if (endRow >= Worksheet.MaxRowCount)
            endRow = Worksheet.MaxRowCount - 1;
        if (endColumn >= Worksheet.MaxColumnCount)
            endColumn = Worksheet.MaxColumnCount - 1;

        // 检查是否是整行（列范围覆盖整个工作表）- 可以是单行或多行
        bool isFullRow = startColumn == 0 && endColumn == Worksheet.MaxColumnCount - 1;
        // 检查是否是整列（行范围覆盖整个工作表）- 可以是单列或多列
        bool isFullColumn = startRow == 0 && endRow == Worksheet.MaxRowCount - 1;

        if (value == null)
        {
            // 删除区域值
            if (isFullRow)
            {
                // 删除多行样式（为每一行删除）
                for (int r = startRow; r <= endRow; r++)
                {
                    RowStyles.Remove(r);
                }
            }
            else if (isFullColumn)
            {
                // 删除多列样式（为每一列删除）
                for (int c = startColumn; c <= endColumn; c++)
                {
                    ColumnStyles.Remove(c);
                }
            }
            else
            {
                // 删除矩形区域样式
                var rect = NonOverlappingRTree<T>.CreateRectangle(startColumn, startRow, endColumn, endRow);
                RectangleStyles.Delete(rect);
            }

            // 删除范围内的所有单元格值（智能选择遍历策略）
            RemoveCellStylesInRange(startRow, startColumn, endRow, endColumn);
        }
        else
        {
            // 设置值
            if (isFullRow)
            {
                // 使用行样式（第二层）- 支持多行
                // 先删除这些行的矩形样式和单元格样式
                for (int r = startRow; r <= endRow; r++)
                {
                    var rect = NonOverlappingRTree<T>.CreateRectangle(0, r, Worksheet.MaxColumnCount - 1, r);
                    RectangleStyles.Delete(rect);
                    // 删除整行的单元格样式（使用优化方法）
                    RemoveCellStylesInRange(r, 0, r, Worksheet.MaxColumnCount - 1);

                    RowStyles[r] = value;
                }
            }
            else if (isFullColumn)
            {
                // 使用列样式（第三层）- 支持多列
                // 先删除这些列的矩形样式和单元格样式
                for (int c = startColumn; c <= endColumn; c++)
                {
                    var rect = NonOverlappingRTree<T>.CreateRectangle(c, 0, c, Worksheet.MaxRowCount - 1);
                    RectangleStyles.Delete(rect);
                    // 删除整列的单元格样式（使用优化方法）
                    RemoveCellStylesInRange(0, c, Worksheet.MaxRowCount - 1, c);

                    ColumnStyles[c] = value;
                }
            }
            else
            {
                // 使用矩形区域或单元格样式
                int cellCount = (endRow - startRow + 1) * (endColumn - startColumn + 1);

                // 如果区域范围内的单元格数量 <= Threshold，使用单元格设置
                if (cellCount <= RangeThreshold)
                {
                    // 先删除该区域内的矩形样式
                    var rect = NonOverlappingRTree<T>.CreateRectangle(startColumn, startRow, endColumn, endRow);
                    RectangleStyles.Delete(rect);

                    // 设置每个单元格的值
                    for (int r = startRow; r <= endRow; r++)
                    {
                        for (int c = startColumn; c <= endColumn; c++)
                        {
                            CellStyles[(r, c)] = value;
                        }
                    }
                }
                else
                {
                    // 如果区域范围内的单元格数量 > Threshold，使用矩形区域设置（第四层）
                    // 先删除该区域内的所有单元格设置（使用优化方法）
                    RemoveCellStylesInRange(startRow, startColumn, endRow, endColumn);

                    // 设置矩形区域样式
                    var rect = NonOverlappingRTree<T>.CreateRectangle(startColumn, startRow, endColumn, endRow);
                    RectangleStyles.Insert(rect, value);
                }
            }
        }
    }

    public IEnumerable<(int row, int column, T? value)> GetValues(int startRow, int startColumn, int endRow,
        int endColumn)
    {
        if (startRow < 0 || startColumn < 0 || endRow >= Worksheet.MaxRowCount || endColumn >= Worksheet.MaxColumnCount)
        {
            throw new ArgumentException("Row or column index out of range");
        }

        if (startRow > endRow || startColumn > endColumn)
        {
            throw new ArgumentException("Start coordinates must be less than or equal to end coordinates");
        }

        // 确保范围在有效范围内
        if (endRow >= Worksheet.MaxRowCount)
            endRow = Worksheet.MaxRowCount - 1;
        if (endColumn >= Worksheet.MaxColumnCount)
            endColumn = Worksheet.MaxColumnCount - 1;

        for (int r = startRow; r <= endRow; r++)
        {
            for (int c = startColumn; c <= endColumn; c++)
            {
                var value = GetValue(r, c);
                yield return (r, c, value);
            }
        }
    }

    /// <summary>
    /// 智能删除范围内的单元格样式
    /// 如果 CellStyles 里的数据少，遍历 CellStyles；如果区域内单元格数量少，则遍历区域
    /// </summary>
    private void RemoveCellStylesInRange(int startRow, int startColumn, int endRow, int endColumn)
    {
        int rangeCellCount = (endRow - startRow + 1) * (endColumn - startColumn + 1);
        int cellStylesCount = CellStyles.Count;

        // 如果 CellStyles 里的数据少，遍历 CellStyles
        if (cellStylesCount < rangeCellCount)
        {
            // 遍历 CellStyles，删除在范围内的项
            // 使用 ToList() 避免在迭代时修改集合
            var keysToRemove = new List<(int, int)>();
            foreach (var kvp in CellStyles)
            {
                var (row, col) = kvp.Key;
                if (row >= startRow && row <= endRow &&
                    col >= startColumn && col <= endColumn)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            // 批量删除
            foreach (var key in keysToRemove)
            {
                CellStyles.Remove(key);
            }
        }
        else
        {
            // 如果区域内单元格数量少，遍历区域
            for (int r = startRow; r <= endRow; r++)
            {
                for (int c = startColumn; c <= endColumn; c++)
                {
                    CellStyles.Remove((r, c));
                }
            }
        }
    }

    public void Dispose()
    {
        // 清理资源
        RowStyles?.Clear();
        ColumnStyles?.Clear();
        RectangleStyles?.Clear();
        CellStyles?.Clear();
    }

    public void DeleteValue(int row, int column)
    {
        SetValue(row, column, value: default);
    }

    public void DeleteValue(int startRow, int startColumn, int endRow, int endColumn)
    {
        SetValue(startRow, startColumn, endRow, endColumn, value: default);
    }

    /// <summary>
    /// 查询指定矩形区域内所有“矩形样式层(第四层)”的切片（只返回与区域有重叠的条目，不包含行/列/单元格层）。
    /// 适用于需要快速知道有哪些区域样式影响该范围的场景（比如渲染/缓存）。
    /// </summary>
    public IReadOnlyList<(System.Drawing.Rectangle bounds, T value)> QueryRectangleLayer(int startRow, int startColumn, int endRow, int endColumn)
    {
        if (startRow < 0 || startColumn < 0 || endRow >= Worksheet.MaxRowCount || endColumn >= Worksheet.MaxColumnCount)
        {
            throw new ArgumentException("Row or column index out of range");
        }

        if (startRow > endRow || startColumn > endColumn)
        {
            throw new ArgumentException("Start coordinates must be less than or equal to end coordinates");
        }

        var rect = NonOverlappingRTree<T>.CreateRectangle(startColumn, startRow, endColumn, endRow);
        var entries = RectangleStyles.Query(rect);
        return entries.Select(e => (e.Bounds, e.Data)).ToList();
    }
}