using System.Reflection;
using Griddy.Spreadsheet.UI.Sample;
using Griddy.Spreadsheet.UI;
using Griddy.Spreadsheet.UI.Interface;

namespace Griddy.UI.Sample
{
    public partial class Form1 : Form
    {
        private IDatabind databind = null!;
        private IWorksheetUI? _worksheetUi;

        public Form1()
        {
            InitializeComponent();
            Initialize();
        }

        void Initialize()
        {
            Control control = new Control() { Dock = DockStyle.Fill };
            splitContainer1.Panel2.Controls.Add(control);
            ChangeDatabind(new BorderDemo2());
        }

        void ChangeDatabind(IDatabind newDatabind)
        {
            databind = newDatabind;
            if (_worksheetUi is not null)
            {
                _worksheetUi.UnBindWorksheet();
            }
            else
            {
                _worksheetUi = new WorkseetUI(splitContainer1.Panel2.Controls[0]);
            }

            _worksheetUi.BindWorksheet(newDatabind.Workbook.ActiveWorksheet);
            ((DatabindBase)newDatabind).InitializeFirstWorksheet(newDatabind.Workbook.ActiveWorksheet);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            string command = @"
                Demos
                    Welcomes
                        Welcome,WelcomeDemo;
                    Charts
                        Chart,ChartDemo;
                    Shapes
                        Shapes,ShapeDemo;
                    Styles
                        Border,BorderDemo;
                        Border2,BorderDemo2;
                        Border3,BorderDemo3;
                        Border4,BorderDemo4;
                        RichText,RichStringDemo;
                        SimpleRichString,SimpleRichStringDemo;
                        Markdown,MarkdownDemo;
                        Interior,InteriorDemo;
                        Interior1,InteriorDemo1;
                        Interiro2,InteriorDemo2;
                        Font,FontDemo;
                        Font1,FontDemo1;
                        StyleDemo,StyleDemo;
                        StyleDemo1,StyleDemo1;
                        FormatConditionDemo,FormatConditionDemo;
                        FormatConditionDemo1,FormatConditionDemo1;
                        NumberFormat,NumberFormatDemo;
                    Formulas
                        Formula,FormulaDemo;
                    Events
                        RowHeightEvent,RowHeightEventDemo;
                    Zooms
                        Zoom,ZoomDemo;
                ";
            Dictionary<int, TreeNode> levelNodes = new Dictionary<int, TreeNode>();

            foreach (var line in command.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                // 计算缩进级别（前导空格数）
                int indent = line.TakeWhile(c => c == ' ').Count();
                string trimmedLine = line.Trim().TrimEnd(';');

                if (string.IsNullOrWhiteSpace(trimmedLine))
                    continue;

                string[] parts = trimmedLine.Split(',');
                string key = parts.Length >= 2 ? parts[0].Trim() : "";
                string text = parts.Length >= 2 ? parts[1].Trim() : trimmedLine;

                TreeNode newNode;
                if (indent == 0 || !levelNodes.Any())
                {
                    newNode = treeView1.Nodes.Add(key, text);
                }
                else
                {
                    
                    var parentLevel = levelNodes.Keys.Where(k => k < indent).OrderByDescending(k => k).FirstOrDefault();
                    if (levelNodes.TryGetValue(parentLevel, out TreeNode? parentNode))
                    {
                        newNode = parentNode.Nodes.Add(key, text);
                    }
                    else
                    {
                        newNode = treeView1.Nodes.Add(key, text);
                    }
                }

                levelNodes[indent] = newNode;
                foreach (var k in levelNodes.Keys.Where(k => k > indent).ToList())
                {
                    levelNodes.Remove(k);
                }
            }

            treeView1.ExpandAll();
        }

        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {
            TreeNode? treeNode = e.Node;
            if (treeNode == null)
            {
                return;
            }

            string key = treeNode.Name;
            string value = treeNode.Text;
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            Type? type = Assembly.GetExecutingAssembly().GetType($"Griddy.Spreadsheet.UI.Sample.{value}");
            if (type == null || !typeof(IDatabind).IsAssignableFrom(type)) return;
            if (Activator.CreateInstance(type) is IDatabind newDatabind)
            {
                ChangeDatabind(newDatabind);
            }
        }
    }
}