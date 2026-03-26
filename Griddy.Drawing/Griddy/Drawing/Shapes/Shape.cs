using System.Drawing.Drawing2D;

namespace Griddy.Drawing.Shapes;

public abstract class Shape
{
    // 控制框与控制柄尺寸常量
    protected const int HandleSquareSize = 10;
    protected const int RotateHandleSize = 14;
    protected const int RotateHandleOffset = 54;
    protected const int HitTestCircleRadius = 6;

    public bool IsSelected { get; set; } = false;
    public bool IsHovered { get; set; } = false;
    public bool Visible { get; set; } = true;
    //旋转角度
    public float Angle { get; set; } = 0.0f;

    public Point Location { get; set; } = Point.Empty;
    public Size Size { get; set; } = Size.Empty;
    public Fill Fill { get; set; } = NoFill.Instance;
    public Line Line { get; set; } = new Line() { Color = Color.Black };

    // 文字相关属性
    public string Text { get; set; } = string.Empty;
    public Font? Font { get; set; } = new Font("Arial", 12f);
    public Color TextColor { get; set; } = Color.Black;
    public StringAlignment TextHorizontalAlignment { get; set; } = StringAlignment.Center;
    public StringAlignment TextVerticalAlignment { get; set; } = StringAlignment.Center;

    /// <summary>
    /// 获取形状的 GraphicsPath（局部坐标，不考虑旋转和位置变换）
    /// </summary>
    protected abstract GraphicsPath GetPath();

    public virtual void Draw(DrawingContext drawingContext)
    {
        if (!Visible) return;

        Graphics g = drawingContext.Graphics;
        GraphicsState state = g.Save();

        try
        {
            // 应用变换：先平移到中心，旋转，再平移回位置
            float centerX = Location.X + Size.Width / 2f;
            float centerY = Location.Y + Size.Height / 2f;
            g.TranslateTransform(centerX, centerY);
            g.RotateTransform(Angle);
            g.TranslateTransform(-Size.Width / 2f, -Size.Height / 2f);

            // 使用 GraphicsPath 进行绘制
            using GraphicsPath path = GetPath();
            DrawFill(drawingContext, path);
            DrawLine(drawingContext, path);
            
            // 绘制文字
            DrawText(drawingContext);

            g.Restore(state);

            // 绘制装饰（控制框和控制柄）
            // Excel-like: only show when selected.
            if (IsSelected)
            {
                DrawAdornments(drawingContext);
            }
        }
        catch
        {
            g.Restore(state);
            throw;
        }
    }

    /// <summary>
    /// 绘制填充
    /// </summary>
    protected virtual void DrawFill(DrawingContext drawingContext, GraphicsPath path)
    {
        Graphics g = drawingContext.Graphics;
        Fill fill = Fill;

        if (fill is SolidFill solidFill)
        {
            using Brush brush = new SolidBrush(Color.FromArgb((int)(solidFill.Opacity * 255), solidFill.Color));
            g.FillPath(brush, path);
        }
        else if (fill is GradientFill gradientFill)
        {
            RectangleF bounds = path.GetBounds();
            using Brush brush = new LinearGradientBrush(
                bounds,
                Color.FromArgb((int)(gradientFill.Opacity * 255), gradientFill.StartColor),
                Color.FromArgb((int)(gradientFill.Opacity * 255), gradientFill.EndColor),
                LinearGradientMode.Vertical);
            g.FillPath(brush, path);
        }
        else if (fill is PatternFill patternFill)
        {
            DrawPatternFill(drawingContext, path, patternFill);
        }
        else if (fill is TextureFill textureFill)
        {
            using Brush brush = new TextureBrush(textureFill.TextureImage);
            g.FillPath(brush, path);
        }
    }

