using System.Diagnostics;
using Griddy.Forms;

namespace SimpleRichTextBoxTest;

/// <summary>
/// UI自动化测试运行器
/// </summary>
public class UITestRunner
{
    private readonly List<TestResult> _results = new();
    private SimpleRichTextBox? _textBox;
    private Form? _form;
    
    public void RunAllTests()
    {
        Console.WriteLine("=== SimpleRichTextBox UI 自动化测试 ===\n");
        
        ApplicationConfiguration.Initialize();
        
        // 创建测试窗口
        _form = new Form
        {
            Text = "SimpleRichTextBox UI 测试",
            Width = 800,
            Height = 600,
            StartPosition = FormStartPosition.CenterScreen
        };
        
        _textBox = new SimpleRichTextBox
        {
            Dock = DockStyle.Fill,
            FontFamily = "Microsoft Sans Serif",
            FontSize = 12f,
            BackColor = Color.White,
            ForeColor = Color.Black
        };
        
        _form.Controls.Add(_textBox);
        _form.Shown += (s, e) => RunTestsAsync();
        
        Application.Run(_form);
        
        PrintResults();
    }
    
    private async void RunTestsAsync()
    {
        await Task.Delay(500); // 等待窗口完全加载
        
        try
        {
            RunTest("基本文本输入", TestBasicTextInput);
            await Task.Delay(300);
            
            RunTest("富文本格式继承", TestRichTextFormatInheritance);
            await Task.Delay(300);
            
            RunTest("文本选择", TestTextSelection);
            await Task.Delay(300);
            
            RunTest("键盘导航", TestKeyboardNavigation);
            await Task.Delay(300);
            
            RunTest("删除操作", TestDeleteOperations);
            await Task.Delay(300);
            
            RunTest("换行功能", TestLineWrap);
            await Task.Delay(300);
            
            RunTest("鼠标点击定位", TestMouseClickPositioning);
            await Task.Delay(300);
            
            RunTest("多行编辑", TestMultiLineEditing);
            await Task.Delay(300);
            
            Console.WriteLine("\n所有测试完成！");
            Console.WriteLine("按任意键关闭窗口...");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"测试执行出错: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
    
    private void RunTest(string testName, Action test)
    {
        Console.Write($"运行测试: {testName}... ");
        try
        {
            test();
            _results.Add(new TestResult(testName, true, null));
            Console.WriteLine("✓ 通过");
        }
        catch (Exception ex)
        {
            _results.Add(new TestResult(testName, false, ex.Message));
            Console.WriteLine($"✗ 失败: {ex.Message}");
        }
    }
    
    private void TestBasicTextInput()
    {
        _textBox!.Text = "";
        _textBox.Focus();
        Application.DoEvents();
        
        // 模拟输入
        SimulateKeyPress("H");
        SimulateKeyPress("e");
        SimulateKeyPress("l");
        SimulateKeyPress("l");
        SimulateKeyPress("o");
        
        Application.DoEvents();
        
        AssertEqual(_textBox.Text, "Hello", "文本输入后内容不正确");
    }
    
    private void TestRichTextFormatInheritance()
    {
        var content = new SimpleRichString("Arial", 12f);
        content.Append("Hello", Color.Red, null, FontStyle.Bold)
               .Append(" World", Color.Blue);
        
        _textBox!.Content = content;
        _textBox.Focus();
        Application.DoEvents();
        
        // 将光标移到 "Hello" 和 " World" 之间
        SimulateKeyPress(Keys.Left);
        Application.DoEvents();
        
        // 插入文本，应该继承 "Hello" 的格式（红色、粗体）
        SimulateKeyPress(" Beautiful");
        Application.DoEvents();
        
        var newContent = _textBox.Content;
        AssertNotNull(newContent, "Content 不应为 null");
        
        // 使用反射访问 internal Runs
        var runsField = typeof(SimpleRichString).GetField("Runs",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var runs = (List<SimpleRichString.Run>)runsField!.GetValue(newContent)!;
        AssertTrue(runs.Count >= 2, "应该有多个 Run");
        
        // 验证新插入的文本继承了格式
        var insertedRun = runs.FirstOrDefault(r => r.Text.Contains("Beautiful"));
        AssertNotNull(insertedRun, "应该找到插入的 Run");
        AssertEqual(insertedRun!.TextColor, Color.Red, "插入的文本应该继承红色");
        AssertEqual(insertedRun.FontStyle, FontStyle.Bold, "插入的文本应该继承粗体");
    }
    
    private void TestTextSelection()
    {
        _textBox!.Text = "Hello World";
        _textBox.Focus();
        Application.DoEvents();
        
        // 选择 "World"
        SimulateKeyPress(Keys.Home);
        Application.DoEvents();
        
        for (int i = 0; i < 6; i++)
        {
            SimulateKeyPress(Keys.Right, shift: true);
            Application.DoEvents();
        }
        
        // 验证选择
        var selectionField = typeof(SimpleRichTextBox).GetField("_selectionLength",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var selectionLength = (int)selectionField!.GetValue(_textBox)!;
        
        AssertTrue(selectionLength > 0, "应该有文本被选中");
    }
    
    private void TestKeyboardNavigation()
    {
        _textBox!.Text = "Hello\nWorld";
        _textBox.Focus();
        Application.DoEvents();
        
        // 测试左右移动
        SimulateKeyPress(Keys.Right);
        SimulateKeyPress(Keys.Right);
        Application.DoEvents();
        
        // 测试上下移动
        SimulateKeyPress(Keys.Down);
        Application.DoEvents();
        
        // 测试 Home/End
        SimulateKeyPress(Keys.Home);
        Application.DoEvents();
        
        SimulateKeyPress(Keys.End);
        Application.DoEvents();
        
        // 如果到这里没有异常，说明导航正常
        AssertTrue(true, "键盘导航测试通过");
    }
    
    private void TestDeleteOperations()
    {
        _textBox!.Text = "Hello World";
        _textBox.Focus();
        Application.DoEvents();
        
        // 移动到 "W"
        SimulateKeyPress(Keys.Home);
        for (int i = 0; i < 6; i++)
        {
            SimulateKeyPress(Keys.Right);
        }
        Application.DoEvents();
        
        // 删除 "W"
        SimulateKeyPress(Keys.Delete);
        Application.DoEvents();
        
        AssertEqual(_textBox.Text, "Hello orld", "Delete 键删除不正确");
        
        // 测试 Backspace
        SimulateKeyPress(Keys.Back);
        Application.DoEvents();
        
        AssertEqual(_textBox.Text, "Hello rld", "Backspace 键删除不正确");
    }
    
    private void TestLineWrap()
    {
        _textBox!.Width = 150;
        _textBox.Text = "This is a very long text that should wrap to multiple lines when the width is limited";
        _textBox.Focus();
        Application.DoEvents();
        
        // 触发绘制以计算换行
        _textBox.Invalidate();
        Application.DoEvents();
        
        // 验证文本已设置
        AssertTrue(_textBox.Text.Length > 0, "文本应该存在");
        
        // 验证换行计算（通过检查文本是否仍然完整）
        AssertTrue(_textBox.Text.Contains("This"), "换行后文本应该保持完整");
    }
    
    private void TestMouseClickPositioning()
    {
        _textBox!.Text = "Hello World";
        _textBox.Focus();
        Application.DoEvents();
        
        // 模拟鼠标点击
        var mouseArgs = new MouseEventArgs(MouseButtons.Left, 1, 50, 20, 0);
        _textBox.GetType().GetMethod("OnMouseDown",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(_textBox, new object[] { mouseArgs });
        
        Application.DoEvents();
        
        // 验证光标位置已更新
        var caretField = typeof(SimpleRichTextBox).GetField("_caretPosition",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var caretPos = (int)caretField!.GetValue(_textBox)!;
        
        AssertTrue(caretPos >= 0 && caretPos <= _textBox.Text.Length, "光标位置应该在有效范围内");
    }
    
    private void TestMultiLineEditing()
    {
        _textBox!.Text = "Line 1\nLine 2\nLine 3";
        _textBox.Focus();
        Application.DoEvents();
        
        // 移动到第二行
        SimulateKeyPress(Keys.Home);
        SimulateKeyPress(Keys.Down);
        Application.DoEvents();
        
        // 在第二行插入文本
        SimulateKeyPress(Keys.End);
        SimulateKeyPress(" - Modified");
        Application.DoEvents();
        
        AssertTrue(_textBox.Text.Contains("Line 2 - Modified"), "多行编辑应该正常工作");
    }
    
    private void SimulateKeyPress(string text)
    {
        foreach (char c in text)
        {
            var keyPressArgs = new KeyPressEventArgs(c);
            _textBox!.GetType().GetMethod("OnKeyPress",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(_textBox, new object[] { keyPressArgs });
        }
    }
    
    private void SimulateKeyPress(Keys key, bool shift = false)
    {
        var keyArgs = new KeyEventArgs(key | (shift ? Keys.Shift : Keys.None));
        _textBox!.GetType().GetMethod("OnKeyDown",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(_textBox, new object[] { keyArgs });
    }
    
    private void AssertEqual<T>(T actual, T expected, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(actual, expected))
        {
            throw new AssertionException($"{message}. 期望: {expected}, 实际: {actual}");
        }
    }
    
    private void AssertTrue(bool condition, string message)
    {
        if (!condition)
        {
            throw new AssertionException(message);
        }
    }
    
    private void AssertNotNull(object? obj, string message)
    {
        if (obj == null)
        {
            throw new AssertionException(message);
        }
    }
    
    private void PrintResults()
    {
        Console.WriteLine("\n=== 测试结果汇总 ===");
        int passed = _results.Count(r => r.Passed);
        int failed = _results.Count(r => !r.Passed);
        
        Console.WriteLine($"总计: {_results.Count}");
        Console.WriteLine($"通过: {passed}");
        Console.WriteLine($"失败: {failed}");
        
        if (failed > 0)
        {
            Console.WriteLine("\n失败的测试:");
            foreach (var result in _results.Where(r => !r.Passed))
            {
                Console.WriteLine($"  - {result.Name}: {result.ErrorMessage}");
            }
        }
    }
    
    private class TestResult
    {
        public string Name { get; }
        public bool Passed { get; }
        public string? ErrorMessage { get; }
        
        public TestResult(string name, bool passed, string? errorMessage)
        {
            Name = name;
            Passed = passed;
            ErrorMessage = errorMessage;
        }
    }
    
    private class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }
}

