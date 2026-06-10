using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class SourceModeSelectionForm
{
    private System.ComponentModel.IContainer components = null!;
    private Label lblTitle;
    private Label lblSubtitle;
    private RadioButton rbExistingImages;
    private RadioButton rbZgtWorkflow;
    private Label lblRecommendation;
    private Button btnContinue;
    private Button btnCancel;
    private Panel panelContent;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        lblTitle = new Label();
        lblSubtitle = new Label();
        rbExistingImages = new RadioButton();
        rbZgtWorkflow = new RadioButton();
        lblRecommendation = new Label();
        btnContinue = new Button();
        btnCancel = new Button();
        panelContent = new Panel();
        panelContent.SuspendLayout();
        SuspendLayout();
        // panelContent
        panelContent.BackColor = Color.FromArgb(17, 24, 39);
        panelContent.Controls.Add(lblTitle);
        panelContent.Controls.Add(lblSubtitle);
        panelContent.Controls.Add(rbExistingImages);
        panelContent.Controls.Add(rbZgtWorkflow);
        panelContent.Controls.Add(lblRecommendation);
        panelContent.Controls.Add(btnContinue);
        panelContent.Controls.Add(btnCancel);
        panelContent.Dock = DockStyle.Fill;
        panelContent.Location = new Point(0, 0);
        panelContent.Name = "panelContent";
        panelContent.Padding = new Padding(24);
        panelContent.Size = new Size(620, 300);
        // lblTitle
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(229, 231, 235);
        lblTitle.Location = new Point(24, 22);
        lblTitle.Text = "Choose input source mode";
        // lblSubtitle
        lblSubtitle.ForeColor = Color.FromArgb(156, 163, 175);
        lblSubtitle.Location = new Point(26, 58);
        lblSubtitle.Size = new Size(560, 42);
        lblSubtitle.Text = "This sets whether the mapper uses existing PNG/TIFF SAM images or starts from ZGT files and uses parser-exported PNGs as the raw source.";
        // rbExistingImages
        rbExistingImages.ForeColor = Color.FromArgb(229, 231, 235);
        rbExistingImages.Location = new Point(30, 118);
        rbExistingImages.Size = new Size(540, 26);
        rbExistingImages.Text = "Existing PNG/TIFF images — use an already exported image folder";
        rbExistingImages.Checked = true;
        // rbZgtWorkflow
        rbZgtWorkflow.ForeColor = Color.FromArgb(229, 231, 235);
        rbZgtWorkflow.Location = new Point(30, 154);
        rbZgtWorkflow.Size = new Size(540, 26);
        rbZgtWorkflow.Text = "ZGT files — open parser and use _ZgtExportedPng as raw source";
        // lblRecommendation
        lblRecommendation.ForeColor = Color.FromArgb(245, 158, 11);
        lblRecommendation.Location = new Point(30, 196);
        lblRecommendation.Size = new Size(540, 34);
        lblRecommendation.Text = "Recommendation: -";
        // btnContinue
        btnContinue.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnContinue.Location = new Point(378, 248);
        btnContinue.Size = new Size(100, 30);
        btnContinue.Text = "Continue";
        btnContinue.UseVisualStyleBackColor = true;
        // btnCancel
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.Location = new Point(486, 248);
        btnCancel.Size = new Size(100, 30);
        btnCancel.Text = "Cancel";
        btnCancel.UseVisualStyleBackColor = true;
        // SourceModeSelectionForm
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(15, 23, 42);
        ClientSize = new Size(620, 300);
        Controls.Add(panelContent);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "SourceModeSelectionForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Input Source Mode";
        panelContent.ResumeLayout(false);
        panelContent.PerformLayout();
        ResumeLayout(false);
    }
}