    /// <summary>
    /// 绘制图案填充
    /// </summary>
    protected virtual void DrawPatternFill(DrawingContext drawingContext, GraphicsPath path, PatternFill patternFill)
    {
        Graphics g = drawingContext.Graphics;
        Pattern pattern = patternFill.Pattern;

        if (pattern is DotLinePattern dotLinePattern)
        {
            int spacing = (int)Math.Max(2, dotLinePattern.DotSpacing > 0
                ? Math.Round(dotLinePattern.DotSpacing)
                : (21 - ((int)dotLinePattern.Density / 5 * 2)));

            using Bitmap tile = new Bitmap(spacing, spacing);
            using (Graphics gTile = Graphics.FromImage(tile))
            {
                gTile.SmoothingMode = SmoothingMode.AntiAlias;

                Color back = Color.FromArgb((int)(patternFill.Opacity * 255), dotLinePattern.BackColor);
                if (back.A > 0)
                {
                    using Brush backBrush = new SolidBrush(back);
                    gTile.FillRectangle(backBrush, 0, 0, spacing, spacing);
                }

                Color fore = Color.FromArgb((int)(dotLinePattern.Opacity * 255), dotLinePattern.ForeColor);
                int dotDiameter = Math.Max(1, spacing / 4);
                int dotX = (spacing - dotDiameter) / 2;
                int dotY = (spacing - dotDiameter) / 2;
                using Brush dotBrush = new SolidBrush(fore);
                gTile.FillEllipse(dotBrush, dotX, dotY, dotDiameter, dotDiameter);

                using TextureBrush texture = new TextureBrush(tile);
                texture.WrapMode = WrapMode.Tile;
                g.FillPath(texture, path);
            }
        }
        else if (pattern is HatchPattern hatchPattern)
        {
            RectangleF bounds = path.GetBounds();
            using Brush brush = new HatchBrush(
                hatchPattern.HatchStyle,
                Color.FromArgb((int)(hatchPattern.Opacity * 255), hatchPattern.Color),
                Color.FromArgb(0, hatchPattern.Color));
            g.FillPath(brush, path);
        }
    }

    /// <summary>
    /// 绘制边框
    /// </summary>
    protected virtual void DrawLine(DrawingContext drawingContext, GraphicsPath path)
    {
        Graphics g = drawingContext.Graphics;
        Line line = Line;

        if (line is GradientLine gradientLine)
        {
            RectangleF bounds = path.GetBounds();
            using Brush brush = new LinearGradientBrush(
                bounds,
                Color.FromArgb((int)(gradientLine.Opacity * 255), gradientLine.StartColor),
                Color.FromArgb((int)(gradientLine.Opacity * 255), gradientLine.EndColor),
                LinearGradientMode.Vertical);
            using Pen pen = new Pen(brush, gradientLine.Width);
            pen.DashStyle = gradientLine.DashStyle;
            g.DrawPath(pen, path);
        }
        else
        {
            using Pen pen = new Pen(
                Color.FromArgb((int)(line.Opacity * 255), line.Color),
                line.Width);
            pen.DashStyle = line.DashStyle;
            g.DrawPath(pen, path);
        }
    }

    /// <summary>
    /// 绘制文字
    /// </summary>
    protected virtual void DrawText(DrawingContext drawingContext)
    {
        if (string.IsNullOrEmpty(Text) || Font == null) return;

        Graphics g = drawingContext.Graphics;
        RectangleF textRect = new RectangleF(0, 0, Size.Width, Size.Height);
        
        using StringFormat format = new StringFormat();
        format.Alignment = TextHorizontalAlignment;
        format.LineAlignment = TextVerticalAlignment;
        format.Trimming = StringTrimming.EllipsisCharacter;
        format.FormatFlags = StringFormatFlags.NoWrap;
        
        using Brush textBrush = new SolidBrush(TextColor);
        g.DrawString(Text, Font, textBrush, textRect, format);
    }

    public enum HandleType
    {
        None,
        Move,
        Rotate,
        ResizeN,
        ResizeS,
        ResizeE,
        ResizeW,
        ResizeNE,
        ResizeNW,
        ResizeSE,
        ResizeSW
    }

    protected PointF[] GetTransformedCorners()
    {
        PointF tl = new PointF(Location.X, Location.Y);
        PointF tr = new PointF(Location.X + Size.Width, Location.Y);
        PointF br = new PointF(Location.X + Size.Width, Location.Y + Size.Height);
        PointF bl = new PointF(Location.X, Location.Y + Size.Height);
        if (Math.Abs(Angle) < float.Epsilon)
        {
            return new[] { tl, tr, br, bl };
        }
        // 使用形状的中心点作为旋转原点
        PointF center = new PointF(Location.X + Size.Width / 2f, Location.Y + Size.Height / 2f);
        return new[] { tl, tr, br, bl }.Select(p => RotatePoint(p, center, Angle)).ToArray();
    }

    protected static PointF RotatePoint(PointF point, PointF origin, float angleDegrees)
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

