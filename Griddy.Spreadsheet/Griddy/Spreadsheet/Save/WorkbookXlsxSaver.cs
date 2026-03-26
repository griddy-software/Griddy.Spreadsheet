using System.Collections;
using System.IO.Packaging;
using System.Text;
using System.Drawing;
using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Workbook XLSX 格式保存器
/// </summary>
internal class WorkbookXlsxSaver : WorkbookSaverBase
{
    public WorkbookXlsxSaver(Workbook workbook) : base(workbook)
    {
    }

    public override void Save(string fileName)
    {
        // 如果文件名没有扩展名，自动添加 .xlsx 扩展名（兼容 Windows、Linux、Mac）
        if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
        {
            fileName = fileName + ".xlsx";
        }
        
        using var package = Package.Open(fileName, FileMode.Create, FileAccess.ReadWrite);
        
        var styleRegistry = new SaveHelper.SaveStyleRegistry(Workbook);
        
        // 收集所有共享字符串（与样式表共用同一套单元格扫描与样式索引）
        var sharedStrings = CollectSharedStrings(styleRegistry);
        
        // 创建共享字符串表
        PackagePart? sharedStringsPart = CreateSharedStringsPart(package, sharedStrings);
        
        // 创建 workbook
        var workbookPart = CreateWorkbookPart(package);
        
        // 收集所有使用的样式
        var allStyles = styleRegistry.BuildAllStylesDictionary();
        
        // 创建样式表，并获取样式索引到 cellXfs 索引的映射
        var (stylesPart, styleIndexToCellXfIndex) = CreateStylesPart(package, allStyles);
        
        // 创建 workbook 关系
        var workbookRelsPart = CreateWorkbookRelsPart(package, workbookPart, sharedStringsPart, stylesPart);
        
        // 创建所有工作表
        CreateWorksheets(package, workbookPart, sharedStrings, styleIndexToCellXfIndex, styleRegistry);
        
        // 创建 _rels/.rels
        CreateRootRelsPart(package);
        
        // 注意：不需要手动创建 [Content_Types].xml
        // System.IO.Packaging.Package 会自动创建和管理 [Content_Types].xml
        // 它会根据所有创建的 Part 自动生成正确的内容类型定义
    }

    private Dictionary<string, int> CollectSharedStrings(SaveHelper.SaveStyleRegistry styleRegistry)
    {
        var sharedStrings = new Dictionary<string, int>();
        int sharedStringIndex = 0;
        
        foreach (var worksheet in Workbook.Worksheets)
        {
            if (worksheet is Worksheet ws)
            {
                var usedCells = SaveHelper.GetUsedCells(ws, styleRegistry);
                foreach (var cell in usedCells)
                {
                    if (!string.IsNullOrEmpty(cell.Formula))
                    {
                        if (!sharedStrings.ContainsKey(cell.Formula))
                        {
                            sharedStrings[cell.Formula] = sharedStringIndex++;
                        }
                    }
                    else if (cell.Value != null && !(cell.Value is double || cell.Value is int || cell.Value is decimal || cell.Value is float))
                    {
                        // 富文本不使用共享字符串，直接跳过
                        if (cell.Value is RichText)
                        {
                            continue;
                        }
                        
                        string strValue = cell.Value.ToString() ?? "";
                        if (!sharedStrings.ContainsKey(strValue))
                        {
                            sharedStrings[strValue] = sharedStringIndex++;
                        }
                    }
                }
            }
        }
        
        return sharedStrings;
    }

    private PackagePart? CreateSharedStringsPart(Package package, Dictionary<string, int> sharedStrings)
    {
        if (sharedStrings.Count == 0)
            return null;

        var sharedStringsUri = new Uri("/xl/sharedStrings.xml", UriKind.Relative);
        var sharedStringsPart = package.CreatePart(sharedStringsUri, "application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml");
        
        var sharedStringsXml = new StringBuilder();
        sharedStringsXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sharedStringsXml.AppendLine("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" count=\"" + sharedStrings.Count + "\" uniqueCount=\"" + sharedStrings.Count + "\">");
        
        var sortedStrings = sharedStrings.OrderBy(kvp => kvp.Value).Select(kvp => kvp.Key);
        foreach (var str in sortedStrings)
        {
            sharedStringsXml.AppendLine($"  <si><t>{SaveHelper.XmlEscape(str)}</t></si>");
        }
        
        sharedStringsXml.AppendLine("</sst>");
        
        using (var stream = sharedStringsPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(sharedStringsXml.ToString());
        }
        
        return sharedStringsPart;
    }

