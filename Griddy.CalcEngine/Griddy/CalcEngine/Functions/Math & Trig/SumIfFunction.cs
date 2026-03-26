namespace Griddy.CalcEngine.Functions;

internal class SumIfFunction : CriteriaBasedFunction
{
    public override string Name => "SUMIF";

    protected override object ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length < 2 || arguments.Length > 3)
        {
            throw new ArgumentException("SUMIF function requires 2 or 3 arguments.");
        }

        // Get range and criteria
        object rangeArg = arguments[0];
        object criteriaArg = arguments[1];
        object? sumRangeArg = arguments.Length == 3 ? arguments[2] : null;

        // Flatten range to a list
        List<object> rangeValues = FlattenToEnumerable(rangeArg).ToList();
        
        // Flatten sum_range if provided, otherwise use range
        List<object> sumValues = sumRangeArg != null 
            ? FlattenToEnumerable(sumRangeArg).ToList() 
            : rangeValues;

        // Ensure both lists have the same length
        if (rangeValues.Count != sumValues.Count)
        {
            throw new ArgumentException("Range and sum_range must have the same size.");
        }

        // Parse criteria
        var criteria = ParseCriteria(criteriaArg);

        // Sum matching values
        double sum = 0;
        for (int i = 0; i < rangeValues.Count; i++)
        {
            if (MatchesCriteria(rangeValues[i], criteria))
            {
                try
                {
                    sum += Convert.ToDouble(sumValues[i]);
                }
                catch
                {
                    // Skip non-numeric values in sum_range
                }
            }
        }

        return sum;
    }
}