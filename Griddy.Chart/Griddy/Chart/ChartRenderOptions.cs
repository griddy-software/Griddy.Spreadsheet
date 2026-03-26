using System.Drawing;

namespace Griddy.Chart;

public sealed class ChartRenderOptions
{
    public float PaddingLeft { get; set; } = 48;
    public float PaddingTop { get; set; } = 16;
    public float PaddingRight { get; set; } = 16;
    public float PaddingBottom { get; set; } = 40;

    public float TitleHeight { get; set; } = 28;
    public bool ShowTitleWhenHasTitleFalse { get; set; } = false;

    public bool ShowLegend { get; set; } = true;
    public float LegendWidth { get; set; } = 140;

    public bool ShowAxes { get; set; } = true;
    public bool ShowGridLines { get; set; } = true;
    public int GridLineCount { get; set; } = 5;

    public Font TitleFont { get; set; } = new Font("Segoe UI", 11, FontStyle.Bold);
    public Font LabelFont { get; set; } = new Font("Segoe UI", 9, FontStyle.Regular);
    public Font LegendFont { get; set; } = new Font("Segoe UI", 9, FontStyle.Regular);

    public Color Background { get; set; } = Color.White;
    public Color PlotBackground { get; set; } = Color.White;
    public Color AxisColor { get; set; } = Color.FromArgb(80, 80, 80);
    public Color GridLineColor { get; set; } = Color.FromArgb(230, 230, 230);
    public Color TextColor { get; set; } = Color.FromArgb(30, 30, 30);

    public Color[] SeriesPalette { get; set; } =
    [
        Color.FromArgb(46, 137, 255),
        Color.FromArgb(255, 99, 132),
        Color.FromArgb(76, 175, 80),
        Color.FromArgb(255, 193, 7),
        Color.FromArgb(156, 39, 176),
        Color.FromArgb(0, 188, 212),
        Color.FromArgb(255, 87, 34),
        Color.FromArgb(96, 125, 139),
    ];
}

