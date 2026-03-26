using System.Collections;

namespace Griddy.Spreadsheet;

public class Borders : IBorders
{
    public IBorder this[XlBordersIndex index]
    {
        get
        {
            return index switch
            {
                XlBordersIndex.xlEdgeBottom => new BorderPrivateProxy(Values, XlBordersIndex.xlEdgeBottom),
                XlBordersIndex.xlEdgeLeft => new BorderPrivateProxy(Values, XlBordersIndex.xlEdgeLeft),
                XlBordersIndex.xlEdgeRight => new BorderPrivateProxy(Values, XlBordersIndex.xlEdgeRight),
                XlBordersIndex.xlEdgeTop => new BorderPrivateProxy(Values, XlBordersIndex.xlEdgeTop),
                XlBordersIndex.xlDiagonalDown => new BorderPrivateProxy(Values, XlBordersIndex.xlDiagonalDown),
                XlBordersIndex.xlDiagonalUp => new BorderPrivateProxy(Values, XlBordersIndex.xlDiagonalUp),
                // XlBordersIndex.xlInsideHorizontal => expr,
                // XlBordersIndex.xlInsideVertical => expr,
                _ => throw new ArgumentOutOfRangeException(nameof(index), index, null)
            };
        }
        set
        {
            switch (index)
            {
                case XlBordersIndex.xlEdgeTop:
                    Values.Top = value;
                    break;
                case XlBordersIndex.xlEdgeBottom:
                    Values.Bottom = value;
                    break;
                case XlBordersIndex.xlEdgeLeft:
                    Values.Left = value;
                    break;
                case XlBordersIndex.xlEdgeRight:
                    Values.Right = value;
                    break;
                case XlBordersIndex.xlDiagonalDown:
                    Values.DiagonalDown = value;
                    break;
                case XlBordersIndex.xlDiagonalUp:
                    Values.DiagonalUp = value;
                    break;
            }
        }
    }

    public Color? Color
    {
        get => Values.Color ?? System.Drawing.Color.Empty;
        set => Values.Color = value;
    }

    public X1LineStyle? LineStyle
    {
        get => Values.LineStyle ?? X1LineStyle.xlContinuous;
        set => Values.LineStyle = value;
    }

    public XlBorderWeight? Weight
    {
        get => Values.Weight ?? XlBorderWeight.xlThin;
        set => Values.Weight = value;
    }

    private BordersValues Values = new BordersValues();

