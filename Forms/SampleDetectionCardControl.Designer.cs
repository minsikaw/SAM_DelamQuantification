using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class SampleDetectionCardControl
{
    private System.ComponentModel.IContainer components = null!;
    private PictureBox picThumbnail;
    private Label lblPosition;
    private Label lblStatus;
    private CheckBox chkSelectedForOutput;
    private Label lblSelection;
    private Label lblRoiSource;
    private Label lblConfidence;
    private Label lblWholeDelam;
    private Label lblTsvDelam;
    private Button btnReviewRoi;
    private Panel pnlStatusStripe;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            picThumbnail.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        picThumbnail = new PictureBox();
        lblPosition = new Label();
        lblStatus = new Label();
        chkSelectedForOutput = new CheckBox();
        lblSelection = new Label();
        lblRoiSource = new Label();
        lblConfidence = new Label();
        lblWholeDelam = new Label();
        lblTsvDelam = new Label();
        btnReviewRoi = new Button();
        pnlStatusStripe = new Panel();
        ((System.ComponentModel.ISupportInitialize)picThumbnail).BeginInit();
        SuspendLayout();
        // 
        // pnlStatusStripe
        // 
        pnlStatusStripe.BackColor = Color.FromArgb(245, 158, 11);
        pnlStatusStripe.Dock = DockStyle.Left;
        pnlStatusStripe.Location = new Point(0, 0);
        pnlStatusStripe.Name = "pnlStatusStripe";
        pnlStatusStripe.Size = new Size(5, 214);
        pnlStatusStripe.TabIndex = 0;
        // 
        // picThumbnail
        // 
        picThumbnail.BackColor = Color.FromArgb(8, 13, 24);
        picThumbnail.BorderStyle = BorderStyle.FixedSingle;
        picThumbnail.Location = new Point(16, 38);
        picThumbnail.Name = "picThumbnail";
        picThumbnail.Size = new Size(188, 96);
        picThumbnail.SizeMode = PictureBoxSizeMode.Zoom;
        picThumbnail.TabIndex = 1;
        picThumbnail.TabStop = false;
        // 
        // lblPosition
        // 
        lblPosition.AutoSize = true;
        lblPosition.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        lblPosition.ForeColor = Color.FromArgb(229, 231, 235);
        lblPosition.Location = new Point(38, 12);
        lblPosition.Name = "lblPosition";
        lblPosition.Size = new Size(42, 19);
        lblPosition.TabIndex = 2;
        lblPosition.Text = "X- Y-";
        // 
        // lblStatus
        // 
        lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblStatus.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblStatus.ForeColor = Color.FromArgb(245, 158, 11);
        lblStatus.Location = new Point(88, 13);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(116, 18);
        lblStatus.TabIndex = 3;
        lblStatus.Text = "Detection pending";
        lblStatus.TextAlign = ContentAlignment.TopRight;
        // 
        // chkSelectedForOutput
        // 
        chkSelectedForOutput.AutoCheck = false;
        chkSelectedForOutput.AutoSize = false;
        chkSelectedForOutput.BackColor = Color.Transparent;
        chkSelectedForOutput.ForeColor = Color.FromArgb(34, 211, 238);
        chkSelectedForOutput.Location = new Point(16, 12);
        chkSelectedForOutput.Name = "chkSelectedForOutput";
        chkSelectedForOutput.Size = new Size(18, 18);
        chkSelectedForOutput.TabIndex = 10;
        chkSelectedForOutput.TabStop = false;
        chkSelectedForOutput.Text = string.Empty;
        chkSelectedForOutput.UseVisualStyleBackColor = false;
        // 
        // lblSelection
        // 
        lblSelection.AutoSize = false;
        lblSelection.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblSelection.ForeColor = Color.FromArgb(34, 211, 238);
        lblSelection.Location = new Point(64, 13);
        lblSelection.Name = "lblSelection";
        lblSelection.Size = new Size(78, 18);
        lblSelection.TabIndex = 9;
        lblSelection.Text = string.Empty;
        lblSelection.TextAlign = ContentAlignment.TopCenter;
        lblSelection.Visible = false;
        // 
        // lblRoiSource
        // 
        lblRoiSource.ForeColor = Color.FromArgb(203, 213, 225);
        lblRoiSource.Location = new Point(16, 142);
        lblRoiSource.Name = "lblRoiSource";
        lblRoiSource.Size = new Size(188, 18);
        lblRoiSource.TabIndex = 4;
        lblRoiSource.Text = "ROI: Auto detected";
        // 
        // lblConfidence
        // 
        lblConfidence.ForeColor = Color.FromArgb(156, 163, 175);
        lblConfidence.Location = new Point(16, 160);
        lblConfidence.Name = "lblConfidence";
        lblConfidence.Size = new Size(188, 18);
        lblConfidence.TabIndex = 5;
        lblConfidence.Text = "Area check: -";
        // 
        // lblWholeDelam
        // 
        lblWholeDelam.ForeColor = Color.FromArgb(156, 163, 175);
        lblWholeDelam.Location = new Point(16, 178);
        lblWholeDelam.Name = "lblWholeDelam";
        lblWholeDelam.Size = new Size(92, 18);
        lblWholeDelam.TabIndex = 6;
        lblWholeDelam.Text = "Whole: -";
        // 
        // lblTsvDelam
        // 
        lblTsvDelam.ForeColor = Color.FromArgb(156, 163, 175);
        lblTsvDelam.Location = new Point(112, 178);
        lblTsvDelam.Name = "lblTsvDelam";
        lblTsvDelam.Size = new Size(92, 18);
        lblTsvDelam.TabIndex = 7;
        lblTsvDelam.Text = "TSV: -";
        // 
        // btnReviewRoi
        // 
        btnReviewRoi.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        btnReviewRoi.FlatStyle = FlatStyle.Flat;
        btnReviewRoi.ForeColor = Color.FromArgb(229, 231, 235);
        btnReviewRoi.Location = new Point(16, 204);
        btnReviewRoi.Name = "btnReviewRoi";
        btnReviewRoi.Size = new Size(188, 28);
        btnReviewRoi.TabIndex = 8;
        btnReviewRoi.Text = "Review ROI";
        btnReviewRoi.UseVisualStyleBackColor = false;
        // 
        // SampleDetectionCardControl
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(31, 41, 55);
        Controls.Add(btnReviewRoi);
        Controls.Add(lblTsvDelam);
        Controls.Add(lblWholeDelam);
        Controls.Add(lblConfidence);
        Controls.Add(lblRoiSource);
        Controls.Add(lblSelection);
        Controls.Add(lblStatus);
        Controls.Add(lblPosition);
        Controls.Add(chkSelectedForOutput);
        Controls.Add(picThumbnail);
        Controls.Add(pnlStatusStripe);
        Margin = new Padding(8);
        Name = "SampleDetectionCardControl";
        Size = new Size(220, 242);
        ((System.ComponentModel.ISupportInitialize)picThumbnail).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
