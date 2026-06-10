using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class SampleDetectionReviewForm
{
    private System.ComponentModel.IContainer components = null!;
    private Panel headerPanel;
    private Label lblTitle;
    private Label lblSummary;
    private CheckBox chkShowAreaOutliersOnly;
    private SplitContainer splitContainer;
    private FlowLayoutPanel flowCards;
    private Panel rightPanel;
    private PictureBox picPreview;
    private PictureBox picAreaDistribution;
    private Label lblSelectedTitle;
    private Label lblSelectedDetails;
    private Label lblSelectedWarnings;
    private Button btnOpenRoiReview;
    private Button btnAcceptAuto;
    private Button btnResetManual;
    private Button btnEditCvParameters;
    private Button btnClose;
    private Panel pnlBusyOverlay;
    private Label lblBusyTitle;
    private Label lblBusyDetail;
    private ProgressBar progressBusy;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            picPreview.Image?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new Panel();
        lblTitle = new Label();
        lblSummary = new Label();
        chkShowAreaOutliersOnly = new CheckBox();
        splitContainer = new SplitContainer();
        flowCards = new FlowLayoutPanel();
        rightPanel = new Panel();
        picPreview = new PictureBox();
        picAreaDistribution = new PictureBox();
        lblSelectedTitle = new Label();
        lblSelectedDetails = new Label();
        lblSelectedWarnings = new Label();
        btnOpenRoiReview = new Button();
        btnAcceptAuto = new Button();
        btnResetManual = new Button();
        btnEditCvParameters = new Button();
        btnClose = new Button();
        pnlBusyOverlay = new Panel();
        lblBusyTitle = new Label();
        lblBusyDetail = new Label();
        progressBusy = new ProgressBar();
        headerPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)splitContainer).BeginInit();
        splitContainer.Panel1.SuspendLayout();
        splitContainer.Panel2.SuspendLayout();
        splitContainer.SuspendLayout();
        rightPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)picPreview).BeginInit();
        ((System.ComponentModel.ISupportInitialize)picAreaDistribution).BeginInit();
        pnlBusyOverlay.SuspendLayout();
        SuspendLayout();
        // 
        // headerPanel
        // 
        headerPanel.BackColor = Color.FromArgb(11, 18, 32);
        headerPanel.Controls.Add(chkShowAreaOutliersOnly);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSummary);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Location = new Point(0, 0);
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new Padding(22, 10, 22, 10);
        headerPanel.Size = new Size(1320, 76);
        headerPanel.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(229, 231, 235);
        lblTitle.Location = new Point(22, 10);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(282, 30);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Sample Detection Review";
        // 
        // lblSummary
        // 
        lblSummary.AutoSize = true;
        lblSummary.ForeColor = Color.FromArgb(156, 163, 175);
        lblSummary.Location = new Point(24, 46);
        lblSummary.Name = "lblSummary";
        lblSummary.Size = new Size(285, 15);
        lblSummary.TabIndex = 1;
        lblSummary.Text = "Review detected samples and manually override ROIs.";
        // 
        // chkShowAreaOutliersOnly
        // 
        chkShowAreaOutliersOnly.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        chkShowAreaOutliersOnly.AutoSize = true;
        chkShowAreaOutliersOnly.ForeColor = Color.FromArgb(245, 158, 11);
        chkShowAreaOutliersOnly.Location = new Point(1118, 44);
        chkShowAreaOutliersOnly.Name = "chkShowAreaOutliersOnly";
        chkShowAreaOutliersOnly.Size = new Size(180, 19);
        chkShowAreaOutliersOnly.TabIndex = 2;
        chkShowAreaOutliersOnly.Text = "Show area outliers / review recommended";
        chkShowAreaOutliersOnly.UseVisualStyleBackColor = true;
        // 
        // 
        // splitContainer
        // 
        splitContainer.Dock = DockStyle.Fill;
        splitContainer.Location = new Point(0, 76);
        splitContainer.Name = "splitContainer";
        // 
        // splitContainer.Panel1
        // 
        splitContainer.Panel1.Controls.Add(flowCards);
        splitContainer.Panel1MinSize = 580;
        // 
        // splitContainer.Panel2
        // 
        splitContainer.Panel2.Controls.Add(rightPanel);
        splitContainer.Panel2MinSize = 380;
        splitContainer.Size = new Size(1320, 724);
        splitContainer.SplitterDistance = 840;
        splitContainer.TabIndex = 1;
        // 
        // flowCards
        // 
        flowCards.AutoScroll = true;
        flowCards.BackColor = Color.FromArgb(15, 23, 42);
        flowCards.Dock = DockStyle.Fill;
        flowCards.Location = new Point(0, 0);
        flowCards.Name = "flowCards";
        flowCards.Padding = new Padding(14);
        flowCards.Size = new Size(840, 724);
        flowCards.TabIndex = 0;
        // 
        // rightPanel
        // 
        rightPanel.BackColor = Color.FromArgb(17, 24, 39);
        rightPanel.Controls.Add(picPreview);
        rightPanel.Controls.Add(picAreaDistribution);
        rightPanel.Controls.Add(lblSelectedTitle);
        rightPanel.Controls.Add(lblSelectedDetails);
        rightPanel.Controls.Add(lblSelectedWarnings);
        rightPanel.Controls.Add(btnOpenRoiReview);
        rightPanel.Controls.Add(btnAcceptAuto);
        rightPanel.Controls.Add(btnResetManual);
        rightPanel.Controls.Add(btnEditCvParameters);
        rightPanel.Controls.Add(btnClose);
        rightPanel.Dock = DockStyle.Fill;
        rightPanel.Location = new Point(0, 0);
        rightPanel.Name = "rightPanel";
        rightPanel.Padding = new Padding(16);
        rightPanel.Size = new Size(476, 724);
        rightPanel.TabIndex = 0;
        // 
        // picPreview
        // 
        picPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        picPreview.BackColor = Color.FromArgb(8, 13, 24);
        picPreview.BorderStyle = BorderStyle.FixedSingle;
        picPreview.Location = new Point(16, 16);
        picPreview.Name = "picPreview";
        picPreview.Size = new Size(444, 230);
        picPreview.SizeMode = PictureBoxSizeMode.Zoom;
        picPreview.TabIndex = 0;
        picPreview.TabStop = false;
        // 
        // picAreaDistribution
        // 
        picAreaDistribution.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        picAreaDistribution.BackColor = Color.FromArgb(8, 13, 24);
        picAreaDistribution.BorderStyle = BorderStyle.FixedSingle;
        picAreaDistribution.Location = new Point(16, 420);
        picAreaDistribution.Name = "picAreaDistribution";
        picAreaDistribution.Size = new Size(444, 94);
        picAreaDistribution.TabIndex = 9;
        picAreaDistribution.TabStop = false;
        // 
        // lblSelectedTitle
        // 
        lblSelectedTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSelectedTitle.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
        lblSelectedTitle.ForeColor = Color.FromArgb(229, 231, 235);
        lblSelectedTitle.Location = new Point(16, 260);
        lblSelectedTitle.Name = "lblSelectedTitle";
        lblSelectedTitle.Size = new Size(444, 26);
        lblSelectedTitle.TabIndex = 1;
        lblSelectedTitle.Text = "Selected sample: -";
        // 
        // lblSelectedDetails
        // 
        lblSelectedDetails.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSelectedDetails.ForeColor = Color.FromArgb(203, 213, 225);
        lblSelectedDetails.Location = new Point(16, 292);
        lblSelectedDetails.Name = "lblSelectedDetails";
        lblSelectedDetails.Size = new Size(444, 122);
        lblSelectedDetails.TabIndex = 2;
        lblSelectedDetails.Text = "Select a sample card to inspect ROI source, confidence, and available files.";
        // 
        // lblSelectedWarnings
        // 
        lblSelectedWarnings.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSelectedWarnings.ForeColor = Color.FromArgb(245, 158, 11);
        lblSelectedWarnings.Location = new Point(16, 522);
        lblSelectedWarnings.Name = "lblSelectedWarnings";
        lblSelectedWarnings.Size = new Size(444, 36);
        lblSelectedWarnings.TabIndex = 3;
        lblSelectedWarnings.Text = "Warnings: -";
        // 
        // btnOpenRoiReview
        // 
        btnOpenRoiReview.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        btnOpenRoiReview.Location = new Point(16, 566);
        btnOpenRoiReview.Name = "btnOpenRoiReview";
        btnOpenRoiReview.Size = new Size(444, 34);
        btnOpenRoiReview.TabIndex = 4;
        btnOpenRoiReview.Text = "Open ROI Review / Manual Override";
        btnOpenRoiReview.UseVisualStyleBackColor = true;
        // 
        // btnAcceptAuto
        // 
        btnAcceptAuto.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        btnAcceptAuto.Location = new Point(16, 608);
        btnAcceptAuto.Name = "btnAcceptAuto";
        btnAcceptAuto.Size = new Size(444, 30);
        btnAcceptAuto.TabIndex = 5;
        btnAcceptAuto.Text = "Keep Auto Detection";
        btnAcceptAuto.UseVisualStyleBackColor = true;
        // 
        // btnResetManual
        // 
        btnResetManual.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        btnResetManual.Location = new Point(16, 644);
        btnResetManual.Name = "btnResetManual";
        btnResetManual.Size = new Size(444, 30);
        btnResetManual.TabIndex = 6;
        btnResetManual.Text = "Reset Manual Override";
        btnResetManual.UseVisualStyleBackColor = true;
        // 
        // btnEditCvParameters
        // 
        btnEditCvParameters.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        btnEditCvParameters.Location = new Point(16, 680);
        btnEditCvParameters.Name = "btnEditCvParameters";
        btnEditCvParameters.Size = new Size(214, 30);
        btnEditCvParameters.TabIndex = 7;
        btnEditCvParameters.Text = "Edit / Test CV Parameters";
        btnEditCvParameters.UseVisualStyleBackColor = true;
        // 
        // btnClose
        // 
        btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnClose.Location = new Point(246, 680);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(214, 30);
        btnClose.TabIndex = 8;
        btnClose.Text = "Close";
        btnClose.UseVisualStyleBackColor = true;
        // 
        // pnlBusyOverlay
        // 
        pnlBusyOverlay.BackColor = Color.FromArgb(15, 23, 42);
        pnlBusyOverlay.Controls.Add(lblBusyTitle);
        pnlBusyOverlay.Controls.Add(lblBusyDetail);
        pnlBusyOverlay.Controls.Add(progressBusy);
        pnlBusyOverlay.Dock = DockStyle.Fill;
        pnlBusyOverlay.Location = new Point(0, 76);
        pnlBusyOverlay.Name = "pnlBusyOverlay";
        pnlBusyOverlay.Size = new Size(1320, 724);
        pnlBusyOverlay.TabIndex = 2;
        pnlBusyOverlay.Visible = false;
        // 
        // lblBusyTitle
        // 
        lblBusyTitle.Anchor = AnchorStyles.None;
        lblBusyTitle.Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold);
        lblBusyTitle.ForeColor = Color.FromArgb(229, 231, 235);
        lblBusyTitle.Location = new Point(410, 272);
        lblBusyTitle.Name = "lblBusyTitle";
        lblBusyTitle.Size = new Size(500, 34);
        lblBusyTitle.TabIndex = 0;
        lblBusyTitle.Text = "Detecting sample boundaries...";
        lblBusyTitle.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // lblBusyDetail
        // 
        lblBusyDetail.Anchor = AnchorStyles.None;
        lblBusyDetail.ForeColor = Color.FromArgb(156, 163, 175);
        lblBusyDetail.Location = new Point(410, 314);
        lblBusyDetail.Name = "lblBusyDetail";
        lblBusyDetail.Size = new Size(500, 24);
        lblBusyDetail.TabIndex = 1;
        lblBusyDetail.Text = "Please wait...";
        lblBusyDetail.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // progressBusy
        // 
        progressBusy.Anchor = AnchorStyles.None;
        progressBusy.Location = new Point(485, 352);
        progressBusy.Name = "progressBusy";
        progressBusy.Size = new Size(350, 18);
        progressBusy.Style = ProgressBarStyle.Marquee;
        progressBusy.TabIndex = 2;
        // 
        // SampleDetectionReviewForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(15, 23, 42);
        ClientSize = new Size(1320, 800);
        Controls.Add(pnlBusyOverlay);
        Controls.Add(splitContainer);
        Controls.Add(headerPanel);
        ForeColor = Color.FromArgb(229, 231, 235);
        MinimumSize = new Size(1180, 720);
        Name = "SampleDetectionReviewForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Sample Detection Review";
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        splitContainer.Panel1.ResumeLayout(false);
        splitContainer.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)splitContainer).EndInit();
        splitContainer.ResumeLayout(false);
        rightPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)picPreview).EndInit();
        ((System.ComponentModel.ISupportInitialize)picAreaDistribution).EndInit();
        pnlBusyOverlay.ResumeLayout(false);
        ResumeLayout(false);
    }
}
