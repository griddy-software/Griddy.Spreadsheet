using Griddy.Spreadsheet;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    /// <summary>
    /// When the active cell lies in a rectangular area that contains more than one cell,
    /// Enter/Shift+Enter/Tab/Shift+Tab move the active cell within that area (Excel order:
    /// Enter = column-first down; Tab = row-first right; wrap at edges).
    /// </summary>
    private bool TryGetActiveSelectionAreaBounds(out int sr, out int sc, out int er, out int ec)
    {
        sr = sc = er = ec = 0;
        if (WorkseetUiImpl.Selection.Value is not IRange sel)
            return false;

        int ar = WorksheetImpl.ActiveRowIndex;
        int ac = WorksheetImpl.ActiveColumnIndex;
        foreach (IRange area in sel.Areas)
        {
            if (ar >= area.StartRow && ar <= area.EndRow && ac >= area.StartColumn && ac <= area.EndColumn)
            {
                sr = area.StartRow;
                sc = area.StartColumn;
                er = area.EndRow;
                ec = area.EndColumn;
                return true;
            }
        }

        return false;
    }

    private bool TryMoveWithinMultiCellSelectionDown()
    {
        if (!TryGetActiveSelectionAreaBounds(out int sr, out int sc, out int er, out int ec))
            return false;
        if ((er - sr + 1) * (ec - sc + 1) <= 1)
            return false;

        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        int newR;
        int newC;
        if (r < er)
        {
            newR = r + 1;
            newC = c;
        }
        else if (c < ec)
        {
            newR = sr;
            newC = c + 1;
        }
        else
        {
            newR = sr;
            newC = sc;
        }

        ActivateCellAt(newR, newC);
        ComputeLayoutData();
        RefreshView();
        return true;
    }

    private bool TryMoveWithinMultiCellSelectionUp()
    {
        if (!TryGetActiveSelectionAreaBounds(out int sr, out int sc, out int er, out int ec))
            return false;
        if ((er - sr + 1) * (ec - sc + 1) <= 1)
            return false;

        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        int newR;
        int newC;
        if (r > sr)
        {
            newR = r - 1;
            newC = c;
        }
        else if (c > sc)
        {
            newR = er;
            newC = c - 1;
        }
        else
        {
            newR = er;
            newC = ec;
        }

        ActivateCellAt(newR, newC);
        ComputeLayoutData();
        RefreshView();
        return true;
    }

    private bool TryMoveWithinMultiCellSelectionRight()
    {
        if (!TryGetActiveSelectionAreaBounds(out int sr, out int sc, out int er, out int ec))
            return false;
        if ((er - sr + 1) * (ec - sc + 1) <= 1)
            return false;

        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        int newR;
        int newC;
        if (c < ec)
        {
            newR = r;
            newC = c + 1;
        }
        else if (r < er)
        {
            newR = r + 1;
            newC = sc;
        }
        else
        {
            newR = sr;
            newC = sc;
        }

        ActivateCellAt(newR, newC);
        ComputeLayoutData();
        RefreshView();
        return true;
    }

    private bool TryMoveWithinMultiCellSelectionLeft()
    {
        if (!TryGetActiveSelectionAreaBounds(out int sr, out int sc, out int er, out int ec))
            return false;
        if ((er - sr + 1) * (ec - sc + 1) <= 1)
            return false;

        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        int newR;
        int newC;
        if (c > sc)
        {
            newR = r;
            newC = c - 1;
        }
        else if (r > sr)
        {
            newR = r - 1;
            newC = ec;
        }
        else
        {
            newR = er;
            newC = ec;
        }

        ActivateCellAt(newR, newC);
        ComputeLayoutData();
        RefreshView();
        return true;
    }

    internal void NavigateWorksheetHome()
    {
        ActivateCellAt(1, 1);

        ComputeLayoutData();
        RefreshView();

    }

    internal void NavigateWorksheetEnd()
    {
        WorksheetImpl.GetLastUsedCellAddress(out int row, out int col);
        ActivateCellAt(row, col);
        ComputeLayoutData();

        RefreshView();
    }

    /// <summary>Excel：Ctrl+↑，在当前列中跳到连续数据区域的边缘或下一数据块。</summary>
    internal void MoveRegionEdgeUp()
    {
        JumpToRegionEdgeVertical(-1);
        ComputeLayoutData();
        RefreshView();
    }

    /// <summary>Excel：Ctrl+↓。</summary>
    internal void MoveRegionEdgeDown()
    {
        JumpToRegionEdgeVertical(1);
        ComputeLayoutData();
        RefreshView();
    }

    /// <summary>Excel：Ctrl+←。</summary>
    internal void MoveRegionEdgeLeft()
    {
        JumpToRegionEdgeHorizontal(-1);
        ComputeLayoutData();
        RefreshView();
    }

    /// <summary>Excel：Ctrl+→。</summary>
    internal void MoveRegionEdgeRight()
    {
        JumpToRegionEdgeHorizontal(1);
        ComputeLayoutData();
        RefreshView();
    }

    private void ActivateCellAt(int rowIndex, int columnIndex)
    {
        IMergedCellsModel mergedRegionModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        range ??= new Range(Worksheet, rowIndex, columnIndex);
        WorkseetUiImpl.Selection.StartFeed(range);
        int rowDir = WorksheetImpl.ActiveRowIndex > rowIndex ? -1 : 1;
        int colDir = WorksheetImpl.ActiveColumnIndex > columnIndex ? -1 : 1;
        ScrollToRow(rowIndex, rowDir);
        ScrollToColumn(columnIndex, colDir);
        WorksheetImpl.ActiveRowIndex = rowIndex;
        WorksheetImpl.ActiveColumnIndex = columnIndex;
    }

    private bool IsCellEmpty(int row, int col)
    {
        string? f = WorksheetImpl.FormulaSheetModel.GetValue(row, col);
        if (!string.IsNullOrEmpty(f))
            return false;
        object? v = WorksheetImpl.ValueSheetModel.GetValue(row, col);
        return v is null || (v is string s && s.Length == 0);
    }

    private void JumpToRegionEdgeVertical(int dir)
    {
        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        if (!IsCellEmpty(r, c))
        {
            int r2 = r;
            int next = r + dir;
            while (next >= 1 && next <= Worksheet.MaxRowCount && !IsCellEmpty(next, c))
            {
                r2 = next;
                next += dir;
            }

            if (r2 != r)
            {
                ActivateCellAt(r2, c);
                return;
            }
        }

        int scan = r + dir;
        while (scan >= 1 && scan <= Worksheet.MaxRowCount && IsCellEmpty(scan, c))
            scan += dir;

        if (scan >= 1 && scan <= Worksheet.MaxRowCount && !IsCellEmpty(scan, c))
            ActivateCellAt(scan, c);
        else if (dir < 0)
            ActivateCellAt(1, c);
        else
            ActivateCellAt(Worksheet.MaxRowCount, c);
    }

    private void JumpToRegionEdgeHorizontal(int dir)
    {
        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        if (!IsCellEmpty(r, c))
        {
            int c2 = c;
            int next = c + dir;
            while (next >= 1 && next <= Worksheet.MaxColumnCount && !IsCellEmpty(r, next))
            {
                c2 = next;
                next += dir;
            }

            if (c2 != c)
            {
                ActivateCellAt(r, c2);
                return;
            }
        }

        int scan = c + dir;
        while (scan >= 1 && scan <= Worksheet.MaxColumnCount && IsCellEmpty(r, scan))
            scan += dir;

        if (scan >= 1 && scan <= Worksheet.MaxColumnCount && !IsCellEmpty(r, scan))
            ActivateCellAt(r, scan);
        else if (dir < 0)
            ActivateCellAt(r, 1);
        else
            ActivateCellAt(r, Worksheet.MaxColumnCount);
    }

    internal void MovePageUp()
    {
        FirstVisibleRowScrollTop = 0;
        if (FirstVisibleRow > 1)
        {
            FirstVisibleRow -= 10;
            if (FirstVisibleRow < 1)
            {
                FirstVisibleRow = 1;
            }
            RefreshView();
        }
    }

    internal void MovePageDown()
    {
        FirstVisibleRowScrollTop = 0;
        if (FirstVisibleRow < Worksheet.MaxRowCount)
        {
            FirstVisibleRow += 10;
            if (FirstVisibleRow > Worksheet.MaxRowCount)
            {
                FirstVisibleRow = Worksheet.MaxRowCount;
            }
            ComputeLayoutData();
            RefreshView();
        }
    }

    internal void MovePageLeft()
    {
        FirstVisibleColumnScrollLeft = 0;
        if (FirstVisibleColumn > 1)
        {
            FirstVisibleColumn -= 10;
            if (FirstVisibleColumn < 1)
            {
                FirstVisibleColumn = 1;
            }
            ComputeLayoutData();
            RefreshView();
        }
    }

    internal void MovePageRight()
    {
        FirstVisibleColumnScrollLeft = 0;
        if (FirstVisibleColumn < Worksheet.MaxColumnCount)
        {
            FirstVisibleColumn += 10;
            if (FirstVisibleColumn > Worksheet.MaxColumnCount)
            {
                FirstVisibleColumn = Worksheet.MaxColumnCount;
            }
            ComputeLayoutData();
            RefreshView();
        }
    }

    internal void MoveRight()
    {
        if (TryMoveWithinMultiCellSelectionRight())
            return;

        int rowIndex = WorksheetImpl.ActiveRowIndex;
        int columnIndex = WorksheetImpl.ActiveColumnIndex;
        WorksheetImpl.PreActiveRowIndex = rowIndex;
        WorksheetImpl.PreActiveColumnIndex = columnIndex;

        IMergedCellsModel mergedRegionModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        if (range is not null)
        {
            if (range.EndColumn != Worksheet.MaxColumnCount)
            {
                columnIndex = range.EndColumn + 1;
            }
        }
        else
        {
            columnIndex = Math.Min(++columnIndex, Worksheet.MaxColumnCount);
        }

        if (columnIndex == WorksheetImpl.PreActiveColumnIndex)
        {
            return;
        }

        range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        range ??= new Range(Worksheet, rowIndex, columnIndex);

        // StartFeed establishes _startRange; Feed() requires it and is for drag/extend after StartFeed.
        this.WorkseetUiImpl.Selection.StartFeed(range);
        ScrollToColumn(columnIndex, 1);
        RefreshView();
        WorksheetImpl.ActiveRowIndex = rowIndex;
        WorksheetImpl.ActiveColumnIndex = columnIndex;
    }

    internal void MoveLeft()
    {
        if (TryMoveWithinMultiCellSelectionLeft())
            return;

        int rowIndex = WorksheetImpl.ActiveRowIndex;
        int columnIndex = WorksheetImpl.ActiveColumnIndex;
        WorksheetImpl.PreActiveRowIndex = rowIndex;
        WorksheetImpl.PreActiveColumnIndex = columnIndex;

        IMergedCellsModel mergedRegionModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        if (range is not null)
        {
            if (range.StartColumn != 1)
            {
                columnIndex = range.StartColumn - 1;
            }
        }
        else
        {
            columnIndex = Math.Max(--columnIndex, 1);
        }

        if (columnIndex == WorksheetImpl.PreActiveColumnIndex)
        {
            return;
        }

        range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex) ?? new Range(Worksheet, rowIndex, columnIndex);

        this.WorkseetUiImpl.Selection.Reset();
        this.WorkseetUiImpl.Selection.Feed(range);
        ScrollToColumn(columnIndex, -1);
        this.RefreshView();
        WorksheetImpl.ActiveRowIndex = rowIndex;
        WorksheetImpl.ActiveColumnIndex = columnIndex;
    }

    internal void MoveUp()
    {
        if (TryMoveWithinMultiCellSelectionUp())
            return;

        int rowIndex = WorksheetImpl.ActiveRowIndex;
        int columnIndex = WorksheetImpl.ActiveColumnIndex;
        WorksheetImpl.PreActiveRowIndex = rowIndex;
        WorksheetImpl.PreActiveColumnIndex = columnIndex;

        IMergedCellsModel mergedRegionModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        if (range is not null)
        {
            if (range.StartRow != 1)
            {
                rowIndex = range.StartRow - 1;
            }
        }
        else
        {
            rowIndex = Math.Max(--rowIndex, 1);
        }

        if (rowIndex == WorksheetImpl.PreActiveRowIndex)
        {
            return;
        }

        range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex) ?? new Range(Worksheet, rowIndex, columnIndex);

        this.WorkseetUiImpl.Selection.StartFeed(range);
        ScrollToRow(rowIndex, -1);
        RefreshView();
        WorksheetImpl.ActiveRowIndex = rowIndex;
        WorksheetImpl.ActiveColumnIndex = columnIndex;
    }

    internal void MoveDown()
    {
        if (TryMoveWithinMultiCellSelectionDown())
            return;

        int rowIndex = WorksheetImpl.ActiveRowIndex;
        int columnIndex = WorksheetImpl.ActiveColumnIndex;
        WorksheetImpl.PreActiveRowIndex = rowIndex;
        WorksheetImpl.PreActiveColumnIndex = columnIndex;

        IMergedCellsModel mergedRegionModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex);
        if (range is not null)
        {
            if (range.EndRow != Worksheet.MaxRowCount)
            {
                rowIndex = range.EndRow + 1;
            }
        }
        else
        {
            rowIndex = Math.Min(++rowIndex, Worksheet.MaxRowCount);
        }

        if (rowIndex == WorksheetImpl.PreActiveRowIndex)
        {
            return;
        }

        range = mergedRegionModel.GetMergedCell(rowIndex, columnIndex) ?? new Range(Worksheet, rowIndex, columnIndex);

        this.WorkseetUiImpl.Selection.StartFeed(range);
        ScrollToRow(rowIndex, 1);
        ComputeLayoutData();
        this.RefreshView();

        WorksheetImpl.ActiveRowIndex = rowIndex;
        WorksheetImpl.ActiveColumnIndex = columnIndex;
    }
}