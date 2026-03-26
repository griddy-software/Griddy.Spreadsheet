using Griddy.Spreadsheet;

namespace Griddy.Spreadsheet.Format;


public class FormatCondition : IFormatCondition
{
    private string _text = string.Empty;
    private XlFormatConditionType _type;
    private XlFormatConditionOperator _operator;
    private string _formula1 = string.Empty;
    private string _formula2 = string.Empty;
    private FormatConditionBorders _borders;
    private FormatConditionFont _font;
    private FormatConditionInterior _interior;
    private IFormatConditions _formatConditions;
    internal FormatCondition(IFormatConditions formatConditions, XlFormatConditionType type, XlFormatConditionOperator @operator, string formula1 = "", string formula2 = "")
    {
        _formatConditions = formatConditions;
        _type = type;
        _operator = @operator;
        _formula1 = formula1 ;
        _formula2 = formula2 ;

        _borders = new FormatConditionBorders();
        _font = new FormatConditionFont();
        _interior = new FormatConditionInterior();
    }


    public string Text
    {
        get => _text;
        set => _text = value ?? string.Empty;
    }


    public XlFormatConditionType Type => _type;

    public IBorders Borders => _borders;

    public IFont Font => _font;

    public IInterior Interior => _interior;

    /// <summary>
    /// 获取第一个公式
    /// </summary>
    public string Formula1 => _formula1;

    /// <summary>
    /// 获取第二个公式（用于 Between/NotBetween 操作符）
    /// </summary>
    public string Formula2 => _formula2;

    /// <summary>
    /// 获取操作符
    /// </summary>
    public XlFormatConditionOperator Operator => _operator;


    /// <summary>
    /// 删除此条件格式
    /// </summary>
    public void Delete()
    {
        _formatConditions.Remove(this);
    }

    

    /// <summary>
    /// 评估条件是否满足（针对特定单元格）
    /// </summary>
    internal bool EvaluateCondition(IWorksheet worksheet,int row, int column)
    {
        Worksheet worksheetImpl = (Worksheet)worksheet;
        object? cellValue = worksheetImpl.ValueSheetModel.GetValue(row, column);

        return EvaluateCondition(worksheetImpl, cellValue, row, column, anchorRow: row, anchorColumn: column);
    }

    internal bool EvaluateCondition(IWorksheet worksheet, int row, int column, int anchorRow, int anchorColumn)
    {
        Worksheet worksheetImpl = (Worksheet)worksheet;
        object? cellValue = worksheetImpl.ValueSheetModel.GetValue(row, column);
        return EvaluateCondition(worksheetImpl, cellValue, row, column, anchorRow, anchorColumn);
    }

    /// <summary>
    /// 评估条件是否满足
    /// </summary>
    internal bool EvaluateCondition(Worksheet worksheet, object? cellValue, int row, int column, int anchorRow, int anchorColumn)
    {
        switch (_type)
        {
            case XlFormatConditionType.xlCellValue:
                return EvaluateCellValueCondition(cellValue);

            case XlFormatConditionType.xlExpression:
                return EvaluateExpressionCondition(worksheet, row, column, anchorRow, anchorColumn);

            case XlFormatConditionType.xlBlanksCondition:
                return cellValue == null || string.IsNullOrEmpty(cellValue.ToString());

            case XlFormatConditionType.xlNoBlanksCondition:
                return cellValue != null && !string.IsNullOrEmpty(cellValue.ToString());

            case XlFormatConditionType.xlErrorsCondition:
                return IsError(cellValue);

            case XlFormatConditionType.xlNoErrorsCondition:
                return !IsError(cellValue);

            case XlFormatConditionType.xlTextString:
                return EvaluateTextStringCondition(cellValue);

            case XlFormatConditionType.xlAboveAverageCondition:
            case XlFormatConditionType.xlTop10:
            case XlFormatConditionType.xlUniqueValues:
            case XlFormatConditionType.xlColorScale:
            case XlFormatConditionType.xlDataBar:
            case XlFormatConditionType.xlIconSet:
            case XlFormatConditionType.xlTimePeriod:
                // 这些类型需要更复杂的实现，暂时返回 false
                return false;

            default:
                return false;
        }
    }

