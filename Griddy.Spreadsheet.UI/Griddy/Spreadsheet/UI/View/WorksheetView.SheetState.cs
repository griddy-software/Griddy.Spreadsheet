using System.Collections.Specialized;

namespace Griddy.Spreadsheet.View;

internal partial class WorksheetView
{
    internal class WorksheetViewState
    {
        #region Operation

        private BitVector32 _operationState = new();

        internal const int OperationTrackColResize = 0x00000001;
        internal const int OperationTrackRowResize = 0x00000002;
        internal const int OperationTrackColSelect = 0x00000004;
        internal const int OperationTrackRowSelect = 0x00000008;
        internal const int OperationTrackCellSelect = 0x00000010;
        internal const int OperationTrackColRelocation = 0x00000020;
        internal const int OperationInSort = 0x00000040;
        internal const int OperationTrackColHeadersResize = 0x00000080;
        internal const int OperationTrackRowHeadersResize = 0x00000100;
        internal const int OperationTrackMouseMoves = 0x00000200;
        internal const int OperationInRefreshColumns = 0x00000400;
        internal const int OperationInDisplayIndexAdjustments = 0x00000800;
        internal const int OperationLastEditCtrlClickDoubled = 0x00001000;
        internal const int OperationInMouseDown = 0x00002000;
        internal const int OperationInReadOnlyChange = 0x00004000;
        internal const int OperationInCellValidating = 0x00008000;
        internal const int OperationInBorderStyleChange = 0x00010000;
        internal const int OperationInCurrentCellChange = 0x00020000;
        internal const int OperationInAdjustFillingColumns = 0x00040000;
        internal const int OperationInAdjustFillingColumn = 0x00080000;
        internal const int OperationInDispose = 0x00100000;
        internal const int OperationInBeginEdit = 0x00200000;
        internal const int OperationInEndEdit = 0x00400000;
        internal const int OperationResizingOperationAboutToStart = 0x00800000;
        internal const int OperationTrackKeyboardColResize = 0x01000000;

        internal const int OperationMouseOperationMask = OperationTrackColResize | OperationTrackRowResize |
                                                         OperationTrackColRelocation | OperationTrackColHeadersResize |
                                                         OperationTrackRowHeadersResize;

        internal const int OperationKeyboardOperationMask = OperationTrackKeyboardColResize;

        public bool GetState(int mask) => _operationState[mask];
        public void SetState(int mask, bool value) => _operationState[mask] = value;

        #endregion
    }

    internal WorksheetViewState SheetState = new();
}