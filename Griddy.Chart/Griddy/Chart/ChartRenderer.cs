using System.Drawing;
using System.Drawing.Drawing2D;

namespace Griddy.Chart;

public static class ChartRenderer
{
    public static void Render(Graphics g, RectangleF bounds, Chart chart, ChartRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(chart);

        options ??= new ChartRenderOptions();

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(options.Background))
            g.FillRectangle(bg, bounds);

        var content = Inflate(bounds, options.PaddingLeft, options.PaddingTop, options.PaddingRight, options.PaddingBottom);
        if (content.Width <= 10 || content.Height <= 10)
            return;

        float y = content.Y;

        // Title
        if ((chart.HasTitle || options.ShowTitleWhenHasTitleFalse) && !string.IsNullOrWhiteSpace(chart.ChartTitle.Text))
        {
            var titleRect = new RectangleF(content.X, y, content.Width, options.TitleHeight);
            DrawTitle(g, titleRect, chart, options);
            y += options.TitleHeight + 6;
        }

        // Legend area (auto-size to avoid clipping series names)
        float legendWidth = 0;
        if (options.ShowLegend)
        {
            legendWidth = Math.Max(options.LegendWidth, MeasureLegendWidth(g, chart, options));
            legendWidth = Math.Min(legendWidth, content.Width * 0.45f); // don't starve plot area
        }
        var plotRect = new RectangleF(content.X, y, Math.Max(0, content.Width - legendWidth), Math.Max(0, content.Bottom - y));
        var legendRect = new RectangleF(plotRect.Right, y, legendWidth, plotRect.Height);

        // Plot background
        using (var pb = new SolidBrush(options.PlotBackground))
            g.FillRectangle(pb, plotRect);

        if (plotRect.Width <= 10 || plotRect.Height <= 10)
            return;

        if (options.ShowLegend)
            DrawLegend(g, legendRect, chart, options);

