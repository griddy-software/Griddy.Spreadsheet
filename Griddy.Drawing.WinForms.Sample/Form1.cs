namespace Griddy.Drawing.WinForms.Sample;

public partial class Form1 : Form
{
    private ShapeCollection shapes = new ShapeCollection();
    private ShapeInteractionController controller ;
    public Form1()
    {
        InitializeComponent();
        this.DoubleBuffered = true;
        controller = new ShapeInteractionController(shapes);
        controller.InvalidateRequested += (s, e) => this.Invalidate();

    }

    private void Form1_Load(object sender, EventArgs e)
    {
        {
            var shape = new CloudShape();
            shape.Location = new Point(100, 100);
            shape.Size = new Size(200, 200);
            shape.Fill = new SolidFill(Color.Red);
            shapes.Add(shape);
        }
        {
            var shape = new DiamondShape();
            shape.Location = new Point(300, 100);
            shape.Size = new Size(200, 200);
            shape.Fill = new SolidFill(Color.Blue);
            shape.IsSelected = true;
            shapes.Add(shape);
        }
        {
            var shape = new StarShape();
            shape.Location = new Point(500, 100);
            shape.Size = new Size(200, 200);
            shape.Fill = new SolidFill(Color.Green);
            shapes.Add(shape);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        controller.Shapes.Draw(new DrawingContext(e.Graphics));
    }

    private void Form1_MouseDown(object sender, MouseEventArgs e)
    {
        controller.HandleMouseDown(e.Location, e.Button);
    }

    private void Form1_MouseMove(object sender, MouseEventArgs e)
    {
        controller.HandleMouseMove(e.Location, this);
    }

    private void Form1_MouseUp(object sender, MouseEventArgs e)
    {
        controller.HandleMouseUp(e.Location, e.Button);
    }
}