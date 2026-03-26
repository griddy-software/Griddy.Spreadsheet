using System.Drawing;
using System.Drawing.Imaging;

namespace Griddy.Chart;

public static class ChartImageExporter
{
    public static Bitmap ExportBitmap(Chart chart, int width, int height, ChartRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        options ??= new ChartRenderOptions();
        var bmp = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        ChartRenderer.Render(g, new RectangleF(0, 0, width, height), chart, options);
        return bmp;
    }

    public static void ExportPng(Chart chart, string filePath, int width, int height, ChartRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        using var bmp = ExportBitmap(chart, width, height, options);
        bmp.Save(filePath, ImageFormat.Png);
    }
}