        var kind = Classify(chart.ChartType);
        switch (kind)
        {
            case ChartKind.Column:
                RenderColumn(g, plotRect, chart, options);
                break;
            case ChartKind.Line:
                RenderLine(g, plotRect, chart, options);
                break;
            case ChartKind.Pie:
                RenderPie(g, plotRect, chart, options);
                break;
            default:
                DrawNotSupported(g, plotRect, options, $"ChartType {chart.ChartType} not supported");
                break;
        }
    }

    private static void DrawTitle(Graphics g, RectangleF rect, Chart chart, ChartRenderOptions options)
    {
        using var b = new SolidBrush(options.TextColor);
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawString(chart.ChartTitle.Text, options.TitleFont, b, rect, sf);
    }

    private static void DrawLegend(Graphics g, RectangleF rect, Chart chart, ChartRenderOptions options)
    {
        if (rect.Width <= 10)
            return;

        float x = rect.X + 10;
        float y = rect.Y + 10;
        float swatch = 10;
        float gap = 6;

        using var textBrush = new SolidBrush(options.TextColor);
        using var borderPen = new Pen(Color.FromArgb(220, 220, 220));
        g.DrawRectangle(borderPen, rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);

        int i = 0;
        foreach (var s in chart.SeriesCollection)
        {
            if (y > rect.Bottom - 18)
                break;

            var color = options.SeriesPalette[i % options.SeriesPalette.Length];
            using var sb = new SolidBrush(color);
            g.FillRectangle(sb, x, y + 3, swatch, swatch);

            g.DrawString(string.IsNullOrWhiteSpace(s.Name) ? $"Series{i + 1}" : s.Name, options.LegendFont, textBrush,
                new RectangleF(x + swatch + gap, y, rect.Width - (swatch + gap + 20), 16),
                new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });

            y += 18;
            i++;
        }
    }

    private static float MeasureLegendWidth(Graphics g, Chart chart, ChartRenderOptions options)
    {
        // swatch + gap + paddings + max series name width
        float swatch = 10;
        float gap = 6;
        float leftPad = 10;
        float rightPad = 16;
        float maxText = 0;

        int i = 0;
        foreach (var s in chart.SeriesCollection)
        {
            string name = string.IsNullOrWhiteSpace(s.Name) ? $"Series{i + 1}" : s.Name;
            var size = g.MeasureString(name, options.LegendFont);
            if (size.Width > maxText) maxText = size.Width;
            i++;
        }

        if (maxText <= 0) return options.LegendWidth;
        return leftPad + swatch + gap + maxText + rightPad;
    }

    private static void RenderColumn(Graphics g, RectangleF plotRect, Chart chart, ChartRenderOptions options)
    {
        if (chart.SeriesCollection.Count == 0)
        {
            DrawNotSupported(g, plotRect, options, "No series");
            return;
        }

        // Leave room for x-axis labels
        var axisRect = Inflate(plotRect, 8, 8, 8, 26);
        if (axisRect.Width <= 10 || axisRect.Height <= 10)
            return;

        var (categories, seriesValues, maxY) = BuildCategorySeriesData(chart);
        if (categories.Count == 0 || seriesValues.Count == 0 || maxY <= 0)
        {
            DrawNotSupported(g, plotRect, options, "No numeric data");
            return;
        }

        if (options.ShowGridLines)
            DrawYGrid(g, axisRect, options, maxY);
        if (options.ShowAxes)
            DrawAxes(g, axisRect, options);

        int seriesCount = seriesValues.Count;
        int catCount = categories.Count;

        float catSlot = axisRect.Width / Math.Max(1, catCount);
        float groupPadding = catSlot * 0.15f;
        float groupWidth = Math.Max(1, catSlot - groupPadding);
        float barGap = Math.Min(6, groupWidth * 0.12f);
        float barWidth = (groupWidth - barGap * (seriesCount - 1)) / seriesCount;
        barWidth = Math.Max(2, barWidth);

        for (int ci = 0; ci < catCount; ci++)
        {
            float gx = axisRect.X + ci * catSlot + groupPadding / 2;

            for (int si = 0; si < seriesCount; si++)
            {
                double? v = seriesValues[si][ci];
                if (!v.HasValue) continue;

                float h = (float)(v.Value / maxY) * axisRect.Height;
                float x = gx + si * (barWidth + barGap);
                float y = axisRect.Bottom - h;

                var color = options.SeriesPalette[si % options.SeriesPalette.Length];
                using var b = new SolidBrush(Color.FromArgb(220, color));
                g.FillRectangle(b, x, y, barWidth, h);
            }

            // category label (simple)
            DrawXAxisLabel(g, axisRect, options, ci, catSlot, categories[ci]);
        }
    }

    private static void RenderLine(Graphics g, RectangleF plotRect, Chart chart, ChartRenderOptions options)
    {
        if (chart.SeriesCollection.Count == 0)
        {
            DrawNotSupported(g, plotRect, options, "No series");
            return;
        }

        var axisRect = Inflate(plotRect, 8, 8, 8, 26);
        if (axisRect.Width <= 10 || axisRect.Height <= 10)
            return;

        var (categories, seriesValues, maxY) = BuildCategorySeriesData(chart);
        if (categories.Count == 0 || seriesValues.Count == 0 || maxY <= 0)
        {
            DrawNotSupported(g, plotRect, options, "No numeric data");
            return;
        }

        if (options.ShowGridLines)
            DrawYGrid(g, axisRect, options, maxY);
        if (options.ShowAxes)
            DrawAxes(g, axisRect, options);

        int catCount = categories.Count;
        float stepX = axisRect.Width / Math.Max(1, catCount - 1);

        for (int si = 0; si < seriesValues.Count; si++)
        {
            var color = options.SeriesPalette[si % options.SeriesPalette.Length];
            using var pen = new Pen(color, 2);
            using var dot = new SolidBrush(color);

            PointF? prev = null;
            for (int ci = 0; ci < catCount; ci++)
            {
                double? v = seriesValues[si][ci];
                if (!v.HasValue)
                {
                    prev = null;
                    continue;
                }

                float x = axisRect.X + ci * stepX;
                float y = axisRect.Bottom - (float)(v.Value / maxY) * axisRect.Height;
                var p = new PointF(x, y);

                if (prev.HasValue)
                    g.DrawLine(pen, prev.Value, p);

                g.FillEllipse(dot, p.X - 3, p.Y - 3, 6, 6);
                prev = p;

                DrawXAxisLabel(g, axisRect, options, ci, axisRect.Width / Math.Max(1, catCount), categories[ci]);
            }
        }
    }

    private static void RenderPie(Graphics g, RectangleF plotRect, Chart chart, ChartRenderOptions options)
    {
        if (chart.SeriesCollection.Count == 0)
        {
            DrawNotSupported(g, plotRect, options, "No series");
            return;
        }

        // Excel: pie usually uses first series.
        var s0 = chart.SeriesCollection[1];
        var labels = s0.XValues;
        var values = s0.Values;

        int n = Math.Min(labels.Count, values.Count);
        if (n <= 0)
        {
            DrawNotSupported(g, plotRect, options, "No data");
            return;
        }

        var slices = new List<(string label, double value)>(n);
        double sum = 0;
        for (int i = 0; i < n; i++)
        {
            if (!TryToDouble(values[i], out var dv)) continue;
            if (dv <= 0) continue;
            string lab = labels[i]?.ToString() ?? string.Empty;
            slices.Add((lab, dv));
            sum += dv;
        }

        if (slices.Count == 0 || sum <= 0)
        {
            DrawNotSupported(g, plotRect, options, "No positive numeric data");
            return;
        }

        float size = Math.Min(plotRect.Width, plotRect.Height);
        var pieRect = new RectangleF(
            plotRect.X + (plotRect.Width - size) / 2,
            plotRect.Y + (plotRect.Height - size) / 2,
            size,
            size);
        pieRect = Inflate(pieRect, 18, 18, 18, 18);
        if (pieRect.Width <= 10 || pieRect.Height <= 10)
            return;

        float start = -90f;
        for (int i = 0; i < slices.Count; i++)
        {
            float sweep = (float)(slices[i].value / sum * 360.0);
            var color = options.SeriesPalette[i % options.SeriesPalette.Length];
            using var b = new SolidBrush(color);
            g.FillPie(b, pieRect, start, sweep);
            start += sweep;
        }

        using var outline = new Pen(Color.FromArgb(210, 210, 210));
        g.DrawEllipse(outline, pieRect);
    }

    private static void DrawAxes(Graphics g, RectangleF axisRect, ChartRenderOptions options)
    {
        using var pen = new Pen(options.AxisColor, 1);
        g.DrawLine(pen, axisRect.X, axisRect.Bottom, axisRect.Right, axisRect.Bottom); // x
        g.DrawLine(pen, axisRect.X, axisRect.Y, axisRect.X, axisRect.Bottom); // y
    }

    private static void DrawYGrid(Graphics g, RectangleF axisRect, ChartRenderOptions options, double maxY)
    {
        int n = Math.Clamp(options.GridLineCount, 2, 10);
        using var gridPen = new Pen(options.GridLineColor, 1);
        using var textBrush = new SolidBrush(options.TextColor);

        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            float y = axisRect.Bottom - t * axisRect.Height;
            g.DrawLine(gridPen, axisRect.X, y, axisRect.Right, y);

            double v = t * maxY;
            var label = v.ToString("0.##");
            var size = g.MeasureString(label, options.LabelFont);
            g.DrawString(label, options.LabelFont, textBrush, axisRect.X - size.Width - 6, y - size.Height / 2);
        }
    }

    private static void DrawXAxisLabel(Graphics g, RectangleF axisRect, ChartRenderOptions options, int index, float slotWidth, object? labelObj)
    {
        string label = labelObj?.ToString() ?? string.Empty;
        if (string.IsNullOrEmpty(label))
            return;

        // Only draw a subset if too dense.
        int maxLabels = Math.Max(2, (int)(axisRect.Width / 60));
        int step = (int)Math.Ceiling((double)indexCountEstimate(axisRect.Width, slotWidth) / maxLabels);
        if (step > 1 && (index % step) != 0)
            return;

        float xCenter = axisRect.X + index * slotWidth + slotWidth / 2;
        var rect = new RectangleF(xCenter - slotWidth / 2, axisRect.Bottom + 2, slotWidth, 22);

        using var textBrush = new SolidBrush(options.TextColor);
        var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        g.DrawString(label, options.LabelFont, textBrush, rect, sf);
        return;

        static int indexCountEstimate(float width, float slot) => (int)Math.Max(1, Math.Round(width / Math.Max(1, slot)));
    }

    private static (List<object?> categories, List<List<double?>> seriesValues, double maxY) BuildCategorySeriesData(Chart chart)
    {
        // Use first series categories as canonical.
        var categories = chart.SeriesCollection[1].XValues.ToList();
        int catCount = categories.Count;

        var seriesValues = new List<List<double?>>(chart.SeriesCollection.Count);
        double maxY = 0;

        int si = 0;
        foreach (var s in chart.SeriesCollection)
        {
            var vals = new List<double?>(catCount);
            for (int i = 0; i < catCount; i++)
            {
                object? vObj = i < s.Values.Count ? s.Values[i] : null;
                if (TryToDouble(vObj, out var dv))
                {
                    if (dv > maxY) maxY = dv;
                    vals.Add(dv);
                }
                else
                {
                    vals.Add(null);
                }
            }
            seriesValues.Add(vals);
            si++;
        }

        // Avoid divide-by-zero
        if (maxY <= 0)
            maxY = 1;

        return (categories, seriesValues, maxY);
    }

    private static void DrawNotSupported(Graphics g, RectangleF rect, ChartRenderOptions options, string message)
    {
        using var b = new SolidBrush(Color.FromArgb(120, options.TextColor));
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(message, options.LabelFont, b, rect, sf);
    }

    private static RectangleF Inflate(RectangleF r, float left, float top, float right, float bottom)
        => new RectangleF(r.X + left, r.Y + top, Math.Max(0, r.Width - left - right), Math.Max(0, r.Height - top - bottom));

    private enum ChartKind { Column, Line, Pie, Other }

    private static ChartKind Classify(XlChartType type)
    {
        // Column / Bar family
        if (type is XlChartType.xlColumnClustered or XlChartType.xlColumnStacked or XlChartType.xlColumnStacked100
            or XlChartType.xl3DColumn or XlChartType.xl3DColumnClustered or XlChartType.xl3DColumnStacked or XlChartType.xl3DColumnStacked100
            or XlChartType.xlBarClustered or XlChartType.xlBarStacked or XlChartType.xlBarStacked100
            or XlChartType.xl3DBarClustered or XlChartType.xl3DBarStacked or XlChartType.xl3DBarStacked100)
            return ChartKind.Column;

        // Line family
        if (type is XlChartType.xlLine or XlChartType.xlLineMarkers or XlChartType.xlLineStacked or XlChartType.xlLineStacked100
            or XlChartType.xl3DLine)
            return ChartKind.Line;

        // Pie family
        if (type is XlChartType.xlPie or XlChartType.xlPieExploded or XlChartType.xl3DPie or XlChartType.xl3DPieExploded
            or XlChartType.xlPieOfPie or XlChartType.xlBarOfPie)
            return ChartKind.Pie;

        return ChartKind.Other;
    }

    private static bool TryToDouble(object? value, out double result)
    {
        if (value is null)
        {
            result = 0;
            return false;
        }

        switch (value)
        {
            case double d:
                result = d;
                return true;
            case float f:
                result = f;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            case string str:
                return double.TryParse(str, out result);
            default:
                result = 0;
                return false;
        }
    }
}

