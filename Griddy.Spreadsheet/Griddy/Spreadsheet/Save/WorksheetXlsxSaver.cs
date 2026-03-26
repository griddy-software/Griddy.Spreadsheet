using System.IO.Packaging;
using System.Text;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Worksheet XLSX 格式保存器
/// </summary>
internal class WorksheetXlsxSaver : WorksheetSaverBase
{
    public WorksheetXlsxSaver(Worksheet worksheet) : base(worksheet)
    {
    }

    public override void Save(string fileName)
    {
        // // 如果文件名没有扩展名，自动添加 .xlsx 扩展名（兼容 Windows、Linux、Mac）
        // if (string.IsNullOrEmpty(Path.GetExtension(fileName)))
        // {
        //     fileName = fileName + ".xlsx";
        // }
        //
        // using var package = Package.Open(fileName, FileMode.Create, FileAccess.ReadWrite);
        //
        // // 首先，遍历所有单元格，确保所有样式都被添加到 Workbook.Styles
        // // 调用 GetUsedCells 会触发 GetCellStyleIndex，从而将所有样式添加到 Workbook.Styles
        // SaveHelper.GetUsedCells(Worksheet);
        //
        // // 收集共享字符串
        // var sharedStrings = CollectSharedStrings();
        //
        // // 创建共享字符串表
        // PackagePart? sharedStringsPart = CreateSharedStringsPart(package, sharedStrings);
        //
        // // 收集样式
        // var allStyles = new Dictionary<int, Style>();
        // var styles = ((Styles)Worksheet.Workbook.Styles).GetAllStyles();
        // foreach (var kvp in styles)
        // {
        //     allStyles[kvp.Key] = kvp.Value;
        // }
        //
        // // 创建样式表，并获取样式索引到 cellXfs 索引的映射
        // var (stylesPart, styleIndexToCellXfIndex) = CreateStylesPart(package, allStyles);
        //
        // // 创建 workbook
        // var workbookPart = CreateWorkbookPart(package);
        //
        // // 创建 workbook 关系
        // CreateWorkbookRelsPart(package, sharedStringsPart, stylesPart);
        //
        // // 创建工作表
        // var sheetPart = CreateWorksheetPart(package);
        // var writer = new WorksheetXlsxWriter(Worksheet, sharedStrings);
        // writer.SetStyleIndexMapping(styleIndexToCellXfIndex);
        // writer.Write(sheetPart);
        //
        // // 创建 _rels/.rels
        // CreateRootRelsPart(package);
        //
        // // 注意：不需要手动创建 [Content_Types].xml
        // // System.IO.Packaging.Package 会自动创建和管理 [Content_Types].xml
        // // 它会根据所有创建的 Part 自动生成正确的内容类型定义
        throw new NotImplementedException();
    }

    private Dictionary<string, int> CollectSharedStrings()
    {
        var sharedStrings = new Dictionary<string, int>();
        int sharedStringIndex = 0;
        var usedCells = SaveHelper.GetUsedCells(Worksheet);
        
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
                string strValue = cell.Value.ToString() ?? "";
                if (!sharedStrings.ContainsKey(strValue))
                {
                    sharedStrings[strValue] = sharedStringIndex++;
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
        using (var writer = new StreamWriter(stream, Encoding.UTF8))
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
        string sheetName = SaveHelper.XmlEscape(Worksheet.Name);
        workbookXml.AppendLine($"    <sheet name=\"{sheetName}\" sheetId=\"1\" r:id=\"rId1\"/>");
        workbookXml.AppendLine("  </sheets>");
        workbookXml.AppendLine("</workbook>");
        
        using (var stream = workbookPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, Encoding.UTF8))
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
        
        // 写入 fonts（至少需要一个默认字体）
        stylesXml.AppendLine("  <fonts count=\"1\">");
        stylesXml.AppendLine("    <font>");
        stylesXml.AppendLine("      <sz val=\"11\"/>");
        stylesXml.AppendLine("      <color theme=\"1\"/>");
        stylesXml.AppendLine("      <name val=\"Calibri\"/>");
        stylesXml.AppendLine("      <family val=\"2\"/>");
        stylesXml.AppendLine("      <scheme val=\"minor\"/>");
        stylesXml.AppendLine("    </font>");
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
        
        // 写入 borders（至少需要一个默认边框）
        stylesXml.AppendLine("  <borders count=\"1\">");
        stylesXml.AppendLine("    <border>");
        stylesXml.AppendLine("      <left/>");
        stylesXml.AppendLine("      <right/>");
        stylesXml.AppendLine("      <top/>");
        stylesXml.AppendLine("      <bottom/>");
        stylesXml.AppendLine("      <diagonal/>");
        stylesXml.AppendLine("    </border>");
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
        
        int cellXfCount = cellXfIndex; // 至少需要一个默认样式
        
        stylesXml.AppendLine($"  <cellXfs count=\"{cellXfCount}\">");
        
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
            
            // 构建 apply 属性
            var applyAttributes = new List<string>();
            if (numFmtIdValue != 0) applyAttributes.Add("applyNumberFormat=\"1\"");
            if (fillIdValue != 0) applyAttributes.Add("applyFill=\"1\"");
            string applyStr = applyAttributes.Count > 0 ? " " + string.Join(" ", applyAttributes) : "";
            
            stylesXml.AppendLine($"    <xf numFmtId=\"{numFmtIdValue}\" fontId=\"0\" fillId=\"{fillIdValue}\" borderId=\"0\" xfId=\"0\"{applyStr}/>");
        }
        
