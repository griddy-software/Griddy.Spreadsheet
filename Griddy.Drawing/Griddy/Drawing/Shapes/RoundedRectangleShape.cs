using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class RoundedRectangleShape : Shape
{
    /// <summary>
    /// 圆角半径（像素）
    /// </summary>
    public float CornerRadius { get; set; } = 10f;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        float radius = Math.Min(CornerRadius, Math.Min(Size.Width, Size.Height) / 2f);
        
        if (radius <= 0)
        {
            path.AddRectangle(new Rectangle(Point.Empty, Size));
            return path;
        }

        RectangleF rect = new RectangleF(0, 0, Size.Width, Size.Height);
        path.AddArc(rect.X, rect.Y, radius * 2, radius * 2, 180, 90); // 左上
        path.AddArc(rect.Right - radius * 2, rect.Y, radius * 2, radius * 2, 270, 90); // 右上
        path.AddArc(rect.Right - radius * 2, rect.Bottom - radius * 2, radius * 2, radius * 2, 0, 90); // 右下
        path.AddArc(rect.X, rect.Bottom - radius * 2, radius * 2, radius * 2, 90, 90); // 左下
        path.CloseFigure();
        
        return path;
    }
}

