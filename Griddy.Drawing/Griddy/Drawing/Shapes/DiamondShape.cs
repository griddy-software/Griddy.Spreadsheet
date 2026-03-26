using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class DiamondShape : Shape
{
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        
        PointF[] points = new PointF[4];
        points[0] = new PointF(centerX, 0); // 顶部
        points[1] = new PointF(Size.Width, centerY); // 右侧
        points[2] = new PointF(centerX, Size.Height); // 底部
        points[3] = new PointF(0, centerY); // 左侧
        
        path.AddPolygon(points);
        return path;
    }
}

