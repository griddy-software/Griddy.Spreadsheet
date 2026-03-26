namespace Griddy.Spreadsheet;

internal class ColorConstants
{
    public static Color HeaderGridLineColor => GridLineColor;
    public static Color GridLineSoftEdgeColor(Color gridLine)
    {
        const float t = 0.38f;
        return Color.FromArgb(
            gridLine.A,
            Math.Min(255, (int)(gridLine.R + (255 - gridLine.R) * t)),
            Math.Min(255, (int)(gridLine.G + (255 - gridLine.G) * t)),
            Math.Min(255, (int)(gridLine.B + (255 - gridLine.B) * t)));
    }
    #region Cell
    public static readonly Color CellBackgroundColor = ColorTranslator.FromHtml("#ffffff");
    public static readonly Color GridLineColor = ColorTranslator.FromHtml("#d4d4d4");
    
    
    public static readonly Color ActiveCellBorderColor = ColorTranslator.FromHtml("#217346");
    public static readonly Color SelectionBackgroundColor = ColorTranslator.FromHtml("#316AC5");
    public static readonly Color SelectionBorderColor = ColorTranslator.FromHtml("#000000");
    #endregion

    #region Corner
    public static readonly Color CornerColor = ColorTranslator.FromHtml("#b4b4b4");
    #endregion

    #region Header
    public static readonly Color HeaderBackgroundColor = ColorTranslator.FromHtml("#e6e6e6");
    public static readonly Color ActiveHeaderBackgroundColor = ColorTranslator.FromHtml("#9fd5b7");
    public static readonly Color LostFocusHeaderBackgroundColor = ColorTranslator.FromHtml("#9fd5b7");
    public static readonly Color HeaderTextColor = ColorTranslator.FromHtml("#000000");
    public static readonly Color HeaderBorderColor = ColorTranslator.FromHtml("#b4b4b4");
    public static readonly Color ActiveHeaderBorderColor = ColorTranslator.FromHtml("#1b5d39");
    #endregion
}