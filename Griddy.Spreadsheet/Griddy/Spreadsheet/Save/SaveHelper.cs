using System.Collections;
using System.Drawing;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet;
using Griddy.Spreadsheet.Format;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// 保存操作的辅助类
/// </summary>
internal static class SaveHelper
{
    /// <summary>
    /// Excel 内建数字格式 ID 映射
    /// 根据 Excel 标准，0-163 是内建格式，164+ 是自定义格式
    /// 参考：https://learn.microsoft.com/en-us/previous-versions/office/developer/office-2010/cc296089(v=office.14)
    /// </summary>
    private static readonly Dictionary<string, int> BuiltInNumberFormats = new()
    {
        // 通用格式
        { "General", 0 },
        
        // 数字格式
        { "0", 1 },
        { "0.00", 2 },
        { "#,##0", 3 },
        { "#,##0.00", 4 },
        
        // 货币格式（美元）
        { "$#,##0_);($#,##0)", 5 },
        { "$#,##0_);[Red]($#,##0)", 6 },
        { "$#,##0.00_);($#,##0.00)", 7 },
        { "$#,##0.00_);[Red]($#,##0.00)", 8 },
        
        // 百分比格式
        { "0%", 9 },
        { "0.00%", 10 },
        
        // 科学计数法
        { "0.00E+00", 11 },
        
        // 分数格式
        { "# ?/?", 12 },
        { "# ??/??", 13 },
        
        // 日期格式
        { "m/d/yyyy", 14 },
        { "d-mmm-yy", 15 },
        { "d-mmm", 16 },
        { "mmm-yy", 17 },
        { "h:mm AM/PM", 18 },
        { "h:mm:ss AM/PM", 19 },
        { "h:mm", 20 },
        { "h:mm:ss", 21 },
        { "m/d/yyyy h:mm", 22 },
        
        // 其他常用格式
        { "#,##0 ;(#,##0)", 37 },
        { "#,##0 ;[Red](#,##0)", 38 },
        { "#,##0.00;(#,##0.00)", 39 },
        { "#,##0.00;[Red](#,##0.00)", 40 },
        { "mm:ss", 45 },
        { "[h]:mm:ss", 46 },
        { "mm:ss.0", 47 },
        { "##0.0E+0", 48 },
        
        // 文本格式
        { "@", 49 },
    };
    
    /// <summary>
    /// 获取格式代码对应的 Excel 内建 numFmtId
    /// 如果不是内建格式，返回 null
    /// </summary>
    public static int? GetBuiltInNumberFormatId(string formatCode)
    {
        if (string.IsNullOrEmpty(formatCode))
            return 0; // General
        
        // 精确匹配
        if (BuiltInNumberFormats.TryGetValue(formatCode, out int id))
        {
            return id;
        }
        
        // 尝试规范化格式代码（移除颜色标记等）
        string normalized = NormalizeFormatCode(formatCode);
        if (BuiltInNumberFormats.TryGetValue(normalized, out int normalizedId))
        {
            return normalizedId;
        }
        
        return null;
    }
    
