namespace Griddy.Spreadsheet.UI.Sample;

internal class NumberFormatDemo: DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        // 基本数字格式
        worksheet.Cells["A1"].Value = "基本数字格式:";
        IRange A2 = worksheet.Cells["A2"];
        A2.NumberFormat = "0.00";
        A2.Value = 123.456;
        
        IRange A3 = worksheet.Cells["A3"];
        A3.NumberFormat = "#,##0.00";
        A3.Value = 1234.56;
        
        IRange A4 = worksheet.Cells["A4"];
        A4.NumberFormat = "0.000";
        A4.Value = 123.4;
        
        IRange A5 = worksheet.Cells["A5"];
        A5.NumberFormat = "0";
        A5.Value = 123.789;
        
        // 百分比格式
        worksheet.Cells["B1"].Value = "百分比格式:";
        IRange B2 = worksheet.Cells["B2"];
        B2.NumberFormat = "0.00%";
        B2.Value = 0.1234;
        
        IRange B3 = worksheet.Cells["B3"];
        B3.NumberFormat = "0%";
        B3.Value = 0.56;
        
        // 货币格式
        worksheet.Cells["C1"].Value = "货币格式:";
        IRange C2 = worksheet.Cells["C2"];
        C2.NumberFormat = "$#,##0.00";
        C2.Value = 1234.56;
        
        IRange C3 = worksheet.Cells["C3"];
        C3.NumberFormat = "\"$\"#,##0.00";
        C3.Value = -1234.56;
        
        IRange C4 = worksheet.Cells["C4"];
        C4.NumberFormat = "#,##0.00\" €\"";
        C4.Value = 2345.67;
        
        // 日期时间格式
        worksheet.Cells["D1"].Value = "日期时间格式:";
        IRange D2 = worksheet.Cells["D2"];
        D2.NumberFormat = "m/d/yyyy";
        D2.Value = DateTime.Now;
        
        IRange D3 = worksheet.Cells["D3"];
        D3.NumberFormat = "[$-x-sysdate]dddd, mmmm dd, yyyy";
        D3.Value = DateTime.Now;
        
        IRange D4 = worksheet.Cells["D4"];
        D4.NumberFormat = "mm/dd/yy";
        D4.Value = DateTime.Now;
        
        IRange D5 = worksheet.Cells["D5"];
        D5.NumberFormat = "h:mm AM/PM";
        D5.Value = DateTime.Now;
        
        IRange D6 = worksheet.Cells["D6"];
        D6.NumberFormat = "h:mm:ss";
        D6.Value = DateTime.Now;
        
        IRange D7 = worksheet.Cells["D7"];
        D7.NumberFormat = "m/d/yyyy h:mm";
        D7.Value = DateTime.Now;
        
        // 分数格式
        worksheet.Cells["E1"].Value = "分数格式:";
        IRange E2 = worksheet.Cells["E2"];
        E2.NumberFormat = "# ?/?";
        E2.Value = 1.25;
        
        IRange E3 = worksheet.Cells["E3"];
        E3.NumberFormat = "# ??/??";
        E3.Value = 1.33;
        
        // 科学计数法
        worksheet.Cells["F1"].Value = "科学计数法:";
        IRange F2 = worksheet.Cells["F2"];
        F2.NumberFormat = "0.00E+00";
        F2.Value = 12345.6;
        
        IRange F3 = worksheet.Cells["F3"];
        F3.NumberFormat = "##0.0E+0";
        F3.Value = 0.0000123;
        
        // 文本格式
        worksheet.Cells["G1"].Value = "文本格式:";
        IRange G2 = worksheet.Cells["G2"];
        G2.NumberFormat = "@";
        G2.Value = "文本数据";
        
        // 特殊格式
        worksheet.Cells["H1"].Value = "特殊格式:";
        IRange H2 = worksheet.Cells["H2"];
        H2.NumberFormat = "[RED]0.00";
        H2.Value = -123.45;
        
        IRange H3 = worksheet.Cells["H3"];
        H3.NumberFormat = "0.00_);[RED](0.00)";
        H3.Value = -987.65;
        
        // 条件格式
        worksheet.Cells["I1"].Value = "条件格式:";
        IRange I2 = worksheet.Cells["I2"];
        I2.NumberFormat = "[>=1000]0,000.00;[<1000]0.00";
        I2.Value = 1234.56;
        
        IRange I3 = worksheet.Cells["I3"];
        I3.NumberFormat = "[>=1000]0,000.00;[<1000]0.00";
        I3.Value = 999.99;
        
        worksheet.Cells["A1:I4"].AutoFit();
    }
}