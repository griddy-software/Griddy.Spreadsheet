using Griddy.Common;
using Griddy.Spreadsheet.Common;

namespace Griddy.Spreadsheet.Test;

public class IntervalTreeTest
{
    /// <summary>
    /// IntervalTree单元测试
    /// 使用整数作为区间端点类型，字符串作为数据类型
    /// </summary>
    [TestFixture]
    public class IntervalTreeTests
    {
        private IntervalTree<int, string> _tree;

        [SetUp]
        public void Setup()
        {
            _tree = new IntervalTree<int, string>();
        }

        #region Interval结构体测试

        /// <summary>
        /// 测试Interval正常构造
        /// </summary>
        [Test]
        public void Interval_Constructor_ValidRange_CreatesInterval()
        {
            var interval = new IntervalTree<int, string>.Interval(1, 5, "data");
            Assert.That(interval.Low, Is.EqualTo(1));
            Assert.That(interval.High, Is.EqualTo(5));
            Assert.That(interval.Data, Is.EqualTo("data"));
        }

        /// <summary>
        /// 测试Interval异常构造
        /// </summary>
        [Test]
        public void Interval_Constructor_InvalidRange_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => 
                new IntervalTree<int, string>.Interval(5, 1, "data"));
        }

        /// <summary>
        /// 测试Interval重叠判断
        /// </summary>
        [Test]
        public void Interval_Overlaps_OverlappingIntervals_ReturnsTrue()
        {
            var interval1 = new IntervalTree<int, string>.Interval(1, 5, "data1");
            var interval2 = new IntervalTree<int, string>.Interval(3, 7, "data2");
            Assert.IsTrue(interval1.Overlaps(interval2));
        }

        /// <summary>
        /// 测试Interval不重叠判断
        /// </summary>
        [Test]
        public void Interval_Overlaps_NonOverlappingIntervals_ReturnsFalse()
        {
            var interval1 = new IntervalTree<int, string>.Interval(1, 5, "data1");
            var interval2 = new IntervalTree<int, string>.Interval(6, 10, "data2");
            Assert.IsFalse(interval1.Overlaps(interval2));
        }

        /// <summary>
        /// 测试Interval相等性
        /// </summary>
        [Test]
        public void Interval_Equals_SameIntervals_ReturnsTrue()
        {
            var interval1 = new IntervalTree<int, string>.Interval(1, 5, "data");
            var interval2 = new IntervalTree<int, string>.Interval(1, 5, "data");
            Assert.IsTrue(interval1.Equals(interval2));
        }

        #endregion

        #region 基本操作测试

        /// <summary>
        /// 测试空树状态
        /// </summary>
        [Test]
        public void IntervalTree_NewTree_IsEmptyAndCountZero()
        {
            Assert.IsTrue(_tree.IsEmpty);
            Assert.That(_tree.Count, Is.EqualTo(0));
        }

        /// <summary>
        /// 测试插入操作
        /// </summary>
        [Test]
        public void IntervalTree_Insert_SingleInterval_CountIncreases()
        {
            _tree.Insert(1, 5, "data");
            Assert.IsFalse(_tree.IsEmpty);
            Assert.That(_tree.Count, Is.EqualTo(1));
        }

        /// <summary>
        /// 测试删除操作
        /// </summary>
        [Test]
        public void IntervalTree_Delete_ExistingInterval_ReturnsTrue()
        {
            _tree.Insert(1, 5, "data");
            bool result = _tree.Delete(1, 5);
            Assert.IsTrue(result);
            Assert.IsTrue(_tree.IsEmpty);
            Assert.That(_tree.Count, Is.EqualTo(0));
        }

        /// <summary>
        /// 测试删除不存在区间
        /// </summary>
        [Test]
        public void IntervalTree_Delete_NonExistingInterval_ReturnsFalse()
        {
            bool result = _tree.Delete(1, 5);
            Assert.IsFalse(result);
            Assert.IsTrue(_tree.IsEmpty);
        }

        #endregion

        #region 查询操作测试

        /// <summary>
        /// 测试重叠查询
        /// </summary>
        [Test]
        public void IntervalTree_QueryOverlapping_OverlappingIntervals_ReturnsMatches()
        {
            _tree.Insert(1, 5, "data1");
            _tree.Insert(3, 7, "data2");
            _tree.Insert(8, 10, "data3");

            var result = _tree.QueryOverlapping(2, 4);
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.IsTrue(result.Exists(i => i.Data == "data1"));
            Assert.IsTrue(result.Exists(i => i.Data == "data2"));
        }

        /// <summary>
        /// 测试点查询
        /// </summary>
        [Test]
        public void IntervalTree_QueryPoint_PointInIntervals_ReturnsMatches()
        {
            _tree.Insert(1, 5, "data1");
            _tree.Insert(3, 7, "data2");
            _tree.Insert(8, 10, "data3");

            var result = _tree.QueryPoint(4);
            Assert.That(result.Count, Is.EqualTo(2));
            Assert.IsTrue(result.Exists(i => i.Data == "data1"));
            Assert.IsTrue(result.Exists(i => i.Data == "data2"));
        }

        /// <summary>
        /// 测试重叠检查
        /// </summary>
        [Test]
        public void IntervalTree_HasOverlapping_OverlappingIntervals_ReturnsTrue()
        {
            _tree.Insert(1, 5, "data1");
            bool result = _tree.HasOverlapping(3, 7);
            Assert.IsTrue(result);
        }

        /// <summary>
        /// 测试无重叠检查
        /// </summary>
        [Test]
        public void IntervalTree_HasOverlapping_NoOverlappingIntervals_ReturnsFalse()
        {
            _tree.Insert(1, 5, "data1");
            bool result = _tree.HasOverlapping(6, 10);
            Assert.IsFalse(result);
        }

        #endregion

        #region 复杂场景测试

        /// <summary>
        /// 测试多个区间插入和查询
        /// </summary>
        [Test]
        public void IntervalTree_MultipleOperations_ComplexScenario_WorksCorrectly()
        {
            // 插入多个区间
            _tree.Insert(15, 20, "A");
            _tree.Insert(10, 30, "B");
            _tree.Insert(17, 19, "C");
            _tree.Insert(5, 20, "D");
            _tree.Insert(12, 15, "E");
            _tree.Insert(30, 40, "F");

            Assert.That(_tree.Count, Is.EqualTo(6));

            // 查询重叠
            var overlapping = _tree.QueryOverlapping(14, 16);
            Assert.That(overlapping.Count, Is.EqualTo(4));

            // 删除一个区间
            bool deleted = _tree.Delete(15, 20);
            Assert.IsTrue(deleted);
            Assert.That(_tree.Count, Is.EqualTo(5));

            // 再次查询
            var overlappingAfterDelete = _tree.QueryOverlapping(14, 16);
            Assert.That(overlappingAfterDelete.Count, Is.EqualTo(3));
        }

        /// <summary>
        /// 测试清空操作
        /// </summary>
        [Test]
        public void IntervalTree_Clear_TreeNotEmpty_TreeBecomesEmpty()
        {
            _tree.Insert(1, 5, "data1");
            _tree.Insert(3, 7, "data2");
            
            _tree.Clear();
            
            Assert.IsTrue(_tree.IsEmpty);
            Assert.That(_tree.Count, Is.EqualTo(0));
        }

        /// <summary>
        /// 测试获取所有区间
        /// </summary>
        [Test]
        public void IntervalTree_GetAllIntervals_ReturnsAllIntervalsInOrder()
        {
            _tree.Insert(15, 20, "C");
            _tree.Insert(10, 30, "A");
            _tree.Insert(17, 19, "D");
            _tree.Insert(5, 20, "B");

            var allIntervals = _tree.GetAllIntervals();
            Assert.That(allIntervals.Count, Is.EqualTo(4));
            
            // 验证是否按Low值排序
            for (int i = 1; i < allIntervals.Count; i++)
            {
                Assert.That(allIntervals[i-1].Low, Is.LessThanOrEqualTo(allIntervals[i].Low));
            }
        }

        #endregion

        #region 边界条件测试

        /// <summary>
        /// 测试相同区间端点的插入
        /// </summary>
        [Test]
        public void IntervalTree_Insert_SameEndpoints_DifferentData_InsertsSuccessfully()
        {
            _tree.Insert(5, 5, "point1");
            _tree.Insert(5, 5, "point2");
            
            Assert.That(_tree.Count, Is.EqualTo(2));
            
            var result = _tree.QueryPoint(5);
            Assert.That(result.Count, Is.EqualTo(2));
        }

        /// <summary>
        /// 测试大量数据插入
        /// </summary>
        [Test]
        public void IntervalTree_Insert_ManyIntervals_PerformsWell()
        {
            const int count = 1000;
            for (int i = 0; i < count; i++)
            {
                _tree.Insert(i, i + 10, $"data{i}");
            }

            Assert.That(_tree.Count, Is.EqualTo(count));

            // 查询一部分数据
            var result = _tree.QueryOverlapping(500, 550);
            Assert.That(result.Count, Is.GreaterThan(0));
        }

        #endregion

        #region 红黑树性质验证测试

        /// <summary>
        /// 测试红黑树性质验证
        /// </summary>
        [Test]
        public void IntervalTree_Validate_AfterOperations_TreeIsValid()
        {
            _tree.Insert(15, 20, "A");
            _tree.Insert(10, 30, "B");
            _tree.Insert(17, 19, "C");
            _tree.Insert(5, 20, "D");
            
            Assert.IsTrue(_tree.Validate());

            _tree.Delete(10, 30);
            Assert.IsTrue(_tree.Validate());
        }

        #endregion
    }
}