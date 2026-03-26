using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class ScientificFormatProviderTests
{
    [Test]
    public void Format_ScientificNotation_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(1234.56);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }

    [Test]
    public void Format_LargeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(1234567.89);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }

    [Test]
    public void Format_SmallNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(0.000123);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }

    [Test]
    public void Format_Zero_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(0);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }

    [Test]
    public void Format_NegativeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(-1234.56);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }

    [Test]
    public void Format_Integer_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00E+00");
        var result = format.Format(1000);
        Assert.That(result.Contains("E") || result.Contains("e"), Is.True);
    }
}

