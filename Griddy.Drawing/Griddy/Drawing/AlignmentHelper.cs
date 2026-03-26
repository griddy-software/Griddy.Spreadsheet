using Griddy.Drawing.Shapes;

namespace Griddy.Drawing;

/// <summary>
/// 对齐辅助类
/// </summary>
public static class AlignmentHelper
{
    /// <summary>
    /// 对齐方式
    /// </summary>
    public enum Alignment
    {
        Left,       // 左对齐
        Center,     // 水平居中
        Right,      // 右对齐
        Top,        // 顶端对齐
        Middle,     // 垂直居中
        Bottom,     // 底部对齐
        DistributeHorizontally,  // 水平分布
        DistributeVertically,    // 垂直分布
        AlignToGrid // 对齐到网格
    }

    /// <summary>
    /// 对齐选中的形状
    /// </summary>
    public static void AlignShapes(ShapeCollection shapes, IEnumerable<Shape> selectedShapes, Alignment alignment, int gridSize = 10)
    {
        var selectedList = selectedShapes.Where(s => shapes.Contains(s)).ToList();
        if (selectedList.Count < 2) return;

        switch (alignment)
        {
            case Alignment.Left:
                AlignLeft(selectedList);
                break;
            case Alignment.Center:
                AlignCenter(selectedList);
                break;
            case Alignment.Right:
                AlignRight(selectedList);
                break;
            case Alignment.Top:
                AlignTop(selectedList);
                break;
            case Alignment.Middle:
                AlignMiddle(selectedList);
                break;
            case Alignment.Bottom:
                AlignBottom(selectedList);
                break;
            case Alignment.DistributeHorizontally:
                DistributeHorizontally(selectedList);
                break;
            case Alignment.DistributeVertically:
                DistributeVertically(selectedList);
                break;
            case Alignment.AlignToGrid:
                AlignToGrid(selectedList, gridSize);
                break;
        }
    }

    private static void AlignLeft(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float minX = shapes.Min(s => s.Location.X);
        foreach (var shape in shapes)
        {
            shape.Location = new Point((int)minX, shape.Location.Y);
        }
    }

    private static void AlignCenter(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float centerX = shapes.Average(s => s.Location.X + s.Size.Width / 2f);
        foreach (var shape in shapes)
        {
            shape.Location = new Point((int)(centerX - shape.Size.Width / 2f), shape.Location.Y);
        }
    }

    private static void AlignRight(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float maxX = shapes.Max(s => s.Location.X + s.Size.Width);
        foreach (var shape in shapes)
        {
            shape.Location = new Point((int)(maxX - shape.Size.Width), shape.Location.Y);
        }
    }

    private static void AlignTop(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float minY = shapes.Min(s => s.Location.Y);
        foreach (var shape in shapes)
        {
            shape.Location = new Point(shape.Location.X, (int)minY);
        }
    }

    private static void AlignMiddle(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float centerY = shapes.Average(s => s.Location.Y + s.Size.Height / 2f);
        foreach (var shape in shapes)
        {
            shape.Location = new Point(shape.Location.X, (int)(centerY - shape.Size.Height / 2f));
        }
    }

    private static void AlignBottom(List<Shape> shapes)
    {
        if (shapes.Count == 0) return;
        float maxY = shapes.Max(s => s.Location.Y + s.Size.Height);
        foreach (var shape in shapes)
        {
            shape.Location = new Point(shape.Location.X, (int)(maxY - shape.Size.Height));
        }
    }

    private static void DistributeHorizontally(List<Shape> shapes)
    {
        if (shapes.Count < 3) return;
        
        var sorted = shapes.OrderBy(s => s.Location.X + s.Size.Width / 2f).ToList();
        float startX = sorted[0].Location.X + sorted[0].Size.Width / 2f;
        float endX = sorted[sorted.Count - 1].Location.X + sorted[sorted.Count - 1].Size.Width / 2f;
        float spacing = (endX - startX) / (sorted.Count - 1);

        for (int i = 1; i < sorted.Count - 1; i++)
        {
            var shape = sorted[i];
            float targetX = startX + spacing * i;
            shape.Location = new Point((int)(targetX - shape.Size.Width / 2f), shape.Location.Y);
        }
    }

    private static void DistributeVertically(List<Shape> shapes)
    {
        if (shapes.Count < 3) return;
        
        var sorted = shapes.OrderBy(s => s.Location.Y + s.Size.Height / 2f).ToList();
        float startY = sorted[0].Location.Y + sorted[0].Size.Height / 2f;
        float endY = sorted[sorted.Count - 1].Location.Y + sorted[sorted.Count - 1].Size.Height / 2f;
        float spacing = (endY - startY) / (sorted.Count - 1);

        for (int i = 1; i < sorted.Count - 1; i++)
        {
            var shape = sorted[i];
            float targetY = startY + spacing * i;
            shape.Location = new Point(shape.Location.X, (int)(targetY - shape.Size.Height / 2f));
        }
    }

    private static void AlignToGrid(List<Shape> shapes, int gridSize)
    {
        foreach (var shape in shapes)
        {
            int gridX = (int)(Math.Round((float)shape.Location.X / gridSize) * gridSize);
            int gridY = (int)(Math.Round((float)shape.Location.Y / gridSize) * gridSize);
            shape.Location = new Point(gridX, gridY);
        }
    }
}

