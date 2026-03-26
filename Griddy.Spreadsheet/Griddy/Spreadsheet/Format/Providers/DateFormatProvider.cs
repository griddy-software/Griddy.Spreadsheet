using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 日期格式化器，处理日期格式（如 yyyy-mm-dd, mm/dd/yyyy 等）
/// </summary>
internal class DateFormatProvider : IFormatProvider
{
    public string Format(object? value, string formatCode)
    {
        if (value == null || value is DBNull)
        {
            return string.Empty;
        }

        DateTime dateTime;
        if (value is DateTime dt)
        {
            dateTime = dt;
        }
        else if (value is double d)
        {
            // Excel 日期是从 1900-01-01 开始的天数
            dateTime = DateTime.FromOADate(d);
        }
        else if (TryConvertToDouble(value, out double num))
        {
            dateTime = DateTime.FromOADate(num);
        }
        else
        {
            return value.ToString() ?? string.Empty;
        }

        string pattern = formatCode;
        pattern = RemoveColorAndConditionalFormatting(pattern);

        return FormatDateWithPattern(dateTime, pattern);
    }

    private string FormatDateWithPattern(DateTime dateTime, string pattern)
    {
        var result = new StringBuilder();
        int i = 0;
        while (i < pattern.Length)
        {
            char c = pattern[i];
            if (c == 'y' || c == 'Y')
            {
                int yCount = CountConsecutive(pattern, i, c);
                if (yCount == 4)
                {
                    result.Append(dateTime.Year);
                }
                else if (yCount == 2)
                {
                    result.Append(dateTime.Year % 100);
                }
                else
                {
                    result.Append(dateTime.Year);
                }
                i += yCount;
            }
            else if (c == 'm' || c == 'M')
            {
                int mCount = CountConsecutive(pattern, i, c);
                if (mCount >= 4)
                {
                    result.Append(CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(dateTime.Month));
                }
                else if (mCount == 3)
                {
                    result.Append(CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(dateTime.Month));
                }
                else
                {
                    result.Append(dateTime.Month.ToString($"D{mCount}"));
                }
                i += mCount;
            }
            else if (c == 'd' || c == 'D')
            {
                int dCount = CountConsecutive(pattern, i, c);
                result.Append(dateTime.Day.ToString($"D{dCount}"));
                i += dCount;
            }
            else
            {
                result.Append(c);
                i++;
            }
        }

        return result.ToString();
    }

    private int CountConsecutive(string str, int startIndex, char c)
    {
        int count = 0;
        for (int i = startIndex; i < str.Length && (str[i] == c || char.ToUpperInvariant(str[i]) == char.ToUpperInvariant(c)); i++)
        {
            count++;
        }
        return count;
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

