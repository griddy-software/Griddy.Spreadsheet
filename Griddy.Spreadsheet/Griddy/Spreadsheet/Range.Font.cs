using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Undo;

namespace Griddy.Spreadsheet;

public partial class Range
{
    private class FontPrivateProxy : IFont
    {
        public static readonly string DefaultFontName = "Arial";
        public static readonly System.Drawing.Color DefaultFontColor = System.Drawing.Color.Black;
        public static readonly float DefaultFontSize = 11.0f;

        public string? Name
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Name;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Name;
                        }
                    }
                }
                return DefaultFontName;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.FontName,
                    value,
                    presentationName: "Font Name"));

            }
        }
        public Color? Color
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Color;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Color;
                        }
                    }
                }
                return DefaultFontColor;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.FontColor,
                    value.Value,
                    presentationName: "Font Color"));
            }
        }
        public bool? Bold
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Bold;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Bold;
                        }
                    }
                }
                return false;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyFontStyleCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    FontStyleFlag.Bold,
                    value.Value,
                    presentationName: "Bold"));
            }
        }
        public bool? Italic
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Italic;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Italic;
                        }
                    }
                }
                return false;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyFontStyleCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    FontStyleFlag.Italic,
                    value.Value,
                    presentationName: "Italic"));
            }
        }
        public bool? Underline
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Underline;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Underline;
                        }
                    }
                }
                return false;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyFontStyleCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    FontStyleFlag.Underline,
                    value.Value,
                    presentationName: "Underline"));
            }
        }
        public bool? Superscript { get; set; }
        public bool? Subscript { get; set; }
        public bool? StrikeThrough
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.StrikeThrough;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.StrikeThrough;
                        }
                    }
                }
                return false;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyFontStyleCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    FontStyleFlag.StrikeThrough,
                    value.Value,
                    presentationName: "StrikeThrough"));
            }
        }
        public float? Size
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? styleValue = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (styleValue.HasValue)
                {
                    IStyle style = styleValue.Value.data;
                    if (style.IncludeFont)
                    {
                        return style.Font.Size;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? styleValue1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    if (styleValue1.HasValue)
                    {
                        string styleName = styleValue1.Value.data;
                        IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                        if (style.IncludeFont)
                        {
                            return style.Font.Size;
                        }
                    }
                }
                return DefaultFontSize;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.FontSize,
                    value.Value,
                    presentationName: "Font Size"));
            }
        }
        private IRange Range;
        private Range RangeImpl => (Range)Range;
        private IWorksheet Worksheet => Range.Worksheet;
        private Worksheet WorksheetImpl => (Worksheet)Worksheet;
        public static IFont Create(IRange range) => new FontPrivateProxy(range);

        public FontPrivateProxy(IRange range)
        {
            Range = range;
        }
        public bool Equals(IFont? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }
    }
}