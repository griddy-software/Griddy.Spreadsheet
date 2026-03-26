using Griddy.Spreadsheet;

namespace Griddy.Interface.Sample;

public class WorkbookSample
{
    public void Run()
    {
        IWorkbook workbook = null;
        workbook.Styles["MyStyle"].Delete();
        workbook.Styles[0].Delete();
        IStyles styles = workbook.Styles;
    }
}