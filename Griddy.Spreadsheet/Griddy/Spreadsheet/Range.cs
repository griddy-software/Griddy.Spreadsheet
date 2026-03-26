using System.Collections;
using System.Diagnostics;
using System.Text;
using Griddy.Spreadsheet.Common;
using Griddy.Forms;
using Griddy.Spreadsheet.Format;
using Griddy.Spreadsheet.Model;
using Griddy.Spreadsheet.Undo;
using Griddy.Griddy.Spreadsheet.Model;
using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.Spreadsheet;

public partial class Range : IRange
{
    public IWorksheet Worksheet { get; } = null!;
    internal Worksheet WorksheetImpl => (Worksheet)Worksheet;
    internal IWorkbook Workbook => ((Worksheet)Worksheet).Workbook;
    internal Workbook WorkbookImpl => ((Workbook)Workbook);
    internal RangeType RangeType { get; private set; } = RangeType.None;

    /// <summary>
    /// Gets or sets the next range in a multi-area range (for non-contiguous ranges)
    /// </summary>
    public Range? Next { get; internal set; }

    /// <summary>
    /// Gets the number of areas in the range
    /// </summary>
    public int AreasCount
    {
        get
        {
            int count = 1;
            Range? current = Next;
            while (current != null)
            {
                count++;
                current = current.Next;
            }

            return count;
        }
    }

    internal Range()
    {
        // FormatConditions = new FormatConditionsProxy(this);
    }

    internal Range(IWorksheet worksheet)
    {
        Worksheet = worksheet;
        RangeType = RangeType.All;
        // Range uses 1-based indices (0 is reserved for headers)
        StartRow = 1;
        StartColumn = 1;
        EndRow = worksheet.MaxRowCount;
        EndColumn = worksheet.MaxColumnCount;
        // FormatConditions = new FormatConditionsProxy(this);
    }

    internal Range(IWorksheet worksheet, RangeType rangeType)
    {
        Worksheet = worksheet;
        RangeType = rangeType;
        StartRow = 1;
        StartColumn = 1;
        EndRow = worksheet.MaxRowCount;
        EndColumn = worksheet.MaxColumnCount;
        // FormatConditions = new FormatConditionsProxy(this);
    }

    internal Range(IWorksheet worksheet, RangeType rangeType, int index) : this(worksheet, rangeType, index, index)
    {

    }
    internal Range(IWorksheet worksheet, int row, int column) : this(worksheet, row, column, row, column)
    {
    }

    internal Range(IWorksheet worksheet, RangeType rangeType, int start, int end)
    {
        Worksheet = worksheet;
        RangeType = rangeType;
        Debug.Assert(rangeType != RangeType.Cell);
        if (rangeType == RangeType.Row)
        {
            StartRow = start;
            EndRow = end;
            // Range uses 1-based indices (0 is reserved for headers)
            StartColumn = 1;
            EndColumn = worksheet!.MaxColumnCount;
        }
        else if (rangeType == RangeType.Column)
        {
            StartColumn = start;
            EndColumn = end;
            // Range uses 1-based indices (0 is reserved for headers)
            StartRow = 1;
            EndRow = worksheet!.MaxRowCount;
        }

        RangeType = rangeType;
        // FormatConditions = new FormatConditionsProxy(this);
    }

    internal Range(IWorksheet worksheet, int startRow, int startColumn, int endRow, int endColumn)
    {
        if (endRow < startRow || endColumn < startColumn)
            throw new ArgumentException("End row and column must be greater than start row and column.");
        Worksheet = worksheet;

        StartRow = startRow;
        StartColumn = startColumn;
        EndRow = endRow;

        if (startRow == 1 && endRow == worksheet.MaxRowCount)
        {
            RangeType = RangeType.Column;
        }

        if (startColumn == 1 && endColumn == worksheet.MaxColumnCount)
        {
            RangeType = RangeType == RangeType.Column ? RangeType.All : RangeType.Row;
        }

        if (RangeType == RangeType.None)
        {
            RangeType = RangeType.Cell;
        }
        EndColumn = endColumn;
        // FormatConditions = new FormatConditionsProxy(this);
    }

    internal Range(IWorksheet worksheet, RangeType rangeType, int startRow, int startColumn, int endRow, int endColumn)
    {
        Worksheet = worksheet;
        RangeType = rangeType;
        StartRow = startRow;
        StartColumn = startColumn;
        EndRow = endRow;
        EndColumn = endColumn;
    }
    internal Range(IWorksheet worksheet, string rangeAddress)
    {
        Worksheet = worksheet;

        // Check if this is a multi-area range (comma-separated)
        if (rangeAddress.Contains(','))
        {
            var areaStrings = rangeAddress.Split(',');
            var firstArea = ParseSingleArea(worksheet, areaStrings[0].Trim());

            // Initialize this range with first area
            StartRow = firstArea.StartRow;
            StartColumn = firstArea.StartColumn;
            EndRow = firstArea.EndRow;
            EndColumn = firstArea.EndColumn;
            RangeType = firstArea.RangeType;

            // Link remaining areas using Next property
            Range? current = this;
            for (int i = 1; i < areaStrings.Length; i++)
            {
                var area = ParseSingleArea(worksheet, areaStrings[i].Trim());
                current.Next = area;
                current = area;
            }
        }
        else
        {
            // Single area
            var area = ParseSingleArea(worksheet, rangeAddress);
            StartRow = area.StartRow;
            StartColumn = area.StartColumn;
            EndRow = area.EndRow;
            EndColumn = area.EndColumn;
            RangeType = area.RangeType;
        }

        // FormatConditions = new FormatConditionsProxy(this);
    }

    /// <summary>
    /// Parses a column range address (e.g., "A:E") when RangeType is already Column
    /// </summary>
    private Range ParseColumnRange(string address)
    {
        int sep = address.IndexOf(':');
        CellReference a;
        CellReference b;
        if (sep == -1)
        {
            a = new CellReference(address);
            b = a;
        }
        else
        {
            a = new CellReference(address.Substring(0, sep));
            b = new CellReference(address.Substring(sep + 1));
        }

        // Range uses 1-based indices (0 is reserved for headers)
        // CellReference already uses 1-based indices, so use directly
        int startColumn = a.Column == -1 ? 1 : a.Column;
        int endColumn = b.Column == -1 ? Worksheet.MaxColumnCount : b.Column;

        return new Range(Worksheet, RangeType.Column, startColumn, endColumn);
    }

    /// <summary>
    /// Parses a row range address (e.g., "1:5") when RangeType is already Row
    /// </summary>
    private Range ParseRowRange(string address)
    {
        int sep = address.IndexOf(':');
        CellReference a;
        CellReference b;
        if (sep == -1)
        {
            a = new CellReference(address);
            b = a;
        }
        else
        {
            a = new CellReference(address.Substring(0, sep));
            b = new CellReference(address.Substring(sep + 1));
        }

        // Range uses 1-based indices (0 is reserved for headers)
        // CellReference already uses 1-based indices, so use directly
        int startRow = a.Row == -1 ? 1 : a.Row;
        int endRow = b.Row == -1 ? Worksheet.MaxRowCount : b.Row;

        return new Range(Worksheet, RangeType.Row, startRow, endRow);
    }

