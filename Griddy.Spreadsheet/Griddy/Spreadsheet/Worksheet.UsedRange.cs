using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet;

partial class Worksheet
{
    private IRange GetUsedRange()
    {
        throw new NotImplementedException();
        // if (!TryGetUsedRangeBounds(out int minRow, out int minCol, out int maxRow, out int maxCol))
        //     return new Range(this, 1, 1, 1, 1);
        // return new Range(this, minRow, minCol, maxRow, maxCol);
    }

    /// <summary>
    /// 与 Excel <c>UsedRange</c> 一致：包住值、公式、显示文本、合并区域、超链接的最小矩形。
    /// 工作表无任何上述内容时返回 <c>false</c>，并将边界置为 (1,1)-(1,1)。
    /// </summary>
    internal bool TryGetUsedRangeBounds(out int minRow, out int minCol, out int maxRow, out int maxCol)
    {
        var rMin = int.MaxValue;
        var cMin = int.MaxValue;
        var rMax = int.MinValue;
        var cMax = int.MinValue;

        void Consider(int r, int c)
        {
            if (r < rMin) rMin = r;
            if (c < cMin) cMin = c;
            if (r > rMax) rMax = r;
            if (c > cMax) cMax = c;
        }

        void ConsiderRect(int sr, int sc, int er, int ec)
        {
            Consider(sr, sc);
            Consider(er, ec);
        }

        if (ValueSheetModel is DefaultSheetModel<object> vm)
        {
            foreach (var e in vm.EnumerateCellEntries())
                Consider(e.row, e.col);
        }

        if (FormulaSheetModel is DefaultSheetModel<string> fm)
        {
            foreach (var e in fm.EnumerateCellEntries())
                Consider(e.row, e.col);
        }

        if (TextSheetModel is DefaultSheetModel<string> tm)
        {
            foreach (var e in tm.EnumerateCellEntries())
                Consider(e.row, e.col);
        }

        if (HyperlinkRangeModel is DefaultSheetRangeModel<IHyperlink> hrm)
        {
            var ua = hrm.UsedAreaBounds;
            if (ua.HasValue)
                ConsiderRect(ua.Value.startRow, ua.Value.startCol, ua.Value.endRow, ua.Value.endCol);
        }

        foreach (var mr in MergedCellsModel.GetAllMergedCells())
            ConsiderRect(mr.StartRow, mr.StartColumn, mr.EndRow, mr.EndColumn);

        if (rMax == int.MinValue)
        {
            minRow = minCol = maxRow = maxCol = 1;
            return false;
        }

        minRow = rMin;
        minCol = cMin;
        maxRow = rMax;
        maxCol = cMax;
        return true;
    }

    /// <summary>Excel Ctrl+End：已使用区域右下角；若无数据则为 (1,1)。</summary>
    internal void GetLastUsedCellAddress(out int row, out int col)
    {
        if (TryGetUsedRangeBounds(out _, out _, out int maxRow, out int maxCol))
        {
            row = maxRow;
            col = maxCol;
        }
        else
        {
            row = 1;
            col = 1;
        }
    }
}
