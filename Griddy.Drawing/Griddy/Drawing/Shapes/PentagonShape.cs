using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class PentagonShape : Shape
{
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float radius = Math.Min(Size.Width, Size.Height) / 2f;
        
        PointF[] points = new PointF[5];
        double angleStep = 2 * Math.PI / 5;
        
        for (int i = 0; i < 5; i++)
        {
            double angle = i * angleStep - Math.PI / 2; // 从顶部开始
            points[i] = new PointF(
                centerX + (float)(radius * Math.Cos(angle)),
                centerY + (float)(radius * Math.Sin(angle))
            );
        }
        
        path.AddPolygon(points);
        return path;
    }
}

