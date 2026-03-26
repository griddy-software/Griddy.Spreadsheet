using System.Drawing.Drawing2D;

namespace Griddy.Drawing.Shapes;

/// <summary>
/// 连接线形状，可以连接两个形状
/// </summary>
public class ConnectorLineShape : Shape
{
    /// <summary>
    /// 起始形状
    /// </summary>
    public Shape? StartShape { get; set; }

    /// <summary>
    /// 结束形状
    /// </summary>
    public Shape? EndShape { get; set; }

    /// <summary>
    /// 起始连接点（相对于起始形状，0-1范围，0=左上，1=右下）
    /// </summary>
    public PointF StartConnectionPoint { get; set; } = new PointF(0.5f, 0.5f);

    /// <summary>
    /// 结束连接点（相对于结束形状，0-1范围）
    /// </summary>
    public PointF EndConnectionPoint { get; set; } = new PointF(0.5f, 0.5f);

    /// <summary>
    /// 连接线类型
    /// </summary>
    public ConnectorType ConnectorType { get; set; } = ConnectorType.Straight;

    protected override GraphicsPath GetPath()
    {
        GraphicsPath path = new GraphicsPath();
        
        PointF start = GetStartPoint();
        PointF end = GetEndPoint();

        switch (ConnectorType)
        {
            case ConnectorType.Straight:
                path.AddLine(start, end);
                break;
            case ConnectorType.Elbow:
                // 直角连接线
                float midX = (start.X + end.X) / 2f;
                path.AddLine(start, new PointF(midX, start.Y));
                path.AddLine(new PointF(midX, start.Y), new PointF(midX, end.Y));
                path.AddLine(new PointF(midX, end.Y), end);
                break;
            case ConnectorType.Curved:
                // 曲线连接线（使用贝塞尔曲线）
                PointF control1 = new PointF(start.X, (start.Y + end.Y) / 2f);
                PointF control2 = new PointF(end.X, (start.Y + end.Y) / 2f);
                path.AddBezier(start, control1, control2, end);
                break;
        }

        return path;
    }

    /// <summary>
    /// 获取起始点（世界坐标）
    /// </summary>
    private PointF GetStartPoint()
    {
        if (StartShape != null)
        {
            float x = StartShape.Location.X + StartShape.Size.Width * StartConnectionPoint.X;
            float y = StartShape.Location.Y + StartShape.Size.Height * StartConnectionPoint.Y;
            return new PointF(x, y);
        }
        return new PointF(Location.X, Location.Y);
    }

    /// <summary>
    /// 获取结束点（世界坐标）
    /// </summary>
    private PointF GetEndPoint()
    {
        if (EndShape != null)
        {
            float x = EndShape.Location.X + EndShape.Size.Width * EndConnectionPoint.X;
            float y = EndShape.Location.Y + EndShape.Size.Height * EndConnectionPoint.Y;
            return new PointF(x, y);
        }
        return new PointF(Location.X + Size.Width, Location.Y + Size.Height);
    }

    public override void Draw(DrawingContext drawingContext)
    {
        if (!Visible) return;

        // 更新连接线的位置和大小
        UpdateFromShapes();

        Graphics g = drawingContext.Graphics;
        using GraphicsPath path = GetPath();
        
        // 绘制连接线（不使用填充，只绘制边框）
        DrawLine(drawingContext, path);
    }

    /// <summary>
    /// 根据连接的形状更新连接线的位置和大小
    /// </summary>
    private void UpdateFromShapes()
    {
        if (StartShape == null || EndShape == null) return;

        PointF start = GetStartPoint();
        PointF end = GetEndPoint();

        Location = new Point(
            (int)Math.Min(start.X, end.X),
            (int)Math.Min(start.Y, end.Y));
        
        Size = new Size(
            (int)Math.Abs(end.X - start.X),
            (int)Math.Abs(end.Y - start.Y));
    }

    protected override bool IsPointInShape(Point point)
    {
        // 对于连接线，使用线段距离测试
        PointF start = GetStartPoint();
        PointF end = GetEndPoint();
        
        float distance = DistancePointToSegment(new PointF(point.X, point.Y), start, end);
        float tolerance = Math.Max(Line.Width / 2f, 3f);
        return distance <= tolerance;
    }

    /// <summary>
    /// 计算点到线段的距离
    /// </summary>
    private new static float DistancePointToSegment(PointF p, PointF a, PointF b)
    {
        float A = p.X - a.X;
        float B = p.Y - a.Y;
        float C = b.X - a.X;
        float D = b.Y - a.Y;

        float dot = A * C + B * D;
        float lenSq = C * C + D * D;
        float param = lenSq != 0 ? dot / lenSq : -1;

        float xx, yy;

        if (param < 0)
        {
            xx = a.X;
            yy = a.Y;
        }
        else if (param > 1)
        {
            xx = b.X;
            yy = b.Y;
        }
        else
        {
            xx = a.X + param * C;
            yy = a.Y + param * D;
        }

        float dx = p.X - xx;
        float dy = p.Y - yy;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>
/// 连接线类型
/// </summary>
public enum ConnectorType
{
    Straight,  // 直线
    Elbow,     // 直角线
    Curved     // 曲线
}

