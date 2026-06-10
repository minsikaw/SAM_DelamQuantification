namespace RFGAN.SampleMapper.Forms;

partial class SampleDetectorTestForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblSubtitle;
    private System.Windows.Forms.TabControl _tabMain;
    private System.Windows.Forms.TabPage _tabBatch;
    private System.Windows.Forms.TabPage _tabCalibration;

    private System.Windows.Forms.Panel topCard;
    private System.Windows.Forms.Label lblFolder;
    private System.Windows.Forms.TextBox _txtFolder;
    private System.Windows.Forms.Button _btnBrowse;
    private System.Windows.Forms.CheckBox _chkIncludeSubfolders;
    private System.Windows.Forms.Label lblType;
    private System.Windows.Forms.ComboBox _cboSampleType;
    private System.Windows.Forms.Button _btnRun;
    private System.Windows.Forms.Button _btnViewDiagnostics;
    private System.Windows.Forms.Button _btnExportSelected;
    private System.Windows.Forms.Button _btnExportFailed;
    private System.Windows.Forms.Button _btnOpenDebugRoot;
    private System.Windows.Forms.Button _btnCvModelTestMode;
    private System.Windows.Forms.ProgressBar _progress;
    private System.Windows.Forms.Label _lblStatus;
    private System.Windows.Forms.SplitContainer mainSplit;
    private System.Windows.Forms.Panel leftPanel;
    private System.Windows.Forms.Panel rightPanel;
    private System.Windows.Forms.DataGridView _grid;
    private System.Windows.Forms.SplitContainer rightSplit;
    private System.Windows.Forms.FlowLayoutPanel _previewPanel;
    private System.Windows.Forms.TextBox _log;

    private System.Windows.Forms.Panel _calTopPanel;
    private System.Windows.Forms.Label _lblCalImage;
    private System.Windows.Forms.TextBox _txtCalImagePath;
    private System.Windows.Forms.Button _btnCalLoadImage;
    private System.Windows.Forms.Button _btnCalApply;
    private System.Windows.Forms.CheckBox _chkCalLiveUpdate;
    private System.Windows.Forms.Label _lblCalSampleType;
    private System.Windows.Forms.ComboBox _cboCalSampleType;
    private System.Windows.Forms.Label _lblCalPreset;
    private System.Windows.Forms.ComboBox _cboCalPreset;
    private System.Windows.Forms.Button _btnCalSavePreset;
    private System.Windows.Forms.Button _btnCalLoadPreset;
    private System.Windows.Forms.Button _btnCalResetDefaults;
    private System.Windows.Forms.Button _btnCalExportAll;
    private System.Windows.Forms.Button _btnCalDrawReference;
    private System.Windows.Forms.Button _btnCalClearReference;
    private System.Windows.Forms.Label _lblCalSpecialRoiType;
    private System.Windows.Forms.ComboBox _cboCalSpecialRoiType;
    private System.Windows.Forms.Label _lblCalSpecialRoiName;
    private System.Windows.Forms.TextBox _txtCalSpecialRoiName;
    private System.Windows.Forms.Button _btnCalDrawSpecialRoi;
    private System.Windows.Forms.Button _btnCalClearSpecialRois;
    private System.Windows.Forms.Label _lblCalStatus;
    private System.Windows.Forms.SplitContainer _calMainSplit;
    private System.Windows.Forms.FlowLayoutPanel _calParamPanel;
    private System.Windows.Forms.SplitContainer _calRightSplit;
    private System.Windows.Forms.SplitContainer _calPreviewMetricsSplit;
    private System.Windows.Forms.Panel _calPreviewPanel;
    private System.Windows.Forms.PictureBox _picCalPreview;
    private System.Windows.Forms.FlowLayoutPanel _calOverlayPanel;
    private System.Windows.Forms.CheckBox _chkOverlayInitial;
    private System.Windows.Forms.CheckBox _chkOverlayProjection;
    private System.Windows.Forms.CheckBox _chkOverlayEdge;
    private System.Windows.Forms.CheckBox _chkOverlayFinal;
    private System.Windows.Forms.CheckBox _chkOverlayMask;
    private System.Windows.Forms.CheckBox _chkOverlayTsv;
    private System.Windows.Forms.CheckBox _chkOverlayReference;
    private System.Windows.Forms.TextBox _txtCalMetrics;
    private System.Windows.Forms.FlowLayoutPanel _calStageStrip;
    private System.Windows.Forms.TextBox _txtCalLog;

    private System.Windows.Forms.GroupBox _grpNorm;
    private System.Windows.Forms.ComboBox _cboNormMode;
    private System.Windows.Forms.NumericUpDown _numNormLow;
    private System.Windows.Forms.NumericUpDown _numNormHigh;
    private System.Windows.Forms.CheckBox _chkNormInvert;
    private System.Windows.Forms.GroupBox _grpClahe;
    private System.Windows.Forms.CheckBox _chkClahe;
    private System.Windows.Forms.NumericUpDown _numClaheClip;
    private System.Windows.Forms.NumericUpDown _numClaheTile;
    private System.Windows.Forms.GroupBox _grpBlur;
    private System.Windows.Forms.ComboBox _cboBlurType;
    private System.Windows.Forms.NumericUpDown _numBlurKernel;
    private System.Windows.Forms.NumericUpDown _numBlurSigma;
    private System.Windows.Forms.GroupBox _grpThreshold;
    private System.Windows.Forms.ComboBox _cboThresholdMode;
    private System.Windows.Forms.NumericUpDown _numThresholdOffset;
    private System.Windows.Forms.NumericUpDown _numManualThreshold;
    private System.Windows.Forms.NumericUpDown _numAdaptiveBlock;
    private System.Windows.Forms.NumericUpDown _numAdaptiveC;
    private System.Windows.Forms.CheckBox _chkThresholdInvert;
    private System.Windows.Forms.CheckBox _chkAutoInvert;
    private System.Windows.Forms.GroupBox _grpMorph;
    private System.Windows.Forms.NumericUpDown _numOpenKernel;
    private System.Windows.Forms.NumericUpDown _numCloseKernel;
    private System.Windows.Forms.NumericUpDown _numOpenIter;
    private System.Windows.Forms.NumericUpDown _numCloseIter;
    private System.Windows.Forms.ComboBox _cboKernelShape;
    private System.Windows.Forms.CheckBox _chkFillHoles;
    private System.Windows.Forms.GroupBox _grpContour;
    private System.Windows.Forms.NumericUpDown _numMinAreaFrac;
    private System.Windows.Forms.NumericUpDown _numMaxAreaFrac;
    private System.Windows.Forms.NumericUpDown _numMinWidth;
    private System.Windows.Forms.NumericUpDown _numMinHeight;
    private System.Windows.Forms.NumericUpDown _numMinSolidity;
    private System.Windows.Forms.NumericUpDown _numMinRectangularity;
    private System.Windows.Forms.NumericUpDown _numAspectMin;
    private System.Windows.Forms.NumericUpDown _numAspectMax;
    private System.Windows.Forms.CheckBox _chkRejectBorder;
    private System.Windows.Forms.NumericUpDown _numBorderMargin;
    private System.Windows.Forms.GroupBox _grpScoring;
    private System.Windows.Forms.NumericUpDown _numAreaWeight;
    private System.Windows.Forms.NumericUpDown _numAspectWeight;
    private System.Windows.Forms.NumericUpDown _numRectWeight;
    private System.Windows.Forms.NumericUpDown _numSolidityWeight;
    private System.Windows.Forms.NumericUpDown _numCenterWeight;
    private System.Windows.Forms.NumericUpDown _numEdgeWeight;
    private System.Windows.Forms.NumericUpDown _numPresetFitWeight;
    private System.Windows.Forms.NumericUpDown _numTsvWeight;
    private System.Windows.Forms.NumericUpDown _numOversizePenalty;
    private System.Windows.Forms.NumericUpDown _numBorderPenalty;
    private System.Windows.Forms.NumericUpDown _numTopBandPenalty;
    private System.Windows.Forms.GroupBox _grpProjection;
    private System.Windows.Forms.CheckBox _chkProjection;
    private System.Windows.Forms.NumericUpDown _numOccThreshold;
    private System.Windows.Forms.NumericUpDown _numProfileSmooth;
    private System.Windows.Forms.NumericUpDown _numMinRun;
    private System.Windows.Forms.NumericUpDown _numMaxShrink;
    private System.Windows.Forms.NumericUpDown _numProjectionPadding;
    private System.Windows.Forms.GroupBox _grpPresetSnap;
    private System.Windows.Forms.CheckBox _chkPresetSnap;
    private System.Windows.Forms.NumericUpDown _numExpectedWidth;
    private System.Windows.Forms.NumericUpDown _numExpectedHeight;
    private System.Windows.Forms.NumericUpDown _numWidthTolerance;
    private System.Windows.Forms.NumericUpDown _numHeightTolerance;
    private System.Windows.Forms.NumericUpDown _numSearchRadius;
    private System.Windows.Forms.NumericUpDown _numSnapStrength;
    private System.Windows.Forms.GroupBox _grpEdgeSnap;
    private System.Windows.Forms.CheckBox _chkEdgeSnap;
    private System.Windows.Forms.ComboBox _cboGradientMethod;
    private System.Windows.Forms.NumericUpDown _numSearchBand;
    private System.Windows.Forms.NumericUpDown _numMaxSnapDist;
    private System.Windows.Forms.NumericUpDown _numEdgeThreshold;
    private System.Windows.Forms.NumericUpDown _numEdgeSmooth;
    private System.Windows.Forms.NumericUpDown _numEdgePadding;
    private System.Windows.Forms.CheckBox _chkInwardOnly;
    private System.Windows.Forms.GroupBox _grpFinalMask;
    private System.Windows.Forms.NumericUpDown _numFinalPadding;
    private System.Windows.Forms.CheckBox _chkClipBounds;
    private System.Windows.Forms.ComboBox _cboMaskType;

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
        lblSubtitle = new System.Windows.Forms.Label();
        _tabMain = new System.Windows.Forms.TabControl();
        _tabBatch = new System.Windows.Forms.TabPage();
        _tabCalibration = new System.Windows.Forms.TabPage();
        topCard = new System.Windows.Forms.Panel();
        lblFolder = new System.Windows.Forms.Label();
        _txtFolder = new System.Windows.Forms.TextBox();
        _btnBrowse = new System.Windows.Forms.Button();
        _chkIncludeSubfolders = new System.Windows.Forms.CheckBox();
        lblType = new System.Windows.Forms.Label();
        _cboSampleType = new System.Windows.Forms.ComboBox();
        _btnRun = new System.Windows.Forms.Button();
        _btnViewDiagnostics = new System.Windows.Forms.Button();
        _btnExportSelected = new System.Windows.Forms.Button();
        _btnExportFailed = new System.Windows.Forms.Button();
        _btnOpenDebugRoot = new System.Windows.Forms.Button();
        _btnCvModelTestMode = new System.Windows.Forms.Button();
        _progress = new System.Windows.Forms.ProgressBar();
        _lblStatus = new System.Windows.Forms.Label();
        mainSplit = new System.Windows.Forms.SplitContainer();
        leftPanel = new System.Windows.Forms.Panel();
        _grid = new System.Windows.Forms.DataGridView();
        rightPanel = new System.Windows.Forms.Panel();
        rightSplit = new System.Windows.Forms.SplitContainer();
        _previewPanel = new System.Windows.Forms.FlowLayoutPanel();
        _log = new System.Windows.Forms.TextBox();

        _calTopPanel = new System.Windows.Forms.Panel();
        _lblCalImage = new System.Windows.Forms.Label();
        _txtCalImagePath = new System.Windows.Forms.TextBox();
        _btnCalLoadImage = new System.Windows.Forms.Button();
        _btnCalApply = new System.Windows.Forms.Button();
        _chkCalLiveUpdate = new System.Windows.Forms.CheckBox();
        _lblCalSampleType = new System.Windows.Forms.Label();
        _cboCalSampleType = new System.Windows.Forms.ComboBox();
        _lblCalPreset = new System.Windows.Forms.Label();
        _cboCalPreset = new System.Windows.Forms.ComboBox();
        _btnCalSavePreset = new System.Windows.Forms.Button();
        _btnCalLoadPreset = new System.Windows.Forms.Button();
        _btnCalResetDefaults = new System.Windows.Forms.Button();
        _btnCalExportAll = new System.Windows.Forms.Button();
        _btnCalDrawReference = new System.Windows.Forms.Button();
        _btnCalClearReference = new System.Windows.Forms.Button();
        _lblCalSpecialRoiType = new System.Windows.Forms.Label();
        _cboCalSpecialRoiType = new System.Windows.Forms.ComboBox();
        _lblCalSpecialRoiName = new System.Windows.Forms.Label();
        _txtCalSpecialRoiName = new System.Windows.Forms.TextBox();
        _btnCalDrawSpecialRoi = new System.Windows.Forms.Button();
        _btnCalClearSpecialRois = new System.Windows.Forms.Button();
        _lblCalStatus = new System.Windows.Forms.Label();
        _calMainSplit = new System.Windows.Forms.SplitContainer();
        _calParamPanel = new System.Windows.Forms.FlowLayoutPanel();
        _calRightSplit = new System.Windows.Forms.SplitContainer();
        _calPreviewMetricsSplit = new System.Windows.Forms.SplitContainer();
        _calPreviewPanel = new System.Windows.Forms.Panel();
        _picCalPreview = new System.Windows.Forms.PictureBox();
        _calOverlayPanel = new System.Windows.Forms.FlowLayoutPanel();
        _chkOverlayInitial = new System.Windows.Forms.CheckBox();
        _chkOverlayProjection = new System.Windows.Forms.CheckBox();
        _chkOverlayEdge = new System.Windows.Forms.CheckBox();
        _chkOverlayFinal = new System.Windows.Forms.CheckBox();
        _chkOverlayMask = new System.Windows.Forms.CheckBox();
        _chkOverlayTsv = new System.Windows.Forms.CheckBox();
        _chkOverlayReference = new System.Windows.Forms.CheckBox();
        _txtCalMetrics = new System.Windows.Forms.TextBox();
        _calStageStrip = new System.Windows.Forms.FlowLayoutPanel();
        _txtCalLog = new System.Windows.Forms.TextBox();

        _grpNorm = new System.Windows.Forms.GroupBox();
        _cboNormMode = new System.Windows.Forms.ComboBox();
        _numNormLow = new System.Windows.Forms.NumericUpDown();
        _numNormHigh = new System.Windows.Forms.NumericUpDown();
        _chkNormInvert = new System.Windows.Forms.CheckBox();
        _grpClahe = new System.Windows.Forms.GroupBox();
        _chkClahe = new System.Windows.Forms.CheckBox();
        _numClaheClip = new System.Windows.Forms.NumericUpDown();
        _numClaheTile = new System.Windows.Forms.NumericUpDown();
        _grpBlur = new System.Windows.Forms.GroupBox();
        _cboBlurType = new System.Windows.Forms.ComboBox();
        _numBlurKernel = new System.Windows.Forms.NumericUpDown();
        _numBlurSigma = new System.Windows.Forms.NumericUpDown();
        _grpThreshold = new System.Windows.Forms.GroupBox();
        _cboThresholdMode = new System.Windows.Forms.ComboBox();
        _numThresholdOffset = new System.Windows.Forms.NumericUpDown();
        _numManualThreshold = new System.Windows.Forms.NumericUpDown();
        _numAdaptiveBlock = new System.Windows.Forms.NumericUpDown();
        _numAdaptiveC = new System.Windows.Forms.NumericUpDown();
        _chkThresholdInvert = new System.Windows.Forms.CheckBox();
        _chkAutoInvert = new System.Windows.Forms.CheckBox();
        _grpMorph = new System.Windows.Forms.GroupBox();
        _numOpenKernel = new System.Windows.Forms.NumericUpDown();
        _numCloseKernel = new System.Windows.Forms.NumericUpDown();
        _numOpenIter = new System.Windows.Forms.NumericUpDown();
        _numCloseIter = new System.Windows.Forms.NumericUpDown();
        _cboKernelShape = new System.Windows.Forms.ComboBox();
        _chkFillHoles = new System.Windows.Forms.CheckBox();
        _grpContour = new System.Windows.Forms.GroupBox();
        _numMinAreaFrac = new System.Windows.Forms.NumericUpDown();
        _numMaxAreaFrac = new System.Windows.Forms.NumericUpDown();
        _numMinWidth = new System.Windows.Forms.NumericUpDown();
        _numMinHeight = new System.Windows.Forms.NumericUpDown();
        _numMinSolidity = new System.Windows.Forms.NumericUpDown();
        _numMinRectangularity = new System.Windows.Forms.NumericUpDown();
        _numAspectMin = new System.Windows.Forms.NumericUpDown();
        _numAspectMax = new System.Windows.Forms.NumericUpDown();
        _chkRejectBorder = new System.Windows.Forms.CheckBox();
        _numBorderMargin = new System.Windows.Forms.NumericUpDown();
        _grpScoring = new System.Windows.Forms.GroupBox();
        _numAreaWeight = new System.Windows.Forms.NumericUpDown();
        _numAspectWeight = new System.Windows.Forms.NumericUpDown();
        _numRectWeight = new System.Windows.Forms.NumericUpDown();
        _numSolidityWeight = new System.Windows.Forms.NumericUpDown();
        _numCenterWeight = new System.Windows.Forms.NumericUpDown();
        _numEdgeWeight = new System.Windows.Forms.NumericUpDown();
        _numPresetFitWeight = new System.Windows.Forms.NumericUpDown();
        _numTsvWeight = new System.Windows.Forms.NumericUpDown();
        _numOversizePenalty = new System.Windows.Forms.NumericUpDown();
        _numBorderPenalty = new System.Windows.Forms.NumericUpDown();
        _numTopBandPenalty = new System.Windows.Forms.NumericUpDown();
        _grpProjection = new System.Windows.Forms.GroupBox();
        _chkProjection = new System.Windows.Forms.CheckBox();
        _numOccThreshold = new System.Windows.Forms.NumericUpDown();
        _numProfileSmooth = new System.Windows.Forms.NumericUpDown();
        _numMinRun = new System.Windows.Forms.NumericUpDown();
        _numMaxShrink = new System.Windows.Forms.NumericUpDown();
        _numProjectionPadding = new System.Windows.Forms.NumericUpDown();
        _grpPresetSnap = new System.Windows.Forms.GroupBox();
        _chkPresetSnap = new System.Windows.Forms.CheckBox();
        _numExpectedWidth = new System.Windows.Forms.NumericUpDown();
        _numExpectedHeight = new System.Windows.Forms.NumericUpDown();
        _numWidthTolerance = new System.Windows.Forms.NumericUpDown();
        _numHeightTolerance = new System.Windows.Forms.NumericUpDown();
        _numSearchRadius = new System.Windows.Forms.NumericUpDown();
        _numSnapStrength = new System.Windows.Forms.NumericUpDown();
        _grpEdgeSnap = new System.Windows.Forms.GroupBox();
        _chkEdgeSnap = new System.Windows.Forms.CheckBox();
        _cboGradientMethod = new System.Windows.Forms.ComboBox();
        _numSearchBand = new System.Windows.Forms.NumericUpDown();
        _numMaxSnapDist = new System.Windows.Forms.NumericUpDown();
        _numEdgeThreshold = new System.Windows.Forms.NumericUpDown();
        _numEdgeSmooth = new System.Windows.Forms.NumericUpDown();
        _numEdgePadding = new System.Windows.Forms.NumericUpDown();
        _chkInwardOnly = new System.Windows.Forms.CheckBox();
        _grpFinalMask = new System.Windows.Forms.GroupBox();
        _numFinalPadding = new System.Windows.Forms.NumericUpDown();
        _chkClipBounds = new System.Windows.Forms.CheckBox();
        _cboMaskType = new System.Windows.Forms.ComboBox();

        headerPanel.SuspendLayout();
        _tabMain.SuspendLayout();
        _tabBatch.SuspendLayout();
        _tabCalibration.SuspendLayout();
        topCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)mainSplit).BeginInit();
        mainSplit.Panel1.SuspendLayout();
        mainSplit.Panel2.SuspendLayout();
        mainSplit.SuspendLayout();
        leftPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_grid).BeginInit();
        rightPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)rightSplit).BeginInit();
        rightSplit.Panel1.SuspendLayout();
        rightSplit.Panel2.SuspendLayout();
        rightSplit.SuspendLayout();
        _calTopPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_calMainSplit).BeginInit();
        _calMainSplit.Panel1.SuspendLayout();
        _calMainSplit.Panel2.SuspendLayout();
        _calMainSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_calRightSplit).BeginInit();
        _calRightSplit.Panel1.SuspendLayout();
        _calRightSplit.Panel2.SuspendLayout();
        _calRightSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_calPreviewMetricsSplit).BeginInit();
        _calPreviewMetricsSplit.Panel1.SuspendLayout();
        _calPreviewMetricsSplit.Panel2.SuspendLayout();
        _calPreviewMetricsSplit.SuspendLayout();
        _calPreviewPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_picCalPreview).BeginInit();
        _calOverlayPanel.SuspendLayout();
        SuspendLayout();

        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.FromArgb(11, 18, 32);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 76;
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new System.Windows.Forms.Padding(20, 10, 20, 10);
        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 18F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        lblTitle.Location = new System.Drawing.Point(20, 10);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "CV Studio";
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        lblSubtitle.Location = new System.Drawing.Point(22, 46);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Text = "CV Studio workspace for one-image tests, model design, model management, batch benchmarking, and diagnostics.";

        // _tabMain
        _tabMain.Controls.Add(_tabCalibration);
        _tabMain.Controls.Add(_tabBatch);
        _tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
        _tabMain.Name = "_tabMain";
        _tabMain.SelectedIndex = 0;
        _tabMain.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _tabMain.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _tabCalibration.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _tabCalibration.Controls.Add(_calMainSplit);
        _tabCalibration.Controls.Add(_calTopPanel);
        _tabCalibration.Name = "_tabCalibration";
        _tabCalibration.Text = "CV Model Designer";
        _tabBatch.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _tabBatch.Controls.Add(mainSplit);
        _tabBatch.Controls.Add(topCard);
        _tabBatch.Name = "_tabBatch";
        _tabBatch.Text = "Batch diagnostics";

        // batch topCard
        topCard.BackColor = System.Drawing.Color.FromArgb(31, 41, 55);
        topCard.Controls.Add(lblFolder);
        topCard.Controls.Add(_txtFolder);
        topCard.Controls.Add(_btnBrowse);
        topCard.Controls.Add(_chkIncludeSubfolders);
        topCard.Controls.Add(lblType);
        topCard.Controls.Add(_cboSampleType);
        topCard.Controls.Add(_btnRun);
        topCard.Controls.Add(_btnViewDiagnostics);
        topCard.Controls.Add(_btnExportSelected);
        topCard.Controls.Add(_btnExportFailed);
        topCard.Controls.Add(_btnOpenDebugRoot);
        topCard.Controls.Add(_btnCvModelTestMode);
        topCard.Controls.Add(_progress);
        topCard.Controls.Add(_lblStatus);
        topCard.Dock = System.Windows.Forms.DockStyle.Top;
        topCard.Height = 112;
        topCard.Name = "topCard";
        topCard.Padding = new System.Windows.Forms.Padding(16);
        topCard.Paint += PaintCardBorder;
        ConfigureDesignerLabel(lblFolder, "Image folder", 16, 18, 90, 22);
        _txtFolder.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _txtFolder.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtFolder.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtFolder.Location = new System.Drawing.Point(110, 14);
        _txtFolder.Name = "_txtFolder";
        _txtFolder.Size = new System.Drawing.Size(690, 23);
        ConfigureDesignerButton(_btnBrowse, "Browse", 810, 13, 90, 28, false);
        _btnBrowse.Click += _btnBrowse_Click;
        _chkIncludeSubfolders.AutoSize = true;
        _chkIncludeSubfolders.BackColor = System.Drawing.Color.Transparent;
        _chkIncludeSubfolders.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _chkIncludeSubfolders.Location = new System.Drawing.Point(920, 17);
        _chkIncludeSubfolders.Name = "_chkIncludeSubfolders";
        _chkIncludeSubfolders.Text = "Include subfolders";
        _chkIncludeSubfolders.CheckedChanged += _chkIncludeSubfolders_CheckedChanged;
        ConfigureDesignerLabel(lblType, "Sample type", 16, 58, 90, 22);
        _cboSampleType.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _cboSampleType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        _cboSampleType.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        _cboSampleType.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _cboSampleType.Location = new System.Drawing.Point(110, 54);
        _cboSampleType.Name = "_cboSampleType";
        _cboSampleType.Size = new System.Drawing.Size(180, 23);
        ConfigureDesignerButton(_btnRun, "Run detector", 310, 52, 130, 32, true);
        _btnRun.Click += _btnRun_Click;
        ConfigureDesignerButton(_btnViewDiagnostics, "View diagnostics", 452, 52, 130, 32, false);
        _btnViewDiagnostics.Click += _btnViewDiagnostics_Click;
        ConfigureDesignerButton(_btnExportSelected, "Export checked/selected", 594, 52, 165, 32, false);
        _btnExportSelected.Click += _btnExportSelected_Click;
        ConfigureDesignerButton(_btnExportFailed, "Export failed/low", 770, 52, 130, 32, false);
        _btnExportFailed.Click += _btnExportFailed_Click;
        ConfigureDesignerButton(_btnOpenDebugRoot, "Open debug root", 912, 52, 130, 32, false);
        _btnOpenDebugRoot.Click += _btnOpenDebugRoot_Click;
        ConfigureDesignerButton(_btnCvModelTestMode, "CV model test", 1054, 52, 128, 32, true);
        _btnCvModelTestMode.Click += _btnCvModelTestMode_Click;
        _progress.Location = new System.Drawing.Point(1195, 57);
        _progress.Maximum = 100;
        _progress.Name = "_progress";
        _progress.Size = new System.Drawing.Size(105, 20);
        _lblStatus.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _lblStatus.Location = new System.Drawing.Point(16, 88);
        _lblStatus.Name = "_lblStatus";
        _lblStatus.Size = new System.Drawing.Size(1250, 20);
        _lblStatus.Text = "Choose a folder containing SAM/ZGT-exported PNG/TIFF/JPG/BMP images.";

        // batch mainSplit
        mainSplit.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        mainSplit.Name = "mainSplit";
        mainSplit.Orientation = System.Windows.Forms.Orientation.Vertical;
        mainSplit.Panel1.Controls.Add(leftPanel);
        mainSplit.Panel2.Controls.Add(rightPanel);
        mainSplit.SplitterDistance = 780;
        leftPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        leftPanel.Controls.Add(_grid);
        leftPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        leftPanel.Padding = new System.Windows.Forms.Padding(14);
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.BackgroundColor = System.Drawing.Color.FromArgb(31, 41, 55);
        _grid.BorderStyle = System.Windows.Forms.BorderStyle.None;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(11, 18, 32);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _grid.DefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(24, 32, 46);
        _grid.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _grid.DefaultCellStyle.SelectionBackColor = System.Drawing.Color.FromArgb(8, 145, 178);
        _grid.DefaultCellStyle.SelectionForeColor = System.Drawing.Color.White;
        _grid.Dock = System.Windows.Forms.DockStyle.Fill;
        _grid.EnableHeadersVisualStyles = false;
        _grid.GridColor = System.Drawing.Color.FromArgb(55, 65, 81);
        _grid.MultiSelect = true;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
        _grid.CellFormatting += Grid_CellFormatting;
        _grid.SelectionChanged += _grid_SelectionChanged;
        rightPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        rightPanel.Controls.Add(rightSplit);
        rightPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        rightPanel.Padding = new System.Windows.Forms.Padding(14);
        rightSplit.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        rightSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        rightSplit.Name = "rightSplit";
        rightSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
        rightSplit.Panel1.Controls.Add(_previewPanel);
        rightSplit.Panel2.Controls.Add(_log);
        rightSplit.SplitterDistance = 505;
        _previewPanel.AutoScroll = true;
        _previewPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _previewPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        _previewPanel.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
        _previewPanel.Padding = new System.Windows.Forms.Padding(2);
        _previewPanel.WrapContents = true;
        _log.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _log.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _log.Dock = System.Windows.Forms.DockStyle.Fill;
        _log.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        // calibration top panel
        _calTopPanel.BackColor = System.Drawing.Color.FromArgb(31, 41, 55);
        _calTopPanel.Dock = System.Windows.Forms.DockStyle.Top;
        _calTopPanel.Height = 142;
        _calTopPanel.Padding = new System.Windows.Forms.Padding(14);
        _calTopPanel.Paint += PaintCardBorder;
        ConfigureDesignerLabel(_lblCalImage, "SAM image", 16, 16, 82, 22);
        _txtCalImagePath.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _txtCalImagePath.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtCalImagePath.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtCalImagePath.Location = new System.Drawing.Point(105, 14);
        _txtCalImagePath.Name = "_txtCalImagePath";
        _txtCalImagePath.Size = new System.Drawing.Size(575, 23);
        ConfigureDesignerButton(_btnCalLoadImage, "Load image", 690, 12, 100, 28, false);
        _btnCalLoadImage.Click += _btnCalLoadImage_Click;
        ConfigureDesignerButton(_btnCalApply, "Run / Apply", 800, 12, 110, 28, true);
        _btnCalApply.Click += _btnCalApply_Click;
        _chkCalLiveUpdate.AutoSize = true;
        _chkCalLiveUpdate.Checked = true;
        _chkCalLiveUpdate.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _chkCalLiveUpdate.Location = new System.Drawing.Point(920, 17);
        _chkCalLiveUpdate.Name = "_chkCalLiveUpdate";
        _chkCalLiveUpdate.Text = "Live update";
        ConfigureDesignerLabel(_lblCalSampleType, "Sample", 16, 52, 65, 22);
        _cboCalSampleType.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _cboCalSampleType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        _cboCalSampleType.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        _cboCalSampleType.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _cboCalSampleType.Location = new System.Drawing.Point(105, 50);
        _cboCalSampleType.Size = new System.Drawing.Size(170, 23);
        ConfigureDesignerLabel(_lblCalPreset, "Preset", 290, 52, 55, 22);
        _cboCalPreset.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _cboCalPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        _cboCalPreset.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        _cboCalPreset.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _cboCalPreset.Location = new System.Drawing.Point(350, 50);
        _cboCalPreset.Size = new System.Drawing.Size(205, 23);
        _cboCalPreset.SelectedIndexChanged += _cboCalPreset_SelectedIndexChanged;
        ConfigureDesignerButton(_btnCalSavePreset, "Save preset", 565, 48, 96, 28, false);
        _btnCalSavePreset.Click += _btnCalSavePreset_Click;
        ConfigureDesignerButton(_btnCalLoadPreset, "Load preset", 668, 48, 96, 28, false);
        _btnCalLoadPreset.Click += _btnCalLoadPreset_Click;
        ConfigureDesignerButton(_btnCalResetDefaults, "Reset defaults", 771, 48, 112, 28, false);
        _btnCalResetDefaults.Click += _btnCalResetDefaults_Click;
        ConfigureDesignerButton(_btnCalExportAll, "Export all steps", 890, 48, 125, 28, false);
        _btnCalExportAll.Click += _btnCalExportAll_Click;
        ConfigureDesignerButton(_btnCalDrawReference, "Draw reference ROI", 1022, 48, 135, 28, false);
        _btnCalDrawReference.Click += _btnCalDrawReference_Click;
        ConfigureDesignerButton(_btnCalClearReference, "Clear ref", 1164, 48, 85, 28, false);
        _btnCalClearReference.Click += _btnCalClearReference_Click;
        ConfigureDesignerLabel(_lblCalSpecialRoiType, "Special ROI", 16, 84, 82, 22);
        _cboCalSpecialRoiType.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _cboCalSpecialRoiType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        _cboCalSpecialRoiType.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        _cboCalSpecialRoiType.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _cboCalSpecialRoiType.Items.AddRange(new object[] { "TSV", "ActiveDie", "Exclusion", "Custom" });
        _cboCalSpecialRoiType.Location = new System.Drawing.Point(105, 82);
        _cboCalSpecialRoiType.Size = new System.Drawing.Size(120, 23);
        _cboCalSpecialRoiType.SelectedIndex = 0;
        ConfigureDesignerLabel(_lblCalSpecialRoiName, "Name", 240, 84, 45, 22);
        _txtCalSpecialRoiName.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _txtCalSpecialRoiName.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtCalSpecialRoiName.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtCalSpecialRoiName.Location = new System.Drawing.Point(290, 82);
        _txtCalSpecialRoiName.Size = new System.Drawing.Size(220, 23);
        _txtCalSpecialRoiName.Text = "TSV Left Region";
        ConfigureDesignerButton(_btnCalDrawSpecialRoi, "Draw special ROI", 525, 80, 128, 28, false);
        _btnCalDrawSpecialRoi.Click += _btnCalDrawSpecialRoi_Click;
        ConfigureDesignerButton(_btnCalClearSpecialRois, "Clear special ROIs", 660, 80, 135, 28, false);
        _btnCalClearSpecialRois.Click += _btnCalClearSpecialRois_Click;
        _lblCalStatus.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _lblCalStatus.Location = new System.Drawing.Point(16, 114);
        _lblCalStatus.Size = new System.Drawing.Size(1260, 20);
        _lblCalStatus.Text = "Load one SAM image, tune parameters, and inspect intermediate stages. Confidence is structural, not statistical probability.";
        _calTopPanel.Controls.AddRange(new System.Windows.Forms.Control[] { _lblCalImage, _txtCalImagePath, _btnCalLoadImage, _btnCalApply, _chkCalLiveUpdate, _lblCalSampleType, _cboCalSampleType, _lblCalPreset, _cboCalPreset, _btnCalSavePreset, _btnCalLoadPreset, _btnCalResetDefaults, _btnCalExportAll, _btnCalDrawReference, _btnCalClearReference, _lblCalSpecialRoiType, _cboCalSpecialRoiType, _lblCalSpecialRoiName, _txtCalSpecialRoiName, _btnCalDrawSpecialRoi, _btnCalClearSpecialRois, _lblCalStatus });

        // calibration split layout
        _calMainSplit.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _calMainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        _calMainSplit.Orientation = System.Windows.Forms.Orientation.Vertical;
        _calMainSplit.SplitterDistance = 355;
        _calMainSplit.Panel1.Controls.Add(_calParamPanel);
        _calMainSplit.Panel2.Controls.Add(_calRightSplit);
        _calParamPanel.AutoScroll = true;
        _calParamPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _calParamPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        _calParamPanel.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
        _calParamPanel.Padding = new System.Windows.Forms.Padding(8);
        _calParamPanel.WrapContents = false;
        _calRightSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        _calRightSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
        _calRightSplit.SplitterDistance = 505;
        _calRightSplit.Panel1.Controls.Add(_calPreviewMetricsSplit);
        _calRightSplit.Panel2.Controls.Add(_calStageStrip);
        _calRightSplit.Panel2.Controls.Add(_txtCalLog);
        _calPreviewMetricsSplit.Dock = System.Windows.Forms.DockStyle.Fill;
        _calPreviewMetricsSplit.Orientation = System.Windows.Forms.Orientation.Vertical;
        _calPreviewMetricsSplit.SplitterDistance = 650;
        _calPreviewMetricsSplit.Panel1.Controls.Add(_calPreviewPanel);
        _calPreviewMetricsSplit.Panel2.Controls.Add(_txtCalMetrics);
        _calPreviewPanel.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _calPreviewPanel.Controls.Add(_picCalPreview);
        _calPreviewPanel.Controls.Add(_calOverlayPanel);
        _calPreviewPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        _picCalPreview.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _picCalPreview.Dock = System.Windows.Forms.DockStyle.Fill;
        _picCalPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
        _picCalPreview.Paint += _picCalPreview_Paint;
        _picCalPreview.MouseDown += _picCalPreview_MouseDown;
        _picCalPreview.MouseMove += _picCalPreview_MouseMove;
        _picCalPreview.MouseUp += _picCalPreview_MouseUp;
        _calOverlayPanel.BackColor = System.Drawing.Color.FromArgb(24, 32, 46);
        _calOverlayPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        _calOverlayPanel.Height = 34;
        _calOverlayPanel.Padding = new System.Windows.Forms.Padding(6, 5, 6, 5);
        _calOverlayPanel.WrapContents = false;
        ConfigureOverlayCheck(_chkOverlayInitial, "initial", true);
        ConfigureOverlayCheck(_chkOverlayProjection, "projection", true);
        ConfigureOverlayCheck(_chkOverlayEdge, "edge", true);
        ConfigureOverlayCheck(_chkOverlayFinal, "final", true);
        ConfigureOverlayCheck(_chkOverlayMask, "mask", true);
        ConfigureOverlayCheck(_chkOverlayTsv, "TSV", true);
        ConfigureOverlayCheck(_chkOverlayReference, "reference", true);
        _calOverlayPanel.Controls.AddRange(new System.Windows.Forms.Control[] { _chkOverlayInitial, _chkOverlayProjection, _chkOverlayEdge, _chkOverlayFinal, _chkOverlayMask, _chkOverlayTsv, _chkOverlayReference });
        _txtCalMetrics.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _txtCalMetrics.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtCalMetrics.Dock = System.Windows.Forms.DockStyle.Fill;
        _txtCalMetrics.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtCalMetrics.Multiline = true;
        _txtCalMetrics.ReadOnly = true;
        _txtCalMetrics.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        _calStageStrip.AutoScroll = true;
        _calStageStrip.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _calStageStrip.Dock = System.Windows.Forms.DockStyle.Fill;
        _calStageStrip.Padding = new System.Windows.Forms.Padding(8);
        _calStageStrip.WrapContents = false;
        _calStageStrip.FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight;
        _txtCalLog.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _txtCalLog.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtCalLog.Dock = System.Windows.Forms.DockStyle.Bottom;
        _txtCalLog.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtCalLog.Height = 78;
        _txtCalLog.Multiline = true;
        _txtCalLog.ReadOnly = true;
        _txtCalLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        ConfigureParameterGroups();

        // Form
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        ClientSize = new System.Drawing.Size(1440, 850);
        Controls.Add(_tabMain);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        MinimumSize = new System.Drawing.Size(1220, 760);
        Name = "SampleDetectorTestForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "CV Studio";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        _tabMain.ResumeLayout(false);
        _tabBatch.ResumeLayout(false);
        _tabCalibration.ResumeLayout(false);
        topCard.ResumeLayout(false);
        topCard.PerformLayout();
        mainSplit.Panel1.ResumeLayout(false);
        mainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)mainSplit).EndInit();
        mainSplit.ResumeLayout(false);
        leftPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_grid).EndInit();
        rightPanel.ResumeLayout(false);
        rightSplit.Panel1.ResumeLayout(false);
        rightSplit.Panel2.ResumeLayout(false);
        rightSplit.Panel2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)rightSplit).EndInit();
        rightSplit.ResumeLayout(false);
        _calTopPanel.ResumeLayout(false);
        _calTopPanel.PerformLayout();
        _calMainSplit.Panel1.ResumeLayout(false);
        _calMainSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_calMainSplit).EndInit();
        _calMainSplit.ResumeLayout(false);
        _calRightSplit.Panel1.ResumeLayout(false);
        _calRightSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_calRightSplit).EndInit();
        _calRightSplit.ResumeLayout(false);
        _calPreviewMetricsSplit.Panel1.ResumeLayout(false);
        _calPreviewMetricsSplit.Panel2.ResumeLayout(false);
        _calPreviewMetricsSplit.Panel2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_calPreviewMetricsSplit).EndInit();
        _calPreviewMetricsSplit.ResumeLayout(false);
        _calPreviewPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_picCalPreview).EndInit();
        _calOverlayPanel.ResumeLayout(false);
        _calOverlayPanel.PerformLayout();
        ResumeLayout(false);
    }

    private void ConfigureParameterGroups()
    {
        ConfigureParamGroup(_grpNorm, "1. Normalization", 320, 150);
        ConfigureCombo(_cboNormMode); AddParamRow(_grpNorm, "Mode", _cboNormMode, 24);
        ConfigureNumeric(_numNormLow, 0, 100, 1, 0.5M); AddParamRow(_grpNorm, "Lower percentile", _numNormLow, 54);
        ConfigureNumeric(_numNormHigh, 0, 100, 1, 0.5M); AddParamRow(_grpNorm, "Upper percentile", _numNormHigh, 84);
        ConfigureCheck(_chkNormInvert, "Invert image", 150, 114); _grpNorm.Controls.Add(_chkNormInvert);

        ConfigureParamGroup(_grpClahe, "2. CLAHE", 320, 125);
        ConfigureCheck(_chkClahe, "Enable CLAHE", 12, 24); _grpClahe.Controls.Add(_chkClahe);
        ConfigureNumeric(_numClaheClip, 0, 20, 2, 0.25M); AddParamRow(_grpClahe, "Clip limit", _numClaheClip, 54);
        ConfigureNumeric(_numClaheTile, 2, 64, 0, 1M); AddParamRow(_grpClahe, "Tile grid", _numClaheTile, 84);

        ConfigureParamGroup(_grpBlur, "3. Blur / denoising", 320, 125);
        ConfigureCombo(_cboBlurType); AddParamRow(_grpBlur, "Blur type", _cboBlurType, 24);
        ConfigureNumeric(_numBlurKernel, 1, 99, 0, 2M); AddParamRow(_grpBlur, "Kernel size", _numBlurKernel, 54);
        ConfigureNumeric(_numBlurSigma, 0, 20, 2, 0.1M); AddParamRow(_grpBlur, "Sigma", _numBlurSigma, 84);

        ConfigureParamGroup(_grpThreshold, "4. Thresholding", 320, 215);
        ConfigureCombo(_cboThresholdMode); AddParamRow(_grpThreshold, "Mode", _cboThresholdMode, 24);
        ConfigureNumeric(_numThresholdOffset, -100, 100, 1, 1M); AddParamRow(_grpThreshold, "Offset", _numThresholdOffset, 54);
        ConfigureNumeric(_numManualThreshold, 0, 255, 0, 1M); AddParamRow(_grpThreshold, "Manual value", _numManualThreshold, 84);
        ConfigureNumeric(_numAdaptiveBlock, 3, 301, 0, 2M); AddParamRow(_grpThreshold, "Adaptive block", _numAdaptiveBlock, 114);
        ConfigureNumeric(_numAdaptiveC, -50, 50, 1, 0.5M); AddParamRow(_grpThreshold, "Adaptive C", _numAdaptiveC, 144);
        ConfigureCheck(_chkThresholdInvert, "Invert threshold", 150, 174); _grpThreshold.Controls.Add(_chkThresholdInvert);
        ConfigureCheck(_chkAutoInvert, "Auto invert", 12, 174); _grpThreshold.Controls.Add(_chkAutoInvert);

        ConfigureParamGroup(_grpMorph, "5. Morphology", 320, 215);
        ConfigureNumeric(_numOpenKernel, 1, 101, 0, 2M); AddParamRow(_grpMorph, "Open kernel", _numOpenKernel, 24);
        ConfigureNumeric(_numCloseKernel, 1, 101, 0, 2M); AddParamRow(_grpMorph, "Close kernel", _numCloseKernel, 54);
        ConfigureNumeric(_numOpenIter, 0, 10, 0, 1M); AddParamRow(_grpMorph, "Open iterations", _numOpenIter, 84);
        ConfigureNumeric(_numCloseIter, 0, 10, 0, 1M); AddParamRow(_grpMorph, "Close iterations", _numCloseIter, 114);
        ConfigureCombo(_cboKernelShape); AddParamRow(_grpMorph, "Kernel shape", _cboKernelShape, 144);
        ConfigureCheck(_chkFillHoles, "Fill holes", 150, 174); _grpMorph.Controls.Add(_chkFillHoles);

        ConfigureParamGroup(_grpContour, "6. Contour filtering", 320, 330);
        ConfigureNumeric(_numMinAreaFrac, 0, 1, 4, 0.001M); AddParamRow(_grpContour, "Min area frac", _numMinAreaFrac, 24);
        ConfigureNumeric(_numMaxAreaFrac, 0, 1, 4, 0.001M); AddParamRow(_grpContour, "Max area frac", _numMaxAreaFrac, 54);
        ConfigureNumeric(_numMinWidth, 1, 10000, 0, 1M); AddParamRow(_grpContour, "Min width", _numMinWidth, 84);
        ConfigureNumeric(_numMinHeight, 1, 10000, 0, 1M); AddParamRow(_grpContour, "Min height", _numMinHeight, 114);
        ConfigureNumeric(_numMinSolidity, 0, 1, 3, 0.01M); AddParamRow(_grpContour, "Min solidity", _numMinSolidity, 144);
        ConfigureNumeric(_numMinRectangularity, 0, 1, 3, 0.01M); AddParamRow(_grpContour, "Min rectangularity", _numMinRectangularity, 174);
        ConfigureNumeric(_numAspectMin, 0, 20, 2, 0.05M); AddParamRow(_grpContour, "Aspect min", _numAspectMin, 204);
        ConfigureNumeric(_numAspectMax, 0, 20, 2, 0.05M); AddParamRow(_grpContour, "Aspect max", _numAspectMax, 234);
        ConfigureCheck(_chkRejectBorder, "Reject border touching", 12, 264); _grpContour.Controls.Add(_chkRejectBorder);
        ConfigureNumeric(_numBorderMargin, 0, 500, 0, 1M); AddParamRow(_grpContour, "Border margin", _numBorderMargin, 294);

        ConfigureParamGroup(_grpScoring, "7. Candidate scoring", 320, 390);
        ConfigureNumeric(_numAreaWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Area weight", _numAreaWeight, 24);
        ConfigureNumeric(_numAspectWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Aspect weight", _numAspectWeight, 54);
        ConfigureNumeric(_numRectWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Rectangularity weight", _numRectWeight, 84);
        ConfigureNumeric(_numSolidityWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Solidity weight", _numSolidityWeight, 114);
        ConfigureNumeric(_numCenterWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Center weight", _numCenterWeight, 144);
        ConfigureNumeric(_numEdgeWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Edge strength weight", _numEdgeWeight, 174);
        ConfigureNumeric(_numPresetFitWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Preset fit weight", _numPresetFitWeight, 204);
        ConfigureNumeric(_numTsvWeight, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "TSV structure weight", _numTsvWeight, 234);
        ConfigureNumeric(_numOversizePenalty, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Oversize penalty", _numOversizePenalty, 264);
        ConfigureNumeric(_numBorderPenalty, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Border penalty", _numBorderPenalty, 294);
        ConfigureNumeric(_numTopBandPenalty, 0, 10, 2, 0.05M); AddParamRow(_grpScoring, "Top-band penalty", _numTopBandPenalty, 324);

        ConfigureParamGroup(_grpProjection, "8. Projection refinement", 320, 215);
        ConfigureCheck(_chkProjection, "Enable projection", 12, 24); _grpProjection.Controls.Add(_chkProjection);
        ConfigureNumeric(_numOccThreshold, 0, 1, 3, 0.01M); AddParamRow(_grpProjection, "Occupancy threshold", _numOccThreshold, 54);
        ConfigureNumeric(_numProfileSmooth, 1, 99, 0, 1M); AddParamRow(_grpProjection, "Profile smoothing", _numProfileSmooth, 84);
        ConfigureNumeric(_numMinRun, 1, 1000, 0, 1M); AddParamRow(_grpProjection, "Minimum run", _numMinRun, 114);
        ConfigureNumeric(_numMaxShrink, 0, 1, 3, 0.01M); AddParamRow(_grpProjection, "Max shrink / side", _numMaxShrink, 144);
        ConfigureNumeric(_numProjectionPadding, -200, 200, 0, 1M); AddParamRow(_grpProjection, "Padding after", _numProjectionPadding, 174);

        ConfigureParamGroup(_grpPresetSnap, "9. Preset-window snap", 320, 245);
        ConfigureCheck(_chkPresetSnap, "Enable preset snap", 12, 24); _grpPresetSnap.Controls.Add(_chkPresetSnap);
        ConfigureNumeric(_numExpectedWidth, 0, 10000, 0, 1M); AddParamRow(_grpPresetSnap, "Expected width", _numExpectedWidth, 54);
        ConfigureNumeric(_numExpectedHeight, 0, 10000, 0, 1M); AddParamRow(_grpPresetSnap, "Expected height", _numExpectedHeight, 84);
        ConfigureNumeric(_numWidthTolerance, 0, 2, 3, 0.01M); AddParamRow(_grpPresetSnap, "Width tolerance", _numWidthTolerance, 114);
        ConfigureNumeric(_numHeightTolerance, 0, 2, 3, 0.01M); AddParamRow(_grpPresetSnap, "Height tolerance", _numHeightTolerance, 144);
        ConfigureNumeric(_numSearchRadius, 0, 1000, 0, 1M); AddParamRow(_grpPresetSnap, "Search radius", _numSearchRadius, 174);
        ConfigureNumeric(_numSnapStrength, 0, 1, 2, 0.05M); AddParamRow(_grpPresetSnap, "Snap strength", _numSnapStrength, 204);

        ConfigureParamGroup(_grpEdgeSnap, "10. Edge snap", 320, 300);
        ConfigureCheck(_chkEdgeSnap, "Enable edge snap", 12, 24); _grpEdgeSnap.Controls.Add(_chkEdgeSnap);
        ConfigureCombo(_cboGradientMethod); AddParamRow(_grpEdgeSnap, "Gradient method", _cboGradientMethod, 54);
        ConfigureNumeric(_numSearchBand, 1, 500, 0, 1M); AddParamRow(_grpEdgeSnap, "Search band", _numSearchBand, 84);
        ConfigureNumeric(_numMaxSnapDist, 1, 500, 0, 1M); AddParamRow(_grpEdgeSnap, "Max snap dist.", _numMaxSnapDist, 114);
        ConfigureNumeric(_numEdgeThreshold, 0, 255, 1, 0.5M); AddParamRow(_grpEdgeSnap, "Edge threshold", _numEdgeThreshold, 144);
        ConfigureNumeric(_numEdgeSmooth, 1, 99, 0, 1M); AddParamRow(_grpEdgeSnap, "Edge smoothing", _numEdgeSmooth, 174);
        ConfigureNumeric(_numEdgePadding, -200, 200, 0, 1M); AddParamRow(_grpEdgeSnap, "Padding after", _numEdgePadding, 204);
        ConfigureCheck(_chkInwardOnly, "Inward only", 12, 234); _grpEdgeSnap.Controls.Add(_chkInwardOnly);

        ConfigureParamGroup(_grpFinalMask, "11. Final mask", 320, 125);
        ConfigureNumeric(_numFinalPadding, -200, 200, 0, 1M); AddParamRow(_grpFinalMask, "Final padding", _numFinalPadding, 24);
        ConfigureCheck(_chkClipBounds, "Clip to bounds", 12, 54); _grpFinalMask.Controls.Add(_chkClipBounds);
        ConfigureCombo(_cboMaskType); AddParamRow(_grpFinalMask, "Mask type", _cboMaskType, 84);

        _calParamPanel.Controls.AddRange(new System.Windows.Forms.Control[] { _grpNorm, _grpClahe, _grpBlur, _grpThreshold, _grpMorph, _grpContour, _grpScoring, _grpProjection, _grpPresetSnap, _grpEdgeSnap, _grpFinalMask });
    }

    private static void ConfigureParamGroup(System.Windows.Forms.GroupBox group, string text, int width, int height)
    {
        group.BackColor = System.Drawing.Color.FromArgb(31, 41, 55);
        group.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        group.Text = text;
        group.Width = width;
        group.Height = height;
        group.Margin = new System.Windows.Forms.Padding(4, 4, 4, 8);
    }

    private static void AddParamRow(System.Windows.Forms.Control parent, string labelText, System.Windows.Forms.Control editor, int y)
    {
        var label = new System.Windows.Forms.Label
        {
            Text = labelText,
            ForeColor = System.Drawing.Color.FromArgb(156, 163, 175),
            Location = new System.Drawing.Point(12, y + 3),
            Size = new System.Drawing.Size(132, 20),
            BackColor = System.Drawing.Color.Transparent
        };
        editor.Location = new System.Drawing.Point(150, y);
        editor.Size = new System.Drawing.Size(150, 23);
        parent.Controls.Add(label);
        parent.Controls.Add(editor);
    }

    private static void ConfigureNumeric(System.Windows.Forms.NumericUpDown n, decimal min, decimal max, int decimals, decimal increment)
    {
        n.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        n.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        n.Minimum = min;
        n.Maximum = max;
        n.DecimalPlaces = decimals;
        n.Increment = increment;
    }

    private static void ConfigureCombo(System.Windows.Forms.ComboBox combo)
    {
        combo.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        combo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        combo.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        combo.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
    }

    private static void ConfigureCheck(System.Windows.Forms.CheckBox chk, string text, int x, int y)
    {
        chk.AutoSize = true;
        chk.BackColor = System.Drawing.Color.Transparent;
        chk.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        chk.Location = new System.Drawing.Point(x, y);
        chk.Text = text;
    }

    private void ConfigureOverlayCheck(System.Windows.Forms.CheckBox chk, string text, bool isChecked)
    {
        chk.AutoSize = true;
        chk.Checked = isChecked;
        chk.BackColor = System.Drawing.Color.Transparent;
        chk.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        chk.Margin = new System.Windows.Forms.Padding(8, 1, 8, 1);
        chk.Text = text;
        chk.CheckedChanged += _calOverlayChanged;
    }

    private static void ConfigureDesignerLabel(System.Windows.Forms.Label label, string text, int x, int y, int width, int height)
    {
        label.BackColor = System.Drawing.Color.Transparent;
        label.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        label.Location = new System.Drawing.Point(x, y);
        label.Name = text.Replace(" ", "");
        label.Size = new System.Drawing.Size(width, height);
        label.Text = text;
    }

    private static void ConfigureDesignerButton(System.Windows.Forms.Button button, string text, int x, int y, int width, int height, bool primary)
    {
        button.BackColor = primary ? System.Drawing.Color.FromArgb(8, 145, 178) : System.Drawing.Color.FromArgb(39, 52, 71);
        button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? System.Drawing.Color.FromArgb(34, 211, 238) : System.Drawing.Color.FromArgb(55, 65, 81);
        button.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        button.Location = new System.Drawing.Point(x, y);
        button.Name = text.Replace(" ", "").Replace("/", "");
        button.Size = new System.Drawing.Size(width, height);
        button.Text = text;
        button.UseVisualStyleBackColor = false;
    }
}
