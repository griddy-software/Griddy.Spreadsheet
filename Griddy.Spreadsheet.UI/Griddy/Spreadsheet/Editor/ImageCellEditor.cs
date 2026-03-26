namespace Griddy.Spreadsheet;

internal class ImageCellEditor : AbstractCellEditor
{
    internal PictureBox PictureBox => (PictureBox)Control;
    public ImageCellEditor(Control hostControl) : base(hostControl, CreatePictureBox())
    {
    }

    public override void BeginEditing(Point location, Size size, object? value)
    {
        throw new NotImplementedException();
    }

    public override void CancelEditing()
    {
        throw new NotImplementedException();
    }

    public override void EndEditing()
    {
        throw new NotImplementedException();
    }

    public override object? GetValue()
    {
        throw new NotImplementedException();
    }

    private static PictureBox CreatePictureBox()
    {
        return new PictureBox
        {
            BorderStyle = BorderStyle.None,
        };
    }
}