    /// <summary>
    /// 评估单元格值条件
    /// </summary>
    private bool EvaluateCellValueCondition(object? cellValue)
    {
        if (string.IsNullOrEmpty(_formula1))
            return false;

        // 尝试将公式1解析为数值
        if (double.TryParse(_formula1, out double formulaValue))
        {
            if (cellValue == null)
                return false;

            // 尝试将单元格值转换为数值
            if (double.TryParse(cellValue.ToString(), out double cellNumValue))
            {
                return CompareValues(cellNumValue, formulaValue, _operator, _formula2);
            }
        }

        // 字符串比较
        string cellStr = cellValue?.ToString() ?? string.Empty;
        return CompareStrings(cellStr, _formula1, _operator, _formula2);
    }

    /// <summary>
    /// 评估表达式条件
    /// </summary>
    private bool EvaluateExpressionCondition(Worksheet worksheet, int row, int column, int anchorRow, int anchorColumn)
    {
        if (string.IsNullOrEmpty(_formula1))
            return false;

        try
        {
            // Prefer CalcEngine for Excel-like semantics.
            // Conditional formatting formulas are evaluated per-cell, with relative references shifting
            // based on the AppliesTo range's top-left anchor.
            // 不替换 engine.CalcDataProvider：使用工作簿共用的 <see cref="CalcDataProvider"/> 压栈进入条件格式模式。
            string formula = _formula1;
            var engine = worksheet.CalcEngine;
            if (engine.CalcDataProvider is not CalcDataProvider calcDataProvider)
                return false;

            var previousFormulaCell = engine.FormulaCell;
            try
            {
                calcDataProvider.PushConditionalFormatEvaluation(worksheet, row, column, anchorRow, anchorColumn);
                engine.FormulaCell = (row, column);

                object? engineResult = engine.Evaluate(formula);
                // CalcEngine 以 "#..." 表示错误（如 #DIV/0!、#NAME?）；条件格式与 Excel 一致，错误视为 FALSE。
                return CoerceToBoolean(engineResult);
            }
            finally
            {
                calcDataProvider.PopConditionalFormatEvaluation();
                engine.FormulaCell = previousFormulaCell;
            }
        }
        catch
        {
            return false;
        }
    }

    private static bool CoerceToBoolean(object? value)
    {
        if (value == null) return false;
        if (value is bool b) return b;
        if (value is double d) return Math.Abs(d) > 0.0000001;
        if (value is int i) return i != 0;

        string s = value.ToString()?.Trim() ?? string.Empty;
        if (s.StartsWith("#", StringComparison.Ordinal)) return false; // spreadsheet error strings => FALSE
        if (s.Length == 0) return false;
        if (bool.TryParse(s, out bool parsedBool)) return parsedBool;
        if (double.TryParse(s, out double parsedDouble)) return Math.Abs(parsedDouble) > 0.0000001;
        return true;
    }

    /// <summary>
    /// 评估文本字符串条件
    /// </summary>
    private bool EvaluateTextStringCondition(object? cellValue)
    {
        if (string.IsNullOrEmpty(_formula1))
            return false;

        string cellStr = cellValue?.ToString() ?? string.Empty;
        return cellStr.Contains(_formula1, StringComparison.OrdinalIgnoreCase);
    }
    