    /// <summary>
    /// 规范化格式代码，移除颜色标记和条件格式标记
    /// </summary>
    private static string NormalizeFormatCode(string formatCode)
    {
        if (string.IsNullOrEmpty(formatCode))
            return formatCode;
        
        // 移除颜色标记，如 [Red], [Blue] 等
        string normalized = System.Text.RegularExpressions.Regex.Replace(
            formatCode, 
            @"\[(Red|Blue|Green|Yellow|Cyan|Magenta|Black|White|Color\d+)\]", 
            "", 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        
        // 移除其他条件格式标记
        normalized = System.Text.RegularExpressions.Regex.Replace(
            normalized, 
            @"\[.*?\]", 
            "");
        
        return normalized.Trim();
    }
    /// <summary>
    /// XML 转义
    /// </summary>
    public static string XmlEscape(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    /// <summary>
    /// 获取单元格引用（如 A1, B2）
    /// row 和 column 均为与工作表单元格存储一致的 1-based 索引（与 <see cref="Range"/> 一致）。
    /// </summary>
    public static string GetCellReference(int row, int column)
    {
        string columnName = CellReference.ConvertNumberToColString(column);
        return $"{columnName}{row}";
    }

    /// <summary>
    /// 获取工作表中所有有数据的单元格（包括有值、有公式或有样式的单元格）
    /// </summary>
    /// <param name="styleRegistry">保存时传入同一实例以便样式索引与 styles.xml 一致；为 null 时内部临时创建（仅用于不写出样式的路径）。</param>
    public static List<CellData> GetUsedCells(Worksheet worksheet, SaveStyleRegistry? styleRegistry = null)
    {
        var registry = styleRegistry ?? new SaveStyleRegistry((Workbook)worksheet.Workbook);
        var cells = new Dictionary<(int, int), CellData>();
        
        // 收集有值的单元格（DefaultSheetModel 使用 KCPointStorage，无 _cells 字段）
        if (worksheet.ValueSheetModel is DefaultSheetModel<object> valueModel)
        {
            foreach (var (row, col, cellValue) in valueModel.EnumerateCellEntries())
            {
                string? formula = worksheet.FormulaSheetModel.GetValue(row, col);
                int? styleIndex = GetCellStyleIndex(worksheet, row, col, registry);

                RichText? richText = cellValue is RichText rt ? rt : null;

                cells[(row, col)] = new CellData
                {
                    Row = row,
                    Column = col,
                    Value = cellValue,
                    Formula = formula,
                    StyleIndex = styleIndex,
                    RichText = richText
                };
            }
        }

        // 收集只有公式但没有值的单元格
        if (worksheet.FormulaSheetModel is DefaultSheetModel<string> formulaModel)
        {
            foreach (var (row, col, formulaText) in formulaModel.EnumerateCellEntries())
            {
                if (cells.ContainsKey((row, col)))
                    continue;

                object? value = worksheet.ValueSheetModel.GetValue(row, col);
                int? styleIndex = GetCellStyleIndex(worksheet, row, col, registry);
                cells[(row, col)] = new CellData
                {
                    Row = row,
                    Column = col,
                    Value = value,
                    Formula = formulaText,
                    StyleIndex = styleIndex
                };
            }
        }
        
        // 收集有超链接的单元格（即使没有值、公式或样式）；边框未并入 Style，此处不处理边框。
        if (worksheet.HyperlinkRangeModel != null)
        {
            IEnumerator<(int, int, int, int, IHyperlink)> hlEnum =
                worksheet.HyperlinkRangeModel.Query(1, 1, worksheet.MaxRowCount, worksheet.MaxColumnCount);
            while (hlEnum.MoveNext())
            {
                var (_, _, _, _, hyperlink) = hlEnum.Current;
                if (hyperlink == null || string.IsNullOrEmpty(hyperlink.Address))
                    continue;

                IRange range = hyperlink.Range;
                int topLeftRow = range.StartRow;
                int topLeftCol = range.StartColumn;
                int? styleIndex = GetCellStyleIndex(worksheet, topLeftRow, topLeftCol, registry);

                if (!cells.ContainsKey((topLeftRow, topLeftCol)))
                {
                    object? value = worksheet.ValueSheetModel.GetValue(topLeftRow, topLeftCol);
                    string? formula = worksheet.FormulaSheetModel.GetValue(topLeftRow, topLeftCol);
                    if (value == null && string.IsNullOrEmpty(formula))
                        value = hyperlink.TextToDisplay;

                    cells[(topLeftRow, topLeftCol)] = new CellData
                    {
                        Row = topLeftRow,
                        Column = topLeftCol,
                        Value = value,
                        Formula = formula,
                        StyleIndex = styleIndex,
                        HasHyperlink = true,
                        HyperlinkAddress = hyperlink.Address,
                        HyperlinkTextToDisplay = hyperlink.TextToDisplay
                    };
                }
                else
                {
                    var existingCell = cells[(topLeftRow, topLeftCol)];
                    existingCell.HasHyperlink = true;
                    existingCell.HyperlinkAddress = hyperlink.Address;
                    existingCell.HyperlinkTextToDisplay = hyperlink.TextToDisplay;
                    existingCell.StyleIndex = styleIndex;
                    if (existingCell.Value == null && string.IsNullOrEmpty(existingCell.Formula))
                        existingCell.Value = hyperlink.TextToDisplay;
                }
            }
        }
        
        return cells.Values.ToList();
    }

    /// <summary>
    /// 解析单元格有效样式（命名样式 + LocalStyleModel），超链接叠加蓝色下划线字体；
    /// 四边边框来自 <see cref="BorderStripExportHelper.BuildBordersFromStrips"/>（条带模型），覆盖 Style 中的边框。
    /// </summary>
    private static int? GetCellStyleIndex(Worksheet worksheet, int row, int col, SaveStyleRegistry registry)
    {
        Style effective = GetEffectiveStyleForCell(worksheet, row, col);
        return registry.GetOrAddStyleIndex(effective);
    }

    private static Style GetEffectiveStyleForCell(Worksheet worksheet, int row, int col)
    {
        var wb = (Workbook)worksheet.Workbook;
        string styleName = worksheet.StyleModel.SearchPoint(col, row)?.Data ?? "Normal";
        IStyle? named = TryGetStyleByName(wb.Styles, styleName)
                        ?? TryGetStyleByName(wb.Styles, "Normal")
                        ?? throw new InvalidOperationException("Workbook must define a 'Normal' style.");

        Style result = (Style)named.Clone();

        var local = worksheet.LocalStyleModel.SearchPoint(col, row);
        if (local.HasValue)
            result = (Style)StyleHelper.MergeStyle(result, local.Value.Data);

        var hp = worksheet.HyperlinkRangeModel?.QueryPoint(row, col);
        if (hp.HasValue && !string.IsNullOrEmpty(hp.Value.Item5.Address))
            result = CreateHyperlinkStyle(result);

        result.Borders = BorderStripExportHelper.BuildBordersFromStrips(worksheet, row, col);
        return result;
    }

    private static IStyle? TryGetStyleByName(IStyles styles, string name)
    {
        foreach (var s in styles)
        {
            if (s.Name == name)
                return s;
        }

        return null;
    }

    internal static void EnsureNumberFormatObject(Style style)
    {
        if (!string.IsNullOrEmpty(style.NumberFormat))
            style.NumberFormatOjb = new NumberFormat(style.NumberFormat);
        else
            style.NumberFormatOjb = null;
    }

    /// <summary>与 <see cref="WorkbookXlsxSaver"/> 中字体去重逻辑一致。</summary>
    internal static string GetFontKeyForSave(IFont font)
    {
        if (font == null)
            return "default";

        int r = 0, g = 0, b = 0;
        if (font.Color.HasValue)
        {
            r = font.Color.Value.R;
            g = font.Color.Value.G;
            b = font.Color.Value.B;
        }

        float size = font.Size ?? 11f;

        return $"{r},{g},{b}|{font.Bold}|{font.Italic}|{font.Underline}|{size:F2}";
    }

    private static bool IsEffectivelyDefaultXlsxCell(Style style)
    {
        EnsureNumberFormatObject(style);
        string? fmt = style.NumberFormatOjb?.FormatCode;
        if (!string.IsNullOrEmpty(fmt) && fmt != "General")
            return false;

        var fillKey = FillStyleHelper.CreateFillStyleKey(style.Interior);
        if (!fillKey.IsEmpty)
            return false;

        if (!string.IsNullOrEmpty(BorderStyleXmlHelper.GetBorderKey(style.Borders)))
            return false;

        var defaultFont = new Font { Size = 11, Color = Color.Empty };
        return GetFontKeyForSave(style.Font) == GetFontKeyForSave(defaultFont);
    }

    private readonly record struct StyleContentKey(string FormatCode, string FontKey, FillStyleKey Fill, string BorderKey)
    {
        public static StyleContentKey FromStyle(Style s)
        {
            EnsureNumberFormatObject(s);
            string fmt = s.NumberFormatOjb?.FormatCode ?? "";
            if (string.IsNullOrEmpty(fmt) || fmt == "General")
                fmt = "";
            return new StyleContentKey(
                fmt,
                GetFontKeyForSave(s.Font),
                FillStyleHelper.CreateFillStyleKey(s.Interior),
                BorderStyleXmlHelper.GetBorderKey(s.Borders));
        }
    }

    /// <summary>
    /// 在一次保存过程中为单元格样式分配稳定索引，供 styles.xml 与单元格 s 属性共用。
    /// </summary>
    internal sealed class SaveStyleRegistry
    {
        private readonly Workbook _workbook;
        private readonly Dictionary<StyleContentKey, int> _keyToIndex = new();
        private readonly Dictionary<int, Style> _indexToStyle = new();
        private int _nextIndex = 1;

        public SaveStyleRegistry(Workbook workbook)
        {
            _workbook = workbook;
        }

        public int? GetOrAddStyleIndex(Style style)
        {
            EnsureNumberFormatObject(style);
            if (IsEffectivelyDefaultXlsxCell(style))
                return null;

            var key = StyleContentKey.FromStyle(style);
            if (_keyToIndex.TryGetValue(key, out int existing))
                return existing;

            int idx = _nextIndex++;
            _keyToIndex[key] = idx;
            _indexToStyle[idx] = (Style)style.Clone();
            return idx;
        }

        /// <summary>生成 <see cref="WorkbookXlsxSaver.CreateStylesPart"/> 所需的样式表，键 0 为 Normal。</summary>
        public Dictionary<int, Style> BuildAllStylesDictionary()
        {
            var dict = new Dictionary<int, Style>();
            IStyle? normal = TryGetStyleByName(_workbook.Styles, "Normal");
            Style normalStyle = normal != null ? (Style)normal.Clone() : new Style("Normal");
            normalStyle.Borders = BorderStyleXmlHelper.CreateEmptyBorders();
            dict[0] = normalStyle;
            foreach (var kv in _indexToStyle.OrderBy(x => x.Key))
                dict[kv.Key] = kv.Value;
            return dict;
        }
    }
    
    /// <summary>
    /// 创建超链接样式（蓝色字体 + 下划线）
    /// 基于现有样式，添加超链接格式
    /// </summary>
    private static Style CreateHyperlinkStyle(IStyle baseStyle)
    {
        // 创建新样式，复制基础样式的所有属性
        var hyperlinkStyle = new Style
        {
            Name = baseStyle.Name,
            HorizontalAlignment = baseStyle.HorizontalAlignment,
            VerticalAlignment = baseStyle.VerticalAlignment,
            IndentLevel = baseStyle.IndentLevel,
            NumberFormat = baseStyle.NumberFormat,
            Interior = baseStyle.Interior,
            Borders = baseStyle.Borders
        };
        
        // 设置字体：蓝色 + 下划线
        if (baseStyle.Font != null)
        {
            // 复制现有字体属性，但设置颜色为蓝色，下划线为 true
            hyperlinkStyle.Font = new Font
            {
                Color = System.Drawing.Color.FromArgb(0, 0, 255), // 蓝色 RGB(0,0,255)
                Bold = baseStyle.Font.Bold,
                Italic = baseStyle.Font.Italic,
                Underline = true, // 超链接需要下划线
                Size = baseStyle.Font.Size > 0 ? baseStyle.Font.Size : 11 // 默认字体大小
            };
        }
        else
        {
            // 如果没有现有字体，创建新的超链接字体
            hyperlinkStyle.Font = new Font
            {
                Color = System.Drawing.Color.FromArgb(0, 0, 255), // 蓝色
                Underline = true, // 下划线
                Size = 11 // 默认字体大小
            };
        }
        
        return hyperlinkStyle;
    }
}

/// <summary>
/// 单元格数据
/// </summary>
internal class CellData
{
    public int Row { get; set; }
    public int Column { get; set; }
    public object? Value { get; set; }
    public string? Formula { get; set; }
    public int? StyleIndex { get; set; }
    public bool HasHyperlink { get; set; }
    public string? HyperlinkAddress { get; set; }
    public string? HyperlinkTextToDisplay { get; set; }
    public RichText? RichText { get; set; }
}

/// <summary>
/// 填充样式键，用于唯一标识一个填充样式
/// 包含颜色、图案类型和图案颜色的组合
/// </summary>
internal record FillStyleKey(Color Color, XlPattern Pattern, Color PatternColor)
{
    public bool IsEmpty => Color == Color.Empty && Pattern == XlPattern.xlPatternNone && PatternColor == Color.Empty;
}

/// <summary>
/// 填充样式辅助方法
/// </summary>
internal static class FillStyleHelper
{
    /// <summary>
    /// 将 XlPattern 转换为 Excel 的 patternType 字符串
    /// </summary>
    public static string PatternToExcelPatternType(XlPattern pattern)
    {
        return pattern switch
        {
            XlPattern.xlPatternNone => "none",
            XlPattern.xlPatternSolid => "solid",
            XlPattern.xlPatternGray25 => "gray125",
            XlPattern.xlPatternGray50 => "gray0625",
            XlPattern.xlPatternGray75 => "gray125",
            XlPattern.xlPatternGray8 => "gray125",
            XlPattern.xlPatternGray16 => "gray125",
            XlPattern.xlPatternHorizontal => "darkHorizontal",
            XlPattern.xlPatternVertical => "darkVertical",
            XlPattern.xlPatternDown => "darkDown",
            XlPattern.xlPatternUp => "darkUp",
            XlPattern.xlPatternGrid => "darkGrid",
            XlPattern.xlPatternCrissCross => "darkTrellis",
            XlPattern.xlPatternLightHorizontal => "lightHorizontal",
            XlPattern.xlPatternLightVertical => "lightVertical",
            XlPattern.xlPatternLightDown => "lightDown",
            XlPattern.xlPatternLightUp => "lightUp",
            XlPattern.xlPatternChecker => "lightGrid",
            XlPattern.xlPatternAutomatic => "solid", // Automatic 通常作为 solid 处理
            _ => "solid" // 默认使用 solid
        };
    }
    
    /// <summary>
    /// 从 Interior 创建填充样式键
    /// </summary>
    public static FillStyleKey CreateFillStyleKey(IInterior? interior)
    {
        if (interior == null)
            return new FillStyleKey(Color.Empty, XlPattern.xlPatternNone, Color.Empty);

        Color? fg = interior.Color;
        if (fg is null || fg.Value.IsEmpty)
            return new FillStyleKey(Color.Empty, XlPattern.xlPatternNone, Color.Empty);

        XlPattern pattern = interior.Pattern ?? XlPattern.xlPatternNone;
        Color? pc = interior.PatternColor;
        Color patternColor = (pc is { } p && !p.IsEmpty) ? p : fg.Value;

        return new FillStyleKey(fg.Value, pattern, patternColor);
    }
}

