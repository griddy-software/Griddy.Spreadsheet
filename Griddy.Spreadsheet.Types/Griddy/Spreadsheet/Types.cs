namespace Griddy.Spreadsheet;

public enum BordersPosition
{
}

public enum XlBordersIndex
{
    xlDiagonalDown = 5, //	Border running from the upper-left corner to the lower-right of each cell in the range.
    xlDiagonalUp = 6, //	Border running from the lower-left corner to the upper-right of each cell in the range.
    xlEdgeBottom = 9, //	Border at the bottom of the range.
    xlEdgeLeft = 7, //	Border at the left edge of the range.
    xlEdgeRight = 10, //	Border at the right edge of the range.
    xlEdgeTop = 8, //	Border at the top of the range.
    xlInsideHorizontal = 12, //	Horizontal borders for all cells in the range except borders on the outside of the range.
    xlInsideVertical = 11, //	Vertical borders for all the cells in the range except borders on the outside of the range.
}

public enum XlColorIndex
{
    xlColorIndexAutomatic = -4105, //	Automatic color.
    xlColorIndexNone = -4142 //	No color.
}

public enum X1LineStyle
{
    xlContinuous = 1, //	Continuous line.
    xlDash = -4115, //	Dashed line.
    xlDashDot = 4, //	Alternating dashes and dots.
    xlDashDotDot = 5, //	Dash followed by two dots.
    xlDot = -4118, //	Dotted line.
    xlDouble = -4119, //	Double line.
    xlLineStyleNone = -4142, //	No line.
    xlSlantDashDot = 13, //	Slanted dashes.
}

public enum XlBorderWeight
{
    xlHairline = 1, //	Hairline (thinnest border).
    xlMedium = -4138, //	Medium.
    xlThick = 4, //	Thick (widest border).
    xlThin = 2, //	Thin.
}

public enum XlReferenceStyle
{
    xlA1 = 1,
    xlR1C1 = -4159,
}

public enum XlPattern
{
    xlPatternAutomatic = -4105, //	Automatic pattern.
    xlPatternChecker = 9, //	Checkerboard pattern.
    xlPatternCrissCross = 16, //	Crisscross pattern.
    xlPatternDown = -4121, //	Downward diagonal pattern.
    xlPatternGray16 = 17, //	16% gray pattern.
    xlPatternGray25 = -4124, //	25% gray pattern.
    xlPatternGray50 = -4125, //	50% gray pattern.
    xlPatternGray75 = -4126, //	75% gray pattern.
    xlPatternGray8 = 18, //	8% gray pattern.
    xlPatternGrid = 15, //	Grid pattern.
    xlPatternHorizontal = -4128, //	Horizontal line pattern.
    xlPatternLightDown = 13, //	Light downward diagonal pattern.
    xlPatternLightHorizontal = 11, //	Light horizontal line pattern.
    xlPatternLightUp = 14, //	Light upward diagonal pattern.
    xlPatternLightVertical = 12, //	Light vertical line pattern.
    xlPatternNone = -4142, //	No pattern.
    xlPatternSolid = 1, //	Solid pattern.
    xlPatternUp = -4162, //	Upward diagonal pattern.
    xlPatternVertical = -4166, //	Vertical line pattern.
}

public enum XlHAlign
{
    xlHAlignCenter = -4108, //	Center alignment.
    xlHAlignCenterAcrossSelection = 7, //	Center across selection alignment.
    xlHAlignDistributed = -4117, //	Distributed alignment.
    xlHAlignFill = 5, //	Fill alignment.
    xlHAlignGeneral = 1, //	General alignment.
    xlHAlignJustify = -4130, //	Justify alignment.
    xlHAlignLeft = -4131, //	Left alignment.
    xlHAlignRight = -4152, //	Right alignment.
}

public enum XlVAlign
{
    xlVAlignBottom = -4107, //	Bottom alignment.
    xlVAlignCenter = -4108, //	Center alignment.
    xlVAlignDistributed = -4117, //	Distributed alignment.
    xlVAlignJustify = -4130, //	Justify alignment.
    xlVAlignTop = -4160, //	Top alignment.
}

public enum XlFormatConditionType
{
    xlAboveAverageCondition = 12, //	Above average condition
    xlBlanksCondition = 10, //	Blanks condition
    xlCellValue = 1, //	Cell value
    xlColorScale = 3, //	Color scale
    xlDataBar = 4, //	DataBar
    xlErrorsCondition = 16, //	Errors condition
    xlExpression = 2, //	Expression
    xlIconSet = 6, //	Icon set
    xlNoBlanksCondition = 13, //	No blanks condition
    xlNoErrorsCondition = 17, //	No errors condition
    xlTextString = 9, //	Text string
    xlTimePeriod = 11, //	Time period
    xlTop10 = 5, //	Top 10 values
    xlUniqueValues = 8 //	Unique values
}

public enum XlFormatConditionOperator
{
    xlBetween = 1, //	Between. Can be used only if two formulas are provided.
    xlEqual = 3, //	Equal.
    xlGreater = 5, //	Greater than.
    xlGreaterEqual = 7, //	Greater than or equal to.
    xlLess = 6, //	Less than.
    xlLessEqual = 8, //	Less than or equal to.
    xlNotBetween = 2, //	Not between. Can be used only if two formulas are provided.
    xlNotEqual = 4 //	Not equal.
}

public enum XlOrientation
{
    xlDownward = -4170, //	Text runs downward.
    xlHorizontal = -4128, //	Text runs horizontally.
    xlUpward = -4171, //	Text runs upward.
    xlVertical = -4166 //	Text runs downward and is centered in the cell.
}

public enum XlInsertShiftDirection
{

    xlDown = -4121,
    xlToRight = -4161
}

public enum XlInsertFormatOrigin
{
    //	Copy the format from cells above and/or to the left.
    xlFormatFromLeftOrAbove = 0,
    //	Copy the format from cells below and/or to the right.
    xlFormatFromRightOrBelow = 1
}

public enum XlDeleteShiftDirection
{
    //	Cells are shifted to the left.
    xlShiftToLeft = -4159,
    //	Cells are shifted up.
    xlShiftUp = -4162
}


public enum XlDataSeriesType
{
    //	Fill series according to AutoFill settings.
    xlAutoFill = 4,
    //	Fill with date values.
    xlChronological = 3,
    //	Extend values, assuming an additive progression (for example, '1, 2' is extended as '3, 4, 5').
    xlDataSeriesLinear = -4132,
    //	Extend values, assuming a multiplicative progression (for example, '1, 2' is extended as '4, 8, 16').
    xlGrowth = 2
}

public enum XlDataSeriesDate
{
    // Day
    xlDay = 1,
    // Month
    xlMonth = 3,
    // Weekdays
    xlWeekday = 2,
    // Year
    xlYear = 4
}