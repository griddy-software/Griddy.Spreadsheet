using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet.UI.Sample;

/// <summary>
/// 表达式条件格式（<see cref="XlFormatConditionType.xlExpression"/>）：通过 CalcEngine 求值，便于观察条纹、相对引用等行为。
/// </summary>
internal sealed class FormatConditionDemo1 : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        worksheet.Cells["A1"].Value = "FormatConditionDemo1 — xlExpression";
        worksheet.Cells["A1"].Font.Bold = true;
        worksheet.Cells["A1"].Font.Size = 14;

        worksheet.Cells["A3"].Value = "① 偶数行底纹: =MOD(ROW(),2)=0，应用于 A6:A17";
        worksheet.Cells["A4"].Value = "② 相对引用: =D6>0，应用于 E6:E12（锚点为 E6，随行读 D 列）";

        for (int r = 6; r <= 17; r++)
            worksheet.Cells[r, 1].Value = $"行 {r}";

        // D6:D12：与 E 列条件格式联动（公式以 AppliesTo 左上角为锚点平移）
        worksheet.Cells["D6"].Value = 10;
        worksheet.Cells["D7"].Value = -1;
        worksheet.Cells["D8"].Value = 3;
        worksheet.Cells["D9"].Value = 0;
        worksheet.Cells["D10"].Value = 7;
        worksheet.Cells["D11"].Value = 0;
        worksheet.Cells["D12"].Value = 1;

        worksheet.Cells["D5"].Value = "D 列数值";
        worksheet.Cells["E5"].Value = "E 列(条件: =D6>0)";
        worksheet.Cells["A1:E17"].AutoFit();
        //worksheet.Cells["A3"].AutoFit();

        IFormatConditions conditionsA = new FormatConditions();
        conditionsA.Add(
                XlFormatConditionType.xlExpression,
                XlFormatConditionOperator.xlEqual,
                "=MOD(ROW(),2)=0")
            .Interior.Color = Color.LightGray;

        worksheet.Range("A6:A17").FormatConditions = conditionsA;

        IFormatConditions conditionsE = new FormatConditions();
        conditionsE.Add(
                XlFormatConditionType.xlExpression,
                XlFormatConditionOperator.xlEqual,
                "=D6>0")
            .Interior.Color = Color.Moccasin;

        worksheet.Range("E6:E12").FormatConditions = conditionsE;
    }
}
