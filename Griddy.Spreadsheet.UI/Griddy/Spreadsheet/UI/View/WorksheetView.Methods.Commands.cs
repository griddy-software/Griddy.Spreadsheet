using System.Text;
using System.Windows.Forms;
using Griddy.Forms;
using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    
    internal void SelectAll()
    {
        WorkseetUiImpl.Selection.Reset();
        WorkseetUiImpl.Selection.StartFeed(Worksheet.Cells, false, false);
        Application.Instance.Selection = WorkseetUiImpl.Selection.Value;
        RefreshView();
    }

    internal void Delete()
    {
        if (WorkseetUiImpl.Selection.Value is not { } range)
            return;
        range.ClearContents();
        RefreshView();
    }

    internal void Copy()
    {
        string text = BuildSelectionTextForClipboard() ?? string.Empty;
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // 剪贴板被其他进程占用时忽略
        }
    }

    internal void Cut()
    {
        Copy();
        if (WorkseetUiImpl.Selection.Value is not { } range)
            return;
        range.ClearContents();
        RefreshView();
    }

    internal void Paste()
    {
        if (!Clipboard.ContainsText())
            return;
        string? text = Clipboard.GetText();
        if (string.IsNullOrEmpty(text))
            return;

        int row0 = WorksheetImpl.ActiveRowIndex;
        int col0 = WorksheetImpl.ActiveColumnIndex;
        string[] lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        for (int i = 0; i < lines.Length; i++)
        {
            string[] cells = lines[i].Split('\t');
            for (int j = 0; j < cells.Length; j++)
            {
                int r = row0 + i;
                int c = col0 + j;
                if (r > Worksheet.MaxRowCount || c > Worksheet.MaxColumnCount)
                    continue;
                Worksheet.Cells[r, c].Value = cells[j];
            }
        }

        RefreshView();
    }

    internal void EnterDate()
    {
        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        Worksheet.Cells[r, c].Value = DateTime.Today;
        RefreshView();
    }

    internal void EnterTime()
    {
        int r = WorksheetImpl.ActiveRowIndex;
        int c = WorksheetImpl.ActiveColumnIndex;
        Worksheet.Cells[r, c].Value = DateTime.Now.TimeOfDay;
        RefreshView();
    }

    /// <summary>Excel：Ctrl+D 向下填充。</summary>
    internal void FillDown()
    {
        if (WorkseetUiImpl.Selection.Value is not IRange sel)
            return;
        if (sel.EndRow <= sel.StartRow)
            return;

        WorksheetImpl.BeginUndoGroup("Fill Down");
        try
        {
            for (int c = sel.StartColumn; c <= sel.EndColumn; c++)
            {
                IRange top = Worksheet.Cells[sel.StartRow, c];
                for (int r = sel.StartRow + 1; r <= sel.EndRow; r++)
                {
                    IRange dst = Worksheet.Cells[r, c];
                    if (top.HasFormula)
                        dst.Formula = top.Formula;
                    else
                        dst.Value = top.Value;
                }
            }
        }
        finally
        {
            WorksheetImpl.EndUndoGroup();
        }

        RefreshView();
    }

    /// <summary>Excel：Ctrl+R 向右填充。</summary>
    internal void FillRight()
    {
        if (WorkseetUiImpl.Selection.Value is not IRange sel)
            return;
        if (sel.EndColumn <= sel.StartColumn)
            return;

        WorksheetImpl.BeginUndoGroup("Fill Right");
        try
        {
            for (int r = sel.StartRow; r <= sel.EndRow; r++)
            {
                IRange left = Worksheet.Cells[r, sel.StartColumn];
                for (int c = sel.StartColumn + 1; c <= sel.EndColumn; c++)
                {
                    IRange dst = Worksheet.Cells[r, c];
                    if (left.HasFormula)
                        dst.Formula = left.Formula;
                    else
                        dst.Value = left.Value;
                }
            }
        }
        finally
        {
            WorksheetImpl.EndUndoGroup();
        }

        RefreshView();
    }

    /// <summary>Excel：Ctrl+E 快速填充（完整模式识别待实现）。</summary>
    internal void FlashFill()
    {
    }

    /// <summary>Excel：Ctrl+1 设置单元格格式（对话框待接入）。</summary>
    internal void FormatCells()
    {
    }

    /// <summary>Excel：Ctrl+F 查找（对话框待接入）。</summary>
    internal void Find()
    {
    }

    internal void FormatBold()
    {
        bool value = !(Worksheet.Cells[WorksheetImpl.ActiveRowIndex, WorksheetImpl.ActiveColumnIndex].Font.Bold ?? false);
        ApplyFormatToSelection("Bold", r => r.Font.Bold = value);
    }

    internal void FormatItalic()
    {
        bool value = !(Worksheet.Cells[WorksheetImpl.ActiveRowIndex, WorksheetImpl.ActiveColumnIndex].Font.Italic ?? false);
        ApplyFormatToSelection("Italic", r => r.Font.Italic = value);
    }

    internal void FormatUnderline()
    {
        bool value = !(Worksheet.Cells[WorksheetImpl.ActiveRowIndex, WorksheetImpl.ActiveColumnIndex].Font.Underline ?? false);
        ApplyFormatToSelection("Underline", r => r.Font.Underline = value);
    }

    internal void FormatStrikeout()
    {
        bool value = !(Worksheet.Cells[WorksheetImpl.ActiveRowIndex, WorksheetImpl.ActiveColumnIndex].Font.StrikeThrough ?? false);
        ApplyFormatToSelection("Strikethrough", r => r.Font.StrikeThrough = value);
    }

    private void ApplyFormatToSelection(string undoLabel, Action<IRange> apply)
    {
        WorksheetImpl.BeginUndoGroup(undoLabel);
        try
        {
            ForEachSelectionArea(apply);
        }
        finally
        {
            WorksheetImpl.EndUndoGroup();
        }

        RefreshView();
    }

    private void ForEachSelectionArea(Action<IRange> action)
    {
        if (WorkseetUiImpl.Selection.Value is not { } head)
        {
            action(Worksheet.Cells[WorksheetImpl.ActiveRowIndex, WorksheetImpl.ActiveColumnIndex]);
            return;
        }

        if (head is Range first)
        {
            for (Range? cur = first; cur != null; cur = cur.Next)
                action(cur);
        }
        else
        {
            action(head);
        }
    }

    private string? BuildSelectionTextForClipboard()
    {
        if (WorkseetUiImpl.Selection.Value is not { } head)
            return null;

        if (head is Range first)
        {
            var sb = new StringBuilder();
            for (Range? cur = first; cur != null; cur = cur.Next)
            {
                if (sb.Length > 0)
                    sb.AppendLine().AppendLine();
                sb.Append(BuildRectangularTsv(cur));
            }

            return sb.Length == 0 ? null : sb.ToString();
        }

        return BuildRectangularTsv(head);
    }

    private string BuildRectangularTsv(IRange sel)
    {
        var sb = new StringBuilder();
        for (int r = sel.StartRow; r <= sel.EndRow; r++)
        {
            for (int c = sel.StartColumn; c <= sel.EndColumn; c++)
            {
                if (c > sel.StartColumn)
                    sb.Append('\t');
                sb.Append(Worksheet.Cells[r, c].Text ?? string.Empty);
            }

            if (r < sel.EndRow)
                sb.AppendLine();
        }

        return sb.ToString();
    }
}
