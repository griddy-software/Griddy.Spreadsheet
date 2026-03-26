namespace Griddy.CalcEngine.Functions.Test;

[TestFixture]
public class SumIfFunctionTest
{
    private RecursiveDescentEngine calcEngine;
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        calcEngine = new RecursiveDescentEngine();
    }
    
    [Test]
    public void Evaluate_SumIfFunction()
    {
        calcEngine.CalcDataProvider.SetValue("A1", 10);
        calcEngine.CalcDataProvider.SetValue("A2", 20);
        calcEngine.CalcDataProvider.SetValue("A3", 30);
        calcEngine.CalcDataProvider.SetValue("A4", ">15");
        var result = calcEngine.Evaluate("=SUMIF(A1:A3,A4)");
        
        Assert.That(result, Is.EqualTo(50.0));

        result = calcEngine.Evaluate("=SUMIF(A1:A3,\">=20\")");
        Assert.That(result, Is.EqualTo(50.0));

        result = calcEngine.Evaluate("=SUMIF(A1:A3,\"<30\")");
        Assert.That(result, Is.EqualTo(30.0));

        result = calcEngine.Evaluate("=SUMIF(A1:A3,\"=10\")");
        Assert.That(result, Is.EqualTo(10.0));

        result = calcEngine.Evaluate("=SUMIF(A1:A3,\"<>20\")");
        Assert.That(result, Is.EqualTo(40.0));

        result = calcEngine.Evaluate("=SUMIF(A1:A3,\">100\")");
        Assert.That(result, Is.EqualTo(0.0));
    }
    [Test]
    public void Evaluate_SumIfFunction2()
    {
        calcEngine.CalcDataProvider.SetValue("A1", 10);
        calcEngine.CalcDataProvider.SetValue("A2", 20);
        calcEngine.CalcDataProvider.SetValue("A3", 30);
        
        calcEngine.CalcDataProvider.SetValue("B1", 13);
        calcEngine.CalcDataProvider.SetValue("B2", 23);
        calcEngine.CalcDataProvider.SetValue("B3", 33);
        var result = calcEngine.Evaluate("=SUMIF(A1:A3,\"<>20\",B1:B3)");
        Assert.That(result, Is.EqualTo(46.0));
        
    }
    
}