namespace Griddy.CalcEngine.Functions;

internal class CountIfsFunction : CriteriaBasedFunction
{
    public override string Name => "COUNTIFS";

    protected override object ExecuteInternal(CalcContext calcContext, object[]? arguments)
    {
        if (arguments == null || arguments.Length < 2 || arguments.Length % 2 != 0)
        {
            throw new ArgumentException("COUNTIFS function requires at least 2 arguments (criteria_range1, criteria1, criteria_range2, criteria2, ...), and must have an even number of arguments.");
        }

        // Arguments are pairs of (criteria_range, criteria)
        var criteriaPairs = new List<(List<object> range, object criteria)>();
        for (int i = 0; i < arguments.Length; i += 2)
        {
            object criteriaRangeArg = arguments[i];
            object criteriaArg = arguments[i + 1];

            List<object> criteriaRangeValues = FlattenToEnumerable(criteriaRangeArg).ToList();
            criteriaPairs.Add((criteriaRangeValues, criteriaArg));
        }

        // Ensure all criteria ranges have the same length
        if (criteriaPairs.Count > 1)
        {
            int firstLength = criteriaPairs[0].range.Count;
            for (int i = 1; i < criteriaPairs.Count; i++)
            {
                if (criteriaPairs[i].range.Count != firstLength)
                {
                    throw new ArgumentException($"All criteria ranges must have the same size.");
                }
            }
        }

        // Parse all criteria
        var parsedCriteria = criteriaPairs.Select(pair => ParseCriteria(pair.criteria)).ToList();

        // Count rows where all criteria match
        int count = 0;
        int rowCount = criteriaPairs[0].range.Count;
        
        for (int i = 0; i < rowCount; i++)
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
                count++;
            }
        }

        return count;
    }
}