    private bool CompareValues(double cellValue, double formulaValue, XlFormatConditionOperator op, string formula2)
    {
        return op switch
        {
            XlFormatConditionOperator.xlEqual => Math.Abs(cellValue - formulaValue) < 0.0001,
            XlFormatConditionOperator.xlNotEqual => Math.Abs(cellValue - formulaValue) >= 0.0001,
            XlFormatConditionOperator.xlGreater => cellValue > formulaValue,
            XlFormatConditionOperator.xlGreaterEqual => cellValue >= formulaValue,
            XlFormatConditionOperator.xlLess => cellValue < formulaValue,
            XlFormatConditionOperator.xlLessEqual => cellValue <= formulaValue,
            XlFormatConditionOperator.xlBetween => double.TryParse(formula2, out double f2) &&
                                                   cellValue >= Math.Min(formulaValue, f2) &&
                                                   cellValue <= Math.Max(formulaValue, f2),
            XlFormatConditionOperator.xlNotBetween => double.TryParse(formula2, out double f2) &&
                                                      (cellValue < Math.Min(formulaValue, f2) ||
                                                       cellValue > Math.Max(formulaValue, f2)),
            _ => false
        };
    }
    
    private bool CompareStrings(string cellValue, string formulaValue, XlFormatConditionOperator op, string formula2)
    {
        int comparison = string.Compare(cellValue, formulaValue, StringComparison.OrdinalIgnoreCase);

        return op switch
        {
            XlFormatConditionOperator.xlEqual => comparison == 0,
            XlFormatConditionOperator.xlNotEqual => comparison != 0,
            XlFormatConditionOperator.xlGreater => comparison > 0,
            XlFormatConditionOperator.xlGreaterEqual => comparison >= 0,
            XlFormatConditionOperator.xlLess => comparison < 0,
            XlFormatConditionOperator.xlLessEqual => comparison <= 0,
            XlFormatConditionOperator.xlBetween => !string.IsNullOrEmpty(formula2) &&
                                                   string.Compare(cellValue, formulaValue,
                                                       StringComparison.OrdinalIgnoreCase) >= 0 &&
                                                   string.Compare(cellValue, formula2,
                                                       StringComparison.OrdinalIgnoreCase) <= 0,
            XlFormatConditionOperator.xlNotBetween => !string.IsNullOrEmpty(formula2) &&
                                                      (string.Compare(cellValue, formulaValue,
                                                           StringComparison.OrdinalIgnoreCase) < 0 ||
                                                       string.Compare(cellValue, formula2,
                                                           StringComparison.OrdinalIgnoreCase) > 0),
            _ => false
        };
    }

    /// <summary>
    /// 检查值是否为错误
    /// </summary>
    private bool IsError(object? value)
    {
        // 检查常见的错误值
        if (value == null)
            return false;

        string str = value.ToString() ?? string.Empty;
        return str.StartsWith('#') ||
               str.Equals("N/A", StringComparison.OrdinalIgnoreCase) ||
               str.Equals("NULL", StringComparison.OrdinalIgnoreCase);
    }


    internal void ApplyFormat(IWorksheet worksheet,int rowIndex,int columnIndex)
    {
        Worksheet worksheetImpl = (Worksheet)worksheet;
        IRange range = worksheet.Cells[rowIndex, columnIndex];
        IEnumerator<IRange> enumerator = range.GetEnumerator();
        while (enumerator.MoveNext())
        {
            IRange r = enumerator.Current;
            int row = r.StartRow;
            int col = r.StartColumn;
            if (!EvaluateCondition(worksheet,row, col)) continue;
            IStyle style = Style.CreateStyleWithIncludeFalse("");
            if (_font != null)
            {
                style.Font = _font;
                style.IncludeFont = true;
            }

            if (_borders != null)
            {
                style.Borders = _borders;
                style.IncludeBorder = true;
            }

            if (_interior != null)
            {
                style.Interior = _interior;
                style.IncludePatterns = true;
            }

            worksheetImpl.FormatConditionStyleModel.SetValue(row, col, style);
        }
    }



    #region 内部样式类

    private class FormatConditionBorders : Borders
    {

    }

    /// <summary>
    /// 条件格式的字体样式
    /// </summary>
    private class FormatConditionFont : IFont
    {
        private Color _color;
        private bool? _bold;
        private bool? _italic;
        private bool? _underline;
        private float? _size;
        public string? Name { get; set; }

