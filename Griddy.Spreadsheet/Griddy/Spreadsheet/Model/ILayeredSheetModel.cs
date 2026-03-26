namespace Griddy.Spreadsheet.Model;


public interface ILayeredSheetModel<T>
{
    /// <summary>
    /// 获取或设置全局默认值
    /// </summary>
    T DefaultValue { get; set; }

    /// <summary>
    /// 获取指定单元格的值（按优先级：单元格设置 > 区域范围设置 > 全局默认值）
    /// </summary>
    /// <param name="row">行索引</param>
    /// <param name="column">列索引</param>
    /// <returns>单元格的值</returns>
    T? GetValue(int row, int column);

    /// <summary>
    /// 设置单个单元格的值
    /// 如果设置后导致某个区域范围的使用率降低到阈值以下，会自动将该区域范围转换为单元格设置
    /// </summary>
    /// <param name="row">行索引</param>
    /// <param name="column">列索引</param>
    /// <param name="value">要设置的值，null 表示删除</param>
    void SetValue(int row, int column, T value);

    void DeleteValue(int row, int column);
    
    /// <summary>
    /// 设置区域范围的值
    /// 如果区域范围内的单元格数量 <= Threshold，则使用单元格设置
    /// 如果区域范围内的单元格数量 > Threshold，则使用区域范围设置，并清空该区域内的单元格设置
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    /// <param name="value">要设置的值，null 表示删除</param>
    void SetValue(int startRow, int startColumn, int endRow, int endColumn, T value);

    void DeleteValue(int startRow, int startColumn, int endRow, int endColumn);
    /// <summary>
    /// 获取指定范围内的所有值
    /// </summary>
    /// <param name="startRow">起始行</param>
    /// <param name="startColumn">起始列</param>
    /// <param name="endRow">结束行</param>
    /// <param name="endColumn">结束列</param>
    /// <returns>范围内的值（单元格位置和值的元组）</returns>
    IEnumerable<(int row, int column, T? value)> GetValues(int startRow, int startColumn, int endRow, int endColumn);
}

