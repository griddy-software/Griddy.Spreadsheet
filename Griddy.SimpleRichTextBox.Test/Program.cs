using System.Reflection;
using System.Text;
using Griddy.Forms;

namespace SimpleRichTextBoxTest;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        
        // 使用 UI 测试运行器
        var runner = new UITestRunner();
        runner.RunAllTests();
    }
    
    static void RunTest(string testName, Action<SimpleRichTextBox, List<TestResult>> testAction, List<TestResult> results)
    {
        Console.WriteLine($"\n运行测试: {testName}");
        try
        {
            var textBox = new SimpleRichTextBox();
            textBox.Width = 300;
            textBox.Height = 200;
            
            var testResults = new List<TestResult>();
            testAction(textBox, testResults);
            
            foreach (var result in testResults)
            {
                results.Add(new TestResult
                {
                    TestName = $"{testName} - {result.TestName}",
                    Passed = result.Passed,
                    ErrorMessage = result.ErrorMessage
                });
            }
            
            textBox.Dispose();
        }
        catch (Exception ex)
        {
            results.Add(new TestResult
            {
                TestName = testName,
                Passed = false,
                ErrorMessage = ex.Message
            });
        }
    }
    
    static void TestBasicProperties(SimpleRichTextBox textBox, List<TestResult> results)
    {
        // 测试 Text 属性
        textBox.Text = "Hello World";
        AssertEqual("Hello World", textBox.Text, "Text 属性设置", results);
        
        // 测试 FontFamily
        textBox.FontFamily = "Arial";
        AssertEqual("Arial", textBox.FontFamily, "FontFamily 属性", results);
        
        // 测试 FontSize
        textBox.FontSize = 14f;
        AssertEqual(14f, textBox.FontSize, "FontSize 属性", results);
        
        // 测试空文本
        textBox.Text = "";
        AssertEqual("", textBox.Text, "空文本", results);
    }
    
    static void TestTextInsertion(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello World";
        SetCaretPosition(textBox, 5);
        
        InsertText(textBox, "Beautiful ");
        AssertEqual("Hello Beautiful World", textBox.Text, "文本插入", results);
    }
    
    static void TestTextDeletion(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello Beautiful World";
        SetCaretPosition(textBox, 6);
        SetSelection(textBox, 6, 9); // 选择 "Beautiful"
        
        DeleteSelection(textBox);
        AssertEqual("Hello  World", textBox.Text, "删除选择", results);
        
        // 测试 Backspace
        textBox.Text = "Hello World";
        SetCaretPosition(textBox, 5);
        DeleteCharacter(textBox, true); // Backspace
        AssertEqual("Hell World", textBox.Text, "Backspace 删除", results);
        
        // 测试 Delete
        textBox.Text = "Hello World";
        SetCaretPosition(textBox, 5);
        DeleteCharacter(textBox, false); // Delete
        AssertEqual("HelloWorld", textBox.Text, "Delete 删除", results);
    }
    
    static void TestRichTextFormatInheritance(SimpleRichTextBox textBox, List<TestResult> results)
    {
        var content = new SimpleRichString("Arial", 12f);
        content.Append("Hello", Color.Red, null, FontStyle.Bold)
               .Append(" World", Color.Blue);
        
        textBox.Content = content;
        AssertEqual("Hello World", textBox.Text, "富文本内容设置", results);
        
        // 测试格式继承
        SetCaretPosition(textBox, 5); // 在 "Hello" 和 " World" 之间
        InsertText(textBox, "Beautiful ");
        
        // 验证新插入的文本继承了格式（通过反射访问 internal 成员）
        var runsProperty = typeof(SimpleRichString).GetProperty("Runs", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        var runs = (List<SimpleRichString.Run>)runsProperty!.GetValue(textBox.Content!)!;
        AssertTrue(runs.Count >= 2, "富文本 Run 数量", results);
        
        // 验证插入的文本使用了正确的格式（应该是红色和粗体，因为插入在第一个Run之后）
        var insertedRun = runs.FirstOrDefault(r => r.Text.Contains("Beautiful"));
        if (insertedRun != null)
        {
            AssertEqual(Color.Red, insertedRun.TextColor, "插入文本继承颜色", results);
            AssertEqual(FontStyle.Bold, insertedRun.FontStyle, "插入文本继承样式", results);
        }
    }
    
    static void TestCaretMovement(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello World";
        
        // 测试右移
        SetCaretPosition(textBox, 0);
        MoveCaret(textBox, 1);
        AssertEqual(1, GetCaretPosition(textBox), "光标右移", results);
        
        // 测试左移
        MoveCaret(textBox, -1);
        AssertEqual(0, GetCaretPosition(textBox), "光标左移", results);
        
        // 测试移动到末尾
        SetCaretPosition(textBox, 0);
        for (int i = 0; i < textBox.Text.Length; i++)
        {
            MoveCaret(textBox, 1);
        }
        AssertEqual(textBox.Text.Length, GetCaretPosition(textBox), "光标移动到末尾", results);
    }
    
    static void TestTextSelection(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello Beautiful World";
        
        // 设置选择
        SetSelection(textBox, 6, 9); // 选择 "Beautiful"
        var selectionStart = GetSelectionStart(textBox);
        var selectionLength = GetSelectionLength(textBox);
        
        AssertEqual(6, selectionStart, "选择开始位置", results);
        AssertEqual(9, selectionLength, "选择长度", results);
        
        // 删除选择
        DeleteSelection(textBox);
        AssertEqual("Hello  World", textBox.Text, "删除选择后的文本", results);
    }
    
    static void TestLineWrap(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Width = 100; // 设置较小的宽度以触发换行
        textBox.Text = "This is a very long text that should wrap to multiple lines when the width is limited";
        
        // 触发换行计算
        using var bitmap = new Bitmap(300, 200);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 300, 200));
        
        var onPaintMethod = typeof(SimpleRichTextBox).GetMethod("OnPaint", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        onPaintMethod!.Invoke(textBox, new object[] { paintArgs });
        
        // 验证文本仍然正确
        AssertTrue(textBox.Text.Length > 0, "换行后文本不为空", results);
    }
    
    static void TestMouseClickPositioning(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello World";
        textBox.Width = 300;
        textBox.Height = 100;
        
        // 触发换行计算
        using var bitmap = new Bitmap(300, 100);
        using var graphics = Graphics.FromImage(bitmap);
        var paintArgs = new PaintEventArgs(graphics, new Rectangle(0, 0, 300, 100));
        var onPaintMethod = typeof(SimpleRichTextBox).GetMethod("OnPaint", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        onPaintMethod!.Invoke(textBox, new object[] { paintArgs });
        
        // 模拟鼠标点击
        var mouseArgs = new MouseEventArgs(MouseButtons.Left, 1, 50, 20, 0);
        var onMouseDownMethod = typeof(SimpleRichTextBox).GetMethod("OnMouseDown", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        onMouseDownMethod!.Invoke(textBox, new object[] { mouseArgs });
        
        // 验证光标位置已更新
        var caretPos = GetCaretPosition(textBox);
        AssertTrue(caretPos >= 0 && caretPos <= textBox.Text.Length, "鼠标点击后光标位置有效", results);
    }
    
    static void TestKeyboardInput(SimpleRichTextBox textBox, List<TestResult> results)
    {
        textBox.Text = "Hello";
        SetCaretPosition(textBox, 5);
        
        // 模拟键盘输入
        var keyPressArgs = new KeyPressEventArgs(' ');
        var onKeyPressMethod = typeof(SimpleRichTextBox).GetMethod("OnKeyPress", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        onKeyPressMethod!.Invoke(textBox, new object[] { keyPressArgs });
        
        AssertEqual("Hello ", textBox.Text, "键盘输入空格", results);
        
        // 测试输入字母
        keyPressArgs = new KeyPressEventArgs('W');
        onKeyPressMethod.Invoke(textBox, new object[] { keyPressArgs });
        AssertEqual("Hello W", textBox.Text, "键盘输入字母", results);
    }
    
    // 辅助方法
    static void SetCaretPosition(SimpleRichTextBox textBox, int position)
    {
        var field = typeof(SimpleRichTextBox).GetField("_caretPosition", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        field!.SetValue(textBox, position);
    }
    
    static int GetCaretPosition(SimpleRichTextBox textBox)
    {
        var field = typeof(SimpleRichTextBox).GetField("_caretPosition", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (int)field!.GetValue(textBox)!;
    }
    
    static void SetSelection(SimpleRichTextBox textBox, int start, int length)
    {
        var startField = typeof(SimpleRichTextBox).GetField("_selectionStart", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        var lengthField = typeof(SimpleRichTextBox).GetField("_selectionLength", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        
        startField!.SetValue(textBox, start);
        lengthField!.SetValue(textBox, length);
    }
    
    static int GetSelectionStart(SimpleRichTextBox textBox)
    {
        var field = typeof(SimpleRichTextBox).GetField("_selectionStart", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (int)field!.GetValue(textBox)!;
    }
    
    static int GetSelectionLength(SimpleRichTextBox textBox)
    {
        var field = typeof(SimpleRichTextBox).GetField("_selectionLength", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (int)field!.GetValue(textBox)!;
    }
    
    static void InsertText(SimpleRichTextBox textBox, string text)
    {
        var method = typeof(SimpleRichTextBox).GetMethod("InsertText", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        method!.Invoke(textBox, new object[] { text });
    }
    
    static void DeleteSelection(SimpleRichTextBox textBox)
    {
        var method = typeof(SimpleRichTextBox).GetMethod("DeleteSelection", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        method!.Invoke(textBox, null);
    }
    
    static void DeleteCharacter(SimpleRichTextBox textBox, bool isBackspace)
    {
        var keyCode = isBackspace ? Keys.Back : Keys.Delete;
        var keyArgs = new KeyEventArgs(keyCode);
        
        var method = typeof(SimpleRichTextBox).GetMethod("OnKeyDown", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        method!.Invoke(textBox, new object[] { keyArgs });
    }
    
    static void MoveCaret(SimpleRichTextBox textBox, int direction)
    {
        var method = typeof(SimpleRichTextBox).GetMethod("MoveCaret", 
            BindingFlags.NonPublic | BindingFlags.Instance);
        method!.Invoke(textBox, new object[] { direction, false });
    }
    
    static void AssertEqual<T>(T expected, T actual, string testName, List<TestResult> results)
    {
        bool passed = EqualityComparer<T>.Default.Equals(expected, actual);
        results.Add(new TestResult
        {
            TestName = testName,
            Passed = passed,
            ErrorMessage = passed ? null : $"期望: {expected}, 实际: {actual}"
        });
    }
    
    static void AssertTrue(bool condition, string testName, List<TestResult> results)
    {
        results.Add(new TestResult
        {
            TestName = testName,
            Passed = condition,
            ErrorMessage = condition ? null : "条件为 false"
        });
    }
    
    class TestResult
    {
        public string TestName { get; set; } = "";
        public bool Passed { get; set; }
        public string? ErrorMessage { get; set; }
    }
}

