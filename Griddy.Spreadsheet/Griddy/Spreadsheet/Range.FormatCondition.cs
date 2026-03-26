using System.Collections;
using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Format;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet;

partial class Range
{
    public IFormatConditions FormatConditions
    {
        get
        {
            throw new NotImplementedException();
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            NonOverlappingRectangleTree<IFormatConditions> formatConditionsModel = WorksheetImpl.FormatConditionsModel;
            formatConditionsModel.Insert(this.ToRectangle(), value);

            IEnumerator<IRange> enumerator = (IEnumerator<IRange>)this.GetEnumerator();
            int anchorRow = this.StartRow;
            int anchorColumn = this.StartColumn;
            
            while (enumerator.MoveNext())
            {
                IRange range = enumerator.Current;
                int rowIndex = range.StartRow;
                int columnIndex = range.StartColumn;
                IStyle style =null;
                bool hasStyle = false;
                foreach (IFormatCondition formatCondition in value)
                {
                    IStyle formatConditionStyle = global::Griddy.Spreadsheet.Style.CreateStyleWithIncludeFalse("");
                    bool isMatch =((FormatCondition)formatCondition).EvaluateCondition(Worksheet, rowIndex, columnIndex, anchorRow, anchorColumn);
                    if (!isMatch)
                    {
                        continue;
                    }

                    if (formatCondition.Font != null)
                    {
                        formatConditionStyle.Font = formatCondition.Font;
                        formatConditionStyle.IncludeFont = true;
                        hasStyle = true;
                    }
                    if (formatCondition.Interior != null)
                    {
                        formatConditionStyle.Interior = formatCondition.Interior;
                        formatConditionStyle.IncludePatterns = true;
                        hasStyle = true;
                    }

                    if (hasStyle)
                    {
                        style = formatConditionStyle;
                    }
                }

                if (style != null)
                {
                    AbstractSheetModel<IStyle> styleModel = WorksheetImpl.FormatConditionStyleModel;
                    styleModel.SetValue(rowIndex, columnIndex, style);
                }
            }
            
        }
    }
    //{
    //    get
    //    {
    //        // int rowIndex = StartRow;
    //        // int columnIndex = StartColumn;
    //        // NonOverlappingRectangleTree<IFormatCondition> formatConditionsModel = WorksheetImpl.FormatConditionModel;
    //        // (Rectangle Rect, IFormatCondition Data)? formatCondition = formatConditionsModel.SearchPoint(columnIndex, rowIndex);
    //        // return formatCondition.HasValue ? formatCondition.Value.Data : null;
    //        throw new NotImplementedException();
    //    }
    //    set
    //    {
    //        // if (value == null)
    //        // {
    //        //     int rowIndex = StartRow;
    //        //     int columnIndex = StartColumn;
    //        //     NonOverlappingRectangleTree<IFormatCondition> formatConditionsModel = WorksheetImpl.FormatConditionModel;
    //        //     (Rectangle Rect, IFormatCondition Data)? formatCondition = formatConditionsModel.SearchPoint(columnIndex, rowIndex);
    //        //     if (formatCondition.HasValue)
    //        //     {
    //        //         formatConditionsModel.Delete(this.ToRectangle());
    //        //     }
    //        // }
    //        // else
    //        // {
    //        //     Rectangle rect = this.ToRectangle();
    //        //     NonOverlappingRectangleTree<IFormatCondition> formatConditionsModel = WorksheetImpl.FormatConditionModel;
    //        //     formatConditionsModel.Insert(rect, value);
    //        // }
    //        throw new NotImplementedException();

    //    }
    //}

    private class FormatConditionsPrivateProxy : List<IFormatCondition>, IFormatConditions
    {
        internal IRange Range { get; }
        internal IWorksheet Worksheet { get; }
        internal Worksheet WorksheetImpl => (Worksheet)Worksheet;

        public int Count { get; }

        public IFormatCondition this[int index] => throw new NotImplementedException();

        public static IFormatConditions Create(IRange range)
        {
            IFormatConditions formatConditions = new FormatConditionsPrivateProxy(range);

            return formatConditions;
        }

        public FormatConditionsPrivateProxy(IRange range)
        {
            Range = range;
            Worksheet = range.Worksheet;
        }

        public IFormatCondition Add(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "", string formula2 = "")
        {
            IFormatCondition formatCondition = FormatConditionPrivateProxy.Create(Range, this);
            ((FormatConditionPrivateProxy)formatCondition).Type = type;
            ((FormatConditionPrivateProxy)formatCondition).Operator = @operator;
            ((FormatConditionPrivateProxy)formatCondition).Formula1 = formula1;
            ((FormatConditionPrivateProxy)formatCondition).Formula1 = formula2;

            Add(formatCondition);
            return formatCondition;
        }

        public void Delete()
        {
            NonOverlappingRectangleTree<IFormatConditions> formatConditionModel = WorksheetImpl.FormatConditionsModel;
            formatConditionModel.Delete(Range.ToRectangle());
        }

