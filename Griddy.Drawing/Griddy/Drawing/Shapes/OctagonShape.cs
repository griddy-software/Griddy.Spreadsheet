using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class OctagonShape : Shape
{
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float radius = Math.Min(Size.Width, Size.Height) / 2f;
        
        PointF[] points = new PointF[8];
        double angleStep = Math.PI / 4; // 45度
        
        for (int i = 0; i < 8; i++)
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

