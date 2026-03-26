using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class TriangleShape : Shape
{
    /// <summary>
    /// 三角形方向：0=向上，90=向右，180=向下，270=向左
    /// </summary>
    public float TriangleDirection { get; set; } = 0f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float centerX = Size.Width / 2f;
        float centerY = Size.Height / 2f;
        
        // 计算三个顶点（默认向上）
        PointF[] points = new PointF[3];
        points[0] = new PointF(centerX, 0); // 顶部
        points[1] = new PointF(0, Size.Height); // 左下
        points[2] = new PointF(Size.Width, Size.Height); // 右下
        
        // 如果需要旋转
        if (Math.Abs(TriangleDirection) > float.Epsilon)
        {
            using Matrix matrix = new Matrix();
            matrix.RotateAt(TriangleDirection, new PointF(centerX, centerY));
            matrix.TransformPoints(points);
        }
        
        path.AddPolygon(points);
        return path;
    }
}

