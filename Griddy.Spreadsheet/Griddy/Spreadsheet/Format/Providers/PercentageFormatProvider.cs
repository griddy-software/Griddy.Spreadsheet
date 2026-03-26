using System.Globalization;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 百分比格式化器，处理百分比格式（如 0%, 0.00% 等）
/// </summary>
internal class PercentageFormatProvider : IFormatProvider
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

        // 百分比值通常是 0-1 之间的小数，需要乘以 100
        // 但如果值已经大于 1，可能已经是百分比形式
        if (num <= 1.0 && num >= -1.0)
        {
            num *= 100;
        }

        string pattern = formatCode;
        pattern = RemoveColorAndConditionalFormatting(pattern);

        // 移除 % 符号来计算小数位数
        string numberPattern = pattern.Replace("%", "");

        // 计算小数位数
        int decimalPlaces = 0;
        if (numberPattern.Contains('.'))
        {
            var parts = numberPattern.Split('.');
            if (parts.Length > 1)
            {
                decimalPlaces = parts[1].Count(c => c == '0' || c == '#');
            }
        }

        string result = num.ToString($"F{decimalPlaces}", CultureInfo.InvariantCulture);
        return $"{result}%";
    }

    private string RemoveColorAndConditionalFormatting(string pattern)
    {
        pattern = Regex.Replace(pattern, @"\[(Red|Blue|Green|Yellow|Cyan|Magenta|Black|White)\]", "", RegexOptions.IgnoreCase);
        pattern = Regex.Replace(pattern, @"\[.*?\]", "");
        return pattern;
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

