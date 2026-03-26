using Griddy.CalcEngine;

namespace Griddy.CalcEngine.Test;

[TestFixture]
public sealed class RowColumnModFunctionTests
{
    private RecursiveDescentEngine _engine = null!;

    [SetUp]
    public void SetUp()
    {
        _engine = new RecursiveDescentEngine();
    }

    [Test]
    public void Mod_Basic()
    {
        Assert.That(_engine.Evaluate("=MOD(7,3)"), Is.EqualTo(1));
    }

    [Test]
    public void Mod_ExcelSign_WithNegativeDividend()
    {
        Assert.That(_engine.Evaluate("=MOD(-7,3)"), Is.EqualTo(2));
    }

    [Test]
    public void Mod_DivisorZero_ReturnsDiv0()
    {
        Assert.That(_engine.Evaluate("=MOD(1,0)"), Is.EqualTo(FormulaError.DIV0));
    }

    [Test]
    public void Row_WithoutFormulaCell_ReturnsRef()
    {
        Assert.That(_engine.Evaluate("=ROW()"), Is.EqualTo(FormulaError.REF));
    }

    [Test]
    public void Row_WithFormulaCell()
    {
        _engine.FormulaCell = (5, 2);
        Assert.That(_engine.Evaluate("=ROW()"), Is.EqualTo(5));
    }

    [Test]
    public void Column_WithFormulaCell()
    {
        _engine.FormulaCell = (1, 3);
        Assert.That(_engine.Evaluate("=COLUMN()"), Is.EqualTo(3));
    }

    [Test]
    public void Col_Alias_MatchesColumn()
    {
        _engine.FormulaCell = (2, 4);
        Assert.That(_engine.Evaluate("=COL()"), Is.EqualTo(4));
    }

    [Test]
    public void ModRow_Parity()
    {
        _engine.FormulaCell = (4, 1);
        Assert.That(_engine.Evaluate("=MOD(ROW(),2)"), Is.EqualTo(0));
        _engine.FormulaCell = (3, 1);
        Assert.That(_engine.Evaluate("=MOD(ROW(),2)"), Is.EqualTo(1));
    }

    [Test]
    public void ModRow_EqualsZero_Boolean()
    {
        _engine.FormulaCell = (2, 1);
        Assert.That(_engine.Evaluate("=MOD(ROW(),2)=0"), Is.True);
        _engine.FormulaCell = (3, 1);
        Assert.That(_engine.Evaluate("=MOD(ROW(),2)=0"), Is.False);
    }
}
