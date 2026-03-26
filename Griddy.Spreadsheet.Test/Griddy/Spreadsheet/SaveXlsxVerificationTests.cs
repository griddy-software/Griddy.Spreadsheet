using System.IO.Compression;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public sealed class SaveXlsxVerificationTests
{
    [Test]
    public void SaveAs_xlsx_writes_sheet_data_and_styles()
    {
        var wb = new Workbook();
        var ws = (Worksheet)wb.ActiveWorksheet;
        ws.Cells[1, 1].Value = "SaveVerify";
        ws.Cells[2, 2].Value = 3.14;

        string path = Path.Combine(Path.GetTempPath(), "griddy_save_verify_" + Guid.NewGuid().ToString("N") + ".xlsx");
        try
        {
            wb.SaveAs(path, XlFileFormat.xlOpenXMLWorkbook);
            Assert.That(File.Exists(path), Is.True);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(1500));

            using var zip = ZipFile.OpenRead(path);
            var names = zip.Entries.Select(e => e.FullName.Replace('\\', '/')).ToHashSet();
            Assert.That(names, Does.Contain("xl/workbook.xml"));
            Assert.That(names, Does.Contain("xl/styles.xml"));
            Assert.That(names, Does.Contain("xl/worksheets/sheet1.xml"));

            var sheetEntry = zip.GetEntry("xl/worksheets/sheet1.xml")
                               ?? throw new InvalidOperationException("sheet1.xml missing");
            using var sr = new StreamReader(sheetEntry.Open());
            string sheetXml = sr.ReadToEnd();
            Assert.That(sheetXml, Does.Contain("t=\"s\""));
            Assert.That(sheetXml, Does.Contain("<v>0</v>"));

            var sst = zip.GetEntry("xl/sharedStrings.xml")
                      ?? throw new InvalidOperationException("sharedStrings.xml missing");
            using var sstR = new StreamReader(sst.Open());
            Assert.That(sstR.ReadToEnd(), Does.Contain("SaveVerify"));
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
