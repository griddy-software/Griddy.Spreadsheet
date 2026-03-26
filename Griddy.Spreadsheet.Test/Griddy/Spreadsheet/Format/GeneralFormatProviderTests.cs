using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class GeneralFormatProviderTests
{
    [Test]
    public void Format_Integer_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(123);
        Assert.That(result, Is.EqualTo("123"));
    }

    [Test]
    public void Format_Decimal_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(123.456);
        Assert.That(result, Is.Not.Empty);
        Assert.That(result, Does.Contain("123"));
    }

    [Test]
    public void Format_IntegerAsDouble_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(123.0);
        Assert.That(result, Is.EqualTo("123"));
    }

    [Test]
    public void Format_DateTime_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 0);
        var result = format.Format(dateTime);
        Assert.That(result, Is.Not.Empty);
    }

    [Test]
    public void Format_Float_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(123.4f);
        Assert.That(result, Is.Not.Empty);
    }

    [Test]
    public void Format_Long_ReturnsFormattedString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(123456789L);
        Assert.That(result, Is.EqualTo("123456789"));
    }

    [Test]
    public void Format_Null_ReturnsEmptyString()
    {
        var format = new NumberFormat("General");
        var result = format.Format(null);
        Assert.That(result, Is.EqualTo(string.Empty));
    }

    [Test]
    public void Format_EmptyFormatCode_ReturnsFormattedString()
    {
        var format = new NumberFormat("");
        var result = format.Format(123);
        Assert.That(result, Is.EqualTo("123"));
    }
}

