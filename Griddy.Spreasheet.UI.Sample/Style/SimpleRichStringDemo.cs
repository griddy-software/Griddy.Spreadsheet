using Griddy.Forms;

namespace Griddy.Spreadsheet.UI.Sample;

internal class SimpleRichStringDemo: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        SimpleRichString richText = new SimpleRichString("黑体",32);
        richText.Append("This is a ")
            .Append("rich text",textColor:Color.Red,backgroundColor:Color.Yellow)
            .Append(" example.")
            .Append("大地");
            
        IRange A1 = worksheet.Cells["A1"];
        A1.Value = richText;
        A1.AutoFit();
    }
}