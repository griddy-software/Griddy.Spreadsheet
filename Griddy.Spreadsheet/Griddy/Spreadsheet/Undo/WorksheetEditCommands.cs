using System.Collections.Generic;
using System.Drawing;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Undo;

internal static class WorksheetEditCommands
{
    internal static CellSnapshot CaptureCell(Worksheet ws, int row, int col)
    {
        string? formula = ws.FormulaSheetModel.GetValue(row, col);
        object? value = ws.ValueSheetModel.GetValue(row, col);
        string? text = ws.TextSheetModel.GetValue(row, col);
        return new CellSnapshot(formula, value, text);
    }

    internal static void ApplyCell(Worksheet ws, int row, int col, CellSnapshot snapshot)
    {
        if (snapshot.Formula is null)
            ws.FormulaSheetModel.DeleteValue(row, col);
        else
            ws.FormulaSheetModel.SetValue(row, col, snapshot.Formula);

        if (snapshot.Value is null)
            ws.ValueSheetModel.DeleteValue(row, col);
        else
            ws.ValueSheetModel.SetValue(row, col, snapshot.Value);

        if (snapshot.Text is null)
            ws.TextSheetModel.DeleteValue(row, col);
        else
            ws.TextSheetModel.SetValue(row, col, snapshot.Text);
    }

    internal static void SetCellValue(Worksheet ws, int row, int col, object? value)
    {
        // Setting value clears formula for that cell.
        ws.FormulaSheetModel.DeleteValue(row, col);

        if (value is null)
        {
            ws.ValueSheetModel.DeleteValue(row, col);
            ws.TextSheetModel.DeleteValue(row, col);
            return;
        }

        ws.ValueSheetModel.SetValue(row, col, value);

        // Rich/markdown types use dedicated CellViews. If we store ToString() in the text model,
        // Range.Text is non-null; AutoFit and PaintCell would treat the cell as plain string.
        if (value is MarkdownValue or RichString || IsSimpleRichStringValue(value))
        {
            ws.TextSheetModel.DeleteValue(row, col);
        }
        else
        {
            ws.TextSheetModel.SetValue(row, col, value.ToString() ?? string.Empty);
        }
    }

    /// <summary>SimpleRichString lives in the global namespace of Griddy.Spreadsheet.SimpleRichTextBox; match by name to avoid cross-assembly global:: resolution issues.</summary>
    private static bool IsSimpleRichStringValue(object value) =>
        value.GetType().Name == "SimpleRichString";

    internal static void ClearCellContents(Worksheet ws, int row, int col)
    {
        ws.FormulaSheetModel.DeleteValue(row, col);
        ws.ValueSheetModel.DeleteValue(row, col);
        ws.TextSheetModel.DeleteValue(row, col);
    }
}

/// <summary>
/// Specifies which font style flag to change.
/// </summary>
internal enum FontStyleFlag
{
    Bold,
    Italic,
    Underline,
    StrikeThrough
}

/// <summary>
/// Applies a single font style flag (e.g. Bold/Italic) to a rectangular range, with undo support.
/// </summary>
internal sealed class ApplyFontStyleCommand : IUndoableCommand
{
    private static readonly string DefaultFontName = "Arial";
    private static readonly Color DefaultFontColor = Color.Black;
    private const float DefaultFontSize = 11.0f;

    private readonly Worksheet _ws;
    private readonly Rectangle _rect;
    private readonly FontStyleFlag _flag;
    private readonly bool _value;
    private readonly string _presentationName;

    private List<(Rectangle Rect, IStyle Data)>? _before;

    /// <summary>
    /// Creates a command that applies a font flag to the specified rectangle.
    /// </summary>
    public ApplyFontStyleCommand(Worksheet ws, Rectangle rect, FontStyleFlag flag, bool value,
        string? presentationName = null)
    {
        _ws = ws;
        _rect = rect;
        _flag = flag;
        _value = value;
        _presentationName = presentationName ?? $"Set {flag}";
    }

    /// <inheritdoc />
    public string PresentationName => _presentationName;

    /// <inheritdoc />
    public void Execute()
    {
        // Capture only once so Redo reuses the same "before" snapshot.
        _before ??= CaptureOverlappingStyles();

        var localStyleModel = _ws.LocalStyleModel;
        int rowIndex = _rect.Y;
        int columnIndex = _rect.X;

        // Follow the existing behavior in Range.Font: look at the style of the top-left cell,
        // then insert a style covering the whole rectangle.
        var styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);

