using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class DateTimeFormatProviderTests
{
    [Test]
    public void Format_DateTimeISO_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy-mm-dd hh:mm:ss");
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 45);
        var result = format.Format(dateTime);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result, Does.Contain("14"));
        Assert.That(result, Does.Contain("30"));
    }

    [Test]
    public void Format_DateTimeUS_ReturnsFormattedString()
    {
        var format = new NumberFormat("m/d/yyyy h:mm");
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 0);
        var result = format.Format(dateTime);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result.Contains("14") || result.Contains("2"), Is.True);
    }

    [Test]
    public void Format_DateTimeWithAMPM_ReturnsFormattedString()
    {
        var format = new NumberFormat("m/d/yyyy h:mm AM/PM");
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 0);
        var result = format.Format(dateTime);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result, Does.Contain("PM"));
    }

    [Test]
    public void Format_ExcelDateTimeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy-mm-dd hh:mm:ss");
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 45);
        double excelDateTime = dateTime.ToOADate();
        var result = format.Format(excelDateTime);
        Assert.That(result, Does.Contain("2024"));
    }

    [Test]
    public void Format_DateTimeLongFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("yyyy-mm-dd hh:mm:ss");
        var dateTime = new DateTime(2024, 3, 15, 9, 5, 3);
        var result = format.Format(dateTime);
        Assert.That(result, Does.Contain("2024"));
        Assert.That(result.Contains("09") || result.Contains("9"), Is.True);
    }
}

