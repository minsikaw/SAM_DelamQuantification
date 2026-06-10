using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class CvModelManagerForm
{
    private IContainer? components = null;
    private Panel headerPanel;
    private Label lblTitle;
    private Label lblSubtitle;
    private SplitContainer splitMain;
    private Panel leftPanel;
    private ListBox lstModels;
    private Button btnRefresh;
    private Button btnLoadJson;
    private Button btnActivate;
    private Button btnSaveJson;
    private TextBox txtTestPath;
    private Button btnBrowseTestPath;
    private Button btnRunTest;
    private PropertyGrid propertyGrid;
    private Panel graphPanel;
    private TextBox txtDetails;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        headerPanel = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        splitMain = new SplitContainer();
        leftPanel = new Panel();
        lstModels = new ListBox();
        btnRefresh = new Button();
        btnLoadJson = new Button();
        btnActivate = new Button();
        btnSaveJson = new Button();
        txtTestPath = new TextBox();
        btnBrowseTestPath = new Button();
        btnRunTest = new Button();
        propertyGrid = new PropertyGrid();
        graphPanel = new Panel();
        txtDetails = new TextBox();
        headerPanel.SuspendLayout();
        ((ISupportInitialize)splitMain).BeginInit();
        splitMain.Panel1.SuspendLayout();
        splitMain.Panel2.SuspendLayout();
        splitMain.SuspendLayout();
        leftPanel.SuspendLayout();
        SuspendLayout();
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Padding = new Padding(20, 10, 20, 10);
        headerPanel.Size = new Size(1280, 74);
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
        lblTitle.Location = new Point(20, 9);
        lblTitle.Text = "CV Model Manager";
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(23, 45);
        lblSubtitle.Text = "Load, inspect, edit, test, activate, and save CV model JSON presets with geometry stored in the model.";
        splitMain.Dock = DockStyle.Fill;
        splitMain.FixedPanel = FixedPanel.Panel1;
        splitMain.SplitterDistance = 420;
        splitMain.Panel1.Controls.Add(leftPanel);
        splitMain.Panel2.Controls.Add(graphPanel);
        splitMain.Panel2.Controls.Add(txtDetails);
        leftPanel.Dock = DockStyle.Fill;
        leftPanel.Padding = new Padding(16);
        lstModels.Location = new Point(16, 16);
        lstModels.Size = new Size(388, 160);
        lstModels.SelectedIndexChanged += LstModels_SelectedIndexChanged;
        btnRefresh.Location = new Point(16, 190);
        btnRefresh.Size = new Size(90, 28);
        btnRefresh.Text = "Refresh";
        btnRefresh.Click += BtnRefresh_Click;
        btnLoadJson.Location = new Point(114, 190);
        btnLoadJson.Size = new Size(90, 28);
        btnLoadJson.Text = "Load JSON";
        btnLoadJson.Click += BtnLoadJson_Click;
        btnActivate.Location = new Point(212, 190);
        btnActivate.Size = new Size(90, 28);
        btnActivate.Text = "Activate";
        btnActivate.Click += BtnActivate_Click;
        btnSaveJson.Location = new Point(310, 190);
        btnSaveJson.Size = new Size(94, 28);
        btnSaveJson.Text = "Save JSON";
        btnSaveJson.Click += BtnSaveJson_Click;
        txtTestPath.Location = new Point(16, 238);
        txtTestPath.Size = new Size(290, 23);
        btnBrowseTestPath.Location = new Point(314, 237);
        btnBrowseTestPath.Size = new Size(90, 25);
        btnBrowseTestPath.Text = "Test path";
        btnBrowseTestPath.Click += BtnBrowseTestPath_Click;
        btnRunTest.Location = new Point(16, 274);
        btnRunTest.Size = new Size(388, 32);
        btnRunTest.Text = "Run Test On Loaded Model";
        btnRunTest.Click += BtnRunTest_Click;
        propertyGrid.Location = new Point(16, 326);
        propertyGrid.Size = new Size(388, 460);
        propertyGrid.PropertyValueChanged += PropertyGrid_PropertyValueChanged;
        leftPanel.Controls.AddRange(new Control[] { lstModels, btnRefresh, btnLoadJson, btnActivate, btnSaveJson, txtTestPath, btnBrowseTestPath, btnRunTest, propertyGrid });
        graphPanel.Dock = DockStyle.Fill;
        graphPanel.Paint += GraphPanel_Paint;
        txtDetails.Dock = DockStyle.Bottom;
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Height = 180;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1280, 820);
        Controls.Add(splitMain);
        Controls.Add(headerPanel);
        Name = "CvModelManagerForm";
        Text = "CV Model Manager";
        Load += CvModelManagerForm_Load;
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        splitMain.Panel1.ResumeLayout(false);
        splitMain.Panel2.ResumeLayout(false);
        splitMain.Panel2.PerformLayout();
        ((ISupportInitialize)splitMain).EndInit();
        splitMain.ResumeLayout(false);
        leftPanel.ResumeLayout(false);
        leftPanel.PerformLayout();
        ResumeLayout(false);
    }
}
