namespace Griddy.Spreadsheet;

public partial class Workbook
{
    internal InteriorTable InteriorTable = new(Consts.MaxFillCount);
    internal FontTable FontTable = new(1024);
    internal BordersTable BordersTable = new(Consts.MaxBorderStyleCount);
    
    internal ElementTable<string> NumberFormatTable = new(int.MaxValue);
}