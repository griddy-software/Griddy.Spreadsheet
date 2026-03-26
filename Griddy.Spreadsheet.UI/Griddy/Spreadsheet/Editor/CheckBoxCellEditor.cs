namespace Griddy.Spreadsheet;

internal class CheckBoxCellEditor : AbstractCellEditor
{
    private CheckBox CheckBox => (CheckBox)Control;
     
    public CheckBoxCellEditor(Control hostControl) : base(hostControl, new CheckBox())
    {
        CheckBox.LostFocus += CheckBox_LostFocus;
    }

    private void CheckBox_LostFocus(object? sender, EventArgs e)
    {
        
    }

    public override void CancelEditing()
    {
        CheckBox.Hide();
    }

    public override void EndEditing()
    {
        CheckBox.Hide();
    }

    public override object? GetValue()
    {
        return CheckBox.Checked;
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        bool.TryParse(value?.ToString(), out bool isChecked);
        CheckBox.Checked = isChecked;
        CheckBox.Location = location;
        CheckBox.Size = size;
        CheckBox.MinimumSize = size;
        CheckBox.Show();
        CheckBox.Focus();
    }
}