    private static Range ParseSingleArea(IWorksheet worksheet, string rangeAddress)
    {
        int sep = rangeAddress.IndexOf(':');
        CellReference a;
        CellReference b;
        if (sep == -1)
        {
            a = new CellReference(rangeAddress);
            b = a;
        }
        else
        {
            a = new CellReference(rangeAddress.Substring(0, sep));
            b = new CellReference(rangeAddress.Substring(sep + 1));
            Debug.Assert(a.Type == b.Type);
        }

        RangeType rangeType = (RangeType)a.Type;

        // Range uses 1-based indices (0 is reserved for headers)
        // CellReference already uses 1-based indices, so use directly
        int startRow = a.Row == -1 ? -1 : a.Row;
        int startColumn = a.Column == -1 ? -1 : a.Column;
        int endRow = b.Row == -1 ? -1 : b.Row;
        int endColumn = b.Column == -1 ? -1 : b.Column;

        switch (rangeType)
        {
            case RangeType.Row:
                return new Range(worksheet, RangeType.Row, startRow, endRow);
            case RangeType.Column:
                return new Range(worksheet, RangeType.Column, startColumn, endColumn);
            default:
                return new Range(worksheet, startRow, startColumn, endRow, endColumn);
        }
    }

    #region Indexers

    public IRange this[int index]
    {
        get
        {
            return RangeType switch
            {
                RangeType.Row => new Range(Worksheet, RangeType.Row, index, index),
                RangeType.Column => new Range(Worksheet, RangeType.Column, index, index),
                _ => new Range(Worksheet, index, index, index, index)
            };
        }
    }

    public IRange this[int row, int column] => new Range(Worksheet, row, column, row, column);

    public IRange this[int startRow, int startColumn, int endRow, int endColumn] => new Range(Worksheet, startRow, startColumn, endRow, endColumn);

    public IRange this[string address]
    {
        get
        {
            // If RangeType is already Column or Row, maintain that type and parse accordingly
            if (RangeType == RangeType.Column)
            {
                return ParseColumnRange(address);
            }
            else if (RangeType == RangeType.Row)
            {
                return ParseRowRange(address);
            }
            else
            {
                // For Cell or All types, use standard parsing
                return new Range(Worksheet, address);
            }
        }
    }

    #endregion

    #region Properties

    public int StartRow { get; }
    public int StartColumn { get; }
    public int EndRow { get; }
    public int EndColumn { get; }
    public int RowCount => EndRow - StartRow + 1;
    public int ColumnCount => EndColumn - StartColumn + 1;
    internal bool IsSingleCell => (StartRow == EndRow && StartColumn == EndColumn);

    /// <summary>
    /// Gets the total number of cells in the range
    /// For multiple areas, returns the sum of cells in all areas
    /// </summary>
    public int Count
    {
        get
        {
            int total = RowCount * ColumnCount;
            Range? current = Next;
            while (current != null)
            {
                total += (current.EndRow - current.StartRow + 1) * (current.EndColumn - current.StartColumn + 1);
                current = current.Next;
            }

            return total;
        }
    }

    public IDisplayFormat DisplayFormat
    {
        get
        {
            DisplayFormat displayFormat = new DisplayFormat();
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            IRange range = Worksheet.Cells[rowIndex, columnIndex];
            IStyle? style = null;
            string styleName = range.Style;
            style = Workbook.Styles[styleName];


            return displayFormat;
        }
    }

    public IStyle DisplayStyle
    {
        get
        {
            IStyle? style = null;
            string styleName = Worksheet.Cells[StartRow, StartColumn].Style;
            style = Workbook.Styles[styleName];
            Debug.Assert(style != null);
            style = (IStyle)style.Clone();
            if (NumberFormat is not null)
            {
                style.NumberFormat = NumberFormat;
                style.IncludeNumber = true;
            }

            if (this.Interior is not null)
            {
                style.Interior = this.Interior;
                style.IncludePatterns = true;
            }
            if (this.Font is not null)
            {
                style.Font = this.Font;
                style.IncludeFont = true;
            }

            if (this.Borders is not null)
            {
                style.Borders = this.Borders;
                style.IncludeBorder = true;
            }
            return style;
        }
    }



    public string? Text
    {
        get
        {
            string? result = null;
            ISheetModel<string> textSheetModel = WorksheetImpl.TextSheetModel;
            IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
            result = textSheetModel.GetValue(StartRow, StartColumn);
            if (result != null)
            {
                return result;
            }

            var mergedCell = mergedCellsModel.GetMergedCell(StartRow, StartColumn);
            if (mergedCell != null)
            {
                return GetFormattedText(mergedCell.StartRow, mergedCell.StartColumn);
            }

            return GetFormattedText(StartRow, StartColumn);
        }
    }

    public object? Value
    {
        get
        {
            ISheetModel<object> valueSheetModel = WorksheetImpl.ValueSheetModel;
            IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;

            var mergedCell = mergedCellsModel.GetMergedCell(StartRow, StartColumn);
            if (mergedCell != null)
            {
                return valueSheetModel.GetValue(mergedCell.StartRow, mergedCell.StartColumn);
            }

            return valueSheetModel.GetValue(StartRow, StartColumn);
        }
        set
        {
            Worksheet ws = WorksheetImpl;
            ws.BeginUndoGroup("Set Value");
            try
            {
                Range? current = this;
                while (current != null)
                {
                    ws.ExecuteCommand(new SetRangeValueCommand(ws, current.StartRow, current.StartColumn,
                        current.EndRow, current.EndColumn, value));
                    current = current.Next;
                }
                ws.OnChange(this);
            }
            finally
            {
                ws.EndUndoGroup();
            }
        }
    }

    public string? Formula
    {
        get
        {
            ISheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;
            if (IsSingleCell)
            {
                return formulaSheetModel.GetValue(StartRow, StartColumn);
            }
            return null;
        }
        set
        {
            ISheetModel<string> textSheetModel = WorksheetImpl.TextSheetModel;
            ISheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;
            ISheetModel<object> valueSheetModel = WorksheetImpl.ValueSheetModel;
            IEnumerator<(int, int)> enumerator = GetCellEnumerator();
            var calcEngine = WorksheetImpl.CalcEngine;
            var previousFormulaCell = calcEngine.FormulaCell;
            try
            {
                while (enumerator.MoveNext())
                {
                    (int row, int col) = enumerator.Current;

                    if (value is null)
                    {
                        formulaSheetModel.DeleteValue(row, col);
                    }
                    else
                    {
                        formulaSheetModel.SetValue(row, col, value);
                        calcEngine.FormulaCell = (row, col);
                        object? result = calcEngine.Evaluate(value);
                        valueSheetModel.SetValue(row, col, result);
                        textSheetModel.SetValue(row, col, result?.ToString() ?? string.Empty);
                    }
                }
            }
            finally
            {
                calcEngine.FormulaCell = previousFormulaCell;
            }
        }
    }

    public string? FormulaArray { get; set; }

