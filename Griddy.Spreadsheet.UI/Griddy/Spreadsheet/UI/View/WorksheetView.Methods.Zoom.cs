namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    void ZoomIn()
    {
        float step = 0.1f;
        float newZoom = Math.Clamp(WorksheetImpl.Zoom + step, 0.1f, 4f);
        if (Math.Abs(newZoom - WorksheetImpl.Zoom) > 1e-6f)
        {
            WorksheetImpl.Zoom = newZoom;
            this.RefreshView();
        }
    }

    void ZoomOut()
    {
        float step = 0.1f;
        float newZoom = Math.Clamp(WorksheetImpl.Zoom - step, 0.1f, 4f);
        if (Math.Abs(newZoom - WorksheetImpl.Zoom) > 1e-6f)
        {
            WorksheetImpl.Zoom = newZoom;
            this.RefreshView();
        }
    }
}