        public void ApplyFormatConditions()
        {
            //todo: optimize by comparing with existing format conditions and only update the changed ones
            NonOverlappingRectangleTree<IFormatConditions> formatConditionsModel = WorksheetImpl.FormatConditionsModel;
            IFormatConditions formatConditions = new FormatConditions();
            foreach (IFormatCondition formatCondition in this)
            {
                XlFormatConditionType type = formatCondition.Type;
                XlFormatConditionOperator @operator = formatCondition.Operator;
                string formula1 = formatCondition.Formula1;
                string formula2 = formatCondition.Formula2;
                formatConditions.Add(type, @operator, formula1, formula2);
            }
            formatConditionsModel.Insert(Range.ToRectangle(), formatConditions);


        }

        public new IEnumerator<IFormatCondition> GetEnumerator()
        {
            return base.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public bool Equals(IFormatConditions? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }
    }

    private class FormatConditionPrivateProxy : IFormatCondition
    {
        public string Text { get; set; }
        public XlFormatConditionType Type { get; internal set; }
        public XlFormatConditionOperator Operator { get; internal set; }
        public IBorders Borders { get; }
        public IFont Font => FormatConditionPrivateProxy.FontPrivateProxy.Create(this);
        public IInterior Interior => FormatConditionPrivateProxy.InteriorPrivateProxy.Create(this);
        public string Formula1 { get; internal set; }
        public string Formula2 { get; internal set; }
        internal IRange Range { get; }
        internal IFormatConditions Parent { get; }

        public static IFormatCondition Create(IRange range, IFormatConditions parent)
        {
            return new FormatConditionPrivateProxy(range, parent);
        }

        public FormatConditionPrivateProxy(IRange range, IFormatConditions parent)
        {
            this.Range = range;
            this.Parent = parent;
        }
        //public FormatConditionPrivateProxy(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "", string formula2 = "")
        //{
        //    this.Type = type;
        //    this.Operator = @operator;
        //    this.Formula1 = formula1;
        //    this.Formula2 = formula2;
        //}

        public void Delete()
        {
            throw new NotImplementedException();
        }

        public void Modify(XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "",
            string formula2 = "")
        {
            throw new NotImplementedException();
        }

        public bool Equals(IFormatCondition? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }

        private class BordersPrivateProxy : IBorders
        {
            public IEnumerator<IBorder> GetEnumerator()
            {
                throw new NotImplementedException();
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            public bool Equals(IBorders? other)
            {
                throw new NotImplementedException();
            }

            public object Clone()
            {
                throw new NotImplementedException();
            }

            public IBorder this[XlBordersIndex index]
            {
                get => throw new NotImplementedException();
                set => throw new NotImplementedException();
            }

            public Color? Color { get; set; }
            public X1LineStyle? LineStyle { get; set; }
            public XlBorderWeight? Weight { get; set; }
        }

        private class FontPrivateProxy : IFont
        {
            private string? _name;
            public string? Name
            {
                get => _name;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._name != value)
                    {
                        this._name = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }

            private Color? _color;
            public Color? Color
            {
                get => _color;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._color != value)
                    {
                        this._color = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }

            private bool? _bold;
            public bool? Bold
            {
                get => _bold;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._bold != value)
                    {
                        this._bold = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private bool? _italic;
            public bool? Italic
            {
                get => _italic;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._italic != value)
                    {
                        this._italic = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private bool? _underline;
            public bool? Underline
            {
                get => _underline;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._underline != value)
                    {
                        this._underline = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private bool? _superscript;
            public bool? Superscript
            {
                get => _superscript;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._superscript != value)
                    {
                        this._superscript = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private bool? _subscript;
            public bool? Subscript
            {
                get => _subscript;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._subscript != value)
                    {
                        this._subscript = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private bool? _strikeThrough;
            public bool? StrikeThrough
            {
                get => _strikeThrough;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._strikeThrough != value)
                    {
                        this._strikeThrough = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private float? _size;
            public float? Size
            {
                get => _size;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._size != value)
                    {
                        this._size = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }

            internal IRange Range { get; } = null!;
            internal IFormatCondition Parent { get; }

            public static IFont Create(IFormatCondition parent)
            {
                return new FontPrivateProxy(parent);
            }
            public FontPrivateProxy(IFormatCondition parent)
            {
                Parent = parent;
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
        private class InteriorPrivateProxy : IInterior
        {
            private Color? _color;
            public Color? Color
            {
                get => _color;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._color != value)
                    {
                        this._color = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private XlPattern? _pattern;
            public XlPattern? Pattern
            {
                get => _pattern;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._pattern != value)
                    {
                        this._pattern = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private Color? _patternColor;
            public Color? PatternColor
            {
                get => _patternColor;
                set
                {
                    if (value is null)
                    {
                        throw new ArgumentNullException(nameof(value));
                    }
                    if (this._patternColor != value)
                    {
                        this._patternColor = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            private float _patternTintAndShade;
            public float PatternTintAndShade
            {
                get => _patternTintAndShade;
                set
                {
                    if (this._patternTintAndShade != value)
                    {
                        this._patternTintAndShade = value;
                        ((FormatConditionsPrivateProxy)((FormatConditionPrivateProxy)Parent).Parent).ApplyFormatConditions();
                    }
                }
            }
            internal IRange Range { get; } = null!;
            internal IFormatCondition Parent { get; }

            public static IInterior Create(IFormatCondition parent)
            {
                return new InteriorPrivateProxy(parent);
            }
            public InteriorPrivateProxy(IFormatCondition parent)
            {
                Parent = parent;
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



}