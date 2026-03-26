using Griddy.Spreadsheet.View;

namespace Griddy.Spreadsheet;

internal abstract class AbstractCellEditor : ICellEditor
{
    private Control HostControl { get; set; } = null!;
    protected Control Control { get; set; } = null!;
    protected IWorksheet Worksheet { get; private set; } = null!;
    protected IWorksheetView WorksheetView { get; set; } = null!;
    protected WorksheetView WorksheetViewImpl => (WorksheetView)WorksheetView;
    protected AbstractCellEditor(Control hostControl, Control control)
    {
        HostControl = hostControl;
        Control = control;
        Control.KeyDown += HandleCellControlKeyDown;
        Control.Enabled = true;
        Control.Hide();
        HostControl.Controls.Add(Control);
    }

    public void Register(Control hostControl, Control control)
    {
    }

    public void Unregister()
    {
        Control.KeyDown -= HandleCellControlKeyDown;
        HostControl.Controls.Remove(Control);
        Control = null!;
    }

    public void BindWorksheet(IWorksheet worksheet)
    {
        Worksheet = worksheet;
    }
    public void BindWorksheetView(IWorksheetView worksheetView)
    {
        WorksheetView = worksheetView;
    }

    private void HandleCellControlKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            CancelEditing();
        }
    }

    public abstract object? GetValue();
    public abstract void BeginEditing(Point location, Size size, object? value);
    public abstract void CancelEditing();
    public abstract void EndEditing();
}