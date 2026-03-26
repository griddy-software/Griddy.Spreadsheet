using Griddy.Forms;

namespace Griddy.SimpleRichTextBox.TestApp;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TestForm());
    }
}

