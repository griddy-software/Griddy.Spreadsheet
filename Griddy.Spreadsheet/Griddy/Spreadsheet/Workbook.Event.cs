namespace Griddy.Spreadsheet;

public partial class Workbook
{

     public event EventHandler<WorksheetEventArgs>? WorksheetChanged;
     public class WorksheetEventArgs : EventArgs
     {
        public IWorksheet Worksheet { get; }
        public WorksheetEventArgs(IWorksheet worksheet)
        {
            Worksheet = worksheet;
        }
        
        public override string ToString()
        {
            return $"Worksheet: {Worksheet.Name}";
        }
     }
}