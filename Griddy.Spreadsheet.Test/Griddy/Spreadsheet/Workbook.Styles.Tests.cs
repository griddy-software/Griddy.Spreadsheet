using System.Drawing;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class WorkbookStylesTests
{
    private IWorkbook workbook = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        workbook = new Workbook();
    }


    [Test]
    public void TestAddStyle()
    {

        IStyle style = new Style("");
        style.Interior.Color = Color.LightGray;
        //style.Borders!.Color = Color.Blue;
        style.Borders[XlBordersIndex.xlEdgeTop].Color = Color.LightGray;
        style.Borders[XlBordersIndex.xlEdgeBottom].Color = Color.LightGray;
        style.Borders[XlBordersIndex.xlEdgeLeft].Color = Color.LightGray;
        style.Borders[XlBordersIndex.xlEdgeRight].Color = Color.LightGray;
        style.Font.Color = Color.Black;
        style.Font.Size = 12;
        style.Font.Underline = true;
        
        // workbook.Styles.Add(style);
        // Assert.That(workbook.Styles.Count
        //     , Is.EqualTo(1));
        // style.Delete();
        // Assert.That(workbook.Styles.Count
        //     , Is.EqualTo(0));
    }
}