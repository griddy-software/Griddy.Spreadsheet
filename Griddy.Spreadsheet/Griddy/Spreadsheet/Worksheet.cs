using Griddy.CalcEngine;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Format;
using Griddy.Spreadsheet.Model;
using Griddy.Spreadsheet.Undo;
using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.Spreadsheet;

public partial class Worksheet : IWorksheet
{
    public int MaxRowCount => 1048576;
    public int MaxColumnCount => 16384;
    public int ActiveRowIndex { get; internal set; } = 1;
    public int ActiveColumnIndex { get; internal set; } = 1;
    public int PreActiveRowIndex { get; internal set; }
    public int PreActiveColumnIndex { get; internal set; }

    internal RecursiveDescentEngine CalcEngine => ((Workbook)this.Workbook).CalcEngine;

    private string _name = string.Empty;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("Name cannot be empty");
            }
            if (_name.Equals(value))
            {
                return;
            }

            if (WorksheetCollection.Any(x => x.Name == value))
            {
                throw new ArgumentException($"Worksheet with name '{value}' already exists");
            }

            _name = value;
        }
    }

    public IRange Cells => new Range(this);
    public IRange Rows => new Range(this, RangeType.Row);
    public IRange Columns => new Range(this, RangeType.Column);
    public IRange UsedRange => GetUsedRange();
    public bool EnableCalculation { get; set; }= true;

    internal AbstractSheetModel<string> FormulaSheetModel = null!;
    internal AbstractSheetModel<object> ValueSheetModel = null!;
    internal AbstractSheetModel<string> TextSheetModel = null!;
    internal AbstractSheetModel<IStyle> FormatConditionStyleModel = null!;
    internal ISheetModel<object> HiddenSheetModel = null!;


    internal IBorderStripModel RowBorderStripModel = null!;
    internal IBorderStripModel ColumnBorderStripModel = null!;

    internal ISheetIntervalModel<double?> RowHeightModel { get; private set; } = null!;
    internal ISheetIntervalModel<double?> ColumnWidthModel { get; private set; } = null!;

    // Merged cells management
    internal IMergedCellsModel MergedCellsModel { get; private set; } = null!;
    internal ISheetRangeModel<IHyperlink> HyperlinkRangeModel { get; private set; } = null!;
    internal NonOverlappingRectangleTree<IStyle> LocalStyleModel = null!;
    internal NonOverlappingRectangleTree<string> StyleModel = null!;
    internal NonOverlappingRectangleTree<IFormatConditions> FormatConditionsModel = null!;
    public IHyperlinks Hyperlinks { get; private set; } = null!;
    public IWorksheetCollection WorksheetCollection { get; } = null!;
    internal IWorkbook Workbook => ((WorksheetCollection)WorksheetCollection).Workbook;
    public INamedRanges NamedRanges { get; } = null!;
    
    // Undo/Redo support
    internal UndoManager UndoManager { get; } = new UndoManager();

   
    internal IWorksheetUI? WorksheetUI { get; set; }

    /// <summary>
    /// Raised when undo/redo availability changes (e.g. after an edit, Undo, Redo, or history clear).
    /// UI can subscribe to update menu/button enabled states.
    /// </summary>
    public event EventHandler? UndoRedoStateChanged;
    
    internal Worksheet(IWorksheetCollection worksheets, string name)
    {
        WorksheetCollection = worksheets;
        Name = name;
        Initialization();
        UndoManager.StateChanged += (_, _) => UndoRedoStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public IRange Range(string addr)
    {
        return new Range(this, addr);
    }

    void Initialization()
    {
        FormulaSheetModel = new DefaultSheetModel<string>(this);
        ValueSheetModel = new DefaultSheetModel<object>(this);
        TextSheetModel = new DefaultSheetModel<string>(this);
        FormatConditionStyleModel = new DefaultSheetModel<IStyle>(this);
        HiddenSheetModel = new DefaultSheetModel<object>(this);
        HyperlinkRangeModel = new DefaultSheetRangeModel<IHyperlink>();
        Hyperlinks = new HyperlinksProxy(this);
        RowBorderStripModel = new BorderStripModel();
        ColumnBorderStripModel = new BorderStripModel();
        // Use Workbook.Styles (shared across all worksheets)
        // Cast to concrete type to access internal methods
        LocalStyleModel = new NonOverlappingRectangleTree<IStyle>(defaultUpdateStrategy: UpdateStrategy.Merge, dataMerger:
            (rect, data, oldRect, oldData) => StyleHelper.MergeStyle(oldData, data));
        StyleModel = new NonOverlappingRectangleTree<string>(defaultUpdateStrategy: UpdateStrategy.Replace);
        FormatConditionsModel = new NonOverlappingRectangleTree<IFormatConditions>();
        // Store in points (double)
        RowHeightModel = new SheetIntervalModel<double?>();
        // Store in character units (double)
        ColumnWidthModel = new SheetIntervalModel<double?>();
        // MergedCells: use range model for merged cell regions
        MergedCellsModel = new MergedCellsModel(this);

        StyleModel.Insert(new Rectangle(1, 1, this.MaxColumnCount, this.MaxRowCount), "Normal");

        // Floating objects (charts/shapes) should always be available.
        InitShapes();
    }

    public bool Equals(IWorksheet? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is not Worksheet otherWorksheet) return false;
        return Name == otherWorksheet.Name &&
               WorksheetCollection.Equals(otherWorksheet.WorksheetCollection);
    }

    #region overrides

    public override int GetHashCode()
    {
        return HashCode.Combine(Name, WorksheetCollection);
    }

    public override bool Equals(object? obj)
    {
        return obj is IWorksheet other && Equals(other);
    }

    public override string ToString()
    {
        return Name;
    }

    #endregion

    public void Dispose()
    {
        
    }
    
    #region Undo/Redo Methods
    
    
    
    /// <summary>
    /// Undoes the last executed command.
    /// </summary>
    public void Undo()
    {
        UndoManager.Undo();
    }
    
    /// <summary>
    /// Redoes the last undone command.
    /// </summary>
    public void Redo()
    {
        UndoManager.Redo();
    }
    
    /// <summary>
    /// Gets whether there are commands that can be undone.
    /// </summary>
    public bool CanUndo => UndoManager.CanUndo;
    
    /// <summary>
    /// Gets whether there are commands that can be redone.
    /// </summary>
    public bool CanRedo => UndoManager.CanRedo;
    
    /// <summary>
    /// Gets the name of the next command that can be undone.
    /// </summary>
    public string? NextUndoCommandName => UndoManager.UndoPresentationName;
    
    /// <summary>
    /// Gets the name of the next command that can be redone.
    /// </summary>
    public string? NextRedoCommandName => UndoManager.RedoPresentationName;
    
    /// <summary>
    /// Clears all undo/redo history.
    /// </summary>
    public void ClearUndoHistory()
    {
        UndoManager.DiscardAllEdits();
    }
    
    #endregion
}