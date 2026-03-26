using System.Drawing.Drawing2D;
using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.Spreadsheet;

public abstract class CellView : ICellView
{
    public IRange Range { get; set; }
    public virtual Size PreferredSize
    {
        get
        {
            Graphics graphics = Graphics.FromHwnd(IntPtr.Zero);
            return GetPreferredSize(graphics);
        }
    }
    public CellView(IRange range)
    {
        Range = range;
    }

    protected abstract Size GetPreferredSize(Graphics graphics);

    public void Paint(Graphics graphics, Rectangle rectangle)
    {
        GraphicsState graphicsState = graphics.Save();
        Region region = graphics.Clip;
        graphics.SetClip(rectangle);
        PaintInner(graphics,  rectangle);
        graphics.Clip = region;
        graphics.Restore(graphicsState);
    }

    public abstract void PaintInner(Graphics graphics,  Rectangle rectangle);
}