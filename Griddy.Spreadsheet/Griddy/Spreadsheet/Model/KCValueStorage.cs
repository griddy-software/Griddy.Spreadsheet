namespace Griddy.Spreadsheet.Model;

/// <summary>
/// A typed specialisation of <see cref="KCPointStorage{T}"/> that preserves the
/// KCValueStorage name from the original KDE KCells codebase.
///
/// Ported from KDE KCells KCValueStorage (C++) by Stefan Nikolaus.
/// The original class was a thin specialisation of KCPointStorage&lt;KCValue&gt;;
/// here T fills the role of KCValue.
/// </summary>
public sealed class KCValueStorage<T> : KCPointStorage<T>
{
    // No additional members needed - all functionality is inherited from
    // KCPointStorage<T>.  This class exists solely to preserve the original
    // KCValueStorage name and to allow future specialisation if required.
}
