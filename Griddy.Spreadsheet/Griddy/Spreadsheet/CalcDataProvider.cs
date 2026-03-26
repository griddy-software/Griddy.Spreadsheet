using System.Collections.Generic;
using Griddy.CalcEngine;

namespace Griddy.Spreadsheet;

internal class CalcDataProvider : ICalcDataProvider
{
    internal IWorkbook Workbook { get; set; }

    internal IWorksheet Worksheet => Workbook.Worksheets[0];

    private readonly Stack<ConditionalFormatFrame> _conditionalFormatStack = new();

    private readonly record struct ConditionalFormatFrame(
        Worksheet Worksheet,
        int CurrentRow,
        int CurrentColumn,
        int AnchorRow,
        int AnchorColumn);

    public CalcDataProvider(IWorkbook workbook)
    {
        Workbook = workbook;
    }

    /// <summary>
    /// 条件格式求值时压栈：在求值期间 <see cref="GetValue"/> 按锚点平移相对引用，且从当前工作表解析无表名引用。
    /// 不替换 <see cref="RecursiveDescentEngine.CalcDataProvider"/>，与原有工作簿共用同一实例。
    /// </summary>
    internal void PushConditionalFormatEvaluation(Worksheet worksheet, int row, int column, int anchorRow, int anchorColumn)
    {
        _conditionalFormatStack.Push(new ConditionalFormatFrame(worksheet, row, column, anchorRow, anchorColumn));
    }

    internal void PopConditionalFormatEvaluation()
    {
        if (_conditionalFormatStack.Count > 0)
            _conditionalFormatStack.Pop();
    }

    public object? GetValue(string key)
    {
        if (_conditionalFormatStack.Count > 0)
            return GetValueConditionalFormat(key, _conditionalFormatStack.Peek());

        CellReference cellReference = new CellReference(key);
        return Worksheet.Cells[cellReference.Row, cellReference.Column].Value;
    }

    public void SetValue(string key, object? value)
    {
        if (_conditionalFormatStack.Count > 0)
            return; // 条件格式公式不写回单元格

        CellReference cellReference = new CellReference(key);
        Worksheet.Cells[cellReference.Row, cellReference.Column].Value = value;
    }

    private static object? GetValueConditionalFormat(string key, ConditionalFormatFrame frame)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;

        int colonIndex = key.IndexOf(':', StringComparison.Ordinal);
        if (colonIndex > 0)
        {
            string start = key.Substring(0, colonIndex);
            string end = key.Substring(colonIndex + 1);
            return GetRangeValuesConditionalFormat(start, end, frame);
        }

        return GetSingleValueConditionalFormat(key, frame);
    }

    private static object? GetSingleValueConditionalFormat(string key, ConditionalFormatFrame frame)
    {
        (Worksheet ws, string cellRef) = ResolveWorksheetAndRef(key, frame.Worksheet);
        if (!TryParseCellRef(cellRef, out var cell)) return null;

        int deltaRow = frame.CurrentRow - frame.AnchorRow;
        int deltaCol = frame.CurrentColumn - frame.AnchorColumn;

        int r = cell.Row;
        int c = cell.Column;
        if (!cell.IsRowAbsolute) r += deltaRow;
        if (!cell.IsColumnAbsolute) c += deltaCol;

        if (r < 1 || c < 1) return null;
        return ws.ValueSheetModel.GetValue(r, c);
    }

    private static List<object?> GetRangeValuesConditionalFormat(string startKey, string endKey, ConditionalFormatFrame frame)
    {
        (Worksheet ws1, string startRef) = ResolveWorksheetAndRef(startKey, frame.Worksheet);
        (Worksheet ws2, string endRef) = ResolveWorksheetAndRef(endKey, frame.Worksheet);
        Worksheet ws = ws1;
        if (!ReferenceEquals(ws1, ws2))
            ws = ws1;

        if (!TryParseCellRef(startRef, out var start) || !TryParseCellRef(endRef, out var end))
            return new List<object?>();

        int deltaRow = frame.CurrentRow - frame.AnchorRow;
        int deltaCol = frame.CurrentColumn - frame.AnchorColumn;

        int startRow = start.Row + (start.IsRowAbsolute ? 0 : deltaRow);
        int startCol = start.Column + (start.IsColumnAbsolute ? 0 : deltaCol);
        int endRow = end.Row + (end.IsRowAbsolute ? 0 : deltaRow);
        int endCol = end.Column + (end.IsColumnAbsolute ? 0 : deltaCol);

        if (startRow < 1) startRow = 1;
        if (startCol < 1) startCol = 1;
        if (endRow < 1) endRow = 1;
        if (endCol < 1) endCol = 1;

        int minRow = Math.Min(startRow, endRow);
        int maxRow = Math.Max(startRow, endRow);
        int minCol = Math.Min(startCol, endCol);
        int maxCol = Math.Max(startCol, endCol);

        var values = new List<object?>();
        for (int col = minCol; col <= maxCol; col++)
        {
            for (int row = minRow; row <= maxRow; row++)
            {
                values.Add(ws.ValueSheetModel.GetValue(row, col));
            }
        }
        return values;
    }

    private static (Worksheet ws, string cellRef) ResolveWorksheetAndRef(string key, Worksheet defaultWorksheet)
    {
        int bang = key.IndexOf('!', StringComparison.Ordinal);
        if (bang <= 0) return (defaultWorksheet, key);

        string sheetName = key.Substring(0, bang);
        string cellRef = key.Substring(bang + 1);
        try
        {
            return ((Worksheet)defaultWorksheet.WorksheetCollection[sheetName], cellRef);
        }
        catch
        {
            return (defaultWorksheet, cellRef);
        }
    }

    private readonly record struct ParsedCell(int Row, int Column, bool IsRowAbsolute, bool IsColumnAbsolute);

    private static bool TryParseCellRef(string text, out ParsedCell cell)
    {
        cell = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string s = text.Trim();
        int i = 0;

        bool absCol = false;
        bool absRow = false;

        if (i < s.Length && s[i] == '$')
        {
            absCol = true;
            i++;
        }

        int colStart = i;
        while (i < s.Length && char.IsLetter(s[i])) i++;
        if (i == colStart) return false;
        string colLetters = s.Substring(colStart, i - colStart);

        if (i < s.Length && s[i] == '$')
        {
            absRow = true;
            i++;
        }

        int rowStart = i;
        while (i < s.Length && char.IsDigit(s[i])) i++;
        if (i == rowStart) return false;
        if (i != s.Length) return false;

        if (!int.TryParse(s.Substring(rowStart, i - rowStart), out int row) || row < 1) return false;

        int col = CellReference.ConvertColStringToIndex(colLetters);
        if (col < 1) return false;

        cell = new ParsedCell(row, col, absRow, absCol);
        return true;
    }
}
