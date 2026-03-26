namespace Griddy.Spreadsheet.Format;

/// <summary>
/// 格式化器接口，用于格式化不同类型的值
/// </summary>
internal interface IFormatProvider
{
    /// <summary>
    /// 格式化指定的值
    /// </summary>
    /// <param name="value">要格式化的值</param>
    /// <param name="formatCode">格式代码</param>
    /// <returns>格式化后的字符串</returns>
    string Format(object? value, string formatCode);
}

