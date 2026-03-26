using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet;

public class Style : IStyle
{

    #region Properties

    public string Name { get; internal set; }

    // Alignment
    public XlHAlign HorizontalAlignment { get; set; } = XlHAlign.xlHAlignGeneral;
    public XlVAlign VerticalAlignment { get; set; } = XlVAlign.xlVAlignBottom;

    public bool Locked { get; set; } = false;
    public short IndentLevel { get; set; } = 0;

    public XlOrientation Orientation { get; set; } = XlOrientation.xlHorizontal;

    // Format
    public string NumberFormat
    {
        get => _numberFormat;
        set => _numberFormat = value;
    }

    internal INumberFormat? NumberFormatOjb { get; set; }
    internal FormatProviderFactory.FormatType? FormatType { get; }

    private IFont _font;

    public IFont Font
    {
        get
        {
            _font ??= new Font();
            return _font;
        }
        set { _font = value; }
    }

    private IBorders? _borders;

    public IBorders Borders
    {
        get
        {
            _borders ??= new Borders();
            return _borders;
        }
        set { _borders = value; }
    }

    private string _numberFormat;

    private IInterior? _interior;

    public IInterior Interior
    {
        get
        {
            _interior ??= new Interior();

            return _interior;
        }
        set { _interior = value; }
    }
    public bool WrapText { get; set; } = false;
    public bool ShrinkToFit { get; set; } = false;
    public bool IncludeAlignment { get; set; } = true;
    public bool IncludeBorder { get; set; } = true;
    public bool IncludeFont { get; set; } = true;
    public bool IncludeNumber { get; set; } = true;
    public bool IncludePatterns { get; set; } = true;
    public bool IncludeProtection { get; set; } = true;
    #endregion

    internal IStyles? Styles { get; set; }

    internal Style()
    {
    }

    public Style(string name)
    {

        this.Name = name;
    }

    #region Methods

    public void Delete()
    {
        Styles?.Remove(this);
    }

    #region IEquatable

    public bool Equals(IStyle? other)
    {
        return other is Style style && Equals(style);
    }

    #endregion

    #region overrides

    public bool Equals(Style? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Name == other.Name;
        //&&
        //       HorizontalAlignment == other.HorizontalAlignment &&
        //       VerticalAlignment == other.VerticalAlignment &&
        //       IndentLevel == other.IndentLevel &&
        //       Equals(NumberFormat, other.NumberFormat) &&
        //       Equals(Font, other.Font) &&
        //       Equals(Borders, other.Borders) &&
        //       Equals(Interior, other.Interior);
    }

    public override bool Equals(object? obj)
    {
        return obj is Style style && Equals(style);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            Name,
            HorizontalAlignment,
            VerticalAlignment,
            IndentLevel,
            NumberFormat,
            Font,
            Borders,
            Interior);
    }

    #endregion

    #endregion

    public object Clone() => DeepCopy();

    private IStyle DeepCopy()
    {
        return new Style(Name)
        {
            HorizontalAlignment = HorizontalAlignment,
            VerticalAlignment = VerticalAlignment,
            IndentLevel = IndentLevel,
            NumberFormat = NumberFormat,
            Font = (IFont)Font.Clone(),
            Borders = (IBorders)Borders.Clone(),
            Interior = (IInterior)Interior.Clone(),

        };
    }

    public static IStyle CreateStyleWithIncludeFalse()
    {
        return new Style
        {
            IncludeAlignment = false,
            IncludeBorder = false,
            IncludeFont = false,
            IncludeNumber = false,
            IncludePatterns = false,
            IncludeProtection = false,
        };
    }
    public static IStyle CreateStyleWithIncludeFalse(string name)
    {
        return new Style(name)
        {
            IncludeAlignment = false,
            IncludeBorder = false,
            IncludeFont = false,
            IncludeNumber = false,
            IncludePatterns = false,
            IncludeProtection = false,
        };
    }

    class InteriorPrivateProxy : IInterior
    {
        public Color? Color { get; set; }
        public XlPattern? Pattern { get; set; }
        public Color? PatternColor { get; set; }
        public float PatternTintAndShade { get; set; }

        public bool Equals(IInterior? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }
    }

    enum StyleKey
    {
        LeftPen,
        RightPen,
        TopPen,
        BottomPen,
        FallDiagonalPen,
        GoUpDiagonalPen,

        // layout
        HorizontalAlignment,
        VerticalAlignment,
        MultiRow,
        VerticalText,
        Angle,
        ShrinkToFit,
        Indentation,

        // content format
        Prefix,
        Postfix,
        Precision,
        FormatTypeKey,
        FloatFormatKey,
        FloatColorKey,
        CurrencyFormat,
        CustomFormat,

        // background
        BackgroundBrush,
        BackgroundColor,

        // font
        FontColor,
        FontFamily,
        FontSize,
        FontBold,
        FontItalic,
        FontStrike,
        FontUnderline,
    }
}

