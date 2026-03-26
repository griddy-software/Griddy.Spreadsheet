using System.Collections.Generic;
using System.Drawing;
using System.IO.Packaging;
using System.Text;
using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Worksheet XLSX 格式写入器
/// </summary>
internal class WorksheetXlsxWriter
{
    private readonly Worksheet _worksheet;
    private readonly Dictionary<string, int> _sharedStrings;
    private readonly SaveHelper.SaveStyleRegistry _styleRegistry;
    private Dictionary<string, string>? _hyperlinkRelationships;
    private Dictionary<int, int>? _styleIndexToCellXfIndex;

    public WorksheetXlsxWriter(Worksheet worksheet, Dictionary<string, int> sharedStrings, SaveHelper.SaveStyleRegistry styleRegistry)
    {
        _worksheet = worksheet;
        _sharedStrings = sharedStrings;
        _styleRegistry = styleRegistry;
    }

    public void Write(PackagePart part)
    {
        var xml = new StringBuilder();
        
        WriteWorksheetHeader(xml);
        WriteSheetData(xml);
        WriteWorksheetFooter(xml);  // 关闭 </sheetData>
        WriteHyperlinks(xml);  // 与 sheetData 同级
        WriteColumnWidths(xml);
        WriteMergedCells(xml);
        WriteWorksheetEnd(xml);  // 关闭 </worksheet>
        
        using (var stream = part.GetStream(FileMode.Create))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
        {
            writer.Write(xml.ToString());
        }
    }

    /// <summary>
    /// 设置超链接关系映射（从超链接地址到关系 ID）
    /// 注意：关系文件本身已经在 CreateWorksheetHyperlinkRelationships 中创建并写入到 package 中了
    /// 这里只是保存映射，用于在 WriteHyperlinks 中查找关系 ID
    /// </summary>
    public void SetHyperlinkRelationships(Dictionary<string, string> relationships)
    {
        _hyperlinkRelationships = relationships;
    }
    
    /// <summary>
    /// 设置样式索引到 cellXfs 索引的映射
    /// 单元格的 s 属性应该引用 cellXfs 索引，而不是样式池索引
    /// </summary>
    public void SetStyleIndexMapping(Dictionary<int, int> styleIndexToCellXfIndex)
    {
        _styleIndexToCellXfIndex = styleIndexToCellXfIndex;
    }