        IStyle style;
        IFont font;

        if (styleValue.HasValue)
        {
            style = (IStyle)styleValue.Value.Data.Clone();
            font = style.Font;
        }
        else
        {
            style = global::Griddy.Spreadsheet.Style.CreateStyleWithIncludeFalse();
            font = new Font
            {
                Name = DefaultFontName,
                Color = DefaultFontColor,
                Size = DefaultFontSize,
                Bold = false,
                Italic = false,
                Underline = false,
                Superscript = false,
                Subscript = false,
                StrikeThrough = false
            };
            style.Font = font;
        }

        switch (_flag)
        {
            case FontStyleFlag.Bold:
                font.Bold = _value;
                break;
            case FontStyleFlag.Italic:
                font.Italic = _value;
                break;
            case FontStyleFlag.Underline:
                font.Underline = _value;
                break;
            case FontStyleFlag.StrikeThrough:
                font.StrikeThrough = _value;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        style.IncludeFont = true;
        localStyleModel.Insert(_rect, style);
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (_before is null)
            return;

        var localStyleModel = _ws.LocalStyleModel;

        // Remove anything applied in the target region.
        localStyleModel.Delete(_rect);

        // Remove remnants of previously-overlapping rectangles, then restore them exactly.
        foreach (var (r, _) in _before)
            localStyleModel.Delete(r);

        foreach (var (r, s) in _before)
            localStyleModel.Insert(r, (IStyle)s.Clone());
    }

    private List<(Rectangle Rect, IStyle Data)> CaptureOverlappingStyles()
    {
        var results = new List<(Rectangle, IStyle)>();
        var localStyleModel = _ws.LocalStyleModel;
        var overlaps = localStyleModel.Search(_rect);
        foreach (var (r, s) in overlaps)
            results.Add((r, (IStyle)s.Clone()));
        return results;
    }
}

/// <summary>
/// Specifies which style property to change on a range.
/// </summary>
internal enum RangeStyleProperty
{
    FontName,
    FontSize,
    FontColor,

    InteriorColor,
    InteriorPattern,
    InteriorPatternColor,
    InteriorPatternTintAndShade,

    NumberFormat,
    HorizontalAlignment,
    VerticalAlignment
}

/// <summary>
/// Applies a single style property to a rectangular range, with undo support.
/// This command writes to the worksheet's <c>LocalStyleModel</c>.
/// </summary>
internal sealed class ApplyRangeStylePropertyCommand : IUndoableCommand
{
    private static readonly string DefaultFontName = "Arial";
    private static readonly Color DefaultFontColor = Color.Black;
    private const float DefaultFontSize = 11.0f;

    private static readonly Color DefaultInteriorColor = Color.White;
    private static readonly Color DefaultInteriorPatternColor = Color.Black;
    private const XlPattern DefaultInteriorPattern = XlPattern.xlPatternNone;
    private const float DefaultInteriorPatternTintAndShade = 1.0f;

    private readonly Worksheet _ws;
    private readonly Rectangle _rect;
    private readonly RangeStyleProperty _property;
    private readonly object _value;
    private readonly string _presentationName;

    private List<(Rectangle Rect, IStyle Data)>? _before;

    /// <summary>
    /// Creates a command that applies a style property to the specified rectangle.
    /// </summary>
    public ApplyRangeStylePropertyCommand(
        Worksheet ws,
        Rectangle rect,
        RangeStyleProperty property,
        object value,
        string? presentationName = null)
    {
        _ws = ws;
        _rect = rect;
        _property = property;
        _value = value;
        _presentationName = presentationName ?? $"Set {property}";
    }

    /// <inheritdoc />
    public string PresentationName => _presentationName;

    /// <inheritdoc />
    public void Execute()
    {
        _before ??= CaptureOverlappingStyles();

        var localStyleModel = _ws.LocalStyleModel;
        int rowIndex = _rect.Y;
        int columnIndex = _rect.X;
        var styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);

        IStyle style;
        if (styleValue.HasValue)
            style = (IStyle)styleValue.Value.Data.Clone();
        else
            style = global::Griddy.Spreadsheet.Style.CreateStyleWithIncludeFalse();

