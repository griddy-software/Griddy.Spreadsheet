using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class TimeFormatProviderTests
{
    [Test]
    public void Format_24HourFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("hh:mm");
        var time = new DateTime(2024, 1, 1, 14, 30, 0);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("14"));
        Assert.That(result, Does.Contain("30"));
    }

    [Test]
    public void Format_12HourFormat_ReturnsFormattedString()
    {
        var format = new NumberFormat("h:mm AM/PM");
        var time = new DateTime(2024, 1, 1, 14, 30, 0);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("PM"));
        Assert.That(result, Does.Contain("2"));
    }

    [Test]
    public void Format_WithSeconds_ReturnsFormattedString()
    {
        var format = new NumberFormat("hh:mm:ss");
        var time = new DateTime(2024, 1, 1, 14, 30, 45);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("14"));
        Assert.That(result, Does.Contain("30"));
        Assert.That(result, Does.Contain("45"));
    }

    [Test]
    public void Format_12HourWithSeconds_ReturnsFormattedString()
    {
        var format = new NumberFormat("h:mm:ss AM/PM");
        var time = new DateTime(2024, 1, 1, 14, 30, 45);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("PM"));
    }

    [Test]
    public void Format_AMTime_ReturnsFormattedString()
    {
        var format = new NumberFormat("h:mm AM/PM");
        var time = new DateTime(2024, 1, 1, 9, 15, 0);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("AM"));
    }

    [Test]
    public void Format_TimeSpan_ReturnsFormattedString()
    {
        var format = new NumberFormat("hh:mm");
        var timeSpan = new TimeSpan(14, 30, 0);
        var result = format.Format(timeSpan);
        Assert.That(result, Does.Contain("14"));
        Assert.That(result, Does.Contain("30"));
    }

    [Test]
    public void Format_ExcelTimeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("hh:mm");
        // Excel time for 14:30 (0.604166...)
        double excelTime = 0.60416666666666667; // 14:30:00
        var result = format.Format(excelTime);
        Assert.That(result.Contains("14") || result.Contains("2"), Is.True);
    }

    [Test]
    public void Format_Midnight_ReturnsFormattedString()
    {
        var format = new NumberFormat("hh:mm");
        var time = new DateTime(2024, 1, 1, 0, 0, 0);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("00"));
    }

    [Test]
    public void Format_Noon_ReturnsFormattedString()
    {
        var format = new NumberFormat("h:mm AM/PM");
        var time = new DateTime(2024, 1, 1, 12, 0, 0);
        var result = format.Format(time);
        Assert.That(result, Does.Contain("PM"));
    }
}

