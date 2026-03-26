namespace Griddy.Spreadsheet.UI.Sample;

internal class InteriorDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        // Example 1: CrissCross pattern
        IRange A1 = worksheet.Cells["A1"];
        A1.Interior.Color = Color.LightBlue;
        A1.Interior.PatternColor = Color.Blue;
        A1.Interior.Pattern = XlPattern.xlPatternCrissCross;
        A1.Value = "CrissCross";

        // Example 2: Checker pattern
        IRange B1 = worksheet.Cells["B1"];
        B1.Interior.Color = Color.Yellow;
        B1.Interior.PatternColor = Color.Red;
        B1.Interior.Pattern = XlPattern.xlPatternChecker;
        B1.Value = "Checker";

        // Example 3: Grid pattern
        IRange C1 = worksheet.Cells["C1"];
        C1.Interior.Color = Color.LightGreen;
        C1.Interior.PatternColor = Color.DarkGreen;
        C1.Interior.Pattern = XlPattern.xlPatternGrid;
        C1.Value = "Grid";

        // Example 4: Horizontal lines
        IRange A2 = worksheet.Cells["A2"];
        A2.Interior.Color = Color.Pink;
        A2.Interior.PatternColor = Color.Magenta;
        A2.Interior.Pattern = XlPattern.xlPatternHorizontal;
        A2.Value = "Horizontal";
        // Example 5: Vertical lines
        IRange B2 = worksheet.Cells["B2"];
        B2.Interior.Color = Color.LightCyan;
        B2.Interior.PatternColor = Color.Navy;
        B2.Interior.Pattern = XlPattern.xlPatternVertical;
        B2.Value = "Vertical";

        // Example 6: Downward diagonal lines
        IRange C2 = worksheet.Cells["C2"];
        C2.Interior.Color = Color.Orange;
        C2.Interior.PatternColor = Color.OrangeRed;
        C2.Interior.Pattern = XlPattern.xlPatternDown;
        C2.Value = "Downward";

        // Example 7: Upward diagonal lines
        IRange A3 = worksheet.Cells["A3"];
        A3.Interior.Color = Color.Plum;
        A3.Interior.PatternColor = Color.Purple;
        A3.Interior.Pattern = XlPattern.xlPatternUp;
        A3.Value = "Upward";

        // Example 8: LightHorizontal lines
        IRange B3 = worksheet.Cells["B3"];
        B3.Interior.Color = Color.LightYellow;
        B3.Interior.PatternColor = Color.Gold;
        B3.Interior.Pattern = XlPattern.xlPatternLightHorizontal;
        B3.Value = "LightHorz";

        // Example 9: LightVertical lines
        IRange C3 = worksheet.Cells["C3"];
        C3.Interior.Color = Color.LightGray;
        C3.Interior.PatternColor = Color.DarkGray;
        C3.Interior.Pattern = XlPattern.xlPatternLightVertical;
        C3.Value = "LightVert";

        // Example 10: 25% Gray
        IRange A4 = worksheet.Cells["A4"];
        A4.Interior.Color = Color.Empty; // Transparent
        A4.Interior.Pattern = XlPattern.xlPatternGray25;
        A4.Value = "Gray25%";

        // Example 11: 50% Gray
        IRange B4 = worksheet.Cells["B4"];
        B4.Interior.Color = Color.Empty; // Transparent
        B4.Interior.Pattern = XlPattern.xlPatternGray50;
        B4.Value = "Gray50%";

        // Example 12: 75% Gray
        IRange C4 = worksheet.Cells["C4"];
        C4.Interior.Color = Color.Empty; // Transparent
        C4.Interior.Pattern = XlPattern.xlPatternGray75;
        C4.Value = "Gray75%";

        // Example 13: Solid fill
        IRange A5 = worksheet.Cells["A5"];
        A5.Interior.Color = Color.Red;
        A5.Interior.Pattern = XlPattern.xlPatternSolid;
        A5.Value = "Solid Red";

        // Example 14: Custom color LightDown diagonal
        IRange B5 = worksheet.Cells["B5"];
        B5.Interior.Color = Color.Lavender;
        B5.Interior.PatternColor = Color.Indigo;
        B5.Interior.Pattern = XlPattern.xlPatternLightDown;
        B5.Value = "LightDown";

        // Example 15: Custom color LightUp diagonal
        IRange C5 = worksheet.Cells["C5"];
        C5.Interior.Color = Color.Beige;
        C5.Interior.PatternColor = Color.SaddleBrown;
        C5.Interior.Pattern = XlPattern.xlPatternLightUp;
        C5.Value = "LightUp";

        // Additional Pattern samples
        // Example 16: xlPatternGray8
        IRange A7 = worksheet.Cells["A7"];
        A7.Interior.Color = Color.Empty; // Transparent
        A7.Interior.Pattern = XlPattern.xlPatternGray8;
        A7.Value = "Gray8%";

        // Example 17: xlPatternAutomatic
        IRange B7 = worksheet.Cells["B7"];
        B7.Interior.Color = Color.Empty; // Let it auto-detect
        B7.Interior.Pattern = XlPattern.xlPatternAutomatic;
        B7.Value = "Auto";

        // Example 18: xlPatternNone
        IRange C7 = worksheet.Cells["C7"];
        C7.Interior.Color = Color.Empty; // No color
        C7.Interior.Pattern = XlPattern.xlPatternNone;
        C7.Value = "None";

        // Example 19: xlPatternGray16
        IRange A8 = worksheet.Cells["A8"];
        A8.Interior.Color = Color.Empty; // Transparent
        A8.Interior.Pattern = XlPattern.xlPatternGray16;
        A8.Value = "Gray16%";

        // PatternTintAndShade examples
        // Example 20: CrissCross with TintAndShade
        IRange E1 = worksheet.Cells["E1"];
        E1.Interior.Color = Color.LightBlue;
        E1.Interior.PatternColor = Color.Blue;
        E1.Interior.Pattern = XlPattern.xlPatternCrissCross;
        E1.Interior.PatternTintAndShade = 0.5f; // Lighter shade
        E1.Value = "CrissCross + 0.5";

        // Example 21: Checker with TintAndShade
        IRange F1 = worksheet.Cells["F1"];
        F1.Interior.Color = Color.Yellow;
        F1.Interior.PatternColor = Color.Red;
        F1.Interior.Pattern = XlPattern.xlPatternChecker;
        F1.Interior.PatternTintAndShade = -0.5f; // Darker shade
        F1.Value = "Checker -0.5";

        // Example 22: Grid with TintAndShade
        IRange G1 = worksheet.Cells["G1"];
        G1.Interior.Color = Color.LightGreen;
        G1.Interior.PatternColor = Color.DarkGreen;
        G1.Interior.Pattern = XlPattern.xlPatternGrid;
        G1.Interior.PatternTintAndShade = 0.8f; // Very light
        G1.Value = "Grid + 0.8";

        // Example 23: Horizontal with TintAndShade
        IRange E2 = worksheet.Cells["E2"];
        E2.Interior.Color = Color.Pink;
        E2.Interior.PatternColor = Color.Magenta;
        E2.Interior.Pattern = XlPattern.xlPatternHorizontal;
        E2.Interior.PatternTintAndShade = -0.8f; // Very dark
        E2.Value = "Horz -0.8";

        // Example 24: Different TintAndShade values
        IRange F2 = worksheet.Cells["F2"];
        F2.Interior.Color = Color.Orange;
        F2.Interior.PatternColor = Color.OrangeRed;
        F2.Interior.Pattern = XlPattern.xlPatternDown;
        F2.Interior.PatternTintAndShade = 0.0f; // Normal
        F2.Value = "Down 0.0";

        // Example 25: Another TintAndShade example
        IRange G2 = worksheet.Cells["G2"];
        G2.Interior.Color = Color.Plum;
        G2.Interior.PatternColor = Color.Purple;
        G2.Interior.Pattern = XlPattern.xlPatternUp;
        G2.Interior.PatternTintAndShade = 1.0f; // Maximum lightness
        G2.Value = "Up +1.0";
    }
}

