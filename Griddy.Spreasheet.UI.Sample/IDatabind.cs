using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.UI.Sample
{
    internal interface IDatabind
    {
        IWorkbook Workbook { get; }
    }

    internal abstract class DatabindBase : IDatabind
    {
        public IWorkbook Workbook { get;  }

        public DatabindBase()
        {
            IWorkbook workbook = new Workbook();
            Workbook = workbook;
        }
        public abstract void InitializeFirstWorksheet(IWorksheet worksheet);
    }
}
