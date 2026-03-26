using Griddy.CalcEngine;

namespace Griddy.Spreadsheet;

/// <summary>
/// Used as a container for Microsoft Excel worksheet functions that can be called from code.
/// Similar to Excel's Application.WorksheetFunction object.
/// </summary>
public class WorksheetFunction
{
    private readonly RecursiveDescentEngine _calcEngine;

    /// <summary>
    /// Initializes a new instance of the WorksheetFunction class.
    /// </summary>
    /// <param name="calcEngine">The calculation engine to use for executing functions.</param>
    public WorksheetFunction(RecursiveDescentEngine calcEngine)
    {
        _calcEngine = calcEngine ?? throw new ArgumentNullException(nameof(calcEngine));
    }

    /// <summary>
    /// Executes a worksheet function by name with the provided arguments.
    /// </summary>
    private object? ExecuteFunction(string functionName, params object[] args)
    {
        try
        {
            // Build the function call expression
            var argStrings = args.Select(arg =>
            {
                if (arg == null) return "0";
                if (arg is string str) return $"\"{str.Replace("\"", "\"\"")}\"";
                if (arg is bool b) return b ? "TRUE" : "FALSE";
                if (arg is double || arg is int || arg is float || arg is decimal || arg is long || arg is short)
                    return arg.ToString() ?? "0";
                if (arg is System.Collections.IEnumerable enumerable && !(arg is string))
                {
                    // Handle ranges/arrays
                    var items = enumerable.Cast<object>().Select(item =>
                    {
                        if (item is string s) return $"\"{s.Replace("\"", "\"\"")}\"";
                        if (item is bool bl) return bl ? "TRUE" : "FALSE";
                        return item?.ToString() ?? "0";
                    });
                    return string.Join(",", items);
                }
                return arg.ToString() ?? "0";
            });

            var expression = $"{functionName}({string.Join(",", argStrings)})";
            return _calcEngine.Evaluate(expression);
        }
        catch (Exception ex)
        {
            return $"#ERROR: {ex.Message}";
        }
    }

    #region Math & Trig Functions

    /// <summary>
    /// Returns the sum of a collection of numbers.
    /// </summary>
    public object? Sum(params object[] args) => ExecuteFunction("SUM", args);

    /// <summary>
    /// Returns the sum of the cells specified by a given condition or criteria.
    /// </summary>
    public object? SumIf(object range, object criteria, object? sumRange = null)
    {
        if (sumRange == null)
            return ExecuteFunction("SUMIF", range, criteria);
        return ExecuteFunction("SUMIF", range, criteria, sumRange);
    }

    /// <summary>
    /// Returns the sum of the cells specified by multiple conditions or criteria.
    /// </summary>
    public object? SumIfs(object sumRange, params object[] args) => ExecuteFunction("SUMIFS", new object[] { sumRange }.Concat(args).ToArray());

    /// <summary>
    /// Returns the average (arithmetic mean) of the arguments.
    /// </summary>
    public object? Average(params object[] args) => ExecuteFunction("AVERAGE", args);

    /// <summary>
    /// Returns the average (arithmetic mean) of all cells in a range that meet a given criteria.
    /// </summary>
    public object? AverageIf(object range, object criteria, object? averageRange = null)
    {
        if (averageRange == null)
            return ExecuteFunction("AVERAGEIF", range, criteria);
        return ExecuteFunction("AVERAGEIF", range, criteria, averageRange);
    }

    /// <summary>
    /// Returns the average (arithmetic mean) of all cells that meet multiple criteria.
    /// </summary>
    public object? AverageIfs(object averageRange, params object[] args) => ExecuteFunction("AVERAGEIFS", new object[] { averageRange }.Concat(args).ToArray());

    /// <summary>
    /// Returns the maximum value in a list of arguments.
    /// </summary>
    public object? Max(params object[] args) => ExecuteFunction("MAX", args);

    /// <summary>
    /// Returns the minimum value in a list of arguments.
    /// </summary>
    public object? Min(params object[] args) => ExecuteFunction("MIN", args);

    /// <summary>
    /// Rounds a number to a specified number of digits.
    /// </summary>
    public object? Round(object number, object numDigits) => ExecuteFunction("ROUND", number, numDigits);

    /// <summary>
    /// Rounds a number down, toward zero.
    /// </summary>
    public object? RoundDown(object number, object numDigits) => ExecuteFunction("ROUNDDOWN", number, numDigits);

    /// <summary>
    /// Rounds a number up, away from zero.
    /// </summary>
    public object? RoundUp(object number, object numDigits) => ExecuteFunction("ROUNDUP", number, numDigits);

    /// <summary>
    /// Rounds a number to the nearest integer or to the nearest multiple of significance.
    /// </summary>
    public object? MRound(object number, object multiple) => ExecuteFunction("MROUND", number, multiple);

    /// <summary>
    /// Rounds a number up to the nearest integer or to the nearest multiple of significance.
    /// </summary>
    public object? Ceiling(object number, object significance) => ExecuteFunction("CEILING", number, significance);

    /// <summary>
    /// Rounds a number down, toward zero, to the nearest multiple of significance.
    /// </summary>
    public object? Floor(object number, object significance) => ExecuteFunction("FLOOR", number, significance);

    /// <summary>
    /// Rounds a number down to the nearest integer.
    /// </summary>
    public object? Int(object number) => ExecuteFunction("INT", number);

    /// <summary>
    /// Returns the absolute value of a number.
    /// </summary>
    public object? Abs(object number) => ExecuteFunction("ABS", number);

    /// <summary>
    /// Returns the square root of a number.
    /// </summary>
    public object? Sqrt(object number) => ExecuteFunction("SQRT", number);

    /// <summary>
    /// Returns a number raised to a power.
    /// </summary>
    public object? Power(object number, object power) => ExecuteFunction("POWER", number, power);

    /// <summary>
    /// Returns the product of the arguments.
    /// </summary>
    public object? Product(params object[] args) => ExecuteFunction("PRODUCT", args);

    /// <summary>
    /// Returns the natural logarithm of a number.
    /// </summary>
    public object? Ln(object number) => ExecuteFunction("LN", number);

    /// <summary>
    /// Returns the logarithm of a number to the base you specify.
    /// </summary>
    public object? Log(object number, object? @base = null)
    {
        if (@base == null)
            return ExecuteFunction("LOG", number);
        return ExecuteFunction("LOG", number, @base);
    }

    /// <summary>
    /// Returns the base-10 logarithm of a number.
    /// </summary>
    public object? Log10(object number) => ExecuteFunction("LOG10", number);

    /// <summary>
    /// Returns e raised to the power of a number.
    /// </summary>
    public object? Exp(object number) => ExecuteFunction("EXP", number);

    /// <summary>
    /// Returns the value of pi.
    /// </summary>
    public object? Pi() => ExecuteFunction("PI");

    /// <summary>
    /// Returns a random number between 0 and 1.
    /// </summary>
    public object? Rand() => ExecuteFunction("RAND");

    /// <summary>
    /// Returns a random number between the numbers you specify.
    /// </summary>
    public object? RandBetween(object bottom, object top) => ExecuteFunction("RANDBETWEEN", bottom, top);

    /// <summary>
    /// Returns the sine of an angle.
    /// </summary>
    public object? Sin(object number) => ExecuteFunction("SIN", number);

    /// <summary>
    /// Returns the cosine of an angle.
    /// </summary>
    public object? Cos(object number) => ExecuteFunction("COS", number);

    /// <summary>
    /// Returns the tangent of an angle.
    /// </summary>
    public object? Tan(object number) => ExecuteFunction("TAN", number);

    /// <summary>
    /// Returns the arcsine of a number.
    /// </summary>
    public object? Asin(object number) => ExecuteFunction("ASIN", number);

    /// <summary>
    /// Returns the arccosine of a number.
    /// </summary>
    public object? Acos(object number) => ExecuteFunction("ACOS", number);

    /// <summary>
    /// Returns the arctangent of a number.
    /// </summary>
    public object? Atan(object number) => ExecuteFunction("ATAN", number);

    /// <summary>
    /// Returns the arctangent from x- and y-coordinates.
    /// </summary>
    public object? Atan2(object xNum, object yNum) => ExecuteFunction("ATAN2", xNum, yNum);

    /// <summary>
    /// Converts radians to degrees.
    /// </summary>
    public object? Degrees(object angle) => ExecuteFunction("DEGREES", angle);

    /// <summary>
    /// Converts degrees to radians.
    /// </summary>
    public object? Radians(object angle) => ExecuteFunction("RADIANS", angle);

    #endregion

    #region Logical Functions

    /// <summary>
    /// Returns one value if a condition you specify evaluates to TRUE and another value if it evaluates to FALSE.
    /// </summary>
    public object? If(object logicalTest, object valueIfTrue, object? valueIfFalse = null)
    {
        if (valueIfFalse == null)
            return ExecuteFunction("IF", logicalTest, valueIfTrue);
        return ExecuteFunction("IF", logicalTest, valueIfTrue, valueIfFalse);
    }

    /// <summary>
    /// Returns TRUE if all arguments are TRUE; returns FALSE if any argument is FALSE.
    /// </summary>
    public object? And(params object[] args) => ExecuteFunction("AND", args);

    /// <summary>
    /// Returns TRUE if any argument is TRUE; returns FALSE if all arguments are FALSE.
    /// </summary>
    public object? Or(params object[] args) => ExecuteFunction("OR", args);

    /// <summary>
    /// Reverses the logic of its argument.
    /// </summary>
    public object? Not(object logical) => ExecuteFunction("NOT", logical);

    /// <summary>
    /// Returns TRUE.
    /// </summary>
    public object? True() => ExecuteFunction("TRUE");

    /// <summary>
    /// Returns FALSE.
    /// </summary>
    public object? False() => ExecuteFunction("FALSE");

    /// <summary>
    /// Returns value_if_error if expression is an error and the value of the expression itself otherwise.
    /// </summary>
    public object? IfError(object value, object valueIfError) => ExecuteFunction("IFERROR", value, valueIfError);

    /// <summary>
    /// Returns the value you specify if the expression resolves to #N/A, otherwise returns the result of the expression.
    /// </summary>
    public object? IfNa(object value, object valueIfNa) => ExecuteFunction("IFNA", value, valueIfNa);

    /// <summary>
    /// Returns a logical exclusive OR of all arguments.
    /// </summary>
    public object? Xor(params object[] args) => ExecuteFunction("XOR", args);

    #endregion

    #region Text Functions

    /// <summary>
    /// Joins together two or more text strings.
    /// </summary>
    public object? Concat(params object[] args) => ExecuteFunction("CONCAT", args);

    /// <summary>
    /// Joins together two or more text strings.
    /// </summary>
    public object? Concatenate(params object[] args) => ExecuteFunction("CONCATENATE", args);

    /// <summary>
    /// Returns the leftmost characters from a text value.
    /// </summary>
    public object? Left(object text, object? numChars = null)
    {
        if (numChars == null)
            return ExecuteFunction("LEFT", text);
        return ExecuteFunction("LEFT", text, numChars);
    }

    /// <summary>
    /// Returns the leftmost characters from a text value, based on the number of bytes you specify.
    /// </summary>
    public object? LeftB(object text, object? numBytes = null)
    {
        if (numBytes == null)
            return ExecuteFunction("LEFTB", text);
        return ExecuteFunction("LEFTB", text, numBytes);
    }

    /// <summary>
    /// Returns the rightmost characters from a text value.
    /// </summary>
    public object? Right(object text, object? numChars = null)
    {
        if (numChars == null)
            return ExecuteFunction("RIGHT", text);
        return ExecuteFunction("RIGHT", text, numChars);
    }

    /// <summary>
    /// Returns the rightmost characters from a text value, based on the number of bytes you specify.
    /// </summary>
    public object? RightB(object text, object? numBytes = null)
    {
        if (numBytes == null)
            return ExecuteFunction("RIGHTB", text);
        return ExecuteFunction("RIGHTB", text, numBytes);
    }

    /// <summary>
    /// Returns the number of characters in a text string.
    /// </summary>
    public object? Len(object text) => ExecuteFunction("LEN", text);

    /// <summary>
    /// Returns the number of bytes used to represent the characters in a text string.
    /// </summary>
    public object? LenB(object text) => ExecuteFunction("LENB", text);

    /// <summary>
    /// Converts text to lowercase.
    /// </summary>
    public object? Lower(object text) => ExecuteFunction("LOWER", text);

    /// <summary>
    /// Converts text to uppercase.
    /// </summary>
    public object? Upper(object text) => ExecuteFunction("UPPER", text);

    /// <summary>
    /// Converts a text string to proper case; the first letter in each word in uppercase, and all other letters to lowercase.
    /// </summary>
    public object? Proper(object text) => ExecuteFunction("PROPER", text);

    /// <summary>
    /// Removes all spaces from text except for single spaces between words.
    /// </summary>
    public object? Trim(object text) => ExecuteFunction("TRIM", text);

    /// <summary>
    /// Removes all nonprintable characters from text.
    /// </summary>
    public object? Clean(object text) => ExecuteFunction("CLEAN", text);

    /// <summary>
    /// Finds one text value within another (case-sensitive).
    /// </summary>
    public object? Find(object findText, object withinText, object? startNum = null)
    {
        if (startNum == null)
            return ExecuteFunction("FIND", findText, withinText);
        return ExecuteFunction("FIND", findText, withinText, startNum);
    }

    /// <summary>
    /// Finds one text string within another text string (not case-sensitive).
    /// </summary>
    public object? Search(object findText, object withinText, object? startNum = null)
    {
        if (startNum == null)
            return ExecuteFunction("SEARCH", findText, withinText);
        return ExecuteFunction("SEARCH", findText, withinText, startNum);
    }

    /// <summary>
    /// Replaces part of a text string, based on the number of characters you specify, with a different text string.
    /// </summary>
    public object? Replace(object oldText, object startNum, object numChars, object newText) => ExecuteFunction("REPLACE", oldText, startNum, numChars, newText);

    /// <summary>
    /// Substitutes new text for old text in a text string.
    /// </summary>
    public object? Substitute(object text, object oldText, object newText, object? instanceNum = null)
    {
        if (instanceNum == null)
            return ExecuteFunction("SUBSTITUTE", text, oldText, newText);
        return ExecuteFunction("SUBSTITUTE", text, oldText, newText, instanceNum);
    }

    /// <summary>
    /// Converts a number to text, using the $ (dollar) currency format.
    /// </summary>
    public object? Dollar(object number, object? decimals = null)
    {
        if (decimals == null)
            return ExecuteFunction("DOLLAR", number);
        return ExecuteFunction("DOLLAR", number, decimals);
    }

    /// <summary>
    /// Converts a number to text with a fixed number of decimals.
    /// </summary>
    public object? Fixed(object number, object? decimals = null, object? noCommas = null)
    {
        if (decimals == null && noCommas == null)
            return ExecuteFunction("FIXED", number);
        if (noCommas == null)
            return ExecuteFunction("FIXED", number, decimals);
        return ExecuteFunction("FIXED", number, decimals, noCommas);
    }

    /// <summary>
    /// Converts a text string that represents a number to a number.
    /// </summary>
    public object? Value(object text) => ExecuteFunction("VALUE", text);

    /// <summary>
    /// Checks to see if two text values are identical.
    /// </summary>
    public object? Exact(object text1, object text2) => ExecuteFunction("EXACT", text1, text2);

    /// <summary>
    /// Repeats text a given number of times.
    /// </summary>
    public object? Rept(object text, object numberTimes) => ExecuteFunction("REPT", text, numberTimes);

    #endregion

    #region Statistical Functions

    /// <summary>
    /// Counts how many numbers are in the list of arguments.
    /// </summary>
    public object? Count(params object[] args) => ExecuteFunction("COUNT", args);

    /// <summary>
    /// Counts how many values are in the list of arguments.
    /// </summary>
    public object? CountA(params object[] args) => ExecuteFunction("COUNTA", args);

    /// <summary>
    /// Counts the number of empty cells in a specified range of cells.
    /// </summary>
    public object? CountBlank(object range) => ExecuteFunction("COUNTBLANK", range);

    /// <summary>
    /// Counts the number of cells within a range that meet the given condition.
    /// </summary>
    public object? CountIf(object range, object criteria) => ExecuteFunction("COUNTIF", range, criteria);

    /// <summary>
    /// Counts the number of cells specified by a given set of conditions or criteria.
    /// </summary>
    public object? CountIfs(object range, params object[] args) => ExecuteFunction("COUNTIFS", new object[] { range }.Concat(args).ToArray());

    /// <summary>
    /// Returns the median of the given numbers.
    /// </summary>
    public object? Median(params object[] args) => ExecuteFunction("MEDIAN", args);

    /// <summary>
    /// Returns the mode of a set of data.
    /// </summary>
    public object? Mode(params object[] args) => ExecuteFunction("MODE", args);

    /// <summary>
    /// Estimates standard deviation based on a sample.
    /// </summary>
    public object? StDev(params object[] args) => ExecuteFunction("STDEV", args);

    /// <summary>
    /// Calculates standard deviation based on the entire population.
    /// </summary>
    public object? StDevP(params object[] args) => ExecuteFunction("STDEVP", args);

    /// <summary>
    /// Estimates variance based on a sample.
    /// </summary>
    public object? Var(params object[] args) => ExecuteFunction("VAR", args);

    /// <summary>
    /// Calculates variance based on the entire population.
    /// </summary>
    public object? VarP(params object[] args) => ExecuteFunction("VARP", args);

    /// <summary>
    /// Returns the k-th largest value in a data set.
    /// </summary>
    public object? Large(object array, object k) => ExecuteFunction("LARGE", array, k);

    /// <summary>
    /// Returns the k-th smallest value in a data set.
    /// </summary>
    public object? Small(object array, object k) => ExecuteFunction("SMALL", array, k);

    /// <summary>
    /// Returns the rank of a number in a list of numbers.
    /// </summary>
    public object? Rank(object number, object refObj, object? order = null)
    {
        if (order == null)
            return ExecuteFunction("RANK", number, refObj);
        return ExecuteFunction("RANK", number, refObj, order);
    }

    /// <summary>
    /// Returns the percentile of a value in a data set.
    /// </summary>
    public object? Percentile(object array, object k) => ExecuteFunction("PERCENTILE", array, k);

    /// <summary>
    /// Returns the quartile of a data set.
    /// </summary>
    public object? Quartile(object array, object quart) => ExecuteFunction("QUARTILE", array, quart);

    #endregion

    #region Lookup & Reference Functions

    /// <summary>
    /// Looks up a value in the leftmost column of a table, and then returns a value in the same row from a column you specify.
    /// </summary>
    public object? VLookup(object lookupValue, object tableArray, object colIndexNum, object? rangeLookup = null)
    {
        if (rangeLookup == null)
            return ExecuteFunction("VLOOKUP", lookupValue, tableArray, colIndexNum);
        return ExecuteFunction("VLOOKUP", lookupValue, tableArray, colIndexNum, rangeLookup);
    }

    /// <summary>
    /// Looks up a value in the top row of a table or array of values and returns the value in the same column from a row you specify.
    /// </summary>
    public object? HLookup(object lookupValue, object tableArray, object rowIndexNum, object? rangeLookup = null)
    {
        if (rangeLookup == null)
            return ExecuteFunction("HLOOKUP", lookupValue, tableArray, rowIndexNum);
        return ExecuteFunction("HLOOKUP", lookupValue, tableArray, rowIndexNum, rangeLookup);
    }

    /// <summary>
    /// Returns a value or reference of the cell at the intersection of a particular row and column, in a given range.
    /// </summary>
    public object? Index(object array, object rowNum, object? columnNum = null)
    {
        if (columnNum == null)
            return ExecuteFunction("INDEX", array, rowNum);
        return ExecuteFunction("INDEX", array, rowNum, columnNum);
    }

    /// <summary>
    /// Returns the relative position of an item in an array that matches a specified value.
    /// </summary>
    public object? Match(object lookupValue, object lookupArray, object? matchType = null)
    {
        if (matchType == null)
            return ExecuteFunction("MATCH", lookupValue, lookupArray);
        return ExecuteFunction("MATCH", lookupValue, lookupArray, matchType);
    }

    /// <summary>
    /// Looks up values in a vector or array.
    /// </summary>
    public object? Lookup(object lookupValue, object lookupVector, object? resultVector = null)
    {
        if (resultVector == null)
            return ExecuteFunction("LOOKUP", lookupValue, lookupVector);
        return ExecuteFunction("LOOKUP", lookupValue, lookupVector, resultVector);
    }

    /// <summary>
    /// Chooses a value or action to perform from a list of values, based on an index number.
    /// </summary>
    public object? Choose(object indexNum, params object[] values) => ExecuteFunction("CHOOSE", new object[] { indexNum }.Concat(values).ToArray());

    #endregion

    #region Date & Time Functions

    /// <summary>
    /// Returns the serial number of the current date.
    /// </summary>
    public object? Today() => ExecuteFunction("TODAY");

    /// <summary>
    /// Returns the serial number of the current date and time.
    /// </summary>
    public object? Now() => ExecuteFunction("NOW");

    /// <summary>
    /// Returns the serial number of a particular date.
    /// </summary>
    public object? Date(object year, object month, object day) => ExecuteFunction("DATE", year, month, day);

    /// <summary>
    /// Returns the year of a date value.
    /// </summary>
    public object? Year(object serialNumber) => ExecuteFunction("YEAR", serialNumber);

    /// <summary>
    /// Returns the month of a date value.
    /// </summary>
    public object? Month(object serialNumber) => ExecuteFunction("MONTH", serialNumber);

    /// <summary>
    /// Returns the day of a date value.
    /// </summary>
    public object? Day(object serialNumber) => ExecuteFunction("DAY", serialNumber);

    /// <summary>
    /// Returns the hour of a time value.
    /// </summary>
    public object? Hour(object serialNumber) => ExecuteFunction("HOUR", serialNumber);

    /// <summary>
    /// Returns the minute of a time value.
    /// </summary>
    public object? Minute(object serialNumber) => ExecuteFunction("MINUTE", serialNumber);

    /// <summary>
    /// Returns the second of a time value.
    /// </summary>
    public object? Second(object serialNumber) => ExecuteFunction("SECOND", serialNumber);

    /// <summary>
    /// Returns the serial number of a particular time.
    /// </summary>
    public object? Time(object hour, object minute, object second) => ExecuteFunction("TIME", hour, minute, second);

    /// <summary>
    /// Returns the day of the week corresponding to a date.
    /// </summary>
    public object? Weekday(object serialNumber, object? returnType = null)
    {
        if (returnType == null)
            return ExecuteFunction("WEEKDAY", serialNumber);
        return ExecuteFunction("WEEKDAY", serialNumber, returnType);
    }

    /// <summary>
    /// Returns the week number of a specific date.
    /// </summary>
    public object? WeekNum(object serialNumber, object? returnType = null)
    {
        if (returnType == null)
            return ExecuteFunction("WEEKNUM", serialNumber);
        return ExecuteFunction("WEEKNUM", serialNumber, returnType);
    }

    /// <summary>
    /// Returns the number of whole workdays between two dates.
    /// </summary>
    public object? NetworkDays(object startDate, object endDate, object? holidays = null)
    {
        if (holidays == null)
            return ExecuteFunction("NETWORKDAYS", startDate, endDate);
        return ExecuteFunction("NETWORKDAYS", startDate, endDate, holidays);
    }

    /// <summary>
    /// Returns the serial number of the date before or after a specified number of workdays.
    /// </summary>
    public object? WorkDay(object startDate, object days, object? holidays = null)
    {
        if (holidays == null)
            return ExecuteFunction("WORKDAY", startDate, days);
        return ExecuteFunction("WORKDAY", startDate, days, holidays);
    }

    #endregion

    #region Information Functions

    /// <summary>
    /// Returns TRUE if the value is blank.
    /// </summary>
    public object? IsBlank(object value) => ExecuteFunction("ISBLANK", value);

    /// <summary>
    /// Returns TRUE if the value is any error value except #N/A.
    /// </summary>
    public object? IsErr(object value) => ExecuteFunction("ISERR", value);

    /// <summary>
    /// Returns TRUE if the value is any error value.
    /// </summary>
    public object? IsError(object value) => ExecuteFunction("ISERROR", value);

    /// <summary>
    /// Returns TRUE if the value is the #N/A error value.
    /// </summary>
    public object? IsNa(object value) => ExecuteFunction("ISNA", value);

    /// <summary>
    /// Returns TRUE if the value is a number.
    /// </summary>
    public object? IsNumber(object value) => ExecuteFunction("ISNUMBER", value);

    /// <summary>
    /// Returns TRUE if the value is text.
    /// </summary>
    public object? IsText(object value) => ExecuteFunction("ISTEXT", value);

    /// <summary>
    /// Returns TRUE if the value is a logical value.
    /// </summary>
    public object? IsLogical(object value) => ExecuteFunction("ISLOGICAL", value);

    /// <summary>
    /// Returns TRUE if the value refers to a reference.
    /// </summary>
    public object? IsRef(object value) => ExecuteFunction("ISREF", value);

    #endregion

    #region Additional Functions

    // Note: The following functions are listed in the Excel documentation but may not be implemented in the calculation engine yet.
    // They are included for completeness and will return an error if called before the corresponding function is registered.

    /// <summary>
    /// Returns the sum of the products of corresponding array components.
    /// </summary>
    public object? SumProduct(params object[] args) => ExecuteFunction("SUMPRODUCT", args);

    /// <summary>
    /// Returns the sum of the squares of the arguments.
    /// </summary>
    public object? SumSq(params object[] args) => ExecuteFunction("SUMSQ", args);

    /// <summary>
    /// Returns the subtotal in a list or database.
    /// </summary>
    public object? Subtotal(object functionNum, params object[] args) => ExecuteFunction("SUBTOTAL", new object[] { functionNum }.Concat(args).ToArray());

    /// <summary>
    /// Returns the transpose of an array.
    /// </summary>
    public object? Transpose(object array) => ExecuteFunction("TRANSPOSE", array);

    #endregion
}