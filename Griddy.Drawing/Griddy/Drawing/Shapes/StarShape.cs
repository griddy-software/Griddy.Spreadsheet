using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class StarShape : Shape
{
    /// <summary>
    /// 星形的点数（默认5点星）
    /// </summary>
    public int Points { get; set; } = 5;

    /// <summary>
    /// 内半径与外半径的比例（0-1），控制星形的尖锐程度
    /// </summary>
    public float InnerRadiusRatio { get; set; } = 0.4f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        int points = Math.Max(3, Math.Min(20, Points));
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float outerRadius = Math.Min(Size.Width, Size.Height) / 2f;
        float innerRadius = outerRadius * Math.Max(0.1f, Math.Min(0.9f, InnerRadiusRatio));
        
        PointF[] starPoints = new PointF[points * 2];
        double angleStep = Math.PI / points; // 每个点的角度步长
        
        for (int i = 0; i < points * 2; i++)
        {
            double angle = i * angleStep - Math.PI / 2; // 从顶部开始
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

