using Griddy.Spreadsheet;
using System.Diagnostics;
using Font = Griddy.Spreadsheet.Font;

namespace Griddy.Sample;

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();
        Initialize();
    }

    void Initialize()
    {
        IWorkbook workbook = new Workbook();
        IWorksheet sheet = workbook.Worksheets[0];
        // sheet.Name = "海阔天空1";
        // sheet.Cells["A1"].Value = "1";
        // // sheet.Cells["A1"].Style = "Good";
        // sheet.Cells["A2"].Value = 2;
        // sheet.Cells["A2"].Style = "Calculation";
        // sheet.Cells["A2"].VerticalAlignment = XlVAlign.xlVAlignCenter;
        // sheet.Cells["A2"].HorizontalAlignment = XlHAlign.xlHAlignCenter;
        // 创建富文本
        var richText = new RichText()
            .AddRun("大地", new Font() { Size = 50, Bold = true })
            .AddRun("这是", color: Color.Black) // 黑色文本
            .AddRun("粗体", bold: true, color: Color.Red) // 红色粗体
            .AddRun("文本", color: Color.Blue, underline: true); // 蓝色下划线


// 设置到单元格
        // sheet.Cells["A1"].Value = richText;

        // sheet.Cells["A1"].Borders.Color = Color.Red;
        //
        // sheet.Cells["C1"].Value = 123.456;
        // sheet.Cells["C1"].NumberFormat = "$#,##0.00_);[Red]($#,##0.00)";
        //
        // sheet.Cells["A2"].Value = 123;
        // sheet.Cells["A2"].NumberFormat = "yyyy-mm-dd";
        //
        // sheet.Cells["A3"].Formula = "=A2+1";
        //
        //
        // sheet.Cells["A4"].Formula = "=RAND()";

        // sheet.Columns["E:F"].Merge();
        // sheet.Columns["E:F"].ColumnWidth = 30;
        // sheet.Rows["2:5"].RowHeight = 140;
        //sheet.Cells["A1"].Borders.Color = Color.Red;
        //sheet.Cells["A1:D1048576"].Merge();
        //sheet.Cells["E1:F5"].Merge();
        // sheet.Columns["E:F"].Merge();

        // this.Text=sheet.Columns["E:F"].MergeCells?"true":"false";

        // for (int i = 0; i < workbook.Styles.Count; i++)
        // {
        //     sheet.Cells["A" + (i + 1)].Value = workbook.Styles[i]!.Name;
        // }

        // sheet.Cells["A1"].Hyperlinks.Add(sheet.Cells["A1:F10"], "http://www.baidu.com");
        // sheet.Hyperlinks.Add(sheet.Cells["A1:F10"], "http://www.baidu.com");

        sheet.Cells["A1"].Value = 2021;
        sheet.Cells["A1"].NumberFormat = "yyyy-mm-dd";
        
        // workbook.SaveAs("aaa", XlFileFormat.xlOpenXMLWorkbook);
    }

    void InitializeStyle()
    {
        IWorkbook workbook = new Workbook();
        
        
        // workbook.Styles.Add(new Style(){} );
    }
}