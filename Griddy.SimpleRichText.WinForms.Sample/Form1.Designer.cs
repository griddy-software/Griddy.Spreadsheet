namespace Griddy.SimpleRichText.WinForms.Sample;

partial class Form1
{
    /// <summary>
    ///  Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    ///  Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    ///  Required method for Designer support - do not modify
    ///  the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        simpleRichTextBox1 = new Griddy.Forms.SimpleRichTextBox();
        SuspendLayout();
        // 
        // simpleRichTextBox1
        // 
        simpleRichTextBox1.Dock = DockStyle.Fill;
        simpleRichTextBox1.Location = new Point(0, 0);
        simpleRichTextBox1.Name = "simpleRichTextBox1";
        simpleRichTextBox1.Size = new Size(800, 450);
        simpleRichTextBox1.TabIndex = 0;
        simpleRichTextBox1.Text = "simpleRichTextBox1";
        // 
        // Form1
        // 
        AutoScaleDimensions = new SizeF(13F, 28F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(800, 450);
        Controls.Add(simpleRichTextBox1);
        Name = "Form1";
        Text = "Form1";
        Load += Form1_Load;
        ResumeLayout(false);
    }

    #endregion

    private Forms.SimpleRichTextBox simpleRichTextBox1;
}