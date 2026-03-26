namespace Griddy.Forms;

public class RunFormat
{
    public Color? TextColor { get; set; }
    public Color? BackgroundColor { get; set; }
    public FontStyle FontStyle { get; set; }
    
    public RunFormat()
    {
        FontStyle = FontStyle.Regular;
    }
    
    public RunFormat(SimpleRichString.Run run)
    {
        TextColor = run.TextColor;
        BackgroundColor = run.BackgroundColor;
        FontStyle = run.FontStyle;
    }
    
    public void ApplyTo(SimpleRichString.Run run)
    {
        run.TextColor = TextColor;
        run.BackgroundColor = BackgroundColor;
        run.FontStyle = FontStyle;
    }
}

