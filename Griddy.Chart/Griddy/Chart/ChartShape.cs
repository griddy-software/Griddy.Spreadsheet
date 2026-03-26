using System.Drawing.Drawing2D;
using Griddy.Drawing;
using Griddy.Drawing.Shapes;

namespace Griddy.Chart;

/// <summary>
/// A floating chart that behaves like a Shape on a worksheet.
/// </summary>
public sealed class ChartShape : Shape
{
    public Chart Chart { get; }

    public ChartRenderOptions RenderOptions { get; } = new();

    public ChartShape(Chart chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        Chart = chart;
        Size = new Size(520, 300);
    }

    protected override GraphicsPath GetPath()
    {
        var path = new GraphicsPath();
        path.AddRectangle(new RectangleF(0, 0, Math.Max(1, Size.Width), Math.Max(1, Size.Height)));
        return path;
    }

    public override void Draw(DrawingContext drawingContext)
    {
        if (!Visible) return;

        Graphics g = drawingContext.Graphics;
        GraphicsState state = g.Save();
        Region? oldClip = null;

        try
        {
            float centerX = Location.X + Size.Width / 2f;
            float centerY = Location.Y + Size.Height / 2f;
            g.TranslateTransform(centerX, centerY);
            g.RotateTransform(Angle);
            g.TranslateTransform(-Size.Width / 2f, -Size.Height / 2f);

            // Ensure chart text (e.g., legend) won't be cut by an outer clip.
            // Clip to the shape bounds in local coordinates.
            oldClip = g.Clip?.Clone();
            g.ResetClip();
            g.SetClip(new RectangleF(0, 0, Size.Width, Size.Height), CombineMode.Replace);

            ChartRenderer.Render(g, new RectangleF(0, 0, Size.Width, Size.Height), Chart, RenderOptions);

            g.Restore(state);
            if (oldClip is not null)
                g.Clip = oldClip;

            if (IsSelected || IsHovered)
            {
                DrawAdornments(drawingContext);
            }
        }
        catch
        {
            g.Restore(state);
            if (oldClip is not null)
                g.Clip = oldClip;
            throw;
        }
        finally
        {
            oldClip?.Dispose();
        }
    }
}