    protected virtual void DrawAdornments(DrawingContext drawingContext)
    {
        Graphics g = drawingContext.Graphics;
        PointF[] corners = GetTransformedCorners();
        
        // 绘制跟随形状旋转的虚线控制框
        using (Pen dashed = new Pen(Color.FromArgb(160, Color.DodgerBlue), 1))
        {
            dashed.DashStyle = DashStyle.Dash;
            g.DrawPolygon(dashed, corners);
        }
        
        // 控制点位置（跟随形状旋转）
        PointF top = Mid(corners[0], corners[1]);
        PointF right = Mid(corners[1], corners[2]);
        PointF bottom = Mid(corners[2], corners[3]);
        PointF left = Mid(corners[3], corners[0]);
        
        // 旋转句柄位置：在顶部中点的上方（跟随形状旋转）
        PointF rotateHandle = RotatePoint(
            new PointF(top.X, top.Y - RotateHandleOffset),
            top,
            0); // 旋转句柄本身不旋转，始终在顶部中点的正上方
        
        // 计算旋转句柄的实际位置（相对于顶部中点，向上偏移）
        float dx = 0;
        float dy = -RotateHandleOffset;
        // 将偏移量旋转到世界坐标系
        double rad = Angle * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        float rotatedDx = (float)(dx * cos - dy * sin);
        float rotatedDy = (float)(dx * sin + dy * cos);
        PointF rotateHandlePos = new PointF(top.X + rotatedDx, top.Y + rotatedDy);
        
        // 绘制旋转句柄连接线
        using (Pen linkPen = new Pen(Color.FromArgb(160, Color.DodgerBlue), 1))
        {
            g.DrawLine(linkPen, top, rotateHandlePos);
        }

        // 绘制四个角的控制点
        DrawHandleSquare(g, corners[0]); // 左上
        DrawHandleSquare(g, corners[1]); // 右上
        DrawHandleSquare(g, corners[2]); // 右下
        DrawHandleSquare(g, corners[3]); // 左下
        
        // 绘制边缘中点的控制点
        DrawHandleSquare(g, top); // 上
        DrawHandleSquare(g, right); // 右
        DrawHandleSquare(g, bottom); // 下
        DrawHandleSquare(g, left); // 左
        
        // 绘制旋转句柄
        DrawHandleCircle(g, rotateHandlePos);
    }

    /// <summary>
    /// 获取旋转后形状的边界框
    /// </summary>
    protected RectangleF GetBoundingBox(PointF[] corners)
    {
        if (corners.Length == 0) return RectangleF.Empty;
        
        float minX = corners[0].X;
        float minY = corners[0].Y;
        float maxX = corners[0].X;
        float maxY = corners[0].Y;
        
        for (int i = 1; i < corners.Length; i++)
        {
            minX = Math.Min(minX, corners[i].X);
            minY = Math.Min(minY, corners[i].Y);
            maxX = Math.Max(maxX, corners[i].X);
            maxY = Math.Max(maxY, corners[i].Y);
        }
        
        return new RectangleF(minX, minY, maxX - minX, maxY - minY);
    }

    protected static PointF Mid(PointF a, PointF b)
    {
        return new PointF((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);
    }

    protected virtual void DrawHandleSquare(Graphics g, PointF center)
    {
        const int size = HandleSquareSize;
        float x = center.X - size / 2f;
        float y = center.Y - size / 2f;
        RectangleF r = new RectangleF(x, y, size, size);
        using (Brush b = new SolidBrush(Color.White)) g.FillRectangle(b, r);
        using (Pen p = new Pen(Color.DodgerBlue, 1)) g.DrawRectangle(p, Rectangle.Round(r));
    }

    protected virtual void DrawHandleCircle(Graphics g, PointF center)
    {
        const int size = RotateHandleSize;
        float x = center.X - size / 2f;
        float y = center.Y - size / 2f;
        RectangleF r = new RectangleF(x, y, size, size);
        using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, r);
        using (Pen p = new Pen(Color.DodgerBlue, 1)) g.DrawEllipse(p, r);
    }

