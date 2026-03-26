using System.Drawing.Drawing2D;

namespace Griddy.Drawing.Shapes;

/// <summary>
/// 组合形状，可以包含多个子形状
/// </summary>
public class GroupShape : Shape
{
    private ShapeCollection _children = new ShapeCollection();

    /// <summary>
    /// 子形状集合
    /// </summary>
    public ShapeCollection Children => _children;

    protected override GraphicsPath GetPath()
    {
        // 组合形状的路径是所有子形状的边界框
        GraphicsPath path = new GraphicsPath();
        if (_children.Count == 0)
        {
            path.AddRectangle(new Rectangle(Point.Empty, Size));
            return path;
        }

        // 计算所有子形状的边界框
        RectangleF? bounds = null;
        foreach (var child in _children)
        {
            if (!child.Visible) continue;
            
            PointF[] corners = GetTransformedCornersForChild(child);
            RectangleF childBounds = GetBoundingBoxFromCorners(corners);
            
            if (bounds == null)
            {
                bounds = childBounds;
            }
            else
            {
                bounds = RectangleF.Union(bounds.Value, childBounds);
            }
        }

        if (bounds.HasValue)
        {
            path.AddRectangle(Rectangle.Round(bounds.Value));
        }
        else
        {
            path.AddRectangle(new Rectangle(Point.Empty, Size));
        }

        return path;
    }

    public override void Draw(DrawingContext drawingContext)
    {
        if (!Visible) return;

        // 绘制所有子形状
        foreach (var child in _children)
        {
            child.Draw(drawingContext);
        }

        // 如果选中，绘制组合的控制框
        if (IsSelected || IsHovered)
        {
            DrawAdornments(drawingContext);
        }
    }

    public override bool HitTest(Point point, out HandleType handleType)
    {
        // 先检查控制柄
        handleType = HitTestHandles(point);
        if (handleType != HandleType.None) return true;

        // 检查子形状（从后往前）
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            var child = _children[i];
            if (child.HitTest(point, out var childHandle))
            {
                handleType = HandleType.Move; // 组合内部点击视为移动组合
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 从角点计算边界框
    /// </summary>
    private static RectangleF GetBoundingBoxFromCorners(PointF[] corners)
    {
        if (corners.Length == 0) return RectangleF.Empty;
        
        float minX = corners.Min(p => p.X);
        float minY = corners.Min(p => p.Y);
        float maxX = corners.Max(p => p.X);
        float maxY = corners.Max(p => p.Y);
        
        return new RectangleF(minX, minY, maxX - minX, maxY - minY);
    }

    /// <summary>
    /// 更新组合的边界框
    /// </summary>
    public void UpdateBounds()
    {
        if (_children.Count == 0)
        {
            Location = Point.Empty;
            Size = Size.Empty;
            return;
        }

        RectangleF? bounds = null;
        foreach (var child in _children)
        {
            if (!child.Visible) continue;
            
            PointF[] corners = GetTransformedCornersForChild(child);
            RectangleF childBounds = GetBoundingBoxFromCorners(corners);
            
            if (bounds == null)
            {
                bounds = childBounds;
            }
            else
            {
                bounds = RectangleF.Union(bounds.Value, childBounds);
            }
        }

        if (bounds.HasValue)
        {
            Location = new Point((int)bounds.Value.X, (int)bounds.Value.Y);
            Size = new Size((int)bounds.Value.Width, (int)bounds.Value.Height);
        }
    }

    /// <summary>
    /// 获取子形状的变换后角点
    /// </summary>
    private static PointF[] GetTransformedCornersForChild(Shape child)
    {
        PointF tl = new PointF(child.Location.X, child.Location.Y);
        PointF tr = new PointF(child.Location.X + child.Size.Width, child.Location.Y);
        PointF br = new PointF(child.Location.X + child.Size.Width, child.Location.Y + child.Size.Height);
        PointF bl = new PointF(child.Location.X, child.Location.Y + child.Size.Height);
        if (Math.Abs(child.Angle) < float.Epsilon)
        {
            return new[] { tl, tr, br, bl };
        }
        PointF center = new PointF(child.Location.X + child.Size.Width / 2f, child.Location.Y + child.Size.Height / 2f);
        return new[] { tl, tr, br, bl }.Select(p => RotatePointStatic(p, center, child.Angle)).ToArray();
    }

    /// <summary>
    /// 旋转点（静态方法）
    /// </summary>
    private static PointF RotatePointStatic(PointF point, PointF origin, float angleDegrees)
    {
        double rad = angleDegrees * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        float dx = point.X - origin.X;
        float dy = point.Y - origin.Y;
        float x = (float)(dx * cos - dy * sin) + origin.X;
        float y = (float)(dx * sin + dy * cos) + origin.Y;
        return new PointF(x, y);
    }

    public override void ApplyManipulation(HandleType handle, Point start, Point current)
    {
        if (handle == HandleType.Move)
        {
            // 移动组合：移动所有子形状
            int dx = current.X - start.X;
            int dy = current.Y - start.Y;
            
            foreach (var child in _children)
            {
                child.Location = new Point(child.Location.X + dx, child.Location.Y + dy);
            }
            
            UpdateBounds();
        }
        else if (handle == HandleType.Rotate)
        {
            // 旋转组合：围绕组合中心旋转所有子形状
            float centerX = Location.X + Size.Width / 2f;
            float centerY = Location.Y + Size.Height / 2f;
            
            double a1 = Math.Atan2(start.Y - centerY, start.X - centerX);
            double a2 = Math.Atan2(current.Y - centerY, current.X - centerX);
            float deltaDeg = (float)((a2 - a1) * 180.0 / Math.PI);
            
            while (deltaDeg > 180) deltaDeg -= 360;
            while (deltaDeg < -180) deltaDeg += 360;
            
            foreach (var child in _children)
            {
                // 计算子形状相对于组合中心的位置
                float childCenterX = child.Location.X + child.Size.Width / 2f;
                float childCenterY = child.Location.Y + child.Size.Height / 2f;
                
                // 旋转子形状的中心点
                PointF rotatedCenter = RotatePoint(
                    new PointF(childCenterX, childCenterY),
                    new PointF(centerX, centerY),
                    deltaDeg);
                
                // 更新子形状的位置
                child.Location = new Point(
                    (int)(rotatedCenter.X - child.Size.Width / 2f),
                    (int)(rotatedCenter.Y - child.Size.Height / 2f));
                
                // 旋转子形状的角度
                child.Angle += deltaDeg;
                while (child.Angle >= 360) child.Angle -= 360;
                while (child.Angle < 0) child.Angle += 360;
            }
            
            UpdateBounds();
        }
        else
        {
            // 调整组合大小：按比例缩放所有子形状
            base.ApplyManipulation(handle, start, current);
            // TODO: 实现组合的调整大小逻辑
        }
    }
}

