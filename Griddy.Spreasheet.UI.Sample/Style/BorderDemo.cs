namespace Griddy.Spreadsheet.UI.Sample
{
    internal class BorderDemo : DatabindBase
    {
        public override void InitializeFirstWorksheet(IWorksheet worksheet)
        {
            IRange columns = worksheet.Columns;
            columns.Borders[XlBordersIndex.xlInsideVertical].LineStyle = X1LineStyle.xlContinuous;
            columns.Borders[XlBordersIndex.xlInsideVertical].Color = Color.Red;

            IRange rows = worksheet.Rows;
            rows.Borders[XlBordersIndex.xlInsideHorizontal].LineStyle = X1LineStyle.xlDashDot;
            rows.Borders[XlBordersIndex.xlInsideHorizontal].Color = Color.Blue;
        }
    }

    internal class BorderDemo2 : DatabindBase
    {
        public override void InitializeFirstWorksheet(IWorksheet worksheet)
        {
            IRange range = worksheet.Range("B2:E5");
            range.Borders[XlBordersIndex.xlEdgeBottom].LineStyle = X1LineStyle.xlContinuous;
            range.Borders[XlBordersIndex.xlEdgeBottom].Color = Color.Red;

            range.Borders[XlBordersIndex.xlEdgeTop].LineStyle = X1LineStyle.xlContinuous;
            range.Borders[XlBordersIndex.xlEdgeTop].Color = Color.Green;

            range.Borders[XlBordersIndex.xlEdgeLeft].LineStyle = X1LineStyle.xlContinuous;
            range.Borders[XlBordersIndex.xlEdgeLeft].Color = Color.Blue;

            range.Borders[XlBordersIndex.xlEdgeRight].LineStyle = X1LineStyle.xlContinuous;
            range.Borders[XlBordersIndex.xlEdgeRight].Color = Color.Purple;
        }
    }

    internal class BorderDemo3 : DatabindBase
    {
        public override void InitializeFirstWorksheet(IWorksheet worksheet)
        {
            IRange range = worksheet.Columns["B:E"];
            range.Borders[XlBordersIndex.xlInsideVertical].LineStyle = X1LineStyle.xlDouble;
            range.Borders[XlBordersIndex.xlInsideVertical].Color = Color.Orange;
        }
    }

    internal class BorderDemo4 : DatabindBase
    {
        public override void InitializeFirstWorksheet(IWorksheet worksheet)
        {
            IRange range = worksheet.Cells;
            range.Borders[XlBordersIndex.xlEdgeTop].LineStyle = X1LineStyle.xlContinuous;
            range.Borders[XlBordersIndex.xlEdgeTop].Color = Color.Red;
            range.Borders[XlBordersIndex.xlEdgeBottom].LineStyle = X1LineStyle.xlDouble;
            range.Borders[XlBordersIndex.xlEdgeBottom].Color = Color.Chocolate;

            range.Borders[XlBordersIndex.xlEdgeLeft].LineStyle = X1LineStyle.xlDash;
            range.Borders[XlBordersIndex.xlEdgeLeft].Color = Color.Blue;

            range.Borders[XlBordersIndex.xlEdgeRight].LineStyle = X1LineStyle.xlDashDot;
            range.Borders[XlBordersIndex.xlEdgeRight].Color = Color.Green;
        }
    }
}