    private void WriteWorksheetHeader(StringBuilder xml)
    {
        xml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        xml.AppendLine("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        xml.AppendLine("  <sheetData>");
    }

    private void WriteHyperlinks(StringBuilder xml)
    {
        var unique = new Dictionary<(int sr, int sc), IHyperlink>();
        IEnumerator<(int sr, int sc, int er, int ec, IHyperlink hl)> en =
            _worksheet.HyperlinkRangeModel.Query(1, 1, _worksheet.MaxRowCount, _worksheet.MaxColumnCount);
        while (en.MoveNext())
        {
            var (sr, sc, _, _, hl) = en.Current;
            if (hl == null || string.IsNullOrEmpty(hl.Address))
                continue;
            var key = (sr, sc);
            if (!unique.ContainsKey(key))
                unique[key] = hl;
        }

        if (unique.Count == 0)
            return;

        xml.AppendLine("  <hyperlinks>");
        foreach (var hyperlink in unique.Values)
        {
            var range = hyperlink.Range;
            string cellRef = SaveHelper.GetCellReference(range.StartRow, range.StartColumn);
            if (range.StartRow != range.EndRow || range.StartColumn != range.EndColumn)
            {
                string endRef = SaveHelper.GetCellReference(range.EndRow, range.EndColumn);
                cellRef = $"{cellRef}:{endRef}";
            }

            string address = hyperlink.Address;
            if (_hyperlinkRelationships != null &&
                _hyperlinkRelationships.TryGetValue(address, out string? relId))
            {
                xml.AppendLine($"    <hyperlink ref=\"{cellRef}\" r:id=\"{relId}\"/>");
            }
            else
            {
                xml.AppendLine($"    <hyperlink ref=\"{cellRef}\" location=\"{SaveHelper.XmlEscape(address)}\"/>");
            }
        }

        xml.AppendLine("  </hyperlinks>");
    }

    private void WriteWorksheetFooter(StringBuilder xml)
    {
        xml.AppendLine("  </sheetData>");
    }

    private void WriteWorksheetEnd(StringBuilder xml)
    {
        xml.AppendLine("</worksheet>");
    }

    private void WriteSheetData(StringBuilder xml)
    {
        var usedCells = SaveHelper.GetUsedCells(_worksheet, _styleRegistry).OrderBy(c => c.Row).ThenBy(c => c.Column).ToList();
        var rowsToWrite = CollectRowsToWrite(usedCells);
        
        if (rowsToWrite.Count > 0 || usedCells.Count > 0)
        {
            WriteRows(xml, rowsToWrite, usedCells);
        }
    }

    private List<int> CollectRowsToWrite(List<CellData> usedCells)
    {
        var allRows = new HashSet<int>();
        
        // 收集有数据的行
        foreach (var cell in usedCells)
        {
            allRows.Add(cell.Row);
        }
        
        // 收集有自定义行高的行
        var rowHeights = _worksheet.RowHeightModel.GetValues(0, _worksheet.MaxRowCount - 1)
            .Where(rh =>
            {
                double? height = rh.Item3;
                return height.HasValue && Math.Abs(height.Value - UnitConverter.DefaultRowHeightPoints) > 0.01;
            })
            .Select(rh =>
            {
                double? height = rh.Item3;
                return (rh.Item1, rh.Item2, height!.Value);
            })
            .ToList();
        
        foreach (var (startRow, endRow, _) in rowHeights)
        {
            for (int row = startRow; row <= endRow; row++)
            {
                allRows.Add(row);
            }
        }
        
        return allRows.OrderBy(r => r).ToList();
    }

    private void WriteRows(StringBuilder xml, List<int> sortedRows, List<CellData> usedCells)
    {
        int cellIndex = 0;
        int lastWrittenRow = -1;
        
        foreach (var rowIndex in sortedRows)
        {
            // 填充中间的空行
            FillGapRows(xml, lastWrittenRow, rowIndex);
            
            // 写入当前行
            WriteRow(xml, rowIndex, usedCells, ref cellIndex);
            
            lastWrittenRow = rowIndex;
        }
    }

    private void FillGapRows(StringBuilder xml, int lastWrittenRow, int currentRow)
    {
        if (lastWrittenRow >= 0 && currentRow > lastWrittenRow + 1)
        {
            for (int fillRow = lastWrittenRow + 1; fillRow < currentRow; fillRow++)
            {
                WriteEmptyRow(xml, fillRow);
            }
        }
    }

    private void WriteEmptyRow(StringBuilder xml, int rowIndex)
    {
        double? rowHeight = _worksheet.RowHeightModel.GetValue(rowIndex);
        bool hasCustomHeight = rowHeight.HasValue && 
                              Math.Abs(rowHeight.Value - (float)UnitConverter.DefaultRowHeightPoints) > 0.01;
        
        if (hasCustomHeight)
        {
            xml.AppendLine($"    <row r=\"{rowIndex}\" ht=\"{rowHeight!.Value:F2}\" customHeight=\"1\" spans=\"1:16384\">");
        }
        else
        {
            xml.AppendLine($"    <row r=\"{rowIndex}\" spans=\"1:16384\">");
        }
        xml.AppendLine("    </row>");
    }

    private void WriteRow(StringBuilder xml, int rowIndex, List<CellData> usedCells, ref int cellIndex)
    {
        var rowCells = GetRowCells(usedCells, rowIndex, ref cellIndex);
        var spans = CalculateRowSpans(rowCells);
        var rowHeight = GetRowHeight(rowIndex);
        
        WriteRowStartTag(xml, rowIndex, rowHeight, spans);
        WriteRowCells(xml, rowCells);
        WriteRowEndTag(xml);
    }

    private List<CellData> GetRowCells(List<CellData> usedCells, int rowIndex, ref int cellIndex)
    {
        var rowCells = new List<CellData>();
        
        while (cellIndex < usedCells.Count)
        {
            var cell = usedCells[cellIndex];
            if (cell.Row > rowIndex)
            {
                break;
            }
            if (cell.Row == rowIndex)
            {
                rowCells.Add(cell);
            }
            cellIndex++;
        }
        
        return rowCells;
    }

    private string CalculateRowSpans(List<CellData> rowCells)
    {
        if (rowCells.Count == 0)
        {
            return " spans=\"1:16384\"";
        }
        
        int minCol = rowCells.Min(c => c.Column);
        int maxCol = rowCells.Max(c => c.Column);
        return $" spans=\"{minCol}:{maxCol}\"";
    }

    private (double? height, bool hasCustomHeight) GetRowHeight(int rowIndex)
    {
        double? rowHeight = _worksheet.RowHeightModel.GetValue(rowIndex);
        bool hasCustomHeight = rowHeight.HasValue && 
                              rowHeight.Value > 0 &&
                              Math.Abs(rowHeight.Value - (float)UnitConverter.DefaultRowHeightPoints) > 0.01;
        return (rowHeight, hasCustomHeight);
    }

    private void WriteRowStartTag(StringBuilder xml, int rowIndex, (double? height, bool hasCustomHeight) rowHeight, string spans)
    {
        if (rowHeight.hasCustomHeight)
        {
            xml.AppendLine($"    <row r=\"{rowIndex}\" ht=\"{rowHeight.height!.Value:F2}\" customHeight=\"1\"{spans}>");
        }
        else
        {
            xml.AppendLine($"    <row r=\"{rowIndex}\"{spans}>");
        }
    }

    private void WriteRowCells(StringBuilder xml, List<CellData> rowCells)
    {
        foreach (var cell in rowCells)
        {
            WriteCell(xml, cell);
        }
    }

    private void WriteRowEndTag(StringBuilder xml)
                    {
                        xml.AppendLine("    </row>");
                }
                
    private void WriteCell(StringBuilder xml, CellData cell)
    {
        string cellRef = SaveHelper.GetCellReference(cell.Row, cell.Column);
        xml.Append($"      <c r=\"{cellRef}\"");
        
        // 添加样式索引（需要转换为 cellXfs 索引）
        if (cell.StyleIndex.HasValue && _styleIndexToCellXfIndex != null)
        {
            // 将样式池索引转换为 cellXfs 索引
            if (_styleIndexToCellXfIndex.TryGetValue(cell.StyleIndex.Value, out int cellXfIndex))
            {
                xml.Append($" s=\"{cellXfIndex}\"");
            }
        }
        
        // 写入单元格内容
                if (!string.IsNullOrEmpty(cell.Formula))
                {
            WriteCellWithFormula(xml, cell);
        }
        else
        {
            WriteCellWithValue(xml, cell);
        }
        
        xml.AppendLine("</c>");
    }

    private void WriteCellWithFormula(StringBuilder xml, CellData cell)
    {
        // 确定值的类型，以便在 <c> 标签上设置 t 属性
        bool isStringValue = cell.Value != null && 
                            !(cell.Value is double || cell.Value is int || cell.Value is decimal || cell.Value is float);
        
        if (isStringValue)
        {
            string strValue = cell.Value.ToString() ?? "";
            if (_sharedStrings.ContainsKey(strValue))
            {
                xml.Append(" t=\"s\"");
            }
        }
        
                    xml.Append(">");
                    xml.Append($"<f>{SaveHelper.XmlEscape(cell.Formula)}</f>");
        
        // 写入公式的计算结果值
        if (cell.Value != null)
        {
            WriteCellValue(xml, cell.Value);
        }
    }

    private void WriteCellWithValue(StringBuilder xml, CellData cell)
    {
        // 如果有富文本，使用富文本格式
        if (cell.RichText != null && !cell.RichText.IsEmpty)
        {
            xml.Append(" t=\"inlineStr\">");
            WriteRichText(xml, cell.RichText);
            return;
        }
        
        // 如果有超链接但没有 value，使用超链接的显示文本作为 value
        if (cell.HasHyperlink && cell.Value == null && string.IsNullOrEmpty(cell.Formula))
        {
            string textToDisplay = cell.HyperlinkTextToDisplay ?? cell.HyperlinkAddress ?? "";
            if (!string.IsNullOrEmpty(textToDisplay))
            {
                // 使用共享字符串
                if (_sharedStrings.TryGetValue(textToDisplay, out int stringIndex))
                {
                    xml.Append(" t=\"s\">");
                    xml.Append($"<v>{stringIndex}</v>");
                }
                else
                {
                    // 如果不在共享字符串中，使用内联字符串
                    xml.Append(" t=\"inlineStr\">");
                    xml.Append($"<is><t>{SaveHelper.XmlEscape(textToDisplay)}</t></is>");
                }
            }
            else
            {
                // 如果没有显示文本，只写入 <c> 标签，不写入 <v> 标签
                xml.Append(">");
            }
            return;
        }
        
                    if (cell.Value is double || cell.Value is int || cell.Value is decimal || cell.Value is float)
                    {
                        xml.Append(">");
                        xml.Append($"<v>{cell.Value}</v>");
                    }
                    else
                    {
                        string strValue = cell.Value?.ToString() ?? "";
                        if (_sharedStrings.ContainsKey(strValue))
                        {
                            xml.Append(" t=\"s\">");
                            xml.Append($"<v>{_sharedStrings[strValue]}</v>");
                        }
                        else
                        {
                            xml.Append(" t=\"inlineStr\">");
                            xml.Append($"<is><t>{SaveHelper.XmlEscape(strValue)}</t></is>");
                        }
                    }
                }
                
    /// <summary>
    /// 写入富文本（使用 <is> 和 <r> 元素）
    /// </summary>
    private void WriteRichText(StringBuilder xml, RichText richText)
    {
        xml.Append("<is>");
        
        foreach (var run in richText.Runs)
        {
            xml.Append("<r>");
            
            // 写入字体属性（rPr）
            if (run.Font != null)
            {
                WriteRunProperties(xml, run.Font);
            }
            
            // 写入文本内容
            xml.Append($"<t>{SaveHelper.XmlEscape(run.Text)}</t>");
            
            xml.Append("</r>");
        }
        
        xml.Append("</is>");
    }
    
    /// <summary>
    /// 写入文本片段的字体属性（rPr）
    /// </summary>
    private void WriteRunProperties(StringBuilder xml, IFont font)
    {
        xml.Append("<rPr>");
        
        // 字体大小
        if (font.Size > 0)
        {
            xml.Append($"<sz val=\"{font.Size}\"/>");
        }
        
        // 字体颜色
        if (font.Color.HasValue && font.Color.Value != System.Drawing.Color.Empty)
        {
            var color = font.Color.Value;
            xml.Append($"<color rgb=\"FF{color.R:X2}{color.G:X2}{color.B:X2}\"/>");
        }
        
        // 粗体
        if (font.Bold is not null)
        {
            xml.Append("<b/>");
        }
        
        // 斜体
        if (font.Italic is not null)
        {
            xml.Append("<i/>");
        }
        
        // 下划线
        if (font.Underline is not null)
        {
            xml.Append("<u/>");
        }
        
        xml.Append("</rPr>");
    }

    private void WriteCellValue(StringBuilder xml, object? value)
    {
        if (value is double || value is int || value is decimal || value is float)
        {
            xml.Append($"<v>{value}</v>");
        }
        else
        {
            string strValue = value.ToString() ?? "";
            if (_sharedStrings.ContainsKey(strValue))
            {
                xml.Append($"<v>{_sharedStrings[strValue]}</v>");
            }
            else
            {
                // 如果不在共享字符串中，使用内联字符串（但这种情况不应该发生）
                xml.Append("<v>0</v>");
            }
        }
    }

    private void WriteColumnWidths(StringBuilder xml)
    {
        // 获取所有有自定义列宽的列
        var columnWidths = _worksheet.ColumnWidthModel.GetValues(0, _worksheet.MaxColumnCount - 1).ToList();
        
        if (columnWidths.Count > 0)
        {
            xml.AppendLine("  <cols>");
            
            foreach (var columnWidth in columnWidths)
            {
                int startCol = columnWidth.Item1;
                int endCol = columnWidth.Item2;
                double? width = columnWidth.Item3;
                
                if (width.HasValue)
                {
                    // Excel 列宽单位：字符宽度（character width）
                    // 需要转换为 Excel 的列宽单位（基于最大数字字符宽度）
                    // Excel 列宽 = (字符宽度 * 7 + 5) / 7 * 256 / 256
                    // 简化：直接使用字符宽度，Excel 会自动处理
                    double excelWidth = width.Value;
                    
                    xml.AppendLine($"    <col min=\"{startCol}\" max=\"{endCol}\" width=\"{excelWidth:F2}\" customWidth=\"1\"/>");
                }
            }
            
            xml.AppendLine("  </cols>");
        }
    }

    private void WriteMergedCells(StringBuilder xml)
    {
        var mergedCells = _worksheet.MergedCellsModel.GetAllMergedCells().ToList();
        
        if (mergedCells.Count > 0)
        {
            xml.AppendLine($"  <mergeCells count=\"{mergedCells.Count}\">");
            
            foreach (var mergedCell in mergedCells)
            {
                string startRef = SaveHelper.GetCellReference(mergedCell.StartRow, mergedCell.StartColumn);
                string endRef = SaveHelper.GetCellReference(mergedCell.EndRow, mergedCell.EndColumn);
                xml.AppendLine($"    <mergeCell ref=\"{startRef}:{endRef}\"/>");
            }
            
            xml.AppendLine("  </mergeCells>");
        }
    }
}

