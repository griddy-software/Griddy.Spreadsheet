using System.Diagnostics;
using Griddy.Forms;

namespace Griddy.Spreadsheet;

internal class SimpleRichTextCellEditor : AbstractTextCellEditor
{
    internal SimpleRichTextBox RichTextBox => (SimpleRichTextBox)Control;

    public SimpleRichTextCellEditor(Control hostControl) : base(hostControl, CreateSimpleRichTextBox())
    {
    }

    ~SimpleRichTextCellEditor()
    {
    }

    protected SimpleRichTextCellEditor(Control hostControl, Control control)
        : base(hostControl, control)
    {
    }

    public override void CancelEditing()
    {
        RichTextBox.Clear();
        RichTextBox.Hide();
    }

    public override void EndEditing()
    {
        RichTextBox.Clear();
        RichTextBox.Hide();
    }

    public override object? GetValue()
    {
        return RichTextBox.Content;
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        Debug.Assert(value is SimpleRichString);
        RichTextBox.Content = (SimpleRichString)value;


        RichTextBox.Location = location;
        RichTextBox.Size = size;
        RichTextBox.Show();

        RichTextBox.Focus();
    }

    private static SimpleRichTextBox CreateSimpleRichTextBox()
    {
        return new SimpleRichTextBox
        {
            
        };
    }
}