using System.Globalization;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 科学计数法格式化器，处理科学计数法格式（如 0.00E+00 等）
/// </summary>
internal class ScientificFormatProvider : IFormatProvider
{
    public string Format(object? value, string formatCode)
    {
        if (value == null || value is DBNull)
        {
            return string.Empty;
        }

        if (!TryConvertToDouble(value, out double num))
        {
            return value.ToString() ?? string.Empty;
        }

        // 使用科学计数法格式化
        return num.ToString("E", CultureInfo.InvariantCulture);
    }

    private bool TryConvertToDouble(object value, out double result)
    {
        result = 0;
        switch (value)
        {
            case double d:
                result = d;
                return true;
            case float f:
                result = f;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            case string s when double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double d):
                result = d;
                return true;
            default:
                return false;
        }
    }
}

