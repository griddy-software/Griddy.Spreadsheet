using System.Diagnostics;
using Griddy.Drawing;
using Griddy.Forms;
using Griddy.Spreadsheet.Model;
using Griddy.Spreadsheet.View;
using Griddy.Spreadsheet.UI.Interface;
using static Griddy.Spreadsheet.View.WorksheetView;
using WorksheetViewState = Griddy.Spreadsheet.View.WorksheetView.WorksheetViewState;
using HitTestTypeInternal = Griddy.Spreadsheet.View.WorksheetView.HitTestTypeInternal;
using HitTestType = Griddy.Spreadsheet.View.WorksheetView.HitTestType;

namespace Griddy.Spreadsheet.UI;

public partial class WorkseetUI : IWorksheetUI, IDisposable
{
    internal Control HostControl = null!;
    private IWorksheet Worksheet = null!;
    private Worksheet WorksheetImpl => (Worksheet)Worksheet;
    private IWorksheetView WorksheetView = null!;

    private WorksheetView WorksheetViewImpl => (WorksheetView)WorksheetView;

    internal Graphics? Graphics;
    internal IWorkbook Workbook = null!;

    /// <summary>Last <see cref="Control.DeviceDpi"/> applied to <see cref="UnitConverter"/>; -1 = not yet.</summary>
    private int _lastAppliedDeviceDpi = -1;

    private Selection? _selection;
    private bool _isCtrlPressed = false;
    private ShapeInteractionController? _shapeController;

    public WorkseetUI(Control hostControl)
    {
        ArgumentNullException.ThrowIfNull(hostControl);

        HostControl = hostControl;
        RegisterControl(HostControl);
        Initialization();
    }

    public void Initialization()
    {
        InitUICommands();
    }

