using Griddy.Forms;
using System.Drawing;

namespace Griddy.SimpleRichTextBox.TestApp;

public partial class TestForm : Form
{
    private Griddy.Forms.SimpleRichTextBox _textBox;
    private Button _btnTestPlainText;
    private Button _btnTestRichText;
    private Button _btnTestInsert;
    private Button _btnTestDelete;
    private Button _btnTestSelection;
    private Button _btnClear;
    private Label _lblStatus;
    private TextBox _txtLog;

    public TestForm()
    {
        InitializeComponent();
        SetupUI();
        SetupTests();
    }

    private void InitializeComponent()
    {
        this.Text = "SimpleRichTextBox 测试程序";
        this.Size = new Size(1200, 800);
        this.StartPosition = FormStartPosition.CenterScreen;
    }

    private void SetupUI()
    {
        // 创建主文本框
        _textBox = new Griddy.Forms.SimpleRichTextBox
        {
            Location = new Point(10, 10),
            Size = new Size(800, 400),
            FontFamily = "Microsoft Sans Serif",
            FontSize = 12f,
            BackColor = Color.White,
            ForeColor = Color.Black
        };
        this.Controls.Add(_textBox);

        // 创建按钮面板
        var panel = new Panel
        {
            Location = new Point(820, 10),
            Size = new Size(360, 400),
            BorderStyle = BorderStyle.FixedSingle
        };

        int yPos = 10;
        int buttonHeight = 35;
        int spacing = 10;

        _btnTestPlainText = new Button
        {
            Text = "测试普通文本",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight)
        };
        yPos += buttonHeight + spacing;

