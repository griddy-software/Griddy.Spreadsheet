namespace Griddy.Spreadsheet
{
    public interface IRange : IEquatable<IRange>, IEnumerable<IRange>, ICloneable
    {
        #region Properties
        IWorksheet Worksheet { get; }
        IRange this[int index] { get; }
        IRange this[int row, int column] { get; }
        IRange this[int startRow, int startColumn, int endRow, int endColumn] { get; }
        IRange this[string range] { get; }
        int StartRow { get; }
        int StartColumn { get; }
        int EndRow { get; }
        int EndColumn { get; }
        int RowCount { get; }
        int ColumnCount { get; }
        int Count { get; }
        IDisplayFormat DisplayFormat { get; }
        string? Text { get; }
        object? Value { get; set; }
        string? Formula { get; set; }
        string? FormulaArray { get; set; }
        IComment Comment { get; }
        string Style { get; set; }
        /// <summary>
        /// Returns or sets the height of the first row in the range specified, measured in points. Read/write Double.
        /// </summary>
        double RowHeight { get; set; }
        /// <summary>
        /// Returns or sets the width of the first column in the range specified, measured in characters. Read/write Double.
        /// </summary>
        double ColumnWidth { get; set; }
        long Row { get; }
        IRange Rows { get; }
        long Column { get; }
        IRange Columns { get; }
        IRange EntireRow { get; }
        IBorders Borders { get; }
        IFont Font { get; }
        IInterior Interior { get; }
        bool HasFormula { get; }
        bool HasRichDataType { get; }
        double Height { get; }
        /// <summary>
        /// Returns a Double value that represents the width of a range in points. Read-only.
        /// </summary>
        double Width { get; }
        /// <summary>
        /// Returns a Double value that represents the distance, in points, from the top edge of row 1 to the top edge of the range.
        /// For multiple areas, uses the first area.
        /// </summary>
        double Top { get; }
        /// <summary>
        /// Returns a Double value that represents the distance, in points, from the left edge of column 1 to the left edge of the range.
        /// For multiple areas, uses the first area.
        /// </summary>
        double Left { get; }
        XlHAlign HorizontalAlignment { get; set; }
        XlVAlign VerticalAlignment { get; set; }
        IHyperlinks Hyperlinks { get; }
        int IndentLevel { get; set; }
        string? NumberFormat { get; set; }
        IFormatConditions FormatConditions { get; set; }
        bool MergeCells { get; }
        IRange MergeArea { get; }
        bool Hidden { get; }

        /// <summary>
        /// Returns an Areas collection that represents all the ranges in a multiple-area selection. Read-only.
        /// </summary>
        IAreas Areas { get; }

        IStyle DisplayStyle { get; }
        XlOrientation Orientation { get; set; }
        #endregion

        #region Methods

        void AddComment(string comment);
        void AutoFit();
        void Calculate();
        void Insert(XlInsertShiftDirection shift, XlInsertFormatOrigin copyOrigin);
        void Delete(XlDeleteShiftDirection shift);
        IRange Find();

        string Address(bool rowAbsolute = true, bool columnAbsolute = true,
            XlReferenceStyle referenceStyle = XlReferenceStyle.xlA1, bool external = false,
            IRange? relativeTo = null);

        void Merge(bool across = false);
        void UnMerge();

        #region Clear

        void Clear();
        void ClearComments();
        void ClearHyperlinks();
        void ClearFormulas();
        void ClearContents();

        #endregion

        #endregion
    }
}