using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet.UI.Sample;

internal class FormatConditionDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Cells["A1"].Value = "1";
        worksheet.Cells["A2"].Value = "2";
        worksheet.Cells["A3"].Value = "3";
        worksheet.Cells["A4"].Value = "4";
        worksheet.Cells["A5"].Value = "5";
        worksheet.Cells["A6"].Value = "6";
        worksheet.Cells["A7"].Value = "7";
        worksheet.Cells["A8"].Value = "8";
        worksheet.Cells["A9"].Value = "9";
        worksheet.Cells["A10"].Value = "10";
        worksheet.Cells["A11"].Value = "11";
        worksheet.Cells["A12"].Value = "12";
        IRange columnA = worksheet.Cells["A1:A7"];

        IFormatConditions formatConditions = new FormatConditions();
        IFormatCondition formatCondition = formatConditions.Add(XlFormatConditionType.xlCellValue, XlFormatConditionOperator.xlBetween, "1","5");
        formatCondition.Font.Color = Color.Red;
        formatCondition.Font.Bold = true;
        formatCondition.Font.Size = 20;
        formatCondition.Interior.Color = Color.Aqua;
        columnA.FormatConditions = formatConditions;
    }
}