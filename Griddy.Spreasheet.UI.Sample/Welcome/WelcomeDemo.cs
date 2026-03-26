namespace Griddy.Spreadsheet.UI.Sample;

internal class WelcomeDemo:DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Settings.HorizontalGridLine = false;
        worksheet.Settings.VerticalGridLine = false;
        IRange B1F1 = worksheet.Range("B1:F1");
        B1F1.Merge();
        B1F1.Font.Bold = true;
        B1F1.Font.Size = 36;
        B1F1.Font.Color = Color.Red;

        B1F1.VerticalAlignment = XlVAlign.xlVAlignCenter;
        B1F1.HorizontalAlignment = XlHAlign.xlHAlignLeft;
        B1F1.Value = "Griddy.Spreadsheet 0.1";
        B1F1.AutoFit();
        B1F1.Borders[XlBordersIndex.xlEdgeBottom].Color = Color.Blue;
        B1F1.Borders[XlBordersIndex.xlEdgeBottom].Weight = XlBorderWeight.xlThick;
    }
}