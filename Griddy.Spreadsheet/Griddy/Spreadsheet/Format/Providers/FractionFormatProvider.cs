using System.Globalization;

namespace Griddy.Spreadsheet.Format.Providers;

/// <summary>
/// 分数格式化器，处理分数格式（如 # ?/? 等）
/// </summary>
internal class FractionFormatProvider : IFormatProvider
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

        // 简化的分数格式化
        int wholePart = (int)num;
        double fractionalPart = num - wholePart;

        if (Math.Abs(fractionalPart) < double.Epsilon)
        {
            return wholePart.ToString();
        }

        // 转换为分数（简化版本）
        const int maxDenominator = 100;
        int numerator = (int)Math.Round(fractionalPart * maxDenominator);
        int denominator = maxDenominator;

        // 简化分数
        int gcd = GCD(numerator, denominator);
        numerator /= gcd;
        denominator /= gcd;

        if (wholePart != 0)
        {
            return $"{wholePart} {numerator}/{denominator}";
        }

        return $"{numerator}/{denominator}";
    }

    private int GCD(int a, int b)
    {
        while (b != 0)
        {
            int temp = b;
            b = a % b;
            a = temp;
        }
        return a;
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

