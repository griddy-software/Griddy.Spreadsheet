namespace Griddy.CalcEngine.Functions;

internal class CountIfFunction : CriteriaBasedFunction
{
    public override string Name => "COUNTIF";

    protected override object ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length != 2)
        {
            throw new ArgumentException("COUNTIF function requires 2 arguments.");
        }

        // Get range and criteria
        object rangeArg = arguments[0];
        object criteriaArg = arguments[1];

        // Flatten range to a list
        List<object> rangeValues = FlattenToEnumerable(rangeArg).ToList();

        // Parse criteria
        var criteria = ParseCriteria(criteriaArg);

        // Count matching values
        int count = 0;
        foreach (var value in rangeValues)
        {
            if (MatchesCriteria(value, criteria))
            {
                count++;
            }
        }

        return count;
    }
}

