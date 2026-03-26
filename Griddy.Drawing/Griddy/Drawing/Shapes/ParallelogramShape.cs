using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class ParallelogramShape : Shape
{
    /// <summary>
    /// 倾斜角度（像素偏移量）
    /// </summary>
    public float SkewOffset { get; set; } = 20f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float offset = Math.Max(0, Math.Min(Size.Width * 0.5f, SkewOffset));
        
        PointF[] points = new PointF[4];
        points[0] = new PointF(offset, 0); // 左上
        points[1] = new PointF(Size.Width, 0); // 右上
        points[2] = new PointF(Size.Width - offset, Size.Height); // 右下
        points[3] = new PointF(0, Size.Height); // 左下
        
        path.AddPolygon(points);
        return path;
    }
}