        _btnTestRichText = new Button
        {
            Text = "测试富文本",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight)
        };
        yPos += buttonHeight + spacing;

        _btnTestInsert = new Button
        {
            Text = "测试插入文本",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight)
        };
        yPos += buttonHeight + spacing;

        _btnTestDelete = new Button
        {
            Text = "测试删除",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight)
        };
        yPos += buttonHeight + spacing;

        _btnTestSelection = new Button
        {
            Text = "测试选择",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight)
        };
        yPos += buttonHeight + spacing;

        _btnClear = new Button
        {
            Text = "清空",
            Location = new Point(10, yPos),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightCoral
        };
        yPos += buttonHeight + spacing;
        
        // 新增功能测试按钮
        var btnUndo = new Button
        {
            Text = "撤销 (Ctrl+Z)",
            Location = new Point(180, 10),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightBlue
        };
        
        var btnRedo = new Button
        {
            Text = "重做 (Ctrl+Y)",
            Location = new Point(180, 50),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightBlue
        };
        
        var btnFind = new Button
        {
            Text = "查找 (Ctrl+F)",
            Location = new Point(180, 90),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightGreen
        };
        
        var btnFindReplace = new Button
        {
            Text = "查找替换 (Ctrl+H)",
            Location = new Point(180, 130),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightGreen
        };
        
        var btnCopyFormat = new Button
        {
            Text = "复制格式",
            Location = new Point(180, 170),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightYellow
        };
        
        var btnPasteFormat = new Button
        {
            Text = "粘贴格式",
            Location = new Point(180, 210),
            Size = new Size(160, buttonHeight),
            BackColor = Color.LightYellow
        };
        
        var btnAlignLeft = new Button
        {
            Text = "左对齐",
            Location = new Point(180, 250),
            Size = new Size(75, buttonHeight),
            BackColor = Color.LightPink
        };
        
        var btnAlignCenter = new Button
        {
            Text = "居中",
            Location = new Point(265, 250),
            Size = new Size(75, buttonHeight),
            BackColor = Color.LightPink
        };
        
        var btnAlignRight = new Button
        {
            Text = "右对齐",
            Location = new Point(180, 290),
            Size = new Size(75, buttonHeight),
            BackColor = Color.LightPink
        };

        _lblStatus = new Label
        {
            Text = "状态: 就绪",
            Location = new Point(10, yPos),
            Size = new Size(340, 30),
            BorderStyle = BorderStyle.FixedSingle
        };
        yPos += 40;

        _txtLog = new TextBox
        {
            Location = new Point(10, yPos),
            Size = new Size(340, 200),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9f)
        };

        panel.Controls.AddRange(new Control[]
        {
            _btnTestPlainText, _btnTestRichText, _btnTestInsert,
            _btnTestDelete, _btnTestSelection, _btnClear,
            btnUndo, btnRedo, btnFind, btnFindReplace,
            btnCopyFormat, btnPasteFormat,
            btnAlignLeft, btnAlignCenter, btnAlignRight,
            _lblStatus, _txtLog
        });
        
        // 添加自动化测试按钮到面板
        var btnAutoTest = new Button
        {
            Text = "运行自动化测试",
            Location = new Point(265, 290),
            Size = new Size(75, buttonHeight),
            BackColor = Color.LightGreen
        };
        btnAutoTest.Click += BtnAutoTest_Click;
        panel.Controls.Add(btnAutoTest);

        this.Controls.Add(panel);

        // 状态栏
        var statusBar = new Label
        {
            Text = "提示: Ctrl+Z撤销 | Ctrl+Y重做 | Ctrl+F查找 | Ctrl+H查找替换 | Ctrl+Shift+R复制格式 | Ctrl+Shift+T粘贴格式",
            Location = new Point(10, 420),
            Size = new Size(1170, 30),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.LightBlue
        };
        this.Controls.Add(statusBar);
    }

    private void SetupTests()
    {
        _btnTestPlainText.Click += BtnTestPlainText_Click;
        _btnTestRichText.Click += BtnTestRichText_Click;
        _btnTestInsert.Click += BtnTestInsert_Click;
        _btnTestDelete.Click += BtnTestDelete_Click;
        _btnTestSelection.Click += BtnTestSelection_Click;
        _btnClear.Click += BtnClear_Click;

        // 监听文本框变化
        _textBox.TextChanged += (s, e) => Log($"文本已更改: 长度 = {_textBox.Text.Length}");
    }

    private void BtnAutoTest_Click(object? sender, EventArgs e)
    {
        Log("=== 开始运行自动化测试 ===");
        var runner = new AutomatedTestRunner();
        runner.RunAllTests();
        Log("自动化测试完成，请查看弹出的测试结果窗口");
    }

    private void Log(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        _txtLog.AppendText($"[{timestamp}] {message}\r\n");
        _txtLog.SelectionStart = _txtLog.Text.Length;
        _txtLog.ScrollToCaret();
        _lblStatus.Text = $"状态: {message}";
    }

    private void BtnTestPlainText_Click(object? sender, EventArgs e)
    {
        Log("=== 测试普通文本 ===");
        _textBox.Text = "这是一个普通文本测试。\n支持多行文本。\n可以输入很长的文本内容来测试自动换行功能，看看文本是否能够正确地根据控件宽度自动换行。";
        Log("已设置普通文本");
    }

    private void BtnTestRichText_Click(object? sender, EventArgs e)
    {
        Log("=== 测试富文本 ===");
        var content = new Griddy.Forms.SimpleRichString("Microsoft Sans Serif", 12f);
        content.Append("这是", Color.Black)
               .Append("红色", Color.Red)
               .Append("文本，", Color.Black)
               .Append("这是", Color.Black)
               .Append("蓝色", Color.Blue)
               .Append("文本。\n", Color.Black)
               .Append("这是", Color.Black)
               .Append("粗体", Color.Black, null, FontStyle.Bold)
               .Append("文本，", Color.Black)
               .Append("这是", Color.Black)
               .Append("斜体", Color.Black, null, FontStyle.Italic)
               .Append("文本。\n", Color.Black)
               .Append("这是", Color.Black)
               .Append("黄色背景", Color.Black, Color.Yellow)
               .Append("的文本。", Color.Black);

        _textBox.Content = content;
        // 使用反射访问 Runs（因为它是 internal）
        var runsField = typeof(Griddy.Forms.SimpleRichString).GetField("Runs", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var runs = runsField?.GetValue(content) as System.Collections.Generic.List<Griddy.Forms.SimpleRichString.Run>;
        Log($"已设置富文本，包含 {runs?.Count ?? 0} 个 Run");
    }

    private void BtnTestInsert_Click(object? sender, EventArgs e)
    {
        Log("=== 测试插入文本 ===");
        if (string.IsNullOrEmpty(_textBox.Text))
        {
            _textBox.Text = "原始文本";
            Log("已设置初始文本");
        }

        // 模拟在中间插入
        _textBox.Focus();
        _textBox.Text = _textBox.Text.Insert(Math.Min(2, _textBox.Text.Length), "[插入]");
        Log("已在位置 2 插入文本 '[插入]'");
        Log($"当前文本: {_textBox.Text}");
    }

    private void BtnTestDelete_Click(object? sender, EventArgs e)
    {
        Log("=== 测试删除文本 ===");
        if (string.IsNullOrEmpty(_textBox.Text))
        {
            Log("文本为空，无法删除");
            return;
        }

        // 模拟删除中间部分
        if (_textBox.Text.Length > 5)
        {
            var originalText = _textBox.Text;
            _textBox.Text = _textBox.Text.Remove(2, 3);
            Log($"已删除位置 2-4 的文本");
            Log($"原文本: {originalText}");
            Log($"新文本: {_textBox.Text}");
        }
        else
        {
            Log("文本太短，无法删除");
        }
    }

    private void BtnTestSelection_Click(object? sender, EventArgs e)
    {
        Log("=== 测试选择功能 ===");
        if (string.IsNullOrEmpty(_textBox.Text))
        {
            Log("文本为空，请先设置文本");
            return;
        }

        _textBox.Focus();
        Log("请使用鼠标拖拽选择文本，或使用 Shift+方向键选择");
        Log("提示: 选择后可以按 Delete 或 Backspace 删除");
    }

    private void BtnClear_Click(object? sender, EventArgs e)
    {
        Log("=== 清空文本 ===");
        _textBox.Text = "";
        _textBox.Content = null;
        _txtLog.Clear();
        Log("已清空所有内容");
    }
}

