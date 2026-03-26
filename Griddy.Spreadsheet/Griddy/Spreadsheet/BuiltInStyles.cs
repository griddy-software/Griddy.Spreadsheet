namespace Griddy.Spreadsheet;

/// <summary>
/// Excel 内置单元格样式（“开始”→“单元格样式”）的近似实现。
/// 颜色与效果参考 Office 默认主题及 ECMA-376 / OOXML 常见预设。
/// </summary>
public sealed class BuiltInStyles
{
    // Excel 默认主题下常用 RGB（与条件格式三色、超链接等一致）
    private static class ExcelRgb
    {
        internal static readonly Color BadFill = Color.FromArgb(255, 199, 206);
        internal static readonly Color BadFont = Color.FromArgb(156, 0, 6);
        internal static readonly Color GoodFill = Color.FromArgb(198, 239, 206);
        internal static readonly Color GoodFont = Color.FromArgb(0, 97, 0);
        internal static readonly Color NeutralFill = Color.FromArgb(255, 235, 156);
        internal static readonly Color NeutralFont = Color.FromArgb(156, 101, 0);

        internal static readonly Color AccentOrange = Color.FromArgb(255, 192, 0);
        internal static readonly Color ThemeAccent1 = Color.FromArgb(68, 114, 196);
        internal static readonly Color HyperlinkBlue = Color.FromArgb(5, 99, 193);
        internal static readonly Color TextGray = Color.FromArgb(127, 127, 127);
        internal static readonly Color DarkText1 = Color.FromArgb(0, 0, 0);
    }

    /// <summary>
    /// 初始化所有内建样式到样式池
    /// </summary>
    public static void InitializeBuiltInStyles(IStyles styles)
    {
        CreateNormalStyle(styles);
        CreateConditionalFormatStyles(styles);
        CreateDataAndModelStyles(styles);
        CreateTitleStyles(styles);
        CreateThemeCellStyles(styles);
        CreateNumberFormatStyles(styles);
    }

    #region Normal (常规) 样式

    private static void CreateNormalStyle(IStyles styles)
    {
        // Excel「常规」仅定义对齐方式，不包含字体/填充/边框/数字格式；
        // 字体与网格线由工作簿主题与视图默认提供（参见 Range.Font / Interior 对 Include* 的分支）。
        var normalStyle = new Style("Normal")
        {
            HorizontalAlignment = XlHAlign.xlHAlignGeneral,
            VerticalAlignment = XlVAlign.xlVAlignBottom,
            IncludeFont = false,
            IncludePatterns = false,
            IncludeBorder = false,
            IncludeNumber = false
        };
        styles.Add(normalStyle);
    }

    #endregion

    #region Good, Bad, Neutral (好、差和适中) - 条件格式样式

    private static void CreateConditionalFormatStyles(IStyles styles)
    {
        var badStyle = Style.CreateStyleWithIncludeFalse("Bad");
        badStyle.Interior.Color = ExcelRgb.BadFill;
        badStyle.Font.Color = ExcelRgb.BadFont;
        badStyle.Font.Bold = true;
        badStyle.IncludePatterns = true;
        badStyle.IncludeFont = true;
        styles.Add(badStyle);

        var goodStyle = new Style("Good");
        goodStyle.Interior.Color = ExcelRgb.GoodFill;
        goodStyle.Font.Color = ExcelRgb.GoodFont;
        goodStyle.Font.Bold = true;
        goodStyle.IncludePatterns = true;
        goodStyle.IncludeFont = true;
        styles.Add(goodStyle);

        var neutralStyle = new Style("Neutral");
        neutralStyle.Interior.Color = ExcelRgb.NeutralFill;
        neutralStyle.Font.Color = ExcelRgb.NeutralFont;
        neutralStyle.Font.Bold = true;
        neutralStyle.IncludePatterns = true;
        neutralStyle.IncludeFont = true;
        styles.Add(neutralStyle);
    }

    #endregion

    #region 数据和模型样式

