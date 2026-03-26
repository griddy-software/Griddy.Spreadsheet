namespace Griddy.Spreadsheet;

/// <summary>
/// Represents a collection of all open Workbook objects.
/// </summary>
public class WorkbookCollection : List<IWorkbook>
{
    private readonly Application _application;

    internal WorkbookCollection(Application application)
    {
        _application = application;
    }

    /// <summary>
    /// Gets a Workbook object by name.
    /// </summary>
    public IWorkbook this[string name]
    {
        get
        {
            // Try to find by name (if Workbook has a Name property)
            // For now, we'll use index-based access
            throw new NotImplementedException("Workbook name-based access not yet implemented");
        }
    }

    /// <summary>
    /// Creates a new workbook.
    /// </summary>
    public IWorkbook Add()
    {
        var workbook = new Workbook();
        base.Add(workbook);
        // Set as active workbook
        _application.ActiveWorkbook = workbook;
        return workbook;
    }

    /// <summary>
    /// Adds a workbook to the collection.
    /// </summary>
    public new void Add(IWorkbook workbook)
    {
        base.Add(workbook);
        // Set as active workbook if it's the first one
        if (_application.ActiveWorkbook == null)
        {
            _application.ActiveWorkbook = workbook;
        }
    }

    /// <summary>
    /// Opens a workbook.
    /// </summary>
    public IWorkbook Open(string fileName)
    {
        // TODO: Implement workbook loading from file
        throw new NotImplementedException("Workbook loading from file not yet implemented");
    }
}
