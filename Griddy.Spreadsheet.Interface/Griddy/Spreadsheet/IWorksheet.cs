namespace Griddy.Spreadsheet
{
    public interface IWorksheet : IEquatable<IWorksheet>, IDisposable
    {
        IWorksheetCollection WorksheetCollection { get; }
        IWorksheetSettings Settings { get; }
        int MaxRowCount { get; }
        int MaxColumnCount { get; }
        string Name { get; set; }
        IRange Cells { get; }
        IRange Rows { get; }
        IRange Columns { get; }
        IRange Range(string addr);
        IRange UsedRange { get; }
        IHyperlinks Hyperlinks { get; }
        float Zoom { get; set; }
        INamedRanges NamedRanges { get; }
        bool EnableCalculation { get; set; }
        void Activate();
        void SaveAs(string fileName, XlFileFormat fileFormat);

        interface IWorksheetSettings
        {
            bool ShowRowHeader { get; set; }
            bool ShowColumnHeader { get; set; }
            bool VerticalGridLine { get; set; }
            bool HorizontalGridLine { get; set; }
            short DefaultRowHeight { get; set; }
            short DefaultColumnWidth { get; set; }
            int DefaultRowHeaderWidth { get; set; }
            int DefaultColumnHeaderHeight { get; set; }
            int MaxRowHeight { get; set; }
            int MaxColumnWidth { get; set; }
        }
        
        event EventHandler<ColumnWidthEventArgs>? ColumnWidthChanged;

        event EventHandler<RowHeightEventArgs>? RowHeightChanged;
        public event EventHandler<ZoomEventArgs>? ZoomChanged;
    }
}