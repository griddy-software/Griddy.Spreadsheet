using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class PolygonShape : Shape
{
    /// <summary>
    /// 多边形的边数（3=三角形，4=四边形，5=五边形，6=六边形，8=八边形等）
    /// </summary>
    public int Sides { get; set; } = 5;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        int sides = Math.Max(3, Math.Min(20, Sides));
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float radius = Math.Min(Size.Width, Size.Height) / 2f;
        
        PointF[] points = new PointF[sides];
        double angleStep = 2 * Math.PI / sides;
        
        for (int i = 0; i < sides; i++)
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

