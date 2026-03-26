namespace Griddy.Spreadsheet.Test;

[TestFixture]
public class Worksheets
{
    IWorkbook workbook = null!;
    IWorksheet sheet = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        workbook = new Workbook();
        sheet = workbook.Worksheets[0];
    }

    [Test]
    public void Test1()
    {
        sheet.Cells["A1"].Value = "Hello, Griddy.Spreadsheet!";
        Assert.That(sheet.Cells["A1"].Value, Is.EqualTo("Hello, Griddy.Spreadsheet!"));
        Assert.That(sheet.Cells["A1"].Text, Is.EqualTo("Hello, Griddy.Spreadsheet!"));
    }

    [Test]
    public void Test2()
    {
        
    }
}