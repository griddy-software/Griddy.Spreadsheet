using System.Text;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// Worksheet XML 格式写入器
/// </summary>
internal class WorksheetXmlWriter
{
    private readonly Worksheet _worksheet;

    public WorksheetXmlWriter(Worksheet worksheet)
    {
        _worksheet = worksheet;
    }

    public void Write(StringBuilder xml)
    {
        string sheetName = SaveHelper.XmlEscape(_worksheet.Name);
        xml.AppendLine($"  <Worksheet ss:Name=\"{sheetName}\">");
        
        // 写入列宽
        WriteColumnWidths(xml);
        
        xml.AppendLine("    <Table>");
        
        var usedCells = SaveHelper.GetUsedCells(_worksheet).OrderBy(c => c.Row).ThenBy(c => c.Column).ToList();
        
        // 获取所有有自定义行高的行
        var rowHeights = _worksheet.RowHeightModel.GetValues(0, _worksheet.MaxRowCount - 1)
            .Where(rh =>
            {
                double? height = rh.Item3;
                return height.HasValue && Math.Abs(height.Value - (float)UnitConverter.DefaultRowHeightPoints) > 0.01;
            })
            .Select(rh =>
            {
                double? height = rh.Item3;
                return (rh.Item1, rh.Item2, height!.Value);
            })
            .ToList();
        
        // 合并有数据的行和有自定义行高的行
        var allRows = new HashSet<int>();
        foreach (var cell in usedCells)
        {
            allRows.Add(cell.Row);
        }
        foreach (var (startRow, endRow, _) in rowHeights)
        {
            for (int row = startRow; row <= endRow; row++)
            {
                allRows.Add(row);
            }
        }
        
        if (allRows.Count > 0 || usedCells.Count > 0)
        {
            var sortedRows = allRows.OrderBy(r => r).ToList();
            var cellIndex = 0;
            
            foreach (var rowIndex in sortedRows)
            {
                // 检查是否有自定义行高
                double? rowHeight = _worksheet.RowHeightModel.GetValue(rowIndex);
                bool hasCustomHeight = rowHeight.HasValue && Math.Abs(rowHeight.Value - (float)UnitConverter.DefaultRowHeightPoints) > 0.01;
                
                // 写入行开始标签
                if (hasCustomHeight)
                {
                    xml.AppendLine($"      <Row ss:Index=\"{rowIndex + 1}\" ss:Height=\"{rowHeight!.Value:F2}\">");
                }
                else
                {
                    xml.AppendLine($"      <Row ss:Index=\"{rowIndex + 1}\">");
                }
                
                // 写入该行的所有单元格
                while (cellIndex < usedCells.Count)
                {
                    var cell = usedCells[cellIndex];
                    if (cell.Row > rowIndex)
                    {
                        break; // 已经处理完这一行的所有单元格
                    }
                    if (cell.Row == rowIndex)
                    {
                        xml.Append("        <Cell");
                        if (cell.Column > 0)
                        {
                            xml.Append($" ss:Index=\"{cell.Column + 1}\"");
                        }
                        
                        // 检查是否是合并单元格的左上角
                        var mergedCell = _worksheet.MergedCellsModel.GetMergedCell(cell.Row, cell.Column);
                        if (mergedCell != null && _worksheet.MergedCellsModel.IsTopLeftCell(cell.Row, cell.Column))
                        {
                            int mergeAcross = mergedCell.EndColumn - mergedCell.StartColumn;
                            int mergeDown = mergedCell.EndRow - mergedCell.StartRow;
                            if (mergeAcross > 0)
                            {
                                xml.Append($" ss:MergeAcross=\"{mergeAcross}\"");
                            }
                            if (mergeDown > 0)
                            {
                                xml.Append($" ss:MergeDown=\"{mergeDown}\"");
                            }
                        }
                        
                        xml.Append(">");
                        
                        if (!string.IsNullOrEmpty(cell.Formula))
                        {
                            xml.Append($"<Formula>={SaveHelper.XmlEscape(cell.Formula)}</Formula>");
                            if (cell.Value is double || cell.Value is int || cell.Value is decimal || cell.Value is float)
                            {
                                xml.Append($"<Data ss:Type=\"Number\">{cell.Value}</Data>");
                            }
                            else
                            {
                                xml.Append($"<Data ss:Type=\"String\">{SaveHelper.XmlEscape(cell.Value?.ToString() ?? "")}</Data>");
                            }
                        }
                        else if (cell.Value is double || cell.Value is int || cell.Value is decimal || cell.Value is float)
                        {
                            xml.Append($"<Data ss:Type=\"Number\">{cell.Value}</Data>");
                        }
                        else
                        {
                            xml.Append($"<Data ss:Type=\"String\">{SaveHelper.XmlEscape(cell.Value?.ToString() ?? "")}</Data>");
                        }
                        
                        xml.AppendLine("</Cell>");
                        cellIndex++;
                    }
                    else
                    {
                        cellIndex++;
                    }
                }
                
                // 关闭行标签
                xml.AppendLine("      </Row>");
            }
        }
        
        xml.AppendLine("    </Table>");
        xml.AppendLine("  </Worksheet>");
    }

    private void WriteColumnWidths(StringBuilder xml)
    {
        // 获取所有有自定义列宽的列
        var columnWidths = _worksheet.ColumnWidthModel.GetValues(0, _worksheet.MaxColumnCount - 1).ToList();
        
        if (columnWidths.Count > 0)
        {
            foreach (var columnWidth in columnWidths)
            {
                int startCol = columnWidth.Item1;
                int endCol = columnWidth.Item2;
                double? width = columnWidth.Item3;
                
                if (width.HasValue)
                {
                    // XML Spreadsheet 格式中，列宽单位是点（points）
                    // 需要将字符宽度转换为点
                    double widthInPoints = UnitConverter.CharacterWidthToPoints(width.Value);
                    
                    if (startCol == endCol)
                    {
                        xml.AppendLine($"    <Column ss:Index=\"{startCol + 1}\" ss:Width=\"{widthInPoints:F2}\"/>");
                    }
                    else
                    {
                        xml.AppendLine($"    <Column ss:Index=\"{startCol + 1}\" ss:Span=\"{endCol - startCol}\" ss:Width=\"{widthInPoints:F2}\"/>");
                    }
                }
            }
        }
    }
}

