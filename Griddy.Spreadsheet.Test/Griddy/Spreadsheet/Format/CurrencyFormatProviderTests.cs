using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class CurrencyFormatProviderTests
{
    [Test]
    public void Format_USDollar_ReturnsFormattedString()
    {
        var format = new NumberFormat("$#,##0.00");
        var result = format.Format(1234.56);
        Assert.That(result, Does.Contain("$"));
        Assert.That(result, Does.Contain("1,234.56"));
    }

    [Test]
    public void Format_ChineseYuan_ReturnsFormattedString()
    {
        var format = new NumberFormat("¥#,##0.00");
        var result = format.Format(1234.56);
        Assert.That(result, Does.Contain("¥"));
    }

    [Test]
    public void Format_CurrencyWithDecimals_ReturnsFormattedString()
    {
        var format = new NumberFormat("$0.00");
        var result = format.Format(123.4);
        Assert.That(result, Does.Contain("$"));
        Assert.That(result, Does.Contain("123.40"));
    }

    [Test]
    public void Format_NegativeCurrency_ReturnsFormattedString()
    {
        var format = new NumberFormat("$#,##0.00");
        var result = format.Format(-1234.56);
        Assert.That(result, Does.Contain("$"));
    }

    [Test]
    public void Format_CurrencyWithThousands_ReturnsFormattedString()
    {
        var format = new NumberFormat("$#,##0.00");
        var result = format.Format(1234567.89);
        Assert.That(result, Does.Contain("$"));
        Assert.That(result, Does.Contain(","));
    }

    [Test]
    public void Format_ZeroCurrency_ReturnsFormattedString()
    {
        var format = new NumberFormat("$0.00");
        var result = format.Format(0);
        Assert.That(result, Is.EqualTo("$0.00"));
    }

    [Test]
    public void Format_CurrencyOneDecimal_ReturnsFormattedString()
    {
        var format = new NumberFormat("$0.0");
        var result = format.Format(123.456);
        Assert.That(result, Does.Contain("$"));
        Assert.That(result, Does.Contain("123.5"));
    }
}

