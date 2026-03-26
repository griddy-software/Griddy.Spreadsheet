using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class TrapezoidShape : Shape
{
    /// <summary>
    /// 顶部宽度占底部宽度的比例（0-1）
    /// </summary>
    public float TopWidthRatio { get; set; } = 0.5f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float topWidth = Size.Width * Math.Max(0.1f, Math.Min(0.9f, TopWidthRatio));
        float topOffset = (Size.Width - topWidth) / 2f;
        
        PointF[] points = new PointF[4];
        points[0] = new PointF(topOffset, 0); // 左上
        points[1] = new PointF(topOffset + topWidth, 0); // 右上
        points[2] = new PointF(Size.Width, Size.Height); // 右下
        points[3] = new PointF(0, Size.Height); // 左下
        
        path.AddPolygon(points);
        return path;
    }
}

