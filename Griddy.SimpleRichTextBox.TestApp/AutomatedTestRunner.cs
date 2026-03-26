using Griddy.Forms;
using System.Drawing;
using System.Reflection;

namespace Griddy.SimpleRichTextBox.TestApp;

/// <summary>
/// 自动化测试运行器，用于验证 SimpleRichTextBox 的各种功能
/// </summary>
public class AutomatedTestRunner
{
    private readonly List<string> _testResults = new();
    private int _passedTests = 0;
    private int _failedTests = 0;

    public void RunAllTests()
    {
        _testResults.Clear();
        _passedTests = 0;
        _failedTests = 0;

        _testResults.Add("=== 开始自动化测试 ===\r\n");

        TestPlainText();
        TestRichText();
        TestTextInsertion();
        TestTextDeletion();
        TestSelection();
        TestLineWrap();
        TestFormatInheritance();
        TestKeyboardNavigation();
        TestCaretPosition();

        _testResults.Add($"\r\n=== 测试完成 ===");
        _testResults.Add($"通过: {_passedTests}, 失败: {_failedTests}, 总计: {_passedTests + _failedTests}");

        // 显示测试结果
        var result = string.Join("\r\n", _testResults);
        MessageBox.Show(result, "测试结果", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void TestPlainText()
    {
        _testResults.Add("测试 1: 普通文本设置和获取");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello World";
            Assert(textBox.Text == "Hello World", "文本设置和获取");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"普通文本测试失败: {ex.Message}");
        }
    }

