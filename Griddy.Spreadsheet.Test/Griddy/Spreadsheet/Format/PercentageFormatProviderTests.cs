using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class PercentageFormatProviderTests
{
    [Test]
    public void Format_Percentage_ReturnsFormattedString()
    {
        var format = new NumberFormat("0%");
        var result = format.Format(0.25);
        Assert.That(result, Does.Contain("%"));
        Assert.That(result, Does.Contain("25"));
    }

    [Test]
    public void Format_PercentageWithDecimals_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00%");
        var result = format.Format(0.256);
        Assert.That(result, Does.Contain("%"));
        Assert.That(result.Contains("25.60") || result.Contains("25.6"), Is.True);
    }

    [Test]
    public void Format_AlreadyPercentage_ReturnsFormattedString()
    {
        var format = new NumberFormat("0%");
        var result = format.Format(25); // Already in percentage form
        Assert.That(result, Does.Contain("%"));
    }

    [Test]
    public void Format_ZeroPercentage_ReturnsFormattedString()
    {
        var format = new NumberFormat("0%");
        var result = format.Format(0);
        Assert.That(result, Is.EqualTo("0%"));
    }

    [Test]
    public void Format_OneHundredPercent_ReturnsFormattedString()
    {
        var format = new NumberFormat("0%");
        var result = format.Format(1.0);
        Assert.That(result, Does.Contain("100"));
        Assert.That(result, Does.Contain("%"));
    }

    [Test]
    public void Format_NegativePercentage_ReturnsFormattedString()
    {
        var format = new NumberFormat("0%");
        var result = format.Format(-0.25);
        Assert.That(result, Does.Contain("%"));
        Assert.That(result.Contains("-") || result.Contains("25"), Is.True);
    }

    [Test]
    public void Format_PercentageOneDecimal_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.0%");
        var result = format.Format(0.256);
        Assert.That(result, Does.Contain("%"));
        Assert.That(result, Does.Contain("25.6"));
    }

    [Test]
    public void Format_SmallPercentage_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00%");
        var result = format.Format(0.001);
        Assert.That(result, Does.Contain("%"));
        Assert.That(result.Contains("0.10") || result.Contains("0.1"), Is.True);
    }
}

