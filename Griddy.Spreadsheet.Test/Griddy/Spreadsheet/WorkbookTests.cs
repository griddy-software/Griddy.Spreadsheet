namespace Griddy.Spreadsheet.Test;

[TestFixture]
internal class WorkbookTests
{
    private IWorkbook workbook = null!;
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        workbook = new Workbook();
    }
    
    [SetUp]
    public void Setup()
    {
        
    }

    [Test]
    public void Test1()
    {
        workbook.Save();
    }
}
