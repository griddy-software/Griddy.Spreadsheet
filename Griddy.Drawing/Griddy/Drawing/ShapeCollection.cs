using Griddy.Drawing.Shapes;
using System.Collections;
using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class ShapeCollection : List<Shape>
{
    /// <summary>
    /// 绘制所有形状
    /// </summary>
    public void Draw(DrawingContext drawingContext)
    {
        foreach (var shape in this)
        {
            shape.Draw(drawingContext);
        }
    }

    /// <summary>
    /// 在指定位置查找形状（从后往前，后绘制的优先）
    /// </summary>
    public Shape? FindShapeAt(Point location)
    {
        for (int i = Count - 1; i >= 0; i--)
        {
            var shape = this[i];
            if (!shape.Visible) continue;

            if (shape.HitTest(location))
            {
                return shape;
            }
        }
        return null;
    }

    /// <summary>
    /// 将形状移到最前面
    /// </summary>
    public void BringToFront(Shape shape)
    {
        if (Contains(shape))
        {
            Remove(shape);
            Add(shape);
        }
    }

    /// <summary>
    /// 将形状移到最后面
    /// </summary>
    public void SendToBack(Shape shape)
    {
        if (Contains(shape))
        {
            Remove(shape);
            Insert(0, shape);
        }
    }

    /// <summary>
    /// 将形状上移一层
    /// </summary>
    public void BringForward(Shape shape)
    {
        int index = IndexOf(shape);
        if (index >= 0 && index < Count - 1)
        {
            RemoveAt(index);
            Insert(index + 1, shape);
        }
    }

    /// <summary>
    /// 将形状下移一层
    /// </summary>
    public void SendBackward(Shape shape)
    {
        int index = IndexOf(shape);
        if (index > 0)
        {
            RemoveAt(index);
            Insert(index - 1, shape);
        }
    }
}