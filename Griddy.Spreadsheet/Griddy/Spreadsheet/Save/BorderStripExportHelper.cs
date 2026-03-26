using System.Drawing;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// 从 <see cref="Worksheet.RowBorderStripModel"/> / <see cref="Worksheet.ColumnBorderStripModel"/> 解析单元格四边边框，
/// 与 <see cref="BorderHelper"/> / <see cref="BorderProxyForIndex"/> 的寻址规则一致。
/// </summary>
internal static class BorderStripExportHelper
{
    public static Borders BuildBordersFromStrips(Worksheet worksheet, int row1Based, int col1Based)
    {
        var range = new Range(worksheet, row1Based, col1Based, row1Based, col1Based);
        var borders = new Borders();
        static Border NoneEdge() => new Border
        {
            LineStyle = X1LineStyle.xlLineStyleNone,
            Color = Color.Black,
            Weight = XlBorderWeight.xlThin
        };

        borders[XlBordersIndex.xlEdgeTop] = AggregateEdgeBorder(worksheet, range, XlBordersIndex.xlEdgeTop) ?? NoneEdge();
        borders[XlBordersIndex.xlEdgeBottom] = AggregateEdgeBorder(worksheet, range, XlBordersIndex.xlEdgeBottom) ?? NoneEdge();
        borders[XlBordersIndex.xlEdgeLeft] = AggregateEdgeBorder(worksheet, range, XlBordersIndex.xlEdgeLeft) ?? NoneEdge();
        borders[XlBordersIndex.xlEdgeRight] = AggregateEdgeBorder(worksheet, range, XlBordersIndex.xlEdgeRight) ?? NoneEdge();

        return borders;
    }

    /// <summary>与 <see cref="BorderProxyForIndex"/> 一致：多段区间须属性一致，否则视为该边无有效边框。</summary>
    private static IBorder? AggregateEdgeBorder(Worksheet worksheet, Range range, XlBordersIndex borderIndex)
    {
        List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, range, borderIndex);
        IBorder? common = null;
        bool first = true;

        foreach (var address in addresses)
        {
            IBorderStripModel? model = address.Type switch
            {
                BorderStripType.Row => worksheet.RowBorderStripModel,
                BorderStripType.Column => worksheet.ColumnBorderStripModel,
                _ => null
            };

            if (model == null)
                continue;

            List<IntervalWithValue<IBorder>> intervals = model.GetBorderIntervals(address.StartIndex, address.EndIndex);
            foreach (var interval in intervals)
            {
                IBorder b = interval.Value;
                if (first)
                {
                    common = (IBorder)b.Clone();
                    first = false;
                }
                else if (common != null && !common.Equals(b))
                {
                    return null;
                }
            }
        }

        if (common == null || common.LineStyle == X1LineStyle.xlLineStyleNone)
            return null;

        return common;
    }
}