    public IEnumerator<IBorder> GetEnumerator()
    {
        yield return Values.Top;
        yield return Values.Bottom;
        yield return Values.Left;
        yield return Values.Right;
        yield return Values.DiagonalDown;
        yield return Values.DiagonalUp;
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public object Clone()
    {
        return new Borders()
        {
            Color = Color,
            LineStyle = LineStyle,
            Weight = Weight,
            Values = new BordersValues()
            {
                Top = Values.Top,
                Left = Values.Left,
                Bottom = Values.Bottom,
                Right = Values.Right,
                DiagonalDown = Values.DiagonalDown,
                DiagonalUp = Values.DiagonalUp,
                Color = Values.Color,
                LineStyle = Values.LineStyle,
                Weight = Values.Weight
            },
        };
    }

    internal class BordersValues
    {
        public IBorder? Top { get; set; }

        public IBorder? Left { get; set; }

        public IBorder? Bottom { get; set; }

        public IBorder? Right { get; set; }

        public IBorder? DiagonalDown { get; set; }

        public IBorder? DiagonalUp { get; set; }

        public Color? Color { get; set; }
        public X1LineStyle? LineStyle { get; set; }
        public XlBorderWeight? Weight { get; set; }

        public override bool Equals(object? obj)
        {
            if (obj is null) return false;
            if (ReferenceEquals(this, obj)) return true;
            return obj is BordersValues other &&
                   Equals(Top, other.Top) &&
                   Equals(Left, other.Left) &&
                   Equals(Bottom, other.Bottom) &&
                   Equals(Right, other.Right) &&
                   Equals(DiagonalDown, other.DiagonalDown) &&
                   Equals(DiagonalUp, other.DiagonalUp) &&
                   Equals(Color, other.Color) &&
                   Equals(LineStyle, other.LineStyle) &&
                   Equals(Weight, other.Weight);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }


    internal class BorderPrivateProxy : IBorder
    {
        private BordersValues Values;
        public XlBordersIndex Index { get; set; }

        public BorderPrivateProxy(BordersValues values, XlBordersIndex index)
            => (Values, Index) = (values, index);

        public Color Color
        {
            get
            {
                Color color = Color.Empty;
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        color = Values.Left?.Color ?? System.Drawing.Color.Empty;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        color = Values.Right?.Color ?? System.Drawing.Color.Empty;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        color = Values.Top?.Color ?? System.Drawing.Color.Empty;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        color = Values.Bottom?.Color ?? System.Drawing.Color.Empty;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        color = Values.DiagonalDown?.Color ?? System.Drawing.Color.Empty;
                        break;
                    case XlBordersIndex.xlDiagonalUp:
                        color = Values.DiagonalUp?.Color ?? System.Drawing.Color.Empty;
                        break;
                    default:
                        break;
                }

                return color;
            }
            set
            {
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        Values.Left = Values.Left ?? new Border();
                        Values.Left.Color = value;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        Values.Right = Values.Right ?? new Border();
                        Values.Right.Color = value;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        Values.Top = Values.Top ?? new Border();
                        Values.Top.Color = value;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        Values.Bottom = Values.Bottom ?? new Border();
                        Values.Bottom.Color = value;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        Values.DiagonalDown = Values.DiagonalDown ?? new Border();
                        Values.DiagonalDown.Color = value;
                        break;
                    case XlBordersIndex.xlDiagonalUp:

                        Values.DiagonalUp = Values.DiagonalUp ?? new Border();
                        Values.DiagonalUp.Color = value;
                        break;
                }
            }
        }

        public X1LineStyle LineStyle
        {
            get
            {
                X1LineStyle lineStyle = X1LineStyle.xlContinuous;
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        lineStyle = Values.Left?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        lineStyle = Values.Right?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        lineStyle = Values.Top?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        lineStyle = Values.Bottom?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        lineStyle = Values.DiagonalDown?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    case XlBordersIndex.xlDiagonalUp:
                        lineStyle = Values.DiagonalUp?.LineStyle ?? X1LineStyle.xlContinuous;
                        break;
                    default:
                        break;
                }

                return lineStyle;
            }
            set
            {
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        Values.Left = Values.Left ?? new Border();
                        Values.Left.LineStyle = value;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        Values.Right = Values.Right ?? new Border();
                        Values.Right.LineStyle = value;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        Values.Top = Values.Top ?? new Border();
                        Values.Top.LineStyle = value;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        Values.Bottom = Values.Bottom ?? new Border();
                        Values.Bottom.LineStyle = value;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        Values.DiagonalDown = Values.DiagonalDown ?? new Border();
                        Values.DiagonalDown.LineStyle = value;
                        break;
                    case XlBordersIndex.xlDiagonalUp:
                        Values.DiagonalUp = Values.DiagonalUp ?? new Border();
                        Values.DiagonalUp.LineStyle = value;
                        break;
                    default:
                        break;
                }
            }
        }

        public XlBorderWeight Weight
        {
            get
            {
                XlBorderWeight weight = XlBorderWeight.xlThin;
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        weight = Values.Left?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        weight = Values.Right?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        weight = Values.Top?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        weight = Values.Bottom?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        weight = Values.DiagonalDown?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    case XlBordersIndex.xlDiagonalUp:
                        weight = Values.DiagonalUp?.Weight ?? XlBorderWeight.xlThin;
                        break;
                    default:
                        break;
                }

                return weight;
            }
            set
            {
                switch (Index)
                {
                    case XlBordersIndex.xlEdgeLeft:
                        Values.Left = Values.Left ?? new Border();
                        Values.Left.Weight = value;
                        break;
                    case XlBordersIndex.xlEdgeRight:
                        Values.Right = Values.Right ?? new Border();
                        Values.Right.Weight = value;
                        break;
                    case XlBordersIndex.xlEdgeTop:
                        Values.Top = Values.Top ?? new Border();
                        Values.Top.Weight = value;
                        break;
                    case XlBordersIndex.xlEdgeBottom:
                        Values.Bottom = Values.Bottom ?? new Border();
                        Values.Bottom.Weight = value;
                        break;
                    case XlBordersIndex.xlDiagonalDown:
                        Values.DiagonalDown = Values.DiagonalDown ?? new Border();
                        Values.DiagonalDown.Weight = value;
                        break;
                    case XlBordersIndex.xlDiagonalUp:
                        Values.DiagonalUp = Values.DiagonalUp ?? new Border();
                        Values.DiagonalUp.Weight = value;
                        break;
                    default:
                        break;
                }
            }
        }

        public bool Equals(IBorder? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            Border border = new Border();
            switch (Index)
            {
                case XlBordersIndex.xlEdgeLeft:
                    border.LineStyle = Values.Left?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.Left?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.Left?.Weight ?? XlBorderWeight.xlThin;
                    border.Weight = Values.Left?.Weight ?? XlBorderWeight.xlThin;
                    break;
                case XlBordersIndex.xlEdgeRight:
                    border.LineStyle = Values.Right?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.Right?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.Right?.Weight ?? XlBorderWeight.xlThin;
                    break;
                case XlBordersIndex.xlEdgeTop:
                    border.LineStyle = Values.Top?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.Top?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.Top?.Weight ?? XlBorderWeight.xlThin;
                    break;
                case XlBordersIndex.xlEdgeBottom:
                    border.LineStyle = Values.Bottom?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.Bottom?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.Bottom?.Weight ?? XlBorderWeight.xlThin;
                    break;
                case XlBordersIndex.xlDiagonalDown:
                    border.LineStyle = Values.DiagonalDown?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.DiagonalDown?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.DiagonalDown?.Weight ?? XlBorderWeight.xlThin;
                    break;
                case XlBordersIndex.xlDiagonalUp:
                    border.LineStyle = Values.DiagonalUp?.LineStyle ?? X1LineStyle.xlContinuous;
                    border.Color = Values.DiagonalUp?.Color ?? System.Drawing.Color.Black;
                    border.Weight = Values.DiagonalUp?.Weight ?? XlBorderWeight.xlThin;
                    border.Color = Values.DiagonalUp?.Color ?? System.Drawing.Color.Black;
                    break;
            }
            return border;
        }
    }

    public bool Equals(IBorders? other)
    {
        throw new NotImplementedException();
    }
}