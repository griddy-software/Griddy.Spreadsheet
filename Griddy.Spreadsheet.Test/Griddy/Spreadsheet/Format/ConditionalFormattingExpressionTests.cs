using System.Drawing;
using System.Reflection;
using Griddy.Spreadsheet.Format;

namespace Griddy.Spreadsheet.Test;

[TestFixture]
public sealed class ConditionalFormattingExpressionTests
{
    private IWorkbook _workbook = null!;
    private IWorksheet _sheet = null!;

    private static IStyle? GetConditionalStyle(IWorksheet sheet, int row, int col)
    {
        object wsObj = (object)sheet;
        FieldInfo? field = wsObj.GetType().GetField("FormatConditionStyleModel",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
            throw new InvalidOperationException("FormatConditionStyleModel field not found on Worksheet.");

        object? model = field.GetValue(wsObj);
        if (model == null) return null;

        // AbstractSheetModel<T> defines GetValue(int row, int column)
        MethodInfo? getValue = model.GetType().GetMethod("GetValue", new[] { typeof(int), typeof(int) });
        if (getValue == null)
            throw new InvalidOperationException("GetValue(int,int) not found on FormatConditionStyleModel.");

        return getValue.Invoke(model, new object[] { row, col }) as IStyle;
    }

    [SetUp]
    public void SetUp()
    {
        _workbook = new Workbook();
        _sheet = _workbook.Worksheets[0];
    }

    [Test]
    public void Expression_RowBased_Stripes_ModRow()
    {
        // AppliesTo: A1:A4
        // Formula: =MOD(ROW(),2)=0  -> should be TRUE on rows 2 and 4.
        var range = _sheet.Range("A1:A4");
        IFormatConditions conditions = new FormatConditions();
        conditions.Add(
                XlFormatConditionType.xlExpression,
                XlFormatConditionOperator.xlEqual,
                "=MOD(ROW(),2)=0"
            )
            .Interior.Color = Color.LightGray;

        // Trigger evaluation/application (FormatConditions setter applies styles)
        range.FormatConditions = conditions;

        Assert.That(GetConditionalStyle(_sheet, 1, 1), Is.Null); // A1
        Assert.That(GetConditionalStyle(_sheet, 2, 1)?.Interior.Color, Is.EqualTo(Color.LightGray)); // A2
        Assert.That(GetConditionalStyle(_sheet, 3, 1), Is.Null); // A3
        Assert.That(GetConditionalStyle(_sheet, 4, 1)?.Interior.Color, Is.EqualTo(Color.LightGray)); // A4
    }

    [Test]
    public void Expression_RelativeReference_ShiftsWithAnchor()
    {
        // AppliesTo: B2:C3 (anchor is B2)
        // Formula: =A1>0
        // For each cell, A1 is shifted by (current - anchor):
        // - at B2 (delta 0,0): A1 -> A1
        // - at C2 (delta 0,+1): A1 -> B1
        // - at B3 (delta +1,0): A1 -> A2
        // - at C3 (delta +1,+1): A1 -> B2

        _sheet.Cells["A1"].Value = 1;   // TRUE at B2
        _sheet.Cells["B1"].Value = -1;  // FALSE at C2
        _sheet.Cells["A2"].Value = 2;   // TRUE at B3
        _sheet.Cells["B2"].Value = 0;   // FALSE at C3 (0>0 is false)

        var range = _sheet.Range("B2:C3");
        IFormatConditions conditions = new FormatConditions();
        conditions.Add(
                XlFormatConditionType.xlExpression,
                XlFormatConditionOperator.xlEqual,
                "=A1>0"
            )
            .Interior.Color = Color.LightGray;

        range.FormatConditions = conditions;

        Assert.That(GetConditionalStyle(_sheet, 2, 2)?.Interior.Color, Is.EqualTo(Color.LightGray)); // B2
        Assert.That(GetConditionalStyle(_sheet, 2, 3), Is.Null); // C2
        Assert.That(GetConditionalStyle(_sheet, 3, 2)?.Interior.Color, Is.EqualTo(Color.LightGray)); // B3
        Assert.That(GetConditionalStyle(_sheet, 3, 3), Is.Null); // C3
    }

    [Test]
    public void Expression_AbsoluteRowOrColumn_DoesNotShiftLockedPart()
    {
        // AppliesTo: B2:C3 (anchor B2)
        // Formula: =$A1>0 (column locked, row relative)
        // - at B2: $A1 -> A1
        // - at C2: $A1 -> A1 (col does not shift)
        // - at B3: $A1 -> A2 (row shifts)
        // - at C3: $A1 -> A2
        _sheet.Cells["A1"].Value = 1;
        _sheet.Cells["A2"].Value = 0;

        var range = _sheet.Range("B2:C3");
        IFormatConditions conditions = new FormatConditions();
        conditions.Add(
                XlFormatConditionType.xlExpression,
                XlFormatConditionOperator.xlEqual,
                "=$A1>0"
            )
            .Interior.Color = Color.LightGray;

        range.FormatConditions = conditions;

        Assert.That(GetConditionalStyle(_sheet, 2, 2)?.Interior.Color, Is.EqualTo(Color.LightGray)); // B2 uses A1
        Assert.That(GetConditionalStyle(_sheet, 2, 3)?.Interior.Color, Is.EqualTo(Color.LightGray)); // C2 uses A1
        Assert.That(GetConditionalStyle(_sheet, 3, 2), Is.Null); // B3 uses A2
        Assert.That(GetConditionalStyle(_sheet, 3, 3), Is.Null); // C3 uses A2
    }
}

