namespace Griddy.Spreadsheet;

internal abstract class AbstractTextCellEditor : AbstractCellEditor
{
    protected TextBoxBase TextBox => (TextBoxBase)Control;

    public AbstractTextCellEditor(Control hostControl, Control control) : base(hostControl, control)
    {
    }

    public override void CancelEditing()
    {
        TextBox.Clear();
        TextBox.Hide();
    }

    public override void EndEditing()
    {
        throw new NotImplementedException();
    }

    public override object? GetValue()
    {
        return TextBox.Text;
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {

        throw new NotImplementedException();
    }
}