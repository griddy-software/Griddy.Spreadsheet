using Griddy.Spreadsheet.UI.Sample;
using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.UI.Sample
{
    internal class FormulaDemo : DatabindBase
    {
        public override void InitializeFirstWorksheet(IWorksheet worksheet)
        {
            Worksheet worksheetImpl = (Worksheet)worksheet;
            IRange B1 = worksheet.Cells["B1"];
            IRange B2 = worksheet.Cells["B2"];
            B1.Formula = "=1+2";
            B2.Formula = "=B1*3";

            IRange A1 = worksheet.Cells["A1"];
            A1.Value = B1.Formula;
            A1.NumberFormat = "@";
            IRange A2 = worksheet.Cells["A2"];
            A2.Value = B2.Formula;
            A2.NumberFormat = "@";

            IRange D1 = worksheet.Cells["D1"];
            D1.Formula = "=SUM(1,2,3,4,5)";
            IRange D2 = worksheet.Cells["D2"];
            D2.Formula = "=AVERAGE(1,2,3,4,5)";

            IRange C1 = worksheet.Cells["C1"];
            C1.Value = worksheet.Cells["D1"].Formula;
            C1.NumberFormat = "@";

            IRange C2 = worksheet.Cells["C2"];
            C2.Value = worksheet.Cells["D2"].Formula;
            C2.NumberFormat = "@";
            worksheetImpl.Change += (s, e) =>
            {
                int rowIndex = e.Range.StartRow;
                int columnIndex = e.Range.StartColumn;
                IRange cell = worksheet.Cells[rowIndex, columnIndex];
                string address = cell.Address(false, false);
                if (address == "A1")
                {
                    IRange B1 = worksheet.Cells["B1"];
                    B1.Formula = (string)cell.Value;
                }
                else if (address == "A2")
                {
                    IRange B2 = worksheet.Cells["B2"];
                    B2.Formula = (string)cell.Value;
                }
            };
            C1.AutoFit();
        }
    }
}