using Griddy.Chart;
using ChartModel = Griddy.Chart.Chart;

namespace Griddy.Spreadsheet.UI.Sample;

internal sealed class ChartDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Settings.HorizontalGridLine = true;
        worksheet.Settings.VerticalGridLine = true;

        worksheet.Cells["A1"].Value = "Month";
        worksheet.Cells["B1"].Value = "Sales";
        worksheet.Cells["C1"].Value = "Profit";

        string[] months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];
        double[] sales = [120, 180, 150, 210, 260, 240];
        double[] profit = [30, 50, 40, 60, 80, 70];

        for (int i = 0; i < months.Length; i++)
        {
            worksheet.Cells[$"A{i + 2}"].Value = months[i];
            worksheet.Cells[$"B{i + 2}"].Value = sales[i];
            worksheet.Cells[$"C{i + 2}"].Value = profit[i];
        }

        worksheet.Columns["A:C"].AutoFit();

        var source = worksheet.Cells["A1:C7"];

        var chart = new ChartModel
        {
            ChartType = XlChartType.xlColumnClustered,
            HasTitle = true,
        };
        chart.ChartTitle.Text = "Floating Chart (Shape)";
        chart.SetSourceData(source, XlRowCol.xlColumns);

        var chartShape = new ChartShape(chart)
        {
            Location = new Point(260, 40),
            Size = new Size(520, 300),
        };

        // float above sheet cells
        ((Worksheet)worksheet).Shapes.Add(chartShape);
    }
}