        ApplyProperty(style);
        localStyleModel.Insert(_rect, style);
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (_before is null)
            return;

        var localStyleModel = _ws.LocalStyleModel;
        localStyleModel.Delete(_rect);
        foreach (var (r, _) in _before)
            localStyleModel.Delete(r);
        foreach (var (r, s) in _before)
            localStyleModel.Insert(r, (IStyle)s.Clone());
    }

    private void ApplyProperty(IStyle style)
    {
        switch (_property)
        {
            case RangeStyleProperty.FontName:
            {
                string name = (string)_value;
                EnsureFont(style).Name = name;
                style.IncludeFont = true;
                break;
            }
            case RangeStyleProperty.FontSize:
            {
                float size = (float)_value;
                EnsureFont(style).Size = size;
                style.IncludeFont = true;
                break;
            }
            case RangeStyleProperty.FontColor:
            {
                Color color = (Color)_value;
                EnsureFont(style).Color = color;
                style.IncludeFont = true;
                break;
            }
            case RangeStyleProperty.InteriorColor:
            {
                Color color = (Color)_value;
                EnsureInterior(style).Color = color;
                style.IncludePatterns = true;
                break;
            }
            case RangeStyleProperty.InteriorPattern:
            {
                XlPattern pattern = (XlPattern)_value;
                EnsureInterior(style).Pattern = pattern;
                style.IncludePatterns = true;
                break;
            }
            case RangeStyleProperty.InteriorPatternColor:
            {
                Color color = (Color)_value;
                EnsureInterior(style).PatternColor = color;
                style.IncludePatterns = true;
                break;
            }
            case RangeStyleProperty.InteriorPatternTintAndShade:
            {
                float v = (float)_value;
                EnsureInterior(style).PatternTintAndShade = v;
                style.IncludePatterns = true;
                break;
            }
            case RangeStyleProperty.NumberFormat:
            {
                string fmt = (string)_value;
                style.NumberFormat = fmt;
                style.IncludeNumber = true;
                break;
            }
            case RangeStyleProperty.HorizontalAlignment:
            {
                XlHAlign a = (XlHAlign)_value;
                style.HorizontalAlignment = a;
                style.IncludeAlignment = true;
                break;
            }
            case RangeStyleProperty.VerticalAlignment:
            {
                XlVAlign a = (XlVAlign)_value;
                style.VerticalAlignment = a;
                style.IncludeAlignment = true;
                break;
            }
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private static IFont EnsureFont(IStyle style)
    {
        IFont font = style.Font;
        // Ensure defaults exist (some code paths create style with Include false).
        font.Name ??= DefaultFontName;
        font.Color ??= DefaultFontColor;
        font.Size ??= DefaultFontSize;
        font.Bold ??= false;
        font.Italic ??= false;
        font.Underline ??= false;
        font.Superscript ??= false;
        font.Subscript ??= false;
        font.StrikeThrough ??= false;
        style.Font = font;
        return font;
    }

    private static IInterior EnsureInterior(IStyle style)
    {
        IInterior interior = style.Interior;
        interior.Color ??= DefaultInteriorColor;
        interior.Pattern ??= DefaultInteriorPattern;
        interior.PatternColor ??= DefaultInteriorPatternColor;
        interior.PatternTintAndShade = DefaultInteriorPatternTintAndShade;
        style.Interior = interior;
        return interior;
    }

    private List<(Rectangle Rect, IStyle Data)> CaptureOverlappingStyles()
    {
        var results = new List<(Rectangle, IStyle)>();
        var overlaps = _ws.LocalStyleModel.Search(_rect);
        foreach (var (r, s) in overlaps)
            results.Add((r, (IStyle)s.Clone()));
        return results;
    }
}

/// <summary>
/// Applies borders for a range/index and supports undo by snapshotting border strip intervals.
/// </summary>
internal sealed class ApplyBordersCommand : IUndoableCommand
{
    private readonly Worksheet _ws;
    private readonly IRange _range;
    private readonly XlBordersIndex _index;
    private readonly Border _border;
    private readonly string _presentationName;

    private List<BorderStripSnapshot>? _before;

    public ApplyBordersCommand(Worksheet ws, IRange range, XlBordersIndex index, IBorder border,
        string? presentationName = null)
    {
        _ws = ws;
        _range = range;
        _index = index;
        _border = new Border
        {
            Color = border.Color,
            LineStyle = border.LineStyle,
            Weight = border.Weight
        };
        _presentationName = presentationName ?? "Set Border";
    }

    public string PresentationName => _presentationName;

    public void Execute()
    {
        _before ??= CaptureBorderState();

        // Apply new border (same behavior as existing BordersProxy setter, but centralized here).
        List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(_ws, _range, _index);
        foreach (var address in addresses)
        {
            IBorderStripModel? model = address.Type switch
            {
                BorderStripType.Row => _ws.RowBorderStripModel,
                BorderStripType.Column => _ws.ColumnBorderStripModel,
                _ => null
            };
            if (model is null) continue;

            var intervals = model.GetBorderIntervals(address.StartIndex, address.EndIndex);
            if (intervals.Count > 0)
            {
                foreach (var interval in intervals)
                {
                    IBorder b = interval.Value;
                    b.Color = _border.Color;
                    b.LineStyle = _border.LineStyle;
                    b.Weight = _border.Weight;
                    model.SetBorder(interval.Start, interval.End, b);
                }
            }
            else
            {
                model.SetBorder(address.StartIndex, address.EndIndex, new Border
                {
                    Color = _border.Color,
                    LineStyle = _border.LineStyle,
                    Weight = _border.Weight
                });
            }
        }
    }

    public void Undo()
    {
        if (_before is null)
            return;

        // Clear current borders in the affected ranges then restore snapshots.
        foreach (var snap in _before)
        {
            snap.Model.RemoveBorder(snap.StartIndex, snap.EndIndex);
            foreach (var (start, end, border) in snap.Intervals)
                snap.Model.SetBorder(start, end, border);
        }
    }

    private List<BorderStripSnapshot> CaptureBorderState()
    {
        var snaps = new List<BorderStripSnapshot>();
        List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(_ws, _range, _index);

        foreach (var address in addresses)
        {
            IBorderStripModel? model = address.Type switch
            {
                BorderStripType.Row => _ws.RowBorderStripModel,
                BorderStripType.Column => _ws.ColumnBorderStripModel,
                _ => null
            };
            if (model is null) continue;

            var intervals = model.GetBorderIntervals(address.StartIndex, address.EndIndex);
            var copied = new List<(ulong start, ulong end, IBorder border)>();
            foreach (var interval in intervals)
            {
                var b = interval.Value;
                copied.Add((interval.Start, interval.End, new Border
                {
                    Color = b.Color,
                    LineStyle = b.LineStyle,
                    Weight = b.Weight
                }));
            }
            snaps.Add(new BorderStripSnapshot(model, address.StartIndex, address.EndIndex, copied));
        }

        return snaps;
    }

    private sealed record BorderStripSnapshot(
        IBorderStripModel Model,
        ulong StartIndex,
        ulong EndIndex,
        List<(ulong Start, ulong End, IBorder Border)> Intervals);
}

internal sealed class SetRangeValueCommand : IUndoableCommand
{
    private readonly Worksheet _ws;
    private readonly int _sr, _sc, _er, _ec;
    private readonly object? _newValue;
    private readonly Dictionary<(int row, int col), CellSnapshot> _before = new();

    public string PresentationName { get; }

    public SetRangeValueCommand(Worksheet ws, int startRow, int startCol, int endRow, int endCol, object? newValue,
        string presentationName = "Set Value")
    {
        _ws = ws;
        _sr = startRow;
        _sc = startCol;
        _er = endRow;
        _ec = endCol;
        _newValue = newValue;
        PresentationName = presentationName;
    }

    public void Execute()
    {
        for (int r = _sr; r <= _er; r++)
        for (int c = _sc; c <= _ec; c++)
        {
            var key = (r, c);
            if (!_before.ContainsKey(key))
                _before[key] = WorksheetEditCommands.CaptureCell(_ws, r, c);
            WorksheetEditCommands.SetCellValue(_ws, r, c, _newValue);
        }
    }

    public void Undo()
    {
        foreach (var kvp in _before)
            WorksheetEditCommands.ApplyCell(_ws, kvp.Key.row, kvp.Key.col, kvp.Value);
    }
}

internal sealed class ClearContentsCommand : IUndoableCommand
{
    private readonly Worksheet _ws;
    private readonly int _sr, _sc, _er, _ec;
    private readonly Dictionary<(int row, int col), CellSnapshot> _before = new();

    public string PresentationName { get; }

    public ClearContentsCommand(Worksheet ws, int startRow, int startCol, int endRow, int endCol,
        string presentationName = "Clear Contents")
    {
        _ws = ws;
        _sr = startRow;
        _sc = startCol;
        _er = endRow;
        _ec = endCol;
        PresentationName = presentationName;
    }

    public void Execute()
    {
        for (int r = _sr; r <= _er; r++)
        for (int c = _sc; c <= _ec; c++)
        {
            var snap = WorksheetEditCommands.CaptureCell(_ws, r, c);
            if (snap.Formula is not null || snap.Value is not null || snap.Text is not null)
                _before[(r, c)] = snap;
            WorksheetEditCommands.ClearCellContents(_ws, r, c);
        }
    }

    public void Undo()
    {
        foreach (var kvp in _before)
            WorksheetEditCommands.ApplyCell(_ws, kvp.Key.row, kvp.Key.col, kvp.Value);
    }
}

internal sealed class MergeCellsCommand : IUndoableCommand
{
    private readonly Worksheet _ws;
    private readonly int _sr, _sc, _er, _ec;
    private readonly bool _across;

    private List<(int sr, int sc, int er, int ec)>? _overlapped;
    private (int sr, int sc, int er, int ec)? _merged;

    public string PresentationName { get; }

    public MergeCellsCommand(Worksheet ws, int startRow, int startCol, int endRow, int endCol, bool across,
        string presentationName = "Merge Cells")
    {
        _ws = ws;
        _sr = startRow;
        _sc = startCol;
        _er = endRow;
        _ec = endCol;
        _across = across;
        PresentationName = presentationName;
    }

    public void Execute()
    {
        // across == true means merge each row independently (Excel: Merge Across).
        if (_across)
        {
            _overlapped ??= new List<(int, int, int, int)>();
            _merged ??= (_sr, _sc, _er, _ec); // treat as "executed"

            for (int r = _sr; r <= _er; r++)
            {
                var overlaps = _ws.MergedCellsModel.GetMergedCell(r, _sc, r, _ec);
                foreach (var rng in overlaps)
                    _overlapped.Add((rng.StartRow, rng.StartColumn, rng.EndRow, rng.EndColumn));
                _ws.MergedCellsModel.Merge(r, _sc, r, _ec);
            }

            return;
        }

        _overlapped ??= new List<(int, int, int, int)>();
        var existing = _ws.MergedCellsModel.GetMergedCell(_sr, _sc, _er, _ec);
        foreach (var rng in existing)
            _overlapped.Add((rng.StartRow, rng.StartColumn, rng.EndRow, rng.EndColumn));

        _ws.MergedCellsModel.Merge(_sr, _sc, _er, _ec);
        _merged = (_sr, _sc, _er, _ec);
    }

    public void Undo()
    {
        if (_merged is { } merged)
        {
            // Remove merges that were created by Execute.
            if (_across)
            {
                for (int r = merged.sr; r <= merged.er; r++)
                    _ws.MergedCellsModel.UnMerge(r, merged.sc);
            }
            else
            {
                _ws.MergedCellsModel.UnMerge(merged.sr, merged.sc);
            }
        }

        if (_overlapped is null)
            return;

        // Restore previous merges.
        foreach (var (sr, sc, er, ec) in _overlapped)
            _ws.MergedCellsModel.Merge(sr, sc, er, ec);
    }
}

internal sealed class UnmergeCellsCommand : IUndoableCommand
{
    private readonly Worksheet _ws;
    private readonly int _row, _col;
    private (int sr, int sc, int er, int ec)? _before;

    public string PresentationName { get; }

    public UnmergeCellsCommand(Worksheet ws, int row, int col, string presentationName = "Unmerge Cells")
    {
        _ws = ws;
        _row = row;
        _col = col;
        PresentationName = presentationName;
    }

    public void Execute()
    {
        var merged = _ws.MergedCellsModel.GetMergedCell(_row, _col);
        if (merged is null)
            return;

        _before ??= (merged.StartRow, merged.StartColumn, merged.EndRow, merged.EndColumn);
        _ws.MergedCellsModel.UnMerge(_row, _col);
    }

    public void Undo()
    {
        if (_before is not { } b)
            return;
        _ws.MergedCellsModel.Merge(b.sr, b.sc, b.er, b.ec);
    }
}

