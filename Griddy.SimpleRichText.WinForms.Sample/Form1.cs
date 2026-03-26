using Griddy.Forms;

namespace Griddy.SimpleRichText.WinForms.Sample;

public partial class Form1 : Form
{
    public Form1()
    {
        InitializeComponent();

    }

    private void Form1_Load(object sender, EventArgs e)
    {
        SimpleRichString richString = new SimpleRichString("微软雅黑", 32);
        richString.Append("Hello World!\n");
        richString.Append("This is a test.",textColor:Color.Red,backgroundColor:Color.Yellow);
        this.simpleRichTextBox1.BackColor = Color.White;
        this.simpleRichTextBox1.Alignment = SimpleRichTextBox.ParagraphAlignment.Left;
        this.simpleRichTextBox1.Content = richString;
    }
}