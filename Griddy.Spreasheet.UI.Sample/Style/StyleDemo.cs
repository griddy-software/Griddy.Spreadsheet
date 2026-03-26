namespace Griddy.Spreadsheet.UI.Sample;

internal class StyleDemo: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        int rowIndex = 1;
        foreach (var style in Workbook.Styles)
        {
            IRange ax = worksheet.Cells[rowIndex++, 1];
            ax.Value = style.Name;
            ax.Style = style.Name;
        }
        worksheet.Cells["A1:A50"].AutoFit();
    }
}

internal class StyleDemo1: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        IRange A1 = worksheet.Cells["A1"];
        A1.Value = "Style Demo";
        A1.Font.Bold = true;
        A1.Font.Size = 26;
        A1.Font.Color = Color.Red;
        A1.Font.Underline = true;
        A1.Font.Italic = true;
        A1.HorizontalAlignment = XlHAlign.xlHAlignCenter;
        A1.VerticalAlignment = XlVAlign.xlVAlignCenter;
        
        A1.Interior.Color = Color.Yellow;
        A1.AutoFit();
    }
}
