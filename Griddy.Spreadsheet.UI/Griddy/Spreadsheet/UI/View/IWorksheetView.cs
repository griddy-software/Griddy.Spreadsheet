namespace Griddy.Spreadsheet.View;

internal interface IWorksheetView : IEquatable<IWorksheetView>
{
    IWorksheet Worksheet { get; }
    int Height { get; }
    int Width { get; }
    int FirstVisibleRow { get; internal set; }
    int FirstVisibleColumn { get; internal set; }
    int LastVisibleRow { get; internal set; }
    int LastVisibleColumn { get; internal set; }

    int FirstVisibleRowScrollTop { get; internal set; }
    int FirstVisibleColumnScrollLeft { get; internal set; }
    int LastVisibleRowScrollBottom { get; internal set; }
    int LastVisibleColumnScrollRight { get; internal set; }

    void Paint(Rectangle viewBounds, ViewContext viewContext);
    void RefreshView();
}