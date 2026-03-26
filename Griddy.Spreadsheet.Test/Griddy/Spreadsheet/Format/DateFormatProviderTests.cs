using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class DateFormatProviderTests
{
    [Test]
    public void Format_ISOFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy-mm-dd");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result, Does.Contain("03"));
        Assert.That(result, Does.Contain("15"));
    }

    [Test]
    public void Format_USFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("mm/dd/yyyy");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("03"));
        Assert.That(result, Does.Contain("15"));
        Assert.That(result, Does.Contain("2024"));
    }

    [Test]
    public void Format_ShortUSFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("m/d/yyyy");
        var date = new DateTime(2024, 3, 5);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("2024"));
    }

    [Test]
    public void Format_ExcelDateNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy-mm-dd");
        // Excel date for 2024-03-15 (approximately)
        double excelDate = new DateTime(2024, 3, 15).ToOADate();
        var result = format.Format(excelDate);
        Assert.That(result, Does.Contain("2024"));
    }

    [Test]
    public void Format_YearMonthDay_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy年mm月dd日");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("2024"));
    }

    [Test]
    public void Format_TwoDigitYear_ReturnsFormattedString()
    {
        var format = new NumberFormat("yy-mm-dd");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("24"));
    }

    [Test]
    public void Format_MonthName_ReturnsFormattedString()
    {
        var format = new NumberFormat("mmmm d, yyyy");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result, Does.Contain("15"));
    }

    [Test]
    public void Format_AbbreviatedMonth_ReturnsFormattedString()
    {
        var format = new NumberFormat("mmm d, yyyy");
        var date = new DateTime(2024, 3, 15);
        var result = format.Format(date);
        Assert.That(result, Does.Contain("2024"));
    }
}