    public string? NumberFormat
    {
        get
        {
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            NonOverlappingRectangleTree<IStyle> styleModel = WorksheetImpl.LocalStyleModel;
            (Rectangle rectangle, IStyle Data)? styleValue = styleModel.SearchPoint(columnIndex, rowIndex);
            if (styleValue.HasValue)
            {
                IStyle style = styleValue.Value.Data;
                if (style.IncludeNumber)
                {
                    return style.NumberFormat;
                }
            }
            return null;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                WorksheetImpl,
                this.ToRectangle(),
                RangeStyleProperty.NumberFormat,
                value,
                presentationName: "Number Format"));
        }
    }

    public IComment Comment { get; } = null!;

    public double RowHeight
    {
        get
        {
            ISheetIntervalModel<double?> rowHeightModel = WorksheetImpl.RowHeightModel;

            double? height = rowHeightModel.GetValue(StartRow);

            return height ?? UnitConverter.GetDefaultRowHeightPoints();
        }
        set
        {
            // 根据 Excel 规范：行高最大支持 409 磅
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Row height cannot be negative.");
            if (value > Consts.MaxRowHeight)
                throw new ArgumentOutOfRangeException(nameof(value),
                    $"Row height cannot be greater than {Consts.MaxRowHeight} points (Excel maximum).");

            ISheetIntervalModel<double?> rowHeightModel = WorksheetImpl.RowHeightModel;
            short twips = UnitConverter.PointsToTwips(value);

            // 如果是行范围或单元格范围，设置范围内所有行的行高
            if (RangeType == RangeType.Row || RangeType == RangeType.Cell)
            {
                if (Next == null)
                {
                    // 单个连续范围：使用区间设置
                    rowHeightModel.SetValue(StartRow, EndRow, value);
                }
                else
                {
                    // 多区域范围：为每个区域设置
                    Range? current = this;
                    while (current != null)
                    {
                        rowHeightModel.SetValue(current.StartRow, current.EndRow, value);
                        current = current.Next;
                    }
                }


                WorksheetImpl.OnRowHeightChanged(StartRow, EndRow, twips);
            }
        }
    }

    /// <summary>
    /// Gets or sets the column width in character units (用户界面单位)
    /// Excel 中列宽以字符单位（character units）为单位
    /// 对于单元格范围，设置范围内所有列的列宽
    /// </summary>
    public double ColumnWidth
    {
        get
        {
            ISheetIntervalModel<double?> columnWidthModel = WorksheetImpl.ColumnWidthModel;
            double? width = columnWidthModel.GetValue(StartColumn);

            return width ?? UnitConverter.DefaultColumnWidthCharacters;
        }
        set
        {
            // 根据 Excel 规范：列宽最大支持 255 个字符
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Column width cannot be negative.");
            if (value > Consts.MaxColumnWidth)
                throw new ArgumentOutOfRangeException(nameof(value),
                    $"Column width cannot be greater than {Consts.MaxColumnWidth} characters (Excel maximum).");

            ISheetIntervalModel<double?> columnWidthModel = WorksheetImpl.ColumnWidthModel;
            columnWidthModel.SetValue(StartColumn, EndColumn, value);
            double widthPoints = UnitConverter.CharacterWidthToPoints(value);
            short widthTwips = UnitConverter.PointsToTwips(widthPoints);
            WorksheetImpl.OnColumnWidthChanged(StartColumn, EndColumn, widthTwips);
        }
    }

    public long Row { get; }
    public IRange Rows => new Range(Worksheet, RangeType.Row, StartRow, StartColumn, EndRow, EndColumn);
    public long Column { get; }
    public IRange Columns => new Range(Worksheet, RangeType.Column, StartRow, StartColumn, EndRow, EndColumn);
    public IRange EntireRow { get; } = null!;
    public IBorders Borders => BordersProxy.Create(this);
    public IFont Font => FontPrivateProxy.Create(this);
    public IInterior Interior => InteriorPrivateProxy.Create(this);

    public bool HasFormula
    {
        get
        {
            ISheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;

            IEnumerator<(int, int)> enumerator = this.GetCellEnumerator();
            while (enumerator.MoveNext())
            {
                (int row, int col) = enumerator.Current;
                if (formulaSheetModel.GetValue(row, col) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool HasRichDataType { get; }
    static object EmptyObject = new object();

    public bool Hidden
    {
        get
        {
            ISheetModel<object> hiddenSheetModel = WorksheetImpl.HiddenSheetModel;
            return hiddenSheetModel.GetValue(StartRow, StartColumn) is not null;
        }
        set
        {
            ISheetModel<object> hiddenSheetModel = WorksheetImpl.HiddenSheetModel;
            if (value)
            {
                hiddenSheetModel.DeleteValue(StartRow, StartColumn);
            }
            else
            {
                hiddenSheetModel.SetValue(StartRow, StartColumn, EmptyObject);
            }

            WorksheetImpl.OnSheetLayoutMetricsInvalidated();
        }
    }

    /// <summary>
    /// Returns a Double value that represents the height of a range in points. Read-only.
    /// For multiple areas, returns the height of the bounding box.
    /// </summary>
    public double Height
    {
        get
        {
            ISheetIntervalModel<double?> rowHeightModel = WorksheetImpl.RowHeightModel;
            double totalHeight = 0.0;

            // For multiple areas, calculate the bounding box height
            if (Next != null)
            {
                int minRow = int.MaxValue;
                int maxRow = int.MinValue;

                // Find bounding box
                Range? current = this;
                while (current != null)
                {
                    if (current.StartRow < minRow) minRow = current.StartRow;
                    if (current.EndRow > maxRow) maxRow = current.EndRow;
                    current = current.Next;
                }

                // Sum up heights of all rows in the bounding box
                for (int row = minRow; row <= maxRow; row++)
                {
                    double? rowHeight = rowHeightModel.GetValue(row);
                    totalHeight += rowHeight ?? UnitConverter.DefaultRowHeightPoints;
                }
            }
            else
            {
                // Single area - sum up heights of all rows
                for (int row = StartRow; row <= EndRow; row++)
                {
                    double? rowHeight = rowHeightModel.GetValue(row);
                    totalHeight += rowHeight ?? UnitConverter.DefaultRowHeightPoints;
                }
            }

            return totalHeight;
        }
    }

    /// <summary>
    /// Returns a Double value that represents the width of a range in points. Read-only.
    /// For multiple areas, returns the width of the bounding box.
    /// </summary>
    public double Width
    {
        get
        {
            ISheetIntervalModel<double?> columnWidthModel = WorksheetImpl.ColumnWidthModel;
            double totalWidth = 0.0;

            // For multiple areas, calculate the bounding box width
            if (Next != null)
            {
                int minCol = int.MaxValue;
                int maxCol = int.MinValue;

                // Find bounding box
                Range? current = this;
                while (current != null)
                {
                    if (current.StartColumn < minCol) minCol = current.StartColumn;
                    if (current.EndColumn > maxCol) maxCol = current.EndColumn;
                    current = current.Next;
                }

                // Sum up widths of all columns in the bounding box
                for (int col = minCol; col <= maxCol; col++)
                {
                    double? colWidth = columnWidthModel.GetValue(col);
                    totalWidth += colWidth.HasValue
                        ? UnitConverter.CharacterWidthToPoints(colWidth.Value)
                        : UnitConverter.GetDefaultColumnWidthPoints();
                }
            }
            else
            {
                // Single area - sum up widths of all columns
                for (int col = StartColumn; col <= EndColumn; col++)
                {
                    double? colWidth = columnWidthModel.GetValue(col);
                    totalWidth += colWidth.HasValue
                        ? UnitConverter.CharacterWidthToPoints(colWidth.Value)
                        : UnitConverter.GetDefaultColumnWidthPoints();
                }
            }

            return totalWidth;
        }
    }

    /// <summary>
    /// Returns a Double value that represents the distance, in points, from the top edge of row 1 to the top edge of the range.
    /// For multiple areas, uses the first area.
    /// If the range starts at row 1 or before, returns 0.
    /// </summary>
    public double Top
    {
        get
        {
            // For multiple areas, use the first area (as per Excel VBA behavior)
            int startRow = StartRow;

            // If startRow is 0 or less, the range starts at or before row 1, so Top is 0
            if (startRow <= 1)
                return 0.0;

            ISheetIntervalModel<double?> rowHeightModel = WorksheetImpl.RowHeightModel;
            double totalHeight = 0.0;

            // Sum up heights of all rows from row 1 to the start row (exclusive)
            for (int row = 1; row < startRow; row++)
            {
                double? rowHeight = rowHeightModel.GetValue(row);
                totalHeight += rowHeight ?? UnitConverter.DefaultRowHeightPoints;
            }

            return totalHeight;
        }
    }

    /// <summary>
    /// Returns a Double value that represents the distance, in points, from the left edge of column 1 to the left edge of the range.
    /// For multiple areas, uses the first area.
    /// If the range starts at column 1 or before, returns 0.
    /// </summary>
    public double Left
    {
        get
        {
            // For multiple areas, use the first area (as per Excel VBA behavior)
            int startColumn = StartColumn;

            // If startColumn is 0 or less, the range starts at or before column 1, so Left is 0
            if (startColumn <= 1)
                return 0.0;

            ISheetIntervalModel<double?> columnWidthModel = WorksheetImpl.ColumnWidthModel;
            double totalWidth = 0.0;

            // Sum up widths of all columns from column 1 to the start column (exclusive)
            for (int col = 1; col < startColumn; col++)
            {
                double? colWidth = columnWidthModel.GetValue(col);
                totalWidth += colWidth.HasValue
                    ? UnitConverter.CharacterWidthToPoints(colWidth.Value)
                    : UnitConverter.GetDefaultColumnWidthPoints();
            }

            return totalWidth;
        }
    }

    /// <summary>
    /// Gets or sets the horizontal alignment for the range
    /// </summary>
    public XlHAlign HorizontalAlignment
    {
        get
        {
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
            (Rectangle Rect, IStyle Data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
            if (styleValue.HasValue)
            {
                IStyle style = styleValue.Value.Data;
                if (style.IncludeAlignment)
                {
                    return style.HorizontalAlignment;
                }
            }
            {
                NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                Debug.Assert(rectStyle1 != null);
                string styleName = rectStyle1.Value.data;
                IStyle style = Workbook.Styles[styleName];
                if (style.IncludePatterns)
                {
                    return style.HorizontalAlignment;
                }
            }
            //Debug.Assert(false);
            return XlHAlign.xlHAlignGeneral;
        }
        set
        {
            WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                WorksheetImpl,
                this.ToRectangle(),
                RangeStyleProperty.HorizontalAlignment,
                value,
                presentationName: "Horizontal Alignment"));
        }
    }

    /// <summary>
    /// Gets or sets the vertical alignment for the range
    /// </summary>
    public XlVAlign VerticalAlignment
    {
        get
        {
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
            (Rectangle Rect, IStyle Data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
            if (styleValue.HasValue)
            {
                IStyle style = styleValue.Value.Data;
                if (style.IncludeAlignment)
                {
                    return style.VerticalAlignment;
                }
            }
            {
                NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                Debug.Assert(rectStyle1 != null);
                string styleName = rectStyle1.Value.data;
                IStyle style = Workbook.Styles[styleName];
                if (style.IncludePatterns)
                {
                    return style.VerticalAlignment;
                }
            }
            //Debug.Assert(false);
            return XlVAlign.xlVAlignBottom;
        }
        set
        {
            WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                WorksheetImpl,
                this.ToRectangle(),
                RangeStyleProperty.VerticalAlignment,
                value,
                presentationName: "Vertical Alignment"));
        }
    }

    public IHyperlinks Hyperlinks => Worksheet.Hyperlinks;

    public int IndentLevel { get; set; }


    public string Style
    {
        get
        {
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
            (Rectangle Rect, string Data)? styleValue = styleModel.SearchPoint(columnIndex, rowIndex);
            if (styleValue.HasValue)
            {
                return styleValue.Value.Data;
            }
            return string.Empty;
        }
        set
        {
            IStyle? style = WorkbookImpl.Styles[value] ?? throw new ArgumentException("Invalid style name");
            Rectangle rect = this.ToRectangle();
            NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
            styleModel.Insert(rect, value);

            NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
            localStyleModel.Delete(rect);
        }
    }

    public XlOrientation Orientation
    {
        get
        {
            int rowIndex = StartRow;
            int columnIndex = StartColumn;
            NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
            (Rectangle rect, IStyle Data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
            if (styleValue.HasValue)
            {
                IStyle style = styleValue.Value.Data;
                return style.Orientation;
            }

            {
                NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                if (!styleValue1.HasValue) return XlOrientation.xlHorizontal;
                string styleName = styleValue1.Value.data;
                IStyle style = WorkbookImpl.Styles[styleName];
                return style.Orientation;
            }
        }
        set
        {
            NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
            IStyle style = global::Griddy.Spreadsheet.Style.CreateStyleWithIncludeFalse();
            style.Orientation = value;
            localStyleModel.Insert(this.ToRectangle(), style);
        }
    }
    #endregion

    #region Methods

    public string Address(bool rowAbsolute = true, bool columnAbsolute = true,
        XlReferenceStyle referenceStyle = XlReferenceStyle.xlA1, bool external = false,
        IRange? relativeTo = null)
    {
        // If multiple areas, return comma-separated addresses
        if (Next != null)
        {
            var addresses = new List<string>();
            Range? current = this;
            while (current != null)
            {
                addresses.Add(current.GetSingleAreaAddress(rowAbsolute, columnAbsolute, referenceStyle, external,
                    relativeTo));
                current = current.Next;
            }

            return string.Join(",", addresses);
        }

        // Single area
        return GetSingleAreaAddress(rowAbsolute, columnAbsolute, referenceStyle, external, relativeTo);
    }

    private string GetSingleAreaAddress(bool rowAbsolute, bool columnAbsolute,
        XlReferenceStyle referenceStyle, bool external, IRange? relativeTo)
    {
        int startRow = StartRow;
        int startColumn = StartColumn;
        int endRow = EndRow;
        int endColumn = EndColumn;
        bool isRelative = relativeTo != null;

        if (relativeTo is not null)
        {
            startRow -= relativeTo.StartRow;
            startColumn -= relativeTo.StartColumn;
            endRow -= relativeTo.EndRow;
            endColumn -= relativeTo.EndColumn;
        }

        StringBuilder stringBuilder = new();
        {
            // Cell range
            // Range uses 1-based indices, ConvertNumberToColString expects 1-based indices
            string startColStr = CellReference.ConvertNumberToColString(startColumn);
            string endColStr = CellReference.ConvertNumberToColString(endColumn);
            // Row numbers are already 1-based
            string startRowStr = startRow.ToString();
            string endRowStr = endRow.ToString();

            if (rowAbsolute && !isRelative)
            {
                startRowStr = "$" + startRowStr;
                endRowStr = "$" + endRowStr;
            }

            if (columnAbsolute && !isRelative)
            {
                startColStr = "$" + startColStr;
                endColStr = "$" + endColStr;
            }

            if (referenceStyle == XlReferenceStyle.xlR1C1)
            {
                // R1C1 format
                if (IsSingleCell)
                {
                    // Single cell
                    if (isRelative)
                    {
                        stringBuilder.Append("R[");
                        stringBuilder.Append(startRow);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("R");
                        stringBuilder.Append(startRow);
                    }

                    if (isRelative)
                    {
                        stringBuilder.Append("C[");
                        stringBuilder.Append(startColumn);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("C");
                        stringBuilder.Append(startColumn);
                    }
                }
                else
                {
                    // Range
                    // Start cell
                    if (isRelative)
                    {
                        stringBuilder.Append("R[");
                        stringBuilder.Append(startRow);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("R");
                        stringBuilder.Append(startRow);
                    }

                    if (isRelative)
                    {
                        stringBuilder.Append("C[");
                        stringBuilder.Append(startColumn);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("C");
                        stringBuilder.Append(startColumn);
                    }

                    stringBuilder.Append(':');

                    // End cell
                    if (isRelative)
                    {
                        stringBuilder.Append("R[");
                        stringBuilder.Append(endRow);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("R");
                        stringBuilder.Append(endRow);
                    }

                    if (isRelative)
                    {
                        stringBuilder.Append("C[");
                        stringBuilder.Append(endColumn);
                        stringBuilder.Append("]");
                    }
                    else
                    {
                        // Absolute reference
                        stringBuilder.Append("C");
                        stringBuilder.Append(endColumn);
                    }
                }
            }
            else // xlA1
            {
                // A1 format
                if (startRow == endRow && startColumn == endColumn)
                {
                    // Single cell
                    stringBuilder.Append(startColStr);
                    stringBuilder.Append(startRowStr);
                }
                else
                {
                    // Range
                    stringBuilder.Append(startColStr);
                    stringBuilder.Append(startRowStr);
                    stringBuilder.Append(':');
                    stringBuilder.Append(endColStr);
                    stringBuilder.Append(endRowStr);
                }
            }
        }

        if (external)
        {
            stringBuilder.Insert(0, "'" + Worksheet.Name + "'!");
        }

        return stringBuilder.ToString();
    }

    public void AddComment(string comment)
    {
        throw new NotImplementedException();
    }

    public void Merge(bool across = false)
    {
        Worksheet ws = WorksheetImpl;
        ws.ExecuteCommand(new MergeCellsCommand(ws, StartRow, StartColumn, EndRow, EndColumn, across));
    }

    /// <summary>
    /// 取消合并当前范围的单元格
    /// </summary>
    public void UnMerge()
    {
        Worksheet ws = WorksheetImpl;
        // Excel 行为：对任意属于合并区域的单元格 UnMerge 都会取消整块合并
        ws.ExecuteCommand(new UnmergeCellsCommand(ws, StartRow, StartColumn));
    }

    public bool MergeCells
    {
        get
        {
            IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;

            if (IsSingleCell)
            {
                return mergedCellsModel.GetMergedCell(StartRow, StartColumn) != null;
            }

            // 检查范围内的所有单元格
            IEnumerator<(int, int)> enumerator = GetCellEnumerator();
            while (enumerator.MoveNext())
            {
                (int row, int col) = enumerator.Current;
                if (mergedCellsModel.GetMergedCell(row, col) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public IRange MergeArea
    {
        get
        {
            IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
            mergedCellsModel.GetMergedCell(StartRow, StartColumn, EndRow, EndColumn);
            IRange? range = mergedCellsModel.GetMergedCell(StartRow, StartColumn);
            return range ?? this;
        }
    }

    /// <summary>
    /// Returns an Areas collection that represents all the ranges in a multiple-area selection. Read-only.
    /// For a single selection, the Areas collection contains one object—the original Range object itself.
    /// For a multiple-area selection, the Areas collection contains one object for each selected area.
    /// </summary>
    public IAreas Areas => new Areas(this);

    public void AutoFit()
    {
        if (WorksheetImpl.WorksheetUI is null)
        {
            throw new InvalidOperationException("AutoFit requires the worksheet to be bound to UI. Call IWorksheetUI.BindWorksheet before calling AutoFit.");
        }

        AutoFitColumns();
        AutoFitRows();
    }

    private void AutoFitColumns()
    {
        IWorksheetUI worksheetUi = WorksheetImpl.WorksheetUI!;
        ISheetIntervalModel<double?> columnWidthModel = WorksheetImpl.ColumnWidthModel;
        float zoom = WorksheetImpl.Zoom;
        Dictionary<int, double> maxWidthPerColumn = new();

        foreach ((int row, int col) in EnumerateLogicalCells())
        {
            IRange cell = Worksheet.Cells[row, col];
            object? value = cell.Value;
            string? text = cell.Text;

            if (Worksheet.Rows[row].Hidden || Worksheet.Columns[col].Hidden)
                continue;


            // Same view selection as painting: value type when set (so PreferredSize matches what is drawn).
            ICellView view;
            if (value is not null)
                view = worksheetUi.GetCellView(value.GetType());
            else if (!string.IsNullOrEmpty(text))
                view = worksheetUi.GetCellView(typeof(string));
            else
                continue;
            view.Range = cell;
            Size preferredSize = view.PreferredSize;

            // PreferredSize is in logical pixels; model column width is Excel character units.
            IRange merge = cell.MergeArea;
            double widthCharsTotal = UnitConverter.PixelsToCharacterWidth(preferredSize.Width / Math.Max(zoom, 0.01f));
            widthCharsTotal = Math.Max(widthCharsTotal, 1.0);
            if (merge.Count > 1 && merge.ColumnCount > 1)
                widthCharsTotal = Math.Min(widthCharsTotal, Consts.MaxColumnWidth * merge.ColumnCount);
            else
                widthCharsTotal = Math.Min(widthCharsTotal, Consts.MaxColumnWidth);

            if (merge.Count > 1 && merge.ColumnCount > 1)
            {
                // Treat merged area as one cell: split required total width across merged columns (Excel-like).
                double sumCurrentChars = 0.0;
                for (int c = merge.StartColumn; c <= merge.EndColumn; c++)
                {
                    double? w = columnWidthModel.GetValue(c);
                    sumCurrentChars += w ?? UnitConverter.DefaultColumnWidthCharacters;
                }

                double scale = sumCurrentChars > 0 ? widthCharsTotal / sumCurrentChars : 1.0;
                for (int c = merge.StartColumn; c <= merge.EndColumn; c++)
                {
                    double? wModel = columnWidthModel.GetValue(c);
                    double baseChars = wModel ?? UnitConverter.DefaultColumnWidthCharacters;
                    double newChars = baseChars * scale;
                    newChars = Math.Max(newChars, 1.0);
                    newChars = Math.Min(newChars, Consts.MaxColumnWidth);
                    if (!maxWidthPerColumn.TryGetValue(c, out double currentMax) || newChars > currentMax)
                        maxWidthPerColumn[c] = newChars;
                }
            }
            else
            {
                if (!maxWidthPerColumn.TryGetValue(col, out double currentMax) || widthCharsTotal > currentMax)
                    maxWidthPerColumn[col] = widthCharsTotal;
            }
        }

        foreach (var kvp in maxWidthPerColumn)
        {
            int col = kvp.Key;
            columnWidthModel.SetValue(col, col, kvp.Value);
        }
    }

    private void AutoFitRows()
    {
        IWorksheetUI worksheetUi = WorksheetImpl.WorksheetUI!;
        ISheetIntervalModel<double?> rowHeightModel = WorksheetImpl.RowHeightModel;
        float zoom = WorksheetImpl.Zoom;
        Dictionary<int, double> maxHeightPerRow = new();

        foreach ((int row, int col) in EnumerateLogicalCells())
        {
            IRange cell = Worksheet.Cells[row, col];
            object? value = cell.Value;
            string? text = cell.Text;
            if (value is null && string.IsNullOrEmpty(text))
                continue;
            if (Worksheet.Rows[row].Hidden || Worksheet.Columns[col].Hidden)
                continue;
            ICellView view;
            if (value is not null)
                view = worksheetUi.GetCellView(value.GetType());
            else if (!string.IsNullOrEmpty(text))
                view = worksheetUi.GetCellView(typeof(string));
            else
                continue;
            view.Range = cell;
            Size preferredSize = view.PreferredSize;

            IRange merge = cell.MergeArea;
            double heightPoints = UnitConverter.PixelsToPoints(preferredSize.Height / Math.Max(zoom, 0.01f));
            heightPoints = Math.Max(heightPoints, UnitConverter.GetDefaultRowHeightPoints());
            heightPoints = Math.Min(heightPoints, Consts.MaxRowHeight);

            if (merge.Count > 1 && merge.RowCount > 1)
            {
                double sumCurrentPoints = 0.0;
                for (int r = merge.StartRow; r <= merge.EndRow; r++)
                {
                    double? h = rowHeightModel.GetValue(r);
                    sumCurrentPoints += h ?? UnitConverter.DefaultRowHeightPoints;
                }

                double scale = sumCurrentPoints > 0 ? heightPoints / sumCurrentPoints : 1.0;
                for (int r = merge.StartRow; r <= merge.EndRow; r++)
                {
                    double? hModel = rowHeightModel.GetValue(r);
                    double basePts = hModel ?? UnitConverter.DefaultRowHeightPoints;
                    double newPts = basePts * scale;
                    newPts = Math.Max(newPts, UnitConverter.GetDefaultRowHeightPoints());
                    newPts = Math.Min(newPts, Consts.MaxRowHeight);
                    if (!maxHeightPerRow.TryGetValue(r, out double currentMax) || newPts > currentMax)
                        maxHeightPerRow[r] = newPts;
                }
            }
            else
            {
                if (!maxHeightPerRow.TryGetValue(row, out double currentMax) || heightPoints > currentMax)
                    maxHeightPerRow[row] = heightPoints;
            }
        }

        foreach (var kvp in maxHeightPerRow)
        {
            int row = kvp.Key;
            rowHeightModel.SetValue(row, row, kvp.Value);
        }
    }

    public void Calculate()
    {
        ISheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;
        ISheetModel<object> valueSheetModel = WorksheetImpl.ValueSheetModel;
        ISheetModel<string> textSheetModel = WorksheetImpl.TextSheetModel;
        IEnumerator<(int, int)> enumerator = this.GetCellEnumerator();

        var calcEngine = WorksheetImpl.CalcEngine;
        var previousFormulaCell = calcEngine.FormulaCell;
        try
        {
            while (enumerator.MoveNext())
            {
                (int row, int col) = enumerator.Current;
                string? formula = formulaSheetModel.GetValue(row, col);
                if (formula is null) continue;
                calcEngine.FormulaCell = (row, col);
                object? value = calcEngine.Evaluate(formula);
                if (value is null) continue;
                valueSheetModel.SetValue(row, col, value);

                (Rectangle rect, IStyle Data)? rectData = WorksheetImpl.LocalStyleModel.SearchPoint(col, row);
                string? numberFormatString = null;
                if (rectData.HasValue)
                {
                    numberFormatString = rectData.Value.Data.NumberFormat;
                }

                if (numberFormatString != null && !string.IsNullOrEmpty(numberFormatString))
                {
                    Format.NumberFormat numberFormat = new(numberFormatString);
                    string formattedText = numberFormat.Format(value);
                    textSheetModel.SetValue(row, col, formattedText);
                }
                else
                {
                    string? textValue = value.ToString();
                    textSheetModel.SetValue(row, col, textValue ?? string.Empty);
                }
            }
        }
        finally
        {
            calcEngine.FormulaCell = previousFormulaCell;
        }
    }

    public void Insert(XlInsertShiftDirection shift, XlInsertFormatOrigin copyOrigin)
    {
        if (RangeType == RangeType.All)
        {
            throw new InvalidOperationException("Cannot insert in entire worksheet range");
        }

        // Determine insert mode based on copyOrigin
        KCRTree<IStyle>.InsertMode insertMode = copyOrigin switch
        {
            XlInsertFormatOrigin.xlFormatFromLeftOrAbove => KCRTree<IStyle>.InsertMode.CopyPrevious,
            XlInsertFormatOrigin.xlFormatFromRightOrBelow => KCRTree<IStyle>.InsertMode.CopyCurrent,
            _ => KCRTree<IStyle>.InsertMode.DefaultInsertMode
        };

        switch (shift)
        {
            case XlInsertShiftDirection.xlDown:
                InsertRows(insertMode);
                break;
            case XlInsertShiftDirection.xlToRight:
                InsertColumns(insertMode);
                break;
            default:
                throw new ArgumentException($"Unsupported shift direction: {shift}");
        }
    }

    private void InsertRows(KCRTree<IStyle>.InsertMode insertMode)
    {
        int rowCount = EndRow - StartRow + 1;

        // Shift data in sheet models that support ISheetExModel
        if (WorksheetImpl.FormulaSheetModel is ISheetExModel formulaModel)
            formulaModel.InsertRows(StartRow, rowCount);
        if (WorksheetImpl.ValueSheetModel is ISheetExModel valueModel)
            valueModel.InsertRows(StartRow, rowCount);
        if (WorksheetImpl.TextSheetModel is ISheetExModel textModel)
            textModel.InsertRows(StartRow, rowCount);
        if (WorksheetImpl.FormatConditionStyleModel is ISheetExModel formatModel)
            formatModel.InsertRows(StartRow, rowCount);
        if (WorksheetImpl.HiddenSheetModel is ISheetExModel hiddenModel)
            hiddenModel.InsertRows(StartRow, rowCount);

        // TODO: Implement style shifting logic for LocalStyleModel, StyleModel, and FormatConditionsModel
        // These models use NonOverlappingRectangleTree which doesn't have shift operations
        // Need to implement custom shift logic or use alternative approach
    }

    private void InsertColumns(KCRTree<IStyle>.InsertMode insertMode)
    {
        int colCount = EndColumn - StartColumn + 1;

        // Shift data in sheet models that support ISheetExModel
        if (WorksheetImpl.FormulaSheetModel is ISheetExModel formulaModel)
            formulaModel.InsertColumns(StartColumn, colCount);
        if (WorksheetImpl.ValueSheetModel is ISheetExModel valueModel)
            valueModel.InsertColumns(StartColumn, colCount);
        if (WorksheetImpl.TextSheetModel is ISheetExModel textModel)
            textModel.InsertColumns(StartColumn, colCount);
        if (WorksheetImpl.FormatConditionStyleModel is ISheetExModel formatModel)
            formatModel.InsertColumns(StartColumn, colCount);
        if (WorksheetImpl.HiddenSheetModel is ISheetExModel hiddenModel)
            hiddenModel.InsertColumns(StartColumn, colCount);

        // TODO: Implement style shifting logic for LocalStyleModel, StyleModel, and FormatConditionsModel
        // These models use NonOverlappingRectangleTree which doesn't have shift operations
        // Need to implement custom shift logic or use alternative approach
    }

    public void Delete(XlDeleteShiftDirection shift)
    {

    }


    public IRange Find()
    {
        throw new NotImplementedException();
    }

    public void Clear()
    {
        if (RangeType == RangeType.All)
        {
            WorksheetImpl.FormulaSheetModel.Clear();
            WorksheetImpl.ValueSheetModel.Clear();
            WorksheetImpl.TextSheetModel.Clear();
        }
        else
        {
            ClearComments();
            ClearContents();
        }
    }

    public void ClearComments()
    {
        throw new NotImplementedException();
    }

    public void ClearHyperlinks()
    {
        WorksheetImpl.HyperlinkRangeModel.Clear();
        WorksheetImpl.Hyperlinks.Clear();
    }

    public void ClearFormulas()
    {
        AbstractSheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;
        AbstractSheetModel<string> textSheetModel = WorksheetImpl.TextSheetModel;
        formulaSheetModel.DeleteValue(StartRow, StartColumn, EndRow, EndColumn);
        textSheetModel.DeleteValue(StartRow, StartColumn, EndRow, EndColumn);
    }

    public void ClearContents()
    {
        Worksheet ws = WorksheetImpl;
        ws.BeginUndoGroup("Clear Contents");
        try
        {
            Range? current = this;
            while (current != null)
            {
                ws.ExecuteCommand(new ClearContentsCommand(ws, current.StartRow, current.StartColumn, current.EndRow,
                current.EndColumn));
                current = current.Next;
            }
        }
        finally
        {
            ws.EndUndoGroup();
        }
    }

    private string? GetFormattedText(int row, int column)
    {
        ISheetModel<string> formulaSheetModel = WorksheetImpl.FormulaSheetModel;
        ISheetModel<object> valueSheetModel = WorksheetImpl.ValueSheetModel;
        ISheetModel<string> textSheetModel = WorksheetImpl.TextSheetModel;

        string? formula = formulaSheetModel.GetValue(row, column);
        if (!string.IsNullOrEmpty(formula))
        {
            // 如果有公式，返回计算后的文本
            string? text = textSheetModel.GetValue(row, column);
            if (!string.IsNullOrEmpty(text))
            {
                return text;
            }
        }

        // 获取单元格值
        object? value = valueSheetModel.GetValue(row, column);
        if (value == null)
        {
            return null;
        }

        if (value is RichString)
        {
            return null;
        }

        if (value is MarkdownValue)
        {
            return null;
        }

        if (value is SimpleRichString)
        {
            return null;
        }

        string? numberFormat = NumberFormat;
        if (numberFormat is not null)
        {
            NumberFormatter numberFormatter = new NumberFormatter(numberFormat);
            return numberFormatter.Format(value);
        }

        return value.ToString() ?? string.Empty;
    }


    /// <summary>
    /// Adds a new area to the range (for non-contiguous ranges)
    /// </summary>
    internal void AddArea(Range area)
    {
        if (!area.Worksheet.Equals(Worksheet))
            throw new ArgumentException("All areas must belong to the same worksheet.");

        // Find the last range in the linked list
        Range? current = this;
        while (current.Next != null)
        {
            current = current.Next;
        }

        current.Next = area;
    }

    /// <summary>
    /// Creates a range with multiple areas from a collection of ranges
    /// </summary>
    internal static Range CreateMultiAreaRange(IWorksheet worksheet, IEnumerable<Range> areas)
    {
        var firstArea = areas.FirstOrDefault();
        if (firstArea == null)
            throw new ArgumentException("At least one area is required.");

        var multiAreaRange = new Range(worksheet, firstArea.StartRow, firstArea.StartColumn,
            firstArea.EndRow, firstArea.EndColumn);

        // Link remaining areas using Next property
        Range? current = multiAreaRange;
        foreach (var area in areas.Skip(1))
        {
            current.Next = area;
            current = area;
        }

        return multiAreaRange;
    }

    private static string FormatValue(object? value, string formatCode)
    {
        if (value == null || string.IsNullOrEmpty(formatCode))
        {
            return value?.ToString() ?? string.Empty;
        }

        try
        {
            var numberFormat = new NumberFormat(formatCode);
            return numberFormat.Format(value);
        }
        catch
        {
            // 如果格式化失败，返回原始值的字符串表示
            return value.ToString() ?? string.Empty;
        }
    }


    public IEnumerator<(int, int)> GetCellEnumerator()
    {
        Range? current = this;
        while (current != null)
        {
            for (int row = current.StartRow; row <= current.EndRow; row++)
            {
                for (int col = current.StartColumn; col <= current.EndColumn; col++)
                    yield return (row, col);
            }
            current = current.Next;
        }
    }

    /// <summary>
    /// Enumerates logical cells in the range; (row, col) are 1-based. Merged cells are returned only once (top-left cell).
    /// </summary>
    public IEnumerable<(int, int)> EnumerateLogicalCells()
    {
        IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
        Range? current = this;
        while (current != null)
        {
            for (int row = current.StartRow; row <= current.EndRow; row++)
            {
                for (int col = current.StartColumn; col <= current.EndColumn; col++)
                {
                    // For merged cells, yield only the top-left cell once
                    if (mergedCellsModel.GetMergedCell(row, col) != null)
                    {
                        if (mergedCellsModel.IsTopLeftCell(row, col))
                            yield return (row, col);
                    }
                    else
                        yield return (row, col);
                }
            }
            current = current.Next;
        }
    }

    /// <summary>
    /// 智能更新范围内的格式化文本
    /// 当 textSheetModel.Count 比较少时，只更新已有文本的单元格；否则遍历 Range 更新所有有值的单元格
    /// </summary>
    private void UpdateFormattedTextInRange(ISheetModel<object> valueSheetModel, ISheetModel<string> textSheetModel,
        string? numberFormat)
    {
        UpdateFormattedTextForRange(this, valueSheetModel, textSheetModel, numberFormat);
    }

    /// <summary>
    /// 为指定 Range 智能更新格式化文本
    /// 当 textSheetModel.Count 比较少时，只更新已有文本的单元格；否则遍历 Range 更新所有有值的单元格
    /// </summary>
    private static void UpdateFormattedTextForRange(Range range, ISheetModel<object> valueSheetModel,
        ISheetModel<string> textSheetModel, string? numberFormat)
    {
        if (string.IsNullOrEmpty(numberFormat))
            return;

        int rangeCellCount = range.Count;
        int textModelCount = textSheetModel.Count;

        // 如果 textSheetModel 里的数据少，只更新已有文本的单元格（减少 SetValue 调用）
        if (textModelCount < rangeCellCount)
        {
            // 遍历 Range，但只处理在 textSheetModel 中已经有值的单元格
            IEnumerator<(int, int)> enumerator = range.GetCellEnumerator();
            while (enumerator.MoveNext())
            {
                (int row, int col) = enumerator.Current;
                // 只处理在 textSheetModel 中已经有值的单元格
                string? existingText = textSheetModel.GetValue(row, col);
                if (existingText != null)
                {
                    object? cellValue = valueSheetModel.GetValue(row, col);
                    if (cellValue != null)
                    {
                        string formattedText = FormatValue(cellValue, numberFormat);
                        textSheetModel.SetValue(row, col, formattedText);
                    }
                }
            }
        }
        else
        {
            // 如果区域内单元格数量少，遍历 Range（处理所有有值的单元格）
            UpdateFormattedTextByRangeForRange(range, valueSheetModel, textSheetModel, numberFormat);
        }
    }

    /// <summary>
    /// 通过遍历 Range 来更新格式化文本
    /// </summary>
    private void UpdateFormattedTextByRange(ISheetModel<object> valueSheetModel, ISheetModel<string> textSheetModel,
        string? numberFormat)
    {
        UpdateFormattedTextByRangeForRange(this, valueSheetModel, textSheetModel, numberFormat);
    }

    /// <summary>
    /// 通过遍历指定 Range 来更新格式化文本
    /// </summary>
    private static void UpdateFormattedTextByRangeForRange(Range range, ISheetModel<object> valueSheetModel,
        ISheetModel<string> textSheetModel, string? numberFormat)
    {
        if (string.IsNullOrEmpty(numberFormat))
            return;

        IEnumerator<(int, int)> enumerator = range.GetCellEnumerator();
        while (enumerator.MoveNext())
        {
            (int row, int col) = enumerator.Current;
            object? cellValue = valueSheetModel.GetValue(row, col);
            if (cellValue != null)
            {
                string formattedText = FormatValue(cellValue, numberFormat);
                textSheetModel.SetValue(row, col, formattedText);
            }
        }
    }
    #endregion

    #region IEquatable<IRange>  
    /// <summary>
    /// Determines if the current range is equal to another range.
    /// </summary>
    /// <param name="other">The range to compare with.</param>
    /// <returns>True if the ranges are equal, false otherwise.</returns>
    public bool Equals(IRange? other) =>
        other is not null &&
        Worksheet.Equals(other.Worksheet) &&
        StartRow == other.StartRow &&
        StartColumn == other.StartColumn &&
        EndRow == other.EndRow &&
        EndColumn == other.EndColumn;
    #endregion

    #region ICloneable
    /// <summary>
    /// Creates a shallow copy of the Range object, including all areas in a multi-area range.
    /// </summary>
    /// <returns>A new Range object that is a copy of the current instance.</returns>
    public object Clone()
    {
        // Clone the current range
        var clonedRange = new Range(
            Worksheet,
            RangeType,
            StartRow,
            StartColumn,
            EndRow,
            EndColumn
        );

        // If there are multiple areas, recursively clone the linked list
        if (Next != null)
        {
            Range? currentOriginal = Next;
            Range? currentCloned = clonedRange;

            while (currentOriginal != null)
            {
                var clonedNext = new Range(
                    currentOriginal.Worksheet,
                    currentOriginal.RangeType,
                    currentOriginal.StartRow,
                    currentOriginal.StartColumn,
                    currentOriginal.EndRow,
                    currentOriginal.EndColumn
                );

                currentCloned.Next = clonedNext;
                currentCloned = clonedNext;
                currentOriginal = currentOriginal.Next;
            }
        }

        return clonedRange;
    }
    #endregion

    #region overrides

    public override int GetHashCode()
    {
        if (Next != null)
        {
            int hash = HashCode.Combine(Worksheet, StartRow, StartColumn, EndRow, EndColumn);
            Range? current = Next;
            while (current != null)
            {
                hash = HashCode.Combine(hash, current.StartRow, current.StartColumn, current.EndRow, current.EndColumn);
                current = current.Next;
            }

            return hash;
        }

        return HashCode.Combine(Worksheet, StartRow, StartColumn, EndRow, EndColumn);
    }


    public override bool Equals(object? obj)
    {
        if (obj is null)
            return false;
        if (obj is not Range other)
            return false;

        // For multi-area ranges, check if all areas match
        if (Next != null || other.Next != null)
        {
            // Both must have same number of areas
            if (AreasCount != other.AreasCount)
                return false;

            // Compare each area
            Range? current1 = this;
            Range? current2 = other;
            while (current1 != null && current2 != null)
            {
                if (!current1.Worksheet.Equals(current2.Worksheet) ||
                    current1.StartRow != current2.StartRow ||
                    current1.StartColumn != current2.StartColumn ||
                    current1.EndRow != current2.EndRow ||
                    current1.EndColumn != current2.EndColumn)
                {
                    return false;
                }

                current1 = current1.Next;
                current2 = current2.Next;
            }

            return current1 == null && current2 == null;
        }

        // Single area comparison
        return Equals((IRange)other);
    }

    public static bool operator ==(Range? left, IRange? right)
    {
        if (left is null)
            return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Range? left, IRange? right)
    {
        return !(left == right);
    }

    public override string ToString()
    {
        return $"{Worksheet.Name}!{Address()}";
    }


    IEnumerator<IRange> IEnumerable<IRange>.GetEnumerator()
    {
        Range? current = this;
        while (current != null)
        {
            if (current.RangeType == RangeType.Cell)
            {
                for (int row = current.StartRow; row <= current.EndRow; row++)
                {
                    for (int col = current.StartColumn; col <= current.EndColumn; col++)
                    {
                        yield return new Range(Worksheet, row, col);
                    }
                }
            }
            else if (current.RangeType == RangeType.Row)
            {
                for (int row = current.StartRow; row <= current.EndRow; row++)
                {
                    yield return new Range(Worksheet, RangeType.Row, row, current.StartColumn, row, current.EndColumn);
                }
            }
            else if (current.RangeType == RangeType.Column)
            {
                for (int col = current.StartColumn; col <= current.EndColumn; col++)
                {
                    yield return new Range(Worksheet, RangeType.Column, current.StartRow, col, current.EndRow, col);
                }
            }

            current = current.Next;
        }
    }

    public IEnumerator GetEnumerator()
    {
        return ((IEnumerable<IRange>)this).GetEnumerator();
    }

    #endregion

}

internal enum RangeType : byte
{
    Cell = 0x00,
    Row = 0x01,
    Column = 0x02,
    All = 0x03,
    None = 0x04
}