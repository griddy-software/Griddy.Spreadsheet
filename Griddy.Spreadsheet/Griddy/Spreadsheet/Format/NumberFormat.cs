namespace Griddy.Spreadsheet.Format;

/// <summary>
/// 表示数字格式，类似于 Excel 的 NumberFormat
/// </summary>
public class NumberFormat : INumberFormat
{
    private readonly NumberFormatter _formatter;

    /// <summary>
    /// 初始化 NumberFormat 实例
    /// </summary>
    /// <param name="formatCode">格式代码（例如："General", "0.00", "#,##0" 等）</param>
    public NumberFormat(string formatCode)
    {
        FormatCode = formatCode ?? throw new ArgumentNullException(nameof(formatCode));
        _formatter = new NumberFormatter(formatCode);
    }

    /// <summary>
    /// 获取格式代码字符串
    /// </summary>
    public string FormatCode { get; }

    /// <summary>
    /// 格式化指定的值
    /// </summary>
    /// <param name="value">要格式化的值</param>
    /// <returns>格式化后的字符串</returns>
    public string Format(object? value)
    {
        return _formatter.Format(value);
    }

    /// <summary>
    /// 返回格式代码字符串
    /// </summary>
    public override string ToString()
    {
        return FormatCode;
    }

    /// <summary>
    /// 判断两个 NumberFormat 是否相等
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is NumberFormat other)
        {
            return FormatCode == other.FormatCode;
        }
        return false;
    }

    /// <summary>
    /// 获取哈希码
    /// </summary>
    public override int GetHashCode()
    {
        return FormatCode.GetHashCode();
    }
}