    public virtual HandleType HitTestHandles(Point point)
    {
        // Excel-like: only when selected show/accept handles.
        if (!IsSelected)
        {
            return HandleType.None;
        }

        PointF[] corners = GetTransformedCorners();
        
        // 控制点位置（跟随形状旋转）
        PointF top = Mid(corners[0], corners[1]);
        PointF right = Mid(corners[1], corners[2]);
        PointF bottom = Mid(corners[2], corners[3]);
        PointF left = Mid(corners[3], corners[0]);
        
        // 计算旋转句柄位置（在顶部中点的上方）
        float dx = 0;
        float dy = -RotateHandleOffset;
        double rad = Angle * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        float rotatedDx = (float)(dx * cos - dy * sin);
        float rotatedDy = (float)(dx * sin + dy * cos);
        PointF rotateHandle = new PointF(top.X + rotatedDx, top.Y + rotatedDy);

        // 检查四个角的控制点
        if (PointInSquare(point, corners[0])) return HandleType.ResizeNW;
        if (PointInSquare(point, corners[1])) return HandleType.ResizeNE;
        if (PointInSquare(point, corners[2])) return HandleType.ResizeSE;
        if (PointInSquare(point, corners[3])) return HandleType.ResizeSW;
        
        // 检查边缘中点的控制点
        if (PointInSquare(point, top)) return HandleType.ResizeN;
        if (PointInSquare(point, right)) return HandleType.ResizeE;
        if (PointInSquare(point, bottom)) return HandleType.ResizeS;
        if (PointInSquare(point, left)) return HandleType.ResizeW;
        
        // 检查旋转句柄
        if (PointInCircle(point, rotateHandle)) return HandleType.Rotate;
        
        return HandleType.None;
    }

    protected static bool PointInSquare(Point p, PointF center)
    {
        const int size = HandleSquareSize;
        RectangleF r = new RectangleF(center.X - size / 2f, center.Y - size / 2f, size, size);
        return r.Contains(p);
    }

    protected static bool PointInCircle(Point p, PointF center)
    {
        const int radius = HitTestCircleRadius;
        float dx = p.X - center.X;
        float dy = p.Y - center.Y;
        return dx * dx + dy * dy <= radius * radius;
    }

