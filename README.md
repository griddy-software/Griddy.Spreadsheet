# Griddy Spreadsheet

## What's new

#### Feature 

* WinForms support only
* Rich cell formatting (font, size, color, borders, alignment, wrapping, rotation)
* Cell value Type : markdown,richstring,string,number
* CalcEngine:Excel-compatible functions including SUM, VLOOKUP, IF,and more
* Charts, and drawing objects
* Merge cells
* 
## Supported Frameworks

|    Framework     |       Target        |
| ---------------- | ------------------- |
| .NET 8 (Windows) | `net8.0-windows` |
          
## Quick Start

### WinForms

```csharp
worksheet.Settings.HorizontalGridLine = false;
worksheet.Settings.VerticalGridLine = false;
IRange B1F1 = worksheet.Range("B1:F1");
B1F1.Merge();
B1F1.Font.Bold = true;
B1F1.Font.Size = 36;
B1F1.Font.Color = Color.Red;

B1F1.VerticalAlignment = XlVAlign.xlVAlignCenter;
B1F1.HorizontalAlignment = XlHAlign.xlHAlignLeft;
B1F1.Value = "Griddy.Spreadsheet 0.1";
B1F1.AutoFit();
B1F1.Borders[XlBordersIndex.xlEdgeBottom].Color = Color.Blue;
B1F1.Borders[XlBordersIndex.xlEdgeBottom].Weight = XlBorderWeight.xlThick;
```
## Demo Project

A runnable WinForm sample project is available under the `Griddy.Spreasheet.UI.Sample` project.

## Screenshots
Font

![FontDemo](doc/images/font.png)

Style

![StyleDemo](doc/images/style.png "StyleDemo")

Markdown

![MarkdownDemo](doc/images/markdown.png "MarkdownDemo" )

Interior

![InteriroDemo](doc/images/interior.png "InteriroDemo" )

Zoom

![ZoomDemo](doc/images/zoom.png "ZoomDemo")