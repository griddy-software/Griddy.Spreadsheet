using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class ExplosionShape : Shape
{
    /// <summary>
    /// 爆炸形的尖角数量
    /// </summary>
    public int Points { get; set; } = 8;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        int points = Math.Max(4, Math.Min(20, Points));
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float outerRadius = Math.Min(Size.Width, Size.Height) / 2f;
        float innerRadius = outerRadius * 0.6f;
        
        PointF[] starPoints = new PointF[points * 2];
        double angleStep = Math.PI / points;
        
        for (int i = 0; i < points * 2; i++)
        {
            double angle = i * angleStep - Math.PI / 2;
            float radius = (i % 2 == 0) ? outerRadius : innerRadius;
            starPoints[i] = new PointF(
                centerX + (float)(radius * Math.Cos(angle)),
                centerY + (float)(radius * Math.Sin(angle))
            );
        }
        
        path.AddPolygon(starPoints);
        return path;
    }
}

