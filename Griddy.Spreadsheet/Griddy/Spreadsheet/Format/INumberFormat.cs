namespace Griddy.Spreadsheet.Format;

/// <summary>
/// 表示数字格式的接口，类似于 Excel 的 NumberFormat
/// </summary>
public interface INumberFormat
{
    /// <summary>
    /// 获取格式代码字符串（例如："General", "0.00", "#,##0", "yyyy-mm-dd" 等）
    /// </summary>
    string FormatCode { get; }

    /// <summary>
    /// 格式化指定的值
    /// </summary>
    /// <param name="value">要格式化的值</param>
    /// <returns>格式化后的字符串</returns>
    string Format(object? value);
}

