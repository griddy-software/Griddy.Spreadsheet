using Griddy.Spreadsheet.Common;
using Griddy.Spreadsheet.Model;
using System.Collections;
using System.Diagnostics;

namespace Griddy.Spreadsheet;

public class BordersProxy : IBorders
{
    // 默认边框属性
    public static readonly System.Drawing.Color DefaultBorderColor = System.Drawing.Color.Black;
    public static readonly X1LineStyle DefaultLineStyle = X1LineStyle.xlContinuous;
    public static readonly XlBorderWeight DefaultWeight = XlBorderWeight.xlThin;

    private IRange Range { get; set; }

    public System.Drawing.Color? Color
    {
        get
        {

            Worksheet worksheet = (Worksheet)Range.Worksheet;

            Color? commonColor = null;
            {
                IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                {
                    ulong startIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn-1);
                    ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn - 1);
                    List<IntervalWithValue<IBorder>> intervals =
                        rowBorderStripModel.GetBorderIntervals(startIndex, endIndex);
                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (commonColor == null)
                        {
                            commonColor = border.Color;
                        }
                        else if (commonColor != border.Color)
                        {
                            return null;
                        }
                    }
                }
            }
            {
                IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                {
                    ulong startIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow -1, column);
                    ulong endIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow-1, column);
                    List<IntervalWithValue<IBorder>> intervals =
                        columnBorderStripModel.GetBorderIntervals(startIndex, endIndex);
                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (commonColor == null)
                        {
                            commonColor = border.Color;
                        }
                        else if (commonColor != border.Color)
                        {
                            return null;
                        }
                    }
                }
            }
            return commonColor;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            System.Drawing.Color colorValue = (System.Drawing.Color)value;
            {
                {
                    //set row borders
                    IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                    for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                    {
                        ulong startIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn -1);
                        ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn-1);
                        SetBorderStripProperty(
                            rowBorderStripModel,
                            startIndex,
                            endIndex,
                            colorValue,
                            DefaultLineStyle,
                            DefaultWeight,
                            updateColor: true,
                            updateLineStyle: false,
                            updateWeight: false);
                    }
                }
                {
                    //set column borders
                    IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                    for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                    {
                        ulong startIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow -1, column);
                        ulong endIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow-1, column);
                        SetBorderStripProperty(
                            columnBorderStripModel,
                            startIndex,
                            endIndex,
                            colorValue,
                            DefaultLineStyle,
                            DefaultWeight,
                            updateColor: true,
                            updateLineStyle: false,
                            updateWeight: false);
                    }
                }
            }
        }
    }

    public X1LineStyle? LineStyle
    {
        get
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            X1LineStyle? commonLineStyle = null;
            {
                IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                {
                    ulong startIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn - 1);
                    ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn-1);

                    List<IntervalWithValue<IBorder>> intervals =
                        rowBorderStripModel.GetBorderIntervals(startIndex, endIndex);

                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (commonLineStyle == null)
                        {
                            commonLineStyle = border.LineStyle;
                        }
                        else if (commonLineStyle != border.LineStyle)
                        {
                            return null;
                        }
                    }
                }
            }
            {
                IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;

                for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                {
                    ulong startIndex =
                        BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow -1, column);
                    ulong endIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow-1, column);
                    List<IntervalWithValue<IBorder>> intervals =
                        columnBorderStripModel.GetBorderIntervals(startIndex, endIndex);
                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (commonLineStyle == null)
                        {
                            commonLineStyle = border.LineStyle;
                        }
                        else if (commonLineStyle != border.LineStyle)
                        {
                            return null;
                        }
                    }
                }
            }

            return commonLineStyle;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            if (value is null or X1LineStyle.xlLineStyleNone)
            {
                //delete borders
                IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                {
                    ulong startIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn - 1);
                    ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn-1);
                    rowBorderStripModel.RemoveBorder(startIndex, endIndex);
                }

                IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                {
                    ulong startIndex =
                        BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow-1, column);
                    ulong endIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow-1, column);
                    columnBorderStripModel.RemoveBorder(startIndex, endIndex);
                }
            }
            else
            {
                //set borders
                X1LineStyle lineStyleValue = (X1LineStyle)value;
                {
                    //set row borders
                    IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                    for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn -1);
                        ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn - 1);

                        SetBorderStripProperty(
                            rowBorderStripModel,
                            startIndex,
                            endIndex,
                            DefaultBorderColor,
                            lineStyleValue,
                            DefaultWeight,
                            updateColor: false,
                            updateLineStyle: true,
                            updateWeight: false);
                    }
                }
                {
                    //set column borders
                    IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                    for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow - 1, column);
                        ulong endIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow - 1, column);
                        Debug.WriteLine($"Setting column border from {startIndex} to {endIndex},Column={column},Row={Range.StartRow}");
                        SetBorderStripProperty(
                            columnBorderStripModel,
                            startIndex,
                            endIndex,
                            DefaultBorderColor,
                            lineStyleValue,
                            DefaultWeight,
                            updateColor: false,
                            updateLineStyle: true,
                            updateWeight: false);
                    }
                }
            }
        }
    }

    public XlBorderWeight? Weight
    {
        get
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            XlBorderWeight? commonWeight = null;
            {
                {
                    IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                    for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn-1);
                        ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn);
                        List<IntervalWithValue<IBorder>> intervals =
                            rowBorderStripModel.GetBorderIntervals(startIndex, endIndex);
                        foreach (var interval in intervals)
                        {
                            IBorder border = interval.Value;
                            if (commonWeight == null)
                            {
                                commonWeight = border.Weight;
                            }
                            else if (commonWeight != border.Weight)
                            {
                                return null;
                            }
                        }
                    }
                }
                {
                    IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                    for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                    {
                        ulong startIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow -1, column);
                        ulong endIndex = BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow, column);
                        List<IntervalWithValue<IBorder>> intervals =
                            columnBorderStripModel.GetBorderIntervals(startIndex, endIndex);
                        foreach (var interval in intervals)
                        {
                            IBorder border = interval.Value;
                            if (commonWeight == null)
                            {
                                commonWeight = border.Weight;
                            }
                            else if (commonWeight != border.Weight)
                            {
                                return null;
                            }
                        }
                    }
                }
            }

            return commonWeight;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            {
                XlBorderWeight weightValue = (XlBorderWeight)value;
                // set row borders
                IBorderStripModel rowBorderStripModel = worksheet.RowBorderStripModel;
                for (int row = Range.StartRow - 1; row <= Range.EndRow; row++)
                {
                    ulong startIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.StartColumn -1);
                    ulong endIndex = BorderStripHelper.ConvertCellToRowBorderStrip(worksheet, row, Range.EndColumn - 1);
                    SetBorderStripProperty(
                        rowBorderStripModel,
                        startIndex,
                        endIndex,
                        DefaultBorderColor,
                        DefaultLineStyle,
                        weightValue,
                        updateColor: false,
                        updateLineStyle: false,
                        updateWeight: true);
                }

                {
                    //set column borders
                    IBorderStripModel columnBorderStripModel = worksheet.ColumnBorderStripModel;
                    for (int column = Range.StartColumn - 1; column <= Range.EndColumn; column++)
                    {
                        ulong startIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.StartRow - 1, column);
                        ulong endIndex =
                            BorderStripHelper.ConvertCellToColumnBorderStrip(worksheet, Range.EndRow -1, column);
                        SetBorderStripProperty(
                            columnBorderStripModel,
                            startIndex,
                            endIndex,
                            DefaultBorderColor,
                            DefaultLineStyle,
                            weightValue,
                            updateColor: false,
                            updateLineStyle: false,
                            updateWeight: true);
                    }
                }
            }
        }
    }

    public IBorder this[XlBordersIndex index]
    {
        get
        {
            // Return a BorderProxy for the specific border index
            return BorderProxyForIndex.Create(Range, index);
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            worksheet.ExecuteCommand(new Undo.ApplyBordersCommand(worksheet, Range, index, value, presentationName: "Set Border"));
        }
    }

    public static BordersProxy Create(IRange range) => new BordersProxy(range);

    public IEnumerator<IBorder> GetEnumerator()
    {
        // Return all border proxies for the range
        yield return this[XlBordersIndex.xlEdgeTop];
        yield return this[XlBordersIndex.xlEdgeBottom];
        yield return this[XlBordersIndex.xlEdgeLeft];
        yield return this[XlBordersIndex.xlEdgeRight];
        yield return this[XlBordersIndex.xlDiagonalDown];
        yield return this[XlBordersIndex.xlDiagonalUp];
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public object Clone()
    {
        // Clone creates a new BordersProxy pointing to the same range
        // The borders themselves are not copied, as they are stored in the worksheet's border models
        return new BordersProxy(Range);
    }

    public BordersProxy(IRange range)
    {
        Range = range;
    }

    /// <summary>
    /// 设置单个 border strip 的属性，按照Excel逻辑：直接覆盖整个目标区间
    /// 如果覆盖区域内存在唯一的属性值，则保留；否则使用默认值
    /// </summary>
    private static void SetBorderStripProperty(
        IBorderStripModel borderStripModel,
        ulong startIndex,
        ulong endIndex,
        System.Drawing.Color newColor,
        X1LineStyle newLineStyle,
        XlBorderWeight newWeight,
        bool updateColor,
        bool updateLineStyle,
        bool updateWeight)
    {
        // 检查目标区间起点和终点的属性值（Excel的行为）
        System.Drawing.Color? uniqueColor = null;
        X1LineStyle? uniqueLineStyle = null;
        XlBorderWeight? uniqueWeight = null;

        // 检查起点
        IBorder? startBorder = borderStripModel.GetBorder(startIndex);
        if (startBorder != null)
        {
            if (!updateColor) uniqueColor = startBorder.Color;
            if (!updateLineStyle) uniqueLineStyle = startBorder.LineStyle;
            if (!updateWeight) uniqueWeight = startBorder.Weight;
        }

        // 检查终点（如果与起点不同）
        if (endIndex != startIndex)
        {
            IBorder? endBorder = borderStripModel.GetBorder(endIndex);
            if (endBorder != null)
            {
                if (!updateColor)
                {
                    if (!uniqueColor.HasValue)
                        uniqueColor = endBorder.Color;
                    else if (uniqueColor.Value != endBorder.Color)
                        uniqueColor = null;
                }
                if (!updateLineStyle)
                {
                    if (!uniqueLineStyle.HasValue)
                        uniqueLineStyle = endBorder.LineStyle;
                    else if (uniqueLineStyle.Value != endBorder.LineStyle)
                        uniqueLineStyle = null;
                }
                if (!updateWeight)
                {
                    if (!uniqueWeight.HasValue)
                        uniqueWeight = endBorder.Weight;
                    else if (uniqueWeight.Value != endBorder.Weight)
                        uniqueWeight = null;
                }
            }
            else
            {
                // 终点没有border，说明目标区间内不是所有点都有border，使用默认值
                if (!updateColor) uniqueColor = null;
                if (!updateLineStyle) uniqueLineStyle = null;
                if (!updateWeight) uniqueWeight = null;
            }
        }

        // 使用唯一值或新值/默认值
        System.Drawing.Color finalColor = updateColor ? newColor : (uniqueColor ?? DefaultBorderColor);
        X1LineStyle finalLineStyle = updateLineStyle ? newLineStyle : (uniqueLineStyle ?? DefaultLineStyle);
        XlBorderWeight finalWeight = updateWeight ? newWeight : (uniqueWeight ?? DefaultWeight);

        // 直接对整个目标区间设置border（覆盖所有重叠部分）
        borderStripModel.SetBorder(startIndex, endIndex, new Border
        {
            Color = finalColor,
            LineStyle = finalLineStyle,
            Weight = finalWeight
        });
    }

    public bool Equals(IBorders? other)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Proxy for a specific border index (e.g., Top, Bottom, Left, Right)
/// </summary>
internal class BorderProxyForIndex : IBorder
{
    private IRange Range { get; }
    private XlBordersIndex BorderIndex { get; }

    private BorderProxyForIndex(IRange range, XlBordersIndex borderIndex)
    {
        Range = range;
        BorderIndex = borderIndex;
    }

    public static BorderProxyForIndex Create(IRange range, XlBordersIndex borderIndex)
    {
        return new BorderProxyForIndex(range, borderIndex);
    }

    public Color Color
    {
        get
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);

            Color? commonColor = null;
            bool firstBorder = true;

            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // Use GetBorderIntervals to efficiently get overlapping intervals
                    List<IntervalWithValue<IBorder>> intervals =
                        borderStripModel.GetBorderIntervals(address.StartIndex, address.EndIndex);

                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (firstBorder)
                        {
                            commonColor = border.Color;
                            firstBorder = false;
                        }
                        else if (commonColor != border.Color)
                        {
                            return Color.Empty; // Different colors found
                        }
                    }
                }
            }

            return commonColor ?? Color.Empty;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);

            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // 检查目标区间起点和终点的属性值
                    X1LineStyle? uniqueLineStyle = null;
                    XlBorderWeight? uniqueWeight = null;

                    // 检查起点
                    IBorder? startBorder = borderStripModel.GetBorder(address.StartIndex);
                    if (startBorder != null)
                    {
                        uniqueLineStyle = startBorder.LineStyle;
                        uniqueWeight = startBorder.Weight;
                    }

                    // 检查终点（如果与起点不同）
                    if (address.EndIndex != address.StartIndex)
                    {
                        IBorder? endBorder = borderStripModel.GetBorder(address.EndIndex);
                        if (endBorder != null)
                        {
                            if (!uniqueLineStyle.HasValue)
                                uniqueLineStyle = endBorder.LineStyle;
                            else if (uniqueLineStyle.Value != endBorder.LineStyle)
                                uniqueLineStyle = null;
                            if (!uniqueWeight.HasValue)
                                uniqueWeight = endBorder.Weight;
                            else if (uniqueWeight.Value != endBorder.Weight)
                                uniqueWeight = null;
                        }
                        else
                        {
                            // 终点没有border，使用默认值
                            uniqueLineStyle = null;
                            uniqueWeight = null;
                        }
                    }

                    // 使用唯一值或默认值
                    X1LineStyle finalLineStyle = uniqueLineStyle ?? BordersProxy.DefaultLineStyle;
                    XlBorderWeight finalWeight = uniqueWeight ?? BordersProxy.DefaultWeight;

                    // 直接对整个目标区间设置border（覆盖所有重叠部分）
                    borderStripModel.SetBorder(address.StartIndex, address.EndIndex, new Border
                    {
                        Color = value,
                        LineStyle = finalLineStyle,
                        Weight = finalWeight
                    });
                }
            }
        }
    }

    public X1LineStyle LineStyle
    {
        get
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);

            X1LineStyle? commonLineStyle = null;
            bool firstBorder = true;

            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // Use GetBorderIntervals to efficiently get overlapping intervals
                    List<IntervalWithValue<IBorder>> intervals =
                        borderStripModel.GetBorderIntervals(address.StartIndex, address.EndIndex);

                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (firstBorder)
                        {
                            commonLineStyle = border.LineStyle;
                            firstBorder = false;
                        }
                        else if (commonLineStyle != border.LineStyle)
                        {
                            return X1LineStyle.xlLineStyleNone; // Different styles found
                        }
                    }
                }
            }

            return commonLineStyle ?? X1LineStyle.xlLineStyleNone;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);
            //test
            {
                BorderStripAddress bsa = addresses[0];
                for (int i = 1; i < addresses.Count; i++)
                {
                    //Debug.Assert(bsa.EndIndex +1 == addresses[i].StartIndex);
                    bsa = addresses[i];
                }
            }
            //test
            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // 检查目标区间起点和终点的属性值
                    System.Drawing.Color? uniqueColor = null;
                    XlBorderWeight? uniqueWeight = null;

                    // 检查起点
                    IBorder? startBorder = borderStripModel.GetBorder(address.StartIndex);
                    if (startBorder != null)
                    {
                        uniqueColor = startBorder.Color;
                        uniqueWeight = startBorder.Weight;
                    }

                    // 检查终点（如果与起点不同）
                    if (address.EndIndex != address.StartIndex)
                    {
                        IBorder? endBorder = borderStripModel.GetBorder(address.EndIndex);
                        if (endBorder != null)
                        {
                            if (!uniqueColor.HasValue)
                                uniqueColor = endBorder.Color;
                            else if (uniqueColor.Value != endBorder.Color)
                                uniqueColor = null;
                            if (!uniqueWeight.HasValue)
                                uniqueWeight = endBorder.Weight;
                            else if (uniqueWeight.Value != endBorder.Weight)
                                uniqueWeight = null;
                        }
                        else
                        {
                            // 终点没有border，使用默认值
                            uniqueColor = null;
                            uniqueWeight = null;
                        }
                    }

                    // 使用唯一值或默认值
                    System.Drawing.Color finalColor = uniqueColor ?? BordersProxy.DefaultBorderColor;
                    XlBorderWeight finalWeight = uniqueWeight ?? BordersProxy.DefaultWeight;

                    // 直接对整个目标区间设置border（覆盖所有重叠部分）
                    borderStripModel.SetBorder(address.StartIndex, address.EndIndex, new Border
                    {
                        Color = finalColor,
                        LineStyle = value,
                        Weight = finalWeight
                    });
                }
            }
        }
    }

    public XlBorderWeight Weight
    {
        get
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);

            XlBorderWeight? commonWeight = null;
            bool firstBorder = true;

            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // Use GetBorderIntervals to efficiently get overlapping intervals
                    List<IntervalWithValue<IBorder>> intervals =
                        borderStripModel.GetBorderIntervals(address.StartIndex, address.EndIndex);

                    foreach (var interval in intervals)
                    {
                        IBorder border = interval.Value;
                        if (firstBorder)
                        {
                            commonWeight = border.Weight;
                            firstBorder = false;
                        }
                        else if (commonWeight != border.Weight)
                        {
                            return XlBorderWeight.xlThin; // Different weights found
                        }
                    }
                }
            }

            return commonWeight ?? XlBorderWeight.xlThin;
        }
        set
        {
            Worksheet worksheet = (Worksheet)Range.Worksheet;
            List<BorderStripAddress> addresses = BorderHelper.GetBorderStripAddresses(worksheet, Range, BorderIndex);

            foreach (var address in addresses)
            {
                IBorderStripModel? borderStripModel = address.Type switch
                {
                    BorderStripType.Row => worksheet.RowBorderStripModel,
                    BorderStripType.Column => worksheet.ColumnBorderStripModel,
                    _ => null
                };

                if (borderStripModel != null)
                {
                    // 检查目标区间起点和终点的属性值
                    System.Drawing.Color? uniqueColor = null;
                    X1LineStyle? uniqueLineStyle = null;

                    // 检查起点
                    IBorder? startBorder = borderStripModel.GetBorder(address.StartIndex);
                    if (startBorder != null)
                    {
                        uniqueColor = startBorder.Color;
                        uniqueLineStyle = startBorder.LineStyle;
                    }

                    // 检查终点（如果与起点不同）
                    if (address.EndIndex != address.StartIndex)
                    {
                        IBorder? endBorder = borderStripModel.GetBorder(address.EndIndex);
                        if (endBorder != null)
                        {
                            if (!uniqueColor.HasValue)
                                uniqueColor = endBorder.Color;
                            else if (uniqueColor.Value != endBorder.Color)
                                uniqueColor = null;
                            if (!uniqueLineStyle.HasValue)
                                uniqueLineStyle = endBorder.LineStyle;
                            else if (uniqueLineStyle.Value != endBorder.LineStyle)
                                uniqueLineStyle = null;
                        }
                        else
                        {
                            // 终点没有border，使用默认值
                            uniqueColor = null;
                            uniqueLineStyle = null;
                        }
                    }

                    // 使用唯一值或默认值
                    System.Drawing.Color finalColor = uniqueColor ?? BordersProxy.DefaultBorderColor;
                    X1LineStyle finalLineStyle = uniqueLineStyle ?? BordersProxy.DefaultLineStyle;

                    // 直接对整个目标区间设置border（覆盖所有重叠部分）
                    borderStripModel.SetBorder(address.StartIndex, address.EndIndex, new Border
                    {
                        Color = finalColor,
                        LineStyle = finalLineStyle,
                        Weight = value
                    });
                }
            }
        }
    }

    public bool Equals(IBorder? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        return Color.Equals(other.Color) &&
               LineStyle == other.LineStyle &&
               Weight == other.Weight;
    }

    public override bool Equals(object? obj)
    {
        return obj is BorderProxyForIndex border && Equals(border);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Color, LineStyle, Weight);
    }

    public object Clone()
    {
        throw new NotImplementedException();
    }
}

