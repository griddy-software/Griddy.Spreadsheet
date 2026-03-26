using Griddy.CalcEngine;
namespace Griddy.Spreadsheet;

/// <summary>
/// Represents the entire Microsoft Excel application.
/// Contains application-wide settings and options, and methods that return top-level objects.
/// </summary>
public class Application
{
    private static Application? _instance;
    /// <summary>
    /// Gets the global Application instance (similar to Excel's Application object).
    /// </summary>
    public static Application Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = new Application();
            }
            return _instance;
        }
    }
    private IWorkbook? _activeWorkbook;
    private IWorksheet? _activeSheet;
    private IRange? _activeCell;
    private WorksheetFunction? _worksheetFunction;
    internal RecursiveDescentEngine? _sharedCalcEngine;

    /// <summary>
    /// Gets the collection of all open Workbook objects.
    /// </summary>
    public WorkbookCollection Workbooks { get; }

    /// <summary>
    /// Gets or sets the active workbook (the workbook that has focus).
    /// </summary>
    public IWorkbook? ActiveWorkbook
    {
        get
        {
            if (_activeWorkbook == null && Workbooks.Count > 0)
            {
                _activeWorkbook = Workbooks[0];
            }
            return _activeWorkbook;
        }
        set
        {
            if (value != null && Workbooks.Contains(value))
            {
                _activeWorkbook = value;
                // Update active sheet when workbook changes
                if (_activeWorkbook.Worksheets.Count > 0)
                {
                    _activeSheet = _activeWorkbook.Worksheets[0];
                }
            }
        }
    }

    /// <summary>
    /// Gets or sets the active worksheet (the worksheet that has focus).
    /// </summary>
    public IWorksheet? ActiveSheet
    {
        get
        {
            if (_activeSheet == null && ActiveWorkbook != null && ActiveWorkbook.Worksheets.Count > 0)
            {
                _activeSheet = ActiveWorkbook.Worksheets[0];
            }
            return _activeSheet;
        }
        set
        {
            if (value != null && ActiveWorkbook != null && ActiveWorkbook.Worksheets.Contains(value))
            {
                _activeSheet = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets the active cell (the cell that has focus).
    /// </summary>
    public IRange? ActiveCell
    {
        get
        {
            if (_activeCell == null && ActiveSheet != null)
            {
                _activeCell = ActiveSheet.Cells[1, 1];
            }
            return _activeCell;
        }
        set
        {
            if (value != null && value.Worksheet == ActiveSheet)
            {
                _activeCell = value;
            }
        }
    }

    /// <summary>
    /// Gets a WorksheetFunction object that contains Microsoft Excel worksheet functions.
    /// </summary>
    public WorksheetFunction WorksheetFunction
    {
        get
        {
            if (_worksheetFunction == null)
            {
                // Use shared calc engine or create one
                if (_sharedCalcEngine == null)
                {
                    _sharedCalcEngine = new RecursiveDescentEngine();
                }
                _worksheetFunction = new WorksheetFunction(_sharedCalcEngine);
            }
            return _worksheetFunction;
        }
    }

    /// <summary>
    /// Gets or sets a value that indicates whether Excel displays alerts while a macro is running.
    /// </summary>
    public bool DisplayAlerts { get; set; } = true;

    /// <summary>
    /// Gets or sets a value that indicates whether screen updating is turned on.
    /// </summary>
    public bool ScreenUpdating { get; set; } = true;

    /// <summary>
    /// Gets or sets a value that indicates whether events are enabled for the application.
    /// </summary>
    public bool EnableEvents { get; set; } = true;

    /// <summary>
    /// Gets or sets the calculation mode.
    /// </summary>
    public XlCalculation Calculation { get; set; } = XlCalculation.xlCalculationAutomatic;

    /// <summary>
    /// Gets or sets a value that indicates whether Excel calculates before saving documents.
    /// </summary>
    public bool CalculateBeforeSave { get; set; } = true;

    /// <summary>
    /// Gets or sets the application name.
    /// </summary>
    public string Name { get; set; } = "Griddy.Spreadsheet";

    /// <summary>
    /// Gets the application version.
    /// </summary>
    public string Version { get; } = "1.0.0";

    /// <summary>
    /// Gets or sets the application caption.
    /// </summary>
    public string Caption { get; set; } = "Griddy.Spreadsheet";

    /// <summary>
    /// Gets or sets a value that indicates whether the application is visible.
    /// </summary>
    public bool Visible { get; set; } = true;

    /// <summary>
    /// Initializes a new instance of the Application class.
    /// </summary>
    public Application()
    {
        Workbooks = new WorkbookCollection(this);
    }

    /// <summary>
    /// Returns a Range object that represents all the cells on the active worksheet.
    /// </summary>
    public IRange Cells
    {
        get
        {
            if (ActiveSheet == null)
                throw new InvalidOperationException("No active sheet is available.");
            return ActiveSheet.Cells;
        }
    }

    /// <summary>
    /// Returns a Range object that represents all the rows on the active worksheet.
    /// </summary>
    public IRange Rows
    {
        get
        {
            if (ActiveSheet == null)
                throw new InvalidOperationException("No active sheet is available.");
            return ActiveSheet.Rows;
        }
    }

    /// <summary>
    /// Returns a Range object that represents all the columns on the active worksheet.
    /// </summary>
    public IRange Columns
    {
        get
        {
            if (ActiveSheet == null)
                throw new InvalidOperationException("No active sheet is available.");
            return ActiveSheet.Columns;
        }
    }

    /// <summary>
    /// Gets the currently selected object on the active worksheet.
    /// </summary>
    public IRange? Selection
    {
        get => ActiveCell;
        set => ActiveCell = value;
    }

    /// <summary>
    /// Gets the active window.
    /// </summary>
    public object? ActiveWindow
    {
        get
        {
            // In a full implementation, this would return a Window object
            // For now, return the active workbook
            return ActiveWorkbook;
        }
    }

    #region Static Methods

    /// <summary>
    /// Calculates all open workbooks in the global Application instance.
    /// </summary>
    public static void Calculate()
    {
        var instance = Instance;
        foreach (var workbook in instance.Workbooks)
        {
            if (workbook is Workbook wb)
            {
                // Calculate all worksheets in the workbook
                foreach (var worksheet in workbook.Worksheets)
                {
                    if (worksheet is Worksheet ws)
                    {
                        // Trigger calculation for all cells with formulas
                        // This is a simplified version - in a real implementation,
                        // you would iterate through all cells with formulas
                        ws.Cells.Calculate();
                    }
                }
            }
        }
    }

    /// <summary>
    /// Calculates all open workbooks, rebuilds all data tables, and recalculates all dependencies in the global Application instance.
    /// </summary>
    public static void CalculateFull()
    {
        Calculate();
        // In a full implementation, this would also rebuild data tables
        // and recalculate all dependencies
    }

    /// <summary>
    /// Evaluates a formula in the global Application instance.
    /// </summary>
    public static object? Evaluate(string formula)
    {
        if (string.IsNullOrWhiteSpace(formula))
            return null;

        var instance = Instance;
        // Use the active workbook's calc engine if available
        if (instance.ActiveWorkbook is Workbook wb)
        {
            return wb.CalcEngine.Evaluate(formula);
        }

        // Otherwise use shared calc engine
        if (instance._sharedCalcEngine == null)
        {
            instance._sharedCalcEngine = new RecursiveDescentEngine();
        }
        return instance._sharedCalcEngine.Evaluate(formula);
    }

    /// <summary>
    /// Returns a Range object that represents a cell or a range of cells from the global Application instance.
    /// </summary>
    public static IRange Range(string address)
    {
        var instance = Instance;
        if (instance.ActiveSheet == null)
            throw new InvalidOperationException("No active sheet is available.");

        return instance.ActiveSheet.Range(address);
    }

    /// <summary>
    /// Returns a Range object that represents a cell or a range of cells from the global Application instance.
    /// </summary>
    public static IRange Range(object cell1, object? cell2 = null)
    {
        var instance = Instance;
        if (instance.ActiveSheet == null)
            throw new InvalidOperationException("No active sheet is available.");

        if (cell2 == null)
        {
            if (cell1 is string addr)
                return instance.ActiveSheet.Range(addr);
            if (cell1 is IRange range)
                return range;
        }
        else
        {
            // Create a range from two cells
            string startAddr = cell1.ToString() ?? "A1";
            string endAddr = cell2.ToString() ?? "A1";
            return instance.ActiveSheet.Range($"{startAddr}:{endAddr}");
        }

        throw new ArgumentException("Invalid range arguments.");
    }

    /// <summary>
    /// Returns a Range object that represents the intersection of two or more ranges from the global Application instance.
    /// </summary>
    public static IRange? Intersect(IRange range1, IRange range2, params IRange[] ranges)
    {
        if (range1 == null || range2 == null)
            return null;

        // Check if ranges are on the same worksheet
        if (range1.Worksheet != range2.Worksheet)
            return null;

        // Calculate intersection
        int startRow = Math.Max(range1.StartRow, range2.StartRow);
        int endRow = Math.Min(range1.EndRow, range2.EndRow);
        int startColumn = Math.Max(range1.StartColumn, range2.StartColumn);
        int endColumn = Math.Min(range1.EndColumn, range2.EndColumn);

        // Check if there's an intersection
        if (startRow > endRow || startColumn > endColumn)
            return null;

        // Apply additional ranges if provided
        foreach (var range in ranges)
        {
            if (range.Worksheet != range1.Worksheet)
                continue;

            startRow = Math.Max(startRow, range.StartRow);
            endRow = Math.Min(endRow, range.EndRow);
            startColumn = Math.Max(startColumn, range.StartColumn);
            endColumn = Math.Min(endColumn, range.EndColumn);

            if (startRow > endRow || startColumn > endColumn)
                return null;
        }

        // Create and return the intersection range
        if (range1.Worksheet != null)
        {
            return new Range(range1.Worksheet, RangeType.Cell, startRow, startColumn, endRow, endColumn);
        }

        return null;
    }

    /// <summary>
    /// Returns the union of two or more ranges from the global Application instance.
    /// </summary>
    public static IRange Union(IRange range1, IRange range2, params IRange[] ranges)
    {
        ArgumentNullException.ThrowIfNull(range1);
        ArgumentNullException.ThrowIfNull(range2);

        // For simplicity, return the first range that encompasses all
        // In a full implementation, this would create a multi-area range
        int startRow = Math.Min(range1.StartRow, range2.StartRow);
        int endRow = Math.Max(range1.EndRow, range2.EndRow);
        int startColumn = Math.Min(range1.StartColumn, range2.StartColumn);
        int endColumn = Math.Max(range1.EndColumn, range2.EndColumn);

        foreach (IRange range in ranges)
        {
            if (range is null) continue;
            startRow = Math.Min(startRow, range.StartRow);
            endRow = Math.Max(endRow, range.EndRow);
            startColumn = Math.Min(startColumn, range.StartColumn);
            endColumn = Math.Max(endColumn, range.EndColumn);
        }

        if (range1.Worksheet != null)
        {
            return new Range(range1.Worksheet, RangeType.Cell, startRow, startColumn, endRow, endColumn);
        }

        throw new InvalidOperationException("Cannot create union range.");
    }

    /// <summary>
    /// Selects a range of cells in the global Application instance.
    /// </summary>
    public static void Goto(object reference, object? scroll = null)
    {
        var instance = Instance;
        if (reference is IRange range)
        {
            instance.ActiveCell = range;
        }
        else if (reference is string address)
        {
            instance.ActiveCell = Range(address);
        }
    }

    /// <summary>
    /// Quits the application (closes all workbooks in the global Application instance).
    /// </summary>
    public static void Quit()
    {
        var instance = Instance;
        // Close all workbooks
        foreach (var workbook in instance.Workbooks.ToList())
        {
            // In a full implementation, this would close the workbook
            // For now, we'll just remove it from the collection
            instance.Workbooks.Remove(workbook);
        }

        instance._activeWorkbook = null;
        instance._activeSheet = null;
        instance._activeCell = null;
    }

    /// <summary>
    /// Waits for a specified amount of time or until a specific time in the global Application instance.
    /// </summary>
    public static void Wait(DateTime earliestTime)
    {
        var delay = earliestTime - DateTime.Now;
        if (delay.TotalMilliseconds > 0)
        {
            System.Threading.Thread.Sleep((int)delay.TotalMilliseconds);
        }
    }

    /// <summary>
    /// Waits for a specified amount of time in the global Application instance.
    /// </summary>
    public static void Wait(double time)
    {
        if (time > 0)
        {
            System.Threading.Thread.Sleep((int)(time * 1000));
        }
    }

    #endregion
}

/// <summary>
/// Specifies the calculation mode.
/// </summary>
public enum XlCalculation
{
    /// <summary>
    /// Excel controls recalculation.
    /// </summary>
    xlCalculationAutomatic = -4105,

    /// <summary>
    /// Excel recalculates only data tables.
    /// </summary>
    xlCalculationSemiautomatic = 2,

    /// <summary>
    /// Calculation is done manually.
    /// </summary>
    xlCalculationManual = -4135
}