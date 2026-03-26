using System.Drawing.Drawing2D;

namespace Griddy.Drawing;

public abstract class Fill
{

}
//无填充
public class NoFill : Fill
{
    public static NoFill Instance { get; } = new NoFill();
    private NoFill() { }
}
//纯色填充
public class SolidFill : Fill
{
    public Color Color { get; set; }

    //
    public float Opacity { get; set; } = 1.0f;
    public SolidFill(Color color)
    {
        Color = color;
    }
}

//渐变填充
public class GradientFill : Fill
{
    public Color StartColor { get; set; }
    public Color EndColor { get; set; }
    public float Opacity { get; set; } = 1.0f;
    public GradientFill(Color startColor, Color endColor)
    {
        StartColor = startColor;
        EndColor = endColor;
    }
}

//图案填充
public class PatternFill : Fill
{
    public Pattern Pattern { get; set; } = null!;
    public float Opacity { get; set; } = 1.0f;
    public PatternFill(Pattern pattern)
    {
        Pattern = pattern;
    }
}

public abstract class Pattern { }

//点线图案
public enum DotLineDensity
{
    Percent5 = 5,
    Percent10 = 10,
    Percent20 = 20,
    Percent30 = 30,
    Percent40 = 40,
    Percent50 = 50,
    Percent60 = 60,
    Percent70 = 70,
    Percent80 = 80,
    Percent90 = 90
}
public class DotLinePattern : Pattern
{
    public Color ForeColor { get; set; } = Color.Black;
    public Color BackColor { get; set; } = Color.Transparent;
    public float DotSpacing { get; set; }
    public float Opacity { get; set; } = 1.0f;
    public DotLineDensity Density { get; set; } = DotLineDensity.Percent50;
    // 根据密度计算点间距
    private static float CalculateSpacing(DotLineDensity density)
    {
        // 假设最大间距为20，最小为1，密度越高间距越小
        return 21 - ((int)density / 5 * 2); // 5%:20, 10%:18, ..., 90%:2
    }
}

public class HatchPattern : Pattern
{
    public Color Color { get; set; }
    public HatchStyle HatchStyle { get; set; }
    public float Opacity { get; set; } = 1.0f;
    public HatchPattern(Color color, HatchStyle hatchStyle)
    {
        Color = color;
        HatchStyle = hatchStyle;
    }


    public void Draw(Graphics graphics, Rectangle rectangle)
    {
        using Brush brush = new HatchBrush(HatchStyle, Color, Color);
        graphics.FillRectangle(brush, rectangle);
    }

}
//纹理填充
public class TextureFill : Fill
{
    public Image TextureImage { get; set; }
    public float Opacity { get; set; } = 1.0f;
    public TextureFill(Image textureImage)
    {
        TextureImage = textureImage;
    }
}