    public void RegisterControl(Control control)
    {
        HostControl = control;
        {
            // Set double buffering styles
            var doubleBufferedProperty = HostControl.GetType().GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (doubleBufferedProperty != null)
            {
                doubleBufferedProperty.SetValue(HostControl, true, null);
            }

            var setStyleMethod = HostControl.GetType().GetMethod("SetStyle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (setStyleMethod != null)
            {
                setStyleMethod.Invoke(HostControl,
                [
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true
                ]);
            }
        }

        Graphics = HostControl.CreateGraphics();
        HostControl.Enabled = true;
        HostControl.Enabled = true;
        HostControl.TabStop = true;
        HostControl.Visible = true;
        HostControl.Focus();
        HostControl.Select();
        HostControl.Paint += OnPaint;
        HostControl.DoubleClick += HandleDoubleClick;

        HostControl.VisibleChanged += HandleVisibleChanged;
        HostControl.GotFocus += HandleFocusChanged;
        HostControl.ClientSizeChanged += HandleClientSizeChanged;
        HostControl.MouseDown += HandleMouseDown;
        HostControl.MouseMove += HandleMouseMove;
        HostControl.MouseUp += HandleMouseUp;
        HostControl.MouseWheel += HandleMouseWheel;
        HostControl.SizeChanged += HandleClientSizeChanged;
        HostControl.VisibleChanged += HandleVisibleChanged;
        HostControl.KeyDown += HandleKeyDown;
        HostControl.KeyUp += HandleKeyUp;
        HostControl.PreviewKeyDown += HandlePreviewKeyDown;

        #region ICellEditor

        CellEditor = new TextCellEditor(HostControl);
        {
            TextCellEditor textCellEditor = new TextCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(int), textCellEditor);
            CellEditorRegistry.Register(typeof(string), textCellEditor);
            CellEditorRegistry.DefaultCellEditor = textCellEditor;
        }
        {
            RichTextCellEditor defaultCellEditor = new RichTextCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(RichString), defaultCellEditor);
        }
        {
            SimpleRichTextCellEditor simpleRichTextCellEditor = new SimpleRichTextCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(SimpleRichString), simpleRichTextCellEditor);
        }
        {
            CheckBoxCellEditor checkBoxCellEditor = new CheckBoxCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(bool), checkBoxCellEditor);
        }
        {
            ImageCellEditor imageCellEditor = new ImageCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(Image), imageCellEditor);
        }
        {
            ComboxCellEditor comboxCellEditor = new ComboxCellEditor(HostControl);
            CellEditorRegistry.Register(typeof(SelectCellValue), comboxCellEditor);
        }

        #endregion

        #region ICellView

        CellViewRegistry.DefaultCellView = new PlainTextCellView(null);
        CellViewRegistry.Register(typeof(RichString), new RichStringCellView(null));
        CellViewRegistry.Register(typeof(MarkdownValue), new MarkdownCellView(null));
        CellViewRegistry.Register(typeof(SimpleRichString), new SimpleRichStringCellView(null));

        #endregion

        HostControl.HandleCreated += (_, _) => SyncUnitConverterFromHostDpi(invalidateAfter: true);
        if (HostControl.IsHandleCreated)
            SyncUnitConverterFromHostDpi(invalidateAfter: true);

        HostControl.Invalidate();
    }

    /// <summary>
    /// Row/column layout uses <see cref="UnitConverter"/> points↔pixels. Default DPI is 96; without syncing
    /// <see cref="Control.DeviceDpi"/>, high-DPI displays make row heights look ~1/2 of Excel at the same point value.
    /// </summary>
    /// <param name="invalidateAfter">False when called from <see cref="OnPaint"/> to avoid re-entrancy.</param>
    private void SyncUnitConverterFromHostDpi(bool invalidateAfter = true)
    {
        if (!HostControl.IsHandleCreated || HostControl.DeviceDpi <= 0)
            return;

        int d = HostControl.DeviceDpi;
        if (d == _lastAppliedDeviceDpi)
            return;

        _lastAppliedDeviceDpi = d;
        UnitConverter.SetDpi(d);
        if (WorksheetView is global::Griddy.Spreadsheet.View.WorksheetView wv)
        {
            wv.RebuildDimensionPixelCachesAfterDpiOrZoom();
            wv.ComputeLayoutData();
        }
        if (invalidateAfter)
            HostControl.Invalidate();
    }

    private EventHandler<ZoomEventArgs>? _zoomChangedHandler;

    public void BindWorksheet(IWorksheet worksheet)
    {
        if (this.Worksheet is Worksheet prevSheet)
        {
            prevSheet.ZoomChanged -= _zoomChangedHandler;
            prevSheet.WorksheetUI = null;
        }

        if (WorksheetView is global::Griddy.Spreadsheet.View.WorksheetView prevWv)
        {
            prevWv.DetachDimensionPixelCacheHandlers();
        }

        Worksheet = worksheet;
        WorksheetView = new WorksheetView(worksheet, this);
        _shapeController = new ShapeInteractionController(((Worksheet)worksheet).Shapes);
        _shapeController.InvalidateRequested += (_, _) => HostControl.Invalidate();
        _zoomChangedHandler = (_, _) =>
        {
            WorksheetViewImpl.ComputeLayoutData();
            HostControl.Invalidate();
        };
        WorksheetImpl.ZoomChanged += _zoomChangedHandler;
        WorksheetImpl.WorksheetUI = this;
        HostControl.Invalidate();
    }

    public void PaintSheetUI()
    {
        HostControl.Invalidate();
    }

    public void UnBindWorksheet()
    {
        if (this.Worksheet is Worksheet sheet)
        {
            sheet.ZoomChanged -= _zoomChangedHandler;
            sheet.WorksheetUI = null;
        }

        if (WorksheetView is global::Griddy.Spreadsheet.View.WorksheetView wv)
        {
            wv.DetachDimensionPixelCacheHandlers();
        }

        _zoomChangedHandler = null;
        _shapeController = null;
        Worksheet = null!;
        WorksheetView = null!;
    }

    public ICellView GetCellView(Type type)
    {
        
        return CellViewRegistry.GetCellView(type);
    }

    private bool TryGetSheetPoint(Point viewPoint, out Point sheetPoint)
    {
        // Shapes are painted within the data area using a translation transform (see WorksheetView.PaintShapes).
        var dataRect = WorksheetViewImpl._layoutData.Data;
        if (!dataRect.Contains(viewPoint))
        {
            sheetPoint = default;
            return false;
        }

        int originX = -WorksheetViewImpl.FirstVisibleColumnScrollLeft + WorksheetViewImpl._layoutData.RowHeaders.Width;
        int originY = -WorksheetViewImpl.FirstVisibleRowScrollTop + WorksheetViewImpl._layoutData.ColumnHeaders.Height;
        sheetPoint = new Point(viewPoint.X - originX, viewPoint.Y - originY);
        return true;
    }


    private void OnPaint(object? sender, PaintEventArgs e)
    {
        SyncUnitConverterFromHostDpi(invalidateAfter: false);
        ViewContext viewContext = new ViewContext(e.Graphics);
        e.Graphics.Clear(Color.White);
        WorksheetView.Paint(HostControl.ClientRectangle, viewContext);
    }

    private void HandleFocusChanged(object? sender, EventArgs e)
    {
        OnResize();
    }

    private void HandleClientSizeChanged(object? sender, EventArgs e)
    {
        if (HostControl.Width == 0 || HostControl.Height == 0)
        {
            return;
        }

        WorksheetViewImpl.ComputeLayoutData();
        HostControl.Invalidate();
    }

    private void HandleVisibleChanged(object? sender, EventArgs e)
    {
        OnResize();
    }

    #region Mouse Events

    private const float ZoomWheelStep = 0.1f;

    private void HandleMouseWheel(object? sender, MouseEventArgs e)
    {
        if ((Control.ModifierKeys & Keys.Control) != 0)
        {
            float step = e.Delta > 0 ? ZoomWheelStep : -ZoomWheelStep;
            float newZoom = Math.Clamp(WorksheetImpl.Zoom + step, 0.1f, 4f);
            if (Math.Abs(newZoom - WorksheetImpl.Zoom) > 1e-6f)
            {
                WorksheetImpl.Zoom = newZoom;
            }
            return;
        }

        if (e.Delta > 0)
        {
            if (WorksheetView.FirstVisibleRow > 1)
            {
                WorksheetView.FirstVisibleRow--;
                WorksheetView.FirstVisibleRowScrollTop = 0;
                WorksheetView.RefreshView();
            }
        }
        else
        {
            WorksheetViewImpl.ComputeLayoutData();
            int maxFirst = WorksheetViewImpl.GetMaxFirstVisibleRowForFullLastRowVisible();
            if (WorksheetView.FirstVisibleRow >= maxFirst)
                return;
            WorksheetView.FirstVisibleRow++;
            WorksheetView.FirstVisibleRowScrollTop = 0;
            WorksheetView.RefreshView();
        }
    }

    private readonly HitTestInfo? hitTestInfo = null;

    internal class RowColumnResizeObject
    {
        public int IsRowResize { get; set; }
        public int RowIndex { get; set; }
        public int ColumnIndex { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    internal RowColumnResizeObject? rowColumnResizeObject = null;
    internal Selection Selection
    {
        get
        {
            _selection ??= new Selection(Worksheet);

            return _selection ?? throw new InvalidOperationException("No active worksheet available.");
        }
    }

    private void HandleMouseDown(object? sender, MouseEventArgs e)
    {
        bool isLeftMouseButton = e.Button == MouseButtons.Left;
        bool isRightMouseButton = e.Button == MouseButtons.Right;
        if (isRightMouseButton)
        {
            return;
        }

        if (!isLeftMouseButton)
        {
            return;
        }

        if (HostControl is { Focused: false })
        {
            HostControl.Focus();
        }

        if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationInBeginEdit))
        {
            EndEdit();
        }

        if (_shapeController is not null && TryGetSheetPoint(e.Location, out var sheetPoint))
        {
            var hit = _shapeController.FindShapeAt(sheetPoint);
            _shapeController.HandleMouseDown(sheetPoint, e.Button);
            if (hit is not null)
                return; // don't start cell selection when clicking a shape
        }

        var hti = WorksheetViewImpl.HitTest(e.Location.X, e.Location.Y);
        if (hti is null)
        {
            return;
        }
        bool isAdditive = (Control.ModifierKeys & Keys.Control) == Keys.Control;  // Multi-area selection
        bool isExtend = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;      // Extend selection

        // Check if we're resizing row/column headers - if so, don't reset selection
        bool isResizing = hti.TypeInternal == HitTestTypeInternal.RowResizeTop ||
                          hti.TypeInternal == HitTestTypeInternal.RowResizeBottom ||
                          hti.TypeInternal == HitTestTypeInternal.ColumnResizeLeft ||
                          hti.TypeInternal == HitTestTypeInternal.ColumnResizeRight;
        Selection.Reset();
        switch (hti.Type)
        {
            case HitTestType.Cell:
                {
                    WorksheetImpl.ActiveRowIndex = hti.RowIndex;
                    WorksheetImpl.ActiveColumnIndex = hti.ColumnIndex;
                    int rowIndex = Math.Max(hti.RowIndex, 0);
                    int columnIndex = Math.Max(hti.ColumnIndex, 0);
                    IRange range = GetRange(rowIndex, columnIndex);
                    Selection.StartFeed(range, isAdditive, isExtend);
                    Application.Instance.Selection = Selection.Value;
                }
                break;
            case HitTestType.ColumnHeader:
                {
                    HitTestTypeInternal typeInternal = hti.TypeInternal;
                    int columnIndex = hti.ColumnIndex;
                    Debug.Assert(typeInternal == HitTestTypeInternal.ColumnResizeLeft || typeInternal == HitTestTypeInternal.ColumnResizeRight || typeInternal == HitTestTypeInternal.None);
                    switch (typeInternal)
                    {
                        case HitTestTypeInternal.ColumnResizeLeft:
                            if (columnIndex != 1)
                            {
                                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackColHeadersResize, true);
                                WorksheetViewImpl.TrackColumnIndex = columnIndex - 1;
                                // Record initial mouse position and column width
                                WorksheetViewImpl.initialMouseX = e.X;
                                WorksheetViewImpl.initialColumnWidth = Worksheet.Columns[columnIndex - 1].ColumnWidth;
                            }
                            break;
                        case HitTestTypeInternal.ColumnResizeRight:
                            if (columnIndex != Worksheet.MaxColumnCount)
                            {
                                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackColHeadersResize, true);
                                WorksheetViewImpl.TrackColumnIndex = columnIndex;
                                // Record initial mouse position and column width
                                WorksheetViewImpl.initialMouseX = e.X;
                                WorksheetViewImpl.initialColumnWidth = Worksheet.Columns[columnIndex].ColumnWidth;
                            }
                            break;
                        case HitTestTypeInternal.None:
                            WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInMouseDown, true);
                            Selection.StartFeed(Worksheet.Columns[columnIndex]);
                            break;
                    }
                }
                break;
            case HitTestType.RowHeader:
                {
                    HitTestTypeInternal typeInternal = hti.TypeInternal;
                    int rowIndex = hti.RowIndex;
                    Debug.Assert(typeInternal == HitTestTypeInternal.RowResizeTop || typeInternal == HitTestTypeInternal.RowResizeBottom || typeInternal == HitTestTypeInternal.None);
                    switch (typeInternal)
                    {
                        case HitTestTypeInternal.RowResizeTop:
                            if (rowIndex != 1)
                            {
                                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackRowHeadersResize, true);
                                WorksheetViewImpl.TrackRowIndex = rowIndex - 1;
                                // Record initial mouse position and row height
                                WorksheetViewImpl.initialMouseY = e.Y;
                                WorksheetViewImpl.initialRowHeight = Worksheet.Rows[rowIndex - 1].RowHeight;
                            }
                            break;
                        case HitTestTypeInternal.RowResizeBottom:
                            if (rowIndex != Worksheet.MaxRowCount)
                            {
                                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackRowHeadersResize, true);
                                WorksheetViewImpl.TrackRowIndex = rowIndex;
                                // Record initial mouse position and row height
                                WorksheetViewImpl.initialMouseY = e.Y;
                                WorksheetViewImpl.initialRowHeight = Worksheet.Rows[rowIndex].RowHeight;
                            }
                            break;
                        case HitTestTypeInternal.None:
                            WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInMouseDown, true);
                            Selection.StartFeed(Worksheet.Rows[rowIndex]);
                            break;
                    }
                }
                break;
            case HitTestType.TopLeftCorner:
                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInMouseDown, true);
                Selection.StartFeed(Worksheet.Cells, false, false);
                break;
            case HitTestType.HorizontalScrollBar:
                break;
            case HitTestType.VerticalScrollBar:
                break;
            case HitTestType.None:
                break;

        }
        SetOperation(hti, e.Location);
        if (Selection.IsChanged())
        {
            WorksheetView.RefreshView();
        }
    }

    private void HandleMouseMove(object? sender, MouseEventArgs e)
    {
        // Shapes hover / cursor / interaction
        if (_shapeController is not null && TryGetSheetPoint(e.Location, out var sheetPoint))
        {
            _shapeController.HandleMouseMove(sheetPoint, HostControl);
            if (_shapeController.IsInteracting)
                return;
        }

        //TODO:
        HitTestInfo? hti = WorksheetViewImpl.HitTest(e.Location.X, e.Location.Y);
        if (hti is null) { return; }

        if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationInMouseDown))
        {
            // Check modifier keys for different selection behaviors during drag
            bool isAdditive = (Control.ModifierKeys & Keys.Control) == Keys.Control;
            bool isExtend = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
            IRange range = Worksheet.Cells[hti.RowIndex, hti.ColumnIndex];
            IRange? mergedCell = WorksheetImpl.MergedCellsModel.GetMergedCell(hti.RowIndex, hti.ColumnIndex);
            if (mergedCell is not null)
            {
                range = mergedCell;
            }
            if (isExtend)
            {
                // Extend the current selection to include the dragged range
                Selection.Feed(range, isAdditive: false, isExtend: true);
            }
            else if (isAdditive)
            {
                // Add the dragged range to the existing selection
                Selection.Feed(range, isAdditive: true, isExtend: false);
            }
            else
            {
                // Replace the current selection
                Selection.Feed(range, isAdditive: false, isExtend: false);
            }

            Application.Instance.Selection = Selection.Value;
            if (Selection.IsChanged())
            {
                WorksheetView.RefreshView();
            }
        }
        else if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationTrackRowHeadersResize))
        {
            int trackRowIndex = WorksheetViewImpl.TrackRowIndex;
            int initialMouseY = WorksheetViewImpl.initialMouseY;
            double initialRowHeight = WorksheetViewImpl.initialRowHeight;

            // Calculate the pixel difference from initial mouse position
            int deltaYPixels = e.Y - initialMouseY;

            // Convert pixels to points (1 pixel = 3/4 point at 96 DPI)
            double deltaYPoints = UnitConverter.PixelsToPoints(deltaYPixels);

            // Calculate new row height based on initial height + delta
            double newRowHeight = initialRowHeight + deltaYPoints;

            // Minimum row height is 0 points, maximum is 409 points (Excel limit)
            if (newRowHeight < 0)
            {
                newRowHeight = 0;
            }
            else if (newRowHeight > 409)
            {
                newRowHeight = 409;
            }

            Worksheet.Rows[trackRowIndex].RowHeight = newRowHeight;
            WorksheetView.RefreshView();
        }
        else if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationTrackColHeadersResize))
        {
            int trackColumnIndex = WorksheetViewImpl.TrackColumnIndex;
            int initialMouseX = WorksheetViewImpl.initialMouseX;
            double initialColumnWidth = WorksheetViewImpl.initialColumnWidth;

            // Calculate the pixel difference from initial mouse position
            int deltaXPixels = e.X - initialMouseX;

            // Convert pixels to character units (1 pixel ≈ 1/7 character width at 96 DPI)
            double deltaXCharacters = UnitConverter.PixelsToCharacterWidth(deltaXPixels);

            // Calculate new column width based on initial width + delta
            double newColumnWidth = initialColumnWidth + deltaXCharacters;

            // Minimum column width is 0 characters, maximum is 255 characters (Excel limit)
            if (newColumnWidth < 0)
            {
                newColumnWidth = 0;
            }
            else if (newColumnWidth > 255)
            {
                newColumnWidth = 255;
            }

            Worksheet.Columns[trackColumnIndex].ColumnWidth = newColumnWidth;
            WorksheetView.RefreshView();
        }

        ChangeCursor(WorksheetViewImpl.SheetState, hti);
    }

    private void HandleMouseUp(object? sender, MouseEventArgs e)
    {
        if (_shapeController is not null && TryGetSheetPoint(e.Location, out var sheetPoint) && _shapeController.IsInteracting)
        {
            _shapeController.HandleMouseUp(sheetPoint, e.Button);
            return;
        }

        HitTestInfo? hti = WorksheetViewImpl.HitTest(e.Location.X, e.Location.Y);
        ResetSheetState();

        if (hti is null)
        {
            return;
        }

        if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationInMouseDown))
        {
            // Check modifier keys for different selection behaviors
            bool isAdditive = (Control.ModifierKeys & Keys.Control) == Keys.Control;
            bool isExtend = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;

            if (hti.Type == HitTestType.Cell)
            {
                int rowIndex = hti.RowIndex;
                int columnIndex = hti.ColumnIndex;

                // If we were dragging, finalize the selection range
                if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationInMouseDown))
                {
                    int startRow = Math.Max(WorksheetImpl.ActiveRowIndex, 0);
                    int startCol = Math.Max(WorksheetImpl.ActiveColumnIndex, 0);

                    IRange range = Worksheet.Cells[
                        Math.Min(startRow, rowIndex),
                        Math.Min(startCol, columnIndex),
                        Math.Max(startRow, rowIndex),
                        Math.Max(startCol, columnIndex)
                    ];
                    Selection.EndFeed(range, isAdditive, isExtend);
                }


                Application.Instance.Selection = Selection.Value;

                if (Selection.IsChanged())
                {
                    WorksheetView.RefreshView();
                }

                // Handle cell click event
                if (rowIndex == WorksheetImpl.ActiveRowIndex && columnIndex == WorksheetImpl.ActiveColumnIndex)
                {

                    //OnCellClick(new Worksheet.CellClickEventArgs(rowIndex, columnIndex, MouseButtons.None));
                }
            }
            else if (hti.Type == HitTestType.RowHeader)
            {
                // For row header clicks, respect the modifier keys
                IRange range = new Range(Worksheet, RangeType.Row, hti.RowIndex);

                if (isExtend)
                {
                    Selection.Feed(range, isAdditive: false, isExtend: true);
                }
                else if (isAdditive)
                {
                    Selection.Feed(range, isAdditive: true, isExtend: false);
                }
                else
                {
                    Selection.Feed(range, isAdditive: false, isExtend: false);
                }

                Application.Instance.Selection = Selection.Value;
            }
            else if (hti.Type == HitTestType.ColumnHeader)
            {
                // For column header clicks, respect the modifier keys
                IRange range = new Range(Worksheet, RangeType.Column, hti.ColumnIndex);

                if (isExtend)
                {
                    Selection.Feed(range, isAdditive: false, isExtend: true);
                }
                else if (isAdditive)
                {
                    Selection.Feed(range, isAdditive: true, isExtend: false);
                }
                else
                {
                    Selection.Feed(range, isAdditive: false, isExtend: false);
                }

                Application.Instance.Selection = Selection.Value;
            }

            if (Selection.IsChanged())
            {
                WorksheetView.RefreshView();
            }
        }
        else if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationTrackRowHeadersResize))
        {
            int trackRowIndex = WorksheetViewImpl.TrackRowIndex;
            int initialMouseY = WorksheetViewImpl.initialMouseY;
            double initialRowHeight = WorksheetViewImpl.initialRowHeight;

            // Calculate the pixel difference from initial mouse position
            int deltaYPixels = e.Y - initialMouseY;

            // Convert pixels to points (1 pixel = 3/4 point at 96 DPI)
            double deltaYPoints = UnitConverter.PixelsToPoints(deltaYPixels);

            // Calculate new row height based on initial height + delta
            double newRowHeight = initialRowHeight + deltaYPoints;

            // Minimum row height is 0 points, maximum is 409 points (Excel limit)
            if (newRowHeight < 0)
            {
                newRowHeight = 0;
            }
            else if (newRowHeight > 409)
            {
                newRowHeight = 409;
            }

            Worksheet.Rows[trackRowIndex].RowHeight = newRowHeight;
            WorksheetView.RefreshView();
        }
        else if (WorksheetViewImpl.SheetState.GetState(WorksheetViewState.OperationTrackColHeadersResize))
        {
            int trackColumnIndex = WorksheetViewImpl.TrackColumnIndex;
            int initialMouseX = WorksheetViewImpl.initialMouseX;
            double initialColumnWidth = WorksheetViewImpl.initialColumnWidth;

            // Calculate the pixel difference from initial mouse position
            int deltaXPixels = e.X - initialMouseX;

            // Convert pixels to character units (1 pixel ≈ 1/7 character width at 96 DPI)
            double deltaXCharacters = UnitConverter.PixelsToCharacterWidth(deltaXPixels);

            // Calculate new column width based on initial width + delta
            double newColumnWidth = initialColumnWidth + deltaXCharacters;

            // Minimum column width is 0 characters, maximum is 255 characters (Excel limit)
            if (newColumnWidth < 0)
            {
                newColumnWidth = 0;
            }
            else if (newColumnWidth > 255)
            {
                newColumnWidth = 255;
            }

            Worksheet.Columns[trackColumnIndex].ColumnWidth = newColumnWidth;
            WorksheetView.RefreshView();
        }

        ResetSheetState();
    }

    private void ChangeCursor(WorksheetViewState state, HitTestInfo hti)
    {
        HitTestTypeInternal hitTestTypeInternal = hti.TypeInternal;
        int rowIndex = hti.RowIndex;
        int columnIndex = hti.ColumnIndex;
        if (state.GetState(WorksheetViewState.OperationTrackColResize))
        {
            return;
        }

        if (state.GetState(WorksheetViewState.OperationTrackRowResize))
        {
            return;
        }
        HostControl.Cursor = hitTestTypeInternal switch
        {
            HitTestTypeInternal.RowResizeTop => rowIndex == 1 ? Cursors.Arrow : Cursors.SizeNS,
            HitTestTypeInternal.RowResizeBottom => rowIndex == Worksheet.MaxRowCount ? Cursors.Arrow : Cursors.SizeNS,
            HitTestTypeInternal.ColumnResizeLeft => columnIndex == 1 ? Cursors.Arrow : Cursors.SizeWE,
            HitTestTypeInternal.ColumnResizeRight => columnIndex == Worksheet.MaxColumnCount ? Cursors.Arrow : Cursors.SizeWE,
            _ => Cursors.Arrow
        };
    }

    private void SetOperation(HitTestInfo hti, Point mousePoint)
    {
        int rowIndex = hti.RowIndex;
        int columnIndex = hti.ColumnIndex;
        if (hti.Type == HitTestType.Cell)
        {
            WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInMouseDown, true);
            return;
        }

        switch (hti.TypeInternal)
        {
            case HitTestTypeInternal.RowResizeTop:
                if (rowIndex != 1)
                {
                    WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackRowHeadersResize, true);
                    WorksheetViewImpl.TrackRowIndex = rowIndex - 1;
                    // Record initial mouse position and row height
                    WorksheetViewImpl.initialMouseY = mousePoint.Y;
                    WorksheetViewImpl.initialRowHeight = Worksheet.Rows[rowIndex - 1].RowHeight;
                }

                break;
            case HitTestTypeInternal.RowResizeBottom:
                if (rowIndex != Worksheet.MaxRowCount)
                {
                    WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackRowHeadersResize, true);
                    WorksheetViewImpl.TrackRowIndex = rowIndex;
                    // Record initial mouse position and row height
                    WorksheetViewImpl.initialMouseY = mousePoint.Y;
                    WorksheetViewImpl.initialRowHeight = Worksheet.Rows[rowIndex].RowHeight;
                }

                break;
            case HitTestTypeInternal.ColumnResizeLeft:
                if (columnIndex != 1)
                {
                    WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackColHeadersResize, true);
                    WorksheetViewImpl.TrackColumnIndex = columnIndex - 1;
                    // Record initial mouse position and column width
                    WorksheetViewImpl.initialMouseX = mousePoint.X;
                    WorksheetViewImpl.initialColumnWidth = Worksheet.Columns[columnIndex - 1].ColumnWidth;
                }

                break;
            case HitTestTypeInternal.ColumnResizeRight:
                if (columnIndex != Worksheet.MaxColumnCount)
                {
                    WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackColHeadersResize, true);
                    WorksheetViewImpl.TrackColumnIndex = columnIndex;
                    // Record initial mouse position and column width
                    WorksheetViewImpl.initialMouseX = mousePoint.X;
                    WorksheetViewImpl.initialColumnWidth = Worksheet.Columns[columnIndex].ColumnWidth;
                }

                break;
            default:
                break;
        }
    }

    private void ResetSheetState()
    {
        WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInMouseDown, false);
        WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackRowHeadersResize, false);
        WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationTrackColHeadersResize, false);
        HostControl.Cursor = Cursors.Arrow;
    }

    private void HandleDoubleClick(object? sender, EventArgs e)
    {
        MouseEventArgs mouseEventArgs = (MouseEventArgs)e;
        MouseButtons mouseButtons = mouseEventArgs.Button;
        if (mouseButtons == MouseButtons.Left)
        {
            Point p = mouseEventArgs.Location;
            HitTestInfo? hti = WorksheetViewImpl.HitTest(p);
            if (hti is null)
            {
                return;
            }

            if (hti.Type == HitTestType.Cell)
            {
                WorksheetViewImpl.SheetState.SetState(WorksheetViewState.OperationInBeginEdit, true);
                //OnCellDoubleClick(new CellClickEventArgs(hti.RowIndex, hti.ColumnIndex, MouseButtons.None));

                StartEdit(hti.RowIndex, hti.ColumnIndex);
            }
        }
    }

    #endregion

    #region Keyboard Events

    private void HandlePreviewKeyDown(object? sender, PreviewKeyDownEventArgs e)
    {
        //if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
        //{
        //	e.IsInputKey = true;
        //}
        e.IsInputKey = true;
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        // Track Ctrl key state for multi-area selection
        if (e.KeyCode == Keys.ControlKey || e.Modifiers == Keys.Control)
        {
            _isCtrlPressed = true;
        }

        // Excel-like shape behavior: when a floating shape is selected, keyboard should act on it first.
        if (_shapeController?.SelectedShape is not null)
        {
            // Esc: clear both shape selection and range selection
            if (e.KeyCode == Keys.Escape)
            {
                _shapeController.ClearSelection();
                Selection.Reset();
                Application.Instance.Selection = null;
                WorksheetView.RefreshView();
                e.Handled = true;
                return;
            }

            // Delete/Backspace: delete selected shape
            if (e.KeyCode is Keys.Delete or Keys.Back)
            {
                if (_shapeController.DeleteSelectedShape())
                {
                    HostControl.Invalidate();
                }
                e.Handled = true;
                return;
            }

            // Arrow keys: nudge shape (Shift accelerates)
            if (e.KeyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
            {
                int step = e.Shift ? 10 : 1;
                var shape = _shapeController.SelectedShape;
                if (shape is not null)
                {
                    int dx = 0, dy = 0;
                    switch (e.KeyCode)
                    {
                        case Keys.Left: dx = -step; break;
                        case Keys.Right: dx = step; break;
                        case Keys.Up: dy = -step; break;
                        case Keys.Down: dy = step; break;
                    }
                    shape.Location = new Point(shape.Location.X + dx, shape.Location.Y + dy);
                    HostControl.Invalidate();
                }

                e.Handled = true;
                return;
            }
        }

        Keys keyData = e.KeyData;

        // Commands are initialized in Worksheet.Initialization(), so we can directly use CommandManager
        Command? command = CommandManager.GetCommand(keyData);
        if (command is not null)
        {
            command.Execute(WorksheetView);
        }
        else
        {
            //todo 文本编辑
            //StartEdit(ActiveRowIndex, ActiveColumnIndex, key.ToString());
        }

        e.Handled = true;
    }

    /// <summary>
    /// Ensures the active cell is visible in the viewport
    /// </summary>
    private void EnsureActiveCellVisible()
    {
        int activeRow = WorksheetImpl.ActiveRowIndex;
        int activeColumn = WorksheetImpl.ActiveColumnIndex;

        // Check if active cell is outside visible area
        if (activeRow < WorksheetView.FirstVisibleRow)
        {
            // Scroll up to show active cell
            WorksheetView.FirstVisibleRow = Math.Max(1, activeRow);
            WorksheetView.FirstVisibleRowScrollTop = 0;
        }
        else if (activeRow > WorksheetView.LastVisibleRow)
        {
            // Scroll down to show active cell
            // Calculate how many rows to scroll
            int rowsToScroll = activeRow - WorksheetView.LastVisibleRow;
            WorksheetView.FirstVisibleRow = Math.Min(Worksheet.MaxRowCount, WorksheetView.FirstVisibleRow + rowsToScroll);
            WorksheetView.FirstVisibleRowScrollTop = 0;
        }

        if (activeColumn < WorksheetView.FirstVisibleColumn)
        {
            // Scroll left to show active cell
            WorksheetView.FirstVisibleColumn = Math.Max(1, activeColumn);
            WorksheetView.FirstVisibleColumnScrollLeft = 0;
        }
        else if (activeColumn > WorksheetView.LastVisibleColumn)
        {
            // Scroll right to show active cell
            // Calculate how many columns to scroll
            int columnsToScroll = activeColumn - WorksheetView.LastVisibleColumn;
            WorksheetView.FirstVisibleColumn = Math.Min(Worksheet.MaxColumnCount, WorksheetView.FirstVisibleColumn + columnsToScroll);
            WorksheetView.FirstVisibleColumnScrollLeft = 0;
        }

        // Recompute layout after scroll changes
        WorksheetViewImpl.ComputeLayoutData();
    }

    private void HandleKeyUp(object? sender, KeyEventArgs e)
    {
        // Track Ctrl key state for multi-area selection
        if (e.KeyCode == Keys.ControlKey)
        {
            _isCtrlPressed = false;
        }

        Keys key = e.KeyCode;

        if (key == Keys.Escape)
        {
            // Clear selection on Escape
            _shapeController?.ClearSelection();
            Selection.Reset();
            Application.Instance.Selection = null;
            WorksheetView.RefreshView();
        }
    }

    #endregion

    private void OnResize()
    {
        WorksheetViewImpl.ComputeLayoutData();
        HostControl.Invalidate();
    }

    public IRange GetRange(int rowIndex, int columnIndex)
    {
        IMergedCellsModel mergedCellsModel = WorksheetImpl.MergedCellsModel;
        IRange? range = mergedCellsModel.GetMergedCell(rowIndex, columnIndex);
        return range ?? Worksheet.Cells[rowIndex, columnIndex];
    }

    public void Dispose()
    {
        HostControl.Paint -= OnPaint;
        HostControl.VisibleChanged -= HandleVisibleChanged;
        HostControl.ClientSizeChanged -= HandleClientSizeChanged;
        HostControl.MouseDown -= HandleMouseDown;
        HostControl.MouseMove -= HandleMouseMove;
        HostControl.MouseUp -= HandleMouseUp;
        HostControl.MouseWheel -= HandleMouseWheel;
        HostControl.ClientSizeChanged -= HandleClientSizeChanged;
        HostControl.VisibleChanged -= HandleVisibleChanged;
        HostControl.KeyDown -= HandleKeyDown;
        HostControl.KeyUp -= HandleKeyUp;
        HostControl.PreviewKeyDown -= HandlePreviewKeyDown;
        HostControl.DoubleClick -= HandleDoubleClick;

        GC.SuppressFinalize(this);
    }
}