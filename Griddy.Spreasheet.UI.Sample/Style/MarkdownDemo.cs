namespace Griddy.Spreadsheet.UI.Sample;

internal class MarkdownDemo : DatabindBase
{
    public override void InitializeFirstWorksheet(IWorksheet worksheet)
    {
        MarkdownValue markdownValue = new MarkdownValue("**This is a** *rich text* example.");
        IRange A1 = worksheet.Cells["A1"];
        A1.Value = markdownValue;
        A1.AutoFit();

        MarkdownValue markdown = new MarkdownValue();
        markdown.Value = @"
                            # 笔记_1
# Markdown 编辑器

这是 ToMarkdown 提供的一个功能强大的在线 Markdown 编辑器，支持 **WYSIWYG 编辑**、**实时渲染（类似 Typora**、**分屏预览模式**和更多功能，比如绘制流程图、甘特图、时序图、任务列表、Echarts 图表、HTML 自动转换为 Markdown 等功能。

## 主要功能

### 1. 多语言支持

* 简体中文
* 繁体中文
* 英语
* 日语
* 韩语
  以及更多界面语言

### 2. 主题切换

* 明暗主题
* 自动跟随系统主题
* 代码块主题

### 3. 编辑模式

* 即时渲染模式
* 分屏预览模式
* 所见即所得模式

### 4. 增强型 Markdown

* GFM 语法支持
* 数学公式支持
* 代码高亮
* 任务列表
* 表格编辑
* 脚注
* 目录生成

### 5. 导出选项

* 导出为 Markdown
* 导出为 PDF（即将推出）
* 导出为图片（即将推出）

## 快捷键

| 功能   | 快捷键   |
| ------ | -------- |
| 加粗   | Ctrl + B |
| 斜体   | Ctrl + I |
| 链接   | Ctrl + K |
| 代码块 | Ctrl + U |

## 示例

### 代码块

```javascript
// JavaScript 示例
function greeting(name) {
  return `你好，${name}！`;
}
console.log(greeting('ToMarkdown'));
```

### 数学公式

行内公式：$E = mc^2$

块级公式：

$$
\sum_{i=1}^n a_i=0
$$

### 图片

![这是替代文本](/tomarkdown.png """"这是示例图片"""")

### 链接

你可能正在使用 [Markdown 编辑器](https://www.tomarkdown.org/editor/)。

### 引用

> ToMarkdown 让 Markdown 编辑变得简单、高效且专业。

感谢使用 ToMarkdown！            
";
        worksheet.Cells["A3"].Value = markdown;
        worksheet.Cells["A3"].AutoFit();
    }
}