using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class DelamAnalysisOverlayPreviewForm
{
    private TableLayoutPanel rootLayout;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private PictureBox picturePreview;
    private TextBox txtDetails;
    private Button btnClose;

    private void InitializeComponent()
    {
        rootLayout = new TableLayoutPanel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        picturePreview = new PictureBox();
        txtDetails = new TextBox();
        btnClose = new Button();
        rootLayout.SuspendLayout();
        pnlHeader.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)picturePreview).BeginInit();
        SuspendLayout();

        BackColor = Color.FromArgb(15, 23, 42);
        ForeColor = Color.FromArgb(229, 231, 235);
        ClientSize = new Size(1180, 780);
        MinimumSize = new Size(960, 620);
        Text = "Delamination Mask Overlay Preview";

        rootLayout.ColumnCount = 2;
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72F));
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        rootLayout.RowCount = 3;
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        rootLayout.Dock = DockStyle.Fill;
        rootLayout.Padding = new Padding(14);

        pnlHeader.BackColor = Color.FromArgb(17, 24, 39);
        pnlHeader.Dock = DockStyle.Fill;
        rootLayout.SetColumnSpan(pnlHeader, 2);

        lblTitle.AutoSize = false;
        lblTitle.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.Location = new Point(14, 10);
        lblTitle.Size = new Size(1060, 26);
        lblTitle.Text = "Sample overlay preview";

        lblSubtitle.AutoSize = false;
        lblSubtitle.Font = new Font("Segoe UI", 9F);
        lblSubtitle.ForeColor = Color.FromArgb(203, 213, 225);
        lblSubtitle.Location = new Point(14, 40);
        lblSubtitle.Size = new Size(1060, 22);
        lblSubtitle.Text = "Red overlay = delamination mask/color match. Cyan/green = sample ROI. Magenta = TSV ROI.";

        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);

        picturePreview.BackColor = Color.Black;
        picturePreview.Dock = DockStyle.Fill;
        picturePreview.SizeMode = PictureBoxSizeMode.Zoom;
        picturePreview.BorderStyle = BorderStyle.FixedSingle;

        txtDetails.BackColor = Color.FromArgb(17, 24, 39);
        txtDetails.ForeColor = Color.FromArgb(229, 231, 235);
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.BorderStyle = BorderStyle.FixedSingle;

        btnClose.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        btnClose.Location = new Point(1040, 10);
        btnClose.Size = new Size(112, 32);
        btnClose.Text = "Close";
        btnClose.UseVisualStyleBackColor = true;
        btnClose.Click += (_, _) => Close();
        rootLayout.SetColumnSpan(btnClose, 2);

        rootLayout.Controls.Add(pnlHeader, 0, 0);
        rootLayout.Controls.Add(picturePreview, 0, 1);
        rootLayout.Controls.Add(txtDetails, 1, 1);
        rootLayout.Controls.Add(btnClose, 0, 2);

        Controls.Add(rootLayout);
        rootLayout.ResumeLayout(false);
        pnlHeader.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)picturePreview).EndInit();
        ResumeLayout(false);
    }
}