    protected static bool PointInPolygon(Point p, PointF[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            bool intersect = ((poly[i].Y > p.Y) != (poly[j].Y > p.Y)) &&
                             (p.X < (poly[j].X - poly[i].X) * (p.Y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    // 形状命中测试（含控制柄）。命中返回 true；可输出命中柄类型。
    public virtual bool HitTest(Point point)
    {
        return HitTest(point, out _);
    }

    public virtual bool HitTest(Point point, out HandleType handleType)
    {
        handleType = HitTestHandles(point);
        if (handleType != HandleType.None) return true;
        
        // 如果不在控制柄上，检查是否在形状内部（用于移动）
        if (IsPointInShape(point))
        {
            handleType = HandleType.Move;
            return true;
        }
        
        return false;
    }

    // 仅几何命中测试（不含控制柄）。使用 GraphicsPath 进行精确测试。
    protected virtual bool IsPointInShape(Point point)
    {
        try
        {
            using GraphicsPath path = GetPath();
            // 将点变换到局部坐标（考虑旋转，围绕中心点）
            PointF worldPoint = new PointF(point.X, point.Y);
            float centerX = Location.X + Size.Width / 2f;
            float centerY = Location.Y + Size.Height / 2f;
            PointF localPoint = UnrotatePoint(worldPoint, new PointF(centerX, centerY), Angle);
            localPoint.X -= Size.Width / 2f;
            localPoint.Y -= Size.Height / 2f;
            
            // 检查点是否在路径内或路径上（考虑线宽）
            float tolerance = Math.Max(Line.Width / 2f, 2f);
            using Pen testPen = new Pen(Color.Black, tolerance);
            return path.IsVisible(localPoint) || path.IsOutlineVisible(localPoint, testPen);
        }
        catch
        {
            // 如果路径测试失败，回退到多边形测试
            PointF[] corners = GetTransformedCorners();
            return PointInPolygon(point, corners);
        }
    }

    public virtual void ApplyManipulation(HandleType handle, Point start, Point current)
    {
        if (handle == HandleType.Move)
        {
            int dx = current.X - start.X;
            int dy = current.Y - start.Y;
            Location = new Point(Location.X + dx, Location.Y + dy);
            return;
        }

        // 计算形状的中心点
        float centerX = Location.X + Size.Width / 2f;
        float centerY = Location.Y + Size.Height / 2f;
        
        if (handle == HandleType.Rotate)
        {
            // 围绕形状的中心旋转
            // 计算从中心点到起始点和当前点的角度差
            double a1 = Math.Atan2(start.Y - centerY, start.X - centerX);
            double a2 = Math.Atan2(current.Y - centerY, current.X - centerX);
            float deltaDeg = (float)((a2 - a1) * 180.0 / Math.PI);
            // 规范化角度到 -180 到 180 度
            while (deltaDeg > 180) deltaDeg -= 360;
            while (deltaDeg < -180) deltaDeg += 360;
            Angle += deltaDeg;
            // 规范化总角度到 0 到 360 度
            while (Angle >= 360) Angle -= 360;
            while (Angle < 0) Angle += 360;
            return;
        }

        // 调整大小操作需要围绕中心点进行坐标变换
        // 保存调整前的中心点，调整大小后保持中心点不变
        PointF oldCenter = new PointF(centerX, centerY);
        
        PointF startLocal = UnrotatePoint(start, oldCenter, Angle);
        PointF currentLocal = UnrotatePoint(current, oldCenter, Angle);
        // 转换到以左上角为原点的局部坐标
        startLocal.X -= Location.X;
        startLocal.Y -= Location.Y;
        currentLocal.X -= Location.X;
        currentLocal.Y -= Location.Y;
        float dxLocal = currentLocal.X - startLocal.X;
        float dyLocal = currentLocal.Y - startLocal.Y;

        int newX = Location.X;
        int newY = Location.Y;
        int newW = Size.Width;
        int newH = Size.Height;

        switch (handle)
        {
            case HandleType.ResizeE:
                newW = Math.Max(1, (int)(Size.Width + dxLocal));
                break;
            case HandleType.ResizeS:
                newH = Math.Max(1, (int)(Size.Height + dyLocal));
                break;
            case HandleType.ResizeW:
                newX = (int)(Location.X + dxLocal);
                newW = Math.Max(1, (int)(Size.Width - dxLocal));
                break;
            case HandleType.ResizeN:
                newY = (int)(Location.Y + dyLocal);
                newH = Math.Max(1, (int)(Size.Height - dyLocal));
                break;
            case HandleType.ResizeNE:
                newW = Math.Max(1, (int)(Size.Width + dxLocal));
                newY = (int)(Location.Y + dyLocal);
                newH = Math.Max(1, (int)(Size.Height - dyLocal));
                break;
            case HandleType.ResizeNW:
                newX = (int)(Location.X + dxLocal);
                newW = Math.Max(1, (int)(Size.Width - dxLocal));
                newY = (int)(Location.Y + dyLocal);
                newH = Math.Max(1, (int)(Size.Height - dyLocal));
                break;
            case HandleType.ResizeSE:
                newW = Math.Max(1, (int)(Size.Width + dxLocal));
                newH = Math.Max(1, (int)(Size.Height + dyLocal));
                break;
            case HandleType.ResizeSW:
                newX = (int)(Location.X + dxLocal);
                newW = Math.Max(1, (int)(Size.Width - dxLocal));
                newH = Math.Max(1, (int)(Size.Height + dyLocal));
                break;
            default:
                return;
        }

        // 计算新的中心点
        float newCenterX = newX + newW / 2f;
        float newCenterY = newY + newH / 2f;
        
        // 调整Location，使中心点保持不变
        newX = (int)(oldCenter.X - newW / 2f);
        newY = (int)(oldCenter.Y - newH / 2f);

        Location = new Point(newX, newY);
        Size = new Size(newW, newH);
    }

    protected static PointF UnrotatePoint(PointF point, PointF origin, float angleDegrees)
    {
        return RotatePoint(point, origin, -angleDegrees);
    }

    protected static float DistancePointToSegment(PointF p, PointF a, PointF b)
    {
        float vx = b.X - a.X;
        float vy = b.Y - a.Y;
        float wx = p.X - a.X;
        float wy = p.Y - a.Y;
        float c1 = vx * wx + vy * wy;
        if (c1 <= 0) return Distance(p, a);
        float c2 = vx * vx + vy * vy;
        if (c2 <= c1) return Distance(p, b);
        float t = c1 / c2;
        PointF proj = new PointF(a.X + t * vx, a.Y + t * vy);
        return Distance(p, proj);
    }

    protected static float Distance(PointF p1, PointF p2)
    {
        float dx = p1.X - p2.X;
        float dy = p1.Y - p2.Y;
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }
}
