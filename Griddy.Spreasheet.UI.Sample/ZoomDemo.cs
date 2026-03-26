namespace Griddy.Spreadsheet.UI.Sample;

internal class ZoomDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Zoom = 2.5f;
        IRange A1 = worksheet.Range("A1");
        A1.Value = "Zoom Demo   " + worksheet.Zoom;
        worksheet.ZoomChanged += (sender, e) =>
        {
            A1.Value = "Zoom : " + e.Worksheet.Zoom;
        };
    }
}