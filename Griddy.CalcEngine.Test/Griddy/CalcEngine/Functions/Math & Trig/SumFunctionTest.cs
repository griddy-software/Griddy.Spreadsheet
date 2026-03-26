namespace Griddy.CalcEngine.Functions.Test;

public class SumFunctionTest
{
    private RecursiveDescentEngine calcEngine;
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        calcEngine = new RecursiveDescentEngine();
    }
    [Test]
    public void Evaluate_SumFunction()
    { 
        var result = calcEngine.Evaluate("=SUM(1,2,3)");
        Assert.That(result, Is.EqualTo(6));
    }
    
    [Test]
    public void Evaluate_NestedFunctions()
    {
        var result = calcEngine.Evaluate("=SUM(1,2,SUM(3,4))");
        Assert.That(result, Is.EqualTo(10));
    }
    
}