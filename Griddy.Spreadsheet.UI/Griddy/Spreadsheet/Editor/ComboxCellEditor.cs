namespace Griddy.Spreadsheet;

internal class ComboxCellEditor : AbstractCellEditor
{
    private ComboBox ComboBox => (ComboBox)Control;
    public ComboxCellEditor(Control hostControl) : base(hostControl, new ComboBox())
    {

    }

    public override void CancelEditing()
    {
        throw new NotImplementedException();
    }

    public override void EndEditing()
    {
        ComboBox.Items.Clear();
        ComboBox.Hide();
    }

    public override object? GetValue()
    {
        return ComboBox.SelectedIndex;
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        if (value == null)
        {
            ComboBox.Items.Clear();
            ComboBox.Location = location;
            ComboBox.Size = size;
            ComboBox.Show();
            ComboBox.Focus();
        }
        else
        {
            SelectCellValue selectCellValue = (SelectCellValue)value;
            ComboBox.Items.AddRange(selectCellValue.Values);
            ComboBox.SelectedIndex = selectCellValue.SelectedIndex;
            ComboBox.Location = location;
            ComboBox.Size = size;
            ComboBox.Show();
            ComboBox.Focus();
        }
    }
}
