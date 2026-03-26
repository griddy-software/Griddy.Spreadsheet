using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public class Line
{
    public static Line Empty = new Line();
    public Color Color { get; set; } = Color.Black;
    public DashStyle DashStyle { get; set; } = DashStyle.Solid;
    public float Width { get; set; } = 1.0f;
    public float Opacity { get; set; } = 1.0f;
}


//渐变线
public class GradientLine : Line
{
    public Color StartColor { get; set; }
    public Color EndColor { get; set; }

    public GradientLine(Color startColor, Color endColor)
    {
        StartColor = startColor;
        EndColor = endColor;
    }
}
