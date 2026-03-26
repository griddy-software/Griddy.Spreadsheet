using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class FractionFormatProviderTests
{
    [Test]
    public void Format_Fraction_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(0.5);
        Assert.That(result, Does.Contain("/"));
    }

    [Test]
    public void Format_WholeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(5);
        Assert.That(result, Is.EqualTo("5"));
    }

    [Test]
    public void Format_MixedFraction_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(1.5);
        Assert.That(result, Does.Contain("/"));
    }

    [Test]
    public void Format_Quarter_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(0.25);
        Assert.That(result, Does.Contain("/"));
    }

    [Test]
    public void Format_Third_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(0.333);
        Assert.That(result, Does.Contain("/"));
    }

    [Test]
    public void Format_Half_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(0.5);
        Assert.That(result, Does.Contain("/"));
    }

    [Test]
    public void Format_Zero_ReturnsFormattedString()
    {
        var format = new NumberFormat("# ?/?");
        var result = format.Format(0);
        Assert.That(result, Is.EqualTo("0"));
    }
}

