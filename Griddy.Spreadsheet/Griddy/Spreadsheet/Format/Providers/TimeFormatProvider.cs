using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 时间格式化器，处理时间格式（如 hh:mm, hh:mm:ss, h:mm AM/PM 等）
/// </summary>
internal class TimeFormatProvider : IFormatProvider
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
        else if (value is TimeSpan ts)
        {
            dateTime = DateTime.Today.Add(ts);
        }
        else if (TryConvertToDouble(value, out double num))
        {
            // Excel 时间是小数部分（0-1 之间）
            if (num < 1.0)
            {
                dateTime = DateTime.Today.AddDays(num);
            }
            else
            {
                dateTime = DateTime.FromOADate(num);
            }
        }
        else
        {
            return value.ToString() ?? string.Empty;
        }

        string pattern = formatCode;
        pattern = RemoveColorAndConditionalFormatting(pattern);

        return FormatTimeWithPattern(dateTime, pattern);
    }

    private string FormatTimeWithPattern(DateTime dateTime, string pattern)
    {
        var result = new StringBuilder();
        int i = 0;
        bool use12Hour = pattern.Contains("AM/PM", StringComparison.OrdinalIgnoreCase) ||
                         pattern.Contains("am/pm", StringComparison.OrdinalIgnoreCase) ||
                         pattern.Contains("A/P", StringComparison.OrdinalIgnoreCase);

        while (i < pattern.Length)
        {
            char c = pattern[i];
            
            // 优先检查是否是 AM/PM 或 A/P
            if ((c == 'A' || c == 'P' || c == 'a' || c == 'p') && 
                i + 1 < pattern.Length)
            {
                string remaining = pattern.Substring(i);
                if (remaining.StartsWith("AM/PM", StringComparison.OrdinalIgnoreCase))
                {
                    string ampm = dateTime.Hour < 12 ? "AM" : "PM";
                    result.Append(ampm);
                    i += 5;
                    continue;
                }
                else if (remaining.StartsWith("A/P", StringComparison.OrdinalIgnoreCase))
                {
                    string ampm = dateTime.Hour < 12 ? "AM" : "PM";
                    result.Append(ampm[0]);
                    i += 3;
                    continue;
                }
            }
            
            // 处理小时（h 或 H）
            if (c == 'h' || c == 'H')
            {
                int hCount = CountConsecutive(pattern, i, c);
                if (hCount > 0)
                {
                    int hour = dateTime.Hour;
                    if (use12Hour)
                    {
                        if (hour == 0) hour = 12;
                        else if (hour > 12) hour -= 12;
                    }
                    // 如果只有一个 h，不补零；多个 h 则补零
                    if (hCount == 1)
                    {
                        result.Append(hour);
                    }
                    else
                    {
                        result.Append(hour.ToString($"D{hCount}"));
                    }
                    i += hCount;
                }
                else
                {
                    result.Append(c);
                    i++;
                }
            }
            // 处理分钟（只处理小写 m，且不在 AM/PM 中）
            else if (c == 'm' && char.IsLower(c))
            {
                // 检查是否在 AM/PM 中
                bool isInAmpm = IsInAmpm(pattern, i);
                
                if (!isInAmpm)
                {
                    int mCount = CountConsecutive(pattern, i, 'm');
                    if (mCount > 0)
                    {
                        // 如果只有一个 m，不补零；多个 m 则补零
                        if (mCount == 1)
                        {
                            result.Append(dateTime.Minute);
                        }
                        else
                        {
                            result.Append(dateTime.Minute.ToString($"D{mCount}"));
                        }
                        i += mCount;
                    }
                    else
                    {
                        result.Append(c);
                        i++;
                    }
                }
                else
                {
                    result.Append(c);
                    i++;
                }
            }
            // 处理秒（s 或 S）
            else if (c == 's' || c == 'S')
            {
                int sCount = CountConsecutive(pattern, i, c);
                if (sCount > 0)
                {
                    // 如果只有一个 s，不补零；多个 s 则补零
                    if (sCount == 1)
                    {
                        result.Append(dateTime.Second);
                    }
                    else
                    {
                        result.Append(dateTime.Second.ToString($"D{sCount}"));
                    }
                    i += sCount;
                }
                else
                {
                    result.Append(c);
                    i++;
                }
            }
            else
            {
                result.Append(c);
                i++;
            }
        }

        return result.ToString();
    }

    private bool IsInAmpm(string pattern, int index)
    {
        // 检查前面是否有 A 或 P
        if (index > 0)
        {
            int checkIndex = index - 1;
            while (checkIndex >= 0 && (pattern[checkIndex] == ' ' || pattern[checkIndex] == '/' || 
                   pattern[checkIndex] == 'A' || pattern[checkIndex] == 'P' || 
                   pattern[checkIndex] == 'a' || pattern[checkIndex] == 'p' || 
                   pattern[checkIndex] == 'M' || pattern[checkIndex] == 'm'))
            {
                if (pattern[checkIndex] == 'A' || pattern[checkIndex] == 'P' || 
                    pattern[checkIndex] == 'a' || pattern[checkIndex] == 'p')
                {
                    return true;
                }
                checkIndex--;
            }
        }
        return false;
    }

    private int CountConsecutive(string str, int startIndex, char c)
    {
        if (startIndex >= str.Length)
            return 0;
            
        int count = 0;
        
        for (int i = startIndex; i < str.Length; i++)
        {
            char currentChar = str[i];
            
            // 对于 h/H，只匹配 h 或 H
            if (c == 'h' || c == 'H')
            {
                if (currentChar == 'h' || currentChar == 'H')
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
            // 对于 s/S，只匹配 s 或 S
            else if (c == 's' || c == 'S')
            {
                if (currentChar == 's' || currentChar == 'S')
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
            // 对于 m，只匹配小写 m（大写 M 是月份）
            else if (c == 'm')
            {
                if (currentChar == 'm' && char.IsLower(currentChar))
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
            // 其他字符精确匹配
            else
            {
                if (currentChar == c)
                {
                    count++;
                }
                else
                {
                    break;
                }
            }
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
