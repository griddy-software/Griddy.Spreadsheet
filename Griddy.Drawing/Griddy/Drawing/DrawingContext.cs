namespace Griddy.Drawing;

public class DrawingContext
{
    public Graphics Graphics { get; } = null!;
    public DrawingContext(Graphics graphics)
    {
        Graphics = graphics;
    }
}