namespace Griddy.Spreadsheet.Test
{
    [TestFixture]
    internal class RangeStyleTests
    {
        IWorkbook workbook = null!;
        IWorksheet worksheet = null!;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            workbook = new Workbook();
            worksheet = workbook.Worksheets[0];
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            workbook = null!;
        }

        [Test]
        public void Test()
        {
            
            // worksheet.Cells["A1:B2"].Style= "Normal";
        }
    }
}
