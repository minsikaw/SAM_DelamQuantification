using System;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms
{
    partial class ZgtBatchConvertForm
    {
        private System.ComponentModel.IContainer components = null;

        private Label lblInputFolder;
        private TextBox txtInputFolder;
        private Button btnBrowseInput;
        private Label lblOutputFolder;
        private TextBox txtOutputFolder;
        private Button btnBrowseOutput;
        private CheckBox chkExportAsDetectionSource;
        private CheckBox chkAutoDetectionFromFullWaveform;
        private Button btnFindZgtFiles;
        private CheckedListBox clbZgtFiles;
        private Button btnSelectAll;
        private Button btnSelectNone;
        private Label lblFoundCount;

        private ToolTip toolTip1;
        private Button btnCscanHelp;

        private Label lblCscanMode;
        private ComboBox cmbCscanMode;

        private Label lblGateStart;
        private TrackBar trkGateStart;
        private Label lblGateStartValue;

        private Label lblGateLength;
        private NumericUpDown nudGateLength;
        private Label lblGateEnd;
        private Label lblGateEndValue;
        private CheckBox chkLiveCscanUpdate;

        private DarkGroupBox grpGateSettings;
        private DarkGroupBox grpSubGateExport;
        private CheckBox chkEnableSubGates;
        private RadioButton rbEqualSlices;
        private Label lblEqualSlices;
        private NumericUpDown nudEqualSlices;
        private RadioButton rbSlidingWindow;
        private Label lblSliceWidth;
        private NumericUpDown nudSliceWidth;
        private Label lblSliceStep;
        private NumericUpDown nudSliceStep;
        private CheckBox chkExportFullGate;
        private CheckBox chkExportSubGatePngs;
        private CheckBox chkExportContactSheet;
        private Label lblSubGatePreview;

        private DarkGroupBox grpGifExport;
        private CheckBox chkExportZWindowGif;
        private Label lblGifGateWidth;
        private NumericUpDown nudGifGateWidth;
        private Label lblGifStep;
        private NumericUpDown nudGifStep;
        private Label lblGifDelay;
        private NumericUpDown nudGifDelayMs;
        private CheckBox chkGifIncludeAscanPreview;

        private Button btnGeneratePreview;
        private Button btnExportSelected;

        private PictureBox picCscan;
        private Panel panelAscan;

        private TextBox txtLog;
        private ProgressBar progressBar;

        private Label lblFileInfo;
        private Label lblSelectedPixel;

        private DarkGroupBox grpFiles;
        private DarkGroupBox grpPreview;
        private DarkGroupBox grpAscan;

        private SplitContainer splitMain;
        private SplitContainer splitRightVertical;
        private SplitContainer splitTopPreview;
        private SplitContainer splitBottom;

        private Panel panelFolderBar;
        private Panel workflowPanel;
        private RFGAN.SampleMapper.Forms.WorkflowStepBar workflowStepBar;
        private Label lblWorkflowInstruction;
        private Panel panelTopControls;
        private Panel panelFileButtons;
        private Panel panelTrayMapHost;

        private TabControl tabSettings;
        private TabPage tabGateSettings;
        private TabPage tabSubGateSettings;
        private TabPage tabGifSettings;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            toolTip1 = new ToolTip(components);
            lblInputFolder = new Label();
            txtInputFolder = new TextBox();
            btnBrowseInput = new Button();
            lblOutputFolder = new Label();
            txtOutputFolder = new TextBox();
            btnBrowseOutput = new Button();
            chkExportAsDetectionSource = new CheckBox();
            chkAutoDetectionFromFullWaveform = new CheckBox();
            btnFindZgtFiles = new Button();
            clbZgtFiles = new CheckedListBox();
            btnSelectAll = new Button();
            btnSelectNone = new Button();
            lblFoundCount = new Label();
            lblCscanMode = new Label();
            cmbCscanMode = new ComboBox();
            btnCscanHelp = new Button();
            lblGateStart = new Label();
            trkGateStart = new TrackBar();
            lblGateStartValue = new Label();
            lblGateLength = new Label();
            nudGateLength = new NumericUpDown();
            lblGateEnd = new Label();
            lblGateEndValue = new Label();
            chkLiveCscanUpdate = new CheckBox();
            grpGateSettings = new DarkGroupBox();
            btnGeneratePreview = new Button();
            lblFileInfo = new Label();
            lblSelectedPixel = new Label();
            grpSubGateExport = new DarkGroupBox();
            chkEnableSubGates = new CheckBox();
            rbEqualSlices = new RadioButton();
            lblEqualSlices = new Label();
            nudEqualSlices = new NumericUpDown();
            rbSlidingWindow = new RadioButton();
            lblSliceWidth = new Label();
            nudSliceWidth = new NumericUpDown();
            lblSliceStep = new Label();
            nudSliceStep = new NumericUpDown();
            chkExportFullGate = new CheckBox();
            chkExportSubGatePngs = new CheckBox();
            chkExportContactSheet = new CheckBox();
            lblSubGatePreview = new Label();
            grpGifExport = new DarkGroupBox();
            chkExportZWindowGif = new CheckBox();
            lblGifGateWidth = new Label();
            nudGifGateWidth = new NumericUpDown();
            lblGifStep = new Label();
            nudGifStep = new NumericUpDown();
            lblGifDelay = new Label();
            nudGifDelayMs = new NumericUpDown();
            chkGifIncludeAscanPreview = new CheckBox();
            btnExportSelected = new Button();
            picCscan = new PictureBox();
            panelAscan = new Panel();
            txtLog = new TextBox();
            progressBar = new ProgressBar();
            grpFiles = new DarkGroupBox();
            grpMask = new DarkGroupBox();
            picMask = new PictureBox();
            panelTrayMapHost = new Panel();
            panelFileButtons = new Panel();
            grpPreview = new DarkGroupBox();
            panelTopControls = new Panel();
            tabSettings = new TabControl();
            tabGateSettings = new TabPage();
            tabSubGateSettings = new TabPage();
            tabGifSettings = new TabPage();
            grpAscan = new DarkGroupBox();
            splitMain = new SplitContainer();
            splitRightVertical = new SplitContainer();
            splitTopPreview = new SplitContainer();
            splitBottom = new SplitContainer();
            panelFolderBar = new Panel();
            workflowPanel = new Panel();
            workflowStepBar = new RFGAN.SampleMapper.Forms.WorkflowStepBar();
            lblWorkflowInstruction = new Label();
            ((System.ComponentModel.ISupportInitialize)trkGateStart).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudGateLength).BeginInit();
            grpGateSettings.SuspendLayout();
            grpSubGateExport.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudEqualSlices).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudSliceWidth).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudSliceStep).BeginInit();
            grpGifExport.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudGifGateWidth).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudGifStep).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudGifDelayMs).BeginInit();
            ((System.ComponentModel.ISupportInitialize)picCscan).BeginInit();
            grpFiles.SuspendLayout();
            grpMask.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picMask).BeginInit();
            panelTrayMapHost.SuspendLayout();
            panelFileButtons.SuspendLayout();
            grpPreview.SuspendLayout();
            panelTopControls.SuspendLayout();
            tabSettings.SuspendLayout();
            tabGateSettings.SuspendLayout();
            tabSubGateSettings.SuspendLayout();
            tabGifSettings.SuspendLayout();
            grpAscan.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitRightVertical).BeginInit();
            splitRightVertical.Panel1.SuspendLayout();
            splitRightVertical.Panel2.SuspendLayout();
            splitRightVertical.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitTopPreview).BeginInit();
            splitTopPreview.Panel2.SuspendLayout();
            splitTopPreview.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitBottom).BeginInit();
            splitBottom.Panel1.SuspendLayout();
            splitBottom.SuspendLayout();
            panelFolderBar.SuspendLayout();
            workflowPanel.SuspendLayout();
            SuspendLayout();
            // 
            // lblInputFolder
            // 
            lblInputFolder.AutoSize = true;
            lblInputFolder.Location = new Point(12, 14);
            lblInputFolder.Name = "lblInputFolder";
            lblInputFolder.Size = new Size(69, 15);
            lblInputFolder.TabIndex = 0;
            lblInputFolder.Text = "Input folder";
            // 
            // txtInputFolder
            // 
            txtInputFolder.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtInputFolder.Location = new Point(101, 11);
            txtInputFolder.Name = "txtInputFolder";
            txtInputFolder.Size = new Size(1150, 23);
            txtInputFolder.TabIndex = 1;
            // 
            // btnBrowseInput
            // 
            btnBrowseInput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseInput.Location = new Point(1259, 10);
            btnBrowseInput.Name = "btnBrowseInput";
            btnBrowseInput.Size = new Size(82, 25);
            btnBrowseInput.TabIndex = 2;
            btnBrowseInput.Text = "Browse";
            btnBrowseInput.UseVisualStyleBackColor = true;
            btnBrowseInput.Click += btnBrowseInput_Click;
            // 
            // lblOutputFolder
            // 
            lblOutputFolder.AutoSize = true;
            lblOutputFolder.Location = new Point(12, 47);
            lblOutputFolder.Name = "lblOutputFolder";
            lblOutputFolder.Size = new Size(79, 15);
            lblOutputFolder.TabIndex = 3;
            lblOutputFolder.Text = "Output folder";
            // 
            // txtOutputFolder
            // 
            txtOutputFolder.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtOutputFolder.Location = new Point(101, 44);
            txtOutputFolder.Name = "txtOutputFolder";
            txtOutputFolder.Size = new Size(1150, 23);
            txtOutputFolder.TabIndex = 4;
            txtOutputFolder.TextChanged += txtOutputFolder_TextChanged;
            // 
            // btnBrowseOutput
            // 
            btnBrowseOutput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseOutput.Location = new Point(1259, 43);
            btnBrowseOutput.Name = "btnBrowseOutput";
            btnBrowseOutput.Size = new Size(82, 25);
            btnBrowseOutput.TabIndex = 5;
            btnBrowseOutput.Text = "Browse";
            btnBrowseOutput.UseVisualStyleBackColor = true;
            btnBrowseOutput.Click += btnBrowseOutput_Click;
            // 
            // chkExportAsDetectionSource
            // 
            chkExportAsDetectionSource.AutoSize = true;
            chkExportAsDetectionSource.Location = new Point(101, 72);
            chkExportAsDetectionSource.Name = "chkExportAsDetectionSource";
            chkExportAsDetectionSource.Size = new Size(278, 19);
            chkExportAsDetectionSource.TabIndex = 6;
            chkExportAsDetectionSource.Text = "Export as detection-optimized C-scan source";
            chkExportAsDetectionSource.UseVisualStyleBackColor = true;
            chkExportAsDetectionSource.CheckedChanged += chkExportAsDetectionSource_CheckedChanged;
            // 
            // chkAutoDetectionFromFullWaveform
            // 
            chkAutoDetectionFromFullWaveform.AutoSize = true;
            chkAutoDetectionFromFullWaveform.Checked = true;
            chkAutoDetectionFromFullWaveform.CheckState = CheckState.Checked;
            chkAutoDetectionFromFullWaveform.Location = new Point(400, 72);
            chkAutoDetectionFromFullWaveform.Name = "chkAutoDetectionFromFullWaveform";
            chkAutoDetectionFromFullWaveform.Size = new Size(390, 19);
            chkAutoDetectionFromFullWaveform.TabIndex = 7;
            chkAutoDetectionFromFullWaveform.Text = "Auto: full-waveform PeakToPeak vs AbsPeak, choose best";
            chkAutoDetectionFromFullWaveform.UseVisualStyleBackColor = true;
            // 
            // btnFindZgtFiles
            // 
            btnFindZgtFiles.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnFindZgtFiles.Location = new Point(1356, 10);
            btnFindZgtFiles.Name = "btnFindZgtFiles";
            btnFindZgtFiles.Size = new Size(132, 58);
            btnFindZgtFiles.TabIndex = 6;
            btnFindZgtFiles.Text = "Find ZGT files";
            btnFindZgtFiles.UseVisualStyleBackColor = true;
            btnFindZgtFiles.Click += btnFindZgtFiles_Click;
            // 
            // clbZgtFiles
            // 
            clbZgtFiles.CheckOnClick = true;
            clbZgtFiles.Dock = DockStyle.Fill;
            clbZgtFiles.FormattingEnabled = true;
            clbZgtFiles.Location = new Point(4, 4);
            clbZgtFiles.Name = "clbZgtFiles";
            clbZgtFiles.Size = new Size(431, 142);
            clbZgtFiles.TabIndex = 1;
            clbZgtFiles.ItemCheck += clbZgtFiles_ItemCheck;
            clbZgtFiles.SelectedIndexChanged += clbZgtFiles_SelectedIndexChanged;
            // 
            // btnSelectAll
            // 
            btnSelectAll.Location = new Point(0, 3);
            btnSelectAll.Name = "btnSelectAll";
            btnSelectAll.Size = new Size(96, 25);
            btnSelectAll.TabIndex = 0;
            btnSelectAll.Text = "Select all";
            btnSelectAll.UseVisualStyleBackColor = true;
            btnSelectAll.Click += btnSelectAll_Click;
            // 
            // btnSelectNone
            // 
            btnSelectNone.Location = new Point(102, 3);
            btnSelectNone.Name = "btnSelectNone";
            btnSelectNone.Size = new Size(96, 25);
            btnSelectNone.TabIndex = 1;
            btnSelectNone.Text = "Select none";
            btnSelectNone.UseVisualStyleBackColor = true;
            btnSelectNone.Click += btnSelectNone_Click;
            // 
            // lblFoundCount
            // 
            lblFoundCount.AutoSize = true;
            lblFoundCount.Location = new Point(2, 39);
            lblFoundCount.Name = "lblFoundCount";
            lblFoundCount.Size = new Size(133, 15);
            lblFoundCount.TabIndex = 2;
            lblFoundCount.Text = "No ZGT files loaded yet.";
            // 
            // lblCscanMode
            // 
            lblCscanMode.AutoSize = true;
            lblCscanMode.Location = new Point(10, 28);
            lblCscanMode.Name = "lblCscanMode";
            lblCscanMode.Size = new Size(78, 15);
            lblCscanMode.TabIndex = 0;
            lblCscanMode.Text = "C-scan mode";
            // 
            // cmbCscanMode
            // 
            cmbCscanMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCscanMode.FormattingEnabled = true;
            cmbCscanMode.Location = new Point(100, 24);
            cmbCscanMode.Name = "cmbCscanMode";
            cmbCscanMode.Size = new Size(150, 23);
            cmbCscanMode.TabIndex = 1;
            // 
            // btnCscanHelp
            // 
            btnCscanHelp.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            btnCscanHelp.Location = new Point(257, 24);
            btnCscanHelp.Name = "btnCscanHelp";
            btnCscanHelp.Size = new Size(28, 25);
            btnCscanHelp.TabIndex = 20;
            btnCscanHelp.Text = "?";
            btnCscanHelp.UseVisualStyleBackColor = true;
            btnCscanHelp.Click += btnCscanHelp_Click;
            // 
            // lblGateStart
            // 
            lblGateStart.AutoSize = true;
            lblGateStart.Location = new Point(10, 61);
            lblGateStart.Name = "lblGateStart";
            lblGateStart.Size = new Size(64, 15);
            lblGateStart.TabIndex = 2;
            lblGateStart.Text = "XGate start";
            // 
            // trkGateStart
            // 
            trkGateStart.Location = new Point(75, 55);
            trkGateStart.Name = "trkGateStart";
            trkGateStart.Size = new Size(180, 45);
            trkGateStart.TabIndex = 3;
            trkGateStart.Scroll += trkGateStart_Scroll;
            // 
            // lblGateStartValue
            // 
            lblGateStartValue.AutoSize = true;
            lblGateStartValue.Location = new Point(262, 61);
            lblGateStartValue.Name = "lblGateStartValue";
            lblGateStartValue.Size = new Size(13, 15);
            lblGateStartValue.TabIndex = 4;
            lblGateStartValue.Text = "0";
            // 
            // lblGateLength
            // 
            lblGateLength.AutoSize = true;
            lblGateLength.Location = new Point(10, 103);
            lblGateLength.Name = "lblGateLength";
            lblGateLength.Size = new Size(75, 15);
            lblGateLength.TabIndex = 5;
            lblGateLength.Text = "XGate length";
            // 
            // nudGateLength
            // 
            nudGateLength.Location = new Point(100, 100);
            nudGateLength.Name = "nudGateLength";
            nudGateLength.Size = new Size(80, 23);
            nudGateLength.TabIndex = 6;
            nudGateLength.ValueChanged += nudGateLength_ValueChanged;
            // 
            // lblGateEnd
            // 
            lblGateEnd.AutoSize = true;
            lblGateEnd.Location = new Point(191, 103);
            lblGateEnd.Name = "lblGateEnd";
            lblGateEnd.Size = new Size(27, 15);
            lblGateEnd.TabIndex = 7;
            lblGateEnd.Text = "End";
            // 
            // lblGateEndValue
            // 
            lblGateEndValue.AutoSize = true;
            lblGateEndValue.Location = new Point(224, 103);
            lblGateEndValue.Name = "lblGateEndValue";
            lblGateEndValue.Size = new Size(13, 15);
            lblGateEndValue.TabIndex = 8;
            lblGateEndValue.Text = "0";
            // 
            // chkLiveCscanUpdate
            // 
            chkLiveCscanUpdate.AutoSize = true;
            chkLiveCscanUpdate.Location = new Point(100, 132);
            chkLiveCscanUpdate.Name = "chkLiveCscanUpdate";
            chkLiveCscanUpdate.Size = new Size(127, 19);
            chkLiveCscanUpdate.TabIndex = 9;
            chkLiveCscanUpdate.Text = "Live C-scan update";
            chkLiveCscanUpdate.UseVisualStyleBackColor = true;
            chkLiveCscanUpdate.CheckedChanged += chkLiveCscanUpdate_CheckedChanged;
            // 
            // grpGateSettings
            // 
            grpGateSettings.Controls.Add(lblCscanMode);
            grpGateSettings.Controls.Add(cmbCscanMode);
            grpGateSettings.Controls.Add(btnCscanHelp);
            grpGateSettings.Controls.Add(lblGateStart);
            grpGateSettings.Controls.Add(trkGateStart);
            grpGateSettings.Controls.Add(lblGateStartValue);
            grpGateSettings.Controls.Add(lblGateLength);
            grpGateSettings.Controls.Add(nudGateLength);
            grpGateSettings.Controls.Add(lblGateEnd);
            grpGateSettings.Controls.Add(lblGateEndValue);
            grpGateSettings.Controls.Add(chkLiveCscanUpdate);
            grpGateSettings.Controls.Add(btnGeneratePreview);
            grpGateSettings.Controls.Add(lblFileInfo);
            grpGateSettings.Controls.Add(lblSelectedPixel);
            grpGateSettings.Dock = DockStyle.Fill;
            grpGateSettings.Location = new Point(4, 4);
            grpGateSettings.Name = "grpGateSettings";
            grpGateSettings.Size = new Size(1280, 174);
            grpGateSettings.TabIndex = 0;
            grpGateSettings.TabStop = false;
            grpGateSettings.Text = "XGate and preview";
            // 
            // btnGeneratePreview
            // 
            btnGeneratePreview.Location = new Point(562, 20);
            btnGeneratePreview.Name = "btnGeneratePreview";
            btnGeneratePreview.Size = new Size(250, 27);
            btnGeneratePreview.TabIndex = 10;
            btnGeneratePreview.Text = "Generate C-scan preview";
            btnGeneratePreview.UseVisualStyleBackColor = true;
            btnGeneratePreview.Click += btnGeneratePreview_Click;
            // 
            // lblFileInfo
            // 
            lblFileInfo.AutoEllipsis = true;
            lblFileInfo.Location = new Point(297, 20);
            lblFileInfo.Name = "lblFileInfo";
            lblFileInfo.Size = new Size(250, 36);
            lblFileInfo.TabIndex = 11;
            lblFileInfo.Text = "No file selected yet.";
            // 
            // lblSelectedPixel
            // 
            lblSelectedPixel.AutoEllipsis = true;
            lblSelectedPixel.Location = new Point(297, 82);
            lblSelectedPixel.Name = "lblSelectedPixel";
            lblSelectedPixel.Size = new Size(250, 36);
            lblSelectedPixel.TabIndex = 12;
            lblSelectedPixel.Text = "Selected pixel: none";
            // 
            // grpSubGateExport
            // 
            grpSubGateExport.Controls.Add(chkEnableSubGates);
            grpSubGateExport.Controls.Add(rbEqualSlices);
            grpSubGateExport.Controls.Add(lblEqualSlices);
            grpSubGateExport.Controls.Add(nudEqualSlices);
            grpSubGateExport.Controls.Add(rbSlidingWindow);
            grpSubGateExport.Controls.Add(lblSliceWidth);
            grpSubGateExport.Controls.Add(nudSliceWidth);
            grpSubGateExport.Controls.Add(lblSliceStep);
            grpSubGateExport.Controls.Add(nudSliceStep);
            grpSubGateExport.Controls.Add(chkExportFullGate);
            grpSubGateExport.Controls.Add(chkExportSubGatePngs);
            grpSubGateExport.Controls.Add(chkExportContactSheet);
            grpSubGateExport.Controls.Add(lblSubGatePreview);
            grpSubGateExport.Dock = DockStyle.Fill;
            grpSubGateExport.Location = new Point(4, 4);
            grpSubGateExport.Name = "grpSubGateExport";
            grpSubGateExport.Size = new Size(818, 174);
            grpSubGateExport.TabIndex = 1;
            grpSubGateExport.TabStop = false;
            grpSubGateExport.Text = "XGate slicing";
            // 
            // chkEnableSubGates
            // 
            chkEnableSubGates.AutoSize = true;
            chkEnableSubGates.Location = new Point(10, 24);
            chkEnableSubGates.Name = "chkEnableSubGates";
            chkEnableSubGates.Size = new Size(132, 19);
            chkEnableSubGates.TabIndex = 0;
            chkEnableSubGates.Text = "Enable XGate slicing";
            chkEnableSubGates.UseVisualStyleBackColor = true;
            chkEnableSubGates.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // rbEqualSlices
            // 
            rbEqualSlices.AutoSize = true;
            rbEqualSlices.Checked = true;
            rbEqualSlices.Location = new Point(12, 52);
            rbEqualSlices.Name = "rbEqualSlices";
            rbEqualSlices.Size = new Size(93, 19);
            rbEqualSlices.TabIndex = 1;
            rbEqualSlices.TabStop = true;
            rbEqualSlices.Text = "Equal XGates";
            rbEqualSlices.UseVisualStyleBackColor = true;
            rbEqualSlices.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // lblEqualSlices
            // 
            lblEqualSlices.AutoSize = true;
            lblEqualSlices.Location = new Point(110, 54);
            lblEqualSlices.Name = "lblEqualSlices";
            lblEqualSlices.Size = new Size(40, 15);
            lblEqualSlices.TabIndex = 2;
            lblEqualSlices.Text = "Count";
            // 
            // nudEqualSlices
            // 
            nudEqualSlices.Location = new Point(154, 51);
            nudEqualSlices.Name = "nudEqualSlices";
            nudEqualSlices.Size = new Size(58, 23);
            nudEqualSlices.TabIndex = 3;
            nudEqualSlices.ValueChanged += SubGateUi_ValueChanged;
            // 
            // rbSlidingWindow
            // 
            rbSlidingWindow.AutoSize = true;
            rbSlidingWindow.Location = new Point(12, 80);
            rbSlidingWindow.Name = "rbSlidingWindow";
            rbSlidingWindow.Size = new Size(106, 19);
            rbSlidingWindow.TabIndex = 4;
            rbSlidingWindow.Text = "Sliding window";
            rbSlidingWindow.UseVisualStyleBackColor = true;
            rbSlidingWindow.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // lblSliceWidth
            // 
            lblSliceWidth.AutoSize = true;
            lblSliceWidth.Location = new Point(124, 82);
            lblSliceWidth.Name = "lblSliceWidth";
            lblSliceWidth.Size = new Size(39, 15);
            lblSliceWidth.TabIndex = 5;
            lblSliceWidth.Text = "Width";
            // 
            // nudSliceWidth
            // 
            nudSliceWidth.Location = new Point(169, 79);
            nudSliceWidth.Name = "nudSliceWidth";
            nudSliceWidth.Size = new Size(58, 23);
            nudSliceWidth.TabIndex = 6;
            nudSliceWidth.ValueChanged += SubGateUi_ValueChanged;
            // 
            // lblSliceStep
            // 
            lblSliceStep.AutoSize = true;
            lblSliceStep.Location = new Point(236, 82);
            lblSliceStep.Name = "lblSliceStep";
            lblSliceStep.Size = new Size(30, 15);
            lblSliceStep.TabIndex = 7;
            lblSliceStep.Text = "Step";
            // 
            // nudSliceStep
            // 
            nudSliceStep.Location = new Point(271, 79);
            nudSliceStep.Name = "nudSliceStep";
            nudSliceStep.Size = new Size(58, 23);
            nudSliceStep.TabIndex = 8;
            nudSliceStep.ValueChanged += SubGateUi_ValueChanged;
            // 
            // chkExportFullGate
            // 
            chkExportFullGate.AutoSize = true;
            chkExportFullGate.Checked = true;
            chkExportFullGate.CheckState = CheckState.Checked;
            chkExportFullGate.Location = new Point(12, 113);
            chkExportFullGate.Name = "chkExportFullGate";
            chkExportFullGate.Size = new Size(140, 19);
            chkExportFullGate.TabIndex = 9;
            chkExportFullGate.Text = "Export full XGate PNG";
            chkExportFullGate.UseVisualStyleBackColor = true;
            chkExportFullGate.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // chkExportSubGatePngs
            // 
            chkExportSubGatePngs.AutoSize = true;
            chkExportSubGatePngs.Checked = true;
            chkExportSubGatePngs.CheckState = CheckState.Checked;
            chkExportSubGatePngs.Location = new Point(12, 137);
            chkExportSubGatePngs.Name = "chkExportSubGatePngs";
            chkExportSubGatePngs.Size = new Size(144, 19);
            chkExportSubGatePngs.TabIndex = 10;
            chkExportSubGatePngs.Text = "Export XGate PNG files";
            chkExportSubGatePngs.UseVisualStyleBackColor = true;
            chkExportSubGatePngs.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // chkExportContactSheet
            // 
            chkExportContactSheet.AutoSize = true;
            chkExportContactSheet.Checked = true;
            chkExportContactSheet.CheckState = CheckState.Checked;
            chkExportContactSheet.Location = new Point(12, 161);
            chkExportContactSheet.Name = "chkExportContactSheet";
            chkExportContactSheet.Size = new Size(135, 19);
            chkExportContactSheet.TabIndex = 11;
            chkExportContactSheet.Text = "Export contact-sheet";
            chkExportContactSheet.UseVisualStyleBackColor = true;
            chkExportContactSheet.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // lblSubGatePreview
            // 
            lblSubGatePreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblSubGatePreview.AutoEllipsis = true;
            lblSubGatePreview.Location = new Point(300, 24);
            lblSubGatePreview.Name = "lblSubGatePreview";
            lblSubGatePreview.Size = new Size(492, 135);
            lblSubGatePreview.TabIndex = 12;
            lblSubGatePreview.Text = "Preview: load a ZGT file to see XGate ranges.";
            // 
            // grpGifExport
            // 
            grpGifExport.Controls.Add(chkExportZWindowGif);
            grpGifExport.Controls.Add(lblGifGateWidth);
            grpGifExport.Controls.Add(nudGifGateWidth);
            grpGifExport.Controls.Add(lblGifStep);
            grpGifExport.Controls.Add(nudGifStep);
            grpGifExport.Controls.Add(lblGifDelay);
            grpGifExport.Controls.Add(nudGifDelayMs);
            grpGifExport.Controls.Add(chkGifIncludeAscanPreview);
            grpGifExport.Dock = DockStyle.Fill;
            grpGifExport.Location = new Point(4, 4);
            grpGifExport.Name = "grpGifExport";
            grpGifExport.Size = new Size(818, 174);
            grpGifExport.TabIndex = 2;
            grpGifExport.TabStop = false;
            grpGifExport.Text = "Z-window GIF";
            // 
            // chkExportZWindowGif
            // 
            chkExportZWindowGif.AutoSize = true;
            chkExportZWindowGif.Location = new Point(12, 24);
            chkExportZWindowGif.Name = "chkExportZWindowGif";
            chkExportZWindowGif.Size = new Size(136, 19);
            chkExportZWindowGif.TabIndex = 0;
            chkExportZWindowGif.Text = "Export Z-window GIF";
            chkExportZWindowGif.UseVisualStyleBackColor = true;
            chkExportZWindowGif.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // lblGifGateWidth
            // 
            lblGifGateWidth.AutoSize = true;
            lblGifGateWidth.Location = new Point(12, 56);
            lblGifGateWidth.Name = "lblGifGateWidth";
            lblGifGateWidth.Size = new Size(39, 15);
            lblGifGateWidth.TabIndex = 1;
            lblGifGateWidth.Text = "Width";
            // 
            // nudGifGateWidth
            // 
            nudGifGateWidth.Location = new Point(88, 53);
            nudGifGateWidth.Name = "nudGifGateWidth";
            nudGifGateWidth.Size = new Size(78, 23);
            nudGifGateWidth.TabIndex = 2;
            nudGifGateWidth.ValueChanged += SubGateUi_ValueChanged;
            // 
            // lblGifStep
            // 
            lblGifStep.AutoSize = true;
            lblGifStep.Location = new Point(12, 88);
            lblGifStep.Name = "lblGifStep";
            lblGifStep.Size = new Size(30, 15);
            lblGifStep.TabIndex = 3;
            lblGifStep.Text = "Step";
            // 
            // nudGifStep
            // 
            nudGifStep.Location = new Point(88, 85);
            nudGifStep.Name = "nudGifStep";
            nudGifStep.Size = new Size(78, 23);
            nudGifStep.TabIndex = 4;
            nudGifStep.ValueChanged += SubGateUi_ValueChanged;
            // 
            // lblGifDelay
            // 
            lblGifDelay.AutoSize = true;
            lblGifDelay.Location = new Point(12, 120);
            lblGifDelay.Name = "lblGifDelay";
            lblGifDelay.Size = new Size(63, 15);
            lblGifDelay.TabIndex = 5;
            lblGifDelay.Text = "Delay (ms)";
            // 
            // nudGifDelayMs
            // 
            nudGifDelayMs.Location = new Point(88, 117);
            nudGifDelayMs.Name = "nudGifDelayMs";
            nudGifDelayMs.Size = new Size(78, 23);
            nudGifDelayMs.TabIndex = 6;
            nudGifDelayMs.ValueChanged += SubGateUi_ValueChanged;
            // 
            // chkGifIncludeAscanPreview
            // 
            chkGifIncludeAscanPreview.AutoSize = true;
            chkGifIncludeAscanPreview.Checked = true;
            chkGifIncludeAscanPreview.CheckState = CheckState.Checked;
            chkGifIncludeAscanPreview.Location = new Point(208, 24);
            chkGifIncludeAscanPreview.Name = "chkGifIncludeAscanPreview";
            chkGifIncludeAscanPreview.Size = new Size(239, 19);
            chkGifIncludeAscanPreview.TabIndex = 7;
            chkGifIncludeAscanPreview.Text = "Add A-scan XGate preview to GIF frames";
            chkGifIncludeAscanPreview.UseVisualStyleBackColor = true;
            chkGifIncludeAscanPreview.CheckedChanged += SubGateUi_ValueChanged;
            // 
            // btnExportSelected
            // 
            btnExportSelected.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExportSelected.Location = new Point(1503, 41);
            btnExportSelected.Name = "btnExportSelected";
            btnExportSelected.Size = new Size(260, 28);
            btnExportSelected.TabIndex = 8;
            btnExportSelected.Text = "Export selected positions";
            btnExportSelected.UseVisualStyleBackColor = true;
            btnExportSelected.Click += btnExportSelected_Click;
            // 
            // picCscan
            // 
            picCscan.Dock = DockStyle.Fill;
            picCscan.Location = new Point(6, 240);
            picCscan.Name = "picCscan";
            picCscan.Size = new Size(1304, 396);
            picCscan.SizeMode = PictureBoxSizeMode.Zoom;
            picCscan.TabIndex = 1;
            picCscan.TabStop = false;
            // 
            // panelAscan
            // 
            panelAscan.Dock = DockStyle.Fill;
            panelAscan.Location = new Point(10, 30);
            panelAscan.Name = "panelAscan";
            panelAscan.Size = new Size(1304, 236);
            panelAscan.TabIndex = 0;
            panelAscan.Paint += panelAscan_Paint;
            panelAscan.MouseDown += panelAscan_MouseDown;
            panelAscan.MouseMove += panelAscan_MouseMove;
            panelAscan.MouseUp += panelAscan_MouseUp;
            // 
            // txtLog
            // 
            txtLog.Location = new Point(0, 799);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(449, 138);
            txtLog.TabIndex = 2;
            // 
            // progressBar
            // 
            progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            progressBar.Location = new Point(1503, 10);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(260, 23);
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.TabIndex = 7;
            progressBar.Visible = false;
            // 
            // grpFiles
            // 
            grpFiles.Controls.Add(grpMask);
            grpFiles.Controls.Add(txtLog);
            grpFiles.Controls.Add(panelTrayMapHost);
            grpFiles.Controls.Add(panelFileButtons);
            grpFiles.Dock = DockStyle.Fill;
            grpFiles.Location = new Point(0, 0);
            grpFiles.Name = "grpFiles";
            grpFiles.Padding = new Padding(12, 30, 12, 12);
            grpFiles.Size = new Size(457, 949);
            grpFiles.TabIndex = 0;
            grpFiles.TabStop = false;
            grpFiles.Text = "1. ZGT tray positions";
            // 
            // grpMask
            // 
            grpMask.Controls.Add(picMask);
            grpMask.Location = new Point(11, 254);
            grpMask.Name = "grpMask";
            grpMask.Padding = new Padding(10, 30, 10, 10);
            grpMask.Size = new Size(433, 539);
            grpMask.TabIndex = 3;
            grpMask.TabStop = false;
            grpMask.Text = "2. Valid-pixel map / click a pixel";
            // 
            // picMask
            // 
            picMask.Dock = DockStyle.Fill;
            picMask.Location = new Point(10, 30);
            picMask.Name = "picMask";
            picMask.Size = new Size(413, 499);
            picMask.SizeMode = PictureBoxSizeMode.Zoom;
            picMask.TabIndex = 0;
            picMask.TabStop = false;
            picMask.Paint += picMask_Paint;
            picMask.MouseClick += picMask_MouseClick;
            // 
            // panelTrayMapHost
            // 
            panelTrayMapHost.BorderStyle = BorderStyle.FixedSingle;
            panelTrayMapHost.Controls.Add(clbZgtFiles);
            panelTrayMapHost.Dock = DockStyle.Top;
            panelTrayMapHost.Location = new Point(8, 92);
            panelTrayMapHost.Name = "panelTrayMapHost";
            panelTrayMapHost.Padding = new Padding(4);
            panelTrayMapHost.Size = new Size(441, 152);
            panelTrayMapHost.TabIndex = 1;
            // 
            // panelFileButtons
            // 
            panelFileButtons.Controls.Add(btnSelectAll);
            panelFileButtons.Controls.Add(btnSelectNone);
            panelFileButtons.Controls.Add(lblFoundCount);
            panelFileButtons.Dock = DockStyle.Top;
            panelFileButtons.Location = new Point(8, 24);
            panelFileButtons.Name = "panelFileButtons";
            panelFileButtons.Size = new Size(441, 68);
            panelFileButtons.TabIndex = 0;
            // 
            // grpPreview
            // 
            grpPreview.Controls.Add(picCscan);
            grpPreview.Controls.Add(panelTopControls);
            grpPreview.Dock = DockStyle.Fill;
            grpPreview.Location = new Point(0, 0);
            grpPreview.Name = "grpPreview";
            grpPreview.Padding = new Padding(10, 30, 10, 10);
            grpPreview.Size = new Size(1316, 642);
            grpPreview.TabIndex = 0;
            grpPreview.TabStop = false;
            grpPreview.Text = "3. C-scan preview and export settings";
            // 
            // panelTopControls
            // 
            panelTopControls.Controls.Add(tabSettings);
            panelTopControls.Dock = DockStyle.Top;
            panelTopControls.Location = new Point(10, 30);
            panelTopControls.Name = "panelTopControls";
            panelTopControls.Padding = new Padding(4);
            panelTopControls.Size = new Size(1304, 218);
            panelTopControls.TabIndex = 0;
            // 
            // tabSettings
            // 
            tabSettings.Controls.Add(tabGateSettings);
            tabSettings.Controls.Add(tabSubGateSettings);
            tabSettings.Controls.Add(tabGifSettings);
            tabSettings.Dock = DockStyle.Fill;
            tabSettings.Location = new Point(4, 4);
            tabSettings.Name = "tabSettings";
            tabSettings.SelectedIndex = 0;
            tabSettings.Size = new Size(1296, 210);
            tabSettings.TabIndex = 0;
            // 
            // tabGateSettings
            // 
            tabGateSettings.Controls.Add(grpGateSettings);
            tabGateSettings.Location = new Point(4, 24);
            tabGateSettings.Name = "tabGateSettings";
            tabGateSettings.Padding = new Padding(4);
            tabGateSettings.Size = new Size(1288, 182);
            tabGateSettings.TabIndex = 0;
            tabGateSettings.Text = "XGate / preview";
            tabGateSettings.UseVisualStyleBackColor = false;
            // 
            // tabSubGateSettings
            // 
            tabSubGateSettings.Controls.Add(grpSubGateExport);
            tabSubGateSettings.Location = new Point(4, 24);
            tabSubGateSettings.Name = "tabSubGateSettings";
            tabSubGateSettings.Padding = new Padding(4);
            tabSubGateSettings.Size = new Size(826, 182);
            tabSubGateSettings.TabIndex = 1;
            tabSubGateSettings.Text = "XGate slices";
            tabSubGateSettings.UseVisualStyleBackColor = false;
            // 
            // tabGifSettings
            // 
            tabGifSettings.Controls.Add(grpGifExport);
            tabGifSettings.Location = new Point(4, 24);
            tabGifSettings.Name = "tabGifSettings";
            tabGifSettings.Padding = new Padding(4);
            tabGifSettings.Size = new Size(826, 182);
            tabGifSettings.TabIndex = 2;
            tabGifSettings.Text = "Z GIF";
            tabGifSettings.UseVisualStyleBackColor = false;
            // 
            // grpAscan
            // 
            grpAscan.Controls.Add(panelAscan);
            grpAscan.Dock = DockStyle.Fill;
            grpAscan.Location = new Point(0, 0);
            grpAscan.Name = "grpAscan";
            grpAscan.Padding = new Padding(10, 30, 10, 10);
            grpAscan.Size = new Size(1316, 264);
            grpAscan.TabIndex = 0;
            grpAscan.TabStop = false;
            grpAscan.Text = "4. A-scan XGate preview — drag green limits; X-axis in ns";
            // 
            // splitMain
            // 
            splitMain.Dock = DockStyle.Fill;
            splitMain.Location = new Point(0, 104);
            splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            splitMain.Panel1.Controls.Add(grpFiles);
            // 
            // splitMain.Panel2
            // 
            splitMain.Panel2.Controls.Add(splitRightVertical);
            splitMain.Size = new Size(1777, 927);
            splitMain.SplitterDistance = 457;
            splitMain.TabIndex = 1;
            // 
            // splitRightVertical
            // 
            splitRightVertical.Dock = DockStyle.Fill;
            splitRightVertical.Location = new Point(0, 0);
            splitRightVertical.Name = "splitRightVertical";
            splitRightVertical.Orientation = Orientation.Horizontal;
            // 
            // splitRightVertical.Panel1
            // 
            splitRightVertical.Panel1.Controls.Add(splitTopPreview);
            // 
            // splitRightVertical.Panel2
            // 
            splitRightVertical.Panel2.Controls.Add(splitBottom);
            splitRightVertical.Size = new Size(1316, 949);
            splitRightVertical.SplitterDistance = 642;
            splitRightVertical.TabIndex = 0;
            // 
            // splitTopPreview
            // 
            splitTopPreview.Dock = DockStyle.Fill;
            splitTopPreview.Location = new Point(0, 0);
            splitTopPreview.Name = "splitTopPreview";
            splitTopPreview.Panel1Collapsed = true;
            // 
            // splitTopPreview.Panel2
            // 
            splitTopPreview.Panel2.Controls.Add(grpPreview);
            splitTopPreview.Size = new Size(1316, 642);
            splitTopPreview.SplitterDistance = 458;
            splitTopPreview.TabIndex = 0;
            // 
            // splitBottom
            // 
            splitBottom.Dock = DockStyle.Fill;
            splitBottom.Location = new Point(0, 0);
            splitBottom.Name = "splitBottom";
            splitBottom.Orientation = Orientation.Horizontal;
            // 
            // splitBottom.Panel1
            // 
            splitBottom.Panel1.Controls.Add(grpAscan);
            splitBottom.Panel1Collapsed = false;
            splitBottom.Size = new Size(1316, 303);
            splitBottom.SplitterDistance = 264;
            splitBottom.TabIndex = 0;
            // 
            // panelFolderBar
            // 
            panelFolderBar.Controls.Add(lblInputFolder);
            panelFolderBar.Controls.Add(txtInputFolder);
            panelFolderBar.Controls.Add(btnBrowseInput);
            panelFolderBar.Controls.Add(lblOutputFolder);
            panelFolderBar.Controls.Add(txtOutputFolder);
            panelFolderBar.Controls.Add(btnBrowseOutput);
            panelFolderBar.Controls.Add(chkExportAsDetectionSource);
            panelFolderBar.Controls.Add(chkAutoDetectionFromFullWaveform);
            panelFolderBar.Controls.Add(btnFindZgtFiles);
            panelFolderBar.Controls.Add(progressBar);
            panelFolderBar.Controls.Add(btnExportSelected);
            panelFolderBar.Dock = DockStyle.Top;
            panelFolderBar.Location = new Point(0, 0);
            panelFolderBar.Name = "panelFolderBar";
            panelFolderBar.Padding = new Padding(8);
            panelFolderBar.Size = new Size(1777, 104);
            panelFolderBar.TabIndex = 0;
            // 
            // Dark scientific visual language
            // 
            // workflowPanel
            workflowPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            workflowPanel.BackColor = Color.FromArgb(15, 23, 42);
            workflowPanel.Location = new Point(8, 104);
            workflowPanel.Name = "workflowPanel";
            workflowPanel.Size = new Size(1761, 54);
            workflowPanel.Visible = false;
            workflowPanel.Controls.Add(workflowStepBar);
            workflowPanel.Controls.Add(lblWorkflowInstruction);
            // workflowStepBar
            workflowStepBar.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            workflowStepBar.Location = new Point(0, 0);
            workflowStepBar.Name = "workflowStepBar";
            workflowStepBar.Size = new Size(1100, 48);
            // lblWorkflowInstruction
            lblWorkflowInstruction.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblWorkflowInstruction.ForeColor = Color.FromArgb(203, 213, 225);
            lblWorkflowInstruction.Location = new Point(1120, 8);
            lblWorkflowInstruction.Name = "lblWorkflowInstruction";
            lblWorkflowInstruction.Size = new Size(620, 38);
            lblWorkflowInstruction.Text = "ZGT workflow: select folder, find files, preview C-scan, export PNGs.";
            panelFolderBar.BackColor = Color.FromArgb(11, 18, 32);
            splitMain.BackColor = Color.FromArgb(15, 23, 42);
            splitRightVertical.BackColor = Color.FromArgb(15, 23, 42);
            splitTopPreview.BackColor = Color.FromArgb(15, 23, 42);
            splitBottom.BackColor = Color.FromArgb(15, 23, 42);
            panelTopControls.BackColor = Color.FromArgb(17, 24, 39);
            panelFileButtons.BackColor = Color.FromArgb(31, 41, 55);
            panelTrayMapHost.BackColor = Color.FromArgb(10, 15, 25);
            panelAscan.BackColor = Color.FromArgb(10, 15, 25);
            grpFiles.BackColor = Color.FromArgb(31, 41, 55);
            grpFiles.ForeColor = Color.FromArgb(229, 231, 235);
            grpMask.BackColor = Color.FromArgb(31, 41, 55);
            grpMask.ForeColor = Color.FromArgb(229, 231, 235);
            grpPreview.BackColor = Color.FromArgb(31, 41, 55);
            grpPreview.ForeColor = Color.FromArgb(229, 231, 235);
            grpAscan.BackColor = Color.FromArgb(31, 41, 55);
            grpAscan.ForeColor = Color.FromArgb(229, 231, 235);
            grpGateSettings.BackColor = Color.FromArgb(31, 41, 55);
            grpGateSettings.ForeColor = Color.FromArgb(229, 231, 235);
            grpSubGateExport.BackColor = Color.FromArgb(31, 41, 55);
            grpSubGateExport.ForeColor = Color.FromArgb(229, 231, 235);
            grpGifExport.BackColor = Color.FromArgb(31, 41, 55);
            grpGifExport.ForeColor = Color.FromArgb(229, 231, 235);
            tabSettings.BackColor = Color.FromArgb(31, 41, 55);
            tabSettings.ForeColor = Color.FromArgb(229, 231, 235);
            tabGateSettings.BackColor = Color.FromArgb(31, 41, 55);
            tabGateSettings.ForeColor = Color.FromArgb(229, 231, 235);
            tabGateSettings.UseVisualStyleBackColor = false;
            tabSubGateSettings.BackColor = Color.FromArgb(31, 41, 55);
            tabSubGateSettings.ForeColor = Color.FromArgb(229, 231, 235);
            tabSubGateSettings.UseVisualStyleBackColor = false;
            tabGifSettings.BackColor = Color.FromArgb(31, 41, 55);
            tabGifSettings.ForeColor = Color.FromArgb(229, 231, 235);
            tabGifSettings.UseVisualStyleBackColor = false;
            txtInputFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtInputFolder.ForeColor = Color.FromArgb(229, 231, 235);
            txtOutputFolder.BackColor = Color.FromArgb(15, 23, 42);
            txtOutputFolder.ForeColor = Color.FromArgb(229, 231, 235);
            chkExportAsDetectionSource.ForeColor = Color.FromArgb(156, 163, 175);
            chkExportAsDetectionSource.BackColor = Color.Transparent;
            chkAutoDetectionFromFullWaveform.ForeColor = Color.FromArgb(156, 163, 175);
            chkAutoDetectionFromFullWaveform.BackColor = Color.Transparent;
            txtLog.BackColor = Color.FromArgb(15, 23, 42);
            txtLog.ForeColor = Color.FromArgb(229, 231, 235);
            clbZgtFiles.BackColor = Color.FromArgb(15, 23, 42);
            clbZgtFiles.ForeColor = Color.FromArgb(229, 231, 235);
            cmbCscanMode.BackColor = Color.FromArgb(15, 23, 42);
            cmbCscanMode.ForeColor = Color.FromArgb(229, 231, 235);
            nudGateLength.BackColor = Color.FromArgb(15, 23, 42);
            nudGateLength.ForeColor = Color.FromArgb(229, 231, 235);
            nudEqualSlices.BackColor = Color.FromArgb(15, 23, 42);
            nudEqualSlices.ForeColor = Color.FromArgb(229, 231, 235);
            nudSliceWidth.BackColor = Color.FromArgb(15, 23, 42);
            nudSliceWidth.ForeColor = Color.FromArgb(229, 231, 235);
            nudSliceStep.BackColor = Color.FromArgb(15, 23, 42);
            nudSliceStep.ForeColor = Color.FromArgb(229, 231, 235);
            nudGifGateWidth.BackColor = Color.FromArgb(15, 23, 42);
            nudGifGateWidth.ForeColor = Color.FromArgb(229, 231, 235);
            nudGifStep.BackColor = Color.FromArgb(15, 23, 42);
            nudGifStep.ForeColor = Color.FromArgb(229, 231, 235);
            nudGifDelayMs.BackColor = Color.FromArgb(15, 23, 42);
            nudGifDelayMs.ForeColor = Color.FromArgb(229, 231, 235);
            picCscan.BackColor = Color.FromArgb(10, 15, 25);
            picMask.BackColor = Color.FromArgb(10, 15, 25);

            // 
            // ZgtBatchConvertForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(15, 23, 42);
            ClientSize = new Size(1777, 1031);
            Controls.Add(splitMain);
            Controls.Add(panelFolderBar);
            ForeColor = Color.FromArgb(229, 231, 235);
            MinimumSize = new Size(1050, 720);
            Name = "ZgtBatchConvertForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "ZGT Scientific Inspector / Batch Extractor";
            ((System.ComponentModel.ISupportInitialize)trkGateStart).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudGateLength).EndInit();
            grpGateSettings.ResumeLayout(false);
            grpGateSettings.PerformLayout();
            grpSubGateExport.ResumeLayout(false);
            grpSubGateExport.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudEqualSlices).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudSliceWidth).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudSliceStep).EndInit();
            grpGifExport.ResumeLayout(false);
            grpGifExport.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudGifGateWidth).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudGifStep).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudGifDelayMs).EndInit();
            ((System.ComponentModel.ISupportInitialize)picCscan).EndInit();
            grpFiles.ResumeLayout(false);
            grpFiles.PerformLayout();
            grpMask.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picMask).EndInit();
            panelTrayMapHost.ResumeLayout(false);
            panelFileButtons.ResumeLayout(false);
            panelFileButtons.PerformLayout();
            grpPreview.ResumeLayout(false);
            panelTopControls.ResumeLayout(false);
            tabSettings.ResumeLayout(false);
            tabGateSettings.ResumeLayout(false);
            tabSubGateSettings.ResumeLayout(false);
            tabGifSettings.ResumeLayout(false);
            grpAscan.ResumeLayout(false);
            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);
            splitRightVertical.Panel1.ResumeLayout(false);
            splitRightVertical.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitRightVertical).EndInit();
            splitRightVertical.ResumeLayout(false);
            splitTopPreview.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitTopPreview).EndInit();
            splitTopPreview.ResumeLayout(false);
            splitBottom.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitBottom).EndInit();
            splitBottom.ResumeLayout(false);
            workflowPanel.ResumeLayout(false);
            panelFolderBar.ResumeLayout(false);
            panelFolderBar.PerformLayout();
            ResumeLayout(false);
        }
        private DarkGroupBox grpMask;
        private PictureBox picMask;
    }
}
