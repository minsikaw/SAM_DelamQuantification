namespace RFGAN.SampleMapper.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblRoot;
        private System.Windows.Forms.TextBox txtRootPath;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblSampleFolder;
        private System.Windows.Forms.ComboBox cboSampleFolder;
        private System.Windows.Forms.Label lblRawSource;
        private System.Windows.Forms.LinkLabel lnkRawSource;
        private System.Windows.Forms.Label lblDetectionFolder;
        private System.Windows.Forms.TextBox txtDetectionFolder;
        private System.Windows.Forms.Button btnBrowseDetectionFolder;
        private System.Windows.Forms.Button btnClearDetectionFolder;
        private System.Windows.Forms.Button btnScan;
        private System.Windows.Forms.Button BtnOpenZgtBatch;
        private System.Windows.Forms.Button btnSaveJson;
        private System.Windows.Forms.Button btnDetectionDiagnostics;
        private System.Windows.Forms.Button btnSampleDetectorTest;
        private System.Windows.Forms.Button btnTrainMlFallback;
        private System.Windows.Forms.Button btnSelectAll;
        private System.Windows.Forms.Button btnUnselectAll;
        private System.Windows.Forms.Button btnReviewCards;
        private System.Windows.Forms.CheckBox chkShowSelectedCardsOnly;
        private System.Windows.Forms.DataGridView dgvResults;
        private System.Windows.Forms.Label lblGridStatus;
        private System.Windows.Forms.Label lblLabelFolder;
        private System.Windows.Forms.TextBox txtLabelFolder;
        private System.Windows.Forms.Button btnBrowseLabelFolder;
        private System.Windows.Forms.Button btnAutoFindLabels;
        private System.Windows.Forms.Label lblMask;
        private System.Windows.Forms.TextBox txtMaskFolder;
        private System.Windows.Forms.Button btnBrowseMaskFolder;
        private System.Windows.Forms.Button btnAutoFindMasks;
        private System.Windows.Forms.Label lblOut;
        private System.Windows.Forms.TextBox txtOutputFolder;
        private System.Windows.Forms.Button btnBrowseOutput;
        private System.Windows.Forms.LinkLabel outLinklabel;
        private System.Windows.Forms.Button btnCombine;
        private System.Windows.Forms.Button btnAnalyzeDelam;
        private System.Windows.Forms.Button Btnxls;
        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.GroupBox grpPreview;
        private System.Windows.Forms.Label lblPreviewSample;
        private System.Windows.Forms.Label lblRawPreview;
        private System.Windows.Forms.PictureBox picRawPreview;
        private System.Windows.Forms.Label lblLabelPreview;
        private System.Windows.Forms.PictureBox picLabelPreview;
        private System.Windows.Forms.CheckBox chkMaskAvailable;
        private System.Windows.Forms.Button btnOpenRaw;
        private System.Windows.Forms.Button btnOpenLabel;
        private System.Windows.Forms.Button btnOpenMask;
        private System.Windows.Forms.ToolTip toolTipMain;
        private RFGAN.SampleMapper.Forms.WorkflowStepBar workflowStepBar;
        private System.Windows.Forms.Panel workflowPanel;
        private System.Windows.Forms.Label lblWorkflowInstruction;
        private System.Windows.Forms.Button btnNextRecommendedAction;
        private System.Windows.Forms.Button btnWorkflowBack;
        private System.Windows.Forms.GroupBox grpPresetControls;
        private System.Windows.Forms.Label lblSampleType;
        private System.Windows.Forms.ComboBox cboSampleType;
        private System.Windows.Forms.Label lblPresetSelection;
        private System.Windows.Forms.ComboBox cboPresetSelection;
        private System.Windows.Forms.Button btnDeletePreset;
        private System.Windows.Forms.Label lblPresetStatus;
        private System.Windows.Forms.Button btnReviewSampleRoi;
        private System.Windows.Forms.Button btnAcceptAutoRoi;
        private System.Windows.Forms.Label lblRoiReviewState;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            lblRoot = new Label();
            txtRootPath = new TextBox();
            btnBrowse = new Button();
            lblSampleFolder = new Label();
            cboSampleFolder = new ComboBox();
            lblRawSource = new Label();
            lnkRawSource = new LinkLabel();
            lblDetectionFolder = new Label();
            txtDetectionFolder = new TextBox();
            btnBrowseDetectionFolder = new Button();
            btnClearDetectionFolder = new Button();
            btnScan = new Button();
            BtnOpenZgtBatch = new Button();
            btnSaveJson = new Button();
            btnDetectionDiagnostics = new Button();
            btnSampleDetectorTest = new Button();
            btnTrainMlFallback = new Button();
            btnSelectAll = new Button();
            btnUnselectAll = new Button();
            btnReviewCards = new Button();
            chkShowSelectedCardsOnly = new CheckBox();
            dgvResults = new DataGridView();
            lblGridStatus = new Label();
            lblLabelFolder = new Label();
            txtLabelFolder = new TextBox();
            btnBrowseLabelFolder = new Button();
            btnAutoFindLabels = new Button();
            lblMask = new Label();
            txtMaskFolder = new TextBox();
            btnBrowseMaskFolder = new Button();
            btnAutoFindMasks = new Button();
            lblOut = new Label();
            txtOutputFolder = new TextBox();
            btnBrowseOutput = new Button();
            outLinklabel = new LinkLabel();
            btnCombine = new Button();
            btnAnalyzeDelam = new Button();
            Btnxls = new Button();
            progressBar = new ProgressBar();
            grpPreview = new GroupBox();
            btnOpenMask = new Button();
            btnOpenLabel = new Button();
            btnOpenRaw = new Button();
            chkMaskAvailable = new CheckBox();
            btnAnalyzeImageColor = new Button();
            _previewActionPanel = new Panel();
            lblLabelPreview = new Label();
            picLabelPreview = new PictureBox();
            lblRawPreview = new Label();
            picRawPreview = new PictureBox();
            lblPreviewSample = new Label();
            toolTipMain = new ToolTip(components);
            workflowStepBar = new RFGAN.SampleMapper.Forms.WorkflowStepBar();
            workflowPanel = new Panel();
            lblWorkflowInstruction = new Label();
            btnNextRecommendedAction = new Button();
            btnWorkflowBack = new Button();
            grpPresetControls = new GroupBox();
            lblSampleType = new Label();
            cboSampleType = new ComboBox();
            lblPresetSelection = new Label();
            cboPresetSelection = new ComboBox();
            btnDeletePreset = new Button();
            lblPresetStatus = new Label();
            btnReviewSampleRoi = new Button();
            btnAcceptAutoRoi = new Button();
            lblRoiReviewState = new Label();
            addsampleBtn = new Button();
            openWizBtn = new Button();
            _dashboardHeader = new Panel();
            _dashboardSidebar = new Panel();
            _dashboardMain = new Panel();
            _dashboardPreview = new Panel();
            _cardProject = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardImageSource = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardMasks = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardAdvanced = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardEvaluate = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardResults = new RFGAN.SampleMapper.Forms.GlowPanel();
            _cardExport = new RFGAN.SampleMapper.Forms.GlowPanel();
            _lblProjectState = new Label();
            _lblImageSourceState = new Label();
            _lblMaskLabelState = new Label();
            _lblResultsState = new Label();
            _lblExportState = new Label();
            _lblMainHint = new Label();
            _chkAdvancedMode = new CheckBox();
            lblDashboardTitle = new Label();
            lblDashboardSubtitle = new Label();
            lblProjectStepTitle = new Label();
            lblImageSourceStepTitle = new Label();
            lblMaskStepTitle = new Label();
            lblAdvancedStepTitle = new Label();
            lblEvalStepTitle = new Label();
            lblResultsStepTitle = new Label();
            lblExportStepTitle = new Label();
            tabMainWorkspace = new TabControl();
            tabSampleCards = new TabPage();
            tabMappingTable = new TabPage();
            tabWarnings = new TabPage();
            flowSampleCards = new FlowLayoutPanel();
            txtWarningsLog = new TextBox();
            lblSampleCardsHint = new Label();
            ((System.ComponentModel.ISupportInitialize)dgvResults).BeginInit();
            grpPreview.SuspendLayout();
            _previewActionPanel.SuspendLayout();
            workflowPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picLabelPreview).BeginInit();
            ((System.ComponentModel.ISupportInitialize)picRawPreview).BeginInit();
            grpPresetControls.SuspendLayout();
            tabMainWorkspace.SuspendLayout();
            tabSampleCards.SuspendLayout();
            tabMappingTable.SuspendLayout();
            tabWarnings.SuspendLayout();
            SuspendLayout();
            // 
            // lblRoot
            // 
            lblRoot.AutoSize = true;
            lblRoot.Location = new Point(12, 18);
            lblRoot.Name = "lblRoot";
            lblRoot.Size = new Size(83, 15);
            lblRoot.TabIndex = 0;
            lblRoot.Text = "Project Folder:";
            // 
            // txtRootPath
            // 
            txtRootPath.Location = new Point(144, 15);
            txtRootPath.Name = "txtRootPath";
            txtRootPath.ReadOnly = true;
            txtRootPath.Size = new Size(546, 23);
            txtRootPath.TabIndex = 1;
            // 
            // btnBrowse
            // 
            btnBrowse.Location = new Point(700, 14);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(92, 25);
            btnBrowse.TabIndex = 2;
            btnBrowse.Text = "Browse";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += BtnBrowse_Click;
            // 
            // lblSampleFolder
            // 
            lblSampleFolder.AutoSize = true;
            lblSampleFolder.Location = new Point(12, 50);
            lblSampleFolder.Name = "lblSampleFolder";
            lblSampleFolder.Size = new Size(126, 15);
            lblSampleFolder.TabIndex = 3;
            lblSampleFolder.Text = "Sample Images Folder:";
            // 
            // cboSampleFolder
            // 
            cboSampleFolder.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSampleFolder.FormattingEnabled = true;
            cboSampleFolder.Location = new Point(144, 47);
            cboSampleFolder.Name = "cboSampleFolder";
            cboSampleFolder.Size = new Size(648, 23);
            cboSampleFolder.TabIndex = 4;
            cboSampleFolder.SelectedIndexChanged += cboSampleFolder_SelectedIndexChanged;
            // 
            // lblRawSource
            // 
            lblRawSource.AutoSize = true;
            lblRawSource.Location = new Point(12, 82);
            lblRawSource.Name = "lblRawSource";
            lblRawSource.Size = new Size(81, 15);
            lblRawSource.TabIndex = 5;
            lblRawSource.Text = "Image source:";
            // 
            // lnkRawSource
            // 
            lnkRawSource.AutoSize = true;
            lnkRawSource.Location = new Point(130, 82);
            lnkRawSource.Name = "lnkRawSource";
            lnkRawSource.Size = new Size(106, 15);
            lnkRawSource.TabIndex = 6;
            lnkRawSource.TabStop = true;
            lnkRawSource.Text = "Raw source not set";
            lnkRawSource.LinkClicked += lnkRawSource_LinkClicked;
            // 
            // lblDetectionFolder
            // 
            lblDetectionFolder.AutoSize = true;
            lblDetectionFolder.Location = new Point(12, 104);
            lblDetectionFolder.Name = "lblDetectionFolder";
            lblDetectionFolder.Size = new Size(138, 15);
            lblDetectionFolder.TabIndex = 64;
            lblDetectionFolder.Text = "Detection images folder (optional)";
            // 
            // txtDetectionFolder
            // 
            txtDetectionFolder.Location = new Point(144, 101);
            txtDetectionFolder.Name = "txtDetectionFolder";
            txtDetectionFolder.ReadOnly = true;
            txtDetectionFolder.Size = new Size(500, 23);
            txtDetectionFolder.TabIndex = 65;
            // 
            // btnBrowseDetectionFolder
            // 
            btnBrowseDetectionFolder.Location = new Point(650, 100);
            btnBrowseDetectionFolder.Name = "btnBrowseDetectionFolder";
            btnBrowseDetectionFolder.Size = new Size(75, 25);
            btnBrowseDetectionFolder.TabIndex = 66;
            btnBrowseDetectionFolder.Text = "Browse";
            btnBrowseDetectionFolder.UseVisualStyleBackColor = true;
            btnBrowseDetectionFolder.Click += btnBrowseDetectionFolder_Click;
            // 
            // btnClearDetectionFolder
            // 
            btnClearDetectionFolder.Location = new Point(731, 100);
            btnClearDetectionFolder.Name = "btnClearDetectionFolder";
            btnClearDetectionFolder.Size = new Size(61, 25);
            btnClearDetectionFolder.TabIndex = 67;
            btnClearDetectionFolder.Text = "Clear";
            btnClearDetectionFolder.UseVisualStyleBackColor = true;
            btnClearDetectionFolder.Click += btnClearDetectionFolder_Click;
            // 
            // btnScan
            // 
            btnScan.BackColor = Color.Lime;
            btnScan.Location = new Point(12, 112);
            btnScan.Name = "btnScan";
            btnScan.Size = new Size(180, 32);
            btnScan.TabIndex = 7;
            btnScan.Text = "Scan and Map Samples";
            btnScan.UseVisualStyleBackColor = false;
            btnScan.Click += BtnScan_Click;
            // 
            // BtnOpenZgtBatch
            // 
            BtnOpenZgtBatch.Location = new Point(204, 112);
            BtnOpenZgtBatch.Name = "BtnOpenZgtBatch";
            BtnOpenZgtBatch.Size = new Size(140, 32);
            BtnOpenZgtBatch.TabIndex = 8;
            BtnOpenZgtBatch.Text = "Open ZGT Files";
            BtnOpenZgtBatch.UseVisualStyleBackColor = true;
            BtnOpenZgtBatch.Click += BtnOpenZgtBatch_Click;
            // 
            // btnSaveJson
            // 
            btnSaveJson.Location = new Point(356, 112);
            btnSaveJson.Name = "btnSaveJson";
            btnSaveJson.Size = new Size(140, 32);
            btnSaveJson.TabIndex = 9;
            btnSaveJson.Text = "Export JSON";
            btnSaveJson.UseVisualStyleBackColor = true;
            btnSaveJson.Click += BtnSaveJson_Click;
            // 
            // btnDetectionDiagnostics
            // 
            btnDetectionDiagnostics.Location = new Point(16, 86);
            btnDetectionDiagnostics.Name = "btnDetectionDiagnostics";
            btnDetectionDiagnostics.Size = new Size(142, 30);
            btnDetectionDiagnostics.TabIndex = 62;
            btnDetectionDiagnostics.Text = "Detection diagnostics";
            btnDetectionDiagnostics.UseVisualStyleBackColor = false;
            btnDetectionDiagnostics.Visible = false;
            btnDetectionDiagnostics.Click += btnDetectionDiagnostics_Click;
            // 
            // btnSampleDetectorTest
            // 
            btnSampleDetectorTest.Location = new Point(174, 86);
            btnSampleDetectorTest.Name = "btnSampleDetectorTest";
            btnSampleDetectorTest.Size = new Size(142, 30);
            btnSampleDetectorTest.TabIndex = 64;
            btnSampleDetectorTest.Text = "CV Studio";
            btnSampleDetectorTest.UseVisualStyleBackColor = false;
            btnSampleDetectorTest.Visible = false;
            btnSampleDetectorTest.Click += btnSampleDetectorTest_Click;
            // 
            // btnTrainMlFallback
            // 
            btnTrainMlFallback.Location = new Point(16, 122);
            btnTrainMlFallback.Name = "btnTrainMlFallback";
            btnTrainMlFallback.Size = new Size(300, 30);
            btnTrainMlFallback.TabIndex = 63;
            btnTrainMlFallback.Text = "Build prototype fallback";
            btnTrainMlFallback.UseVisualStyleBackColor = false;
            btnTrainMlFallback.Visible = false;
            btnTrainMlFallback.Click += btnTrainMlFallback_Click;
            // 
            // btnSelectAll
            // 
            btnSelectAll.Location = new Point(522, 225);
            btnSelectAll.Name = "btnSelectAll";
            btnSelectAll.Size = new Size(86, 28);
            btnSelectAll.TabIndex = 10;
            btnSelectAll.Text = "Select All";
            btnSelectAll.UseVisualStyleBackColor = true;
            btnSelectAll.Click += btnSelectAll_Click;
            // 
            // btnUnselectAll
            // 
            btnUnselectAll.Location = new Point(614, 225);
            btnUnselectAll.Name = "btnUnselectAll";
            btnUnselectAll.Size = new Size(89, 28);
            btnUnselectAll.TabIndex = 11;
            btnUnselectAll.Text = "Unselect All";
            btnUnselectAll.UseVisualStyleBackColor = true;
            btnUnselectAll.Click += btnUnselectAll_Click;
            // 
            // btnReviewCards
            // 
            btnReviewCards.Location = new Point(710, 225);
            btnReviewCards.Name = "btnReviewCards";
            btnReviewCards.Size = new Size(120, 28);
            btnReviewCards.TabIndex = 111;
            btnReviewCards.Text = "View cards";
            btnReviewCards.UseVisualStyleBackColor = true;
            btnReviewCards.Click += btnReviewCards_Click;
            // 
            // dgvResults
            // 
            dgvResults.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvResults.Location = new Point(20, 259);
            dgvResults.Name = "dgvResults";
            dgvResults.Size = new Size(780, 340);
            dgvResults.TabIndex = 12;
            dgvResults.CellContentClick += dgvResults_CellContentClick;
            dgvResults.CurrentCellDirtyStateChanged += dgvResults_CurrentCellDirtyStateChanged;
            dgvResults.SelectionChanged += dgvResults_SelectionChanged;
            // 
            // lblGridStatus
            // 
            lblGridStatus.AutoSize = true;
            lblGridStatus.Location = new Point(12, 225);
            lblGridStatus.Name = "lblGridStatus";
            lblGridStatus.Size = new Size(101, 15);
            lblGridStatus.TabIndex = 13;
            lblGridStatus.Text = "Samples shown: 0";
            // 
            // lblLabelFolder
            // 
            lblLabelFolder.AutoSize = true;
            lblLabelFolder.Location = new Point(20, 615);
            lblLabelFolder.Name = "lblLabelFolder";
            lblLabelFolder.Size = new Size(79, 15);
            lblLabelFolder.TabIndex = 14;
            lblLabelFolder.Text = "Labels Folder:";
            // 
            // txtLabelFolder
            // 
            txtLabelFolder.Location = new Point(138, 612);
            txtLabelFolder.Name = "txtLabelFolder";
            txtLabelFolder.ReadOnly = true;
            txtLabelFolder.Size = new Size(470, 23);
            txtLabelFolder.TabIndex = 15;
            // 
            // btnBrowseLabelFolder
            // 
            btnBrowseLabelFolder.Location = new Point(618, 611);
            btnBrowseLabelFolder.Name = "btnBrowseLabelFolder";
            btnBrowseLabelFolder.Size = new Size(85, 25);
            btnBrowseLabelFolder.TabIndex = 16;
            btnBrowseLabelFolder.Text = "Browse";
            btnBrowseLabelFolder.UseVisualStyleBackColor = true;
            btnBrowseLabelFolder.Click += BtnBrowseLabelFolder_Click;
            // 
            // btnAutoFindLabels
            // 
            btnAutoFindLabels.Location = new Point(711, 611);
            btnAutoFindLabels.Name = "btnAutoFindLabels";
            btnAutoFindLabels.Size = new Size(89, 25);
            btnAutoFindLabels.TabIndex = 17;
            btnAutoFindLabels.Text = "Auto-Find";
            btnAutoFindLabels.UseVisualStyleBackColor = true;
            btnAutoFindLabels.Click += BtnAutoFindLabels_Click;
            // 
            // lblMask
            // 
            lblMask.AutoSize = true;
            lblMask.Location = new Point(20, 647);
            lblMask.Name = "lblMask";
            lblMask.Size = new Size(79, 15);
            lblMask.TabIndex = 18;
            lblMask.Text = "Masks Folder:";
            // 
            // txtMaskFolder
            // 
            txtMaskFolder.Location = new Point(138, 644);
            txtMaskFolder.Name = "txtMaskFolder";
            txtMaskFolder.ReadOnly = true;
            txtMaskFolder.Size = new Size(470, 23);
            txtMaskFolder.TabIndex = 19;
            // 
            // btnBrowseMaskFolder
            // 
            btnBrowseMaskFolder.Location = new Point(618, 643);
            btnBrowseMaskFolder.Name = "btnBrowseMaskFolder";
            btnBrowseMaskFolder.Size = new Size(85, 25);
            btnBrowseMaskFolder.TabIndex = 20;
            btnBrowseMaskFolder.Text = "Browse";
            btnBrowseMaskFolder.UseVisualStyleBackColor = true;
            btnBrowseMaskFolder.Click += BtnBrowseMaskFolder_Click;
            // 
            // btnAutoFindMasks
            // 
            btnAutoFindMasks.Location = new Point(711, 643);
            btnAutoFindMasks.Name = "btnAutoFindMasks";
            btnAutoFindMasks.Size = new Size(89, 25);
            btnAutoFindMasks.TabIndex = 21;
            btnAutoFindMasks.Text = "Auto-Find";
            btnAutoFindMasks.UseVisualStyleBackColor = true;
            btnAutoFindMasks.Click += BtnAutoFindMasks_Click;
            // 
            // lblOut
            // 
            lblOut.AutoSize = true;
            lblOut.Location = new Point(20, 679);
            lblOut.Name = "lblOut";
            lblOut.Size = new Size(118, 15);
            lblOut.TabIndex = 22;
            lblOut.Text = "Latest Output Folder:";
            // 
            // txtOutputFolder
            // 
            txtOutputFolder.Location = new Point(138, 676);
            txtOutputFolder.Name = "txtOutputFolder";
            txtOutputFolder.ReadOnly = true;
            txtOutputFolder.Size = new Size(470, 23);
            txtOutputFolder.TabIndex = 23;
            // 
            // btnBrowseOutput
            // 
            btnBrowseOutput.Location = new Point(618, 675);
            btnBrowseOutput.Name = "btnBrowseOutput";
            btnBrowseOutput.Size = new Size(85, 25);
            btnBrowseOutput.TabIndex = 24;
            btnBrowseOutput.Text = "Info";
            btnBrowseOutput.UseVisualStyleBackColor = true;
            btnBrowseOutput.Click += BtnBrowseOutput_Click;
            // 
            // outLinklabel
            // 
            outLinklabel.AutoSize = true;
            outLinklabel.Location = new Point(711, 680);
            outLinklabel.Name = "outLinklabel";
            outLinklabel.Size = new Size(109, 15);
            outLinklabel.TabIndex = 25;
            outLinklabel.TabStop = true;
            outLinklabel.Text = "Open output folder";
            outLinklabel.LinkClicked += outLinklabel_LinkClicked;
            // 
            // btnCombine
            // 
            btnCombine.BackColor = Color.LightGreen;
            btnCombine.Location = new Point(20, 714);
            btnCombine.Name = "btnCombine";
            btnCombine.Size = new Size(220, 32);
            btnCombine.TabIndex = 26;
            btnCombine.Text = "Create Annotated Images";
            btnCombine.UseVisualStyleBackColor = false;
            btnCombine.Click += BtnCombine_Click;
            // 
            // btnAnalyzeDelam
            // 
            btnAnalyzeDelam.BackColor = Color.LightSkyBlue;
            btnAnalyzeDelam.Location = new Point(20, 674);
            btnAnalyzeDelam.Name = "btnAnalyzeDelam";
            btnAnalyzeDelam.Size = new Size(220, 32);
            btnAnalyzeDelam.TabIndex = 125;
            btnAnalyzeDelam.Text = "Analyse Delamination";
            btnAnalyzeDelam.UseVisualStyleBackColor = false;
            // 
            // Btnxls
            // 
            Btnxls.Location = new Point(252, 714);
            Btnxls.Name = "Btnxls";
            Btnxls.Size = new Size(180, 32);
            Btnxls.TabIndex = 27;
            Btnxls.Text = "Create XLS Summary";
            Btnxls.UseVisualStyleBackColor = true;
            Btnxls.Click += Btnxls_Click;
            // 
            // progressBar
            // 
            progressBar.Location = new Point(20, 761);
            progressBar.MarqueeAnimationSpeed = 30;
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(780, 28);
            progressBar.Style = ProgressBarStyle.Marquee;
            progressBar.TabIndex = 28;
            progressBar.Visible = false;
            // 
            // grpPreview
            // 
            grpPreview.Controls.Add(btnOpenMask);
            grpPreview.Controls.Add(btnOpenLabel);
            grpPreview.Controls.Add(btnOpenRaw);
            grpPreview.Controls.Add(chkMaskAvailable);
            grpPreview.Controls.Add(lblLabelPreview);
            grpPreview.Controls.Add(picLabelPreview);
            grpPreview.Controls.Add(lblRawPreview);
            grpPreview.Controls.Add(picRawPreview);
            grpPreview.Controls.Add(lblPreviewSample);
            grpPreview.Location = new Point(818, 15);
            grpPreview.Name = "grpPreview";
            grpPreview.Size = new Size(410, 695);
            grpPreview.TabIndex = 29;
            grpPreview.TabStop = false;
            grpPreview.Text = "Preview";
            // 
            // btnOpenMask
            // 
            btnOpenMask.Location = new Point(272, 650);
            btnOpenMask.Name = "btnOpenMask";
            btnOpenMask.Size = new Size(110, 28);
            btnOpenMask.TabIndex = 8;
            btnOpenMask.Text = "Open Mask";
            btnOpenMask.UseVisualStyleBackColor = true;
            btnOpenMask.Click += btnOpenMask_Click;
            // 
            // btnOpenLabel
            // 
            btnOpenLabel.Location = new Point(145, 650);
            btnOpenLabel.Name = "btnOpenLabel";
            btnOpenLabel.Size = new Size(110, 28);
            btnOpenLabel.TabIndex = 7;
            btnOpenLabel.Text = "Open Label";
            btnOpenLabel.UseVisualStyleBackColor = true;
            btnOpenLabel.Click += btnOpenLabel_Click;
            // 
            // btnOpenRaw
            // 
            btnOpenRaw.Location = new Point(18, 650);
            btnOpenRaw.Name = "btnOpenRaw";
            btnOpenRaw.Size = new Size(110, 28);
            btnOpenRaw.TabIndex = 6;
            btnOpenRaw.Text = "Open Raw";
            btnOpenRaw.UseVisualStyleBackColor = true;
            btnOpenRaw.Click += btnOpenRaw_Click;
            // 
            // chkMaskAvailable
            // 
            chkMaskAvailable.AutoSize = true;
            chkMaskAvailable.Enabled = false;
            chkMaskAvailable.Location = new Point(18, 615);
            chkMaskAvailable.Name = "chkMaskAvailable";
            chkMaskAvailable.Size = new Size(103, 19);
            chkMaskAvailable.TabIndex = 5;
            chkMaskAvailable.Text = "Mask available";
            chkMaskAvailable.UseVisualStyleBackColor = true;
            // 
            // lblLabelPreview
            // 
            lblLabelPreview.AutoSize = true;
            lblLabelPreview.Location = new Point(18, 331);
            lblLabelPreview.Name = "lblLabelPreview";
            lblLabelPreview.Size = new Size(79, 15);
            lblLabelPreview.TabIndex = 4;
            lblLabelPreview.Text = "Label Preview";
            // 
            // picLabelPreview
            // 
            picLabelPreview.BorderStyle = BorderStyle.FixedSingle;
            picLabelPreview.Location = new Point(18, 350);
            picLabelPreview.Name = "picLabelPreview";
            picLabelPreview.Size = new Size(364, 245);
            picLabelPreview.SizeMode = PictureBoxSizeMode.Zoom;
            picLabelPreview.TabIndex = 3;
            picLabelPreview.TabStop = false;
            // 
            // lblRawPreview
            // 
            lblRawPreview.AutoSize = true;
            lblRawPreview.Location = new Point(18, 60);
            lblRawPreview.Name = "lblRawPreview";
            lblRawPreview.Size = new Size(73, 15);
            lblRawPreview.TabIndex = 2;
            lblRawPreview.Text = "Raw Preview";
            // 
            // picRawPreview
            // 
            picRawPreview.BorderStyle = BorderStyle.FixedSingle;
            picRawPreview.Location = new Point(18, 79);
            picRawPreview.Name = "picRawPreview";
            picRawPreview.Size = new Size(364, 235);
            picRawPreview.SizeMode = PictureBoxSizeMode.Zoom;
            picRawPreview.TabIndex = 1;
            picRawPreview.TabStop = false;
            // 
            // lblPreviewSample
            // 
            lblPreviewSample.AutoSize = true;
            lblPreviewSample.Location = new Point(18, 28);
            lblPreviewSample.Name = "lblPreviewSample";
            lblPreviewSample.Size = new Size(103, 15);
            lblPreviewSample.TabIndex = 0;
            lblPreviewSample.Text = "Selected sample: -";
            // 
            // grpPresetControls
            // 
            grpPresetControls.Controls.Add(lblSampleType);
            grpPresetControls.Controls.Add(cboSampleType);
            grpPresetControls.Controls.Add(lblPresetSelection);
            grpPresetControls.Controls.Add(cboPresetSelection);
            grpPresetControls.Controls.Add(btnDeletePreset);
            grpPresetControls.Controls.Add(lblPresetStatus);
            grpPresetControls.Location = new Point(198, 150);
            grpPresetControls.Name = "grpPresetControls";
            grpPresetControls.Size = new Size(624, 62);
            grpPresetControls.TabIndex = 30;
            grpPresetControls.TabStop = false;
            grpPresetControls.Text = "Detection preset";
            // 
            // lblSampleType
            // 
            lblSampleType.AutoSize = true;
            lblSampleType.Location = new Point(12, 24);
            lblSampleType.Name = "lblSampleType";
            lblSampleType.Size = new Size(35, 15);
            lblSampleType.TabIndex = 0;
            lblSampleType.Text = "Type:";
            // 
            // cboSampleType
            // 
            cboSampleType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSampleType.FormattingEnabled = true;
            cboSampleType.Location = new Point(52, 20);
            cboSampleType.Name = "cboSampleType";
            cboSampleType.Size = new Size(150, 23);
            cboSampleType.TabIndex = 1;
            // 
            // lblPresetSelection
            // 
            lblPresetSelection.AutoSize = true;
            lblPresetSelection.Location = new Point(216, 24);
            lblPresetSelection.Name = "lblPresetSelection";
            lblPresetSelection.Size = new Size(42, 15);
            lblPresetSelection.TabIndex = 2;
            lblPresetSelection.Text = "Preset:";
            // 
            // cboPresetSelection
            // 
            cboPresetSelection.DropDownStyle = ComboBoxStyle.DropDownList;
            cboPresetSelection.FormattingEnabled = true;
            cboPresetSelection.Location = new Point(267, 20);
            cboPresetSelection.Name = "cboPresetSelection";
            cboPresetSelection.Size = new Size(250, 23);
            cboPresetSelection.TabIndex = 3;
            // 
            // btnDeletePreset
            // 
            btnDeletePreset.Location = new Point(527, 19);
            btnDeletePreset.Name = "btnDeletePreset";
            btnDeletePreset.Size = new Size(92, 25);
            btnDeletePreset.TabIndex = 4;
            btnDeletePreset.Text = "Delete";
            btnDeletePreset.UseVisualStyleBackColor = true;
            // 
            // lblPresetStatus
            // 
            lblPresetStatus.ForeColor = Color.DimGray;
            lblPresetStatus.Location = new Point(267, 44);
            lblPresetStatus.Name = "lblPresetStatus";
            lblPresetStatus.Size = new Size(352, 15);
            lblPresetStatus.TabIndex = 5;
            lblPresetStatus.Text = "Preset status: -";
            // 
            // addsampleBtn
            // 
            addsampleBtn.Location = new Point(20, 152);
            addsampleBtn.Name = "addsampleBtn";
            addsampleBtn.Size = new Size(172, 32);
            addsampleBtn.TabIndex = 31;
            addsampleBtn.Text = "Add Sample Preset";
            addsampleBtn.UseVisualStyleBackColor = true;
            addsampleBtn.Click += addsampleBtn_Click_1;
            // 
            // openWizBtn
            // 
            openWizBtn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            openWizBtn.Location = new Point(508, 75);
            openWizBtn.Name = "openWizBtn";
            openWizBtn.Size = new Size(292, 32);
            openWizBtn.TabIndex = 32;
            openWizBtn.Text = "🚀 Open Guided Wizard";
            openWizBtn.UseVisualStyleBackColor = true;
            openWizBtn.Click += openWizBtn_Click;
            // 
            // Phase 1 dark dashboard Designer-owned layout
            // 
            _dashboardHeader.BackColor = Color.FromArgb(11, 18, 32);
            _dashboardHeader.Dock = DockStyle.Top;
            _dashboardHeader.Height = 72;
            _dashboardHeader.Name = "_dashboardHeader";
            _dashboardHeader.Padding = new Padding(22, 10, 22, 10);
            _dashboardHeader.TabIndex = 100;

            lblDashboardTitle.AutoSize = true;
            lblDashboardTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            lblDashboardTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblDashboardTitle.Location = new Point(22, 10);
            lblDashboardTitle.Name = "lblDashboardTitle";
            lblDashboardTitle.Size = new Size(203, 32);
            lblDashboardTitle.TabIndex = 0;
            lblDashboardTitle.Text = "RF GaN FA Mapper";

            lblDashboardSubtitle.AutoSize = true;
            lblDashboardSubtitle.Font = new Font("Segoe UI", 9F);
            lblDashboardSubtitle.ForeColor = Color.FromArgb(156, 163, 175);
            lblDashboardSubtitle.Location = new Point(24, 44);
            lblDashboardSubtitle.Name = "lblDashboardSubtitle";
            lblDashboardSubtitle.Size = new Size(245, 15);
            lblDashboardSubtitle.TabIndex = 1;
            lblDashboardSubtitle.Text = "SAM/ZGT delamination evaluation dashboard";

            // BtnOpenZgtBatch is placed inside the Image source card so it remains visible
            // even on narrower screens / inside the Visual Studio Designer.
            BtnOpenZgtBatch.BackColor = Color.FromArgb(8, 145, 178);
            BtnOpenZgtBatch.FlatAppearance.BorderColor = Color.FromArgb(34, 211, 238);
            BtnOpenZgtBatch.FlatStyle = FlatStyle.Flat;
            BtnOpenZgtBatch.ForeColor = Color.White;
            BtnOpenZgtBatch.Location = new Point(16, 156);
            BtnOpenZgtBatch.Size = new Size(300, 32);
            BtnOpenZgtBatch.Text = "Open ZGT Parser";
            openWizBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openWizBtn.BackColor = Color.FromArgb(39, 52, 71);
            openWizBtn.FlatAppearance.BorderColor = Color.FromArgb(55, 65, 81);
            openWizBtn.FlatStyle = FlatStyle.Flat;
            openWizBtn.ForeColor = Color.FromArgb(229, 231, 235);
            openWizBtn.Location = new Point(1100, 19);
            openWizBtn.Size = new Size(135, 34);
            openWizBtn.Text = "Guided Wizard";

            _dashboardHeader.Controls.Add(lblDashboardTitle);
            _dashboardHeader.Controls.Add(lblDashboardSubtitle);
            _dashboardHeader.Controls.Add(openWizBtn);

            // workflowPanel
            workflowPanel.BackColor = Color.FromArgb(15, 23, 42);
            workflowPanel.Dock = DockStyle.Top;
            workflowPanel.Name = "workflowPanel";
            workflowPanel.Padding = new Padding(18, 8, 18, 8);
            workflowPanel.Size = new Size(1440, 86);
            workflowPanel.TabIndex = 1000;
            // workflowStepBar
            workflowStepBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            workflowStepBar.Location = new Point(18, 6);
            workflowStepBar.Name = "workflowStepBar";
            workflowStepBar.Size = new Size(1128, 50);
            workflowStepBar.TabIndex = 0;
            // lblWorkflowInstruction
            lblWorkflowInstruction.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblWorkflowInstruction.ForeColor = Color.FromArgb(203, 213, 225);
            lblWorkflowInstruction.Location = new Point(24, 60);
            lblWorkflowInstruction.Name = "lblWorkflowInstruction";
            lblWorkflowInstruction.Size = new Size(1080, 22);
            lblWorkflowInstruction.TabIndex = 1;
            lblWorkflowInstruction.Text = "Select the next highlighted input to continue.";
            // btnWorkflowBack
            btnWorkflowBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnWorkflowBack.BackColor = Color.FromArgb(31, 41, 55);
            btnWorkflowBack.FlatAppearance.BorderColor = Color.FromArgb(75, 85, 99);
            btnWorkflowBack.FlatStyle = FlatStyle.Flat;
            btnWorkflowBack.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            btnWorkflowBack.ForeColor = Color.FromArgb(229, 231, 235);
            btnWorkflowBack.Location = new Point(1064, 18);
            btnWorkflowBack.Name = "btnWorkflowBack";
            btnWorkflowBack.Size = new Size(86, 38);
            btnWorkflowBack.TabIndex = 3;
            btnWorkflowBack.Text = "Back";
            btnWorkflowBack.UseVisualStyleBackColor = false;
            btnWorkflowBack.Click += btnWorkflowBack_Click;
            // btnNextRecommendedAction
            btnNextRecommendedAction.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNextRecommendedAction.BackColor = Color.FromArgb(245, 158, 11);
            btnNextRecommendedAction.FlatAppearance.BorderColor = Color.FromArgb(250, 204, 21);
            btnNextRecommendedAction.FlatStyle = FlatStyle.Flat;
            btnNextRecommendedAction.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            btnNextRecommendedAction.ForeColor = Color.FromArgb(15, 23, 42);
            btnNextRecommendedAction.Location = new Point(1160, 18);
            btnNextRecommendedAction.Name = "btnNextRecommendedAction";
            btnNextRecommendedAction.Size = new Size(245, 38);
            btnNextRecommendedAction.TabIndex = 2;
            btnNextRecommendedAction.Text = "Next recommended action";
            btnNextRecommendedAction.UseVisualStyleBackColor = false;
            btnNextRecommendedAction.Click += btnNextRecommendedAction_Click;
            workflowPanel.Controls.Add(workflowStepBar);
            workflowPanel.Controls.Add(lblWorkflowInstruction);
            workflowPanel.Controls.Add(btnWorkflowBack);
            workflowPanel.Controls.Add(btnNextRecommendedAction);

            _dashboardSidebar.AutoScroll = true;
            _dashboardSidebar.BackColor = Color.FromArgb(17, 24, 39);
            _dashboardSidebar.AutoScroll = true;
            _dashboardSidebar.Dock = DockStyle.Left;
            _dashboardSidebar.Name = "_dashboardSidebar";
            _dashboardSidebar.Padding = new Padding(18);
            _dashboardSidebar.Size = new Size(370, 788);
            _dashboardSidebar.TabIndex = 101;

            _cardProject.BackColor = Color.FromArgb(31, 41, 55);
            _cardProject.Location = new Point(18, 18);
            _cardProject.Name = "_cardProject";
            _cardProject.Size = new Size(334, 166);
            _cardProject.TabIndex = 0;
            lblProjectStepTitle.AutoSize = true;
            lblProjectStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblProjectStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblProjectStepTitle.Location = new Point(16, 14);
            lblProjectStepTitle.Name = "lblProjectStepTitle";
            lblProjectStepTitle.Size = new Size(71, 19);
            lblProjectStepTitle.Text = "1  Project";
            lblRoot.Text = "Root folder";
            lblRoot.ForeColor = Color.FromArgb(229, 231, 235);
            lblRoot.Location = new Point(16, 44);
            txtRootPath.BackColor = Color.FromArgb(15, 23, 42);
            txtRootPath.ForeColor = Color.FromArgb(229, 231, 235);
            txtRootPath.Location = new Point(16, 66);
            txtRootPath.Size = new Size(214, 25);
            btnBrowse.Location = new Point(238, 65);
            btnBrowse.Size = new Size(78, 27);
            _lblProjectState.ForeColor = Color.FromArgb(156, 163, 175);
            _lblProjectState.Location = new Point(16, 102);
            _lblProjectState.Name = "_lblProjectState";
            _lblProjectState.Size = new Size(300, 36);
            _lblProjectState.Text = "No project selected";
            _cardProject.Controls.Add(lblProjectStepTitle);
            _cardProject.Controls.Add(lblRoot);
            _cardProject.Controls.Add(txtRootPath);
            _cardProject.Controls.Add(btnBrowse);
            _cardProject.Controls.Add(_lblProjectState);

            _cardImageSource.BackColor = Color.FromArgb(31, 41, 55);
            _cardImageSource.Location = new Point(18, 198);
            _cardImageSource.Name = "_cardImageSource";
            _cardImageSource.Size = new Size(334, 326);
            lblImageSourceStepTitle.AutoSize = true;
            lblImageSourceStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblImageSourceStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblImageSourceStepTitle.Location = new Point(16, 14);
            lblImageSourceStepTitle.Name = "lblImageSourceStepTitle";
            lblImageSourceStepTitle.Size = new Size(117, 19);
            lblImageSourceStepTitle.Text = "2  Image source";
            lblSampleFolder.Text = "Sample image folder";
            lblSampleFolder.ForeColor = Color.FromArgb(229, 231, 235);
            lblSampleFolder.Location = new Point(16, 44);
            cboSampleFolder.BackColor = Color.FromArgb(15, 23, 42);
            cboSampleFolder.ForeColor = Color.FromArgb(229, 231, 235);
            cboSampleFolder.Location = new Point(16, 66);
            cboSampleFolder.Size = new Size(300, 25);
            lblRawSource.Text = "Active raw source";
            lblRawSource.ForeColor = Color.FromArgb(229, 231, 235);
            lblRawSource.Location = new Point(16, 106);
            lnkRawSource.LinkColor = Color.FromArgb(34, 211, 238);
            lnkRawSource.ForeColor = Color.FromArgb(34, 211, 238);
            lnkRawSource.Location = new Point(16, 128);
            lnkRawSource.Size = new Size(300, 22);
            BtnOpenZgtBatch.Text = "Open ZGT Parser";
            BtnOpenZgtBatch.Location = new Point(16, 156);
            BtnOpenZgtBatch.Size = new Size(300, 32);
            lblDetectionFolder.Text = "Detection images folder (optional)";
            lblDetectionFolder.ForeColor = Color.FromArgb(229, 231, 235);
            lblDetectionFolder.Location = new Point(16, 202);
            txtDetectionFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtDetectionFolder.ForeColor = Color.FromArgb(229, 231, 235);
            txtDetectionFolder.Location = new Point(16, 224);
            txtDetectionFolder.Size = new Size(206, 25);
            btnBrowseDetectionFolder.Location = new Point(230, 223);
            btnBrowseDetectionFolder.Size = new Size(42, 27);
            btnBrowseDetectionFolder.Text = "...";
            btnClearDetectionFolder.Location = new Point(278, 223);
            btnClearDetectionFolder.Size = new Size(38, 27);
            btnClearDetectionFolder.Text = "Clear";
            _lblImageSourceState.ForeColor = Color.FromArgb(156, 163, 175);
            _lblImageSourceState.Location = new Point(16, 264);
            _lblImageSourceState.Name = "_lblImageSourceState";
            _lblImageSourceState.Size = new Size(300, 48);
            _lblImageSourceState.Text = "Use existing PNGs or open the ZGT parser.";
            _cardImageSource.Controls.Add(lblImageSourceStepTitle);
            _cardImageSource.Controls.Add(lblSampleFolder);
            _cardImageSource.Controls.Add(cboSampleFolder);
            _cardImageSource.Controls.Add(lblRawSource);
            _cardImageSource.Controls.Add(lnkRawSource);
            _cardImageSource.Controls.Add(BtnOpenZgtBatch);
            _cardImageSource.Controls.Add(lblDetectionFolder);
            _cardImageSource.Controls.Add(txtDetectionFolder);
            _cardImageSource.Controls.Add(btnBrowseDetectionFolder);
            _cardImageSource.Controls.Add(btnClearDetectionFolder);
            _cardImageSource.Controls.Add(_lblImageSourceState);

            _cardMasks.BackColor = Color.FromArgb(31, 41, 55);
            _cardMasks.Location = new Point(18, 538);
            _cardMasks.Name = "_cardMasks";
            _cardMasks.Size = new Size(334, 226);
            lblMaskStepTitle.AutoSize = true;
            lblMaskStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblMaskStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblMaskStepTitle.Location = new Point(16, 14);
            lblMaskStepTitle.Name = "lblMaskStepTitle";
            lblMaskStepTitle.Size = new Size(114, 19);
            lblMaskStepTitle.Text = "3  Masks / labels";
            lblLabelFolder.Text = "Label folder";
            lblLabelFolder.ForeColor = Color.FromArgb(229, 231, 235);
            lblLabelFolder.Location = new Point(16, 44);
            txtLabelFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtLabelFolder.ForeColor = Color.FromArgb(229, 231, 235);
            txtLabelFolder.Location = new Point(16, 66);
            txtLabelFolder.Size = new Size(206, 25);
            btnBrowseLabelFolder.Location = new Point(230, 65);
            btnBrowseLabelFolder.Size = new Size(42, 27);
            btnBrowseLabelFolder.Text = "...";
            btnAutoFindLabels.Location = new Point(278, 65);
            btnAutoFindLabels.Size = new Size(38, 27);
            btnAutoFindLabels.Text = "Auto";
            lblMask.Text = "Mask folder";
            lblMask.ForeColor = Color.FromArgb(229, 231, 235);
            lblMask.Location = new Point(16, 104);
            txtMaskFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtMaskFolder.ForeColor = Color.FromArgb(229, 231, 235);
            txtMaskFolder.Location = new Point(16, 126);
            txtMaskFolder.Size = new Size(206, 25);
            btnBrowseMaskFolder.Location = new Point(230, 125);
            btnBrowseMaskFolder.Size = new Size(42, 27);
            btnBrowseMaskFolder.Text = "...";
            btnAutoFindMasks.Location = new Point(278, 125);
            btnAutoFindMasks.Size = new Size(38, 27);
            btnAutoFindMasks.Text = "Auto";
            _lblMaskLabelState.ForeColor = Color.FromArgb(156, 163, 175);
            _lblMaskLabelState.Location = new Point(16, 166);
            _lblMaskLabelState.Name = "_lblMaskLabelState";
            _lblMaskLabelState.Size = new Size(300, 36);
            _lblMaskLabelState.Text = "Attach masks before creating annotated output.";
            _cardMasks.Controls.Add(lblMaskStepTitle);
            _cardMasks.Controls.Add(lblLabelFolder);
            _cardMasks.Controls.Add(txtLabelFolder);
            _cardMasks.Controls.Add(btnBrowseLabelFolder);
            _cardMasks.Controls.Add(btnAutoFindLabels);
            _cardMasks.Controls.Add(lblMask);
            _cardMasks.Controls.Add(txtMaskFolder);
            _cardMasks.Controls.Add(btnBrowseMaskFolder);
            _cardMasks.Controls.Add(btnAutoFindMasks);
            _cardMasks.Controls.Add(_lblMaskLabelState);

            _cardAdvanced.BackColor = Color.FromArgb(31, 41, 55);
            _cardAdvanced.Location = new Point(18, 778);
            _cardAdvanced.Name = "_cardAdvanced";
            _cardAdvanced.Size = new Size(334, 170);
            _cardAdvanced.TabIndex = 3;
            lblAdvancedStepTitle.AutoSize = true;
            lblAdvancedStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblAdvancedStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblAdvancedStepTitle.Location = new Point(16, 14);
            lblAdvancedStepTitle.Name = "lblAdvancedStepTitle";
            lblAdvancedStepTitle.Size = new Size(74, 19);
            lblAdvancedStepTitle.Text = "Advanced";
            _chkAdvancedMode.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            _chkAdvancedMode.AutoSize = true;
            _chkAdvancedMode.BackColor = Color.Transparent;
            _chkAdvancedMode.ForeColor = Color.FromArgb(156, 163, 175);
            _chkAdvancedMode.Location = new Point(16, 38);
            _chkAdvancedMode.Name = "_chkAdvancedMode";
            _chkAdvancedMode.Size = new Size(136, 19);
            _chkAdvancedMode.TabIndex = 4;
            _chkAdvancedMode.Text = "Show advanced tools";
            _chkAdvancedMode.UseVisualStyleBackColor = false;
            _chkAdvancedMode.CheckedChanged += chkAdvancedMode_CheckedChanged;
            _lblMainHint.ForeColor = Color.FromArgb(156, 163, 175);
            _lblMainHint.Location = new Point(16, 62);
            _lblMainHint.Name = "_lblMainHint";
            _lblMainHint.Size = new Size(300, 34);
            _lblMainHint.Text = "Developer tools are hidden by default.";
            _cardAdvanced.Controls.Add(lblAdvancedStepTitle);
            _cardAdvanced.Controls.Add(_chkAdvancedMode);
            _cardAdvanced.Controls.Add(_lblMainHint);
            _cardAdvanced.Controls.Add(btnDetectionDiagnostics);
            _cardAdvanced.Controls.Add(btnSampleDetectorTest);
            _cardAdvanced.Controls.Add(btnTrainMlFallback);
            _dashboardSidebar.Controls.Add(_cardProject);
            _dashboardSidebar.Controls.Add(_cardImageSource);
            _dashboardSidebar.Controls.Add(_cardMasks);
            _dashboardSidebar.Controls.Add(_cardAdvanced);

            _dashboardMain.BackColor = Color.FromArgb(15, 23, 42);
            _dashboardMain.Dock = DockStyle.Fill;
            _dashboardMain.Name = "_dashboardMain";
            _dashboardMain.Padding = new Padding(14);
            _dashboardMain.TabIndex = 102;

            _cardEvaluate.BackColor = Color.FromArgb(31, 41, 55);
            _cardEvaluate.Location = new Point(14, 14);
            _cardEvaluate.Name = "_cardEvaluate";
            _cardEvaluate.Size = new Size(612, 160);
            _cardEvaluate.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblEvalStepTitle.AutoSize = true;
            lblEvalStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblEvalStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblEvalStepTitle.Location = new Point(16, 14);
            lblEvalStepTitle.Name = "lblEvalStepTitle";
            lblEvalStepTitle.Text = "3–5  Detection / ROI / Quantification";
            lblSampleType.ForeColor = Color.FromArgb(229, 231, 235);
            lblSampleType.Location = new Point(16, 46);
            cboSampleType.BackColor = Color.FromArgb(15, 23, 42);
            cboSampleType.ForeColor = Color.FromArgb(229, 231, 235);
            cboSampleType.Location = new Point(96, 42);
            cboSampleType.Size = new Size(160, 25);
            lblPresetSelection.ForeColor = Color.FromArgb(229, 231, 235);
            lblPresetSelection.Location = new Point(278, 46);
            cboPresetSelection.BackColor = Color.FromArgb(15, 23, 42);
            cboPresetSelection.ForeColor = Color.FromArgb(229, 231, 235);
            cboPresetSelection.Location = new Point(334, 42);
            cboPresetSelection.Size = new Size(230, 25);
            btnDeletePreset.Location = new Point(574, 41);
            btnDeletePreset.Size = new Size(64, 27);
            lblPresetStatus.ForeColor = Color.FromArgb(156, 163, 175);
            lblPresetStatus.Location = new Point(334, 74);
            lblPresetStatus.Size = new Size(300, 32);
            btnScan.Location = new Point(16, 108);
            btnScan.Size = new Size(145, 34);
            btnScan.Text = "Scan and map";
            btnAnalyzeDelam.Location = new Point(171, 108);
            btnAnalyzeDelam.Size = new Size(154, 34);
            btnAnalyzeDelam.Text = "Analyse delam";
            btnAnalyzeDelam.Enabled = false;
            btnCombine.Location = new Point(16, 74);
            btnCombine.Size = new Size(140, 32);
            btnCombine.Text = "Export PNGs";
            Btnxls.Location = new Point(166, 74);
            Btnxls.Size = new Size(124, 32);
            Btnxls.Text = "Export table";
            addsampleBtn.Location = new Point(574, 108);
            addsampleBtn.Size = new Size(64, 34);
            addsampleBtn.Text = "Preset";
            btnSaveJson.Location = new Point(580, 108);
            btnSaveJson.Size = new Size(58, 34);
            btnSaveJson.Text = "JSON";
            btnSaveJson.Visible = false;
            _cardEvaluate.Controls.Add(lblEvalStepTitle);
            _cardEvaluate.Controls.Add(lblSampleType);
            _cardEvaluate.Controls.Add(cboSampleType);
            _cardEvaluate.Controls.Add(lblPresetSelection);
            _cardEvaluate.Controls.Add(cboPresetSelection);
            _cardEvaluate.Controls.Add(btnDeletePreset);
            _cardEvaluate.Controls.Add(lblPresetStatus);
            _cardEvaluate.Controls.Add(btnScan);
            _cardEvaluate.Controls.Add(btnAnalyzeDelam);
            _cardEvaluate.Controls.Add(addsampleBtn);
            _cardEvaluate.Controls.Add(btnSaveJson);

            _cardResults.BackColor = Color.FromArgb(31, 41, 55);
            _cardResults.Location = new Point(14, 188);
            _cardResults.Name = "_cardResults";
            _cardResults.Size = new Size(612, 470);
            _cardResults.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblResultsStepTitle.AutoSize = true;
            lblResultsStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblResultsStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblResultsStepTitle.Location = new Point(16, 14);
            lblResultsStepTitle.Text = "5  Review samples";
            lblGridStatus.Location = new Point(16, 44);
            lblGridStatus.Size = new Size(260, 24);
            btnSelectAll.Location = new Point(290, 38);
            btnSelectAll.Size = new Size(94, 30);
            btnUnselectAll.Location = new Point(394, 38);
            btnUnselectAll.Size = new Size(104, 30);
            btnReviewCards.Location = new Point(508, 38);
            btnReviewCards.Size = new Size(140, 30);
            btnReviewCards.Text = "Detection review";
            chkShowSelectedCardsOnly.Location = new Point(16, 66);
            chkShowSelectedCardsOnly.Name = "chkShowSelectedCardsOnly";
            chkShowSelectedCardsOnly.Size = new Size(170, 22);
            chkShowSelectedCardsOnly.TabIndex = 112;
            chkShowSelectedCardsOnly.Text = "Show selected only";
            chkShowSelectedCardsOnly.ForeColor = Color.FromArgb(156, 163, 175);
            chkShowSelectedCardsOnly.BackColor = Color.Transparent;
            chkShowSelectedCardsOnly.UseVisualStyleBackColor = false;
            chkShowSelectedCardsOnly.CheckedChanged += chkShowSelectedCardsOnly_CheckedChanged;

            tabMainWorkspace.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabMainWorkspace.Location = new Point(16, 78);
            tabMainWorkspace.Name = "tabMainWorkspace";
            tabMainWorkspace.SelectedIndex = 0;
            tabMainWorkspace.Size = new Size(580, 374);
            tabMainWorkspace.TabIndex = 1200;

            tabSampleCards.BackColor = Color.FromArgb(15, 23, 42);
            tabSampleCards.Location = new Point(4, 24);
            tabSampleCards.Name = "tabSampleCards";
            tabSampleCards.Padding = new Padding(6);
            tabSampleCards.Size = new Size(572, 346);
            tabSampleCards.TabIndex = 0;
            tabSampleCards.Text = "Sample Cards";
            tabSampleCards.UseVisualStyleBackColor = false;

            lblSampleCardsHint.Dock = DockStyle.Top;
            lblSampleCardsHint.ForeColor = Color.FromArgb(156, 163, 175);
            lblSampleCardsHint.Location = new Point(6, 6);
            lblSampleCardsHint.Name = "lblSampleCardsHint";
            lblSampleCardsHint.Size = new Size(560, 30);
            lblSampleCardsHint.TabIndex = 0;
            lblSampleCardsHint.Text = "Cards are the primary review view. Double-click a card or use Detection review for batch ROI verification.";

            flowSampleCards.AutoScroll = true;
            flowSampleCards.BackColor = Color.FromArgb(15, 23, 42);
            flowSampleCards.Dock = DockStyle.Fill;
            flowSampleCards.Location = new Point(6, 36);
            flowSampleCards.Name = "flowSampleCards";
            flowSampleCards.Padding = new Padding(4);
            flowSampleCards.Size = new Size(560, 304);
            flowSampleCards.TabIndex = 1;
            tabSampleCards.Controls.Add(flowSampleCards);
            tabSampleCards.Controls.Add(lblSampleCardsHint);

            tabMappingTable.BackColor = Color.FromArgb(15, 23, 42);
            tabMappingTable.Location = new Point(4, 24);
            tabMappingTable.Name = "tabMappingTable";
            tabMappingTable.Padding = new Padding(6);
            tabMappingTable.Size = new Size(572, 346);
            tabMappingTable.TabIndex = 1;
            tabMappingTable.Text = "Mapping Table";
            tabMappingTable.UseVisualStyleBackColor = false;
            dgvResults.Dock = DockStyle.Fill;
            dgvResults.Location = new Point(6, 6);
            dgvResults.Size = new Size(560, 334);
            dgvResults.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabMappingTable.Controls.Add(dgvResults);

            tabWarnings.BackColor = Color.FromArgb(15, 23, 42);
            tabWarnings.Location = new Point(4, 24);
            tabWarnings.Name = "tabWarnings";
            tabWarnings.Padding = new Padding(6);
            tabWarnings.Size = new Size(572, 346);
            tabWarnings.TabIndex = 2;
            tabWarnings.Text = "Warnings / Logs";
            tabWarnings.UseVisualStyleBackColor = false;
            txtWarningsLog.BackColor = Color.FromArgb(15, 23, 42);
            txtWarningsLog.BorderStyle = BorderStyle.FixedSingle;
            txtWarningsLog.Dock = DockStyle.Fill;
            txtWarningsLog.ForeColor = Color.FromArgb(229, 231, 235);
            txtWarningsLog.Location = new Point(6, 6);
            txtWarningsLog.Multiline = true;
            txtWarningsLog.Name = "txtWarningsLog";
            txtWarningsLog.ReadOnly = true;
            txtWarningsLog.ScrollBars = ScrollBars.Both;
            txtWarningsLog.Size = new Size(560, 334);
            txtWarningsLog.TabIndex = 0;
            txtWarningsLog.Text = "No warnings yet.";
            tabWarnings.Controls.Add(txtWarningsLog);

            tabMainWorkspace.Controls.Add(tabSampleCards);
            tabMainWorkspace.Controls.Add(tabMappingTable);
            tabMainWorkspace.Controls.Add(tabWarnings);
            _lblResultsState.ForeColor = Color.FromArgb(156, 163, 175);
            _lblResultsState.Location = new Point(16, 70);
            _lblResultsState.Name = "_lblResultsState";
            _lblResultsState.Size = new Size(430, 24);
            _lblResultsState.Text = "Run scan and map to populate the sample cards.";
            _lblResultsState.Visible = false;
            _cardResults.Controls.Add(lblResultsStepTitle);
            _cardResults.Controls.Add(lblGridStatus);
            _cardResults.Controls.Add(btnSelectAll);
            _cardResults.Controls.Add(btnUnselectAll);
            _cardResults.Controls.Add(btnReviewCards);
            _cardResults.Controls.Add(chkShowSelectedCardsOnly);
            _cardResults.Controls.Add(tabMainWorkspace);
            _cardResults.Controls.Add(_lblResultsState);

            _cardExport.BackColor = Color.FromArgb(31, 41, 55);
            _cardExport.Location = new Point(14, 672);
            _cardExport.Name = "_cardExport";
            _cardExport.Size = new Size(612, 126);
            _cardExport.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblExportStepTitle.AutoSize = true;
            lblExportStepTitle.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblExportStepTitle.ForeColor = Color.FromArgb(229, 231, 235);
            lblExportStepTitle.Location = new Point(16, 14);
            lblExportStepTitle.Name = "lblExportStepTitle";
            lblExportStepTitle.Text = "7  Export";
            lblOut.Text = "Latest output";
            lblOut.ForeColor = Color.FromArgb(229, 231, 235);
            lblOut.Location = new Point(16, 42);
            txtOutputFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtOutputFolder.ForeColor = Color.FromArgb(229, 231, 235);
            txtOutputFolder.Location = new Point(96, 39);
            txtOutputFolder.Size = new Size(280, 25);
            outLinklabel.LinkColor = Color.FromArgb(34, 211, 238);
            outLinklabel.ForeColor = Color.FromArgb(34, 211, 238);
            outLinklabel.Location = new Point(386, 43);
            outLinklabel.Size = new Size(140, 24);
            btnBrowseOutput.Location = new Point(562, 38);
            btnBrowseOutput.Size = new Size(58, 28);
            btnBrowseOutput.Text = "Info";
            progressBar.Location = new Point(306, 82);
            progressBar.Size = new Size(280, 16);
            progressBar.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _lblExportState.ForeColor = Color.FromArgb(156, 163, 175);
            _lblExportState.Location = new Point(306, 76);
            _lblExportState.Name = "_lblExportState";
            _lblExportState.Size = new Size(280, 24);
            _lblExportState.Text = "No output created yet.";
            _cardExport.Controls.Add(lblExportStepTitle);
            _cardExport.Controls.Add(lblOut);
            _cardExport.Controls.Add(txtOutputFolder);
            _cardExport.Controls.Add(outLinklabel);
            _cardExport.Controls.Add(btnBrowseOutput);
            _cardExport.Controls.Add(btnCombine);
            _cardExport.Controls.Add(Btnxls);
            _cardExport.Controls.Add(progressBar);
            _cardExport.Controls.Add(_lblExportState);

            _dashboardMain.Controls.Add(_cardEvaluate);
            _dashboardMain.Controls.Add(_cardResults);
            _dashboardMain.Controls.Add(_cardExport);

            _dashboardPreview.BackColor = Color.FromArgb(17, 24, 39);
            _dashboardPreview.Dock = DockStyle.Right;
            _dashboardPreview.Name = "_dashboardPreview";
            _dashboardPreview.Padding = new Padding(14);
            _dashboardPreview.Size = new Size(430, 788);
            _dashboardPreview.TabIndex = 103;
            grpPreview.BackColor = Color.FromArgb(31, 41, 55);
            grpPreview.ForeColor = Color.FromArgb(229, 231, 235);
            grpPreview.Location = new Point(14, 14);
            grpPreview.Size = new Size(402, 760);
            grpPreview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grpPreview.Text = "Selected sample preview";
            lblPreviewSample.Location = new Point(16, 44);
            lblPreviewSample.Size = new Size(360, 24);
            lblRawPreview.Text = "Raw";
            lblRawPreview.ForeColor = Color.FromArgb(229, 231, 235);
            lblRawPreview.Location = new Point(16, 78);
            picRawPreview.BackColor = Color.FromArgb(10, 15, 25);
            picRawPreview.Location = new Point(16, 100);
            picRawPreview.Size = new Size(368, 240);
            picRawPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblLabelPreview.Text = "Label / mask preview";
            lblLabelPreview.ForeColor = Color.FromArgb(229, 231, 235);
            lblLabelPreview.Location = new Point(16, 356);
            picLabelPreview.BackColor = Color.FromArgb(10, 15, 25);
            picLabelPreview.Location = new Point(16, 378);
            picLabelPreview.Size = new Size(368, 240);
            picLabelPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            // 
            // _previewActionPanel
            // 
            _previewActionPanel.BackColor = Color.FromArgb(31, 41, 55);
            _previewActionPanel.Dock = DockStyle.Bottom;
            _previewActionPanel.Height = 142;
            _previewActionPanel.Name = "_previewActionPanel";
            _previewActionPanel.Padding = new Padding(16, 8, 16, 10);
            // 
            // chkMaskAvailable
            // 
            chkMaskAvailable.ForeColor = Color.FromArgb(156, 163, 175);
            chkMaskAvailable.Location = new Point(16, 8);
            chkMaskAvailable.Size = new Size(360, 24);
            // 
            // btnOpenRaw
            // 
            btnOpenRaw.Location = new Point(16, 40);
            btnOpenRaw.Size = new Size(112, 32);
            // 
            // btnOpenLabel
            // 
            btnOpenLabel.Location = new Point(140, 40);
            btnOpenLabel.Size = new Size(112, 32);
            // 
            // btnOpenMask
            // 
            btnOpenMask.Location = new Point(264, 40);
            btnOpenMask.Size = new Size(112, 32);
            // 
            // btnReviewSampleRoi
            // 
            btnReviewSampleRoi.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            btnReviewSampleRoi.Location = new Point(16, 80);
            btnReviewSampleRoi.Name = "btnReviewSampleRoi";
            btnReviewSampleRoi.Size = new Size(230, 32);
            btnReviewSampleRoi.TabIndex = 997;
            btnReviewSampleRoi.Text = "Review / adjust sample ROI";
            btnReviewSampleRoi.UseVisualStyleBackColor = true;
            btnReviewSampleRoi.Visible = false;
            btnReviewSampleRoi.Enabled = false;
            btnReviewSampleRoi.Click += btnReviewSampleRoi_Click;
            // 
            // btnAcceptAutoRoi
            // 
            btnAcceptAutoRoi.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            btnAcceptAutoRoi.Location = new Point(256, 80);
            btnAcceptAutoRoi.Name = "btnAcceptAutoRoi";
            btnAcceptAutoRoi.Size = new Size(120, 32);
            btnAcceptAutoRoi.TabIndex = 998;
            btnAcceptAutoRoi.Text = "Keep auto";
            btnAcceptAutoRoi.UseVisualStyleBackColor = true;
            btnAcceptAutoRoi.Visible = false;
            btnAcceptAutoRoi.Enabled = false;
            btnAcceptAutoRoi.Click += btnAcceptAutoRoi_Click;
            // 
            // lblRoiReviewState
            // 
            lblRoiReviewState.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblRoiReviewState.ForeColor = Color.FromArgb(156, 163, 175);
            lblRoiReviewState.Location = new Point(16, 80);
            lblRoiReviewState.Name = "lblRoiReviewState";
            lblRoiReviewState.Size = new Size(360, 18);
            lblRoiReviewState.TabIndex = 996;
            lblRoiReviewState.Text = "ROI review: select a sample row.";
            // 
            // btnAnalyzeImageColor
            // 
            btnAnalyzeImageColor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            btnAnalyzeImageColor.Location = new Point(16, 106);
            btnAnalyzeImageColor.Name = "btnAnalyzeImageColor";
            btnAnalyzeImageColor.Size = new Size(360, 34);
            btnAnalyzeImageColor.TabIndex = 999;
            btnAnalyzeImageColor.Text = "Analyze image (choose color mode)";
            btnAnalyzeImageColor.Enabled = false;
            btnAnalyzeImageColor.UseVisualStyleBackColor = true;
            btnAnalyzeImageColor.Click += btnAnalyzeImageColor_Click;
            _previewActionPanel.Controls.Add(chkMaskAvailable);
            _previewActionPanel.Controls.Add(btnOpenRaw);
            _previewActionPanel.Controls.Add(btnOpenLabel);
            _previewActionPanel.Controls.Add(btnOpenMask);
            _previewActionPanel.Controls.Add(btnReviewSampleRoi);
            _previewActionPanel.Controls.Add(btnAcceptAutoRoi);
            _previewActionPanel.Controls.Add(lblRoiReviewState);
            _previewActionPanel.Controls.Add(btnAnalyzeImageColor);
            grpPreview.Controls.Add(lblPreviewSample);
            grpPreview.Controls.Add(lblRawPreview);
            grpPreview.Controls.Add(picRawPreview);
            grpPreview.Controls.Add(lblLabelPreview);
            grpPreview.Controls.Add(picLabelPreview);
            grpPreview.Controls.Add(_previewActionPanel);
            _dashboardPreview.Controls.Add(grpPreview);

            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(15, 23, 42);
            ClientSize = new Size(1440, 860);
            Controls.Add(_dashboardMain);
            Controls.Add(_dashboardPreview);
            Controls.Add(_dashboardSidebar);
            Controls.Add(workflowPanel);
            Controls.Add(_dashboardHeader);
            ForeColor = Color.FromArgb(229, 231, 235);
            MinimumSize = new Size(1320, 820);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "RF GaN FA Mapper";
            ((System.ComponentModel.ISupportInitialize)dgvResults).EndInit();
            workflowPanel.ResumeLayout(false);
            _previewActionPanel.ResumeLayout(false);
            grpPreview.ResumeLayout(false);
            grpPreview.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)picLabelPreview).EndInit();
            ((System.ComponentModel.ISupportInitialize)picRawPreview).EndInit();
            grpPresetControls.ResumeLayout(false);
            grpPresetControls.PerformLayout();
            tabWarnings.ResumeLayout(false);
            tabWarnings.PerformLayout();
            tabMappingTable.ResumeLayout(false);
            tabSampleCards.ResumeLayout(false);
            tabMainWorkspace.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblDashboardTitle;
        private Label lblDashboardSubtitle;
        private Label lblProjectStepTitle;
        private Label lblImageSourceStepTitle;
        private Label lblMaskStepTitle;
        private Label lblAdvancedStepTitle;
        private Label lblEvalStepTitle;
        private Label lblResultsStepTitle;
        private Label lblExportStepTitle;
        private Button addsampleBtn;
        private Button openWizBtn;

        private System.Windows.Forms.Button btnAnalyzeImageColor;
        private System.Windows.Forms.Panel? _previewActionPanel;
        private System.Windows.Forms.Panel? _dashboardHeader;
        private System.Windows.Forms.Panel? _dashboardSidebar;
        private System.Windows.Forms.Panel? _dashboardMain;
        private System.Windows.Forms.Panel? _dashboardPreview;
        private System.Windows.Forms.Panel? _cardProject;
        private System.Windows.Forms.Panel? _cardImageSource;
        private System.Windows.Forms.Panel? _cardMasks;
        private System.Windows.Forms.Panel? _cardAdvanced;
        private System.Windows.Forms.Panel? _cardEvaluate;
        private System.Windows.Forms.Panel? _cardResults;
        private System.Windows.Forms.Panel? _cardExport;
        private System.Windows.Forms.Label? _lblProjectState;
        private System.Windows.Forms.Label? _lblImageSourceState;
        private System.Windows.Forms.Label? _lblMaskLabelState;
        private System.Windows.Forms.Label? _lblResultsState;
        private System.Windows.Forms.Label? _lblExportState;
        private System.Windows.Forms.Label? _lblMainHint;
        private System.Windows.Forms.CheckBox? _chkAdvancedMode;
        private System.Windows.Forms.TabControl? tabMainWorkspace;
        private System.Windows.Forms.TabPage? tabSampleCards;
        private System.Windows.Forms.TabPage? tabMappingTable;
        private System.Windows.Forms.TabPage? tabWarnings;
        private System.Windows.Forms.FlowLayoutPanel? flowSampleCards;
        private System.Windows.Forms.TextBox? txtWarningsLog;
        private System.Windows.Forms.Label? lblSampleCardsHint;
    }
}