class BorderStripHelper
{
    public static ulong ConvertCellToRowBorderStrip(IWorksheet worksheet, int row, int column)
    {
        Debug.Assert(row >= 0 && row <= worksheet.MaxRowCount);
        //Debug.Assert(column >= 0 && column < worksheet.MaxColumnCount);
        return ((ulong)row) * (ulong)worksheet.MaxColumnCount + (ulong)column;
    }

    public static ulong ConvertCellToColumnBorderStrip(IWorksheet worksheet, int row, int column)
    {
        Debug.Assert(row >= 0 && row <= worksheet.MaxRowCount);
        //Debug.Assert(column >= 0 && column < worksheet.MaxColumnCount);
        return ((ulong)column * (ulong)worksheet.MaxRowCount + (ulong)row);
    }

    public static (int row, int column) ConvertRowBorderStripToCell(IWorksheet worksheet, ulong index)
    {
        return ((int)(index / (ulong)worksheet.MaxColumnCount), (int)(index % (ulong)worksheet.MaxColumnCount));
    }

    public static (int row, int column) ConvertColumnBorderStripToCell(IWorksheet worksheet, ulong index)
    {
        return ((int)(index % (ulong)worksheet.MaxRowCount), (int)(index / ((ulong)worksheet.MaxRowCount)));
    }
}