    private static void CreateDataAndModelStyles(IStyles styles)
    {
        // Calculation：橙色加粗字 + 橙色细线外框（与 Excel「计算」一致）
        var calculationStyle = new Style("Calculation");
        calculationStyle.Font.Color = ExcelRgb.AccentOrange;
        calculationStyle.Font.Bold = true;
        calculationStyle.IncludeFont = true;
        SetOutlineBorder(calculationStyle, ExcelRgb.AccentOrange, XlBorderWeight.xlThin);
        styles.Add(calculationStyle);

        // Check Cell：主题色 Accent1 填充 + 白字加粗（Excel 为蓝底而非纯深灰）
        var checkCellStyle = new Style("Check Cell");
        checkCellStyle.Interior.Color = ExcelRgb.ThemeAccent1;
        checkCellStyle.Font.Color = Color.White;
        checkCellStyle.Font.Bold = true;
        checkCellStyle.IncludePatterns = true;
        checkCellStyle.IncludeFont = true;
        styles.Add(checkCellStyle);

        // Explanatory Text：小号斜体灰色说明文字
        var explanatoryTextStyle = new Style("Explanatory Text");
        explanatoryTextStyle.Font.Size = 9;
        explanatoryTextStyle.Font.Italic = true;
        explanatoryTextStyle.Font.Color = ExcelRgb.TextGray;
        explanatoryTextStyle.IncludeFont = true;
        styles.Add(explanatoryTextStyle);

        var warningTextStyle = new Style("Warning Text");
        warningTextStyle.Font.Color = Color.FromArgb(192, 0, 0);
        warningTextStyle.IncludeFont = true;
        styles.Add(warningTextStyle);

        var linkedCellStyle = new Style("Linked Cell");
        linkedCellStyle.Font.Color = ExcelRgb.AccentOrange;
        linkedCellStyle.Font.Underline = true;
        linkedCellStyle.IncludeFont = true;
        styles.Add(linkedCellStyle);

        // Hyperlink：Excel 默认超链接蓝（非纯 #0000FF）
        var hyperlinkStyle = new Style("Hyperlink");
        hyperlinkStyle.Font.Color = ExcelRgb.HyperlinkBlue;
        hyperlinkStyle.Font.Underline = true;
        hyperlinkStyle.IncludeFont = true;
        styles.Add(hyperlinkStyle);

        var outputStyle = new Style("Output");
        outputStyle.Borders.Color = Color.FromArgb(64, 64, 64);
        outputStyle.Borders.LineStyle = X1LineStyle.xlContinuous;
        outputStyle.Borders.Weight = XlBorderWeight.xlThin;
        outputStyle.IncludeBorder = true;
        styles.Add(outputStyle);

        // Input：浅橙填充 + 橙色外框
        var inputStyle = new Style("Input");
        inputStyle.Interior.Color = Color.FromArgb(255, 242, 204);
        inputStyle.IncludePatterns = true;
        SetOutlineBorder(inputStyle, ExcelRgb.AccentOrange, XlBorderWeight.xlThin);
        styles.Add(inputStyle);

        var noteStyle = new Style("Note");
        noteStyle.Interior.Color = Color.FromArgb(255, 255, 204);
        noteStyle.IncludePatterns = true;
        styles.Add(noteStyle);
    }

    #endregion

    #region 标题样式

    private static void CreateTitleStyles(IStyles styles)
    {
        var titleStyle = new Style("Title");
        titleStyle.Font.Bold = true;
        titleStyle.Font.Size = 18;
        titleStyle.IncludeFont = true;
        styles.Add(titleStyle);

        // Heading 1–4：Excel 用「下边框」而非字下划线；字号与 Office 默认接近
        var headingDefs = new (string Name, float Size, XlBorderWeight BottomWeight)[]
        {
            ("Heading 1", 15f, XlBorderWeight.xlThick),
            ("Heading 2", 13f, XlBorderWeight.xlMedium),
            ("Heading 3", 11f, XlBorderWeight.xlThin),
            ("Heading 4", 11f, XlBorderWeight.xlThin)
        };

        foreach (var (name, size, bottomWeight) in headingDefs)
        {
            var headingStyle = new Style(name);
            headingStyle.Font.Bold = true;
            headingStyle.Font.Size = size;
            headingStyle.Font.Underline = false;
            headingStyle.IncludeFont = true;
            SetBottomBorder(headingStyle, ExcelRgb.DarkText1, X1LineStyle.xlContinuous, bottomWeight);
            styles.Add(headingStyle);
        }

        // Total：加粗 + 底部双线（对应 Excel「合计」的双下划线视觉效果）
        var totalStyle = new Style("Total");
        totalStyle.Font.Bold = true;
        totalStyle.IncludeFont = true;
        SetBottomBorder(totalStyle, ExcelRgb.DarkText1, X1LineStyle.xlDouble, XlBorderWeight.xlThin);
        styles.Add(totalStyle);
    }

