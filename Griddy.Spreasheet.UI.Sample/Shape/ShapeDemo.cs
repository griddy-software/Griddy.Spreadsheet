using Griddy.Drawing;

namespace Griddy.Spreadsheet.UI.Sample;

internal sealed class ShapeDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Settings.HorizontalGridLine = true;
        worksheet.Settings.VerticalGridLine = true;

        worksheet.Cells["A1"].Value = "Shape Demo (drag/resize/rotate)";
        worksheet.Cells["A1"].Font.Bold = true;
        worksheet.Cells["A1"].Font.Size = 16;
        worksheet.Cells["A1"].AutoFit();

        var ws = (Worksheet)worksheet;

        var rect = new RectangleShape
        {
            Location = new Point(80, 80),
            Size = new Size(200, 120),
            Fill = new SolidFill(Color.FromArgb(46, 137, 255)),
            Text = "Rectangle",
            TextColor = Color.White,
        };
        ws.Shapes.Add(rect);

        var ellipse = new EllipseShape
        {
            Location = new Point(320, 90),
            Size = new Size(180, 110),
            Fill = new SolidFill(Color.FromArgb(255, 99, 132)),
            Text = "Ellipse",
            TextColor = Color.White,
        };
        ws.Shapes.Add(ellipse);

        var star = new StarShape
        {
            Location = new Point(540, 70),
            Size = new Size(160, 160),
            Fill = new SolidFill(Color.FromArgb(76, 175, 80)),
            Text = "Star",
            TextColor = Color.White,
        };
        ws.Shapes.Add(star);

        var arrow = new ArrowShape
        {
            Location = new Point(120, 240),
            Size = new Size(260, 90),
            Fill = new SolidFill(Color.FromArgb(255, 193, 7)),
            Text = "Arrow (try rotate)",
            TextColor = Color.FromArgb(30, 30, 30),
            Angle = 10,
        };
        ws.Shapes.Add(arrow);

        var diamond = new DiamondShape
        {
            Location = new Point(440, 240),
            Size = new Size(160, 120),
            Fill = new SolidFill(Color.FromArgb(156, 39, 176)),
            Text = "Diamond",
            TextColor = Color.White,
            Angle = -12,
        };
        ws.Shapes.Add(diamond);
    }
}

