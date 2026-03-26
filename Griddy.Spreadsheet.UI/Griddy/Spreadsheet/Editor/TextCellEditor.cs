using System.Diagnostics;
using Griddy.Spreadsheet.View;

namespace Griddy.Spreadsheet;

internal class TextCellEditor : AbstractTextCellEditor
{
    public TextCellEditor(Control hostControl) : base(hostControl, new TextBox())
    {
        TextBox.Multiline = true;
        ((TextBox)TextBox).AcceptsReturn = true;

        TextBox.BorderStyle = BorderStyle.None;
        #region event handlers
        TextBox.TextChanged += (sender, e) =>
        {
            //using Graphics g = TextBox.CreateGraphics();
            //StringFormat stringFormat = new StringFormat();
            ////stringFormat.FormatFlags= StringFormatFlags.
            //// 计算文本的宽度
            //SizeF textSize = g.MeasureString(TextBox.Text, TextBox.Font);

            //// 计算文本的高度，考虑行间距
            //int lineCount = TextBox.GetLineFromCharIndex(TextBox.Text.Length) + 1;
            //int lineHeight = TextRenderer.MeasureText("A", TextBox.Font).Height;
            //int textHeight = lineCount * lineHeight;

            //// 调整 TextBox 的大小
            //TextBox.Width = (int)textSize.Width + TextBox.Padding.Horizontal;
            //TextBox.Height = textHeight + TextBox.Padding.Vertical;
        };
        TextBox.KeyDown += (sender, e) =>
        {
            Debug.Assert(Worksheet != null);

            if (e.KeyCode == Keys.Return && e.Alt)
            {
                int selStart = TextBox.SelectionStart;
                int selEnd = TextBox.SelectionLength;

                if (selEnd != selStart)
                {
                    TextBox.Text = TextBox.Text.Remove(selStart, selEnd);
                }
                TextBox.Text = TextBox.Text.Insert(selStart, Environment.NewLine);
            }
            else if (e.KeyCode == Keys.Return)
            {
                ((WorksheetView)WorksheetView).EndEdit();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                ((WorksheetView)WorksheetView).CancelEdit();
            }
        };
        #endregion
    }

    public override void CancelEditing()
    {
        TextBox.Clear();
        TextBox.Hide();
    }

    public override void EndEditing()
    {
        TextBox.Hide();
        TextBox.Clear();
    }

    public override object? GetValue()
    {
        return TextBox.Text;
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        TextBox.Text = value?.ToString();
        TextBox.Location = location;
        TextBox.Size = size;
        TextBox.MinimumSize = size;
        TextBox.Show();
        TextBox.Focus();
        TextBox.SelectionLength = 0;
    }
}
