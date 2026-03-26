using System.Collections;

namespace Griddy.Spreadsheet;

public partial class Range
{
    private class BordersPrivateProxy:IBorders
    {
        public IBorder this[XlBordersIndex index]
        {
            get => throw new NotImplementedException();
            set => throw new NotImplementedException();
        }

        public Color? Color { get; set; }
        public X1LineStyle? LineStyle { get; set; }
        public XlBorderWeight? Weight { get; set; }
        
        private IRange Range;
        private IWorksheet Worksheet => Range.Worksheet;
        private Worksheet WorksheetImpl => (Worksheet)Worksheet;
        public static IBorders Create(IRange range) => new BordersPrivateProxy(range);

        public BordersPrivateProxy(IRange range)
        {
            Range = range;
        }
        public IEnumerator<IBorder> GetEnumerator()
        {
            throw new NotImplementedException();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public bool Equals(IBorders? other)
        {
            throw new NotImplementedException();
        }

        public object Clone()
        {
            throw new NotImplementedException();
        }
    }
}