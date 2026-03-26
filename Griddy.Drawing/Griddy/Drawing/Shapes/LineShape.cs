using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class LineShape : Shape
{
    // Line uses Location as start point, and Location + Size as end point
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        Point p1 = Point.Empty;
        Point p2 = new Point(Size.Width, Size.Height);
        path.AddLine(p1, p2);
        return path;
    }
}