public class StyleTable : ElementTable<IStyle>
{
    public StyleTable(int capacity) : base(capacity)
    {
    }
}

public sealed class StyleHelper
{
    public static IStyle MergeStyle(IStyle style1, IStyle style2)
    {
        Style mergedStyle = (Style)((Style)style1).Clone();

        // Merge alignment
        if (style2.HorizontalAlignment != XlHAlign.xlHAlignGeneral)
            mergedStyle.HorizontalAlignment = style2.HorizontalAlignment;
        if (style2.VerticalAlignment != XlVAlign.xlVAlignBottom)
            mergedStyle.VerticalAlignment = style2.VerticalAlignment;
        if (style2.IndentLevel != 0)
            mergedStyle.IndentLevel = style2.IndentLevel;

        // Merge number format
        if (!string.IsNullOrEmpty(style2.NumberFormat))
            mergedStyle.NumberFormat = style2.NumberFormat;

        // Merge font
        if (style2.Font != null)
        {
            if (!string.IsNullOrEmpty(style2.Font.Name))
                mergedStyle.Font.Name = style2.Font.Name;
            if (style2.Font.Size.HasValue)
                mergedStyle.Font.Size = style2.Font.Size;
            if (style2.Font.Bold.HasValue)
                mergedStyle.Font.Bold = style2.Font.Bold;
            if (style2.Font.Italic.HasValue)
                mergedStyle.Font.Italic = style2.Font.Italic;
            if (style2.Font.Underline.HasValue)
                mergedStyle.Font.Underline = style2.Font.Underline;
            if (style2.Font.StrikeThrough.HasValue)
                mergedStyle.Font.StrikeThrough = style2.Font.StrikeThrough;
            if (style2.Font.Color.HasValue)
                mergedStyle.Font.Color = style2.Font.Color;
        }

        // Merge borders
        if (style2.Borders != null)
        {
            if (style2.Borders[XlBordersIndex.xlEdgeLeft] is { } leftBorder)
                mergedStyle.Borders[XlBordersIndex.xlEdgeLeft] = (IBorder)leftBorder.Clone();
            if (style2.Borders[XlBordersIndex.xlEdgeRight] is { } rightBorder)
                mergedStyle.Borders[XlBordersIndex.xlEdgeRight] = (IBorder)rightBorder.Clone();
            if (style2.Borders[XlBordersIndex.xlEdgeTop] is { } topBorder)
                mergedStyle.Borders[XlBordersIndex.xlEdgeTop] = (IBorder)topBorder.Clone();
            if (style2.Borders[XlBordersIndex.xlEdgeBottom] is { } bottomBorder)
                mergedStyle.Borders[XlBordersIndex.xlEdgeBottom] = (IBorder)bottomBorder.Clone();
        }

        // Merge interior
        if (style2.Interior != null && style2.Interior != Interior.Empty)
        {
            mergedStyle.Interior = (IInterior)style2.Interior.Clone();
        }

        // Merge locked
        mergedStyle.Locked = style2.Locked;

        return mergedStyle;
    }
}