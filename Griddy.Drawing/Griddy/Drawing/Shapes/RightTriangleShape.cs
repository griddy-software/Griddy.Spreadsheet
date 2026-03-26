using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class RightTriangleShape : Shape
{
    /// <summary>
    /// 直角位置：0=左上，1=右上，2=右下，3=左下
    /// </summary>
    public int RightAngleCorner { get; set; } = 2;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        PointF[] points = new PointF[3];
        
        switch (RightAngleCorner % 4)
        {
            case 0: // 左上
                points[0] = new PointF(0, 0);
                points[1] = new PointF(Size.Width, 0);
                points[2] = new PointF(0, Size.Height);
                break;
            case 1: // 右上
                points[0] = new PointF(0, 0);
                points[1] = new PointF(Size.Width, 0);
                points[2] = new PointF(Size.Width, Size.Height);
                break;
            case 2: // 右下
                points[0] = new PointF(Size.Width, 0);
                points[1] = new PointF(Size.Width, Size.Height);
                points[2] = new PointF(0, Size.Height);
                break;
            case 3: // 左下
                points[0] = new PointF(0, 0);
                points[1] = new PointF(Size.Width, Size.Height);
                points[2] = new PointF(0, Size.Height);
                break;
        }
        
        path.AddPolygon(points);
        return path;
    }
}

