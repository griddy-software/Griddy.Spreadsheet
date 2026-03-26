using Griddy.Spreadsheet.Format;

namespace Griddy.Core.Test.Griddy.Spreadsheet.Format;

[TestFixture]
public class TextFormatProviderTests
{
    [Test]
    public void Format_Text_ReturnsOriginalString()
    {
        var format = new NumberFormat("@");
        var result = format.Format("Hello World");
        Assert.That(result, Is.EqualTo("Hello World"));
    }

    [Test]
    public void Format_NumberAsText_ReturnsString()
    {
        var format = new NumberFormat("@");
        var result = format.Format(123);
        Assert.That(result, Is.EqualTo("123"));
    }

    [Test]
    public void Format_DateTimeAsText_ReturnsString()
    {
        var format = new NumberFormat("@");
        var dateTime = new DateTime(2024, 3, 15);
        var result = format.Format(dateTime);
        Assert.That(result, Is.Not.Empty);
    }

    [Test]
    public void Format_Null_ReturnsEmptyString()
    {
        var format = new NumberFormat("@");
        var result = format.Format(null);
        Assert.That(result, Is.EqualTo(string.Empty));
    }

    [Test]
    public void Format_EmptyString_ReturnsEmptyString()
    {
        var format = new NumberFormat("@");
        var result = format.Format("");
        Assert.That(result, Is.EqualTo(""));
    }

    [Test]
    public void Format_SpecialCharacters_ReturnsOriginalString()
    {
        var format = new NumberFormat("@");
        var result = format.Format("Test@#$%");
        Assert.That(result, Is.EqualTo("Test@#$%"));
    }
}

