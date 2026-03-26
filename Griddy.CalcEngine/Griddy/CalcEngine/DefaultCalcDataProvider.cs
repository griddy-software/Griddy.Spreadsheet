using Griddy.Spreadsheet;

namespace Griddy.CalcEngine
{
    internal class DefaultCalcDataProvider : ICalcDataProvider
    {
        private readonly Dictionary<string, object?> _data = new();
        public object GetValue(string key)
        {
            if (key.IndexOf(':') > 0)
            {
                var range = key.Split(':');
                if (range.Length == 2)
                {
                    var start = range[0];
                    var end = range[1];
                    // Get values for the entire range
                    return GetRangeValues(start, end);
                }
            }
            _data.TryGetValue(key, out var value);

            return value;
        }

        private List<object?> GetRangeValues(string start, string end)
        {
            var values = new List<object?>();
            // Assuming keys are in the format "A1", "A2", ..., "B1", "B2", etc.

            CellAddress startCellAddress = new CellAddress(start);
            CellAddress endCellAddress = new CellAddress(end);
            int startColumn = startCellAddress.ColumnIndex;
            int startRow = startCellAddress.RowIndex + 1;
            int endColumn = endCellAddress.ColumnIndex;
            int endRow = endCellAddress.RowIndex + 1;
            for (int col = startColumn; col <= endColumn; col++)
            {
                for (int row = startRow; row <= endRow; row++)
                {
                    string colLetter = CellReference.ConvertNumberToColString(col);

                    var key = $"{colLetter}{row}";
                    if (_data.TryGetValue(key, out var value))
                    {
                        values.Add(value);
                    }
                    else
                    {
                        values.Add(null); // or some default value
                    }
                }
            }
            return values;
        }

        public void SetValue(string key, object? value)
        {
            _data[key] = value;
        }
    }
}
