using System.Drawing.Drawing2D;
using Griddy.Drawing;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Model;
using Griddy.Spreadsheet.UI;
using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView : IWorksheetView
{
    internal Control HostControl => ((WorkseetUI)WorksheetUi).HostControl;
    public IWorksheet Worksheet { get; } = null!;
    public Worksheet WorksheetImpl => (Worksheet)Worksheet;
    internal Workbook WorkbookImpl => (Workbook)this.Workbook;
    internal IWorkbook Workbook => Worksheet.WorksheetCollection.Workbook;
    public int ClientWidth => HostControl.ClientSize.Width;
    public int ClientHeight => HostControl.ClientSize.Height;
    internal IWorksheetUI WorksheetUi { get; }
    internal WorkseetUI WorkseetUiImpl => (WorkseetUI)WorksheetUi;
    public int? EditRowIndex { get; internal set; }
    public int? EditColumnIndex { get; internal set; }
    public int Height => HostControl.ClientSize.Height;
    public int Width => HostControl.ClientSize.Width;
    public int FirstVisibleRow { get; set; } = 1;
    public int FirstVisibleColumn { get; set; } = 1;
    public int LastVisibleRow { get; set; }
    public int LastVisibleColumn { get; set; }
    public int FirstVisibleRowScrollTop { get; set; }
    public int FirstVisibleColumnScrollLeft { get; set; }
    public int LastVisibleRowScrollBottom { get; set; }
    public int LastVisibleColumnScrollRight { get; set; }
    public WorksheetView(IWorksheet worksheet, IWorksheetUI worksheetUi)
    {
        Worksheet = worksheet;
        WorksheetUi = worksheetUi;
        _layoutData = new();
        AttachDimensionPixelCacheHandlers();
    }

    /// <summary>Converts row height (points) to view pixels using current Zoom.</summary>
    internal int RowHeightToPixels(double rowHeight) => (int)Math.Round(UnitConverter.PointsToPixels(rowHeight) * Worksheet.Zoom);

    /// <summary>Converts column width (character units) to view pixels using current Zoom.</summary>
    internal int ColumnWidthToPixels(double columnWidth) => (int)Math.Round(UnitConverter.CharacterWidthToPixels(columnWidth) * Worksheet.Zoom);

    /// <summary>Converts points to view pixels for line weight using current Zoom.</summary>
    private float PointsToPixelsScaled(double points) => (float)(UnitConverter.PointsToPixels(points) * Worksheet.Zoom);

    #region Paint

    public void Paint(Rectangle viewBounds, ViewContext viewContext)
    {
        PaintHeader(viewContext);
        PaintGridLine(viewContext);
        PaintCells(viewContext);
        PaintBorders(viewContext);
        PaintMergedCell(viewContext);
        PaintSelection(viewContext);
    }

    private void PaintShapes(ViewContext viewContext)
    {
        var shapes = WorksheetImpl.Shapes;
        if (shapes is null || shapes.Count == 0)
            return;

        Graphics g = viewContext.Graphics;
        Region oldClip = g.Clip?.Clone() ?? new Region();
        var state = g.Save();

        try
        {
            g.ResetClip();
            // Paint shapes within the whole sheet inside area.
            // (Using Data-only clip can incorrectly cut off chart legends near the viewport edge.)
            g.SetClip(_layoutData.Inside, CombineMode.Replace);

            // Translate to sheet content origin (top-left of A1 in view coords).
            int originX = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            int originY = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
            g.TranslateTransform(originX, originY);

            shapes.Draw(new DrawingContext(g));
        }
        finally
        {
            g.Restore(state);
            g.Clip = oldClip;
            oldClip.Dispose();
        }
    }

    private void PaintHeader(ViewContext viewContext)
    {
        IWorksheet.IWorksheetSettings sheetSettings = Worksheet.Settings;
        Graphics g = viewContext.Graphics;
        int clientHeight = ClientHeight;
        int clientWidth = ClientWidth;
        bool showRowHeader = sheetSettings.ShowRowHeader;
        bool showColumnHeader = sheetSettings.ShowColumnHeader;
        Region region = g.Clip;
        float headerFontSize = Consts.DefaultFontSize * WorksheetImpl.Zoom;
        using System.Drawing.Font? sheetHeaderFont = (showRowHeader || showColumnHeader)
            ? new System.Drawing.Font(Consts.DefaultFontName, headerFontSize, FontStyle.Regular)
            : null;
        g.SetClip(_layoutData.RowHeaders, CombineMode.Replace);
        if (showRowHeader)
        {
            bool setLastVisibleRow = false;
            int rowHeaderWidth = _layoutData.RowHeaders.Width;
            g.FillRectangle(new SolidBrush(ColorConstants.HeaderBackgroundColor), _layoutData.RowHeaders);
            int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
            using Pen penGrid = new Pen(ColorConstants.HeaderGridLineColor, 1f);
            using Pen penGridSoft = new Pen(ColorConstants.GridLineSoftEdgeColor(ColorConstants.GridLineColor), 1f);
            int row;
            for (row = FirstVisibleRow; row <= Worksheet.MaxRowCount; row++)
            {
                bool isRowHidden = Worksheet.Rows[row].Hidden;
                if (isRowHidden) { continue; }

                double rowHeight = Worksheet.Rows[row].RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                if (rowHeightPixels == 0) { continue; }


                Rectangle layoutRectangle = new(0, y, rowHeaderWidth, rowHeightPixels);
                StringFormat stringFormat = new()
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                Color rowHeaderBackgroundColor = ColorConstants.HeaderBackgroundColor;
                bool isRowActive = IsRowActived(row);
                if (isRowActive)
                {
                    rowHeaderBackgroundColor = ColorConstants.ActiveHeaderBackgroundColor;
                }
                using SolidBrush brush = new(rowHeaderBackgroundColor);
                g.FillRectangle(brush, layoutRectangle);
                using SolidBrush textBrush = new(ColorConstants.HeaderTextColor);
                g.DrawString(row.ToString(), sheetHeaderFont!, textBrush, layoutRectangle, stringFormat);
                Pen penH = row == FirstVisibleRow && FirstVisibleRowScrollTop == 0 ? penGridSoft : penGrid;
                g.DrawLine(penH, 0, y, rowHeaderWidth, y);
                y += rowHeightPixels;
                if (y > clientHeight)
                {
                    //set the last visible row
                    LastVisibleRow = row;
                    setLastVisibleRow = true;
                    break;
                }
            }

            if (row == Worksheet.MaxRowCount)
            {
                g.DrawLine(penGrid, 0, y, rowHeaderWidth, y);
            }
            if (!setLastVisibleRow)
            {
                LastVisibleRow = Worksheet.MaxRowCount;
            }
        }

        g.SetClip(_layoutData.ColumnHeaders, CombineMode.Replace);

        if (showColumnHeader)
        {
            bool setLastVisibleColumn = false;
            int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            int columnHeaderHeight = _layoutData.ColumnHeaders.Height;

            g.FillRectangle(new SolidBrush(ColorConstants.HeaderBackgroundColor), _layoutData.ColumnHeaders);
            using Pen penGrid = new Pen(ColorConstants.HeaderGridLineColor, 1f);
            using Pen penGridSoft = new Pen(ColorConstants.GridLineSoftEdgeColor(ColorConstants.GridLineColor), 1f);
            int firstVisibleColumn = FirstVisibleColumn;
            int column;
            for (column = firstVisibleColumn; column <= Worksheet.MaxColumnCount; column++)
            {
                bool isColumnHidden = Worksheet.Columns[column].Hidden;

                if (isColumnHidden)
                {
                    continue;
                }

                double columnWidth = Worksheet.Columns[column].ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                if (columnWidthPixels == 0)
                {
                    continue;
                }


                var columnLetter = CellReference.ConvertNumberToColString(column);
                Rectangle layoutRectangle = new(x, 0, columnWidthPixels, columnHeaderHeight);
                StringFormat stringFormat = new()
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                Color columnHeaderBackgroundColor = ColorConstants.HeaderBackgroundColor;
                bool isColumnActive = IsColumnActived(column);
                if (isColumnActive)
                {
                    columnHeaderBackgroundColor = ColorConstants.ActiveHeaderBackgroundColor;
                }

                using SolidBrush brush = new(columnHeaderBackgroundColor);
                g.FillRectangle(brush, layoutRectangle);
                using SolidBrush textBrush = new(ColorConstants.HeaderTextColor);
                g.DrawString(columnLetter, sheetHeaderFont!, textBrush, layoutRectangle, stringFormat);
                Pen penV = column == firstVisibleColumn && FirstVisibleColumnScrollLeft == 0 ? penGridSoft : penGrid;
                g.DrawLine(penV, x, 0, x, columnHeaderHeight);
                x += columnWidthPixels;
                if (x > clientWidth)
                {
                    //set the last visible column
                    LastVisibleColumn = column;
                    setLastVisibleColumn = true;
                    break;
                }
            }

            if (column == Worksheet.MaxColumnCount)
            {
                g.DrawLine(penGrid, x, 0, x, columnHeaderHeight);
            }
            if (!setLastVisibleColumn)
            {
                LastVisibleColumn = Worksheet.MaxColumnCount;
            }
        }

        g.Clip = region;
    }

    private bool IsRowActived(int row)
    {
        IRange? selectionRange = WorkseetUiImpl.Selection.Value;
        if (selectionRange == null)
        {
            return false;
        }

        IRange? currentRange = selectionRange;
        do
        {
            if (currentRange.StartRow <= row && currentRange.EndRow >= row)
            {
                return true;
            }
            currentRange = ((Range)currentRange).Next;
        } while (currentRange != null);


        return false;
    }

    private bool IsColumnActived(int column)
    {
        IRange? selectionRange = this.WorkseetUiImpl.Selection.Value;
        if (selectionRange == null)
        {
            return false;
        }

        IRange? currentRange = selectionRange;
        do
        {
            if (currentRange.StartColumn <= column && currentRange.EndColumn >= column)
            {
                return true;
            }
            currentRange = ((Range)currentRange).Next;
        } while (currentRange != null);

        return false;
    }
    private void PaintGridLine(ViewContext viewContext)
    {
        Graphics g = viewContext.Graphics;
        bool showHorizontalGridLine = Worksheet.Settings.HorizontalGridLine;
        bool showVerticalGridLine = Worksheet.Settings.VerticalGridLine;
        if (showHorizontalGridLine)
        {
            int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;

            // Calculate the end X position (right edge of the last visible column)
            int endX = x;
            for (int column = FirstVisibleColumn; column <= LastVisibleColumn; column++)
            {
                double columnWidth = Worksheet.Columns[column].ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                endX += columnWidthPixels;
                if (endX > ClientWidth)
                {
                    endX = ClientWidth;
                    break;
                }
            }

            for (int row = FirstVisibleRow; row <= LastVisibleRow; row++)
            {
                double rowHeight = Worksheet.Rows[row].RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                y += rowHeightPixels;
                if (y > ClientHeight)
                {
                    break;
                }

                g.DrawLine(new Pen(ColorConstants.GridLineColor), x, y, endX, y);
            }
        }

        if (showVerticalGridLine)
        {
            int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
            int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;

            // Calculate the end Y position (bottom edge of the last visible row)
            int endY = y;
            for (int row = FirstVisibleRow; row <= LastVisibleRow; row++)
            {
                double rowHeight = Worksheet.Rows[row].RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                endY += rowHeightPixels;
                if (endY > ClientHeight)
                {
                    endY = ClientHeight;
                    break;
                }
            }

            for (int column = FirstVisibleColumn; column <= LastVisibleColumn; column++)
            {
                double columnWidth = Worksheet.Columns[column].ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                x += columnWidthPixels;
                if (x > ClientWidth)
                {
                    break;
                }

                g.DrawLine(new Pen(ColorConstants.GridLineColor), x, y, x, endY);
            }
        }
    }

    private void PaintCells(ViewContext viewContext)
    {
        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;

        for (int row = FirstVisibleRow; row <= LastVisibleRow; row++)
        {
            IRange rowRange = Worksheet.Rows[row];
            if (rowRange.Hidden)
            {
                continue;
            }

            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            if (rowHeightPixels <= 0)
            {
                continue;
            }

            if (y >= ClientHeight)
            {
                LastVisibleRow = row;
                LastVisibleRowScrollBottom = y - ClientHeight;
                break;
            }

            int x1 = x;
            for (int column = FirstVisibleColumn; column <= LastVisibleColumn; column++)
            {
                IRange cellRange = Worksheet.Cells[row, column];
                if (cellRange.MergeArea.Count > 1)
                {
                    continue;
                }
                IRange columnRange = Worksheet.Columns[column];
                if (columnRange.Hidden) continue;
                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                if (columnWidthPixels <= 0) continue;
                if (x1 >= ClientWidth)
                {
                    LastVisibleColumn = column;
                    LastVisibleColumnScrollRight = x1 - ClientWidth;
                    break;
                }
                Rectangle cellBounds = new Rectangle(x1, y, columnWidthPixels, rowHeightPixels);
                cellBounds.Offset(1, 1);
                cellBounds.Inflate(-1, -1);

                PaintCellInterior(row, column, cellBounds, viewContext);
                x1 += columnWidthPixels;
            }

            y += rowHeightPixels;
        }

        x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;

        for (int row = FirstVisibleRow; row <= LastVisibleRow; row++)
        {
            IRange rowRange = Worksheet.Rows[row];
            if (rowRange.Hidden)
            {
                continue;
            }

            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            if (rowHeightPixels <= 0)
            {
                continue;
            }

            if (y >= ClientHeight)
            {
                break;
            }

            int x1 = x;
            for (int column = FirstVisibleColumn; column <= LastVisibleColumn; column++)
            {
                IRange cellRange = Worksheet.Cells[row, column];
                if (cellRange.MergeArea.Count > 1)
                {
                    continue;
                }

                IRange columnRange = Worksheet.Columns[column];
                if (columnRange.Hidden) continue;
                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                if (columnWidthPixels <= 0) continue;
                if (x1 >= ClientWidth)
                {
                    break;
                }

                Rectangle cellBounds = new Rectangle(x1, y, columnWidthPixels, rowHeightPixels);
                cellBounds.Offset(1, 1);
                cellBounds.Inflate(-1, -1);

                PaintCellContent(row, column, cellBounds, viewContext);
                x1 += columnWidthPixels;
            }

            y += rowHeightPixels;
        }
    }

    private const int MaxHorizontalOverflowColumnsToScan = 512;

    private void PaintCellInterior(int row, int column, Rectangle cellBounds, ViewContext viewContext)
    {
        Graphics g = viewContext.Graphics;
        IRange cellRange = Worksheet.Cells[row, column];

        // 单格：PaintCells 已做 Offset(1,1)+Inflate(-1,-1)。合并区：GetRelativeBounds 为整格外接矩形，
        // 须同样内缩，否则填充会盖住合并区外轮廓上的左、上（及右、下）网格线。
        Rectangle paintBounds = cellBounds;
        if (cellRange.MergeArea.Count > 1)
        {
            paintBounds.Offset(1, 1);
            paintBounds.Inflate(-1, -1);
            if (paintBounds.Width <= 0 || paintBounds.Height <= 0)
                return;
        }

        Region originalClip = g.Clip;
        Rectangle clipRect = new(paintBounds.X - 1, paintBounds.Y - 1, paintBounds.Width + 2, paintBounds.Height + 2);
        // 合并区外接矩形可延伸到列标题/行标题之上，必须限制在数据区内，否则会盖住 PaintHeader 绘制的表头。
        clipRect = Rectangle.Intersect(clipRect, _layoutData.Data);
        if (clipRect.Width <= 0 || clipRect.Height <= 0)
            return;

        g.SetClip(clipRect, CombineMode.Replace);

        IInterior interior = cellRange.Interior;
        AbstractSheetModel<IStyle> formatConditionStyleModel = WorksheetImpl.FormatConditionStyleModel;
        IStyle? formatConditionStyle = formatConditionStyleModel.GetValue(row, column);
        if (formatConditionStyle is { IncludePatterns: true })
        {
            interior = formatConditionStyle.Interior;
        }

        // 合并区域只走此处绘制整块背景（PaintCells 会跳过合并内的格子）。无填充时若也不绘制，
        // 会露出网格线；合并区内必须盖住内部网格线，故用与工作区 Clear 一致的底色。
        // 普通单格仍不绘制，保留「无填充」时可见网格线。
        if (cellRange.MergeArea.Count > 1 && !InteriorPaint.HasOpaqueFill(interior))
        {
            using SolidBrush brush = new(Color.White);
            g.FillRectangle(brush, paintBounds);
        }
        else
        {
            InteriorPaint.PaintInterior(g, paintBounds, interior);
        }

        g.Clip = originalClip;
    }

    private void PaintCellContent(int row, int column, Rectangle cellBounds, ViewContext viewContext)
    {
        Graphics g = viewContext.Graphics;
        Region originalClip = g.Clip;

        IRange cellRange = Worksheet.Cells[row, column];
        if (cellRange.Text is null && cellRange.Value is null)
        {
            return;
        }

        ICellView cellView = cellRange.Value is not null
            ? CellViewRegistry.GetCellView(cellRange.Value.GetType())
            : CellViewRegistry.DefaultCellView;
        cellView.Range = cellRange;

        if (cellView is PlainTextCellView plain)
        {
            if (PlainTextCellView.AllowsHorizontalOverflowRight(cellRange))
            {
                int extraWidth = ComputeHorizontalOverflowExtraWidthRight(row, column);
                if (extraWidth > 0)
                {
                    Rectangle layoutRect = new(cellBounds.X, cellBounds.Y, cellBounds.Width + extraWidth, cellBounds.Height);
                    Rectangle extendedClip = new(cellBounds.X - 1, cellBounds.Y - 1, cellBounds.Width + extraWidth + 2, cellBounds.Height + 2);
                    extendedClip = Rectangle.Intersect(extendedClip, _layoutData.Data);
                    if (extendedClip.Width > 0 && extendedClip.Height > 0)
                    {
                        g.SetClip(extendedClip, CombineMode.Replace);
                        plain.PaintPlainTextForLayout(g, layoutRect);
                        g.Clip = originalClip;
                        return;
                    }
                }
            }
            else if (PlainTextCellView.AllowsHorizontalOverflowLeft(cellRange))
            {
                int extraLeft = ComputeHorizontalOverflowExtraWidthLeft(row, column);
                if (extraLeft > 0)
                {
                    Rectangle layoutRect = new(cellBounds.X - extraLeft, cellBounds.Y, cellBounds.Width + extraLeft, cellBounds.Height);
                    Rectangle extendedClip = new(cellBounds.X - extraLeft - 1, cellBounds.Y - 1, cellBounds.Width + extraLeft + 2, cellBounds.Height + 2);
                    extendedClip = Rectangle.Intersect(extendedClip, _layoutData.Data);
                    if (extendedClip.Width > 0 && extendedClip.Height > 0)
                    {
                        g.SetClip(extendedClip, CombineMode.Replace);
                        plain.PaintPlainTextForLayout(g, layoutRect);
                        g.Clip = originalClip;
                        return;
                    }
                }
            }
        }

        Rectangle clipRect = new(cellBounds.X - 1, cellBounds.Y - 1, cellBounds.Width + 2, cellBounds.Height + 2);
        clipRect = Rectangle.Intersect(clipRect, _layoutData.Data);
        if (clipRect.Width <= 0 || clipRect.Height <= 0)
            return;

        g.SetClip(clipRect, CombineMode.Replace);
        cellView.Paint(g, cellBounds);
        g.Clip = originalClip;
    }

    private int ComputeHorizontalOverflowExtraWidthRight(int row, int startColumn)
    {
        int extra = 0;
        for (int c = startColumn + 1; c <= Worksheet.MaxColumnCount && c - startColumn <= MaxHorizontalOverflowColumnsToScan; c++)
        {
            if (CellBlocksNeighborHorizontalOverflow(row, c))
                break;

            IRange columnRange = Worksheet.Columns[c];
            if (columnRange.Hidden)
                continue;

            int w = ColumnWidthToPixels(columnRange.ColumnWidth);
            extra += w;
        }

        return extra;
    }

    private int ComputeHorizontalOverflowExtraWidthLeft(int row, int startColumn)
    {
        int extra = 0;
        for (int c = startColumn - 1; c >= 1 && startColumn - c <= MaxHorizontalOverflowColumnsToScan; c--)
        {
            if (CellBlocksNeighborHorizontalOverflow(row, c))
                break;

            IRange columnRange = Worksheet.Columns[c];
            if (columnRange.Hidden)
                continue;

            int w = ColumnWidthToPixels(columnRange.ColumnWidth);
            extra += w;
        }

        return extra;
    }

    internal void GetPlainTextEditOverflowInsets(int row, int column, out int left, out int right)
    {
        left = 0;
        right = 0;
        IRange cellRange = Worksheet.Cells[row, column];
        if (cellRange.MergeArea.Count > 1)
            return;
        if (cellRange.Text is null && cellRange.Value is null)
            return;

        ICellView cellView = cellRange.Value is not null
            ? CellViewRegistry.GetCellView(cellRange.Value.GetType())
            : CellViewRegistry.DefaultCellView;
        if (cellView is not PlainTextCellView)
            return;

        if (PlainTextCellView.AllowsHorizontalOverflowRight(cellRange))
            right = ComputeHorizontalOverflowExtraWidthRight(row, column);
        else if (PlainTextCellView.AllowsHorizontalOverflowLeft(cellRange))
            left = ComputeHorizontalOverflowExtraWidthLeft(row, column);
    }

    private bool CellBlocksNeighborHorizontalOverflow(int row, int col)
    {
        IRange cell = Worksheet.Cells[row, col];
        IRange m = cell.MergeArea;
        if (m.Count > 1 && m.ColumnCount > 1 && row >= m.StartRow && row <= m.EndRow && col >= m.StartColumn && col <= m.EndColumn)
            return true;

        if (cell.Text is null && cell.Value is null)
            return false;

        ICellView cellView = cell.Value is not null
            ? CellViewRegistry.GetCellView(cell.Value.GetType())
            : CellViewRegistry.DefaultCellView;

        if (cellView is PlainTextCellView)
            return PlainTextCellView.HasPlainDisplayContent(cell);

        return true;
    }

    void PaintCell(int row, int column, Rectangle cellBounds, ViewContext viewContext)
    {
        PaintCellInterior(row, column, cellBounds, viewContext);
        PaintCellContent(row, column, cellBounds, viewContext);
    }

    private void PaintSelection(ViewContext viewContext)
    {
        if (WorksheetUi is not WorkseetUI sheetUI)
        {
            return;
        }

        var selection = sheetUI.Selection.Value;
        if (selection == null)
        {
            return;
        }

        Graphics g = viewContext.Graphics;
        var areas = selection.Areas;

        // Draw each selection area
        for (int i = 1; i <= areas.Count; i++)
        {
            var area = areas[i];
            PaintSelectionArea(viewContext, area);
        }
    }

    private void PaintBorders(ViewContext viewContext)
    {
        Graphics g = viewContext.Graphics;

        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
        IBorderStripModel rowBorderStripModel = WorksheetImpl.RowBorderStripModel;
        Region region = g.Clip;
        g.SetClip(_layoutData.Data, CombineMode.Replace);

        //paint row borders
        for (int row = FirstVisibleRow; row <= LastVisibleRow + 1 && row < Worksheet.MaxRowCount; row++)
        {
            int firstVisibleColumn = FirstVisibleColumn;
            int lastVisibleColumn = LastVisibleColumn;
            ulong borderStartIndex = BorderStripHelper.ConvertCellToRowBorderStrip(Worksheet, row - 1, firstVisibleColumn - 1);
            ulong borderEndIndex = BorderStripHelper.ConvertCellToRowBorderStrip(Worksheet, row - 1, lastVisibleColumn - 1);
            List<IntervalWithValue<IBorder>> intervalWithValues =
                rowBorderStripModel.GetBorderIntervals(borderStartIndex, borderEndIndex);
            foreach (var intervalWithValue in intervalWithValues)
            {
                IBorder border = intervalWithValue.Value;
                IntervalULong interval = intervalWithValue.Interval;
                (int firstStartRow, int firstStartColumn) =
                    BorderStripHelper.ConvertRowBorderStripToCell(Worksheet, interval.Start);
                (int lastEndRow, int lastEndColumn) =
                    BorderStripHelper.ConvertRowBorderStripToCell(Worksheet, interval.End);
                firstStartColumn++;
                lastEndColumn++;
                firstStartColumn = Math.Max(firstStartColumn, firstVisibleColumn);
                lastEndColumn = Math.Min(lastEndColumn, lastVisibleColumn);
                int firstX = CalculateColumnX(firstStartColumn);
                int lastX = CalculateColumnX(lastEndColumn, true);
                //Debug.WriteLine($"Painting row border at row {row} from column {firstStartColumn} to {lastEndColumn}");
                // Hairline: 0.5pt ≈ 0.67px, Thin: 1pt ≈ 1.33px, Medium: 2pt ≈ 2.67px, Thick: 3pt ≈ 4px
                float penWeight = border.Weight switch
                {
                    XlBorderWeight.xlHairline => PointsToPixelsScaled(0.5), // 最细，约 0.67 像素
                    XlBorderWeight.xlThin => PointsToPixelsScaled(1.0), // 细，约 1.33 像素
                    XlBorderWeight.xlMedium => PointsToPixelsScaled(2.0), // 中等，约 2.67 像素
                    XlBorderWeight.xlThick => PointsToPixelsScaled(3.0), // 粗，约 4 像素
                    _ => PointsToPixelsScaled(1.0) // 默认使用 Thin
                };

                DefaultLinePaint.DrawLine(g, border.LineStyle, new Pen(border.Color, penWeight), new Point(firstX, y),
                    new Point(lastX, y));
            }

            y += RowHeightToPixels(Worksheet.Rows[row].RowHeight);
        }

        //paint column borders
        IBorderStripModel columnBorderStripModel = WorksheetImpl.ColumnBorderStripModel;
        for (int column = FirstVisibleColumn; column <= LastVisibleColumn + 1 && column < Worksheet.MaxColumnCount; column++)
        {
            IRange columnRange = Worksheet.Columns[column];
            if (columnRange.Hidden)
            {
                continue;
            }

            int firstVisibleRow = FirstVisibleRow;
            int lastVisibleRow = LastVisibleRow;
            ulong borderStartIndex =
                BorderStripHelper.ConvertCellToColumnBorderStrip(Worksheet, firstVisibleRow - 1, column - 1);
            ulong borderEndIndex =
                BorderStripHelper.ConvertCellToColumnBorderStrip(Worksheet, lastVisibleRow - 1, column - 1);
            List<IntervalWithValue<IBorder>> intervalWithValues =
                columnBorderStripModel.GetBorderIntervals(borderStartIndex, borderEndIndex);
            foreach (var intervalWithValue in intervalWithValues)
            {
                IBorder border = intervalWithValue.Value;
                IntervalULong interval = intervalWithValue.Interval;
                (int firstStartRow, int firstStartColumn) =
                    BorderStripHelper.ConvertColumnBorderStripToCell(Worksheet, interval.Start);
                (int lastEndRow, int lastEndColumn) =
                    BorderStripHelper.ConvertColumnBorderStripToCell(Worksheet, interval.End);
                firstStartRow++;
                lastEndRow++;
                firstStartRow = Math.Max(firstStartRow, firstVisibleRow);
                lastEndRow = Math.Min(lastEndRow, lastVisibleRow);
                //Debug.WriteLine($"Painting column border at column {column} from row {firstStartRow} to {lastEndRow}");
                int firstY = CalculateRowY(firstStartRow);
                int lastY = CalculateRowY(lastEndRow, true);

                // 根据 Excel 标准设置边框宽度（像素）
                // Hairline: 0.5pt ≈ 0.67px, Thin: 1pt ≈ 1.33px, Medium: 2pt ≈ 2.67px, Thick: 3pt ≈ 4px
                float penWeight = border.Weight switch
                {
                    XlBorderWeight.xlHairline => PointsToPixelsScaled(0.5), // 最细，约 0.67 像素
                    XlBorderWeight.xlThin => PointsToPixelsScaled(1.0), // 细，约 1.33 像素
                    XlBorderWeight.xlMedium => PointsToPixelsScaled(2.0), // 中等，约 2.67 像素
                    XlBorderWeight.xlThick => PointsToPixelsScaled(3.0), // 粗，约 4 像素
                    _ => PointsToPixelsScaled(1.0) // 默认使用 Thin
                };

                DefaultLinePaint.DrawLine(g, border.LineStyle, new Pen(border.Color, penWeight), new Point(x, firstY),
                    new Point(x, lastY));
            }

            double columnWidth = columnRange.ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            x += columnWidthPixels;
        }
        g.Clip = region;
    }

    private void PaintMergedCell(ViewContext viewContext)
    {
        IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
        List<IRange> mergedCellInfos = mergedCellsModel.GetMergedCell(FirstVisibleRow, FirstVisibleColumn, LastVisibleRow, LastVisibleColumn);
        for (var i = 0; i < mergedCellInfos.Count; i++)
        {
            IRange range = mergedCellInfos[i];
            PaintMergedCell(viewContext, range);
        }
    }

    private void PaintMergedCell(ViewContext viewContext, IRange range)
    {

        Rectangle rect = GetRelativeBounds(range);
        if (rect.IsEmpty)
        {
            return;
        }

        int starRowIndex = range.StartRow;
        int starColumnIndex = range.StartColumn;

        PaintCell(starRowIndex, starColumnIndex, rect, viewContext);
    }

    private void PaintSelectionArea(ViewContext viewContext, IRange range)
    {
        #region local var

        int startRowIndex = range.StartRow;
        int endRowIndex = range.EndRow;
        int startColumnIndex = range.StartColumn;
        int endColumnIndex = range.EndColumn;

        bool topBorder = false;
        bool bottomBorder = false;
        bool leftBorder = false;
        bool rightBorder = false;

        int firstVisibleRowIndex = FirstVisibleRow;
        int lastVisibleRowIndex = LastVisibleRow;
        int firstVisibleColumnIndex = FirstVisibleColumn;
        int lastVisibleColumnIndex = LastVisibleColumn;

        #endregion

        #region calc selection border

        if (firstVisibleRowIndex <= startRowIndex && startRowIndex <= lastVisibleRowIndex)
        {
            topBorder = true;
        }

        if (firstVisibleRowIndex <= endRowIndex && endRowIndex <= lastVisibleRowIndex)
        {
            bottomBorder = true;
        }

        if (firstVisibleColumnIndex <= startColumnIndex && startColumnIndex <= lastVisibleColumnIndex)
        {
            leftBorder = true;
        }

        if (firstVisibleColumnIndex <= endColumnIndex && endColumnIndex <= lastVisibleColumnIndex)
        {
            rightBorder = true;
        }

        #endregion

        Graphics g = viewContext.Graphics;
        Region region = g.Clip;
        g.SetClip(_layoutData.Data);

        #region selection backColor

        Rectangle r = GetVisibleBounds(range);

        using Brush brush = new SolidBrush(Consts.DefaultSelectionBackColor);
        g.FillRectangle(brush, r);

        #endregion

        #region selection border

        using Pen selectionBorderPen = new(Consts.DefaultSelectionBorderColor, Consts.DefaultSelectionBorderPenWidth);
        if (topBorder)
        {
            g.DrawLine(selectionBorderPen, r.Left, r.Top, r.Right, r.Top);
        }

        if (bottomBorder)
        {
            g.DrawLine(selectionBorderPen, r.Left, r.Bottom, r.Right, r.Bottom);
        }

        if (leftBorder)
        {
            g.DrawLine(selectionBorderPen, r.Left, r.Top, r.Left, r.Bottom);
        }

        if (rightBorder)
        {
            g.DrawLine(selectionBorderPen, r.Right, r.Top, r.Right, r.Bottom);
        }

        #endregion

        #region selection resize corner

        if (bottomBorder && rightBorder)
        {
            Point p = new(r.Right, r.Bottom);
            Rectangle resizeCornerRect = new(p.X - 3, p.Y - 3, 6, 6);
            using SolidBrush solidBrush = new(Consts.DefaultSelectionBorderColor);

            g.FillRectangle(solidBrush, resizeCornerRect);
            //left
            g.DrawLine(Pens.White, resizeCornerRect.X - 1, resizeCornerRect.Y - 1, resizeCornerRect.X - 1,
                resizeCornerRect.Bottom);
            g.DrawLine(Pens.White, resizeCornerRect.X - 1, resizeCornerRect.Y - 1, resizeCornerRect.Right - 1,
                resizeCornerRect.Y - 1);
        }

        #endregion

        g.Clip = region;
    }

    #endregion

    private int CalculateRowY(int row, bool include = false)
    {
        bool isBreak = false;
        int y = -FirstVisibleRowScrollTop + _layoutData.ColumnHeaders.Height;
        for (int r = FirstVisibleRow; r < row; r++)
        {
            if (row > Worksheet.MaxRowCount)
            {
                isBreak = true;
                break;
            }

            IRange rowRange = Worksheet.Rows[r];
            if (rowRange.Hidden) continue;
            double rowHeight = rowRange.RowHeight;
            int rowHeightPixels = RowHeightToPixels(rowHeight);
            y += rowHeightPixels;
        }

        if (include && isBreak == false)
        {
            IRange rowRange = Worksheet.Rows[row];
            if (!rowRange.Hidden)
            {
                double rowHeight = rowRange.RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                y += rowHeightPixels;
            }
        }

        return y;
    }

    /// <summary>
    /// calculate column x
    /// </summary>
    /// <param name="column"></param>
    /// <param name="include"></param>
    /// <returns></returns>
    private int CalculateColumnX(int column, bool include = false)
    {
        bool isBreak = false;
        int x = -FirstVisibleColumnScrollLeft + _layoutData.RowHeaders.Width;
        for (int col = FirstVisibleColumn; col < column; col++)
        {
            if (col > Worksheet.MaxColumnCount)
            {
                isBreak = true;
                break;
            }

            IRange columnRange = Worksheet.Columns[col];
            if (columnRange.Hidden) continue;
            double columnWidth = columnRange.ColumnWidth;
            int columnWidthPixels = ColumnWidthToPixels(columnWidth);
            x += columnWidthPixels;
        }

        if (include && !isBreak)
        {
            IRange columnRange = Worksheet.Columns[column];
            if (!columnRange.Hidden)
            {
                double columnWidth = columnRange.ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                x += columnWidthPixels;
            }
        }

        return x;
    }

    #region IEquatable<IWorksheetView>

    public bool Equals(IWorksheetView? other)
    {
        if (other == null) return false;
        return Worksheet.Equals(other.Worksheet);
    }

    #endregion

    #region overrides

    public override bool Equals(object? obj)
    {
        return obj is IWorksheetView other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Worksheet.GetHashCode();
    }

    public override string ToString()
    {
        return Worksheet.ToString();
    }

    #endregion
}