    #endregion

    #region 主题单元格样式

    private static void CreateThemeCellStyles(IStyles styles)
    {
        var themeColors = new[]
        {
            Color.FromArgb(68, 114, 196),
            Color.FromArgb(237, 125, 49),
            Color.FromArgb(165, 165, 165),
            Color.FromArgb(255, 192, 0),
            Color.FromArgb(91, 155, 213),
            Color.FromArgb(112, 173, 71)
        };

        var percentages = new[] { 20, 40, 60, 100 };

        for (int colorIndex = 0; colorIndex < themeColors.Length; colorIndex++)
        {
            var baseColor = themeColors[colorIndex];

            foreach (var percentage in percentages)
            {
                var tintedColor = ApplyTint(baseColor, percentage);

                var style = new Style(percentage == 100
                    ? $"Accent{colorIndex + 1}"
                    : $"{percentage}% - Accent{colorIndex + 1}");

                style.Interior.Color = tintedColor;
                style.IncludePatterns = true;
                styles.Add(style);
            }
        }
    }

    /// <summary>
    /// 将主题色按「百分比」向白色混合，对应 Excel「着色 N」深浅档位的观感。
    /// </summary>
    private static Color ApplyTint(Color baseColor, int percentage)
    {
        if (percentage == 100)
            return baseColor;

        double t = percentage / 100.0;
        int r = (int)(baseColor.R + (255 - baseColor.R) * (1 - t));
        int g = (int)(baseColor.G + (255 - baseColor.G) * (1 - t));
        int b = (int)(baseColor.B + (255 - baseColor.B) * (1 - t));

        return Color.FromArgb(
            Math.Min(255, Math.Max(0, r)),
            Math.Min(255, Math.Max(0, g)),
            Math.Min(255, Math.Max(0, b))
        );
    }

    #endregion

    #region 数字格式样式

    private static void CreateNumberFormatStyles(IStyles styles)
    {
        var percentStyle = new Style("Percent");
        percentStyle.NumberFormat = "0%";
        percentStyle.HorizontalAlignment = XlHAlign.xlHAlignRight;
        percentStyle.IncludeNumber = true;
        percentStyle.IncludeAlignment = true;
        styles.Add(percentStyle);

        var currencyStyle = new Style("Currency");
        currencyStyle.NumberFormat = "¥#,##0.00";
        currencyStyle.HorizontalAlignment = XlHAlign.xlHAlignRight;
        currencyStyle.IncludeNumber = true;
        currencyStyle.IncludeAlignment = true;
        styles.Add(currencyStyle);

        var currency0Style = new Style("Currency [0]");
        currency0Style.NumberFormat = "¥#,##0";
        currency0Style.HorizontalAlignment = XlHAlign.xlHAlignRight;
        currency0Style.IncludeNumber = true;
        currency0Style.IncludeAlignment = true;
        styles.Add(currency0Style);

        var commaStyle = new Style("Comma");
        commaStyle.NumberFormat = "#,##0.00";
        commaStyle.HorizontalAlignment = XlHAlign.xlHAlignRight;
        commaStyle.IncludeNumber = true;
        commaStyle.IncludeAlignment = true;
        styles.Add(commaStyle);

        var comma0Style = new Style("Comma [0]");
        comma0Style.NumberFormat = "#,##0";
        comma0Style.HorizontalAlignment = XlHAlign.xlHAlignRight;
        comma0Style.IncludeNumber = true;
        comma0Style.IncludeAlignment = true;
        styles.Add(comma0Style);
    }

    #endregion

    private static void SetBottomBorder(Style style, Color color, X1LineStyle lineStyle, XlBorderWeight weight)
    {
        style.Borders[XlBordersIndex.xlEdgeBottom] = new Border
        {
            Color = color,
            LineStyle = lineStyle,
            Weight = weight
        };
        style.IncludeBorder = true;
    }

    private static void SetOutlineBorder(Style style, Color color, XlBorderWeight weight)
    {
        style.IncludeBorder = true;
        var border = new Border
        {
            Color = color,
            LineStyle = X1LineStyle.xlContinuous,
            Weight = weight
        };
        style.Borders[XlBordersIndex.xlEdgeLeft] = border;
        style.Borders[XlBordersIndex.xlEdgeRight] = border;
        style.Borders[XlBordersIndex.xlEdgeTop] = border;
        style.Borders[XlBordersIndex.xlEdgeBottom] = border;
    }
}
