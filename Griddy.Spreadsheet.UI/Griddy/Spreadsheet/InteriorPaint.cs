namespace Griddy.Spreadsheet;

public class InteriorPaint
{
    /// <summary>是否存在会实际绘制的不透明填充（与 <see cref="PaintInterior"/> 的跳过条件一致）。</summary>
    /// <remarks>
    /// 仅设置图案、未设置 <see cref="IInterior.Color"/> 时仍应绘制（背景默认白色），与 Excel 一致；
    /// 仅 <see cref="XlPattern.xlPatternSolid"/> 且无明确颜色时视为无填充（透明）。
    /// </remarks>
    public static bool HasOpaqueFill(IInterior interior)
    {
        if (interior.Color is { IsEmpty: false } fg && fg.A != 0)
            return true;

        XlPattern? p = interior.Pattern;
        if (p is null or XlPattern.xlPatternNone)
            return false;
        // 纯色填充未指定颜色时保持透明，不绘制。
        if (p == XlPattern.xlPatternSolid)
            return false;

        return true;
    }

    public static void PaintInterior(Graphics g, Rectangle rectangle, IInterior interior)
    {
        if (!HasOpaqueFill(interior))
            return;

        Color color = interior.Color is { IsEmpty: false } fg && fg.A != 0
            ? fg
            : Color.White;

        Color? patternColor = interior.PatternColor;
        patternColor ??= color;

        switch (interior.Pattern)
        {
            case XlPattern.xlPatternNone:
                // No pattern, just background
                g.FillRectangle(new SolidBrush(color), rectangle);
                break;
            case XlPattern.xlPatternSolid:
                // Solid fill with primary color
                g.FillRectangle(new SolidBrush(color), rectangle);
                break;
            case XlPattern.xlPatternChecker:
                // Checkerboard pattern
                DrawCheckerPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGrid:
                // Grid pattern (both horizontal and vertical lines)
                DrawGridPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternCrissCross:
                // Cross hatch pattern (diagonal lines both directions)
                DrawCrissCrossPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternHorizontal:
                // Horizontal lines
                DrawHorizontalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternVertical:
                // Vertical lines
                DrawVerticalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternDown:
                // Downward diagonal lines
                DrawDownwardDiagonalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternUp:
                // Upward diagonal lines
                DrawUpwardDiagonalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternLightHorizontal:
                // Light horizontal lines (less dense)
                DrawLightHorizontalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternLightVertical:
                // Light vertical lines (less dense)
                DrawLightVerticalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternLightDown:
                // Light downward diagonal lines (less dense)
                DrawLightDownwardDiagonalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternLightUp:
                // Light upward diagonal lines (less dense)
                DrawLightUpwardDiagonalPattern(g, rectangle, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGray25:
                // 25% gray pattern (equivalent to light gray fill)
                DrawGrayPattern(g, rectangle, 0.25f, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGray50:
                // 50% gray pattern (equivalent to medium gray fill)
                DrawGrayPattern(g, rectangle, 0.50f, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGray75:
                // 75% gray pattern (equivalent to dark gray fill)
                DrawGrayPattern(g, rectangle, 0.75f, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGray8:
                // 8% gray pattern (very light gray fill)
                DrawGrayPattern(g, rectangle, 0.08f, color, patternColor.Value);
                break;
            case XlPattern.xlPatternGray16:
                // 16% gray pattern (light gray fill)
                DrawGrayPattern(g, rectangle, 0.16f, color, patternColor.Value);
                break;
            case XlPattern.xlPatternAutomatic:
                // Automatic typically defaults to solid
                g.FillRectangle(new SolidBrush(color), rectangle);
                break;
            default:
                // Unknown pattern, default to solid
                g.FillRectangle(new SolidBrush(color), rectangle);
                break;
        }
    }

    private static void DrawCheckerPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw checkerboard pattern
        int squareSize = Math.Max(2, Math.Min(rect.Width, rect.Height) / 10); // Adjust size based on rectangle
        using var brush = new SolidBrush(patternColor);

        for (int x = rect.X; x < rect.Right; x += squareSize * 2)
        {
            for (int y = rect.Y; y < rect.Bottom; y += squareSize * 2)
            {
                // Draw squares at alternating positions
                var rect1 = new Rectangle(x, y, squareSize, squareSize);
                var rect2 = new Rectangle(x + squareSize, y + squareSize, squareSize, squareSize);

                if (rect1.IntersectsWith(rect))
                    g.FillRectangle(brush, Rectangle.Intersect(rect1, rect));
                if (rect2.IntersectsWith(rect))
                    g.FillRectangle(brush, Rectangle.Intersect(rect2, rect));
            }
        }
    }

    private static void DrawGridPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw grid lines
        int gridSize = Math.Max(4, Math.Min(rect.Width, rect.Height) / 10);
        using var pen = new Pen(patternColor, 1);

        // Draw vertical lines
        for (int x = rect.X; x <= rect.Right; x += gridSize)
        {
            g.DrawLine(pen, x, rect.Y, x, rect.Bottom);
        }

        // Draw horizontal lines
        for (int y = rect.Y; y <= rect.Bottom; y += gridSize)
        {
            g.DrawLine(pen, rect.X, y, rect.Right, y);
        }
    }

    private static void DrawCrissCrossPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw diagonal cross hatch
        int spacing = Math.Max(6, Math.Min(rect.Width, rect.Height) / 10);
        using var pen = new Pen(patternColor, 1);

        // Draw diagonals from top-left to bottom-right
        for (int offset = -rect.Height; offset < rect.Width; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Y);
            var pt2 = new Point(rect.X + offset + rect.Height, rect.Bottom);
            g.DrawLine(pen, pt1, pt2);
        }

        // Draw diagonals from top-right to bottom-left
        for (int offset = 0; offset < rect.Width + rect.Height; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Y);
            var pt2 = new Point(rect.X + offset - rect.Height, rect.Bottom);
            g.DrawLine(pen, pt1, pt2);
        }
    }

    private static void DrawHorizontalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw horizontal lines
        int spacing = Math.Max(3, Math.Min(rect.Width, rect.Height) / 15);
        using var pen = new Pen(patternColor, 1);

        for (int y = rect.Y; y <= rect.Bottom; y += spacing)
        {
            g.DrawLine(pen, rect.X, y, rect.Right, y);
        }
    }

    private static void DrawVerticalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw vertical lines
        int spacing = Math.Max(3, Math.Min(rect.Width, rect.Height) / 15);
        using var pen = new Pen(patternColor, 1);

        for (int x = rect.X; x <= rect.Right; x += spacing)
        {
            g.DrawLine(pen, x, rect.Y, x, rect.Bottom);
        }
    }

    private static void DrawDownwardDiagonalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw downward diagonal lines
        int spacing = Math.Max(6, Math.Min(rect.Width, rect.Height) / 10);
        using var pen = new Pen(patternColor, 1);

        for (int offset = -rect.Height; offset < rect.Width; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Y);
            var pt2 = new Point(rect.X + offset + rect.Height, rect.Bottom);
            g.DrawLine(pen, pt1, pt2);
        }
    }

    private static void DrawUpwardDiagonalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw upward diagonal lines
        int spacing = Math.Max(6, Math.Min(rect.Width, rect.Height) / 10);
        using var pen = new Pen(patternColor, 1);

        for (int offset = 0; offset < rect.Width + rect.Height; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Bottom);
            var pt2 = new Point(rect.X + offset - rect.Height, rect.Y);
            g.DrawLine(pen, pt1, pt2);
        }
    }

    private static void DrawLightHorizontalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw horizontal lines with wider spacing
        int spacing = Math.Max(8, Math.Min(rect.Width, rect.Height) / 8);
        using var pen = new Pen(patternColor, 1);

        for (int y = rect.Y; y <= rect.Bottom; y += spacing)
        {
            g.DrawLine(pen, rect.X, y, rect.Right, y);
        }
    }

    private static void DrawLightVerticalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw vertical lines with wider spacing
        int spacing = Math.Max(8, Math.Min(rect.Width, rect.Height) / 8);
        using var pen = new Pen(patternColor, 1);

        for (int x = rect.X; x <= rect.Right; x += spacing)
        {
            g.DrawLine(pen, x, rect.Y, x, rect.Bottom);
        }
    }

    private static void DrawLightDownwardDiagonalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw downward diagonal lines with wider spacing
        int spacing = Math.Max(10, Math.Min(rect.Width, rect.Height) / 6);
        using var pen = new Pen(patternColor, 1);

        for (int offset = -rect.Height; offset < rect.Width; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Y);
            var pt2 = new Point(rect.X + offset + rect.Height, rect.Bottom);
            g.DrawLine(pen, pt1, pt2);
        }
    }

    private static void DrawLightUpwardDiagonalPattern(Graphics g, Rectangle rect, Color bgColor, Color patternColor)
    {
        // Fill background first
        g.FillRectangle(new SolidBrush(bgColor), rect);

        // Draw upward diagonal lines with wider spacing
        int spacing = Math.Max(10, Math.Min(rect.Width, rect.Height) / 6);
        using var pen = new Pen(patternColor, 1);

        for (int offset = 0; offset < rect.Width + rect.Height; offset += spacing)
        {
            var pt1 = new Point(rect.X + offset, rect.Bottom);
            var pt2 = new Point(rect.X + offset - rect.Height, rect.Y);
            g.DrawLine(pen, pt1, pt2);
        }
    }

    private static void DrawGrayPattern(Graphics g, Rectangle rect, float grayIntensity, Color bgColor, Color patternColor)
    {
        // Calculate the actual gray color based on intensity
        int grayValue = (int)(255 * (1 - grayIntensity));
        var grayColor = Color.FromArgb(grayValue, grayValue, grayValue);

        // Blend with background if needed
        using var brush = new SolidBrush(grayColor);
        g.FillRectangle(brush, rect);
    }
}