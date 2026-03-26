namespace Griddy.Spreadsheet;

internal class RichTextCellEditor : AbstractTextCellEditor
{
    internal RichTextBox RichTextBox => (RichTextBox)Control;

    public RichTextCellEditor(Control hostControl) : base(hostControl, CreateRichTextBox())
    {
        InstallShortcuts();
    }

    ~RichTextCellEditor()
    {
        UninstallShortcuts();
    }

    protected RichTextCellEditor(Control hostControl, Control control)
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
        if (RichTextBox.Rtf is null)
        {
            return null;
        }

        return RichString.FromRtf(RichTextBox.Rtf);
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        if (value is RichString richString)
        {
            RichTextBox.Rtf = richString.ToRtf();
        }
        else
        {
            RichTextBox.Text = value?.ToString() ?? string.Empty;
        }

        RichTextBox.Location = location;
        RichTextBox.Size = size;
        RichTextBox.Show();
        
        RichTextBox.Focus();
    }

    private static RichTextBox CreateRichTextBox()
    {
        return new RichTextBox
        {
            Multiline = true,
            WordWrap = true,
            ScrollBars = RichTextBoxScrollBars.None,
            BorderStyle = BorderStyle.None,
            HideSelection = false,
            AcceptsTab = true,
            
        };
    }

    /// <summary>
    /// install keyboard shortcuts
    /// </summary>
    private void InstallShortcuts()
    {
        RichTextBox.KeyDown += RichTextBox_KeyDown;
    }

    /// <summary>
    /// uninstall keyboard shortcuts
    /// </summary>
    private void UninstallShortcuts()
    {
        RichTextBox.KeyDown -= RichTextBox_KeyDown;
    }

    private abstract class Action
    {
        public abstract void Exec(RichTextBox richTextBox, object? value);
    }

    private class BoldAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
            if (selectionFont is null)
            {
                richTextBox.SelectionFont = new System.Drawing.Font(richTextBox.Font, System.Drawing.FontStyle.Bold);
            }
            else
            {
                richTextBox.SelectionFont =
                    new System.Drawing.Font(selectionFont, selectionFont.Style ^ System.Drawing.FontStyle.Bold);
            }
        }
    }

    private class ItalicAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
            if (selectionFont is null)
            {
                richTextBox.SelectionFont = new System.Drawing.Font(richTextBox.Font, System.Drawing.FontStyle.Italic);
            }
            else
            {
                richTextBox.SelectionFont = new System.Drawing.Font(selectionFont,
                    selectionFont.Style ^ System.Drawing.FontStyle.Italic);
            }
        }
    }

    private class UnderlineAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
            if (selectionFont is null)
            {
                richTextBox.SelectionFont =
                    new System.Drawing.Font(richTextBox.Font, System.Drawing.FontStyle.Underline);
            }
            else
            {
                richTextBox.SelectionFont = new System.Drawing.Font(selectionFont,
                    selectionFont.Style ^ System.Drawing.FontStyle.Underline);
            }
        }
    }

    private class StrikethroughAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
            if (selectionFont is null)
            {
                richTextBox.SelectionFont =
                    new System.Drawing.Font(richTextBox.Font, System.Drawing.FontStyle.Strikeout);
            }
            else
            {
                richTextBox.SelectionFont = new System.Drawing.Font(selectionFont,
                    selectionFont.Style ^ System.Drawing.FontStyle.Strikeout);
            }
        }
    }

    private class FontSizeAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            if (value is float fontSize)
            {
                System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
                if (selectionFont is not null)
                {
                    richTextBox.SelectionFont =
                        new System.Drawing.Font(selectionFont.Name, fontSize, selectionFont.Style);
                }
            }
        }
    }

    private class FontColorAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            if (value is System.Drawing.Color color)
            {
                richTextBox.SelectionColor = color;
            }
        }
    }

    private class BackColorAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            if (value is System.Drawing.Color color)
            {
                richTextBox.SelectionBackColor = color;
            }
        }
    }

    private class FontFamilyAction : Action
    {
        public override void Exec(RichTextBox richTextBox, object? value)
        {
            if (value is System.Drawing.FontFamily fontFamily)
            {
                System.Drawing.Font? selectionFont = richTextBox.SelectionFont;
                if (selectionFont is not null)
                {
                    richTextBox.SelectionFont =
                        new System.Drawing.Font(fontFamily, selectionFont.Size, selectionFont.Style);
                }
            }
        }
    }

    private void RichTextBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.B)
        {
            new BoldAction().Exec(RichTextBox, null);
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.I)
        {
            new ItalicAction().Exec(RichTextBox, null);
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.U)
        {
            new UnderlineAction().Exec(RichTextBox, null);
            e.Handled = true;
        }
    }
}