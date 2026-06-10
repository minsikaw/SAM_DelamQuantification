using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class CvModelTestModeForm
{
    private IContainer? components = null;
    private Panel headerPanel;
    private Label lblTitle;
    private Label lblSubtitle;
    private Panel controlPanel;
    private TextBox txtImagePath;
    private Button btnBrowseImage;
    private ComboBox cboSampleType;
    private ComboBox cboPreset;
    private CheckBox chkUseReferenceAsDetectorPrior;
    private Button btnDrawReference;
    private Button btnFinishPolygon;
    private Button btnClearPolygon;
    private Button btnCvModelManager;
    private Button btnRunTest;
    private Label lblStatus;
    private SplitContainer splitMain;
    private Panel imageHostPanel;
    private PictureBox picImage;
    private TabControl tabResults;
    private TabPage tabScores;
    private TabPage tabTrend;
    private TabPage tabReference;
    private TabPage tabLog;
    private DataGridView gridScores;
    private Panel scorePlotPanel;
    private TextBox txtReferenceInfo;
    private TextBox txtLog;
    private Label lblHint;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (components != null)
                components.Dispose();
            DisposeImages();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        headerPanel = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        controlPanel = new Panel();
        txtImagePath = new TextBox();
        btnBrowseImage = new Button();
        cboSampleType = new ComboBox();
        cboPreset = new ComboBox();
        chkUseReferenceAsDetectorPrior = new CheckBox();
        btnDrawReference = new Button();
        btnFinishPolygon = new Button();
        btnClearPolygon = new Button();
        btnCvModelManager = new Button();
        btnRunTest = new Button();
        lblStatus = new Label();
        splitMain = new SplitContainer();
        imageHostPanel = new Panel();
        picImage = new PictureBox();
        lblHint = new Label();
        tabResults = new TabControl();
        tabScores = new TabPage();
        gridScores = new DataGridView();
        tabTrend = new TabPage();
        scorePlotPanel = new Panel();
        tabReference = new TabPage();
        txtReferenceInfo = new TextBox();
        tabLog = new TabPage();
        txtLog = new TextBox();
        headerPanel.SuspendLayout();
        controlPanel.SuspendLayout();
        ((ISupportInitialize)splitMain).BeginInit();
        splitMain.Panel1.SuspendLayout();
        splitMain.Panel2.SuspendLayout();
        splitMain.SuspendLayout();
        imageHostPanel.SuspendLayout();
        ((ISupportInitialize)picImage).BeginInit();
        tabResults.SuspendLayout();
        tabScores.SuspendLayout();
        ((ISupportInitialize)gridScores).BeginInit();
        tabTrend.SuspendLayout();
        tabReference.SuspendLayout();
        tabLog.SuspendLayout();
        SuspendLayout();
        // 
        // headerPanel
        // 
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Location = new Point(0, 0);
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new Padding(20, 10, 20, 10);
        headerPanel.Size = new Size(1420, 72);
        headerPanel.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
        lblTitle.Location = new Point(20, 9);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(254, 32);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "CV model test mode";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(23, 45);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(605, 15);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Run one image through the detector and benchmark every candidate polygon against a preset/manual reference polygon.";
        // 
        // controlPanel
        // 
        controlPanel.Controls.Add(txtImagePath);
        controlPanel.Controls.Add(btnBrowseImage);
        controlPanel.Controls.Add(cboSampleType);
        controlPanel.Controls.Add(cboPreset);
        controlPanel.Controls.Add(chkUseReferenceAsDetectorPrior);
        controlPanel.Controls.Add(btnDrawReference);
        controlPanel.Controls.Add(btnFinishPolygon);
        controlPanel.Controls.Add(btnClearPolygon);
        controlPanel.Controls.Add(btnCvModelManager);
        controlPanel.Controls.Add(btnRunTest);
        controlPanel.Controls.Add(lblStatus);
        controlPanel.Dock = DockStyle.Top;
        controlPanel.Location = new Point(0, 72);
        controlPanel.Name = "controlPanel";
        controlPanel.Padding = new Padding(18, 10, 18, 10);
        controlPanel.Size = new Size(1420, 122);
        controlPanel.TabIndex = 1;
        // 
        // txtImagePath
        // 
        txtImagePath.Location = new Point(18, 14);
        txtImagePath.Name = "txtImagePath";
        txtImagePath.Size = new Size(675, 23);
        txtImagePath.TabIndex = 0;
        // 
        // btnBrowseImage
        // 
        btnBrowseImage.Location = new Point(702, 12);
        btnBrowseImage.Name = "btnBrowseImage";
        btnBrowseImage.Size = new Size(110, 27);
        btnBrowseImage.TabIndex = 1;
        btnBrowseImage.Text = "Browse image";
        btnBrowseImage.UseVisualStyleBackColor = true;
        btnBrowseImage.Click += BtnBrowseImage_Click;
        // 
        // cboSampleType
        // 
        cboSampleType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSampleType.FormattingEnabled = true;
        cboSampleType.Location = new Point(826, 14);
        cboSampleType.Name = "cboSampleType";
        cboSampleType.Size = new Size(175, 23);
        cboSampleType.TabIndex = 2;
        cboSampleType.SelectedIndexChanged += CboSampleType_SelectedIndexChanged;
        // 
        // cboPreset
        // 
        cboPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPreset.FormattingEnabled = true;
        cboPreset.Location = new Point(1012, 14);
        cboPreset.Name = "cboPreset";
        cboPreset.Size = new Size(250, 23);
        cboPreset.TabIndex = 3;
        cboPreset.SelectedIndexChanged += CboPreset_SelectedIndexChanged;
        // 
        // chkUseReferenceAsDetectorPrior
        // 
        chkUseReferenceAsDetectorPrior.AutoSize = true;
        chkUseReferenceAsDetectorPrior.Checked = true;
        chkUseReferenceAsDetectorPrior.CheckState = CheckState.Checked;
        chkUseReferenceAsDetectorPrior.Location = new Point(18, 52);
        chkUseReferenceAsDetectorPrior.Name = "chkUseReferenceAsDetectorPrior";
        chkUseReferenceAsDetectorPrior.Size = new Size(219, 19);
        chkUseReferenceAsDetectorPrior.TabIndex = 4;
        chkUseReferenceAsDetectorPrior.Text = "Use reference as detector geometry prior";
        chkUseReferenceAsDetectorPrior.UseVisualStyleBackColor = true;
        // 
        // btnDrawReference
        // 
        btnDrawReference.Location = new Point(255, 47);
        btnDrawReference.Name = "btnDrawReference";
        btnDrawReference.Size = new Size(145, 29);
        btnDrawReference.TabIndex = 5;
        btnDrawReference.Text = "Draw reference polygon";
        btnDrawReference.UseVisualStyleBackColor = true;
        btnDrawReference.Click += BtnDrawReference_Click;
        // 
        // btnFinishPolygon
        // 
        btnFinishPolygon.Location = new Point(410, 47);
        btnFinishPolygon.Name = "btnFinishPolygon";
        btnFinishPolygon.Size = new Size(115, 29);
        btnFinishPolygon.TabIndex = 6;
        btnFinishPolygon.Text = "Finish polygon";
        btnFinishPolygon.UseVisualStyleBackColor = true;
        btnFinishPolygon.Click += BtnFinishPolygon_Click;
        // 
        // btnClearPolygon
        // 
        btnClearPolygon.Location = new Point(535, 47);
        btnClearPolygon.Name = "btnClearPolygon";
        btnClearPolygon.Size = new Size(110, 29);
        btnClearPolygon.TabIndex = 7;
        btnClearPolygon.Text = "Clear polygon";
        btnClearPolygon.UseVisualStyleBackColor = true;
        btnClearPolygon.Click += BtnClearPolygon_Click;
        // 
        // btnCvModelManager
        // 
        btnCvModelManager.Location = new Point(655, 47);
        btnCvModelManager.Name = "btnCvModelManager";
        btnCvModelManager.Size = new Size(155, 29);
        btnCvModelManager.TabIndex = 8;
        btnCvModelManager.Text = "CV Model Manager";
        btnCvModelManager.UseVisualStyleBackColor = true;
        btnCvModelManager.Click += BtnCvModelManager_Click;
        // 
        // btnRunTest
        // 
        btnRunTest.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRunTest.Location = new Point(1268, 12);
        btnRunTest.Name = "btnRunTest";
        btnRunTest.Size = new Size(134, 64);
        btnRunTest.TabIndex = 9;
        btnRunTest.Text = "Run CV test";
        btnRunTest.UseVisualStyleBackColor = true;
        btnRunTest.Click += BtnRunTest_Click;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = false;
        lblStatus.Location = new Point(18, 88);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(1368, 22);
        lblStatus.TabIndex = 10;
        lblStatus.Text = "Select one image. Use a preset reference, or draw a polygon if no reliable preset exists.";
        // 
        // splitMain
        // 
        splitMain.Dock = DockStyle.Fill;
        splitMain.Location = new Point(0, 194);
        splitMain.Name = "splitMain";
        // 
        // splitMain.Panel1
        // 
        splitMain.Panel1.Controls.Add(imageHostPanel);
        // 
        // splitMain.Panel2
        // 
        splitMain.Panel2.Controls.Add(tabResults);
        splitMain.Size = new Size(1420, 686);
        splitMain.SplitterDistance = 690;
        splitMain.TabIndex = 2;
        // 
        // imageHostPanel
        // 
        imageHostPanel.AutoScroll = true;
        imageHostPanel.Controls.Add(picImage);
        imageHostPanel.Controls.Add(lblHint);
        imageHostPanel.Dock = DockStyle.Fill;
        imageHostPanel.Location = new Point(0, 0);
        imageHostPanel.Name = "imageHostPanel";
        imageHostPanel.Padding = new Padding(12);
        imageHostPanel.Size = new Size(690, 686);
        imageHostPanel.TabIndex = 0;
        // 
        // picImage
        // 
        picImage.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        picImage.Location = new Point(12, 44);
        picImage.Name = "picImage";
        picImage.Size = new Size(666, 630);
        picImage.SizeMode = PictureBoxSizeMode.Zoom;
        picImage.TabIndex = 0;
        picImage.TabStop = false;
        picImage.Paint += PicImage_Paint;
        picImage.MouseClick += PicImage_MouseClick;
        picImage.MouseDoubleClick += PicImage_MouseDoubleClick;
        // 
        // lblHint
        // 
        lblHint.AutoSize = false;
        lblHint.Location = new Point(12, 12);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(666, 24);
        lblHint.TabIndex = 1;
        lblHint.Text = "Overlay: cyan = selected/final CV polygon, yellow = benchmark reference, red = manual drawing points.";
        // 
        // tabResults
        // 
        tabResults.Controls.Add(tabScores);
        tabResults.Controls.Add(tabTrend);
        tabResults.Controls.Add(tabReference);
        tabResults.Controls.Add(tabLog);
        tabResults.Dock = DockStyle.Fill;
        tabResults.Location = new Point(0, 0);
        tabResults.Name = "tabResults";
        tabResults.SelectedIndex = 0;
        tabResults.Size = new Size(726, 686);
        tabResults.TabIndex = 0;
        // 
        // tabScores
        // 
        tabScores.Controls.Add(gridScores);
        tabScores.Location = new Point(4, 24);
        tabScores.Name = "tabScores";
        tabScores.Padding = new Padding(8);
        tabScores.Size = new Size(718, 658);
        tabScores.TabIndex = 0;
        tabScores.Text = "Normalized scores";
        tabScores.UseVisualStyleBackColor = true;
        // 
        // gridScores
        // 
        gridScores.AllowUserToAddRows = false;
        gridScores.AllowUserToDeleteRows = false;
        gridScores.AllowUserToResizeRows = false;
        gridScores.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        gridScores.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        gridScores.Dock = DockStyle.Fill;
        gridScores.Location = new Point(8, 8);
        gridScores.MultiSelect = false;
        gridScores.Name = "gridScores";
        gridScores.ReadOnly = true;
        gridScores.RowHeadersVisible = false;
        gridScores.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridScores.Size = new Size(702, 642);
        gridScores.TabIndex = 0;
        gridScores.SelectionChanged += GridScores_SelectionChanged;
        // 
        // tabTrend
        // 
        tabTrend.Controls.Add(scorePlotPanel);
        tabTrend.Location = new Point(4, 24);
        tabTrend.Name = "tabTrend";
        tabTrend.Padding = new Padding(8);
        tabTrend.Size = new Size(718, 658);
        tabTrend.TabIndex = 1;
        tabTrend.Text = "Score trend";
        tabTrend.UseVisualStyleBackColor = true;
        // 
        // scorePlotPanel
        // 
        scorePlotPanel.Dock = DockStyle.Fill;
        scorePlotPanel.Location = new Point(8, 8);
        scorePlotPanel.Name = "scorePlotPanel";
        scorePlotPanel.Size = new Size(702, 642);
        scorePlotPanel.TabIndex = 0;
        scorePlotPanel.Paint += ScorePlotPanel_Paint;
        // 
        // tabReference
        // 
        tabReference.Controls.Add(txtReferenceInfo);
        tabReference.Location = new Point(4, 24);
        tabReference.Name = "tabReference";
        tabReference.Padding = new Padding(8);
        tabReference.Size = new Size(718, 658);
        tabReference.TabIndex = 2;
        tabReference.Text = "Reference features";
        tabReference.UseVisualStyleBackColor = true;
        // 
        // txtReferenceInfo
        // 
        txtReferenceInfo.Dock = DockStyle.Fill;
        txtReferenceInfo.Location = new Point(8, 8);
        txtReferenceInfo.Multiline = true;
        txtReferenceInfo.Name = "txtReferenceInfo";
        txtReferenceInfo.ReadOnly = true;
        txtReferenceInfo.ScrollBars = ScrollBars.Vertical;
        txtReferenceInfo.Size = new Size(702, 642);
        txtReferenceInfo.TabIndex = 0;
        // 
        // tabLog
        // 
        tabLog.Controls.Add(txtLog);
        tabLog.Location = new Point(4, 24);
        tabLog.Name = "tabLog";
        tabLog.Padding = new Padding(8);
        tabLog.Size = new Size(718, 658);
        tabLog.TabIndex = 3;
        tabLog.Text = "Log";
        tabLog.UseVisualStyleBackColor = true;
        // 
        // txtLog
        // 
        txtLog.Dock = DockStyle.Fill;
        txtLog.Location = new Point(8, 8);
        txtLog.Multiline = true;
        txtLog.Name = "txtLog";
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.Size = new Size(702, 642);
        txtLog.TabIndex = 0;
        // 
        // CvModelTestModeForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1420, 880);
        Controls.Add(splitMain);
        Controls.Add(controlPanel);
        Controls.Add(headerPanel);
        Font = new Font("Segoe UI", 9F);
        MinimumSize = new Size(1180, 720);
        Name = "CvModelTestModeForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "CV Model Test Mode";
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        controlPanel.ResumeLayout(false);
        controlPanel.PerformLayout();
        splitMain.Panel1.ResumeLayout(false);
        splitMain.Panel2.ResumeLayout(false);
        ((ISupportInitialize)splitMain).EndInit();
        splitMain.ResumeLayout(false);
        imageHostPanel.ResumeLayout(false);
        ((ISupportInitialize)picImage).EndInit();
        tabResults.ResumeLayout(false);
        tabScores.ResumeLayout(false);
        ((ISupportInitialize)gridScores).EndInit();
        tabTrend.ResumeLayout(false);
        tabReference.ResumeLayout(false);
        tabReference.PerformLayout();
        tabLog.ResumeLayout(false);
        tabLog.PerformLayout();
        ResumeLayout(false);
    }
}
