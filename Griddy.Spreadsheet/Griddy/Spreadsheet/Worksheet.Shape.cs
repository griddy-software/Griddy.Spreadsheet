using Griddy.Drawing;

namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    public ShapeCollection Shapes { get; private set; } = null!;

    private void InitShapes()
    {
        Shapes = new ShapeCollection();
    }
}