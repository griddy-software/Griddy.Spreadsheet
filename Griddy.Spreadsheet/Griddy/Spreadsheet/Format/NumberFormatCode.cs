namespace Griddy.Spreadsheet.Format;

/// <summary>
/// 预定义的 Excel 数字格式代码常量
/// </summary>
public static class NumberFormatCode
{
    // 通用格式
    public const string General = "General";

    // 数字格式
    public const string Number = "0";
    public const string NumberWithDecimals = "0.00";
    public const string NumberWithThousands = "#,##0";
    public const string NumberWithThousandsAndDecimals = "#,##0.00";

    // 货币格式
    public const string Currency = "$#,##0.00";
    public const string CurrencyNegative = "$#,##0.00_);($#,##0.00)";
    public const string CurrencyRed = "$#,##0.00_);[Red]($#,##0.00)";

    // 会计格式
    public const string Accounting = "_($* #,##0.00_);_($* (#,##0.00);_($* \"-\"??_);_(@_)";

    // 百分比格式
    public const string Percentage = "0%";
    public const string PercentageWithDecimals = "0.00%";

    // 分数格式
    public const string Fraction = "# ?/?";
    public const string FractionTwoDigits = "# ??/??";

    // 科学计数法
    public const string Scientific = "0.00E+00";

    // 文本格式
    public const string Text = "@";

    // 日期格式
    public const string DateShort = "m/d/yyyy";
    public const string DateLong = "mmmm d, yyyy";
    public const string DateMedium = "d-mmm-yy";
    public const string DateShort2 = "mm/dd/yyyy";
    public const string DateISO = "yyyy-mm-dd";

    // 时间格式
    public const string Time = "h:mm AM/PM";
    public const string Time24 = "hh:mm";
    public const string TimeLong = "h:mm:ss AM/PM";
    public const string TimeLong24 = "hh:mm:ss";

    // 日期时间格式
    public const string DateTime = "m/d/yyyy h:mm";
    public const string DateTimeISO = "yyyy-mm-dd hh:mm:ss";
}

