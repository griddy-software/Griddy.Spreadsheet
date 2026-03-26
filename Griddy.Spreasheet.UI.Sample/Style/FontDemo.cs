namespace Griddy.Spreadsheet.UI.Sample;

internal class FontDemo: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        // Example 1: Red, bold, italic, underlined, large font with strike-through
        IRange A1 = worksheet.Cells["A1"];
        A1.Font.Color = Color.Red;
        A1.Font.Bold = true;
        A1.Font.Italic = true;
        A1.Font.Underline = true;
        A1.Font.Size = 20;
        A1.Font.Name = "华文行楷";
        A1.Font.StrikeThrough = true;
        A1.Value = "海阔天空";
        
        // Example 2: Blue, bold, larger size
        IRange A2 = worksheet.Cells["A2"];
        A2.Font.Color = Color.Blue;
        A2.Font.Bold = true;
        A2.Font.Size = 16;
        A2.Font.Name = "Arial";
        A2.Value = "Bold Blue Arial";
        
        // Example 3: Green, italic, medium size
        IRange A3 = worksheet.Cells["A3"];
        A3.Font.Color = Color.Green;
        A3.Font.Italic = true;
        A3.Font.Size = 14;
        A3.Font.Name = "Times New Roman";
        A3.Value = "Italic Green Times";
        
        // Example 4: Purple, underlined, small size
        IRange A4 = worksheet.Cells["A4"];
        A4.Font.Color = Color.Purple;
        A4.Font.Underline = true;
        A4.Font.Size = 10;
        A4.Font.Name = "Courier New";
        A4.Value = "Underlined Purple";
        
        // Example 5: Orange, bold italic, extra large
        IRange A5 = worksheet.Cells["A5"];
        A5.Font.Color = Color.Orange;
        A5.Font.Bold = true;
        A5.Font.Italic = true;
        A5.Font.Size = 24;
        A5.Font.Name = "Verdana";
        A5.Value = "Bold Italic Verdana";
        
        // Example 6: Black, strike-through, normal size
        IRange A6 = worksheet.Cells["A6"];
        A6.Font.Color = Color.Black;
        A6.Font.StrikeThrough = true;
        A6.Font.Size = 12;
        A6.Font.Name = "Calibri";
        A6.Value = "Strike-through Calibri";
        
        // Example 7: Magenta, superscript effect demonstration
        IRange A7 = worksheet.Cells["A7"];
        A7.Font.Color = Color.Magenta;
        A7.Font.Bold = true;
        A7.Font.Size = 11;
        A7.Font.Name = "Segoe UI";
        A7.Value = "Magenta Segoe UI";
        
        // Example 8: Cyan, normal weight, medium size
        IRange A8 = worksheet.Cells["A8"];
        A8.Font.Color = Color.Cyan;
        A8.Font.Size = 13;
        A8.Font.Name = "Georgia";
        A8.Value = "Cyan Georgia";
        
        // Example 9: Dark Gray, bold underline
        IRange A9 = worksheet.Cells["A9"];
        A9.Font.Color = Color.DarkGray;
        A9.Font.Bold = true;
        A9.Font.Underline = true;
        A9.Font.Size = 15;
        A9.Font.Name = "Tahoma";
        A9.Value = "Bold Underlined Tahoma";
        
        // Example 10: Brown, italic strike-through
        IRange A10 = worksheet.Cells["A10"];
        A10.Font.Color = Color.Brown;
        A10.Font.Italic = true;
        A10.Font.StrikeThrough = true;
        A10.Font.Size = 11;
        A10.Font.Name = "Impact";
        A10.Value = "Italic Strike Impact";

        worksheet.Cells["A1:A10"].AutoFit();
    }
}


internal class FontDemo1: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        IRange columnA = worksheet.Columns["A"];
        columnA.ColumnWidth = 60;
        columnA.Style = "Heading 1";
        columnA.Font.Color = Color.Red;
        columnA.Font.Bold = true;
        columnA.Font.Italic = true;
        columnA.Font.Size = 30;
        //columnA.Font.Underline = true;
        columnA.Font.StrikeThrough = true;
        worksheet.Cells["A1"].Value = "This is a red, bold, italic font";
        worksheet.Cells["A2"].Value = "This is a red, bold, italic font";
        worksheet.Cells["A1:A2"].AutoFit();
        //set last row
        worksheet.Cells[worksheet.MaxRowCount, 1].Value = "This is a red, bold, italic font";
    }
}
