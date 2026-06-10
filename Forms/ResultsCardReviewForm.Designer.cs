namespace RFGAN.SampleMapper.Forms;

partial class ResultsCardReviewForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblLegend;
    private System.Windows.Forms.FlowLayoutPanel _flow;
    private System.Windows.Forms.Label _summary;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new System.Windows.Forms.Panel();
        lblTitle = new System.Windows.Forms.Label();
        _summary = new System.Windows.Forms.Label();
        lblLegend = new System.Windows.Forms.Label();
        _flow = new System.Windows.Forms.FlowLayoutPanel();
        headerPanel.SuspendLayout();
        SuspendLayout();
        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.FromArgb(11, 18, 32);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(_summary);
        headerPanel.Controls.Add(lblLegend);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 76;
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new System.Windows.Forms.Padding(22, 10, 22, 10);
        // lblTitle
        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 18F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        lblTitle.Location = new System.Drawing.Point(22, 10);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "Result Card Review";
        // _summary
        _summary.AutoSize = true;
        _summary.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _summary.Location = new System.Drawing.Point(24, 46);
        _summary.Name = "_summary";
        // lblLegend
        lblLegend.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        lblLegend.AutoSize = true;
        lblLegend.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        lblLegend.Location = new System.Drawing.Point(620, 28);
        lblLegend.Name = "lblLegend";
        lblLegend.Text = "Red = delamination present   Green = detected/no delam   Yellow = detection failed or needs review";
        // _flow
        _flow.AutoScroll = true;
        _flow.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _flow.Dock = System.Windows.Forms.DockStyle.Fill;
        _flow.Name = "_flow";
        _flow.Padding = new System.Windows.Forms.Padding(18);
        _flow.WrapContents = true;
        // ResultsCardReviewForm
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        ClientSize = new System.Drawing.Size(1280, 820);
        Controls.Add(_flow);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        MinimumSize = new System.Drawing.Size(1100, 720);
        Name = "ResultsCardReviewForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "Result Card Review";
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        ResumeLayout(false);
    }
}
