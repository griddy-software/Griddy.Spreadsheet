using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class NumberFormatTests
{
    [Test]
    public void Constructor_ValidFormatCode_CreatesInstance()
    {
        var format = new NumberFormat("0.00");
        Assert.That(format.FormatCode, Is.EqualTo("0.00"));
    }

    [Test]
    public void Constructor_NullFormatCode_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new NumberFormat(null!));
    }

    [Test]
    public void FormatCode_ReturnsCorrectValue()
    {
        var format = new NumberFormat("#,##0.00");
        Assert.That(format.FormatCode, Is.EqualTo("#,##0.00"));
    }

    [Test]
    public void ToString_ReturnsFormatCode()
    {
        var format = new NumberFormat("0.00");
        Assert.That(format.ToString(), Is.EqualTo("0.00"));
    }

    [Test]
    public void Equals_SameFormatCode_ReturnsTrue()
    {
        var format1 = new NumberFormat("0.00");
        var format2 = new NumberFormat("0.00");
        Assert.That(format1.Equals(format2), Is.True);
    }

    [Test]
    public void Equals_DifferentFormatCode_ReturnsFalse()
    {
        var format1 = new NumberFormat("0.00");
        var format2 = new NumberFormat("0.0");
        Assert.That(format1.Equals(format2), Is.False);
    }

    [Test]
    public void Equals_Null_ReturnsFalse()
    {
        var format = new NumberFormat("0.00");
        Assert.That(format.Equals(null), Is.False);
    }

    [Test]
    public void GetHashCode_SameFormatCode_ReturnsSameHashCode()
    {
        var format1 = new NumberFormat("0.00");
        var format2 = new NumberFormat("0.00");
        Assert.That(format1.GetHashCode(), Is.EqualTo(format2.GetHashCode()));
    }

    [Test]
    public void Format_WithVariousValues_ReturnsFormattedStrings()
    {
        var format = new NumberFormat("0.00");
        
        Assert.That(format.Format(123.456), Is.EqualTo("123.46"));
        Assert.That(format.Format(0), Is.EqualTo("0.00"));
        Assert.That(format.Format(-123.456), Is.EqualTo("-123.46"));
    }

    [Test]
    public void Format_WithPredefinedFormatCodes_WorksCorrectly()
    {
        var currencyFormat = new NumberFormat(NumberFormatCode.Currency);
        var result = currencyFormat.Format(1234.56);
        Assert.That(result, Is.Not.Empty);

        var percentageFormat = new NumberFormat(NumberFormatCode.Percentage);
        var percentageResult = percentageFormat.Format(0.25);
        Assert.That(percentageResult, Does.Contain("%"));

        var dateFormat = new NumberFormat(NumberFormatCode.DateISO);
        var dateResult = dateFormat.Format(new DateTime(2024, 3, 15));
        Assert.That(dateResult, Does.Contain("2024"));
    }
}

