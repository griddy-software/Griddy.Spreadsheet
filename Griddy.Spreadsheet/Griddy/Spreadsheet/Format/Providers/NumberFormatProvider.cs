using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 数值格式化器，处理数字格式（如 0, 0.00, #,##0 等）
/// </summary>
internal class NumberFormatProvider : IFormatProvider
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

        return FormatNumberWithPattern(num, formatCode);
    }

    private string FormatNumberWithPattern(double value, string pattern)
    {
        // 移除颜色和条件格式标记
        pattern = RemoveColorAndConditionalFormatting(pattern);

        // 处理负数格式
        var parts = pattern.Split(';');
        string positivePattern = parts.Length > 0 ? parts[0] : pattern;
        string negativePattern = parts.Length > 1 ? parts[1] : positivePattern;
        string zeroPattern = parts.Length > 2 ? parts[2] : positivePattern;

        string targetPattern;
        bool isNegative = value < 0;
        if (value > 0 && !string.IsNullOrEmpty(positivePattern))
        {
            targetPattern = positivePattern;
        }
        else if (isNegative && !string.IsNullOrEmpty(negativePattern))
        {
            targetPattern = negativePattern;
            value = Math.Abs(value);
        }
        else if (Math.Abs(value) < double.Epsilon && !string.IsNullOrEmpty(zeroPattern))
        {
            targetPattern = zeroPattern;
        }
        else
        {
            targetPattern = positivePattern;
        }

        // 处理千位分隔符
        bool useThousands = targetPattern.Contains(',');
        targetPattern = targetPattern.Replace(",", "");

        // 计算小数位数
        int decimalPlaces = 0;
        if (targetPattern.Contains('.'))
        {
            var patternParts = targetPattern.Split('.');
            if (patternParts.Length > 1)
            {
                decimalPlaces = patternParts[1].Count(c => c == '0' || c == '#');
            }
        }

        // 格式化数字
        string format = decimalPlaces > 0 ? $"F{decimalPlaces}" : "F0";
        string result = value.ToString(format, CultureInfo.InvariantCulture);

        // 添加千位分隔符
        if (useThousands)
        {
            result = AddThousandsSeparator(result);
        }

        // 处理占位符和填充
        result = ApplyPlaceholders(result, targetPattern, value);

        // 如果原值是负数，需要添加负号
        // 只有在使用了负数格式且负数格式不包含负号或括号时才需要添加
        if (isNegative)
        {
            // 如果使用了负数格式，检查是否已经处理了负号（比如括号格式）
            if (!string.IsNullOrEmpty(negativePattern) && negativePattern != positivePattern)
            {
                // 负数格式已处理，不需要再添加负号
                if (negativePattern.Contains('('))
                {
                    // 括号格式，不需要负号
                    return result;
                }
            }
            // 否则需要添加负号
            result = "-" + result;
        }

        return result;
    }

    private string RemoveColorAndConditionalFormatting(string pattern)
    {
        // 移除颜色标记，如 [Red], [Blue] 等
        pattern = Regex.Replace(pattern, @"\[(Red|Blue|Green|Yellow|Cyan|Magenta|Black|White)\]", "", RegexOptions.IgnoreCase);

        // 移除条件格式标记
        pattern = Regex.Replace(pattern, @"\[.*?\]", "");

        return pattern;
    }

    private string AddThousandsSeparator(string number)
    {
        if (!number.Contains('.'))
        {
            return AddThousandsSeparatorToInteger(number);
        }

        var parts = number.Split('.');
        return $"{AddThousandsSeparatorToInteger(parts[0])}.{parts[1]}";
    }

    private string AddThousandsSeparatorToInteger(string number)
    {
        bool isNegative = number.StartsWith('-');
        if (isNegative)
        {
            number = number.Substring(1);
        }

        var result = new StringBuilder();
        int count = 0;
        for (int i = number.Length - 1; i >= 0; i--)
        {
            if (count > 0 && count % 3 == 0)
            {
                result.Insert(0, ',');
            }
            result.Insert(0, number[i]);
            count++;
        }

        if (isNegative)
        {
            result.Insert(0, '-');
        }

        return result.ToString();
    }

    private string ApplyPlaceholders(string number, string pattern, double value)
    {
        // 处理占位符 # 和 0
        // 这是一个简化的实现
        return number;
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

