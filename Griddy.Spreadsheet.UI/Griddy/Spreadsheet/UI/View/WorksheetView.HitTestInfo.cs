using System.Globalization;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    /// <summary>
    /// hit test information
    /// </summary>
    public sealed class HitTestInfo
    {
        
        public static readonly HitTestInfo Nowhere = new();

        internal HitTestInfo()
        {
            Type = HitTestType.None;
            TypeInternal = HitTestTypeInternal.None;
        }
        
        public int ColumnIndex { get; set; }
        public int RowIndex { get; set; }

        /// <summary>
        /// Gets the type of the hit test.
        /// </summary>
        public HitTestType Type { get; init; }

        internal HitTestTypeInternal TypeInternal { get; init; }

        public override bool Equals(object? obj)
        {
            if (obj is HitTestInfo hti)
            {
                return (Type == hti.Type &&
                        RowIndex == hti.RowIndex &&
                        ColumnIndex == hti.ColumnIndex);
            }

            return false;
        }

        public override int GetHashCode() => HashCode.Combine(Type, RowIndex, ColumnIndex);

        public override string ToString()
        {
            return "{ RangeType:" + Type.ToString() + ", Column:" + ColumnIndex.ToString(CultureInfo.CurrentCulture) +
                   ", Row:" + RowIndex.ToString(CultureInfo.CurrentCulture) + " }";
        }
    }
}