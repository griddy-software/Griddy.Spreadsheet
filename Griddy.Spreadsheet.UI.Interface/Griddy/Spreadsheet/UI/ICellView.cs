using System.Drawing;
using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.UI.Interface;

public interface ICellView
{
    IRange Range { get; set; }
    Size PreferredSize { get; }
    void Paint(Graphics g, Rectangle rectangle);
}