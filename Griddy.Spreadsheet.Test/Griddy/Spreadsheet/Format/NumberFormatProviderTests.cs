using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class NumberFormatProviderTests
{
    [Test]
    public void Format_Integer_ReturnsFormattedString()
    {
        var format = new NumberFormat("0");
        var result = format.Format(123);
        Assert.That(result, Is.EqualTo("123"));
    }

    [Test]
    public void Format_Decimal_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(123.456);
        Assert.That(result, Is.EqualTo("123.46"));
    }

    [Test]
    public void Format_WithThousandsSeparator_ReturnsFormattedString()
    {
        var format = new NumberFormat("#,##0");
        var result = format.Format(1234);
        Assert.That(result, Is.EqualTo("1,234"));
    }

    [Test]
    public void Format_WithThousandsAndDecimals_ReturnsFormattedString()
    {
        var format = new NumberFormat("#,##0.00");
        var result = format.Format(1234.56);
        Assert.That(result, Is.EqualTo("1,234.56"));
    }

    [Test]
    public void Format_NegativeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(-123.456);
        Assert.That(result, Is.EqualTo("-123.46"));
    }

    [Test]
    public void Format_Zero_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(0);
        Assert.That(result, Is.EqualTo("0.00"));
    }

    [Test]
    public void Format_LargeNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("#,##0");
        var result = format.Format(1234567);
        Assert.That(result, Is.EqualTo("1,234,567"));
    }

    [Test]
    public void Format_Float_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(123.4f);
        Assert.That(result, Is.EqualTo("123.40"));
    }

    [Test]
    public void Format_DecimalType_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(123.456m);
        Assert.That(result, Is.EqualTo("123.46"));
    }

    [Test]
    public void Format_Null_ReturnsEmptyString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format(null);
        Assert.That(result, Is.EqualTo(string.Empty));
    }

    [Test]
    public void Format_StringNumber_ReturnsFormattedString()
    {
        var format = new NumberFormat("0.00");
        var result = format.Format("123.456");
        Assert.That(result, Is.EqualTo("123.46"));
    }
}

