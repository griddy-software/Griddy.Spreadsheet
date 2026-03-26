namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    internal LayoutData _layoutData { get; set; }

    internal class LayoutData
    {
        internal bool dirty = false;
        public Rectangle ClientRectangle = Rectangle.Empty;
        public Rectangle Inside = Rectangle.Empty;

        public Rectangle RowHeaders = Rectangle.Empty;

        public Rectangle ColumnHeaders = Rectangle.Empty;

        public Rectangle TopLeftCorner = Rectangle.Empty;

        public Rectangle Data = Rectangle.Empty;


        public LayoutData()
        {
        }

        public LayoutData(LayoutData src)
        {
            ClientRectangle = src.ClientRectangle;
            RowHeaders = src.RowHeaders;
            ColumnHeaders = src.ColumnHeaders;
            TopLeftCorner = src.TopLeftCorner;
            Data = src.Data;
        }

        /// <summary>
        /// 返回表示当前布局数据的字符串，包括客户端矩形、行头、列头、左上角单元格、数据以及行列头是否可见等信息。
        /// </summary>
        /// <returns>格式化的字符串，包含布局数据的所有相关信息。</returns>
        public override string ToString()
        {
            return $$"""
                     ClientRectangle: {{ClientRectangle}},
                     RowHeaders: {{RowHeaders}},
                     ColumnHeaders: {{ColumnHeaders}},
                     TopLeftCorner: {{TopLeftCorner}},
                     Data: {{Data}}
                     """;
        }
    }

    /// <summary>
    /// Layout data builder.
    /// </summary>
    internal static class LayoutDataBuilder
    {
        /// <summary>
        /// Build LayoutData.
        /// </summary>
        /// <param name="clientRectangle"></param>
        /// <param name="rowHeaderWidth">row header width</param>
        /// <param name="columnHeaderHeight">column header height</param>
        /// <returns></returns>
        public static LayoutData Build(Rectangle clientRectangle, int rowHeaderWidth, int columnHeaderHeight, bool rolumnHeadersVisible)
        {
            Rectangle rowHeaders = Rectangle.Empty;
            Rectangle inside = clientRectangle;
            Rectangle columnHeaders = Rectangle.Empty;
            Rectangle topLeftCorner = Rectangle.Empty;
            Rectangle data = inside;
            rowHeaderWidth = Math.Max(0, rowHeaderWidth);
            columnHeaderHeight = Math.Max(0, columnHeaderHeight);

            if (rowHeaderWidth > 0 && columnHeaderHeight > 0)
            {
                rowHeaders = new Rectangle(inside.X, inside.Y - columnHeaderHeight, rowHeaderWidth,
                    inside.Height - columnHeaderHeight);
                columnHeaders = new Rectangle(inside.X - rowHeaderWidth, inside.Y, inside.Width - rowHeaderWidth,
                    columnHeaderHeight);
                topLeftCorner = new Rectangle(inside.X, inside.Y, rowHeaderWidth, columnHeaderHeight);
                data = new Rectangle(inside.X + rowHeaderWidth, inside.Y + columnHeaderHeight,
                    inside.Width - rowHeaderWidth, inside.Height - columnHeaderHeight);
            }
            else if (rowHeaderWidth > 0)
            {
                rowHeaders = new Rectangle(inside.X, inside.Y, rowHeaderWidth, inside.Height);
                data = new Rectangle(inside.X + rowHeaderWidth, inside.Y, inside.Width - rowHeaderWidth, inside.Height);
            }
            else if (columnHeaderHeight > 0)
            {
                columnHeaders = new Rectangle(inside.X, inside.Y, inside.Width, columnHeaderHeight);
                data = new Rectangle(inside.X, inside.Y + columnHeaderHeight, inside.Width,
                    inside.Height - columnHeaderHeight);
            }

            return new LayoutData()
            {
                ClientRectangle = clientRectangle,
                Inside = inside,
                TopLeftCorner = topLeftCorner,
                RowHeaders = rowHeaders,
                ColumnHeaders = columnHeaders,
                Data = data,
            };
        }

        public static LayoutData Build(Rectangle clientRectangle, int insideWidth, int insideHeight, int rowHeaderWidth,
            int columnHeaderHeight)
        {
            Rectangle inside = new(clientRectangle.X, clientRectangle.Y, insideWidth, insideHeight);

            Rectangle rowHeaders = Rectangle.Empty;
            Rectangle columnHeaders = Rectangle.Empty;
            Rectangle topLeftCorner = Rectangle.Empty;
            Rectangle data = inside;
            rowHeaderWidth = Math.Max(0, rowHeaderWidth);
            columnHeaderHeight = Math.Max(0, columnHeaderHeight);
            if (rowHeaderWidth > 0 && columnHeaderHeight > 0)
            {
                rowHeaders = new Rectangle(inside.X, inside.Y + columnHeaderHeight, rowHeaderWidth,
                    inside.Height - columnHeaderHeight);

                columnHeaders = new Rectangle(inside.X + rowHeaderWidth, inside.Y, inside.Width - rowHeaderWidth,
                    columnHeaderHeight);

                topLeftCorner = new Rectangle(inside.X, inside.Y, rowHeaderWidth, columnHeaderHeight);
                data = new Rectangle(inside.X + rowHeaderWidth, inside.Y + columnHeaderHeight,
                    inside.Width - rowHeaderWidth, inside.Height - columnHeaderHeight);
            }
            else if (rowHeaderWidth > 0)
            {
                rowHeaders = new Rectangle(inside.X, inside.Y, rowHeaderWidth, inside.Height);
                data = new Rectangle(inside.X + rowHeaderWidth, inside.Y, inside.Width - rowHeaderWidth, inside.Height);
            }
            else if (columnHeaderHeight > 0)
            {
                columnHeaders = new Rectangle(inside.X, inside.Y, inside.Width, columnHeaderHeight);
                data = new Rectangle(inside.X, inside.Y + columnHeaderHeight, inside.Width,
                    inside.Height - columnHeaderHeight);
            }

            return new LayoutData()
            {
                ClientRectangle = clientRectangle,
                Inside = inside,
                TopLeftCorner = topLeftCorner,
                RowHeaders = rowHeaders,
                ColumnHeaders = columnHeaders,
                Data = data,
            };
        }
    }

    /// <summary>
    /// Compute layout data.
    /// </summary>
    public void ComputeLayoutData()
    {
        Rectangle rectangle = HostControl.ClientRectangle;
        int width = rectangle.Width;
        int height = rectangle.Height;
        var isShowColumnHeader = Worksheet.Settings.ShowColumnHeader;
        var isShowRowHeader = Worksheet.Settings.ShowRowHeader;

        int columnHeaderHeight = 0;
        int rowHeaderWidth = 0;
        float zoom = WorksheetImpl.Zoom;
        if (isShowColumnHeader)
        {
            columnHeaderHeight = (int)Math.Round(Worksheet.Settings.DefaultColumnHeaderHeight * zoom);
        }

        if (isShowRowHeader)
        {
            int maxVisibleRowIndex = GetMaxVisibleRowIndex(rectangle.Height);
            rowHeaderWidth = (int)Math.Round(Math.Max(maxVisibleRowIndex.ToString().Length, 3) * 16 * zoom);
        }

        //calculate inside height. include column header height
        int insideWidth = rectangle.Width;
        int insideHeight = rectangle.Height;
        {
            double y = -FirstVisibleRowScrollTop;
            for (int row = FirstVisibleRow; row <= Worksheet.MaxColumnCount; row++)
            {
                double rowHeight = Worksheet.Rows[row].RowHeight;
                int rowHeightPixels = RowHeightToPixels(rowHeight);
                y += rowHeightPixels;
                if (y >= height)
                {
                    break;
                }

                if (row == Worksheet.MaxColumnCount)
                {
                    insideHeight = (int)y;
                    break;
                }
            }
        }

        //calculate inside width. include row header width
        {
            double x = -FirstVisibleColumnScrollLeft;
            for (int column = FirstVisibleColumn; column <= Worksheet.MaxRowCount; column++)
            {
                double columnWidth = Worksheet.Columns[column].ColumnWidth;
                int columnWidthPixels = ColumnWidthToPixels(columnWidth);
                x += columnWidthPixels ;
                if (x >= width)
                {
                    break;
                }

                if (column == Worksheet.MaxRowCount)
                {
                    insideWidth = (int)x;
                    break;
                }
            }
        }

        this._layoutData = LayoutDataBuilder.Build(HostControl.ClientRectangle, insideWidth, insideHeight,
            rowHeaderWidth,
            columnHeaderHeight);
    }
}