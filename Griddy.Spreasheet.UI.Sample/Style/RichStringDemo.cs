using Griddy.Spreadsheet.UI.Sample;
using Griddy.Spreadsheet;
using Font = Griddy.Spreadsheet.Font;

namespace Griddy.Spreadsheet.UI.Sample;

internal class RichStringDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        RichString richText = new RichString();
        richText.Append("This is a ")
            .Append("rich text", "Arial", 30, Color.Red, Color.Yellow)
            .Append(" example.")
            .Append("大地");
            
        
        worksheet.Cells["A1"].Value = richText;
        //worksheet.Cells["A2"].Value = richText;
        
        MarkdownValue markdown = new MarkdownValue("**This is a** *rich text* example.");
        worksheet.Cells["A3"].Value = markdown;
    }
}