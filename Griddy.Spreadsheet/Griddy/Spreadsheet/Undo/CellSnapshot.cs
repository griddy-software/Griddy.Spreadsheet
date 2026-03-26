namespace Griddy.Spreadsheet.Undo;

internal readonly record struct CellSnapshot(string? Formula, object? Value, string? Text);

