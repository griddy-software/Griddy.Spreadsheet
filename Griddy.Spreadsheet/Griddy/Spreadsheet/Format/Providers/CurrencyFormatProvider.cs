using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 货币格式化器，处理货币格式（如 $#,##0.00, ¥#,##0.00 等）
/// </summary>
internal class CurrencyFormatProvider : IFormatProvider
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

        // 先提取货币符号（在分割之前，使用原始格式代码）
        string currencySymbol = ExtractCurrencySymbol(formatCode);
        
        string pattern = formatCode;
        pattern = RemoveColorAndConditionalFormatting(pattern);

        // 处理负数格式
        var parts = pattern.Split(';');
        string positivePattern = parts.Length > 0 ? parts[0] : pattern;
        string negativePattern = parts.Length > 1 ? parts[1] : positivePattern;

        string targetPattern;
        bool isNegative = num < 0;
        if (isNegative && !string.IsNullOrEmpty(negativePattern))
        {
            targetPattern = negativePattern;
            num = Math.Abs(num);
        }
        else
        {
            targetPattern = positivePattern;
        }

        // 计算小数位数
        int decimalPlaces = 2;
        if (targetPattern.Contains('.'))
        {
            var patternParts = targetPattern.Split('.');
            if (patternParts.Length > 1)
            {
                decimalPlaces = patternParts[1].Count(c => c == '0' || c == '#');
            }
        }

        // 格式化数字
        string numberPart = num.ToString($"F{decimalPlaces}", CultureInfo.InvariantCulture);
        if (targetPattern.Contains(','))
        {
            numberPart = AddThousandsSeparator(numberPart);
        }

        // 处理负数格式（括号）
        if (isNegative && targetPattern.Contains('('))
        {
            return $"({currencySymbol}{numberPart})";
        }

        // 放置货币符号
        // 检查原始格式代码中货币符号的位置
        string originalPattern = formatCode;
        int symbolIndex = originalPattern.IndexOf(currencySymbol);
        if (symbolIndex >= 0)
        {
            // 找到第一个数字占位符的位置
            int firstDigitIndex = -1;
            for (int i = 0; i < originalPattern.Length; i++)
            {
                if (originalPattern[i] == '0' || originalPattern[i] == '#' || originalPattern[i] == '.')
                {
                    firstDigitIndex = i;
                    break;
                }
            }
            
            if (firstDigitIndex >= 0 && symbolIndex < firstDigitIndex)
            {
                // 货币符号在数字前面
                return $"{currencySymbol}{numberPart}";
            }
            else if (firstDigitIndex >= 0 && symbolIndex > firstDigitIndex)
            {
                // 货币符号在数字后面
                return $"{numberPart}{currencySymbol}";
            }
        }
        
        // 默认放在前面
        return $"{currencySymbol}{numberPart}";
    }

    private string ExtractCurrencySymbol(string pattern)
    {
        // 按优先级检查货币符号（先检查特殊符号）
        if (pattern.Contains("¥"))
        {
            return "¥";
        }
        else if (pattern.Contains("€"))
        {
            return "€";
        }
        else if (pattern.Contains("$"))
        {
            return "$";
        }
        else
        {
            return CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
        }
    }

    private string RemoveColorAndConditionalFormatting(string pattern)
    {
        pattern = Regex.Replace(pattern, @"\[(Red|Blue|Green|Yellow|Cyan|Magenta|Black|White)\]", "", RegexOptions.IgnoreCase);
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

