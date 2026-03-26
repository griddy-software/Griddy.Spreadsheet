using Griddy.Spreadsheet.Format.Providers;

namespace Griddy.Spreadsheet.Format;

/// <summary>
/// 格式化器工厂，根据格式类型创建相应的格式化器
/// </summary>
internal static class FormatProviderFactory
{
    private static readonly Dictionary<FormatType, IFormatProvider> _providers = new()
    {
        { FormatType.General, new GeneralFormatProvider() },
        { FormatType.Number, new NumberFormatProvider() },
        { FormatType.Currency, new CurrencyFormatProvider() },
        { FormatType.Percentage, new PercentageFormatProvider() },
        { FormatType.Date, new DateFormatProvider() },
        { FormatType.Time, new TimeFormatProvider() },
        { FormatType.DateTime, new DateTimeFormatProvider() },
        { FormatType.Text, new TextFormatProvider() },
        { FormatType.Scientific, new ScientificFormatProvider() },
        { FormatType.Fraction, new FractionFormatProvider() }
    };

    /// <summary>
    /// 根据格式类型获取格式化器
    /// </summary>
    public static IFormatProvider GetProvider(FormatType formatType)
    {
        return _providers.TryGetValue(formatType, out var provider)
            ? provider
            : _providers[FormatType.General];
    }

    /// <summary>
    /// 根据格式代码确定格式类型
    /// </summary>
    public static FormatType DetermineFormatType(string formatCode)
    {
        if (string.IsNullOrWhiteSpace(formatCode) || formatCode.Equals("General", StringComparison.OrdinalIgnoreCase))
        {
            return FormatType.General;
        }

        // 跳过颜色和条件格式标记，找到实际格式代码的起始位置
        int startIndex = 0;
        for (int i = 0; i < formatCode.Length; i++)
        {
            char c = formatCode[i];
            // 跳过颜色标记 [Red], [Blue] 等
            if (c == '[')
            {
                int endBracket = formatCode.IndexOf(']', i);
                if (endBracket > i)
                {
                    i = endBracket;
                    startIndex = i + 1;
                    continue;
                }
            }
            // 跳过条件格式标记 _ 和引号内的文本
            if (c == '_' || c == '"')
            {
                startIndex = i + 1;
                continue;
            }
            // 找到第一个有意义的字符
            if (char.IsLetterOrDigit(c) || c == '$' || c == '¥' || c == '€' || c == '@' || c == '%' || c == '/' || c == 'e' || c == 'E')
            {
                startIndex = i;
                break;
            }
        }

        if (startIndex >= formatCode.Length)
        {
            return FormatType.Number;
        }

        // 检查首字符或前几个字符，快速判断常见格式
        char firstChar = formatCode[startIndex];
        char firstCharLower = char.ToLowerInvariant(firstChar);

        // 货币格式：通常以 $, ¥, € 开头
        if (firstChar == '$' || firstChar == '¥' || firstChar == '€')
        {
            return FormatType.Currency;
        }

        // 文本格式：通常以 @ 开头
        if (firstChar == '@')
        {
            return FormatType.Text;
        }

        // 日期时间格式：通常以 y, d, m, h, s 开头
        if (firstCharLower == 'y' || firstCharLower == 'd' || firstCharLower == 'm' || firstCharLower == 'h' || firstCharLower == 's')
        {
            // 需要进一步判断是日期、时间还是日期时间
            string remaining = formatCode.Substring(startIndex).ToLowerInvariant();
            bool hasY = remaining.Contains('y');
            bool hasD = remaining.Contains('d');
            bool hasM = remaining.Contains('m');
            bool hasH = remaining.Contains('h');
            bool hasS = remaining.Contains('s');

            bool hasDate = hasY || hasD || (hasM && !hasH && !hasS);
            bool hasTime = hasH || hasS || (hasM && (hasH || hasS));

            if (hasDate && hasTime)
            {
                return FormatType.DateTime;
            }

            if (hasDate)
            {
                return FormatType.Date;
            }

            if (hasTime)
            {
                return FormatType.Time;
            }
        }

        // 百分比、科学计数法、分数：可能不在开头，需要检查整个字符串
        string lowerFormatCode = formatCode.ToLowerInvariant();

        // 检查百分比
        if (lowerFormatCode.Contains('%'))
        {
            return FormatType.Percentage;
        }

        // 检查货币（可能包含 "currency" 字符串）
        if (lowerFormatCode.Contains("currency", StringComparison.OrdinalIgnoreCase))
        {
            return FormatType.Currency;
        }

        // 检查科学计数法
        if (lowerFormatCode.Contains('e'))
        {
            return FormatType.Scientific;
        }

        // 检查分数
        if (lowerFormatCode.Contains('/'))
        {
            return FormatType.Fraction;
        }

        // 检查文本（@ 可能不在开头）
        if (lowerFormatCode.Contains('@'))
        {
            return FormatType.Text;
        }

        // 默认为数字格式
        return FormatType.Number;
    }

    internal enum FormatType
    {
        General,
        Number,
        Currency,
        Percentage,
        Date,
        Time,
        DateTime,
        Text,
        Scientific,
        Fraction
    }
}

