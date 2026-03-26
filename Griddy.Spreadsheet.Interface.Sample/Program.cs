// See https://aka.ms/new-console-template for more information

using Griddy;
using System.Drawing;
using Griddy.Spreadsheet;

Console.WriteLine("Hello, World!");
#region Workbook
IWorkbook workbook = null;
workbook.Styles["Normal"].Delete();
#endregion

#region Worksheet
IWorksheet worksheet = null;
{
    IRange range = worksheet.Cells["A1:B2"];
    // range.Style = "Normal";
}

{
    worksheet.Cells["A1"].Value = "Hello World";
    worksheet.Cells["A1"].Font.Bold = true;
    worksheet.Cells["A1"].Font.Size = 16;
    worksheet.Cells["A1"].Font.Color = Color.Red;
    worksheet.Cells["A1"].Font.Underline = true;
    worksheet.Cells["A1"].Font.Italic = true;

    worksheet.Cells["A1"].Borders[XlBordersIndex.xlEdgeBottom].Weight = XlBorderWeight.xlThick;
    worksheet.Cells["A1"].Borders[XlBordersIndex.xlEdgeBottom].LineStyle = X1LineStyle.xlDash;
    worksheet.Cells["A1"].Borders[XlBordersIndex.xlEdgeBottom].Color = Color.Blue;


    worksheet.Cells["A1"].Interior.Color = Color.Yellow;
    worksheet.Cells["A1"].Interior.Pattern = XlPattern.xlPatternSolid;
    worksheet.Cells["A1"].Interior.PatternColor = Color.Green;
    worksheet.Cells["A1"].Interior.PatternTintAndShade = 0.5f;

    worksheet.Cells["A1"].Hyperlinks.Add("", "https://www.google.com/");
    worksheet.Cells["A1"].Comment.Text("This is a comment");
    worksheet.Cells["A1"].Formula = "=SUM(1,2,3)";
    worksheet.Cells["A1"].FormatConditions.Add(XlFormatConditionType.xlCellValue, XlFormatConditionOperator.xlGreater, "=0");
    worksheet.Cells["A1"].AutoFit();
    
    worksheet.Cells["A1"].Hyperlinks.Add("", "https://www.google.com/");
}

{
    //FormatConditions
    worksheet.Range("A1:B2").FormatConditions.Add(
        XlFormatConditionType.xlExpression,
        XlFormatConditionOperator.xlEqual,
        "=MOD(ROW(),2)=0"
    ).Interior.Color = Color.LightGray;
    IFormatConditions formatConditions = worksheet.Range("A1:B10").FormatConditions;
    formatConditions.Delete();
}

#endregion