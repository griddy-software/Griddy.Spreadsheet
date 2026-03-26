using System.Globalization;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 通用格式化器，处理通用格式（General）
/// </summary>
internal class GeneralFormatProvider : IFormatProvider
{
    public string Format(object? value, string formatCode)
    {
        if (value == null || value is DBNull)
        {
            return string.Empty;
        }

        return value switch
        {
            double d => FormatGeneralNumber(d),
            float f => FormatGeneralNumber(f),
            decimal m => FormatGeneralNumber((double)m),
            int i => i.ToString(CultureInfo.InvariantCulture),
            long l => l.ToString(CultureInfo.InvariantCulture),
            DateTime dt => dt.ToString(CultureInfo.CurrentCulture),
            _ => value.ToString() ?? string.Empty
        };
    }

    private string FormatGeneralNumber(double value)
    {
        // 如果是整数，不显示小数点
        if (Math.Abs(value % 1) < double.Epsilon)
        {
            return ((long)value).ToString(CultureInfo.InvariantCulture);
        }

        // 使用 G 格式，自动选择最合适的表示方式
        return value.ToString("G", CultureInfo.InvariantCulture);
    }
}