    private PackagePart CreateWorkbookPart(Package package)
    {
        var workbookUri = new Uri("/xl/workbook.xml", UriKind.Relative);
        var workbookPart = package.CreatePart(workbookUri, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
        
        var workbookXml = new StringBuilder();
        workbookXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        workbookXml.AppendLine("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        workbookXml.AppendLine("  <sheets>");
        
        int sheetId = 1;
        foreach (var worksheet in Workbook.Worksheets)
        {
            string sheetName = SaveHelper.XmlEscape(worksheet.Name);
            workbookXml.AppendLine($"    <sheet name=\"{sheetName}\" sheetId=\"{sheetId}\" r:id=\"rId{sheetId}\"/>");
            sheetId++;
        }
        
        workbookXml.AppendLine("  </sheets>");
        workbookXml.AppendLine("</workbook>");
        
        using (var stream = workbookPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(workbookXml.ToString());
        }
        
        return workbookPart;
    }

    private (PackagePart? stylesPart, Dictionary<int, int> styleIndexToCellXfIndex) CreateStylesPart(Package package, Dictionary<int, Style> allStyles)
    {
        // 即使没有样式，也需要创建默认的 styles.xml 文件
        // Excel 要求必须有 styles.xml 文件

        var stylesUri = new Uri("/xl/styles.xml", UriKind.Relative);
        var stylesPart = package.CreatePart(stylesUri, "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
        
        var stylesXml = new StringBuilder();
        stylesXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        stylesXml.AppendLine("<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        
        // 收集所有数字格式（只收集非内建格式）
        var numFmts = new Dictionary<string, int>();
        int numFmtId = 164; // Excel 内置格式使用 0-163，自定义格式从 164 开始
        var formatCodeToNumFmtId = new Dictionary<string, int>(); // 格式代码到 numFmtId 的映射（包括内建和自定义）

        foreach (var style in allStyles.Values)
            SaveHelper.EnsureNumberFormatObject(style);

        foreach (var style in allStyles.Values)
        {
            if (style.NumberFormatOjb != null)
            {
                string formatCode = style.NumberFormatOjb.FormatCode;
                if (!formatCodeToNumFmtId.ContainsKey(formatCode))
                {
                    // 检查是否是内建格式
                    int? builtInId = SaveHelper.GetBuiltInNumberFormatId(formatCode);
                    if (builtInId.HasValue)
                    {
                        // 使用内建格式 ID
                        formatCodeToNumFmtId[formatCode] = builtInId.Value;
                    }
                    else
                    {
                        // 自定义格式，添加到 numFmts
                        numFmts[formatCode] = numFmtId;
                        formatCodeToNumFmtId[formatCode] = numFmtId++;
                    }
                }
            }
        }
        
        // 写入 numFmts（只写入自定义格式）
        if (numFmts.Count > 0)
        {
            stylesXml.AppendLine($"  <numFmts count=\"{numFmts.Count}\">");
            foreach (var kvp in numFmts.OrderBy(x => x.Value))
            {
                stylesXml.AppendLine($"    <numFmt numFmtId=\"{kvp.Value}\" formatCode=\"{SaveHelper.XmlEscape(kvp.Key)}\"/>");
            }
            stylesXml.AppendLine("  </numFmts>");
        }
        
        // 收集所有字体
        var fonts = new List<IFont>();
        var fontKeyToIndex = new Dictionary<string, int>(); // 使用字符串键来比较字体
        int fontIndex = 0;
        
        // 添加默认字体（索引 0）
        var defaultFont = new Font
        {
            Size = 11,
            Color = System.Drawing.Color.Empty // 使用主题色
        };
        fonts.Add(defaultFont);
        string defaultFontKey = GetFontKey(defaultFont);
        fontKeyToIndex[defaultFontKey] = fontIndex++;
        
        // 收集所有样式中的字体
        foreach (var style in allStyles.Values)
        {
            if (style.Font != null)
            {
                string fontKey = GetFontKey(style.Font);
                
                // 检查是否已存在相同的字体
                if (!fontKeyToIndex.ContainsKey(fontKey))
                {
                    fonts.Add(style.Font);
                    fontKeyToIndex[fontKey] = fontIndex++;
                }
            }
        }
        
        // 写入 fonts
        stylesXml.AppendLine($"  <fonts count=\"{fonts.Count}\">");
        foreach (var font in fonts)
        {
            WriteFont(stylesXml, font);
        }
        stylesXml.AppendLine("  </fonts>");
        
        // 收集所有填充样式（包括颜色、图案类型、图案颜色）
        var fills = new Dictionary<FillStyleKey, int>();
        int fillIndex = 2; // 0 = none, 1 = gray125
        
        foreach (var style in allStyles.Values)
        {
            if (style.Interior != null)
            {
                var fillKey = FillStyleHelper.CreateFillStyleKey(style.Interior);
                if (!fillKey.IsEmpty && !fills.ContainsKey(fillKey))
                {
                    fills[fillKey] = fillIndex++;
                }
            }
        }
        
        int totalFills = 2 + fills.Count; // none + gray125 + 自定义填充
        
        // 检查填充样式数量是否超过 Excel 限制（256）
        if (totalFills > Consts.MaxFillCount)
        {
            throw new InvalidOperationException(
                $"填充样式数量 ({totalFills}) 超过了 Excel 的最大限制 ({Consts.MaxFillCount})。请减少不同的填充样式组合。");
        }
        
        // 写入 fills（至少需要两个：none 和 gray125）
        stylesXml.AppendLine($"  <fills count=\"{totalFills}\">");
        stylesXml.AppendLine("    <fill>");
        stylesXml.AppendLine("      <patternFill patternType=\"none\"/>");
        stylesXml.AppendLine("    </fill>");
        stylesXml.AppendLine("    <fill>");
        stylesXml.AppendLine("      <patternFill patternType=\"gray125\"/>");
        stylesXml.AppendLine("    </fill>");
        
        // 添加有填充的样式
        foreach (var kvp in fills.OrderBy(x => x.Value))
        {
            var fillKey = kvp.Key;
            string patternType = FillStyleHelper.PatternToExcelPatternType(fillKey.Pattern);
            
            stylesXml.AppendLine("    <fill>");
            stylesXml.AppendLine($"      <patternFill patternType=\"{patternType}\">");
            
            // 如果有背景颜色，写入 fgColor
            if (fillKey.Color != System.Drawing.Color.Empty)
            {
                stylesXml.AppendLine($"        <fgColor rgb=\"{fillKey.Color.R:X2}{fillKey.Color.G:X2}{fillKey.Color.B:X2}\"/>");
            }
            
            // 如果有图案颜色，写入 bgColor
            if (fillKey.PatternColor != System.Drawing.Color.Empty)
            {
                stylesXml.AppendLine($"        <bgColor rgb=\"{fillKey.PatternColor.R:X2}{fillKey.PatternColor.G:X2}{fillKey.PatternColor.B:X2}\"/>");
            }
            
            stylesXml.AppendLine("      </patternFill>");
            stylesXml.AppendLine("    </fill>");
        }
        
        stylesXml.AppendLine("  </fills>");

        // 收集边框（索引 0 为全空；与 SaveStyleRegistry / BorderStyleXmlHelper.GetBorderKey 一致）
        var borderKeyToIndex = new Dictionary<string, int> { [""] = 0 };
        var borderKeyToBorders = new Dictionary<string, IBorders> { [""] = BorderStyleXmlHelper.CreateEmptyBorders() };
        int nextBorderIndex = 1;
        foreach (var style in allStyles.Values)
        {
            string bk = BorderStyleXmlHelper.GetBorderKey(style.Borders);
            if (string.IsNullOrEmpty(bk) || borderKeyToIndex.ContainsKey(bk))
                continue;
            borderKeyToIndex[bk] = nextBorderIndex++;
            borderKeyToBorders[bk] = style.Borders;
        }

        stylesXml.AppendLine($"  <borders count=\"{borderKeyToIndex.Count}\">");
        foreach (var kvp in borderKeyToIndex.OrderBy(x => x.Value))
            BorderStyleXmlHelper.WriteBorderElement(stylesXml, borderKeyToBorders[kvp.Key]);
        stylesXml.AppendLine("  </borders>");
        
        // 创建 cellXfs（单元格格式）
        // 需要将样式索引映射到 cellXfs 索引
        var styleIndexToCellXfIndex = new Dictionary<int, int>();
        int cellXfIndex = 0;
        
        // 首先添加默认样式（索引 0）
        styleIndexToCellXfIndex[0] = cellXfIndex++;
        
        // 然后按样式索引顺序添加其他样式
        var sortedStyles = allStyles.OrderBy(kvp => kvp.Key).ToList();
        foreach (var kvp in sortedStyles)
        {
            if (kvp.Key != 0) // 跳过默认样式
            {
                styleIndexToCellXfIndex[kvp.Key] = cellXfIndex++;
            }
        }
        
        stylesXml.AppendLine($"  <cellXfs count=\"{cellXfIndex}\">");
        
        // 默认样式（索引 0）
        stylesXml.AppendLine("    <xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>");
        
        // 其他样式
        foreach (var kvp in sortedStyles)
        {
            if (kvp.Key == 0) continue;
            
            var style = kvp.Value;
            int numFmtIdValue = 0; // 默认 General
            int fillIdValue = 0; // 默认 none
            
            if (style.NumberFormatOjb != null &&
                formatCodeToNumFmtId.TryGetValue(style.NumberFormatOjb.FormatCode, out int mappedNumFmt))
            {
                numFmtIdValue = mappedNumFmt;
            }
            
            if (style.Interior != null)
            {
                var fillKey = FillStyleHelper.CreateFillStyleKey(style.Interior);
                if (!fillKey.IsEmpty && fills.ContainsKey(fillKey))
                {
                    fillIdValue = fills[fillKey];
                }
            }
            
            // 获取字体 ID
            int fontIdValue = 0; // 默认字体
            if (style.Font != null)
            {
                string fontKey = GetFontKey(style.Font);
                if (fontKeyToIndex.TryGetValue(fontKey, out int fontId))
                {
                    fontIdValue = fontId;
                }
            }
            
            int borderIdValue = 0;
            string borderKey = BorderStyleXmlHelper.GetBorderKey(style.Borders);
            if (!string.IsNullOrEmpty(borderKey) && borderKeyToIndex.TryGetValue(borderKey, out int bid))
                borderIdValue = bid;

            // 构建 apply 属性
            var applyAttributes = new List<string>();
            if (numFmtIdValue != 0) applyAttributes.Add("applyNumberFormat=\"1\"");
            if (fillIdValue != 0) applyAttributes.Add("applyFill=\"1\"");
            if (fontIdValue != 0) applyAttributes.Add("applyFont=\"1\"");
            if (borderIdValue != 0) applyAttributes.Add("applyBorder=\"1\"");
            string applyStr = applyAttributes.Count > 0 ? " " + string.Join(" ", applyAttributes) : "";

            stylesXml.AppendLine($"    <xf numFmtId=\"{numFmtIdValue}\" fontId=\"{fontIdValue}\" fillId=\"{fillIdValue}\" borderId=\"{borderIdValue}\" xfId=\"0\"{applyStr}/>");
        }
        
        stylesXml.AppendLine("  </cellXfs>");
        
        // 写入 cellStyles（内建样式）
        WriteCellStyles(stylesXml, allStyles, styleIndexToCellXfIndex);
        
        stylesXml.AppendLine("</styleSheet>");
        
        using (var stream = stylesPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(stylesXml.ToString());
        }
        
        return (stylesPart, styleIndexToCellXfIndex);
    }

    /// <summary>
    /// Excel 内建样式的 builtinId 映射
    /// 参考：https://learn.microsoft.com/en-us/previous-versions/office/developer/office-2010/cc296089(v=office.14)
    /// </summary>
    private static readonly Dictionary<string, int> BuiltInStyleIds = new()
    {
        { "Normal", 0 },
        { "Calculation", 22 },
        { "Check Cell", 23 },
        { "Explanatory Text", 24 },
        { "Warning Text", 25 },
        { "Linked Cell", 26 },
        { "Hyperlink", 46 }, // 超链接样式（注意：Excel 标准中没有为 Hyperlink 定义 builtinId，这里使用 46 作为自定义标识）
        { "Output", 27 },
        { "Input", 28 },
        { "Note", 29 },
        { "Good", 30 },
        { "Bad", 31 },
        { "Neutral", 32 },
        { "Heading 1", 1 },
        { "Heading 2", 2 },
        { "Heading 3", 3 },
        { "Heading 4", 4 },
        { "Title", 5 },
        { "20% - Accent1", 6 },
        { "40% - Accent1", 7 },
        { "60% - Accent1", 8 },
        { "Accent1", 9 },
        { "20% - Accent2", 10 },
        { "40% - Accent2", 11 },
        { "60% - Accent2", 12 },
        { "Accent2", 13 },
        { "20% - Accent3", 14 },
        { "40% - Accent3", 15 },
        { "60% - Accent3", 16 },
        { "Accent3", 17 },
        { "20% - Accent4", 18 },
        { "40% - Accent4", 19 },
        { "60% - Accent4", 20 },
        { "Accent4", 21 },
        { "20% - Accent5", 33 },
        { "40% - Accent5", 34 },
        { "60% - Accent5", 35 },
        { "Accent5", 36 },
        { "20% - Accent6", 37 },
        { "40% - Accent6", 38 },
        { "60% - Accent6", 39 },
        { "Accent6", 40 },
        { "Comma", 41 },
        { "Comma [0]", 42 },
        { "Currency", 43 },
        { "Currency [0]", 44 },
        { "Percent", 45 }
    };

    private void WriteCellStyles(StringBuilder stylesXml, Dictionary<int, Style> allStyles, Dictionary<int, int> styleIndexToCellXfIndex)
    {
        var cellStyles = new List<(string name, int xfId, int builtinId)>();
        var styles = (Styles)Workbook.Styles;
        bool hasNormalStyle = false;
        
        // 收集所有内建样式
        foreach (var kvp in allStyles)
        {
            int styleIndex = kvp.Key;
            Style style = kvp.Value;
            
            // 检查是否是内建样式
            // if (styles.IsBuiltIn(styleIndex))
            {
                // 获取 builtinId
                if (BuiltInStyleIds.TryGetValue(style.Name, out int builtinId))
                {
                    // Excel 标准 builtinId 范围是 0-45，超出此范围的样式不应该写入 cellStyles
                    // Hyperlink 样式（builtinId=46）不是 Excel 标准内建样式，应该跳过
                    if (builtinId >= 0 && builtinId <= 45)
                    {
                        // 获取对应的 xfId（cellXfs 索引）
                        if (styleIndexToCellXfIndex.TryGetValue(styleIndex, out int xfId))
                        {
                            cellStyles.Add((style.Name, xfId, builtinId));
                            
                            // 检查是否是 Normal 样式（builtinId="0"）
                            if (builtinId == 0)
                            {
                                hasNormalStyle = true;
                            }
                        }
                    }
                }
            }
        }
        
        // 如果没有 Normal 样式，添加默认的 Normal 样式
        // Normal 样式（索引 0）应该总是存在，并且 xfId 应该总是 0（第一个 cellXf）
        if (!hasNormalStyle)
        {
            // Normal 样式总是映射到 cellXfs 的第一个条目（索引 0）
            cellStyles.Add(("Normal", 0, 0));
        }
        
        if (cellStyles.Count > 0)
        {
            stylesXml.AppendLine($"  <cellStyles count=\"{cellStyles.Count}\">");
            
            // 按 builtinId 排序，确保 Normal (0) 在最前面
            foreach (var (name, xfId, builtinId) in cellStyles.OrderBy(cs => cs.builtinId))
            {
                string escapedName = SaveHelper.XmlEscape(name);
                stylesXml.AppendLine($"    <cellStyle name=\"{escapedName}\" xfId=\"{xfId}\" builtinId=\"{builtinId}\"/>");
            }
            
            stylesXml.AppendLine("  </cellStyles>");
        }
    }

    private PackagePart CreateWorkbookRelsPart(Package package, PackagePart workbookPart, PackagePart? sharedStringsPart, PackagePart? stylesPart)
    {
        var workbookRelsUri = new Uri("/xl/_rels/workbook.xml.rels", UriKind.Relative);
        var workbookRelsPart = package.CreatePart(workbookRelsUri, "application/vnd.openxmlformats-package.relationships+xml");
        
        var workbookRelsXml = new StringBuilder();
        workbookRelsXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        workbookRelsXml.AppendLine("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        
        int sheetId = 1;
        foreach (var worksheet in Workbook.Worksheets)
        {
            workbookRelsXml.AppendLine($"  <Relationship Id=\"rId{sheetId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{sheetId}.xml\"/>");
            sheetId++;
        }
        
        if (sharedStringsPart != null)
        {
            workbookRelsXml.AppendLine($"  <Relationship Id=\"rId{sheetId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings\" Target=\"sharedStrings.xml\"/>");
            sheetId++;
        }
        
        if (stylesPart != null)
        {
            workbookRelsXml.AppendLine($"  <Relationship Id=\"rId{sheetId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        }
        
        workbookRelsXml.AppendLine("</Relationships>");
        
        using (var stream = workbookRelsPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(workbookRelsXml.ToString());
        }
        
        return workbookRelsPart;
    }

    private void CreateWorksheets(Package package, PackagePart workbookPart, Dictionary<string, int> sharedStrings, Dictionary<int, int> styleIndexToCellXfIndex, SaveHelper.SaveStyleRegistry styleRegistry)
    {
        int sheetId = 1;
        foreach (var worksheet in Workbook.Worksheets)
        {
            if (worksheet is Worksheet ws)
            {
                var sheetUri = new Uri($"/xl/worksheets/sheet{sheetId}.xml", UriKind.Relative);
                var sheetPart = package.CreatePart(sheetUri, "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
                
                // 收集超链接并创建关系
                var hyperlinkRelationships = CreateWorksheetHyperlinkRelationships(package, sheetPart, ws, sheetId);
                
                var writer = new WorksheetXlsxWriter(ws, sharedStrings, styleRegistry);
                writer.SetHyperlinkRelationships(hyperlinkRelationships);
                writer.SetStyleIndexMapping(styleIndexToCellXfIndex);
                writer.Write(sheetPart);
            }
            sheetId++;
        }
    }

    /// <summary>
    /// 创建工作表的超链接关系文件（_rels/sheet{sheetId}.xml.rels）
    /// 并返回超链接地址到关系 ID 的映射，供 WorksheetXlsxWriter 使用
    /// </summary>
    private Dictionary<string, string> CreateWorksheetHyperlinkRelationships(Package _, PackagePart sheetPart, Worksheet worksheet, int __)
    {
        var hyperlinkRelationships = new Dictionary<string, string>(StringComparer.Ordinal);
        IEnumerator<(int, int, int, int, IHyperlink)> en =
            worksheet.HyperlinkRangeModel.Query(1, 1, worksheet.MaxRowCount, worksheet.MaxColumnCount);
        while (en.MoveNext())
        {
            var (_, _, _, _, hl) = en.Current;
            if (hl == null || string.IsNullOrEmpty(hl.Address))
                continue;

            string addr = hl.Address;
            if (hyperlinkRelationships.ContainsKey(addr))
                continue;

            if (!Uri.TryCreate(addr, UriKind.Absolute, out Uri? uri))
                continue;

            string scheme = uri.Scheme;
            if (scheme != Uri.UriSchemeHttp && scheme != Uri.UriSchemeHttps && scheme != Uri.UriSchemeMailto)
                continue;

            var rel = sheetPart.CreateRelationship(
                uri,
                TargetMode.External,
                "http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink");
            hyperlinkRelationships[addr] = rel.Id;
        }

        return hyperlinkRelationships;
    }

    private void CreateContentTypesPart(Package package, PackagePart? sharedStringsPart, PackagePart? stylesPart)
    {
        var contentTypeUri = new Uri("/[Content_Types].xml", UriKind.Relative);
        
        // Package 在创建其他 Part 时可能会自动创建 [Content_Types].xml
        // 如果已存在则先删除，然后创建新的（确保只有一个）
        PackagePart contentTypePart;
        if (package.PartExists(contentTypeUri))
        {
            package.DeletePart(contentTypeUri);
        }
        
        contentTypePart = package.CreatePart(contentTypeUri, "application/vnd.openxmlformats-package.content-types+xml");
        
        var contentTypeXml = new StringBuilder();
        contentTypeXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        contentTypeXml.AppendLine("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        contentTypeXml.AppendLine("  <Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        contentTypeXml.AppendLine("  <Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        contentTypeXml.AppendLine("  <Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        
        if (sharedStringsPart != null)
        {
            contentTypeXml.AppendLine("  <Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml\"/>");
        }
        
        if (stylesPart != null)
        {
            contentTypeXml.AppendLine("  <Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        }
        
        int sheetCount = Workbook.Worksheets.Count();
        for (int i = 1; i <= sheetCount; i++)
        {
            contentTypeXml.AppendLine($"  <Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }
        
        contentTypeXml.AppendLine("</Types>");
        
        using (var stream = contentTypePart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(contentTypeXml.ToString());
        }
    }

    private void CreateRootRelsPart(Package package)
    {
        var relsUri = new Uri("/_rels/.rels", UriKind.Relative);
        var relsPart = package.CreatePart(relsUri, "application/vnd.openxmlformats-package.relationships+xml");
        
        var relsXml = new StringBuilder();
        relsXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        relsXml.AppendLine("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        relsXml.AppendLine("  <Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>");
        relsXml.AppendLine("</Relationships>");
        
        using (var stream = relsPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(relsXml.ToString());
        }
    }
    
    /// <summary>
    /// 获取字体的唯一键（用于比较和去重）
    /// </summary>
    private static string GetFontKey(IFont font)
    {
        if (font == null)
        {
            return "default";
        }

        // 处理 Color? 类型，避免直接访问 R/G/B 属性
        int r = 0, g = 0, b = 0;
        if (font.Color.HasValue)
        {
            r = font.Color.Value.R;
            g = font.Color.Value.G;
            b = font.Color.Value.B;
        }

        // 处理 Size? 类型，避免直接格式化 null
        float size = font.Size ?? 11f;

        return $"{r},{g},{b}|{font.Bold}|{font.Italic}|{font.Underline}|{size:F2}";
    }
    
    /// <summary>
    /// 写入字体 XML
    /// </summary>
    private static void WriteFont(StringBuilder xml, IFont font)
    {
        xml.AppendLine("    <font>");
        
        // 字体大小
        if (font.Size > 0)
        {
            xml.AppendLine($"      <sz val=\"{font.Size}\"/>");
        }
        else
        {
            xml.AppendLine("      <sz val=\"11\"/>"); // 默认大小
        }
        
        // 字体颜色
        if (font.Color.HasValue && font.Color.Value != Color.Empty)
        {
            var color = font.Color.Value;
            xml.AppendLine($"      <color rgb=\"{color.R:X2}{color.G:X2}{color.B:X2}\"/>");
        }
        else
        {
            xml.AppendLine("      <color theme=\"1\"/>"); // 默认主题色
        }
        
        // 字体名称（默认 Calibri）
        xml.AppendLine("      <name val=\"Calibri\"/>");
        
        // 字体族（默认 2 = Swiss）
        xml.AppendLine("      <family val=\"2\"/>");
        
        // 字体方案（默认 minor）
        xml.AppendLine("      <scheme val=\"minor\"/>");
        
        // 粗体
        if (font.Bold is not null)
        {
            xml.AppendLine("      <b/>");
        }
        
        // 斜体
        if (font.Italic is not null)
        {
            xml.AppendLine("      <i/>");
        }
        
        // 下划线
        if (font.Underline is not null)
        {
            xml.AppendLine("      <u/>");
        }
        
        xml.AppendLine("    </font>");
    }
}

