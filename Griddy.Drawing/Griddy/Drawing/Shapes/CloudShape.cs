using Griddy.Drawing.Shapes;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class CloudShape : Shape
{
    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        float w = Size.Width;
        float h = Size.Height;
        
        // 云形由多个圆弧组成
        float radius1 = h * 0.3f;
        float radius2 = h * 0.4f;
        float radius3 = h * 0.35f;
        float radius4 = h * 0.3f;
        float radius5 = h * 0.25f;
        
        // 左侧小圆
        path.AddArc(0, h * 0.2f, radius1 * 2, radius1 * 2, 90, 180);
        
        // 左中圆
        path.AddArc(w * 0.15f, h * 0.1f, radius2 * 2, radius2 * 2, 180, 180);
        
        // 顶部大圆
        path.AddArc(w * 0.3f, 0, radius3 * 2, radius3 * 2, 180, 180);
        
        // 右中圆
        path.AddArc(w * 0.6f, h * 0.1f, radius4 * 2, radius4 * 2, 0, 180);
        
        // 右侧小圆
        path.AddArc(w - radius5 * 2, h * 0.2f, radius5 * 2, radius5 * 2, 270, 180);
        
        // 底部连接
        path.AddLine(w - radius5 * 2, h * 0.2f + radius5, 0, h * 0.2f + radius1);
        
        path.CloseFigure();
        
        return path;
    }
}