        public Color? Color
        {
            get => _color;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _color = (System.Drawing.Color)value;
            }
        }

        public bool? Bold
        {
            get => _bold ?? false;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _bold = (bool)value;
            }
        }

        public bool? Italic
        {
            get => _italic ?? false;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _italic = (bool)value;
            }
        }

        public bool? Underline
        {
            get => _underline ?? false;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _underline = (bool)value;
            }
        }

        public bool? Superscript { get; set; }
        public bool? Subscript { get; set; }
        public bool? StrikeThrough { get; set; }

        public float? Size
        {
            get => _size ?? 11f;
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _size = (float)value;
            }
        }

        internal bool? BoldValue => _bold;
        internal bool? ItalicValue => _italic;
        internal bool? UnderlineValue => _underline;
        internal float? SizeValue => _size;
        public bool Equals(IFont? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Color.Equals(other.Color) &&
                   Bold == other.Bold &&
                   Italic == other.Italic &&
                   Underline == other.Underline &&
                   Math.Abs((float)Size - (float)other.Size) < 0.001f;
        }
        public override bool Equals(object? obj)
        {
            return obj is FormatConditionFont font && Equals(font);
        }
        public override int GetHashCode()
        {
            return HashCode.Combine(Color, Bold, Italic, Underline, Size);
        }
        public object Clone()
        {
            return new FormatConditionFont()
            {
                Color = Color,
                Bold = Bold,
                Italic = Italic,
                Underline = Underline,
                Size = Size
            };
        }
    }

    private class FormatConditionInterior : IInterior
    {
        private Color _color;
        private XlPattern _pattern = 0;
        private Color _patternColor;
        private float? _patternTintAndShade;

        public Color? Color
        {
            get => _color;
            set
            {
                if (value == null) { throw new ArgumentNullException(nameof(value)); }
                _color = (System.Drawing.Color)value;
            }
        }

        public XlPattern? Pattern
        {
            get => _pattern;
            set
            {
                if (value == null) { throw new ArgumentNullException(nameof(value)); }
                _pattern = (XlPattern)value;
            }
        }

        public Color? PatternColor
        {
            get => _patternColor;
            set
            {
                if (value == null) { throw new ArgumentNullException(nameof(value)); }
                _patternColor = (System.Drawing.Color)value;
            }
        }

        public float PatternTintAndShade
        {
            get => _patternTintAndShade ?? 0f;
            set
            {
                _patternTintAndShade = value;
            }
        }

        internal float? PatternTintAndShadeValue => _patternTintAndShade;
        public bool Equals(IInterior? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Color.Equals(other.Color) &&
                   Pattern == other.Pattern &&
                   PatternColor.Equals(other.PatternColor) &&
                   PatternTintAndShade.Equals(other.PatternTintAndShade);
        }

        public override bool Equals(object? obj)
        {
            return obj is FormatConditionInterior interior && Equals(interior);
        }
        public override int GetHashCode()
        {
            return HashCode.Combine(Color, Pattern, PatternColor, PatternTintAndShade);
        }
        public object Clone()
        {
            return new FormatConditionInterior()
            {
                Color = Color,
                Pattern = Pattern,
                PatternColor = PatternColor,
                PatternTintAndShade = PatternTintAndShade
            };
        }
    }

    #endregion


    public bool Equals(IFormatCondition? other)
    {

        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return
               other.Type == Type &&
               other.Operator == Operator &&
               other.Formula1 == Formula1 &&
               other.Formula2 == Formula2;
    }

    public object Clone()
    {
        return new FormatCondition(this._formatConditions,Type, Operator, Formula1, Formula2)
        {
            _font = (FormatConditionFont)Font.Clone(),
            _borders = (FormatConditionBorders)Borders.Clone(),
            _interior = (FormatConditionInterior)Interior.Clone()
        };
    }
}
