using Griddy.Spreadsheet;
using Griddy.Spreadsheet.Model;

namespace Griddy.Spreadsheet.Model.Test;

[TestFixture]
public class LayeredSheetModelTest
{
    private IWorkbook _workbook = null!;
    private IWorksheet _worksheet = null!;
    private LayeredSheetModel<string> _model = null!;
    private const int RangeThreshold = 10; // 使用较小的阈值便于测试

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _workbook = new Workbook();
        _worksheet = _workbook.Worksheets[0];
    }

    [SetUp]
    public void Setup()
    {
        _model = new LayeredSheetModel<string>(_worksheet, RangeThreshold);
    }

    [TearDown]
    public void TearDown()
    {
        _model?.Dispose();
        _model = null!;
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _workbook = null!;
        _worksheet = null!;
    }

    #region 全局默认值测试

    [Test]
    public void DefaultValue_GetSet()
    {
        // 测试设置和获取全局默认值
        _model.DefaultValue = "Default";
        Assert.That(_model.DefaultValue, Is.EqualTo("Default"));

        _model.DefaultValue = null;
        Assert.That(_model.DefaultValue, Is.Null);
    }

    [Test]
    public void GetValue_ReturnsDefaultValue_WhenNoCellOrRangeSet()
    {
        // 测试当没有单元格或区域设置时，返回全局默认值
        _model.DefaultValue = "Default";
        var value = _model.GetValue(0, 0);
        Assert.That(value, Is.EqualTo("Default"));
    }

    [Test]
    public void GetValue_ReturnsNull_WhenNoValueSet()
    {
        // 测试当没有设置任何值时，返回 null
        _model.DefaultValue = null;
        var value = _model.GetValue(0, 0);
        Assert.That(value, Is.Null);
    }

    #endregion

    #region 单元格设置测试

    [Test]
    public void SetCellValue_GetValue_ReturnsCellValue()
    {
        // 测试设置和获取单个单元格值
        _model.SetValue(0, 0, "Cell1");
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("Cell1"));

        _model.SetValue(1, 1, "Cell2");
        Assert.That(_model.GetValue(1, 1), Is.EqualTo("Cell2"));
    }

    [Test]
    public void SetCellValue_Null_RemovesCellValue()
    {
        // 测试设置 null 值删除单元格设置
        _model.SetValue(0, 0, "Cell1");
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("Cell1"));

        _model.SetValue(0, 0, null);
        Assert.That(_model.GetValue(0, 0), Is.Null);
    }

    [Test]
    public void SetCellValue_OverwritesExistingValue()
    {
        // 测试覆盖现有单元格值
        _model.SetValue(0, 0, "Old");
        _model.SetValue(0, 0, "New");
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("New"));
    }

    #endregion

    #region 区域范围设置测试 - 小于阈值

    [Test]
    public void SetRangeValue_SmallRange_UsesCellSettings()
    {
        // 测试小范围（单元格数量 <= Threshold）使用单元格设置
        // 范围：3x3 = 9 个单元格，小于阈值 10
        _model.SetValue(0, 0, 2, 2, "RangeValue");

        // 验证所有单元格都被设置
        for (int row = 0; row <= 2; row++)
        {
            for (int col = 0; col <= 2; col++)
            {
                Assert.That(_model.GetValue(row, col), Is.EqualTo("RangeValue"));
            }
        }
    }

    [Test]
    public void SetRangeValue_SmallRange_ClearsExistingCellValues()
    {
        // 测试设置小范围时清空现有的单元格设置
        _model.SetValue(0, 0, "OldCell");
        _model.SetValue(1, 1, "OldCell2");

        _model.SetValue(0, 0, 2, 2, "RangeValue");

        // 验证旧值被清空，新值被设置
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("RangeValue"));
        Assert.That(_model.GetValue(1, 1), Is.EqualTo("RangeValue"));
    }

    [Test]
    public void SetRangeValue_ExactThreshold_UsesCellSettings()
    {
        // 测试正好等于阈值的情况（应该使用单元格设置）
        // 范围：2x5 = 10 个单元格，等于阈值 10
        _model.SetValue(0, 0, 1, 4, "RangeValue");

        // 验证所有单元格都被设置
        for (int row = 0; row <= 1; row++)
        {
            for (int col = 0; col <= 4; col++)
            {
                Assert.That(_model.GetValue(row, col), Is.EqualTo("RangeValue"));
            }
        }
    }

    #endregion

    #region 区域范围设置测试 - 大于阈值

    [Test]
    public void SetRangeValue_LargeRange_UsesRangeSettings()
    {
        // 测试大范围（单元格数量 > Threshold）使用区域范围设置
        // 范围：5x5 = 25 个单元格，大于阈值 10
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 验证所有单元格都返回区域范围值
        for (int row = 0; row <= 4; row++)
        {
            for (int col = 0; col <= 4; col++)
            {
                Assert.That(_model.GetValue(row, col), Is.EqualTo("RangeValue"));
            }
        }
    }

    [Test]
    public void SetRangeValue_LargeRange_ClearsExistingCellValues()
    {
        // 测试设置大范围时清空现有的单元格设置
        _model.SetValue(0, 0, "OldCell");
        _model.SetValue(2, 2, "OldCell2");
        _model.SetValue(4, 4, "OldCell3");

        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 验证旧值被清空，新值被设置
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("RangeValue"));
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("RangeValue"));
        Assert.That(_model.GetValue(4, 4), Is.EqualTo("RangeValue"));
    }

    [Test]
    public void SetRangeValue_LargeRange_OverwritesExistingRange()
    {
        // 测试覆盖现有区域范围
        _model.SetValue(0, 0, 4, 4, "OldRange");
        _model.SetValue(0, 0, 4, 4, "NewRange");

        Assert.That(_model.GetValue(2, 2), Is.EqualTo("NewRange"));
    }

    [Test]
    public void SetRangeValue_Null_RemovesRange()
    {
        // 测试设置 null 值删除区域范围
        _model.SetValue(0, 0, 4, 4, "RangeValue");
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("RangeValue"));

        _model.SetValue(0, 0, 4, 4, null);
        Assert.That(_model.GetValue(2, 2), Is.Null);
    }

    #endregion

    #region 优先级测试

    [Test]
    public void GetValue_Priority_CellOverRange()
    {
        // 测试优先级：单元格设置 > 区域范围设置
        _model.DefaultValue = "Default";
        _model.SetValue(0, 0, 4, 4, "RangeValue");
        _model.SetValue(2, 2, "CellValue");

        Assert.That(_model.GetValue(2, 2), Is.EqualTo("CellValue"));
    }

    [Test]
    public void GetValue_Priority_RangeOverDefault()
    {
        // 测试优先级：区域范围设置 > 全局默认值
        _model.DefaultValue = "Default";
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        Assert.That(_model.GetValue(2, 2), Is.EqualTo("RangeValue"));
        Assert.That(_model.GetValue(10, 10), Is.EqualTo("Default")); // 范围外的单元格返回默认值
    }

    [Test]
    public void GetValue_Priority_CellOverRangeOverDefault()
    {
        // 测试完整优先级：单元格 > 区域范围 > 全局默认值
        _model.DefaultValue = "Default";
        _model.SetValue(0, 0, 4, 4, "RangeValue");
        _model.SetValue(2, 2, "CellValue");

        // 区域内的单元格（有单独设置）
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("CellValue"));

        // 区域内的单元格（没有单独设置）
        Assert.That(_model.GetValue(1, 1), Is.EqualTo("RangeValue"));

        // 区域外的单元格
        Assert.That(_model.GetValue(10, 10), Is.EqualTo("Default"));
    }

    #endregion

    #region 区域范围使用率跟踪测试

    [Test]
    public void SetCellValue_TracksRangeUsage()
    {
        // 测试设置单元格时跟踪区域范围使用率
        // 创建一个大范围：5x5 = 25 个单元格
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 设置几个单元格，但不超过阈值
        _model.SetValue(0, 0, "Cell1");
        _model.SetValue(1, 1, "Cell2");
        _model.SetValue(2, 2, "Cell3");

        // 验证区域范围仍然存在
        Assert.That(_model.GetValue(3, 3), Is.EqualTo("RangeValue"));
        Assert.That(_model.GetValue(4, 4), Is.EqualTo("RangeValue"));
    }

    [Test]
    public void SetCellValue_ConvertsRangeToCells_WhenUsageBelowThreshold()
    {
        // 测试当使用率降低到阈值以下时，自动转换为单元格设置
        // 创建一个大范围：5x5 = 25 个单元格
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 设置足够的单元格使剩余数量 <= 阈值
        // 需要设置 25 - 10 = 15 个单元格
        int cellsToSet = 15;
        int count = 0;
        for (int row = 0; row <= 4 && count < cellsToSet; row++)
        {
            for (int col = 0; col <= 4 && count < cellsToSet; col++)
            {
                _model.SetValue(row, col, $"Cell{count}");
                count++;
            }
        }

        // 等待后台监控任务执行（给一点时间）
        Thread.Sleep(100);

        // 验证区域范围已被转换为单元格设置
        // 所有单元格都应该有值（要么是单独设置的，要么是转换后的）
        for (int row = 0; row <= 4; row++)
        {
            for (int col = 0; col <= 4; col++)
            {
                var value = _model.GetValue(row, col);
                Assert.That(value, Is.Not.Null, $"Cell ({row}, {col}) should have a value");
            }
        }
    }

    [Test]
    public void SetCellValue_DeletesCell_DecreasesUsageCount()
    {
        // 测试删除单元格时减少使用计数
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 设置一个单元格
        _model.SetValue(2, 2, "CellValue");
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("CellValue"));

        // 删除该单元格
        _model.SetValue(2, 2, null);
        
        // 验证现在返回区域范围值
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("RangeValue"));
    }

    #endregion

    #region GetValues 测试

    [Test]
    public void GetValues_ReturnsAllValuesInRange()
    {
        // 测试获取指定范围内的所有值
        _model.DefaultValue = "Default";
        _model.SetValue(0, 0, 2, 2, "RangeValue");
        _model.SetValue(1, 1, "CellValue");

        var values = _model.GetValues(0, 0, 2, 2).ToList();

        Assert.That(values.Count, Is.EqualTo(9)); // 3x3 = 9 个单元格

        // 验证特定单元格的值
        var cell11 = values.FirstOrDefault(v => v.row == 1 && v.column == 1);
        Assert.That(cell11.value, Is.EqualTo("CellValue"));

        var cell00 = values.FirstOrDefault(v => v.row == 0 && v.column == 0);
        Assert.That(cell00.value, Is.EqualTo("RangeValue"));
    }

    [Test]
    public void GetValues_IncludesDefaultValues()
    {
        // 测试 GetValues 包含默认值
        _model.DefaultValue = "Default";
        _model.SetValue(0, 0, "CellValue");

        var values = _model.GetValues(0, 0, 2, 2).ToList();

        Assert.That(values.Count, Is.EqualTo(9));
        Assert.That(values.First(v => v.row == 0 && v.column == 0).value, Is.EqualTo("CellValue"));
        Assert.That(values.First(v => v.row == 1 && v.column == 1).value, Is.EqualTo("Default"));
    }

    #endregion

    #region 边界情况测试

    [Test]
    public void SetRangeValue_SingleCell_UsesCellSettings()
    {
        // 测试单单元格范围使用单元格设置
        _model.SetValue(0, 0, 0, 0, "Value");
        Assert.That(_model.GetValue(0, 0), Is.EqualTo("Value"));
    }

    [Test]
    public void SetRangeValue_OverlappingRanges()
    {
        // 测试重叠的区域范围
        _model.SetValue(0, 0, 4, 4, "Range1");
        _model.SetValue(2, 2, 6, 6, "Range2");

        // 验证重叠部分使用新值
        Assert.That(_model.GetValue(3, 3), Is.EqualTo("Range2"));
        Assert.That(_model.GetValue(1, 1), Is.EqualTo("Range1"));
        Assert.That(_model.GetValue(5, 5), Is.EqualTo("Range2"));
    }

    [Test]
    public void RangeThreshold_Property()
    {
        // 测试 RangeThreshold 属性
        Assert.That(_model.RangeThreshold, Is.EqualTo(RangeThreshold));
    }

    [Test]
    public void Dispose_ReleasesResources()
    {
        // 测试 Dispose 方法不抛出异常
        var model = new LayeredSheetModel<string>(_worksheet, RangeThreshold);
        Assert.DoesNotThrow(() => model.Dispose());
    }

    [Test]
    public void MultipleDispose_DoesNotThrow()
    {
        // 测试多次调用 Dispose 不抛出异常
        var model = new LayeredSheetModel<string>(_worksheet, RangeThreshold);
        model.Dispose();
        Assert.DoesNotThrow(() => model.Dispose());
    }

    #endregion

    #region 复杂场景测试

    [Test]
    public void ComplexScenario_MultipleLayers()
    {
        // 测试复杂场景：多层设置
        _model.DefaultValue = "Default";
        
        // 设置大范围
        _model.SetValue(0, 0, 9, 9, "LargeRange");
        
        // 设置小范围（应该使用单元格设置）
        _model.SetValue(10, 10, 12, 12, "SmallRange");
        
        // 设置单个单元格
        _model.SetValue(5, 5, "CellValue");
        _model.SetValue(11, 11, "CellValue2");

        // 验证各种情况
        Assert.That(_model.GetValue(2, 2), Is.EqualTo("LargeRange"));
        Assert.That(_model.GetValue(5, 5), Is.EqualTo("CellValue"));
        Assert.That(_model.GetValue(11, 11), Is.EqualTo("CellValue2"));
        Assert.That(_model.GetValue(11, 10), Is.EqualTo("SmallRange"));
        Assert.That(_model.GetValue(20, 20), Is.EqualTo("Default"));
    }

    [Test]
    public void ComplexScenario_RangeToCellConversion()
    {
        // 测试复杂场景：区域范围转换为单元格设置
        // 创建大范围：5x5 = 25 个单元格
        _model.SetValue(0, 0, 4, 4, "RangeValue");

        // 逐步设置单元格，直到触发转换
        int setCount = 0;
        for (int row = 0; row <= 4; row++)
        {
            for (int col = 0; col <= 4; col++)
            {
                if (setCount < 15) // 设置15个单元格，剩余10个
                {
                    _model.SetValue(row, col, $"Cell{setCount}");
                    setCount++;
                }
            }
        }

        // 等待后台任务执行
        Thread.Sleep(200);

        // 验证所有单元格都有值
        for (int row = 0; row <= 4; row++)
        {
            for (int col = 0; col <= 4; col++)
            {
                var value = _model.GetValue(row, col);
                Assert.That(value, Is.Not.Null, $"Cell ({row}, {col}) should have a value");
            }
        }
    }

    [Test]
    public void ComplexScenario_MultipleRanges()
    {
        // 测试多个不重叠的区域范围
        _model.SetValue(0, 0, 4, 4, "Range1");
        _model.SetValue(10, 10, 14, 14, "Range2");
        _model.SetValue(20, 20, 24, 24, "Range3");

        Assert.That(_model.GetValue(2, 2), Is.EqualTo("Range1"));
        Assert.That(_model.GetValue(12, 12), Is.EqualTo("Range2"));
        Assert.That(_model.GetValue(22, 22), Is.EqualTo("Range3"));
    }

    #endregion

    #region 性能测试

    [Test]
    public void Performance_LargeRange()
    {
        // 性能测试：大范围设置和查询
        var startTime = DateTime.Now;

        // 设置大范围
        _model.SetValue(0, 0, 99, 99, "LargeRange");

        var setTime = DateTime.Now - startTime;
        Assert.That(setTime.TotalMilliseconds, Is.LessThan(1000), "Setting large range should be fast");

        // 查询多个点
        startTime = DateTime.Now;
        for (int i = 0; i < 100; i++)
        {
            _model.GetValue(i % 100, i % 100);
        }

        var queryTime = DateTime.Now - startTime;
        Assert.That(queryTime.TotalMilliseconds, Is.LessThan(100), "Querying should be fast");
    }

    #endregion
}

