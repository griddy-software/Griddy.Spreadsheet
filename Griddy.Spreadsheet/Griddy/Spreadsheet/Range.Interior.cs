using System.Diagnostics;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Undo;

namespace Griddy.Spreadsheet;

public partial class Range
{
    private class InteriorPrivateProxy : IInterior
    {
        public static readonly Color DefaultColor = System.Drawing.Color.Empty;
        public static readonly XlPattern DefaultPattern = XlPattern.xlPatternNone;
        public static readonly float DefaultPatternTintAndShade = 1.0f;

        public Color? Color
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? rectStyle = localStyleModel.SearchPoint(columnIndex,rowIndex);
                if (rectStyle.HasValue)
                {
                    IStyle style = rectStyle.Value.data;
                    if (style.IncludePatterns)
                    {
                        return style.Interior.Color;
                    }
                }

                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    Debug.Assert(rectStyle1 != null);
                    string styleName = rectStyle1.Value.data;
                    IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                    if (style.IncludePatterns)
                    {
                        return style.Interior.Color;
                    }
                }

                return DefaultColor;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.InteriorColor,
                    value.Value,
                    presentationName: "Interior Color"));
            }
        }
        
        public XlPattern? Pattern
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? rectStyle = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (rectStyle.HasValue)
                {
                    IStyle style = rectStyle.Value.data;
                    if (style.IncludePatterns)
                    {
                        return style.Interior.Pattern;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    Debug.Assert(rectStyle1 != null);
                    string styleName = rectStyle1.Value.data;
                    IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                    if (style.IncludePatterns)
                    {
                        return style.Interior.Pattern;
                    }
                }
                return DefaultPattern;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.InteriorPattern,
                    value.Value,
                    presentationName: "Interior Pattern"));
            }
        }
        
        public Color? PatternColor
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? rectStyle = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (rectStyle.HasValue)
                {
                    IStyle style = rectStyle.Value.data;
                    if(style.IncludePatterns)
                    {
                        return style.Interior.PatternColor;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    Debug.Assert(rectStyle1 != null);
                    string styleName = rectStyle1.Value.data;
                    IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                    if (style.IncludePatterns)
                    {
                        return style.Interior.PatternColor;
                    }
                }
                return null;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.InteriorPatternColor,
                    value.Value,
                    presentationName: "Interior Pattern Color"));
            }
        }
        
        public float PatternTintAndShade
        {
            get
            {
                int rowIndex = Range.StartRow;
                int columnIndex = Range.StartColumn;
                NonOverlappingRectangleTree<IStyle> localStyleModel = WorksheetImpl.LocalStyleModel;
                (Rectangle rect, IStyle data)? rectStyle = localStyleModel.SearchPoint(columnIndex, rowIndex);
                if (rectStyle.HasValue)
                {
                    IStyle style = rectStyle.Value.data;
                    if (style.IncludePatterns)
                    {
                        return style.Interior.PatternTintAndShade;
                    }
                }
                {
                    NonOverlappingRectangleTree<string> styleModel = WorksheetImpl.StyleModel;
                    (Rectangle rect, string data)? rectStyle1 = styleModel.SearchPoint(columnIndex, rowIndex);
                    Debug.Assert(rectStyle1 != null);
                    string styleName = rectStyle1.Value.data;
                    IStyle style = this.RangeImpl.Workbook.Styles[styleName];
                    if (style.IncludePatterns)
                    {
                        return style.Interior.PatternTintAndShade;
                    }
                }
                return DefaultPatternTintAndShade;
            }
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                WorksheetImpl.ExecuteCommand(new ApplyRangeStylePropertyCommand(
                    WorksheetImpl,
                    this.Range.ToRectangle(),
                    RangeStyleProperty.InteriorPatternTintAndShade,
                    value,
                    presentationName: "Interior Pattern Tint"));
            }
        }
        
        private IRange Range { get; }
        private Range RangeImpl => (Range)Range;
        private IWorksheet Worksheet => Range.Worksheet;
        private Worksheet WorksheetImpl => (Worksheet)Worksheet;
        public static IInterior Create(IRange range) => new InteriorPrivateProxy(range);

        public InteriorPrivateProxy(IRange range)
        {
            Range = range;
        }

        public bool Equals(IInterior? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }
    }
}