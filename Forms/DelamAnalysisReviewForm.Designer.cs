using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class DelamAnalysisReviewForm
{
    private FlowLayoutPanel flowCards;
    private Label lblSummary;
    private TextBox txtDetails;
    private Label lblPreviewHint;
    private Button btnOpenOverlay;
    private Button btnClose;

    private void InitializeComponent()
    {
        flowCards = new FlowLayoutPanel();
        lblSummary = new Label();
        txtDetails = new TextBox();
        lblPreviewHint = new Label();
        btnOpenOverlay = new Button();
        btnClose = new Button();
        SuspendLayout();

        BackColor = Color.FromArgb(15, 23, 42);
        ForeColor = Color.FromArgb(229, 231, 235);
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(1000, 650);
        Text = "Delamination Analysis Review";

        lblSummary.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        lblSummary.ForeColor = Color.FromArgb(229, 231, 235);
        lblSummary.Location = new Point(16, 14);
        lblSummary.Size = new Size(820, 28);

        flowCards.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        flowCards.AutoScroll = true;
        flowCards.BackColor = Color.FromArgb(17, 24, 39);
        flowCards.Location = new Point(16, 50);
        flowCards.Size = new Size(820, 650);

        txtDetails.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
        txtDetails.BackColor = Color.FromArgb(17, 24, 39);
        txtDetails.ForeColor = Color.FromArgb(229, 231, 235);
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Location = new Point(852, 50);
        txtDetails.Size = new Size(310, 585);

        lblPreviewHint.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        lblPreviewHint.ForeColor = Color.FromArgb(148, 163, 184);
        lblPreviewHint.Location = new Point(852, 642);
        lblPreviewHint.Size = new Size(310, 34);
        lblPreviewHint.Text = "Double-click a card or click Open overlay to inspect the selected sample mask.";

        btnOpenOverlay.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOpenOverlay.Location = new Point(852, 682);
        btnOpenOverlay.Size = new Size(150, 32);
        btnOpenOverlay.Text = "Open overlay";
        btnOpenOverlay.UseVisualStyleBackColor = true;
        btnOpenOverlay.Click += btnOpenOverlay_Click;

        btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnClose.Location = new Point(1044, 714);
        btnClose.Size = new Size(118, 32);
        btnClose.Text = "Close";
        btnClose.UseVisualStyleBackColor = true;
        btnClose.Click += (_, _) => Close();

        Controls.Add(lblSummary);
        Controls.Add(flowCards);
        Controls.Add(txtDetails);
        Controls.Add(lblPreviewHint);
        Controls.Add(btnOpenOverlay);
        Controls.Add(btnClose);
        ResumeLayout(false);
    }
}