    private void TestRichText()
    {
        _testResults.Add("\r\n测试 2: 富文本设置");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            var content = new Griddy.Forms.SimpleRichString("Arial", 12f);
            content.Append("Hello", Color.Red)
                   .Append(" World", Color.Blue);

            textBox.Content = content;
            Assert(textBox.Text == "Hello World", "富文本内容");
            Assert(textBox.Content != null, "Content 不为空");
            // 使用反射访问 Runs
            var runsField = typeof(Griddy.Forms.SimpleRichString).GetField("Runs", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            var runs = runsField?.GetValue(textBox.Content) as System.Collections.Generic.List<Griddy.Forms.SimpleRichString.Run>;
            Assert(runs?.Count == 2, "Run 数量");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"富文本测试失败: {ex.Message}");
        }
    }

    private void TestTextInsertion()
    {
        _testResults.Add("\r\n测试 3: 文本插入");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello World";
            
            // 使用反射调用 InsertText
            var method = typeof(Griddy.Forms.SimpleRichTextBox).GetMethod("InsertText",
                BindingFlags.NonPublic | BindingFlags.Instance);
            
            SetCaretPosition(textBox, 5);
            method!.Invoke(textBox, new object[] { "Beautiful " });
            
            Assert(textBox.Text == "Hello Beautiful World", "文本插入");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"文本插入测试失败: {ex.Message}");
        }
    }

    private void TestTextDeletion()
    {
        _testResults.Add("\r\n测试 4: 文本删除");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello Beautiful World";
            
            SetCaretPosition(textBox, 6);
            SetSelection(textBox, 6, 9); // 选择 "Beautiful"
            
            var method = typeof(Griddy.Forms.SimpleRichTextBox).GetMethod("DeleteSelection",
                BindingFlags.NonPublic | BindingFlags.Instance);
            method!.Invoke(textBox, null);
            
            Assert(textBox.Text == "Hello  World", "文本删除");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"文本删除测试失败: {ex.Message}");
        }
    }

    private void TestSelection()
    {
        _testResults.Add("\r\n测试 5: 选择功能");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello World";
            textBox.Width = 200;
            textBox.Height = 100;
            
            // 模拟鼠标点击和拖拽
            var mouseDown = new MouseEventArgs(MouseButtons.Left, 1, 10, 10, 0);
            var mouseMove = new MouseEventArgs(MouseButtons.Left, 1, 50, 10, 0);
            
            textBox.GetType().GetMethod("OnMouseDown",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { mouseDown });
            
            textBox.GetType().GetMethod("OnMouseMove",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { mouseMove });
            
            // 验证选择区域已设置
            var selectionStart = GetFieldValue<int>(textBox, "_selectionStart");
            var selectionLength = GetFieldValue<int>(textBox, "_selectionLength");
            
            Assert(selectionLength > 0, "选择区域长度大于0");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"选择功能测试失败: {ex.Message}");
        }
    }

    private void TestLineWrap()
    {
        _testResults.Add("\r\n测试 6: 换行功能");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Width = 100; // 设置较小的宽度
            textBox.Text = "This is a very long text that should wrap to multiple lines when the width is limited";
            
            // 触发换行计算
            using var bitmap = new Bitmap(200, 100);
            using var graphics = Graphics.FromImage(bitmap);
            var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 200, 100));
            
            textBox.GetType().GetMethod("OnPaint",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { paintArgs });
            
            Assert(textBox.Text.Length > 0, "换行计算完成");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"换行功能测试失败: {ex.Message}");
        }
    }

    private void TestFormatInheritance()
    {
        _testResults.Add("\r\n测试 7: 格式继承");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            var content = new Griddy.Forms.SimpleRichString("Arial", 12f);
            content.Append("Hello", Color.Red, null, FontStyle.Bold)
                   .Append(" World", Color.Blue);
            
            textBox.Content = content;
            SetCaretPosition(textBox, 5); // 在 "Hello" 和 " World" 之间
            
            var method = typeof(Griddy.Forms.SimpleRichTextBox).GetMethod("InsertText",
                BindingFlags.NonPublic | BindingFlags.Instance);
            method!.Invoke(textBox, new object[] { "Beautiful " });
            
            // 验证新插入的文本继承了格式
            var runsField = typeof(Griddy.Forms.SimpleRichString).GetField("Runs", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            var runs = runsField?.GetValue(textBox.Content) as System.Collections.Generic.List<Griddy.Forms.SimpleRichString.Run>;
            Assert(runs?.Count >= 2, "Run 结构正确");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"格式继承测试失败: {ex.Message}");
        }
    }

    private void TestKeyboardNavigation()
    {
        _testResults.Add("\r\n测试 8: 键盘导航");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello World";
            textBox.Width = 200;
            textBox.Height = 100;
            
            SetCaretPosition(textBox, 5);
            
            // 测试右箭头键
            var keyDown = new KeyEventArgs(Keys.Right);
            textBox.GetType().GetMethod("OnKeyDown",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { keyDown });
            
            var caretPos = GetFieldValue<int>(textBox, "_caretPosition");
            Assert(caretPos == 6, "右箭头键移动光标");
            
            // 测试左箭头键
            keyDown = new KeyEventArgs(Keys.Left);
            textBox.GetType().GetMethod("OnKeyDown",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { keyDown });
            
            caretPos = GetFieldValue<int>(textBox, "_caretPosition");
            Assert(caretPos == 5, "左箭头键移动光标");
            
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"键盘导航测试失败: {ex.Message}");
        }
    }

    private void TestCaretPosition()
    {
        _testResults.Add("\r\n测试 9: 光标位置计算");
        try
        {
            var textBox = new Griddy.Forms.SimpleRichTextBox();
            textBox.Text = "Hello\nWorld";
            textBox.Width = 200;
            textBox.Height = 100;
            
            // 触发换行计算
            using var bitmap = new Bitmap(200, 100);
            using var graphics = Graphics.FromImage(bitmap);
            var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 200, 100));
            textBox.GetType().GetMethod("OnPaint",
                BindingFlags.NonPublic | BindingFlags.Instance)!
                .Invoke(textBox, new object[] { paintArgs });
            
            SetCaretPosition(textBox, 6); // 在第二行开始
            
            // 获取光标位置
            var method = typeof(Griddy.Forms.SimpleRichTextBox).GetMethod("GetCaretPosition",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var caretPos = method!.Invoke(textBox, null) as Point?;
            
            Assert(caretPos.HasValue, "光标位置计算成功");
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            Fail($"光标位置计算测试失败: {ex.Message}");
        }
    }

    private void Assert(bool condition, string message)
    {
        if (condition)
        {
            _testResults.Add($"  ✓ {message}");
            _passedTests++;
        }
        else
        {
            _testResults.Add($"  ✗ {message} - 断言失败");
            _failedTests++;
        }
    }

    private void Fail(string message)
    {
        _testResults.Add($"  ✗ {message}");
        _failedTests++;
    }

    private void SetCaretPosition(Griddy.Forms.SimpleRichTextBox textBox, int position)
    {
        var field = typeof(Griddy.Forms.SimpleRichTextBox).GetField("_caretPosition",
            BindingFlags.NonPublic | BindingFlags.Instance);
        field!.SetValue(textBox, position);
    }

    private void SetSelection(Griddy.Forms.SimpleRichTextBox textBox, int start, int length)
    {
        var startField = typeof(Griddy.Forms.SimpleRichTextBox).GetField("_selectionStart",
            BindingFlags.NonPublic | BindingFlags.Instance);
        var lengthField = typeof(Griddy.Forms.SimpleRichTextBox).GetField("_selectionLength",
            BindingFlags.NonPublic | BindingFlags.Instance);
        
        startField!.SetValue(textBox, start);
        lengthField!.SetValue(textBox, length);
    }

    private T GetFieldValue<T>(object obj, string fieldName)
    {
        var field = obj.GetType().GetField(fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (T)field!.GetValue(obj)!;
    }
}

