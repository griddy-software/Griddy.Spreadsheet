using System.Drawing;

namespace Griddy.Spreadsheet.Test
{
    [TestFixture]
    internal class RangeBordersTests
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
        public void TestSetBorderStyle()
        {
            IRange G6H7 = worksheet.Cells["G6:K9"];
            G6H7.Borders.LineStyle = X1LineStyle.xlContinuous;
            G6H7.Borders.Color = Color.Green;
            G6H7.Borders.Weight = XlBorderWeight.xlThick;
            IRange columns = worksheet.Columns;
            columns.Borders[XlBordersIndex.xlInsideVertical].LineStyle = X1LineStyle.xlDouble;
            columns.Borders[XlBordersIndex.xlInsideVertical].Color = Color.Red;
            columns.Borders[XlBordersIndex.xlInsideVertical].Weight = XlBorderWeight.xlThin;

            foreach (var cell in G6H7)
            {
                IBorders borders=cell.Borders;
                Assert.That(borders[XlBordersIndex.xlEdgeTop].LineStyle, Is.EqualTo(X1LineStyle.xlContinuous));
                Assert.That(borders[XlBordersIndex.xlEdgeTop].Color, Is.EqualTo(Color.Green));
                Assert.That(borders[XlBordersIndex.xlEdgeTop].Weight, Is.EqualTo(XlBorderWeight.xlThick));

                Assert.That(borders[XlBordersIndex.xlEdgeBottom].LineStyle, Is.EqualTo(X1LineStyle.xlContinuous));
                Assert.That(borders[XlBordersIndex.xlEdgeBottom].Color, Is.EqualTo(Color.Green));
                Assert.That(borders[XlBordersIndex.xlEdgeBottom].Weight, Is.EqualTo(XlBorderWeight.xlThick));

                Assert.That(borders[XlBordersIndex.xlEdgeLeft].LineStyle, Is.EqualTo(X1LineStyle.xlDouble));
                Assert.That(borders[XlBordersIndex.xlEdgeLeft].Color, Is.EqualTo(Color.Red));
                Assert.That(borders[XlBordersIndex.xlEdgeLeft].Weight, Is.EqualTo(XlBorderWeight.xlThin));

                Assert.That(borders[XlBordersIndex.xlEdgeRight].LineStyle, Is.EqualTo(X1LineStyle.xlDouble));
                Assert.That(borders[XlBordersIndex.xlEdgeRight].Color, Is.EqualTo(Color.Red));
                Assert.That(borders[XlBordersIndex.xlEdgeRight].Weight, Is.EqualTo(XlBorderWeight.xlThin));
            }

        }
    }
}
