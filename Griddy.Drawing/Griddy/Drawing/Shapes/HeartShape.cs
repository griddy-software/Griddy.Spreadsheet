using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class HeartShape : Shape
{
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        float scaleX = Size.Width / 100f;
        float scaleY = Size.Height / 100f;
        
        // 心形路径（使用贝塞尔曲线）
        PointF[] points = new PointF[13];
        points[0] = new PointF(centerX, centerY + 30 * scaleY);
        points[1] = new PointF(centerX - 5 * scaleX, centerY + 20 * scaleY);
        points[2] = new PointF(centerX - 25 * scaleX, centerY + 10 * scaleY);
        points[3] = new PointF(centerX - 25 * scaleX, centerY - 5 * scaleY);
        points[4] = new PointF(centerX - 25 * scaleX, centerY - 20 * scaleY);
        points[5] = new PointF(centerX - 10 * scaleX, centerY - 30 * scaleY);
        points[6] = new PointF(centerX, centerY - 25 * scaleY);
        points[7] = new PointF(centerX + 10 * scaleX, centerY - 30 * scaleY);
        points[8] = new PointF(centerX + 25 * scaleX, centerY - 20 * scaleY);
        points[9] = new PointF(centerX + 25 * scaleX, centerY - 5 * scaleY);
        points[10] = new PointF(centerX + 25 * scaleX, centerY + 10 * scaleY);
        points[11] = new PointF(centerX + 5 * scaleX, centerY + 20 * scaleY);
        points[12] = new PointF(centerX, centerY + 30 * scaleY);
        
        path.AddCurve(points, 0.5f);
        path.CloseFigure();
        
        return path;
    }
}

