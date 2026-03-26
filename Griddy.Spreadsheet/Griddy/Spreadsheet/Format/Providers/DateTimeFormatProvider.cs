using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 日期时间格式化器，处理日期时间格式（如 yyyy-mm-dd hh:mm:ss 等）
/// </summary>
internal class DateTimeFormatProvider : IFormatProvider
{
    private readonly DateFormatProvider _dateProvider;
    private readonly TimeFormatProvider _timeProvider;

    public DateTimeFormatProvider()
    {
        _dateProvider = new DateFormatProvider();
        _timeProvider = new TimeFormatProvider();
    }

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

        // 分离日期和时间部分
        bool hasDate = pattern.Contains('y') || pattern.Contains('d') || pattern.Contains('m');
        bool hasTime = pattern.Contains('h') || pattern.Contains('H') || pattern.Contains('s');

        if (hasDate && hasTime)
        {
            // 尝试分离日期和时间格式
            var parts = SplitDateTimePattern(pattern);
            string datePart = parts.datePattern;
            string timePart = parts.timePattern;
            string separator = parts.separator;

            string dateStr = !string.IsNullOrEmpty(datePart) ? _dateProvider.Format(dateTime, datePart) : "";
            string timeStr = !string.IsNullOrEmpty(timePart) ? _timeProvider.Format(dateTime, timePart) : "";

            if (!string.IsNullOrEmpty(dateStr) && !string.IsNullOrEmpty(timeStr))
            {
                return $"{dateStr}{separator}{timeStr}";
            }
            else if (!string.IsNullOrEmpty(dateStr))
            {
                return dateStr;
            }
            else if (!string.IsNullOrEmpty(timeStr))
            {
                return timeStr;
            }
        }
        else if (hasDate)
        {
            return _dateProvider.Format(dateTime, pattern);
        }
        else if (hasTime)
        {
            return _timeProvider.Format(dateTime, pattern);
        }

        return dateTime.ToString(CultureInfo.CurrentCulture);
    }

    private (string datePattern, string timePattern, string separator) SplitDateTimePattern(string pattern)
    {
        // 简单的分离逻辑：查找日期和时间之间的分隔符
        int dateEnd = -1;
        int timeStart = -1;

        // 查找最后一个日期字符的位置
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = char.ToLowerInvariant(pattern[i]);
            if (c == 'y' || c == 'm' || c == 'd')
            {
                dateEnd = i;
            }
            else if ((c == 'h' || c == 's') && dateEnd >= 0)
            {
                timeStart = i;
                break;
            }
        }

        if (dateEnd >= 0 && timeStart > dateEnd)
        {
            string datePattern = pattern.Substring(0, dateEnd + 1);
            string separator = pattern.Substring(dateEnd + 1, timeStart - dateEnd - 1);
            string timePattern = pattern.Substring(timeStart);

            return (datePattern, timePattern, separator);
        }

        return (pattern, "", " ");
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