        stylesXml.AppendLine("  </cellXfs>");
        
        stylesXml.AppendLine("</styleSheet>");
        
        using (var stream = stylesPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, Encoding.UTF8))
        {
            writer.Write(stylesXml.ToString());
        }
        
        return (stylesPart, styleIndexToCellXfIndex);
    }

    private void CreateWorkbookRelsPart(Package package, PackagePart? sharedStringsPart, PackagePart? stylesPart)
    {
        var workbookRelsUri = new Uri("/xl/_rels/workbook.xml.rels", UriKind.Relative);
        var workbookRelsPart = package.CreatePart(workbookRelsUri, "application/vnd.openxmlformats-package.relationships+xml");
        
        var workbookRelsXml = new StringBuilder();
        workbookRelsXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        workbookRelsXml.AppendLine("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        workbookRelsXml.AppendLine("  <Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>");
        
        int relId = 2;
        if (sharedStringsPart != null)
        {
            workbookRelsXml.AppendLine($"  <Relationship Id=\"rId{relId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings\" Target=\"sharedStrings.xml\"/>");
            relId++;
        }
        
        if (stylesPart != null)
        {
            workbookRelsXml.AppendLine($"  <Relationship Id=\"rId{relId}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        }
        
        workbookRelsXml.AppendLine("</Relationships>");
        
        using (var stream = workbookRelsPart.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, Encoding.UTF8))
        {
            writer.Write(workbookRelsXml.ToString());
        }
    }

    private PackagePart CreateWorksheetPart(Package package)
    {
        var sheetUri = new Uri("/xl/worksheets/sheet1.xml", UriKind.Relative);
        return package.CreatePart(sheetUri, "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
    }

    private void CreateContentTypesPart(Package package, PackagePart? sharedStringsPart, PackagePart? stylesPart)
    {
        var contentTypeUri = new Uri("/[Content_Types].xml", UriKind.Relative);
        
        // Package 在创建其他 Part 时可能会自动创建 [Content_Types].xml
        // 如果已存在则先删除，然后创建新的（避免重复）
        if (package.PartExists(contentTypeUri))
        {
            package.DeletePart(contentTypeUri);
        }
        
        var contentTypePart = package.CreatePart(contentTypeUri, "application/vnd.openxmlformats-package.content-types+xml");
        
        var contentTypeXml = new StringBuilder();
        contentTypeXml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        contentTypeXml.AppendLine("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        contentTypeXml.AppendLine("  <Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        contentTypeXml.AppendLine("  <Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        contentTypeXml.AppendLine("  <Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        contentTypeXml.AppendLine("  <Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        if (sharedStringsPart != null)
        {
            contentTypeXml.AppendLine("  <Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml\"/>");
        }
        if (stylesPart != null)
        {
            contentTypeXml.AppendLine("  <Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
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
        using (var writer = new StreamWriter(stream, Encoding.UTF8))
        {
            writer.Write(relsXml.ToString());
        }
    }
}

