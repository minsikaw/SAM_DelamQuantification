using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class SampleDetectionDiagnosticsForm
{
    private IContainer? components = null;
    private Panel headerPanel;
    private Label _title;
    private Label _status;
    private Button _btnRun;
    private Button _btnExportPackage;
    private Button _btnOpenFolder;
    private SplitContainer splitMain;
    private FlowLayoutPanel _imagePanel;
    private TabControl diagnosticsTabs;
    private TabPage tabCandidateScores;
    private TabPage tabScoreTrend;
    private TabPage tabLog;
    private DataGridView _candidateGrid;
    private Panel _scorePlotPanel;
    private TextBox _logBox;
    private Label _plotHint;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        headerPanel = new Panel();
        _title = new Label();
        _status = new Label();
        _btnRun = new Button();
        _btnExportPackage = new Button();
        _btnOpenFolder = new Button();
        splitMain = new SplitContainer();
        _imagePanel = new FlowLayoutPanel();
        diagnosticsTabs = new TabControl();
        tabCandidateScores = new TabPage();
        _candidateGrid = new DataGridView();
        tabScoreTrend = new TabPage();
        _scorePlotPanel = new Panel();
        _plotHint = new Label();
        tabLog = new TabPage();
        _logBox = new TextBox();
        headerPanel.SuspendLayout();
        ((ISupportInitialize)splitMain).BeginInit();
        splitMain.Panel1.SuspendLayout();
        splitMain.Panel2.SuspendLayout();
        splitMain.SuspendLayout();
        diagnosticsTabs.SuspendLayout();
        tabCandidateScores.SuspendLayout();
        ((ISupportInitialize)_candidateGrid).BeginInit();
        tabScoreTrend.SuspendLayout();
        tabLog.SuspendLayout();
        SuspendLayout();
        // 
        // headerPanel
        // 
        headerPanel.Controls.Add(_title);
        headerPanel.Controls.Add(_status);
        headerPanel.Controls.Add(_btnRun);
        headerPanel.Controls.Add(_btnExportPackage);
        headerPanel.Controls.Add(_btnOpenFolder);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Location = new Point(0, 0);
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new Padding(20, 10, 20, 10);
        headerPanel.Size = new Size(1320, 78);
        headerPanel.TabIndex = 0;
        // 
        // _title
        // 
        _title.AutoSize = true;
        _title.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
        _title.Location = new Point(20, 10);
        _title.Name = "_title";
        _title.Size = new Size(261, 32);
        _title.TabIndex = 0;
        _title.Text = "Detection diagnostics";
        // 
        // _status
        // 
        _status.AutoSize = true;
        _status.Location = new Point(23, 47);
        _status.Name = "_status";
        _status.Size = new Size(103, 15);
        _status.TabIndex = 1;
        _status.Text = "No sample selected";
        // 
        // _btnRun
        // 
        _btnRun.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnRun.Location = new Point(815, 22);
        _btnRun.Name = "_btnRun";
        _btnRun.Size = new Size(145, 34);
        _btnRun.TabIndex = 2;
        _btnRun.Text = "Run diagnostics";
        _btnRun.UseVisualStyleBackColor = true;
        _btnRun.Click += BtnRun_Click;
        // 
        // _btnExportPackage
        // 
        _btnExportPackage.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnExportPackage.Location = new Point(970, 22);
        _btnExportPackage.Name = "_btnExportPackage";
        _btnExportPackage.Size = new Size(155, 34);
        _btnExportPackage.TabIndex = 3;
        _btnExportPackage.Text = "Export package";
        _btnExportPackage.UseVisualStyleBackColor = true;
        _btnExportPackage.Click += BtnExportPackage_Click;
        // 
        // _btnOpenFolder
        // 
        _btnOpenFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _btnOpenFolder.Location = new Point(1135, 22);
        _btnOpenFolder.Name = "_btnOpenFolder";
        _btnOpenFolder.Size = new Size(165, 34);
        _btnOpenFolder.TabIndex = 4;
        _btnOpenFolder.Text = "Open debug folder";
        _btnOpenFolder.UseVisualStyleBackColor = true;
        _btnOpenFolder.Click += BtnOpenFolder_Click;
        // 
        // splitMain
        // 
        splitMain.Dock = DockStyle.Fill;
        splitMain.Location = new Point(0, 78);
        splitMain.Name = "splitMain";
        // 
        // splitMain.Panel1
        // 
        splitMain.Panel1.Controls.Add(_imagePanel);
        // 
        // splitMain.Panel2
        // 
        splitMain.Panel2.Controls.Add(diagnosticsTabs);
        splitMain.Size = new Size(1320, 742);
        splitMain.SplitterDistance = 610;
        splitMain.TabIndex = 1;
        // 
        // _imagePanel
        // 
        _imagePanel.AutoScroll = true;
        _imagePanel.Dock = DockStyle.Fill;
        _imagePanel.FlowDirection = FlowDirection.LeftToRight;
        _imagePanel.Location = new Point(0, 0);
        _imagePanel.Name = "_imagePanel";
        _imagePanel.Padding = new Padding(14);
        _imagePanel.Size = new Size(610, 742);
        _imagePanel.TabIndex = 0;
        _imagePanel.WrapContents = true;
        // 
        // diagnosticsTabs
        // 
        diagnosticsTabs.Controls.Add(tabCandidateScores);
        diagnosticsTabs.Controls.Add(tabScoreTrend);
        diagnosticsTabs.Controls.Add(tabLog);
        diagnosticsTabs.Dock = DockStyle.Fill;
        diagnosticsTabs.Location = new Point(0, 0);
        diagnosticsTabs.Name = "diagnosticsTabs";
        diagnosticsTabs.SelectedIndex = 0;
        diagnosticsTabs.Size = new Size(706, 742);
        diagnosticsTabs.TabIndex = 0;
        // 
        // tabCandidateScores
        // 
        tabCandidateScores.Controls.Add(_candidateGrid);
        tabCandidateScores.Location = new Point(4, 24);
        tabCandidateScores.Name = "tabCandidateScores";
        tabCandidateScores.Padding = new Padding(8);
        tabCandidateScores.Size = new Size(698, 714);
        tabCandidateScores.TabIndex = 0;
        tabCandidateScores.Text = "Candidate scores";
        tabCandidateScores.UseVisualStyleBackColor = true;
        // 
        // _candidateGrid
        // 
        _candidateGrid.AllowUserToAddRows = false;
        _candidateGrid.AllowUserToDeleteRows = false;
        _candidateGrid.AllowUserToResizeRows = false;
        _candidateGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        _candidateGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        _candidateGrid.Dock = DockStyle.Fill;
        _candidateGrid.Location = new Point(8, 8);
        _candidateGrid.MultiSelect = false;
        _candidateGrid.Name = "_candidateGrid";
        _candidateGrid.ReadOnly = true;
        _candidateGrid.RowHeadersVisible = false;
        _candidateGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _candidateGrid.Size = new Size(682, 698);
        _candidateGrid.TabIndex = 0;
        _candidateGrid.SelectionChanged += CandidateGrid_SelectionChanged;
        // 
        // tabScoreTrend
        // 
        tabScoreTrend.Controls.Add(_scorePlotPanel);
        tabScoreTrend.Controls.Add(_plotHint);
        tabScoreTrend.Location = new Point(4, 24);
        tabScoreTrend.Name = "tabScoreTrend";
        tabScoreTrend.Padding = new Padding(8);
        tabScoreTrend.Size = new Size(698, 714);
        tabScoreTrend.TabIndex = 1;
        tabScoreTrend.Text = "Confidence evolution";
        tabScoreTrend.UseVisualStyleBackColor = true;
        // 
        // _scorePlotPanel
        // 
        _scorePlotPanel.Dock = DockStyle.Fill;
        _scorePlotPanel.Location = new Point(8, 41);
        _scorePlotPanel.Name = "_scorePlotPanel";
        _scorePlotPanel.Size = new Size(682, 665);
        _scorePlotPanel.TabIndex = 1;
        _scorePlotPanel.Paint += ScorePlotPanel_Paint;
        // 
        // _plotHint
        // 
        _plotHint.Dock = DockStyle.Top;
        _plotHint.Location = new Point(8, 8);
        _plotHint.Name = "_plotHint";
        _plotHint.Size = new Size(682, 33);
        _plotHint.TabIndex = 0;
        _plotHint.Text = "X-axis: detector step. Y-axis: normalized confidence %. Raw candidate scores remain in the table for debugging.";
        _plotHint.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // tabLog
        // 
        tabLog.Controls.Add(_logBox);
        tabLog.Location = new Point(4, 24);
        tabLog.Name = "tabLog";
        tabLog.Padding = new Padding(8);
        tabLog.Size = new Size(698, 714);
        tabLog.TabIndex = 2;
        tabLog.Text = "Log";
        tabLog.UseVisualStyleBackColor = true;
        // 
        // _logBox
        // 
        _logBox.Dock = DockStyle.Fill;
        _logBox.Location = new Point(8, 8);
        _logBox.Multiline = true;
        _logBox.Name = "_logBox";
        _logBox.ReadOnly = true;
        _logBox.ScrollBars = ScrollBars.Vertical;
        _logBox.Size = new Size(682, 698);
        _logBox.TabIndex = 0;
        // 
        // SampleDetectionDiagnosticsForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1320, 820);
        Controls.Add(splitMain);
        Controls.Add(headerPanel);
        Font = new Font("Segoe UI", 9F);
        MinimumSize = new Size(1120, 720);
        Name = "SampleDetectionDiagnosticsForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Sample Detection Diagnostics";
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        splitMain.Panel1.ResumeLayout(false);
        splitMain.Panel2.ResumeLayout(false);
        ((ISupportInitialize)splitMain).EndInit();
        splitMain.ResumeLayout(false);
        diagnosticsTabs.ResumeLayout(false);
        tabCandidateScores.ResumeLayout(false);
        ((ISupportInitialize)_candidateGrid).EndInit();
        tabScoreTrend.ResumeLayout(false);
        tabLog.ResumeLayout(false);
        tabLog.PerformLayout();
        ResumeLayout(false);
    }
}
