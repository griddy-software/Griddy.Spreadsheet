namespace Griddy.CalcEngine.Functions;

internal class SumIfsFunction : CriteriaBasedFunction
{
    public override string Name => "SUMIFS";

    protected override object ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length < 3 || arguments.Length % 2 == 0)
        {
            throw new ArgumentException("SUMIFS function requires at least 3 arguments (sum_range, criteria_range1, criteria1, ...), and must have an odd number of arguments.");
        }

        // First argument is the sum_range
        object sumRangeArg = arguments[0];
        List<object> sumValues = FlattenToEnumerable(sumRangeArg).ToList();

        // Remaining arguments are pairs of (criteria_range, criteria)
        var criteriaPairs = new List<(List<object> range, object criteria)>();
        for (int i = 1; i < arguments.Length; i += 2)
        {
            object criteriaRangeArg = arguments[i];
            object criteriaArg = arguments[i + 1];

            List<object> criteriaRangeValues = FlattenToEnumerable(criteriaRangeArg).ToList();
            
            // Ensure criteria_range has the same length as sum_range
            if (criteriaRangeValues.Count != sumValues.Count)
            {
                throw new ArgumentException($"Criteria range {i / 2 + 1} must have the same size as sum_range.");
            }

            criteriaPairs.Add((criteriaRangeValues, criteriaArg));
        }

        // Parse all criteria
        var parsedCriteria = criteriaPairs.Select(pair => ParseCriteria(pair.criteria)).ToList();

        // Sum values where all criteria match
        double sum = 0;
        for (int i = 0; i < sumValues.Count; i++)
        {
            // Check if all criteria match for this row
            bool allMatch = true;
            for (int j = 0; j < criteriaPairs.Count; j++)
            {
                if (!MatchesCriteria(criteriaPairs[j].range[i], parsedCriteria[j]))
                {
                    allMatch = false;
                    break;
                }
            }

            if (allMatch)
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