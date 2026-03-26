using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class ArrowShape : Shape
{
    /// <summary>
    /// 箭头头部宽度占整体宽度的比例（0-1）
    /// </summary>
    public float ArrowHeadRatio { get; set; } = 0.3f;

    /// <summary>
    /// 箭头方向：0=向右，90=向上，180=向左，270=向下
    /// </summary>
    public float ArrowDirection { get; set; } = 0f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float headWidth = Size.Width * Math.Max(0.1f, Math.Min(0.5f, ArrowHeadRatio));
        float shaftWidth = Size.Height * 0.3f; // 箭杆宽度
        
        // 默认向右的箭头
        PointF[] points = new PointF[7];
        points[0] = new PointF(Size.Width - headWidth, 0); // 箭头顶部起点
        points[1] = new PointF(Size.Width, Size.Height / 2f); // 箭头尖端
        points[2] = new PointF(Size.Width - headWidth, Size.Height); // 箭头底部起点
        points[3] = new PointF(Size.Width - headWidth, Size.Height / 2f + shaftWidth / 2f); // 箭杆右下
        points[4] = new PointF(0, Size.Height / 2f + shaftWidth / 2f); // 箭杆左下
        points[5] = new PointF(0, Size.Height / 2f - shaftWidth / 2f); // 箭杆左上
        points[6] = new PointF(Size.Width - headWidth, Size.Height / 2f - shaftWidth / 2f); // 箭杆右上
        
        // 如果需要旋转
        if (Math.Abs(ArrowDirection) > float.Epsilon)
        {
            float centerX = Size.Width / 2f;
            float centerY = Size.Height / 2f;
            using Matrix matrix = new Matrix();
            matrix.RotateAt(ArrowDirection, new PointF(centerX, centerY));
            matrix.TransformPoints(points);
        }
        
        path.AddPolygon(points);
        return path;
    }
}

