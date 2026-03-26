namespace Griddy.Spreadsheet.Common;

public static class DoubleExtensions
{
    public static bool IsApproximatelyEqual(this double value1, double value2, double tolerance = 1e-9)
    {
        return Math.Abs(value1 - value2) < tolerance;
    }
}

public static class FloatExtensions
{
    public static bool IsApproximatelyEqual(this float value1, float value2, float tolerance = 1e-9f)
    {
        return Math.Abs(value1 - value2) < tolerance;
    }
}