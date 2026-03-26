using System.Drawing;
using System.Text;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Save;

/// <summary>
/// 将 <see cref="IBorders"/> 转为 OOXML styles.xml 中的 border / 去重键。
/// </summary>
internal static class BorderStyleXmlHelper
{
    public static Borders CreateEmptyBorders()
    {
        var b = new Borders();
        var none = new Border { LineStyle = X1LineStyle.xlLineStyleNone, Color = Color.Black, Weight = XlBorderWeight.xlThin };
        b[XlBordersIndex.xlEdgeLeft] = none;
        b[XlBordersIndex.xlEdgeRight] = (Border)none.Clone();
        b[XlBordersIndex.xlEdgeTop] = (Border)none.Clone();
        b[XlBordersIndex.xlEdgeBottom] = (Border)none.Clone();
        return b;
    }

    /// <summary>用于样式去重：四边（及对角若将来扩展）的规范化字符串；全空时为 ""。</summary>
    public static string GetBorderKey(IBorders? borders)
    {
        if (borders == null)
            return "";

        static string EdgeKey(IBorder e)
        {
            if (e.LineStyle == X1LineStyle.xlLineStyleNone)
                return "-";
            return $"{e.Color.R:X2}{e.Color.G:X2}{e.Color.B:X2}|{(int)e.LineStyle}|{(int)e.Weight}";
        }

        var parts = new[]
        {
            EdgeKey(borders[XlBordersIndex.xlEdgeLeft]),
            EdgeKey(borders[XlBordersIndex.xlEdgeRight]),
            EdgeKey(borders[XlBordersIndex.xlEdgeTop]),
            EdgeKey(borders[XlBordersIndex.xlEdgeBottom])
        };

        if (parts.All(p => p == "-"))
            return "";

        return string.Join(";", parts);
    }

    public static void WriteBorderElement(StringBuilder xml, IBorders borders)
    {
        xml.AppendLine("    <border>");
        WriteEdge(xml, "left", borders[XlBordersIndex.xlEdgeLeft]);
        WriteEdge(xml, "right", borders[XlBordersIndex.xlEdgeRight]);
        WriteEdge(xml, "top", borders[XlBordersIndex.xlEdgeTop]);
        WriteEdge(xml, "bottom", borders[XlBordersIndex.xlEdgeBottom]);
        xml.AppendLine("      <diagonal/>");
        xml.AppendLine("    </border>");
    }

    private static void WriteEdge(StringBuilder xml, string name, IBorder edge)
    {
        if (edge.LineStyle == X1LineStyle.xlLineStyleNone)
        {
            xml.AppendLine($"      <{name}/>");
            return;
        }

        string ooxmlStyle = MapToOoxmlBorderStyle(edge);
        xml.AppendLine($"      <{name} style=\"{ooxmlStyle}\">");
        var c = edge.Color;
        xml.AppendLine($"        <color rgb=\"{c.R:X2}{c.G:X2}{c.B:X2}\"/>");
        xml.AppendLine($"      </{name}>");
    }

    /// <summary>ECMA-376 ST_BorderStyle 近似映射。</summary>
    private static string MapToOoxmlBorderStyle(IBorder b)
    {
        return b.LineStyle switch
        {
            X1LineStyle.xlDouble => "double",
            X1LineStyle.xlDash => "dashed",
            X1LineStyle.xlDot => "dotted",
            X1LineStyle.xlDashDot => "dashDot",
            X1LineStyle.xlDashDotDot => "dashDotDot",
            X1LineStyle.xlSlantDashDot => "slantDashDot",
            X1LineStyle.xlContinuous => b.Weight switch
            {
                XlBorderWeight.xlHairline => "hair",
                XlBorderWeight.xlMedium => "medium",
                XlBorderWeight.xlThick => "thick",
                _ => "thin"
            },
            _ => "thin"
        };
    }
}