internal class InteriorDemo1 : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        //IRange columnA = worksheet.Columns["A"];
        //columnA.Interior.Color = Color.LightBlue;
        //columnA.Interior.Pattern = XlPattern.xlPatternChecker;

        IRange row1 = worksheet.Rows[1];
        row1.Interior.Pattern = XlPattern.xlPatternCrissCross;
        row1.Interior.PatternColor = Color.Red;


        IRange column2 = worksheet.Columns[2];
        column2.Interior.Pattern = XlPattern.xlPatternHorizontal;
        column2.Interior.PatternColor = Color.LightGreen;

        IRange column3 = worksheet.Columns[3];
        column3.Interior.Pattern = XlPattern.xlPatternVertical;
        column3.Interior.PatternColor = Color.Black;
        
        IRange row4 = worksheet.Rows[4];
        row4.Interior.Pattern = XlPattern.xlPatternHorizontal;
        row4.Interior.PatternTintAndShade = 1.0f;
        row4.Interior.PatternColor = Color.Blue;
        
        
        IRange column4 = worksheet.Columns[4];
        column4.Interior.Pattern = XlPattern.xlPatternUp;
        column4.Interior.PatternColor = Color.Yellow;
    }
}

internal class InteriorDemo2 : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        IRange range = worksheet.Range("A1:E5");
        range.Interior.Pattern = XlPattern.xlPatternChecker;
        range.Interior.PatternColor = Color.Blue;

        IRange c3 = worksheet.Cells["C3"];
        c3.Interior.Pattern = XlPattern.xlPatternHorizontal;
        c3.Interior.PatternColor = Color.Red;
    }
}