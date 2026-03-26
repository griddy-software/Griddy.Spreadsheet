namespace Griddy.Spreadsheet;

public partial class Worksheet
{
    
    private const float MinZoom = 0.1f;

    private const float MaxZoom = 4.0f;
    private const float DefaultZoom = 1.0f;
    private float _zoom = DefaultZoom;

    public float Zoom
    {
        get => _zoom;
        set
        {
            if (value is < MinZoom or > MaxZoom)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, string.Format("Invalid scale factor, must be between {0} and {1}", MinZoom, MaxZoom));
            }

            if (!(Math.Abs(_zoom - value) > 1e-6f)) return;
            _zoom = value;
            ZoomChanged?.Invoke(this, new ZoomEventArgs(this,value));
        }
    }

    public event EventHandler<ZoomEventArgs>? ZoomChanged;
}