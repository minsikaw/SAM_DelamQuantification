using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using RFGAN.SampleMapper.Forms;

namespace RFGAN.SampleMapper.Forms;

public partial class MainForm : Form
{
    private readonly ImageMapper _mapper = new();
    private readonly ImageCombiner _combiner = new();

    private Dictionary<string, Dictionary<string, SampleEntry>>? _currentMapping;
    private string? _selectedRootPath;
    private string? _selectedSampleFolderPath;
    private readonly ExcelService? _excelService;

    private string? _zgtRawImageFolder;
    private string? _detectionImageFolder;
    private ZgtBatchConvertResult? _lastZgtImportResult;
    private SampleEntry? _selectedGridSample;
    private readonly List<CompositeRenderResult> _lastCompositeResults = new();
    private Control? _previewActionHost;

    private bool _refreshingPresetUi;
    private bool _workflowUiUpdating;
    private bool _reviewCardsOpened;
    private bool _scanMapCompleted;
    private bool _delamMethodSelected;
    private bool _colorAnalysisModeEnabled;
    private bool _scanRunning;
    private bool _delamAnalysisRunning;
    private bool _exportRunning;
    private bool? _lastAnalyseDelamEnabled;
    private bool? _lastAnalyseImagesEnabled;
    private GuidedWorkflowStep _currentWorkflowStep = GuidedWorkflowStep.DataCollection;
    private RecommendedWorkflowAction _nextRecommendedAction = RecommendedWorkflowAction.SelectProjectFolder;

    private enum RecommendedWorkflowAction
    {
        None,
        SelectProjectFolder,
        SelectImageSource,
        RunSampleDetection,
        ReviewSampleRoi,
        AttachOptionalMasks,
        ManualColorQuantification,
        GenerateMaskBasedResults,
        ReviewCards,
        OpenExportFolder
    }

    private enum RawSourceMode
    {
        Unknown = 0,
        ExistingImages = 1,
        ZgtGeneratedImages = 2
    }

    private RawSourceMode _rawSourceMode = RawSourceMode.Unknown;

    private sealed class PersistedWorkflowState
    {
        public string ProjectRoot { get; set; } = string.Empty;
        public string SampleFolder { get; set; } = string.Empty;
        public string LabelFolder { get; set; } = string.Empty;
        public string MaskFolder { get; set; } = string.Empty;
        public string DetectionFolder { get; set; } = string.Empty;
        public string ZgtRawFolder { get; set; } = string.Empty;
        public string OutputFolder { get; set; } = string.Empty;
        public string SourceMode { get; set; } = nameof(RawSourceMode.Unknown);
        public GuidedWorkflowStep LastStep { get; set; } = GuidedWorkflowStep.DataCollection;
    }


    private static readonly Color UiBg = Color.FromArgb(15, 23, 42);
    private static readonly Color UiPanel = Color.FromArgb(17, 24, 39);
    private static readonly Color UiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color UiCardAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color UiBorder = Color.FromArgb(55, 65, 81);
    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiAccent = Color.FromArgb(34, 211, 238);
    private static readonly Color UiAccentDark = Color.FromArgb(8, 145, 178);
    private static readonly Color UiSuccess = Color.FromArgb(34, 197, 94);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);
    private static readonly Color UiDanger = Color.FromArgb(239, 68, 68);

    private sealed class SamplePositionComparer : IComparer<string?>
    {
        public static readonly SamplePositionComparer Instance = new();
        private static readonly Regex PositionRegex = new(@"X\s*(\d+)\s*Y\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public int Compare(string? a, string? b)
        {
            var pa = Parse(a);
            var pb = Parse(b);

            int cy = pa.Y.CompareTo(pb.Y);
            if (cy != 0) return cy;

            int cx = pa.X.CompareTo(pb.X);
            if (cx != 0) return cx;

            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static (int X, int Y) Parse(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return (int.MaxValue, int.MaxValue);

            Match match = PositionRegex.Match(value);
            if (!match.Success)
                return (int.MaxValue, int.MaxValue);

            int x = int.TryParse(match.Groups[1].Value, out int px) ? px : int.MaxValue;
            int y = int.TryParse(match.Groups[2].Value, out int py) ? py : int.MaxValue;
            return (x, y);
        }
    }

    private sealed class PresetSelectionItem
    {
        public string SelectionKey { get; init; } = PresetManager.ActivePresetNone;
        public string DisplayName { get; init; } = string.Empty;
        public SamplePreset? Preset { get; init; }
        public bool IsPreset => Preset is not null;

        public override string ToString() => DisplayName;
    }


    public MainForm()
    {
        AppLogger.Initialize("MainForm");
        LoggerHelper.Information("MAINFORM: Application starting");

        InitializeComponent();
        btnReviewCards.Click -= btnReviewCards_Click;
        btnReviewCards.Click += btnReviewCards_Click;
        btnAnalyzeDelam.Click -= btnAnalyzeDelam_Click;
        btnAnalyzeDelam.Click += btnAnalyzeDelam_Click;
        dgvResults.CellValueChanged -= dgvResults_CellValueChanged;
        dgvResults.CellValueChanged += dgvResults_CellValueChanged;
        ApplyPhase1DarkDashboardLayout();
        RestoreWorkflowProgressSafe();

        InitializeSampleTypeControls();
        ApplySelectedSampleType();

        _excelService = new ExcelService(_combiner);

        ConfigureResultsGrid();
        ClearPreviewImages();
        UpdatePreviewButtonsState();
        UpdateRawSourceDisplay();
        UpdateOutputFolderDisplay(null);
        UpdateReviewCardsButtonState();
        UpdateWorkflowButtonStates("constructor initialization");
        EvaluateWorkflowProgress(saveState: false);

        LoggerHelper.Information("MAINFORM: MainForm initialized successfully");
    }


    private void ApplyPhase1DarkDashboardLayout()
    {
        SuspendLayout();
        try
        {
            Text = "RF GaN FA Mapper";
            BackColor = UiBg;
            ForeColor = UiText;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            MinimumSize = new Size(1320, 820);
            if (ClientSize.Width < 1440 || ClientSize.Height < 860)
                ClientSize = new Size(Math.Max(ClientSize.Width, 1440), Math.Max(ClientSize.Height, 860));

            // The Phase 1 layout is now created in MainForm.Designer.cs so it is visible
            // and editable in Visual Studio Designer. Keep this fallback only for safety
            // if an older Designer file is loaded.
            if (_dashboardHeader is null || _dashboardSidebar is null ||
                _dashboardMain is null || _dashboardPreview is null ||
                _dashboardHeader.Parent != this)
            {
                Controls.Clear();

                _dashboardHeader = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 72,
                    BackColor = Color.FromArgb(11, 18, 32),
                    Padding = new Padding(22, 10, 22, 10)
                };

                _dashboardSidebar = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = 370,
                    BackColor = UiPanel,
                    Padding = new Padding(18)
                };

                _dashboardPreview = new Panel
                {
                    Dock = DockStyle.Right,
                    Width = 430,
                    BackColor = UiPanel,
                    Padding = new Padding(14)
                };

                _dashboardMain = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = UiBg,
                    Padding = new Padding(14)
                };

                Controls.Add(_dashboardMain);
                Controls.Add(_dashboardPreview);
                Controls.Add(_dashboardSidebar);
                Controls.Add(_dashboardHeader);

                BuildPhase1Header(_dashboardHeader);
                BuildPhase1Sidebar(_dashboardSidebar);
                BuildPhase1MainWorkspace(_dashboardMain);
                BuildPhase1PreviewPanel(_dashboardPreview);
            }

            EnsurePreviewActionPanel();
            ApplyDarkThemeRecursive(this);
            ApplyButtonStyles();
            ApplyPhase1GridStyle();
            ResizePhase1MainCards();
            SetAdvancedMode(_chkAdvancedMode?.Checked == true);
            UpdatePhase1StatusCards();
            EvaluateWorkflowProgress(saveState: false);
        }
        finally
        {
            ResumeLayout(true);
        }
    }

    private void chkAdvancedMode_CheckedChanged(object? sender, EventArgs e)
    {
        SetAdvancedMode(_chkAdvancedMode?.Checked == true);
    }

    private void BuildPhase1Header(Panel header)
    {
        var title = new Label
        {
            Text = "RF GaN FA Mapper",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold),
            ForeColor = UiText,
            Location = new Point(22, 10)
        };

        var subtitle = new Label
        {
            Text = "SAM/ZGT delamination evaluation dashboard",
            AutoSize = true,
            Font = new Font("Segoe UI", 9F),
            ForeColor = UiMuted,
            Location = new Point(24, 44)
        };

        openWizBtn.Text = "Guided Wizard";
        openWizBtn.Size = new Size(135, 34);
        openWizBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        openWizBtn.Location = new Point(ClientSize.Width - 340, 19);

        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(openWizBtn);
        header.Resize += (_, _) =>
        {
            openWizBtn.Location = new Point(header.Width - 170, 19);
        };
    }

    private void BuildPhase1Sidebar(Panel sidebar)
    {
        int y = 16;
        _cardProject = CreateCard(sidebar, "1  Project", new Rectangle(18, y, 334, 166));
        y += _cardProject.Height + 14;

        lblRoot.Text = "Root folder";
        lblRoot.Location = new Point(16, 44);
        txtRootPath.Location = new Point(16, 66);
        txtRootPath.Size = new Size(214, 25);
        btnBrowse.Text = "Browse";
        btnBrowse.Location = new Point(238, 65);
        btnBrowse.Size = new Size(78, 27);
        _lblProjectState = CreateMutedLabel("No project selected", new Point(16, 102), new Size(300, 36));
        _cardProject.Controls.AddRange(new Control[] { lblRoot, txtRootPath, btnBrowse, _lblProjectState });

        _cardImageSource = CreateCard(sidebar, "2  Image source", new Rectangle(18, y, 334, 326));
        y += _cardImageSource.Height + 14;

        lblSampleFolder.Text = "Sample image folder";
        lblSampleFolder.Location = new Point(16, 44);
        cboSampleFolder.Location = new Point(16, 66);
        cboSampleFolder.Size = new Size(300, 25);
        lblRawSource.Text = "Active raw source";
        lblRawSource.Location = new Point(16, 106);
        lnkRawSource.Location = new Point(16, 128);
        lnkRawSource.Size = new Size(300, 22);
        BtnOpenZgtBatch.Text = "Open ZGT Parser";
        BtnOpenZgtBatch.Location = new Point(16, 156);
        BtnOpenZgtBatch.Size = new Size(300, 32);
        BtnOpenZgtBatch.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;

        lblDetectionFolder.Text = "Detection images folder (optional)";
        lblDetectionFolder.Location = new Point(16, 202);
        txtDetectionFolder.Location = new Point(16, 224);
        txtDetectionFolder.Size = new Size(206, 25);
        btnBrowseDetectionFolder.Location = new Point(230, 223);
        btnBrowseDetectionFolder.Size = new Size(42, 27);
        btnBrowseDetectionFolder.Text = "...";
        btnClearDetectionFolder.Location = new Point(278, 223);
        btnClearDetectionFolder.Size = new Size(38, 27);
        btnClearDetectionFolder.Text = "Clear";
        toolTipMain.SetToolTip(txtDetectionFolder, "Optional: C-scans generated with a gate optimized for sample boundary detection. The raw image/mask are still used for final quantification.");

        _lblImageSourceState = CreateMutedLabel("Use existing PNGs or open the ZGT parser.", new Point(16, 264), new Size(300, 48));
        _cardImageSource.Controls.AddRange(new Control[]
        {
            lblSampleFolder, cboSampleFolder, lblRawSource, lnkRawSource, BtnOpenZgtBatch,
            lblDetectionFolder, txtDetectionFolder, btnBrowseDetectionFolder, btnClearDetectionFolder,
            _lblImageSourceState
        });

        _cardMasks = CreateCard(sidebar, "3  Masks / labels", new Rectangle(18, y, 334, 226));
        y += _cardMasks.Height + 14;

        lblLabelFolder.Text = "Label folder";
        lblLabelFolder.Location = new Point(16, 44);
        txtLabelFolder.Location = new Point(16, 66);
        txtLabelFolder.Size = new Size(206, 25);
        btnBrowseLabelFolder.Location = new Point(230, 65);
        btnBrowseLabelFolder.Size = new Size(42, 27);
        btnBrowseLabelFolder.Text = "...";
        btnAutoFindLabels.Location = new Point(278, 65);
        btnAutoFindLabels.Size = new Size(38, 27);
        btnAutoFindLabels.Text = "Auto";

        lblMask.Text = "Mask folder";
        lblMask.Location = new Point(16, 104);
        txtMaskFolder.Location = new Point(16, 126);
        txtMaskFolder.Size = new Size(206, 25);
        btnBrowseMaskFolder.Location = new Point(230, 125);
        btnBrowseMaskFolder.Size = new Size(42, 27);
        btnBrowseMaskFolder.Text = "...";
        btnAutoFindMasks.Location = new Point(278, 125);
        btnAutoFindMasks.Size = new Size(38, 27);
        btnAutoFindMasks.Text = "Auto";

        _lblMaskLabelState = CreateMutedLabel("Attach masks before creating annotated output.", new Point(16, 166), new Size(300, 36));
        _cardMasks.Controls.AddRange(new Control[]
        {
            lblLabelFolder, txtLabelFolder, btnBrowseLabelFolder, btnAutoFindLabels,
            lblMask, txtMaskFolder, btnBrowseMaskFolder, btnAutoFindMasks,
            _lblMaskLabelState
        });

        _cardAdvanced = CreateCard(sidebar, "Advanced", new Rectangle(18, y, 334, 132));

        _chkAdvancedMode = new CheckBox
        {
            Text = "Show advanced tools",
            AutoSize = true,
            Checked = false,
            ForeColor = UiMuted,
            BackColor = Color.Transparent,
            Location = new Point(16, 38)
        };
        _chkAdvancedMode.CheckedChanged += (_, _) => SetAdvancedMode(_chkAdvancedMode.Checked);

        _lblMainHint = CreateMutedLabel("Developer tools are hidden by default.", new Point(16, 62), new Size(300, 42));

        btnDetectionDiagnostics.Text = "Detection diagnostics";
        btnDetectionDiagnostics.Location = new Point(16, 86);
        btnDetectionDiagnostics.Size = new Size(142, 30);
        btnDetectionDiagnostics.Visible = false;

        btnSampleDetectorTest.Text = "CV Studio";
        btnSampleDetectorTest.Location = new Point(174, 86);
        btnSampleDetectorTest.Size = new Size(142, 30);
        btnSampleDetectorTest.Visible = false;

        btnTrainMlFallback.Text = "Build prototype fallback";
        btnTrainMlFallback.Location = new Point(16, 122);
        btnTrainMlFallback.Size = new Size(300, 30);
        btnTrainMlFallback.Visible = false;

        _cardAdvanced.Height = 170;
        _cardAdvanced.Controls.AddRange(new Control[] { _chkAdvancedMode, _lblMainHint, btnDetectionDiagnostics, btnSampleDetectorTest, btnTrainMlFallback });
    }

    private void BuildPhase1MainWorkspace(Panel main)
    {
        _cardEvaluate = CreateCard(main, "4  Evaluation", new Rectangle(14, 14, 640, 160));
        _cardEvaluate.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        lblSampleType.Location = new Point(16, 46);
        cboSampleType.Location = new Point(96, 42);
        cboSampleType.Size = new Size(160, 25);
        lblPresetSelection.Location = new Point(278, 46);
        cboPresetSelection.Location = new Point(334, 42);
        cboPresetSelection.Size = new Size(230, 25);
        btnDeletePreset.Location = new Point(574, 41);
        btnDeletePreset.Size = new Size(64, 27);
        lblPresetStatus.Location = new Point(334, 74);
        lblPresetStatus.Size = new Size(300, 32);
        lblPresetStatus.ForeColor = UiMuted;

        btnScan.Text = "Scan and map";
        btnScan.Location = new Point(16, 108);
        btnScan.Size = new Size(145, 34);
        btnAnalyzeDelam.Text = "Analyse delam";
        btnAnalyzeDelam.Location = new Point(171, 108);
        btnAnalyzeDelam.Size = new Size(154, 34);
        btnCombine.Text = "Export PNGs";
        btnCombine.Location = new Point(16, 74);
        btnCombine.Size = new Size(140, 32);
        Btnxls.Text = "Export table";
        Btnxls.Location = new Point(166, 74);
        Btnxls.Size = new Size(124, 32);
        addsampleBtn.Text = "Preset";
        addsampleBtn.Location = new Point(574, 108);
        addsampleBtn.Size = new Size(64, 34);
        btnSaveJson.Text = "JSON";
        btnSaveJson.Location = new Point(580, 108);
        btnSaveJson.Size = new Size(58, 34);
        btnSaveJson.Visible = false;

        _cardEvaluate.Controls.AddRange(new Control[]
        {
            lblSampleType, cboSampleType, lblPresetSelection, cboPresetSelection,
            btnDeletePreset, lblPresetStatus, btnScan, btnAnalyzeDelam,
            addsampleBtn, btnSaveJson
        });

        _cardResults = CreateCard(main, "5  Review samples", new Rectangle(14, 188, 640, 470));
        _cardResults.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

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
        chkShowSelectedCardsOnly.Size = new Size(170, 22);
        chkShowSelectedCardsOnly.Text = "Show selected only";
        chkShowSelectedCardsOnly.ForeColor = UiMuted;
        chkShowSelectedCardsOnly.BackColor = Color.Transparent;

        if (tabMainWorkspace is not null)
        {
            tabMainWorkspace.Location = new Point(16, 78);
            tabMainWorkspace.Size = new Size(_cardResults.Width - 32, _cardResults.Height - 96);
            tabMainWorkspace.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabMainWorkspace.SelectedIndex = 0;
        }
        if (flowSampleCards is not null)
        {
            flowSampleCards.AutoScroll = true;
            flowSampleCards.Dock = DockStyle.Fill;
        }
        if (dgvResults is not null)
        {
            dgvResults.Dock = DockStyle.Fill;
        }
        if (_lblResultsState is null)
            _lblResultsState = CreateMutedLabel("Run scan and map to populate the sample cards.", new Point(16, 70), new Size(430, 24));
        _lblResultsState.Visible = false;
        _cardResults.Controls.AddRange(new Control[] { lblGridStatus, btnSelectAll, btnUnselectAll, btnReviewCards, chkShowSelectedCardsOnly });
        if (tabMainWorkspace is not null && !ReferenceEquals(tabMainWorkspace.Parent, _cardResults))
            _cardResults.Controls.Add(tabMainWorkspace);
        if (!ReferenceEquals(_lblResultsState.Parent, _cardResults))
            _cardResults.Controls.Add(_lblResultsState);

        _cardExport = CreateCard(main, "6  Export", new Rectangle(14, 672, 640, 126));
        _cardExport.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        lblOut.Text = "Latest output";
        lblOut.Location = new Point(16, 42);
        txtOutputFolder.Location = new Point(96, 39);
        txtOutputFolder.Size = new Size(280, 25);
        outLinklabel.Location = new Point(386, 43);
        outLinklabel.Size = new Size(140, 24);
        btnBrowseOutput.Location = new Point(562, 38);
        btnBrowseOutput.Size = new Size(58, 28);
        btnBrowseOutput.Text = "Info";
        progressBar.Location = new Point(306, 82);
        progressBar.Size = new Size(314, 16);
        progressBar.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _lblExportState = CreateMutedLabel("No output created yet.", new Point(306, 76), new Size(314, 24));
        _cardExport.Controls.AddRange(new Control[] { lblOut, txtOutputFolder, outLinklabel, btnBrowseOutput, btnCombine, Btnxls, progressBar, _lblExportState });

        main.Controls.Add(_cardEvaluate);
        main.Controls.Add(_cardResults);
        main.Controls.Add(_cardExport);
        main.Resize += (_, _) => ResizePhase1MainCards();
    }

    private void BuildPhase1PreviewPanel(Panel previewHost)
    {
        var previewCard = CreateCard(previewHost, "Selected sample preview", new Rectangle(14, 14, 402, 760));
        previewCard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        lblPreviewSample.Location = new Point(16, 44);
        lblPreviewSample.Size = new Size(360, 24);
        lblRawPreview.Text = "Raw";
        lblRawPreview.Location = new Point(16, 78);
        picRawPreview.Location = new Point(16, 100);
        picRawPreview.Size = new Size(368, 240);
        picRawPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        picRawPreview.BorderStyle = BorderStyle.FixedSingle;
        picRawPreview.BackColor = Color.FromArgb(10, 15, 25);

        lblLabelPreview.Text = "Label / mask preview";
        lblLabelPreview.Location = new Point(16, 356);
        picLabelPreview.Location = new Point(16, 378);
        picLabelPreview.Size = new Size(368, 240);
        picLabelPreview.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        picLabelPreview.BorderStyle = BorderStyle.FixedSingle;
        picLabelPreview.BackColor = Color.FromArgb(10, 15, 25);

        chkMaskAvailable.Location = new Point(16, 636);
        chkMaskAvailable.ForeColor = UiMuted;
        btnOpenRaw.Location = new Point(16, 674);
        btnOpenRaw.Size = new Size(112, 32);
        btnOpenLabel.Location = new Point(140, 674);
        btnOpenLabel.Size = new Size(112, 32);
        btnOpenMask.Location = new Point(264, 674);
        btnOpenMask.Size = new Size(112, 32);

        btnAnalyzeImageColor.Text = "Analyze image";
        btnAnalyzeImageColor.Location = new Point(16, 716);
        btnAnalyzeImageColor.Size = new Size(360, 34);
        btnAnalyzeImageColor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        btnAnalyzeImageColor.Click -= btnAnalyzeImageColor_Click;
        btnAnalyzeImageColor.Click += btnAnalyzeImageColor_Click;

        previewCard.Controls.AddRange(new Control[]
        {
            lblPreviewSample, lblRawPreview, picRawPreview,
            lblLabelPreview, picLabelPreview, chkMaskAvailable,
            btnOpenRaw, btnOpenLabel, btnOpenMask, btnAnalyzeImageColor
        });
        previewHost.Controls.Add(previewCard);
    }


    private void EnsurePreviewActionPanel()
    {
        // The preview action panel and its buttons are Designer-owned controls.
        // Do not create or parent the panel based on a child button's Parent, because
        // once the buttons live inside _previewActionPanel that makes the panel try
        // to add itself to itself and WinForms throws a circular parenting exception.
        if (_previewActionPanel is null || _previewActionPanel.IsDisposed)
            return;

        Control? host = _previewActionPanel.Parent ?? grpPreview;
        if (host is null || ReferenceEquals(host, _previewActionPanel))
            return;

        if (_previewActionPanel.Parent is null)
            host.Controls.Add(_previewActionPanel);

        if (_previewActionHost is not null && !ReferenceEquals(_previewActionHost, host))
            _previewActionHost.Resize -= PreviewActionHost_Resize;

        _previewActionHost = host;
        host.Resize -= PreviewActionHost_Resize;
        host.Resize += PreviewActionHost_Resize;

        _previewActionPanel.Dock = DockStyle.Bottom;
        _previewActionPanel.Height = 142;
        _previewActionPanel.BackColor = UiCard;
        _previewActionPanel.Padding = new Padding(16, 8, 16, 10);

        MoveControlIntoPreviewActionPanel(chkMaskAvailable);
        MoveControlIntoPreviewActionPanel(btnOpenRaw);
        MoveControlIntoPreviewActionPanel(btnOpenLabel);
        MoveControlIntoPreviewActionPanel(btnOpenMask);
        MoveControlIntoPreviewActionPanel(btnReviewSampleRoi);
        MoveControlIntoPreviewActionPanel(btnAcceptAutoRoi);
        MoveControlIntoPreviewActionPanel(lblRoiReviewState);
        MoveControlIntoPreviewActionPanel(btnAnalyzeImageColor);

        btnReviewSampleRoi.Visible = false;
        btnReviewSampleRoi.Enabled = false;
        btnAcceptAutoRoi.Visible = false;
        btnAcceptAutoRoi.Enabled = false;

        _previewActionPanel.BringToFront();
        btnAnalyzeImageColor.Visible = true;
        btnAnalyzeImageColor.BringToFront();
        LayoutPreviewActionPanel();
    }

    private void MoveControlIntoPreviewActionPanel(Control control)
    {
        if (_previewActionPanel is null)
            return;

        if (!ReferenceEquals(control.Parent, _previewActionPanel))
        {
            control.Parent?.Controls.Remove(control);
            _previewActionPanel.Controls.Add(control);
        }
    }

    private void PreviewActionHost_Resize(object? sender, EventArgs e)
    {
        LayoutPreviewActionPanel();
    }

    private void LayoutPreviewActionPanel()
    {
        if (_previewActionPanel is null || _previewActionPanel.IsDisposed)
            return;

        int margin = 16;
        int gap = 8;
        int usableWidth = Math.Max(120, _previewActionPanel.ClientSize.Width - margin * 2);

        chkMaskAvailable.SetBounds(margin, 8, usableWidth, 24);

        int openY = 40;
        int openHeight = 32;
        int openWidth = Math.Max(70, (usableWidth - gap * 2) / 3);
        btnOpenRaw.SetBounds(margin, openY, openWidth, openHeight);
        btnOpenLabel.SetBounds(margin + openWidth + gap, openY, openWidth, openHeight);
        btnOpenMask.SetBounds(margin + (openWidth + gap) * 2, openY, usableWidth - openWidth * 2 - gap * 2, openHeight);

        int statusY = openY + openHeight + gap;
        btnReviewSampleRoi.Visible = false;
        btnAcceptAutoRoi.Visible = false;
        lblRoiReviewState.SetBounds(margin, statusY, usableWidth, 18);

        int analyzeY = statusY + 26;
        btnAnalyzeImageColor.SetBounds(margin, analyzeY, usableWidth, 34);
        btnAnalyzeImageColor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
    }

    private void ResizePhase1MainCards()
    {
        if (_dashboardMain is null || _cardEvaluate is null || _cardResults is null || _cardExport is null)
            return;

        int w = _dashboardMain.ClientSize.Width - 28;
        int h = _dashboardMain.ClientSize.Height - 28;
        _cardEvaluate.SetBounds(14, 14, w, 160);
        const int exportCardHeight = 126;
        _cardExport.SetBounds(14, h - exportCardHeight + 14, w, exportCardHeight);
        _cardResults.SetBounds(14, 188, w, Math.Max(220, _cardExport.Top - 202));
        if (tabMainWorkspace is not null)
            tabMainWorkspace.SetBounds(16, 78, Math.Max(120, _cardResults.Width - 32), Math.Max(120, _cardResults.Height - 96));
    }

    private Panel CreateCard(Control parent, string title, Rectangle bounds)
    {
        var panel = new Panel
        {
            BackColor = UiCard,
            ForeColor = UiText,
            Bounds = bounds,
            Padding = new Padding(14)
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = true,
            ForeColor = UiText,
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            Location = new Point(14, 13)
        };

        var line = new Panel
        {
            BackColor = UiBorder,
            Location = new Point(14, 35),
            Size = new Size(Math.Max(20, bounds.Width - 28), 1),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        panel.Controls.Add(titleLabel);
        panel.Controls.Add(line);
        parent.Controls.Add(panel);
        return panel;
    }

    private static Label CreateMutedLabel(string text, Point location, Size size)
    {
        return new Label
        {
            Text = text,
            Location = location,
            Size = size,
            ForeColor = UiMuted,
            Font = new Font("Segoe UI", 8.8F),
            AutoEllipsis = true
        };
    }

    private void ApplyDarkThemeRecursive(Control root)
    {
        foreach (Control c in root.Controls)
        {
            switch (c)
            {
                case LinkLabel link:
                    link.LinkColor = UiAccent;
                    link.ActiveLinkColor = Color.White;
                    link.VisitedLinkColor = UiAccent;
                    link.ForeColor = UiAccent;
                    link.BackColor = Color.Transparent;
                    break;
                case Label label:
                    if (label.ForeColor == SystemColors.ControlText || label.ForeColor == Color.Black)
                        label.ForeColor = UiText;
                    else if (label.ForeColor == Color.DimGray)
                        label.ForeColor = UiMuted;
                    label.BackColor = Color.Transparent;
                    break;
                case TextBox textBox:
                    textBox.BackColor = Color.FromArgb(15, 23, 42);
                    textBox.ForeColor = UiText;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ComboBox combo:
                    combo.BackColor = Color.FromArgb(15, 23, 42);
                    combo.ForeColor = UiText;
                    combo.FlatStyle = FlatStyle.Flat;
                    break;
                case CheckBox checkBox:
                    checkBox.ForeColor = UiMuted;
                    checkBox.BackColor = Color.Transparent;
                    break;
                case ProgressBar:
                    break;
                case DataGridView:
                    break;
                case Button:
                    break;
                case PictureBox pictureBox:
                    pictureBox.BackColor = Color.FromArgb(10, 15, 25);
                    break;
            }

            ApplyDarkThemeRecursive(c);
        }
    }

    private void ApplyButtonStyles()
    {
        StylePrimaryButton(btnScan);
        StylePrimaryButton(btnAnalyzeDelam);
        StylePrimaryButton(btnCombine);
        StyleSecondaryButton(BtnOpenZgtBatch);
        StyleSecondaryButton(openWizBtn);
        StyleSecondaryButton(btnBrowse);
        StyleSecondaryButton(btnBrowseLabelFolder);
        StyleSecondaryButton(btnAutoFindLabels);
        StyleSecondaryButton(btnBrowseMaskFolder);
        StyleSecondaryButton(btnAutoFindMasks);
        StyleSecondaryButton(btnBrowseOutput);
        StyleSecondaryButton(btnBrowseDetectionFolder);
        StyleSecondaryButton(btnClearDetectionFolder);
        StyleSecondaryButton(btnSelectAll);
        StyleSecondaryButton(btnUnselectAll);
        StyleSecondaryButton(Btnxls);
        StyleSecondaryButton(btnSaveJson);
        StyleSecondaryButton(addsampleBtn);
        StyleSecondaryButton(btnDetectionDiagnostics);
        StyleSecondaryButton(btnSampleDetectorTest);
        StyleSecondaryButton(btnTrainMlFallback);
        StyleDangerButton(btnDeletePreset);
        StyleSecondaryButton(btnOpenRaw);
        StyleSecondaryButton(btnOpenLabel);
        StyleSecondaryButton(btnOpenMask);
        StyleSecondaryButton(btnReviewSampleRoi);
        StyleSecondaryButton(btnAcceptAutoRoi);
        StyleSecondaryButton(btnAnalyzeImageColor);
        StyleSecondaryButton(btnReviewCards);
        StyleSecondaryButton(btnWorkflowBack);
    }

    private static void StylePrimaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = UiAccentDark;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleSecondaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = UiBorder;
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = UiCardAlt;
        button.ForeColor = UiText;
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleDangerButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(127, 29, 29);
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = Color.FromArgb(69, 26, 26);
        button.ForeColor = Color.FromArgb(252, 165, 165);
        button.UseVisualStyleBackColor = false;
    }

    private void ApplyPhase1GridStyle()
    {
        if (dgvResults is null)
            return;

        dgvResults.BackgroundColor = UiCard;
        dgvResults.BorderStyle = BorderStyle.None;
        dgvResults.GridColor = UiBorder;
        dgvResults.EnableHeadersVisualStyles = false;
        dgvResults.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(17, 24, 39);
        dgvResults.ColumnHeadersDefaultCellStyle.ForeColor = UiText;
        dgvResults.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(17, 24, 39);
        dgvResults.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        dgvResults.DefaultCellStyle.BackColor = Color.FromArgb(24, 32, 46);
        dgvResults.DefaultCellStyle.ForeColor = UiText;
        dgvResults.DefaultCellStyle.SelectionBackColor = Color.FromArgb(8, 145, 178);
        dgvResults.DefaultCellStyle.SelectionForeColor = Color.White;
        dgvResults.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(20, 27, 39);
        dgvResults.AlternatingRowsDefaultCellStyle.ForeColor = UiText;
        dgvResults.RowTemplate.Height = 28;
    }

    private void SetAdvancedMode(bool enabled)
    {
        btnSaveJson.Visible = enabled;
        addsampleBtn.Visible = enabled;
        btnDeletePreset.Visible = enabled;
        btnDetectionDiagnostics.Visible = enabled;
        btnSampleDetectorTest.Visible = enabled;
        btnTrainMlFallback.Visible = enabled;
        openWizBtn.Visible = true;

        if (_lblMainHint is not null)
        {
            _lblMainHint.Text = enabled
                ? "Advanced mode enabled: preset editing, JSON export and developer tools are visible."
                : "Workflow: select project → choose image source → attach masks → scan → export.";
            _lblMainHint.ForeColor = enabled ? UiAccent : UiMuted;
        }
    }

    private void UpdatePhase1StatusCards()
    {
        if (_lblProjectState is null)
            return;

        bool hasRoot = !string.IsNullOrWhiteSpace(_selectedRootPath) && Directory.Exists(_selectedRootPath);
        bool hasSampleFolder = !string.IsNullOrWhiteSpace(_selectedSampleFolderPath) && Directory.Exists(_selectedSampleFolderPath);
        bool sampleFolderHasImages = hasSampleFolder && FolderContainsSupportedImage(_selectedSampleFolderPath!);
        bool hasZgtRaw = !string.IsNullOrWhiteSpace(_zgtRawImageFolder) && Directory.Exists(_zgtRawImageFolder) && FolderContainsSupportedImage(_zgtRawImageFolder!);
        bool hasDetectionFolder = !string.IsNullOrWhiteSpace(_detectionImageFolder) && Directory.Exists(_detectionImageFolder);
        bool hasLabelFolder = !string.IsNullOrWhiteSpace(txtLabelFolder.Text) && Directory.Exists(txtLabelFolder.Text.Trim());
        bool hasMaskFolder = !string.IsNullOrWhiteSpace(txtMaskFolder.Text) && Directory.Exists(txtMaskFolder.Text.Trim());
        var samples = GetCurrentProjectEntries();
        int total = samples?.Count ?? 0;
        int complete = samples?.Values.Count(s => s.IsComplete) ?? 0;

        _lblProjectState.Text = hasRoot
            ? $"Project ready: {Path.GetFileName(_selectedRootPath!.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))}"
            : "No project selected.";
        _lblProjectState.ForeColor = hasRoot ? UiSuccess : UiMuted;

        if (_lblImageSourceState is not null)
        {
            string detectionText = hasDetectionFolder ? " Detection-optimized C-scan source enabled." : "";
            _lblImageSourceState.Text = (hasZgtRaw
                ? "Mode: ZGT. Using parser-exported PNGs as raw source."
                : _rawSourceMode == RawSourceMode.ZgtGeneratedImages
                    ? "Mode: ZGT selected. Export PNGs with the ZGT parser before scanning."
                    : sampleFolderHasImages
                        ? "Mode: existing images. Using selected PNG/TIFF folder as raw source."
                        : hasSampleFolder
                            ? "Selected folder has no raw image files. Choose another folder or open the ZGT parser."
                            : "Select a sample image folder or open the ZGT parser.") + detectionText;
            _lblImageSourceState.ForeColor = (hasZgtRaw || (_rawSourceMode != RawSourceMode.ZgtGeneratedImages && sampleFolderHasImages) || hasDetectionFolder) ? UiSuccess : UiDanger;
        }

        if (_lblMaskLabelState is not null)
        {
            _lblMaskLabelState.Text = $"Labels: {(hasLabelFolder ? "ready" : "not set")}   Masks: {(hasMaskFolder ? "ready" : "not set")}";
            _lblMaskLabelState.ForeColor = hasMaskFolder ? UiSuccess : UiWarning;
        }

        if (_lblResultsState is not null)
        {
            _lblResultsState.Text = total > 0
                ? $"Samples: {total}   Complete: {complete}   Incomplete: {total - complete}"
                : "Run scan and map to populate the sample cards.";
            _lblResultsState.Visible = total == 0;
        }

        if (_lblExportState is not null)
        {
            bool hasOutput = outLinklabel.Tag is string output && Directory.Exists(output);
            _lblExportState.Text = hasOutput ? "Export output is ready." : "No output created yet.";
            _lblExportState.ForeColor = hasOutput ? UiSuccess : UiMuted;
            _lblExportState.Visible = !progressBar.Visible;
        }

        if (!_workflowUiUpdating)
            EvaluateWorkflowProgress();
    }


    private void EvaluateWorkflowProgress(bool saveState = true)
    {
        if (_workflowUiUpdating)
            return;

        _workflowUiUpdating = true;
        try
        {
            bool hasRoot = !string.IsNullOrWhiteSpace(_selectedRootPath) && Directory.Exists(_selectedRootPath);
            bool hasSampleFolder = !string.IsNullOrWhiteSpace(_selectedSampleFolderPath) && Directory.Exists(_selectedSampleFolderPath);
            bool sampleFolderHasImages = hasSampleFolder && FolderContainsSupportedImage(_selectedSampleFolderPath!);
            bool hasZgtRaw = !string.IsNullOrWhiteSpace(_zgtRawImageFolder) && Directory.Exists(_zgtRawImageFolder) && FolderContainsSupportedImage(_zgtRawImageFolder!);
            bool hasRawSource = _rawSourceMode == RawSourceMode.ZgtGeneratedImages ? hasZgtRaw : (sampleFolderHasImages || hasZgtRaw);
            bool hasDetectionFolder = !string.IsNullOrWhiteSpace(_detectionImageFolder) && Directory.Exists(_detectionImageFolder);
            bool hasLabelFolder = !string.IsNullOrWhiteSpace(txtLabelFolder?.Text) && Directory.Exists(txtLabelFolder.Text.Trim());
            bool hasMaskFolder = !string.IsNullOrWhiteSpace(txtMaskFolder?.Text) && Directory.Exists(txtMaskFolder.Text.Trim());
            var currentProjectEntries = GetCurrentProjectEntries();
            bool hasMapping = currentProjectEntries?.Count > 0;
            bool hasAnyRawSample = currentProjectEntries?.Values.Any(s => !string.IsNullOrWhiteSpace(s.RawPath) && File.Exists(s.RawPath)) == true;
            int detectedRoiCount = CountAutoDetectedRoiMetadata(currentProjectEntries);
            int manualOverrideCount = CountManualOverrideRois(currentProjectEntries);
            int manualReviewRequiredCount = CountManualReviewRequiredRois(currentProjectEntries);
            int rawRoiCount = currentProjectEntries?.Values.Count(s => !string.IsNullOrWhiteSpace(s.RawPath) && File.Exists(s.RawPath)) ?? 0;
            bool hasDetectedRoi = rawRoiCount > 0 && detectedRoiCount > 0;
            bool allRawRoisDetected = rawRoiCount > 0 && detectedRoiCount >= rawRoiCount;
            bool hasCardResults = _lastCompositeResults.Count > 0;
            bool hasOutput = outLinklabel?.Tag is string outDir && Directory.Exists(outDir);

            var statuses = new Dictionary<GuidedWorkflowStep, WorkflowStepVisualStatus>
            {
                [GuidedWorkflowStep.DataCollection] = hasRoot ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Error,
                [GuidedWorkflowStep.ImageSource] = !hasRoot ? WorkflowStepVisualStatus.NotStarted : hasRawSource ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Error,
                [GuidedWorkflowStep.SampleDetection] = !hasRawSource ? WorkflowStepVisualStatus.NotStarted : hasMapping ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Current,
                [GuidedWorkflowStep.VerifySampleRoi] = !hasMapping ? WorkflowStepVisualStatus.NotStarted : allRawRoisDetected ? (manualReviewRequiredCount > 0 ? WorkflowStepVisualStatus.Warning : WorkflowStepVisualStatus.Complete) : (hasDetectedRoi ? WorkflowStepVisualStatus.Warning : WorkflowStepVisualStatus.Current),
                [GuidedWorkflowStep.DefectQuantification] = !hasDetectedRoi ? WorkflowStepVisualStatus.NotStarted : hasCardResults ? WorkflowStepVisualStatus.Complete : (!hasMaskFolder || !hasLabelFolder ? WorkflowStepVisualStatus.Warning : WorkflowStepVisualStatus.Current),
                [GuidedWorkflowStep.ReviewResults] = !hasCardResults ? WorkflowStepVisualStatus.NotStarted : (_reviewCardsOpened ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Current),
                [GuidedWorkflowStep.Export] = hasOutput ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.NotStarted
            };

            string instruction;
            if (!hasRoot)
            {
                _currentWorkflowStep = GuidedWorkflowStep.DataCollection;
                _nextRecommendedAction = RecommendedWorkflowAction.SelectProjectFolder;
                instruction = "Step 1: select the main project folder. This is required before image folders, masks, or ZGT exports can be found.";
            }
            else if (!hasRawSource)
            {
                _currentWorkflowStep = GuidedWorkflowStep.ImageSource;
                _nextRecommendedAction = RecommendedWorkflowAction.SelectImageSource;
                instruction = "Step 2: select a raw SAM image folder or open the ZGT parser to create PNG images from ZGT files.";
            }
            else if (!hasMapping)
            {
                _currentWorkflowStep = GuidedWorkflowStep.SampleDetection;
                _nextRecommendedAction = RecommendedWorkflowAction.RunSampleDetection;
                instruction = "Step 3: run Scan and map. This detects sample positions and prepares the sample cards for ROI review.";
            }
            else if (!hasDetectedRoi || manualReviewRequiredCount > 0)
            {
                _currentWorkflowStep = GuidedWorkflowStep.VerifySampleRoi;
                _nextRecommendedAction = RecommendedWorkflowAction.ReviewSampleRoi;
                instruction = rawRoiCount > 0
                    ? $"Step 4: verify sample ROIs. {detectedRoiCount}/{rawRoiCount} auto-detected, {manualOverrideCount} manually overridden, {manualReviewRequiredCount} require manual review."
                    : "Step 4: no raw sample image is available for ROI review.";
            }
            else if (!hasCardResults)
            {
                _currentWorkflowStep = GuidedWorkflowStep.DefectQuantification;
                if (!hasMaskFolder)
                {
                    _nextRecommendedAction = hasAnyRawSample ? RecommendedWorkflowAction.ManualColorQuantification : RecommendedWorkflowAction.AttachOptionalMasks;
                    instruction = "Step 4: masks are not selected. This is not blocking, but manual color-based defect selection is recommended.";
                }
                else
                {
                    _nextRecommendedAction = RecommendedWorkflowAction.GenerateMaskBasedResults;
                    instruction = hasLabelFolder
                        ? "Step 4: masks are available. Create annotated PNGs or use Analyze image for manual color verification."
                        : "Step 4: labels are not selected. You can continue, but label overlays may be missing from the report images.";
                }
            }
            else if (!_reviewCardsOpened)
            {
                _currentWorkflowStep = GuidedWorkflowStep.ReviewResults;
                _nextRecommendedAction = RecommendedWorkflowAction.ReviewCards;
                instruction = "Step 5: review result cards, delamination percentages, area checks, and TSV values before export.";
            }
            else
            {
                _currentWorkflowStep = GuidedWorkflowStep.Export;
                _nextRecommendedAction = RecommendedWorkflowAction.OpenExportFolder;
                instruction = hasOutput
                    ? "Step 6: export output exists. Open the output folder or continue analyzing more samples."
                    : "Step 6: no output folder is recorded yet. Generate annotated images or save manual color results first.";
            }

            workflowStepBar?.SetWorkflow(_currentWorkflowStep, statuses);
            if (lblWorkflowInstruction is not null)
                lblWorkflowInstruction.Text = instruction;
            if (btnNextRecommendedAction is not null)
            {
                btnNextRecommendedAction.Text = GetRecommendedActionText(_nextRecommendedAction);
                btnNextRecommendedAction.Enabled = _nextRecommendedAction != RecommendedWorkflowAction.None;
            }

            SetGlow(_cardProject, !hasRoot, WorkflowAttentionSeverity.Error);
            SetGlow(_cardImageSource, hasRoot && !hasRawSource, WorkflowAttentionSeverity.Error);
            SetGlow(_cardEvaluate, hasRawSource && (!hasMapping || (hasMapping && (!hasDetectedRoi || manualReviewRequiredCount > 0))), hasMapping && (!hasDetectedRoi || manualReviewRequiredCount > 0) ? WorkflowAttentionSeverity.Warning : WorkflowAttentionSeverity.Info);
            SetGlow(grpPreview, hasMapping && (!hasDetectedRoi || manualReviewRequiredCount > 0), WorkflowAttentionSeverity.Warning);
            SetGlow(_cardMasks, hasDetectedRoi && (!hasMaskFolder || !hasLabelFolder) && !hasCardResults, WorkflowAttentionSeverity.Warning);
            SetGlow(_cardResults, hasCardResults && !_reviewCardsOpened, WorkflowAttentionSeverity.Info);
            SetGlow(_cardExport, _reviewCardsOpened && !hasOutput, WorkflowAttentionSeverity.Info);

            if (_lblMaskLabelState is not null)
            {
                if (!hasMaskFolder && !hasLabelFolder)
                {
                    _lblMaskLabelState.Text = "Labels not selected; masks not selected. Manual defect selection recommended.";
                    _lblMaskLabelState.ForeColor = UiWarning;
                }
                else if (!hasMaskFolder)
                {
                    _lblMaskLabelState.Text = "Masks not selected. Manual defect selection recommended.";
                    _lblMaskLabelState.ForeColor = UiWarning;
                }
                else if (!hasLabelFolder)
                {
                    _lblMaskLabelState.Text = "Labels not selected. Analysis can continue, but label overlays may be missing.";
                    _lblMaskLabelState.ForeColor = UiWarning;
                }
            }

            if (saveState)
                SaveWorkflowProgressSafe();
        }
        finally
        {
            _workflowUiUpdating = false;
        }
    }

    private static string GetRecommendedActionText(RecommendedWorkflowAction action) => action switch
    {
        RecommendedWorkflowAction.SelectProjectFolder => "Select project folder",
        RecommendedWorkflowAction.SelectImageSource => "Choose images / open ZGT parser",
        RecommendedWorkflowAction.RunSampleDetection => "Run sample detection",
        RecommendedWorkflowAction.ReviewSampleRoi => "Open detection review",
        RecommendedWorkflowAction.AttachOptionalMasks => "Attach masks or analyze manually",
        RecommendedWorkflowAction.ManualColorQuantification => "Analyze selected image manually",
        RecommendedWorkflowAction.GenerateMaskBasedResults => "Analyse delamination",
        RecommendedWorkflowAction.ReviewCards => "Review result cards",
        RecommendedWorkflowAction.OpenExportFolder => "Open latest output",
        _ => "Next recommended action"
    };

    private static bool FolderContainsSupportedImage(string folder)
    {
        try
        {
            return Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                .Any(path => IsWizardSupportedImageName(Path.GetFileName(path)));
        }
        catch
        {
            return false;
        }
    }

    private static void SetGlow(Control? control, bool active, WorkflowAttentionSeverity severity)
    {
        if (control is GlowPanel glow)
        {
            glow.GlowActive = active;
            glow.GlowSeverity = active ? severity : WorkflowAttentionSeverity.None;
            glow.Invalidate();
        }
        else if (control is not null)
        {
            control.Invalidate();
        }
    }

    private void btnNextRecommendedAction_Click(object? sender, EventArgs e)
    {
        switch (_nextRecommendedAction)
        {
            case RecommendedWorkflowAction.SelectProjectFolder:
                BtnBrowse_Click(sender, e);
                break;
            case RecommendedWorkflowAction.SelectImageSource:
                if (cboSampleFolder.Items.Count > 0)
                {
                    cboSampleFolder.Focus();
                    cboSampleFolder.DroppedDown = true;
                }
                else
                {
                    BtnOpenZgtBatch.PerformClick();
                }
                break;
            case RecommendedWorkflowAction.RunSampleDetection:
                btnScan.PerformClick();
                break;
            case RecommendedWorkflowAction.ReviewSampleRoi:
                btnReviewCards.PerformClick();
                break;
            case RecommendedWorkflowAction.ManualColorQuantification:
                if (btnAnalyzeImageColor.Enabled)
                    btnAnalyzeImageColor.PerformClick();
                else
                    dgvResults.Focus();
                break;
            case RecommendedWorkflowAction.GenerateMaskBasedResults:
                btnAnalyzeDelam.PerformClick();
                break;
            case RecommendedWorkflowAction.ReviewCards:
                btnReviewCards.PerformClick();
                break;
            case RecommendedWorkflowAction.OpenExportFolder:
                if (outLinklabel.Tag is string folder && Directory.Exists(folder))
                    OpenFolderIfExists(folder, "latest output folder");
                break;
        }

        EvaluateWorkflowProgress();
    }


    private RoiCorrectionStore? GetRoiCorrectionStoreSafe()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_selectedRootPath) || !Directory.Exists(_selectedRootPath))
                return null;
            return new RoiCorrectionStore(_selectedRootPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Could not open ROI correction store. {Error}", ex.Message);
            return null;
        }
    }

    private int CountAutoDetectedRoiMetadata(Dictionary<string, SampleEntry>? entries)
    {
        if (entries is null || entries.Count == 0)
            return 0;

        var store = GetRoiCorrectionStoreSafe();
        if (store is null)
            return 0;

        return entries.Values.Count(sample =>
            !string.IsNullOrWhiteSpace(sample.RawPath) &&
            File.Exists(sample.RawPath) &&
            (store.HasAutoDetectionMetadata(sample.Project, sample.Position) || store.HasManualOverride(sample.Project, sample.Position)));
    }

    private int CountManualOverrideRois(Dictionary<string, SampleEntry>? entries)
    {
        if (entries is null || entries.Count == 0)
            return 0;

        var store = GetRoiCorrectionStoreSafe();
        if (store is null)
            return 0;

        return entries.Values.Count(sample =>
            !string.IsNullOrWhiteSpace(sample.RawPath) &&
            File.Exists(sample.RawPath) &&
            store.HasManualOverride(sample.Project, sample.Position));
    }

    private int CountManualReviewRequiredRois(Dictionary<string, SampleEntry>? entries)
    {
        if (entries is null || entries.Count == 0)
            return 0;

        var store = GetRoiCorrectionStoreSafe();
        if (store is null)
            return 0;

        return entries.Values.Count(sample =>
            !string.IsNullOrWhiteSpace(sample.RawPath) &&
            File.Exists(sample.RawPath) &&
            store.RequiresManualReview(sample.Project, sample.Position));
    }

    private string WorkflowStatePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper",
        "workflow_state.json");

    private void SaveWorkflowProgressSafe()
    {
        try
        {
            var state = new PersistedWorkflowState
            {
                ProjectRoot = _selectedRootPath ?? string.Empty,
                SampleFolder = _selectedSampleFolderPath ?? string.Empty,
                LabelFolder = txtLabelFolder?.Text?.Trim() ?? string.Empty,
                MaskFolder = txtMaskFolder?.Text?.Trim() ?? string.Empty,
                DetectionFolder = _detectionImageFolder ?? string.Empty,
                ZgtRawFolder = _zgtRawImageFolder ?? string.Empty,
                OutputFolder = outLinklabel?.Tag as string ?? string.Empty,
                SourceMode = _rawSourceMode.ToString(),
                LastStep = _currentWorkflowStep
            };
            Directory.CreateDirectory(Path.GetDirectoryName(WorkflowStatePath)!);
            File.WriteAllText(WorkflowStatePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Could not save workflow progress. {Error}", ex.Message);
        }
    }

    private void RestoreWorkflowProgressSafe()
    {
        try
        {
            if (!File.Exists(WorkflowStatePath))
                return;

            var state = JsonSerializer.Deserialize<PersistedWorkflowState>(File.ReadAllText(WorkflowStatePath));
            if (state is null)
                return;

            if (Enum.TryParse(state.SourceMode, out RawSourceMode restoredMode))
                _rawSourceMode = restoredMode;

            if (!string.IsNullOrWhiteSpace(state.ProjectRoot) && Directory.Exists(state.ProjectRoot))
            {
                _selectedRootPath = state.ProjectRoot;
                txtRootPath.Text = state.ProjectRoot;
                PopulateSampleFolderCandidates();

                if (!string.IsNullOrWhiteSpace(state.SampleFolder) && Directory.Exists(state.SampleFolder))
                {
                    _selectedSampleFolderPath = state.SampleFolder;
                    for (int i = 0; i < cboSampleFolder.Items.Count; i++)
                    {
                        string? path = cboSampleFolder.Items[i] switch
                        {
                            SampleFolderCandidate candidate => candidate.FolderPath,
                            string text => text,
                            _ => null
                        };
                        if (string.Equals(path, state.SampleFolder, StringComparison.OrdinalIgnoreCase))
                        {
                            cboSampleFolder.SelectedIndex = i;
                            break;
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(state.LabelFolder))
                txtLabelFolder.Text = state.LabelFolder;
            if (!string.IsNullOrWhiteSpace(state.MaskFolder))
                txtMaskFolder.Text = state.MaskFolder;
            if (!string.IsNullOrWhiteSpace(state.DetectionFolder) && Directory.Exists(state.DetectionFolder))
            {
                _detectionImageFolder = state.DetectionFolder;
                txtDetectionFolder.Text = state.DetectionFolder;
            }
            if (!string.IsNullOrWhiteSpace(state.ZgtRawFolder) && Directory.Exists(state.ZgtRawFolder))
                ActivateZgtRawImageFolder(state.ZgtRawFolder);
            if (!string.IsNullOrWhiteSpace(state.OutputFolder) && Directory.Exists(state.OutputFolder))
                UpdateOutputFolderDisplay(state.OutputFolder);

            _currentWorkflowStep = state.LastStep;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Could not restore workflow progress. {Error}", ex.Message);
        }
    }

    private void InitializeSampleTypeControls()
    {
        // The controls below are intentionally created in MainForm.Designer.cs,
        // not at runtime. This keeps the preset selector visible/editable in the
        // Visual Studio Designer. This method only wires events and fills runtime data.
        if (cboSampleType.Items.Count == 0)
        {
            cboSampleType.Items.Add("Generic SAM");
            cboSampleType.Items.Add("RFGaN (with TSV)");


            cboSampleType.SelectedIndexChanged -= cboSampleType_SelectedIndexChanged;
            cboSampleType.SelectedIndexChanged += cboSampleType_SelectedIndexChanged;

            cboPresetSelection.SelectedIndexChanged -= cboPresetSelection_SelectedIndexChanged;
            cboPresetSelection.SelectedIndexChanged += cboPresetSelection_SelectedIndexChanged;

            btnDeletePreset.Click -= btnDeletePreset_Click;
            btnDeletePreset.Click += btnDeletePreset_Click;

            if (cboSampleType.SelectedIndex < 0)
                cboSampleType.SelectedIndex = 1;

            grpPresetControls.BringToFront();

            if (toolTipMain != null)
            {
                toolTipMain.SetToolTip(cboSampleType, "Choose the analysis mode for the current SAM sample set.");
                toolTipMain.SetToolTip(cboPresetSelection, "Choose one active unified sample detection preset for this sample type, or choose detector-only mode.");
                toolTipMain.SetToolTip(btnDeletePreset, "Delete the selected user-added unified preset or legacy geometry preset.");
            }

            RefreshPresetSelectionControls(preserveSelection: false);
        }
    }

    private void cboSampleType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ApplySelectedSampleType();
        RefreshPresetSelectionControls(preserveSelection: true);
    }

    private SampleType GetSelectedSampleType()
    {
        if (cboSampleType is null)
            return SampleType.RfGanWithTsv;

        return cboSampleType.SelectedIndex == 0
            ? SampleType.GenericSam
            : SampleType.RfGanWithTsv;
    }

    private void ApplySelectedSampleType()
    {
        SampleType type = GetSelectedSampleType();
        _combiner.SetSampleType(type);
        UpdatePresetStatusLabel();

        LoggerHelper.Information(
            "MAINFORM: Selected sample type = {SampleType}. ActivePresetSelection={Selection}",
            type, PresetManager.GetActivePresetSelection(type));
        AppLogger.Info("MainForm", "Selected sample type applied. SampleType={SampleType}, ActivePresetSelection={Selection}",
            type, PresetManager.GetActivePresetSelection(type));
    }

    private void RefreshPresetSelectionControls(bool preserveSelection)
    {
        if (cboPresetSelection is null)
            return;

        SampleType type = GetSelectedSampleType();
        List<SamplePreset> presets = PresetManager.GetPresetsForType(type);
        string currentSelection = preserveSelection
            ? PresetManager.GetActivePresetSelection(type)
            : (presets.Count > 0 ? presets[0].Id : PresetManager.ActivePresetNone);

        // MainForm no longer exposes "use all presets". If an old project/session still
        // carries the legacy Auto selection, collapse it to one explicit preset or detector-only.
        if (string.Equals(currentSelection, PresetManager.ActivePresetAuto, StringComparison.OrdinalIgnoreCase))
            currentSelection = presets.Count > 0 ? presets[0].Id : PresetManager.ActivePresetNone;

        if (presets.Count > 0 &&
            !string.Equals(currentSelection, PresetManager.ActivePresetNone, StringComparison.OrdinalIgnoreCase) &&
            presets.All(p => !string.Equals(p.Id, currentSelection, StringComparison.OrdinalIgnoreCase)))
        {
            currentSelection = presets[0].Id;
        }

        _refreshingPresetUi = true;
        try
        {
            cboPresetSelection.BeginUpdate();
            cboPresetSelection.Items.Clear();

            cboPresetSelection.Items.Add(new PresetSelectionItem
            {
                SelectionKey = PresetManager.ActivePresetNone,
                DisplayName = "No preset: detector only"
            });

            foreach (SamplePreset preset in presets)
            {
                cboPresetSelection.Items.Add(new PresetSelectionItem
                {
                    SelectionKey = preset.Id,
                    Preset = preset,
                    DisplayName = FormatPresetDisplayName(preset)
                });
            }

            int selectedIndex = 0;
            for (int i = 0; i < cboPresetSelection.Items.Count; i++)
            {
                if (cboPresetSelection.Items[i] is PresetSelectionItem item && item.SelectionKey == currentSelection)
                {
                    selectedIndex = i;
                    break;
                }
            }

            cboPresetSelection.SelectedIndex = selectedIndex;

            if (cboPresetSelection.SelectedItem is PresetSelectionItem selectedItem)
            {
                PresetManager.SetActivePresetSelection(type, selectedItem.SelectionKey);
                AppLogger.Info("MainForm", "Preset selected/applied. SampleType={SampleType}, Selection={Selection}, Display={Display}, Reason={Reason}",
                    type, selectedItem.SelectionKey, selectedItem.DisplayName, preserveSelection ? "refresh-preserve" : "refresh-default");
            }
        }
        finally
        {
            cboPresetSelection.EndUpdate();
            _refreshingPresetUi = false;
        }

        UpdatePresetStatusLabel();
    }

    private static string FormatPresetDisplayName(SamplePreset preset)
    {
        return $"{preset.Name}  [{(preset.IsUnifiedPresetBridge ? "Unified" : "Legacy")}: {preset.NormWidth * 100:F1}% × {preset.NormHeight * 100:F1}%]";
    }

    private void cboPresetSelection_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_refreshingPresetUi || cboPresetSelection?.SelectedItem is not PresetSelectionItem item)
            return;

        SampleType type = GetSelectedSampleType();
        PresetManager.SetActivePresetSelection(type, item.SelectionKey);
        UpdatePresetStatusLabel();

        LoggerHelper.Information(
            "MAINFORM: Active detection preset changed. SampleType={SampleType}, Selection={Selection}, Display={Display}",
            type, item.SelectionKey, item.DisplayName);
        AppLogger.Info("MainForm", "Preset selected/applied. SampleType={SampleType}, Selection={Selection}, Display={Display}",
            type, item.SelectionKey, item.DisplayName);
    }

    private void UpdatePresetStatusLabel()
    {
        if (lblPresetStatus is null || btnDeletePreset is null)
            return;

        SampleType type = GetSelectedSampleType();
        string selection = PresetManager.GetActivePresetSelection(type);
        List<SamplePreset> presets = PresetManager.GetPresetsForType(type);

        if (selection == PresetManager.ActivePresetAuto)
        {
            // Legacy compatibility only: do not display or keep the "use all presets" mode.
            selection = presets.Count > 0 ? presets[0].Id : PresetManager.ActivePresetNone;
            PresetManager.SetActivePresetSelection(type, selection);
            AppLogger.Info("MainForm", "Legacy auto preset selection converted. SampleType={SampleType}, NewSelection={Selection}", type, selection);
        }

        if (selection == PresetManager.ActivePresetNone)
        {
            lblPresetStatus.Text = "Active: no preset. Detector uses image features only.";
            btnDeletePreset.Enabled = false;
            return;
        }

        SamplePreset? active = presets.FirstOrDefault(p => p.Id == selection);
        if (active is null)
        {
            lblPresetStatus.Text = presets.Count == 0
                ? "Active: no custom preset found for this sample type."
                : "Active: selected preset was not found. Choose one preset.";
            btnDeletePreset.Enabled = false;
            return;
        }

        lblPresetStatus.Text = $"Active: {active.Name}";
        btnDeletePreset.Enabled = true;
    }

    private void btnDeletePreset_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Delete preset clicked. CurrentSelection={Selection}", cboPresetSelection?.SelectedItem?.ToString() ?? "(none)");
        if (cboPresetSelection?.SelectedItem is not PresetSelectionItem item || !item.IsPreset || item.Preset is null)
        {
            MessageBox.Show(this,
                "Select a specific user-added preset first. Detector-only mode cannot be deleted.",
                "No preset selected",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        SamplePreset preset = item.Preset;
        DialogResult choice = MessageBox.Show(this,
            $"Delete preset '{preset.Name}' for {preset.SampleType}?\n\n" +
            "This removes the selected user preset. Unified presets are removed from the unified preset store; legacy geometry presets are removed from SamplePresets.json.",
            "Delete sample preset",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (choice != DialogResult.Yes)
            return;

        bool deleted = PresetManager.DeletePreset(preset.Id);
        if (!deleted)
        {
            MessageBox.Show(this, "The preset could not be found or deleted.", "Delete failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshPresetSelectionControls(preserveSelection: false);
            return;
        }

        PresetManager.SetActivePresetSelection(GetSelectedSampleType(), PresetManager.ActivePresetNone);
        RefreshPresetSelectionControls(preserveSelection: false);
        ApplySelectedSampleType();
        AppLogger.Info("MainForm", "Preset deleted. PresetId={PresetId}, PresetName={PresetName}, SampleType={SampleType}",
            preset.Id, preset.Name, preset.SampleType);

        MessageBox.Show(this, $"Preset '{preset.Name}' deleted.", "Preset deleted",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }


    private void ConfigureResultsGrid()
    {
        dgvResults.AutoGenerateColumns = false;
        dgvResults.AllowUserToAddRows = false;
        dgvResults.AllowUserToDeleteRows = false;
        dgvResults.MultiSelect = false;
        dgvResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvResults.RowHeadersVisible = false;
        dgvResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvResults.EditMode = DataGridViewEditMode.EditOnEnter;
        dgvResults.Columns.Clear();

        var colSelect = new DataGridViewCheckBoxColumn
        {
            Name = "colSelect",
            HeaderText = "Select",
            Width = 60,
            FillWeight = 50,
            FalseValue = false,
            TrueValue = true
        };

        var colSample = new DataGridViewTextBoxColumn
        {
            Name = "colSample",
            HeaderText = "Sample",
            FillWeight = 90,
            ReadOnly = true
        };

        var colRaw = new DataGridViewTextBoxColumn
        {
            Name = "colRaw",
            HeaderText = "Raw",
            FillWeight = 55,
            ReadOnly = true
        };

        var colDetection = new DataGridViewTextBoxColumn
        {
            Name = "colDetection",
            HeaderText = "Detect",
            FillWeight = 60,
            ReadOnly = true
        };

        var colLabel = new DataGridViewTextBoxColumn
        {
            Name = "colLabel",
            HeaderText = "Label",
            FillWeight = 55,
            ReadOnly = true
        };

        var colMask = new DataGridViewTextBoxColumn
        {
            Name = "colMask",
            HeaderText = "Mask",
            FillWeight = 55,
            ReadOnly = true
        };

        var colComplete = new DataGridViewTextBoxColumn
        {
            Name = "colComplete",
            HeaderText = "Complete",
            FillWeight = 65,
            ReadOnly = true
        };

        var colMissing = new DataGridViewTextBoxColumn
        {
            Name = "colMissing",
            HeaderText = "Missing",
            FillWeight = 140,
            ReadOnly = true
        };

        dgvResults.Columns.AddRange(colSelect, colSample, colRaw, colDetection, colLabel, colMask, colComplete, colMissing);
        ApplyPhase1GridStyle();
    }

    private string CreateTimestampedOutputFolder()
    {
        if (string.IsNullOrWhiteSpace(_selectedRootPath))
            throw new InvalidOperationException("Project folder is not selected.");

        if (!Directory.Exists(_selectedRootPath))
            throw new DirectoryNotFoundException($"Project folder does not exist: {_selectedRootPath}");

        string outputsRoot = Path.Combine(_selectedRootPath, "Outputs");
        Directory.CreateDirectory(outputsRoot);

        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string runOutputFolder = Path.Combine(outputsRoot, timestamp);
        Directory.CreateDirectory(runOutputFolder);

        LoggerHelper.Information(
            "MAINFORM: Created timestamped output folder. OutputsRoot={OutputsRoot}, RunFolder={RunFolder}",
            outputsRoot,
            runOutputFolder);

        return runOutputFolder;
    }

    private void BtnBrowse_Click(object? sender, EventArgs e)
    {
        LoggerHelper.Information("MAINFORM: Project folder browse clicked");
        AppLogger.Info("MainForm", "Project folder browse clicked");

        using var fbd = new FolderBrowserDialog
        {
            Description = "Select the main project folder",
            UseDescriptionForTitle = true
        };

        if (fbd.ShowDialog(this) != DialogResult.OK)
        {
            LoggerHelper.Information("MAINFORM: Project folder selection cancelled by user");
            AppLogger.Info("MainForm", "Project folder selection cancelled");
            return;
        }

        _selectedRootPath = fbd.SelectedPath;
        txtRootPath.Text = fbd.SelectedPath;
        ResetAnalysisWorkflowState("project folder selected");

        LoggerHelper.Information("MAINFORM: Project folder selected: {ProjectFolder}", _selectedRootPath);
        AppLogger.Info("MainForm", "Project loaded/selected. ProjectFolder={ProjectFolder}", _selectedRootPath);

        if (string.IsNullOrWhiteSpace(txtLabelFolder.Text))
            txtLabelFolder.Text = fbd.SelectedPath;

        if (string.IsNullOrWhiteSpace(txtMaskFolder.Text))
            txtMaskFolder.Text = fbd.SelectedPath;

        UpdateRawSourceDisplay();

        try
        {
            PopulateSampleFolderCandidates();
            PromptForSourceModeAfterProjectSelection();
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed while populating sample folder candidates for root {RootPath}", _selectedRootPath);
            MessageBox.Show(this,
                $"Failed to inspect project folder:\n{ex.Message}",
                "Folder Scan Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void PopulateSampleFolderCandidates()
    {
        LoggerHelper.Information("MAINFORM: Populating sample folder candidates. Root={RootPath}", _selectedRootPath);

        cboSampleFolder.BeginUpdate();
        try
        {
            cboSampleFolder.Items.Clear();
            _selectedSampleFolderPath = null;

            if (string.IsNullOrWhiteSpace(_selectedRootPath) || !Directory.Exists(_selectedRootPath))
                return;

            List<SampleFolderCandidate> candidates = _mapper.FindSampleImageFolders(_selectedRootPath);

            if (candidates.Count == 0)
            {
                cboSampleFolder.Items.Add(_selectedRootPath);
                cboSampleFolder.SelectedIndex = 0;
                _selectedSampleFolderPath = _selectedRootPath;
                return;
            }

            foreach (var candidate in candidates)
                cboSampleFolder.Items.Add(candidate);

            cboSampleFolder.SelectedIndex = 0;
        }
        finally
        {
            cboSampleFolder.EndUpdate();
            UpdateSelectedSampleFolderFromUi();
        }
    }


    private void PromptForSourceModeAfterProjectSelection()
    {
        if (string.IsNullOrWhiteSpace(_selectedRootPath) || !Directory.Exists(_selectedRootPath))
            return;

        bool hasZgtFiles = false;
        try
        {
            hasZgtFiles = Directory.EnumerateFiles(_selectedRootPath, "*.zgt", SearchOption.AllDirectories).Any();
        }
        catch
        {
            hasZgtFiles = false;
        }

        using var form = new SourceModeSelectionForm(hasZgtFiles);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        _rawSourceMode = form.UseZgtWorkflow ? RawSourceMode.ZgtGeneratedImages : RawSourceMode.ExistingImages;
        if (_rawSourceMode == RawSourceMode.ExistingImages)
        {
            _zgtRawImageFolder = null;
            UpdateSelectedSampleFolderFromUi();
            UpdateRawSourceDisplay();
            SaveWorkflowProgressSafe();
            return;
        }

        UpdateRawSourceDisplay();
        SaveWorkflowProgressSafe();
        BtnOpenZgtBatch.PerformClick();
    }

    private void UpdateSelectedSampleFolderFromUi()
    {
        if (cboSampleFolder.SelectedItem is SampleFolderCandidate candidate)
        {
            _selectedSampleFolderPath = candidate.FolderPath;           // keep full path internally
            cboSampleFolder.Text = candidate.DisplayName;               // show only last 2 folders
        }
        else if (cboSampleFolder.SelectedItem is string s && !string.IsNullOrWhiteSpace(s))
        {
            _selectedSampleFolderPath = s;
        }
        else
        {
            _selectedSampleFolderPath = _selectedRootPath;
        }

        LoggerHelper.Debug("MAINFORM: Selected sample folder updated to {CurrentFolder}", _selectedSampleFolderPath);
        UpdateRawSourceDisplay();
    }

    private void cboSampleFolder_SelectedIndexChanged(object? sender, EventArgs e)
    {
        UpdateSelectedSampleFolderFromUi();
        ResetAnalysisWorkflowState("sample folder changed");
    }

    private string GetProjectNameForCurrentRoot()
    {
        if (string.IsNullOrWhiteSpace(_selectedRootPath))
            return "Project";

        string normalized = Path.GetFullPath(_selectedRootPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        string name = Path.GetFileName(normalized);
        return string.IsNullOrWhiteSpace(name) ? "Project" : name;
    }

    private string GetSelectedSampleFolderOrRoot()
    {
        if (!string.IsNullOrWhiteSpace(_selectedSampleFolderPath) && Directory.Exists(_selectedSampleFolderPath))
            return _selectedSampleFolderPath;

        return _selectedRootPath ?? string.Empty;
    }

    private string GuessZgtInputFolder()
    {
        // The ZGT parser is now project-scoped: all automatic ZGT discovery
        // starts inside the selected project folder, never from an unrelated
        // previously-used folder. This keeps exported PNGs tied to the active
        // project and avoids accidental cross-project inputs.
        if (!string.IsNullOrWhiteSpace(_selectedRootPath) && Directory.Exists(_selectedRootPath))
            return _selectedRootPath;

        return string.Empty;
    }

    private bool HasUsableZgtRawFolder()
    {
        return !string.IsNullOrWhiteSpace(_zgtRawImageFolder)
            && Directory.Exists(_zgtRawImageFolder)
            && FolderContainsSupportedImage(_zgtRawImageFolder);
    }

    private string GetActiveRawScanFolder()
    {
        // In ZGT mode, parser-exported PNGs are the authoritative raw source.
        // Do not silently fall back to an unrelated selected image folder.
        if (_rawSourceMode == RawSourceMode.ZgtGeneratedImages)
        {
            if (HasUsableZgtRawFolder())
                return _zgtRawImageFolder!;

            if (!string.IsNullOrWhiteSpace(_selectedRootPath))
            {
                string defaultZgtExport = Path.Combine(_selectedRootPath, "_ZgtExportedPng");
                if (Directory.Exists(defaultZgtExport) && FolderContainsSupportedImage(defaultZgtExport))
                {
                    ActivateZgtRawImageFolder(defaultZgtExport);
                    return defaultZgtExport;
                }
            }

            return string.Empty;
        }

        if (HasUsableZgtRawFolder())
            return _zgtRawImageFolder!;

        return GetSelectedSampleFolderOrRoot();
    }

    private void ActivateZgtRawImageFolder(string outputFolder)
    {
        if (string.IsNullOrWhiteSpace(outputFolder) || !Directory.Exists(outputFolder))
            return;

        _rawSourceMode = RawSourceMode.ZgtGeneratedImages;
        _zgtRawImageFolder = outputFolder;
        _selectedSampleFolderPath = outputFolder;

        // Keep the raw input visible/editable in the main sample folder combo.
        // The control remains Designer-owned; this only updates its data items.
        bool alreadyPresent = false;
        for (int i = 0; i < cboSampleFolder.Items.Count; i++)
        {
            string? existingPath = cboSampleFolder.Items[i] switch
            {
                SampleFolderCandidate candidate => candidate.FolderPath,
                string text => text,
                _ => null
            };

            if (string.Equals(existingPath, outputFolder, StringComparison.OrdinalIgnoreCase))
            {
                cboSampleFolder.SelectedIndex = i;
                alreadyPresent = true;
                break;
            }
        }

        if (!alreadyPresent)
        {
            var candidate = new SampleFolderCandidate
            {
                FolderPath = outputFolder,
                RawCount = Directory.EnumerateFiles(outputFolder, "*.*", SearchOption.TopDirectoryOnly)
                    .Count(path => IsWizardSupportedImageName(Path.GetFileName(path))),
                PositionedImageCount = Directory.EnumerateFiles(outputFolder, "*.*", SearchOption.TopDirectoryOnly)
                    .Count(path => IsWizardSupportedImageName(Path.GetFileName(path)))
            };

            cboSampleFolder.Items.Insert(0, candidate);
            cboSampleFolder.SelectedIndex = 0;
        }

        UpdateRawSourceDisplay();
        SaveWorkflowProgressSafe();
    }

    private Dictionary<string, SampleEntry>? GetCurrentProjectEntries()
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
            return null;

        string currentProjectName = GetProjectNameForCurrentRoot();
        if (_currentMapping.TryGetValue(currentProjectName, out var exact))
            return exact;

        return _currentMapping.Values.FirstOrDefault();
    }

    private void RefreshResultsGrid()
    {
        LoggerHelper.Debug("MAINFORM: RefreshResultsGrid called");

        dgvResults.Rows.Clear();
        ClearPreviewImages();
        chkMaskAvailable.Checked = false;
        _selectedGridSample = null;
        UpdatePreviewButtonsState();

        var samples = GetCurrentProjectEntries();
        if (samples is null || samples.Count == 0)
        {
            LoggerHelper.Warning("MAINFORM: RefreshResultsGrid - no project entries available");
            lblGridStatus.Text = "Samples shown: 0";
            RefreshSampleCards();
            UpdateWarningsTab();
            UpdatePhase1StatusCards();
            UpdateReviewCardsButtonState();
            return;
        }

        foreach (var sample in samples.Values.OrderBy(s => s.Position, SamplePositionComparer.Instance))
        {
            int rowIndex = dgvResults.Rows.Add(
                false,
                sample.Position,
                BoolText(sample.RawPath),
                BoolText(sample.DetectionPath),
                BoolText(sample.LabelPath),
                BoolText(sample.MaskPath),
                sample.IsComplete ? "Yes" : "No",
                GetMissingPartsText(sample));

            var row = dgvResults.Rows[rowIndex];
            row.Tag = sample;
            ApplyRowStyle(row, sample);
        }

        lblGridStatus.Text = $"Samples shown: {samples.Count}";
        RefreshSampleCards();
        UpdateWarningsTab();
        UpdatePhase1StatusCards();
        UpdateReviewCardsButtonState();

        if (dgvResults.Rows.Count > 0)
        {
            dgvResults.ClearSelection();
            dgvResults.Rows[0].Selected = true;
            UpdatePreviewFromSelectedRow();
        }
    }


    private void RefreshSampleCards()
    {
        if (flowSampleCards is null)
            return;

        flowSampleCards.SuspendLayout();
        try
        {
            foreach (Control old in flowSampleCards.Controls)
                old.Dispose();
            flowSampleCards.Controls.Clear();

            var samples = GetCurrentProjectEntries();
            if (samples is null || samples.Count == 0)
            {
                flowSampleCards.Controls.Add(CreateSampleCardsEmptyLabel("No samples mapped yet. Run Scan and map to create sample cards."));
                return;
            }

            var store = GetRoiCorrectionStoreSafe();
            var orderedSamples = samples.Values.OrderBy(s => s.Position, SamplePositionComparer.Instance).ToList();
            var visibleSamples = chkShowSelectedCardsOnly?.Checked == true
                ? orderedSamples.Where(IsSampleCheckedForOutput).ToList()
                : orderedSamples;

            if (visibleSamples.Count == 0 && chkShowSelectedCardsOnly?.Checked == true)
            {
                flowSampleCards.Controls.Add(CreateSampleCardsEmptyLabel("No selected samples. Select rows in the Mapping Table or use Select all."));
                return;
            }

            foreach (var sample in visibleSamples)
            {
                var card = new SampleDetectionCardControl();
                bool selectedForOutput = IsSampleCheckedForOutput(sample);
                card.SetData(sample, store?.Get(sample.Project, sample.Position), FindCompositeResultForSample(sample), selectedForOutput: selectedForOutput);
                card.SampleSelected += (_, selected) => SelectSampleInGrid(selected);
                card.ReviewRequested += (_, selected) => OpenRoiReviewForSample(selected);
                flowSampleCards.Controls.Add(card);
            }
        }
        finally
        {
            flowSampleCards.ResumeLayout(true);
        }
    }

    private static Label CreateSampleCardsEmptyLabel(string text)
    {
        return new Label
        {
            Text = text,
            ForeColor = UiMuted,
            AutoSize = false,
            Size = new Size(560, 42),
            Padding = new Padding(8),
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private CompositeRenderResult? FindCompositeResultForSample(SampleEntry sample)
    {
        if (_lastCompositeResults.Count == 0)
            return null;

        string normalizedPosition = NormalizeSamplePosition(sample.Position);
        var byPosition = _lastCompositeResults.LastOrDefault(r => NormalizeSamplePosition(r.SampleName) == normalizedPosition);
        if (byPosition is not null)
            return byPosition;

        if (!string.IsNullOrWhiteSpace(sample.RawPath))
        {
            string rawName = Path.GetFileNameWithoutExtension(sample.RawPath);
            return _lastCompositeResults.LastOrDefault(r => string.Equals(r.SampleName, rawName, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static string NormalizeSamplePosition(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        Match match = Regex.Match(value, @"X\s*(\d+)\s*Y\s*(\d+)", RegexOptions.IgnoreCase);
        if (!match.Success)
            return value.Trim().ToUpperInvariant();
        return $"X{match.Groups[1].Value} Y{match.Groups[2].Value}".ToUpperInvariant();
    }


    private bool IsSampleCheckedForOutput(SampleEntry sample)
    {
        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.IsNewRow || row.Tag is not SampleEntry entry)
                continue;

            bool sameSample = ReferenceEquals(entry, sample) ||
                (string.Equals(entry.Position, sample.Position, StringComparison.OrdinalIgnoreCase) &&
                 string.Equals(entry.Project, sample.Project, StringComparison.OrdinalIgnoreCase));
            if (!sameSample)
                continue;

            return row.Cells["colSelect"].Value is bool b && b;
        }

        return false;
    }

    private void chkShowSelectedCardsOnly_CheckedChanged(object? sender, EventArgs e)
    {
        RefreshSampleCards();
    }

    private void SelectSampleInGrid(SampleEntry sample)
    {
        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.Tag is not SampleEntry entry)
                continue;

            bool sameSample = ReferenceEquals(entry, sample) ||
                (string.Equals(entry.Position, sample.Position, StringComparison.OrdinalIgnoreCase) &&
                 string.Equals(entry.Project, sample.Project, StringComparison.OrdinalIgnoreCase));
            if (!sameSample)
                continue;

            dgvResults.ClearSelection();
            row.Selected = true;
            dgvResults.CurrentCell = row.Cells[0];
            AppLogger.Info("MainForm", "Card selected. Position={Position}", sample.Position);
            UpdatePreviewFromSelectedRow();
            return;
        }

        _selectedGridSample = sample;
        lblPreviewSample.Text = $"Selected sample: {sample.Position}";
        LoadPreviewImage(picRawPreview, sample.RawPath);
        LoadPreviewImage(picLabelPreview, sample.LabelPath);
        chkMaskAvailable.Checked = !string.IsNullOrWhiteSpace(sample.MaskPath);
        UpdatePreviewButtonsState();
    }

    private void OpenRoiReviewForSample(SampleEntry sample)
    {
        SelectSampleInGrid(sample);
        if (sample is null || string.IsNullOrWhiteSpace(sample.RawPath) || !File.Exists(sample.RawPath))
        {
            MessageBox.Show(this, "Select a sample with a raw image before opening ROI review.", "No raw image", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplySelectedSampleType();
        using var form = new SampleRoiReviewForm(sample, GetSelectedSampleType(), _selectedRootPath);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            RecalculateCompositeForSampleIfPossible(sample);
            RefreshResultsGrid();
            EvaluateWorkflowProgress();
        }
    }

    private void RecalculateCompositeForSampleIfPossible(SampleEntry sample)
    {
        try
        {
            var previous = FindCompositeResultForSample(sample);
            if (previous is null)
                return;

            if (!sample.IsComplete || string.IsNullOrWhiteSpace(sample.RawPath) || string.IsNullOrWhiteSpace(sample.LabelPath) || string.IsNullOrWhiteSpace(sample.MaskPath))
                return;

            string outputPath = previous.OutputPath;
            if (string.IsNullOrWhiteSpace(outputPath))
                return;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            SampleRoiCorrection? roiCorrection = GetRoiCorrectionStoreSafe()?.Get(sample.Project, sample.Position);
            CompositeRenderResult updated = _combiner.CreateAnnotatedComposite(
                rawPath: sample.RawPath,
                labelPath: sample.LabelPath,
                maskPath: sample.MaskPath,
                outputPath: outputPath,
                detectionImagePath: sample.DetectionPath,
                labelScale: 0.24f,
                bottomMargin: 50,
                sidePadding: 50,
                labelBrightnessBoost: 0.85f,
                labelThreshold: 95,
                contrastStretch: 2.3f,
                maskThreshold: 20,
                roiCorrection: roiCorrection);

            int index = _lastCompositeResults.FindIndex(r => ReferenceEquals(r, previous) || string.Equals(r.OutputPath, previous.OutputPath, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
                _lastCompositeResults[index] = updated;
            else
                _lastCompositeResults.Add(updated);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Could not recalculate composite after ROI change for {Position}. {Error}", sample.Position, ex.Message);
        }
    }

    private void RecalculateCompositeResultsForSamplesIfPossible(IEnumerable<SampleEntry> samples)
    {
        if (_lastCompositeResults.Count == 0)
            return;

        foreach (var sample in samples)
            RecalculateCompositeForSampleIfPossible(sample);

        RefreshSampleCards();
        UpdateWarningsTab();
    }

    private void UpdateWarningsTab()
    {
        if (txtWarningsLog is null)
            return;

        var sb = new StringBuilder();
        var samples = GetCurrentProjectEntries();
        if (samples is not null)
        {
            foreach (var sample in samples.Values.OrderBy(s => s.Position, SamplePositionComparer.Instance))
            {
                var missing = GetMissingPartsText(sample);
                if (missing != "-")
                    sb.AppendLine($"{sample.Position}: missing {missing}.");

                var correction = GetRoiCorrectionStoreSafe()?.Get(sample.Project, sample.Position);
                if (correction?.ManualAdjusted == true)
                    sb.AppendLine($"{sample.Position}: manual ROI override active; recalculation should use the corrected active ROI.");
            }
        }

        foreach (var result in _lastCompositeResults)
        {
            if (result.DetectionFailed)
                sb.AppendLine($"{result.SampleName}: detection failed — {result.FailureReason}");
            if (result.DetectionWarnings is { Count: > 0 })
            {
                foreach (string warning in result.DetectionWarnings)
                    sb.AppendLine($"{result.SampleName}: {warning}");
            }
        }

        txtWarningsLog.Text = sb.Length == 0 ? "No warnings yet." : sb.ToString();
    }

    private void ApplyRowStyle(DataGridViewRow row, SampleEntry sample)
    {
        Color yesColor = Color.FromArgb(20, 83, 45);
        Color noColor = Color.FromArgb(127, 29, 29);
        Color rowGreen = Color.FromArgb(22, 41, 38);
        Color rowRed = Color.FromArgb(45, 33, 41);

        row.DefaultCellStyle.BackColor = sample.IsComplete ? rowGreen : rowRed;
        row.DefaultCellStyle.ForeColor = UiText;
        row.DefaultCellStyle.SelectionBackColor = UiAccentDark;
        row.DefaultCellStyle.SelectionForeColor = Color.White;

        ApplyStatusCellStyle(row.Cells["colRaw"], !string.IsNullOrWhiteSpace(sample.RawPath), yesColor, noColor);
        ApplyStatusCellStyle(row.Cells["colDetection"], !string.IsNullOrWhiteSpace(sample.DetectionPath), Color.FromArgb(14, 116, 144), Color.FromArgb(55, 65, 81));
        ApplyStatusCellStyle(row.Cells["colLabel"], !string.IsNullOrWhiteSpace(sample.LabelPath), yesColor, noColor);
        ApplyStatusCellStyle(row.Cells["colMask"], !string.IsNullOrWhiteSpace(sample.MaskPath), yesColor, noColor);
        ApplyStatusCellStyle(row.Cells["colComplete"], sample.IsComplete, yesColor, noColor);

        if (!sample.IsComplete)
        {
            row.Cells["colMissing"].Style.BackColor = noColor;
            row.Cells["colMissing"].Style.ForeColor = Color.White;
            row.Cells["colMissing"].Style.SelectionBackColor = Color.FromArgb(185, 28, 28);
            row.Cells["colMissing"].Style.SelectionForeColor = Color.White;
        }
    }

    private static void ApplyStatusCellStyle(DataGridViewCell cell, bool ok, Color yesColor, Color noColor)
    {
        cell.Style.BackColor = ok ? yesColor : noColor;
        cell.Style.ForeColor = Color.White;
        cell.Style.SelectionBackColor = ok ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
        cell.Style.SelectionForeColor = Color.White;
        cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
    }

    private static string BoolText(string? path) => string.IsNullOrWhiteSpace(path) ? "No" : "Yes";

    private static string GetMissingPartsText(SampleEntry sample)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(sample.RawPath)) missing.Add("Raw");
        if (string.IsNullOrWhiteSpace(sample.LabelPath)) missing.Add("Label");
        if (string.IsNullOrWhiteSpace(sample.MaskPath)) missing.Add("Mask");
        return missing.Count == 0 ? "-" : string.Join(", ", missing);
    }

    private void LogMappingSummary(string stage)
    {
        if (_currentMapping is null)
        {
            LoggerHelper.Warning("MAINFORM: {Stage} - mapping is null", stage);
            return;
        }

        int totalProjects = _currentMapping.Count;
        int totalSamples = _currentMapping.Values.Sum(p => p.Count);
        int totalComplete = _currentMapping.Values.SelectMany(p => p.Values).Count(s => s.IsComplete);
        int totalRaw = _currentMapping.Values.SelectMany(p => p.Values).Count(s => !string.IsNullOrWhiteSpace(s.RawPath));
        int totalLabel = _currentMapping.Values.SelectMany(p => p.Values).Count(s => !string.IsNullOrWhiteSpace(s.LabelPath));
        int totalMask = _currentMapping.Values.SelectMany(p => p.Values).Count(s => !string.IsNullOrWhiteSpace(s.MaskPath));
        int totalDetection = _currentMapping.Values.SelectMany(p => p.Values).Count(s => !string.IsNullOrWhiteSpace(s.DetectionPath));

        LoggerHelper.Information(
            "MAINFORM: {Stage} mapping summary | Projects={ProjectCount}, Samples={SampleCount}, Raw={RawCount}, Detection={DetectionCount}, Labels={LabelCount}, Masks={MaskCount}, Complete={CompleteCount}",
            stage,
            totalProjects,
            totalSamples,
            totalRaw,
            totalDetection,
            totalLabel,
            totalMask,
            totalComplete);
    }

    private void UpdateRawSourceDisplay()
    {
        string? path;
        string text;

        if (!string.IsNullOrWhiteSpace(_zgtRawImageFolder) && Directory.Exists(_zgtRawImageFolder))
        {
            path = _zgtRawImageFolder;
            text = "Mode: ZGT → exported PNG raw source";
        }
        else if (!string.IsNullOrWhiteSpace(_selectedSampleFolderPath) && Directory.Exists(_selectedSampleFolderPath))
        {
            path = _selectedSampleFolderPath;
            text = _rawSourceMode == RawSourceMode.ZgtGeneratedImages
                ? "Mode: ZGT selected — export PNGs first"
                : "Mode: existing PNG/TIFF image folder";
        }
        else if (!string.IsNullOrWhiteSpace(_selectedRootPath) && Directory.Exists(_selectedRootPath))
        {
            path = _selectedRootPath;
            text = "Project folder";
        }
        else
        {
            path = null;
            text = "Raw source not set";
        }

        lnkRawSource.Text = text;
        lnkRawSource.Tag = path;
        toolTipMain.SetToolTip(lnkRawSource, path ?? text);
        lnkRawSource.Enabled = !string.IsNullOrWhiteSpace(path);
        UpdatePhase1StatusCards();
    }

    private void UpdateOutputFolderDisplay(string? latestOutputFolder)
    {
        txtOutputFolder.Text = latestOutputFolder ?? string.Empty;
        outLinklabel.Tag = latestOutputFolder;
        outLinklabel.Text = string.IsNullOrWhiteSpace(latestOutputFolder) ? "Open output folder" : "Open latest output folder";
        toolTipMain.SetToolTip(outLinklabel, latestOutputFolder ?? "No output folder created yet");
        UpdatePhase1StatusCards();
    }

    private bool AskWhetherToReplaceExistingRawImages(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string rawFolder)
    {
        var conflicts = _mapper.FindRawImageConflicts(mapping, rawFolder);
        if (conflicts.Count == 0)
            return true;

        var sb = new StringBuilder();
        sb.AppendLine("Multiple raw images with the same sample position were detected.");
        sb.AppendLine();
        sb.AppendLine("Yes = use ZGT-derived raw images");
        sb.AppendLine("No = keep the currently mapped raw images");
        sb.AppendLine();
        sb.AppendLine("Conflicts:");

        foreach (var c in conflicts.Take(10))
        {
            sb.AppendLine($"• {c.Position}");
            sb.AppendLine($"  Current: {Path.GetFileName(c.ExistingPath)} | created {c.ExistingCreatedLocal:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"  ZGT:     {Path.GetFileName(c.IncomingPath)} | created {c.IncomingCreatedLocal:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
        }

        if (conflicts.Count > 10)
            sb.AppendLine($"... and {conflicts.Count - 10} more conflict(s).");

        DialogResult choice = MessageBox.Show(
            this,
            sb.ToString(),
            "Raw image conflict detected",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button1);

        return choice == DialogResult.Yes;
    }

    private void MergeZgtExportsIntoCurrentMapping(bool overwriteExisting)
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
            return;

        if (string.IsNullOrWhiteSpace(_zgtRawImageFolder) || !Directory.Exists(_zgtRawImageFolder))
            return;

        try
        {
            int linked = _mapper.AttachRawImagesFromFolder(_currentMapping, _zgtRawImageFolder, overwriteExisting);
            UpdateRawSourceDisplay();
            RefreshResultsGrid();
            LogMappingSummary("After ZGT merge");

            MessageBox.Show(
                this,
                $"Scans successfully extracted from .zgt files\n\nMerged {linked} ZGT-derived raw image(s) into the current mapping.",
                "ZGT import complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed while merging ZGT-derived raw images from {ZgtRawFolder}", _zgtRawImageFolder);
            MessageBox.Show(
                this,
                $"Failed to merge ZGT-derived raw images:\n{ex.Message}",
                "ZGT Merge Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnOpenZgtBatch_Click(object? sender, EventArgs e)
    {
        _rawSourceMode = RawSourceMode.ZgtGeneratedImages;
        UpdateRawSourceDisplay();

        using var dlg = new ZgtBatchConvertForm
        {
            InitialInputFolder = GuessZgtInputFolder(),
            ProjectRootFolder = _selectedRootPath
        };

        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.LastResult is null || dlg.LastResult.Items.Count == 0)
            return;

        _lastZgtImportResult = dlg.LastResult;

        if (dlg.LastResult.IsDetectionExport)
        {
            _detectionImageFolder = dlg.LastResult.OutputFolder;
            txtDetectionFolder.Text = _detectionImageFolder;
            UpdateRawSourceDisplay();

            if (_currentMapping is not null && _currentMapping.Count > 0)
            {
                try
                {
                    int linked = _mapper.AttachDetectionImagesFromFolder(_currentMapping, _detectionImageFolder);
                    RefreshResultsGrid();
                    MessageBox.Show(this,
                        $"Detection-optimized C-scans exported and linked.\n\nLinked detection image(s): {linked}",
                        "Detection source ready",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    LoggerHelper.Error(ex, "MAINFORM: Failed while linking detection-optimized ZGT exports from {DetectionFolder}", _detectionImageFolder);
                    MessageBox.Show(this, $"Detection images were exported but could not be linked:\n{ex.Message}", "Detection Link Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(this,
                    "Detection-optimized C-scans successfully extracted from .zgt files\n\n" +
                    $"Detection image source:\n{_detectionImageFolder}\n\n" +
                    "Press 'Scan and Map Samples' when you are ready.",
                    "Detection source ready",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return;
        }

        ActivateZgtRawImageFolder(dlg.LastResult.OutputFolder);

        if (_currentMapping is not null && _currentMapping.Count > 0)
        {
            bool overwriteExisting = AskWhetherToReplaceExistingRawImages(_currentMapping, _zgtRawImageFolder);
            MergeZgtExportsIntoCurrentMapping(overwriteExisting);
        }
        else
        {
            MessageBox.Show(
                this,
                "Scans successfully extracted from .zgt files\n\n" +
                $"Active raw image source:\n{_zgtRawImageFolder}\n\n" +
                $"Project root remains:\n{_selectedRootPath}\n\n" +
                "Press 'Scan and Map Samples' when you are ready.",
                "ZGT import complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    private void BtnBrowseLabelFolder_Click(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select folder containing label images",
            UseDescriptionForTitle = true
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
            txtLabelFolder.Text = fbd.SelectedPath;
    }

    private void BtnAutoFindLabels_Click(object? sender, EventArgs e)
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            MessageBox.Show(this, "Please scan first.", "No mapping", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string labelSearchFolder = !string.IsNullOrWhiteSpace(txtLabelFolder.Text)
            ? txtLabelFolder.Text.Trim()
            : (_selectedRootPath ?? string.Empty);

        if (string.IsNullOrWhiteSpace(labelSearchFolder) || !Directory.Exists(labelSearchFolder))
        {
            MessageBox.Show(this, "Please select a valid labels folder or project root first.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            int linked = _mapper.AttachLabelsFromFolder(_currentMapping, labelSearchFolder);
            RefreshResultsGrid();
            LogMappingSummary("After label attach");

            MessageBox.Show(this, $"Auto-find complete.\nLinked {linked} label files from:\n{labelSearchFolder}", "Labels linked",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Auto-find labels failed for folder {LabelFolder}", labelSearchFolder);
            MessageBox.Show(this,
                $"Failed to attach labels:\n{ex.Message}",
                "Label Attach Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnBrowseMaskFolder_Click(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select folder containing mask images (BinaryImageall / MaskedImageall)",
            UseDescriptionForTitle = true
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
            txtMaskFolder.Text = fbd.SelectedPath;
    }

    private void BtnAutoFindMasks_Click(object? sender, EventArgs e)
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            MessageBox.Show(this, "Please scan first.", "No mapping", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string maskSearchFolder = !string.IsNullOrWhiteSpace(txtMaskFolder.Text)
            ? txtMaskFolder.Text.Trim()
            : (_selectedRootPath ?? string.Empty);

        if (string.IsNullOrWhiteSpace(maskSearchFolder) || !Directory.Exists(maskSearchFolder))
        {
            MessageBox.Show(this, "Please select a valid masks folder or project root first.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            int linked = _mapper.AttachMasksFromFolder(_currentMapping, maskSearchFolder);
            RefreshResultsGrid();
            LogMappingSummary("After mask attach");

            MessageBox.Show(this, $"Auto-find complete.\nLinked {linked} mask files from:\n{maskSearchFolder}", "Masks linked",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Auto-find masks failed for folder {MaskFolder}", maskSearchFolder);
            MessageBox.Show(this,
                $"Failed to attach masks:\n{ex.Message}",
                "Mask Attach Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async void BtnScan_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Scan and Map clicked. ProjectRoot={ProjectRoot}", _selectedRootPath ?? "(none)");
        await RunScanAsync(showCompletionMessage: true, selectAllCompleteAfterScan: false);
    }

    private async Task<WizardActionResult> RunScanAsync(bool showCompletionMessage, bool selectAllCompleteAfterScan)
    {
        _scanMapCompleted = false;
        _delamMethodSelected = false;
        _colorAnalysisModeEnabled = false;
        _scanRunning = false;
        UpdateWorkflowButtonStates("scan requested");

        if (string.IsNullOrWhiteSpace(_selectedRootPath))
        {
            const string message = "Please select the main project folder first.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        if (!Directory.Exists(_selectedRootPath))
        {
            string message = $"Project folder does not exist:\n{_selectedRootPath}";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Invalid folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        string sampleFolder = GetActiveRawScanFolder();
        bool usingZgtRawSource = HasUsableZgtRawFolder()
            && string.Equals(sampleFolder, _zgtRawImageFolder, StringComparison.OrdinalIgnoreCase);

        AppLogger.Info("MainForm", "Scan started. ProjectRoot={ProjectRoot}, SampleFolder={SampleFolder}, UsingZgtRawSource={UsingZgtRawSource}",
            _selectedRootPath, sampleFolder, usingZgtRawSource);

        if (string.IsNullOrWhiteSpace(sampleFolder) || !Directory.Exists(sampleFolder))
        {
            const string message = "Please choose a valid raw image source or export PNGs from the ZGT parser first.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Missing raw image source", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        if (!FolderContainsSupportedImage(sampleFolder))
        {
            string message = $"The active raw image source does not contain supported positioned PNG/TIFF images:\n{sampleFolder}\n\nIf your input is ZGT, open the ZGT parser and export PNGs first.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "No raw images found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        ResetTransientRoiAndAnalysisStateForScan();
        _lastCompositeResults.Clear();
        UpdateReviewCardsButtonState();

        _scanRunning = true;
        UpdateWorkflowButtonStates("scan started");
        progressBar.Visible = true;
        progressBar.Style = ProgressBarStyle.Marquee;
        lblGridStatus.Text = "Scanning images and detecting sample boundaries...";
        btnScan.Enabled = false;
        UseWaitCursor = true;

        try
        {
            _currentMapping = await Task.Run(() => _mapper.ScanArchive(sampleFolder, GetProjectNameForCurrentRoot()));

            int linkedLabels = 0;
            int linkedMasks = 0;

            if (!string.IsNullOrWhiteSpace(txtLabelFolder.Text) && Directory.Exists(txtLabelFolder.Text.Trim()))
                linkedLabels = _mapper.AttachLabelsFromFolder(_currentMapping, txtLabelFolder.Text.Trim());

            if (!usingZgtRawSource && HasUsableZgtRawFolder())
            {
                bool overwriteExisting = AskWhetherToReplaceExistingRawImages(_currentMapping, _zgtRawImageFolder!);
                _mapper.AttachRawImagesFromFolder(_currentMapping, _zgtRawImageFolder!, overwriteExisting);
            }

            int linkedDetectionImages = 0;
            if (!string.IsNullOrWhiteSpace(_detectionImageFolder) && Directory.Exists(_detectionImageFolder))
                linkedDetectionImages = _mapper.AttachDetectionImagesFromFolder(_currentMapping, _detectionImageFolder);

            if (!string.IsNullOrWhiteSpace(txtMaskFolder.Text) && Directory.Exists(txtMaskFolder.Text.Trim()))
                linkedMasks = _mapper.AttachMasksFromFolder(_currentMapping, txtMaskFolder.Text.Trim());

            SampleType selectedSampleTypeForRoi = GetSelectedSampleType();
            int autoDetectedRoiMetadata = await Task.Run(() => RecordAutoDetectionMetadataForCurrentMapping(selectedSampleTypeForRoi));

            RefreshResultsGrid();
            LogMappingSummary("After full scan pipeline");
            UpdateRawSourceDisplay();

            int selectedAfterScan = selectAllCompleteAfterScan
                ? SelectAllCompleteSamplesInGrid()
                : GetSelectedSampleEntriesFromGrid().Count;

            var currentProject = GetCurrentProjectEntries();
            int totalSamples = currentProject?.Count ?? 0;
            int totalComplete = currentProject?.Values.Count(s => s.IsComplete) ?? 0;

            string message =
                $"Scan finished.\r\n\r\n" +
                $"Using raw image source ({(usingZgtRawSource ? "ZGT-exported PNGs" : "selected image folder")}):\r\n{sampleFolder}\r\n\r\n" +
                $"Found {totalSamples} samples\r\n" +
                $"{totalComplete} complete samples (raw + label + mask)\r\n" +
                $"Linked labels: {linkedLabels}\r\n" +
                $"Linked masks: {linkedMasks}\r\n" +
                $"Linked detection images: {linkedDetectionImages}\r\n" +
                $"Auto-detected ROI metadata recorded: {autoDetectedRoiMetadata}";

            if (selectAllCompleteAfterScan)
                message += $"\r\nSelected complete samples for output: {selectedAfterScan}";

            _scanMapCompleted = totalSamples > 0;
            _delamMethodSelected = false;
            _colorAnalysisModeEnabled = false;
            UpdateWorkflowButtonStates(_scanMapCompleted ? "scan completed successfully" : "scan completed with no samples");

            AppLogger.Info("MainForm", "Scan completed. ProjectRoot={ProjectRoot}, SampleFolder={SampleFolder}, TotalSamples={TotalSamples}, CompleteSamples={CompleteSamples}, LinkedLabels={LinkedLabels}, LinkedMasks={LinkedMasks}, LinkedDetectionImages={LinkedDetectionImages}, AutoDetectedRoiMetadata={AutoDetectedRoiMetadata}, ScanMapCompleted={ScanMapCompleted}",
                _selectedRootPath, sampleFolder, totalSamples, totalComplete, linkedLabels, linkedMasks, linkedDetectionImages, autoDetectedRoiMetadata, _scanMapCompleted);

            if (showCompletionMessage)
            {
                MessageBox.Show(
                    this,
                    message,
                    "Scan finished",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return new WizardActionResult
            {
                Success = true,
                Message = message,
                ProjectFolder = _selectedRootPath,
                SampleFolder = sampleFolder,
                LabelFolder = txtLabelFolder.Text?.Trim(),
                MaskFolder = txtMaskFolder.Text?.Trim(),
                LinkedLabels = linkedLabels,
                LinkedMasks = linkedMasks,
                TotalSamples = totalSamples,
                CompleteSamples = totalComplete,
                SelectedSamples = selectedAfterScan
            };
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex,
                "MAINFORM: Error during scanning. Root={RootPath}, SampleFolder={SampleFolder}, LabelFolder={LabelFolder}, MaskFolder={MaskFolder}, ZgtRawFolder={ZgtRawFolder}",
                _selectedRootPath,
                sampleFolder,
                txtLabelFolder.Text,
                txtMaskFolder.Text,
                _zgtRawImageFolder);
            AppLogger.Error("MainForm", ex, "Scan failed. ProjectRoot={ProjectRoot}, SampleFolder={SampleFolder}, LabelFolder={LabelFolder}, MaskFolder={MaskFolder}, ZgtRawFolder={ZgtRawFolder}",
                _selectedRootPath, sampleFolder, txtLabelFolder.Text, txtMaskFolder.Text, _zgtRawImageFolder);

            string message = $"Error during scanning:\n{ex.Message}";
            _scanMapCompleted = false;
            UpdateWorkflowButtonStates("scan failed");

            if (showCompletionMessage)
                MessageBox.Show(this, message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            return WizardActionResult.Fail(message);
        }
        finally
        {
            _scanRunning = false;
            progressBar.Visible = false;
            btnScan.Enabled = true;
            UseWaitCursor = false;
            UpdateWorkflowButtonStates("scan finished cleanup");
        }
    }


    private void ResetTransientRoiAndAnalysisStateForScan()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_selectedRootPath))
                return;

            // Scan-and-map starts a fresh ROI review session. Presets are intentionally
            // persistent, but manual sample-boundary overrides and stale analysis results
            // must not carry into a new scan.
            GetRoiCorrectionStoreSafe()?.Clear(saveImmediately: true);
            new DelamAnalysisStore(_selectedRootPath).Clear(saveImmediately: true);
            LoggerHelper.Information("MAINFORM: Cleared transient ROI overrides and analysis results before scan. ProjectRoot={ProjectRoot}", _selectedRootPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Could not clear transient ROI/analysis state before scan. Error={Error}", ex.Message);
        }
    }


    private int RecordAutoDetectionMetadataForCurrentMapping(SampleType sampleType)
    {
        try
        {
            var entries = GetCurrentProjectEntries();
            if (entries is null || entries.Count == 0)
                return 0;

            var store = GetRoiCorrectionStoreSafe();
            if (store is null)
                return 0;

            var records = new List<(SampleEntry Sample, RoiDetectionRecord Record)>();

            foreach (var sample in entries.Values)
            {
                if (string.IsNullOrWhiteSpace(sample.RawPath) || !File.Exists(sample.RawPath))
                    continue;

                // Do not replace manually overridden corrections. Scan-time metadata is only for
                // samples that have not been explicitly overridden by the user.
                var existingCorrection = store.Get(sample.Project, sample.Position);
                if (RoiReviewPolicy.HasManualOverride(existingCorrection))
                    continue;

                string detectionPath = !string.IsNullOrWhiteSpace(sample.DetectionPath) && File.Exists(sample.DetectionPath)
                    ? sample.DetectionPath
                    : sample.RawPath;

                try
                {
                    var detection = SamFinalRoiDetector.Detect(detectionPath, sampleType, null, null, saveDebugOverlays: false, saveFinalReviewOverlay: false);
                    using var img = Image.FromFile(detectionPath);
                    var record = new RoiDetectionRecord
                    {
                        Project = sample.Project,
                        Position = sample.Position,
                        ImagePath = detectionPath,
                        ImageSize = img.Size,
                        Detection = detection,
                        FailureReason = detection.FailureReason
                    };

                    if (detection.Success)
                        record.AutoRect = SampleRoiUtility.Clamp(SampleRoiUtility.ToDrawingRect(detection.SampleRect), img.Width, img.Height);

                    records.Add((sample, record));
                }
                catch (Exception exSample)
                {
                    LoggerHelper.Warning("MAINFORM: Auto ROI area-reference detection skipped for {Position}. Error={Error}", sample.Position, exSample.Message);
                }
            }

            var batchStats = RoiConfidenceService.BuildBatchStatistics(records.Select(x => x.Record));
            int accepted = 0;

            bool wroteMetadata = false;
            foreach (var item in records)
            {
                var sample = item.Sample;
                var record = item.Record;

                if (!record.Success)
                {
                    store.Upsert(new SampleRoiCorrection
                    {
                        Project = sample.Project,
                        Position = sample.Position,
                        ImageFileName = Path.GetFileName(record.ImagePath ?? string.Empty),
                        ImagePath = record.ImagePath,
                        Kind = SampleRoiCorrectionKind.None,
                        Reviewed = false,
                        ManualAdjusted = false,
                        DetectionConfidence = 0,
                        DetectionConfidenceLevel = "Failed",
                        Notes = string.IsNullOrWhiteSpace(record.FailureReason)
                            ? "Automatic sample-boundary detection failed. Manual review is required."
                            : record.FailureReason,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    }, saveImmediately: false);
                    wroteMetadata = true;
                    continue;
                }

                var confidence = RoiConfidenceService.Evaluate(record, sampleType, batchStats);
                bool requiresManualReview = RoiReviewPolicy.RequiresManualReview(confidence);
                bool reviewRecommended = RoiReviewPolicy.ReviewRecommended(confidence);

                Rectangle active = record.AutoRect;
                Rectangle tsv = SampleRoiUtility.DeriveTsvRect(active, sampleType, record.ImageSize);
                store.Upsert(new SampleRoiCorrection
                {
                    Project = sample.Project,
                    Position = sample.Position,
                    ImageFileName = Path.GetFileName(record.ImagePath),
                    ImagePath = record.ImagePath,
                    Kind = SampleRoiCorrectionKind.AutoDetected,
                    Reviewed = false,
                    ManualAdjusted = false,
                    AutoRect = active,
                    ActiveRect = active,
                    RecalculatedTsvRect = tsv,
                    DetectionConfidence = confidence.Score,
                    DetectionConfidenceLevel = confidence.Level,
                    Notes = requiresManualReview
                        ? "Manual review required because preset similarity is below 80% or batch-area deviation exceeds 25%."
                        : reviewRecommended
                            ? "Review recommended because batch-area deviation is between 15% and 25%."
                            : "Auto-detected during scan. Manual override has not been performed.",
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                }, saveImmediately: false);
                wroteMetadata = true;

                accepted++;
            }

            if (wroteMetadata)
                store.Save();
            return accepted;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("MAINFORM: Auto ROI metadata recording failed. {Error}", ex.Message);
            return 0;
        }
    }

    private List<string> GetSelectedPositionsFromGrid()
    {
        var positions = new List<string>();

        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.IsNewRow)
                continue;

            bool isSelected = row.Cells["colSelect"].Value is bool b && b;
            if (!isSelected)
                continue;

            if (row.Tag is SampleEntry entry)
                positions.Add(entry.Position);
        }

        return positions;
    }

    private void BtnSaveJson_Click(object? sender, EventArgs e)
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            MessageBox.Show(this, "No mapping available. Please scan first.", "No data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = "JSON files (*.json)|*.json",
            FileName = $"sample_mapping_{DateTime.Now:yyyyMMdd_HHmmss}.json",
            Title = "Save sample mapping"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var exportObject = new
            {
                exportedAt = DateTime.Now,
                sampleType = GetSelectedSampleType().ToString(),
                projectRoot = _selectedRootPath,
                sampleFolder = GetSelectedSampleFolderOrRoot(),
                rawSourceFolder = lnkRawSource.Tag as string,
                selectedPositions = GetSelectedPositionsFromGrid(),
                mapping = _currentMapping
            };

            string json = JsonSerializer.Serialize(exportObject, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(sfd.FileName, json);

            LoggerHelper.Information("MAINFORM: Mapping exported to JSON successfully: {JsonPath}", sfd.FileName);
            MessageBox.Show(this, "Mapping exported successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed to export mapping to JSON at path {JsonPath}", sfd.FileName);
            MessageBox.Show(this,
                $"Failed to export mapping:\n{ex.Message}",
                "JSON Export Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void BtnBrowseOutput_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(this,
            "Output folders are now created automatically under the selected project folder in Outputs\\<timestamp>.",
            "Output folder is automatic",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }


    private async void btnAnalyzeDelam_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Analyse Delam clicked. ProjectRoot={ProjectRoot}, MappingCount={MappingCount}, ScanMapCompleted={ScanMapCompleted}",
            _selectedRootPath ?? "(none)", _currentMapping?.Count ?? 0, _scanMapCompleted);

        if (!_scanMapCompleted)
        {
            AppLogger.Warning("MainForm", "Analyse Delam ignored because Scan and Map has not completed successfully.");
            MessageBox.Show(this, "Run Scan and map successfully before analysing delamination.", "Scan required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            UpdateWorkflowButtonStates("analyse delam blocked before scan");
            return;
        }

        DelamAnalysisMethod? method = PromptForDelamAnalysisMethod();
        if (method is null)
        {
            _delamMethodSelected = false;
            _colorAnalysisModeEnabled = false;
            UpdateWorkflowButtonStates("delam method prompt cancelled");
            return;
        }

        _delamMethodSelected = true;
        _colorAnalysisModeEnabled = method.Value == DelamAnalysisMethod.ColorRange;
        UpdateWorkflowButtonStates($"delam method selected: {method.Value}");

        var result = await RunDelamAnalysisAsync(method.Value, showCompletionMessage: true, autoOpenReviewForm: true, autoSelectCompleteIfNone: true);
        AppLogger.Info("MainForm", "Analyse Delam workflow finished. Method={Method}, Success={Success}, Message={Message}",
            method.Value, result.Success, result.Message);
    }

    private DelamAnalysisMethod? PromptForDelamAnalysisMethod()
    {
        AppLogger.Info("MainForm", "Delam method prompt shown.");
        DialogResult choice = MessageBox.Show(
            this,
            "Choose the delamination analysis method.\r\n\r\n" +
            "Yes = Mask-based analysis\r\n" +
            "No = Color-based/manual color analysis\r\n" +
            "Cancel = Stop",
            "Choose delam analysis method",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);

        if (choice == DialogResult.Cancel)
        {
            AppLogger.Info("MainForm", "Delam method prompt cancelled.");
            return null;
        }

        var method = choice == DialogResult.Yes ? DelamAnalysisMethod.Mask : DelamAnalysisMethod.ColorRange;
        LoggerHelper.Information("MAINFORM: Delamination analysis method selected: {Method}", method);
        AppLogger.Info("MainForm", "Delam method selected. Method={Method}", method == DelamAnalysisMethod.Mask ? "Mask" : "Color");
        return method;
    }

    private async Task<WizardActionResult> RunDelamAnalysisAsync(DelamAnalysisMethod method, bool showCompletionMessage, bool autoOpenReviewForm, bool autoSelectCompleteIfNone)
    {
        ApplySelectedSampleType();
        LoggerHelper.Information("MAINFORM: Analyse Delamination requested. Project={ProjectRoot}, CurrentMappingCount={MappingCount}, Method={Method}",
            _selectedRootPath, _currentMapping?.Count ?? 0, method);

        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            const string message = "No mapping available. Please scan and map samples first.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "No data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        var selectedEntries = GetSelectedSampleEntriesFromGrid();
        if (selectedEntries.Count == 0 && autoSelectCompleteIfNone)
        {
            SelectAllSamplesWithRawInGrid();
            selectedEntries = GetSelectedSampleEntriesFromGrid();
        }

        LoggerHelper.Information("MAINFORM: Delamination analysis selected samples count={SelectedCount}", selectedEntries.Count);
        AppLogger.Info("MainForm", "Delam workflow started. Method={Method}, SelectedSamples={SelectedSamples}", method, selectedEntries.Count);

        if (selectedEntries.Count == 0)
        {
            const string message = "Please select samples to analyse.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        ColorDelamQuantificationSettings? colorSettings = null;
        if (method == DelamAnalysisMethod.ColorRange)
        {
            var setupResult = OpenManualColorQuantificationFromDelamWorkflow(selectedEntries);
            if (!setupResult.Success)
                return setupResult;

            colorSettings = ProjectColorSettingsStore.Load(_selectedRootPath);
            LoggerHelper.Information("MAINFORM: Loaded project color settings after manual color form. HasSettings={HasSettings}, HasPickedColor={HasPickedColor}",
                colorSettings is not null, colorSettings?.HasPickedColor == true);

            if (colorSettings is null || !colorSettings.HasPickedColor)
            {
                _colorAnalysisModeEnabled = false;
                UpdateWorkflowButtonStates("manual color settings missing after color workflow");
                AppLogger.Warning("MainForm", "Color-range analysis stopped because no project color range is saved.");
                return WizardActionResult.Fail("Color-range analysis stopped because no project color range is saved.");
            }
        }

        _delamAnalysisRunning = true;
        UpdateWorkflowButtonStates($"delam analysis started: {method}");
        progressBar.Visible = true;
        progressBar.Style = ProgressBarStyle.Marquee;
        lblGridStatus.Text = method == DelamAnalysisMethod.Mask
            ? "Analysing delamination using masks..."
            : "Analysing delamination using saved color range...";
        UseWaitCursor = true;

        var results = new List<DelamAnalysisResult>();
        try
        {
            string projectRoot = _selectedRootPath ?? string.Empty;
            SampleType sampleType = GetSelectedSampleType();
            var service = new DelamAnalysisService();
            var store = new DelamAnalysisStore(projectRoot);

            LoggerHelper.Information("MAINFORM: Starting batch delamination analysis. Count={Count}, Method={Method}, SampleType={SampleType}",
                selectedEntries.Count, method, sampleType);
            AppLogger.Info("MainForm", "Delam workflow batch calculation started. Method={Method}, SampleType={SampleType}, Count={Count}",
                method, sampleType, selectedEntries.Count);

            await Task.Run(() =>
            {
                int index = 0;
                foreach (var sample in selectedEntries)
                {
                    index++;
                    LoggerHelper.Information("MAINFORM: Analysing sample {Index}/{Total}: {Position}", index, selectedEntries.Count, sample.Position);
                    var result = service.AnalyzeSample(sample, sampleType, method, projectRoot, colorSettings);
                    lock (results) results.Add(result);
                    store.Upsert(result, saveImmediately: false);
                    LoggerHelper.Information("MAINFORM: Analysis result {Position}: Success={Success}, Whole={Whole:0.##}%, TSV={Tsv:0.##}%, Auto={Auto}, Final={Final}, Failure={Failure}",
                        result.Position, result.Success, result.WholeDelamPercent, result.TsvDelamPercent, result.AutoDecisionText, result.FinalDecisionText, result.FailureReason);
                }
                store.Save();
                LoggerHelper.Information("MAINFORM: Delamination analysis results saved for project {ProjectRoot}", projectRoot);
            });

            _lastCompositeResults.Clear();
            _lastCompositeResults.AddRange(results.Select(ToCompositeRenderResult));
            RefreshSampleCards();
            UpdateWarningsTab();

            int pass = results.Count(r => r.Success && !r.FinalFailed);
            int fail = results.Count(r => r.Success && r.FinalFailed);
            int analysisFailed = results.Count(r => !r.Success);
            LoggerHelper.Information("MAINFORM: Delamination analysis complete. Analysed={Analysed}, Pass={Pass}, Fail={Fail}, AnalysisFailed={AnalysisFailed}",
                results.Count, pass, fail, analysisFailed);
            AppLogger.Info("MainForm", "Delam workflow completed. Method={Method}, Analysed={Analysed}, Pass={Pass}, Fail={Fail}, AnalysisFailed={AnalysisFailed}",
                method, results.Count, pass, fail, analysisFailed);

            string message =
                $"Delamination analysis complete.\r\n\r\n" +
                $"Method: {(method == DelamAnalysisMethod.Mask ? "Mask" : "Color range")}\r\n" +
                $"Analysed: {results.Count}\r\n" +
                $"PASS: {pass}\r\n" +
                $"FAIL: {fail}\r\n" +
                $"Analysis failed: {analysisFailed}\r\n\r\n" +
                $"Fail rule: whole-sample delamination ≥ 5%.";

            if (showCompletionMessage)
                MessageBox.Show(this, message, "Analysis complete", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (autoOpenReviewForm)
            {
                LoggerHelper.Information("MAINFORM: Opening DelamAnalysisReviewForm after analysis. ResultCount={Count}", results.Count);
                using var review = new DelamAnalysisReviewForm(projectRoot, results);
                review.ShowDialog(this);
            }

            return new WizardActionResult
            {
                Success = true,
                Message = message,
                SelectedSamples = selectedEntries.Count,
                Processed = results.Count(r => r.Success),
                Failed = results.Count(r => !r.Success)
            };
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Delamination analysis failed");
            AppLogger.Error("MainForm", ex, "Delam workflow failed. Method={Method}, ProjectRoot={ProjectRoot}", method, _selectedRootPath ?? "(none)");
            string message = "Delamination analysis failed:\r\n" + ex.Message;
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Analysis error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return WizardActionResult.Fail(message);
        }
        finally
        {
            _delamAnalysisRunning = false;
            progressBar.Visible = false;
            UseWaitCursor = false;
            UpdateWorkflowButtonStates($"delam analysis finished: {method}");
        }
    }

    private WizardActionResult OpenManualColorQuantificationFromDelamWorkflow(List<SampleEntry> selectedEntries)
    {
        var first = selectedEntries.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s.RawPath) && File.Exists(s.RawPath));
        if (first is null)
        {
            _colorAnalysisModeEnabled = false;
            UpdateWorkflowButtonStates("manual color workflow no readable selected sample");
            AppLogger.Warning("MainForm", "Manual color quantification cannot open because no selected sample has a readable raw image.");
            return WizardActionResult.Fail("No selected sample has a readable raw image for color setup.");
        }

        try
        {
            _colorAnalysisModeEnabled = true;
            UpdateWorkflowButtonStates("manual color workflow selected");
            AppLogger.Info("MainForm", "Manual color quantification opened from Analyse Delam. Position={Position}, ProjectRoot={ProjectRoot}", first.Position, _selectedRootPath ?? "(none)");
            using var colorForm = new SamColorDelamQuantificationForm(first, GetSelectedSampleType(), _selectedRootPath);
            var dialogResult = colorForm.ShowDialog(this);

            if (dialogResult == DialogResult.OK)
            {
                AppLogger.Info("MainForm", "Manual color quantification confirmed from Analyse Delam. Position={Position}, SavedComposite={HasSavedComposite}",
                    first.Position, colorForm.SavedCompositeResult is not null);
                if (colorForm.SavedCompositeResult is not null)
                {
                    _lastCompositeResults.Add(colorForm.SavedCompositeResult);
                    UpdateReviewCardsButtonState();
                }
                return new WizardActionResult { Success = true, Message = "Manual color settings saved." };
            }

            _colorAnalysisModeEnabled = false;
            UpdateWorkflowButtonStates("manual color workflow cancelled");
            AppLogger.Info("MainForm", "Manual color quantification cancelled from Analyse Delam. Position={Position}, DialogResult={DialogResult}", first.Position, dialogResult);
            return WizardActionResult.Fail("Color-range analysis stopped because manual color quantification was not confirmed.");
        }
        catch (Exception ex)
        {
            _colorAnalysisModeEnabled = false;
            UpdateWorkflowButtonStates("manual color workflow failed");
            LoggerHelper.Error(ex, "MAINFORM: Manual color quantification failed during Analyse Delam workflow");
            AppLogger.Error("MainForm", ex, "Manual color quantification failed during Analyse Delam. Position={Position}", first.Position);
            return WizardActionResult.Fail("Manual color quantification failed: " + ex.Message);
        }
    }

    private static CompositeRenderResult ToCompositeRenderResult(DelamAnalysisResult result)
        => new(
            SampleName: result.Position,
            Success: result.Success,
            DetectionFailed: false,
            FailureReason: result.FailureReason,
            OutputPath: string.Empty,
            WholeDelamPercent: result.WholeDelamPercent,
            TsvDelamPercent: result.TsvDelamPercent,
            WholeDelamPixels: result.WholeDelamPixels,
            TsvDelamPixels: result.TsvDelamPixels,
            DetectionWarnings: result.Warnings,
            DetectionSourcePath: result.DetectionImagePath,
            UsedDetectionOptimizedSource: !string.IsNullOrWhiteSpace(result.DetectionImagePath),
            AnalysisMethod: result.MethodLabel,
            RoiDescription: result.RoiSource,
            ColorRuleDescription: result.ColorRuleDescription);

    private async void BtnCombine_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Export annotated PNGs clicked. ProjectRoot={ProjectRoot}", _selectedRootPath ?? "(none)");
        await RunCombineAsync(showCompletionMessage: true, autoOpenOutputFolder: true, autoSelectCompleteIfNone: false);
    }

    private async Task<WizardActionResult> RunCombineAsync(
        bool showCompletionMessage,
        bool autoOpenOutputFolder,
        bool autoSelectCompleteIfNone)
    {
        LoggerHelper.Information("MAINFORM: Export Annotated PNGs requested. ShowMessage={ShowMessage}, AutoOpen={AutoOpen}, AutoSelectIfNone={AutoSelectIfNone}",
            showCompletionMessage,
            autoOpenOutputFolder,
            autoSelectCompleteIfNone);
        AppLogger.Info("MainForm", "Export started/requested. ShowMessage={ShowMessage}, AutoOpen={AutoOpen}, AutoSelectIfNone={AutoSelectIfNone}",
            showCompletionMessage, autoOpenOutputFolder, autoSelectCompleteIfNone);

        ApplySelectedSampleType();
        LoggerHelper.Information("MAINFORM: Analyse Delamination requested. Project={ProjectRoot}, CurrentMappingCount={MappingCount}",
            _selectedRootPath, _currentMapping?.Count ?? 0);

        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            const string message = "No mapping available. Please scan first.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "No data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        var selectedEntries = GetSelectedSampleEntriesFromGrid();
        if (selectedEntries.Count == 0 && autoSelectCompleteIfNone)
        {
            SelectAllCompleteSamplesInGrid();
            selectedEntries = GetSelectedSampleEntriesFromGrid();
        }

        if (selectedEntries.Count == 0)
        {
            const string message = "Please select at least one analysed sample row to export.";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Nothing selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        string outFolder;
        try
        {
            outFolder = CreateTimestampedOutputFolder();
            UpdateOutputFolderDisplay(outFolder);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed to create timestamped output folder");
            string message = $"Could not create output folder automatically:\n{ex.Message}";
            if (showCompletionMessage)
            {
                MessageBox.Show(this,
                    message,
                    "Output Folder Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return WizardActionResult.Fail(message);
        }

        if (!EnsureLabelsForExport())
            return WizardActionResult.Fail("Export was stopped because labels were missing.");

        var analysisStore = new DelamAnalysisStore(_selectedRootPath ?? string.Empty);
        var selectedAnalysis = selectedEntries
            .Select(s => new { Sample = s, Result = analysisStore.Get(s.Project, s.Position) })
            .ToList();

        var missingAnalysis = selectedAnalysis.Where(x => x.Result is null || !x.Result.Success).Select(x => x.Sample.Position).ToList();
        if (missingAnalysis.Count > 0)
        {
            string message = "Some selected samples do not have completed analysis results. Run Analyse Delamination first.\r\n\r\n" +
                             "Missing/failed analysis: " + FormatPositionList(missingAnalysis);
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Analysis required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return WizardActionResult.Fail(message);
        }

        _exportRunning = true;
        progressBar.Visible = true;
        btnCombine.Enabled = false;
        UseWaitCursor = true;
        UpdateWorkflowButtonStates("export started");

        int processed = 0;
        int skippedIncomplete = 0;
        int failed = 0;
        var processedIds = new List<string>();
        var skippedIds = new List<string>();
        var failedIds = new List<string>();
        var renderResults = new List<CompositeRenderResult>();

        try
        {
            string projectName = GetCurrentProjectNameSafe();

            await Task.Run(() =>
            {
                string projOut = Path.Combine(outFolder, projectName, "Combined");
                Directory.CreateDirectory(projOut);

                foreach (var pair in selectedAnalysis)
                {
                    var sample = pair.Sample;
                    var analysis = pair.Result!;

                    if (string.IsNullOrWhiteSpace(sample.RawPath) || !File.Exists(sample.RawPath) ||
                        string.IsNullOrWhiteSpace(sample.LabelPath) || !File.Exists(sample.LabelPath))
                    {
                        skippedIncomplete++;
                        skippedIds.Add(sample.Position);
                        LoggerHelper.Warning("MAINFORM: Selected sample skipped because raw/label is incomplete. Position={Position}", sample.Position);
                        continue;
                    }

                    string safePos = sample.Position.Replace(" ", "_");
                    string outPath = Path.Combine(projOut, $"Annotated_{safePos}.png");

                    CompositeRenderResult renderResult = _combiner.CreateAnnotatedCompositeFromAnalysisResult(
                        rawPath: sample.RawPath,
                        labelPath: sample.LabelPath,
                        maskPath: sample.MaskPath,
                        outputPath: outPath,
                        analysis: analysis,
                        labelScale: 0.24f,
                        bottomMargin: 50,
                        sidePadding: 50,
                        labelBrightnessBoost: 0.85f,
                        labelThreshold: 95,
                        contrastStretch: 2.3f,
                        maskThreshold: 20);

                    renderResults.Add(renderResult);

                    if (renderResult.Success)
                    {
                        processed++;
                        processedIds.Add(sample.Position);
                    }
                    else
                    {
                        failed++;
                        failedIds.Add(sample.Position);
                        LoggerHelper.Warning("MAINFORM: Sample render failed. Position={Position}, Reason={Reason}",
                            sample.Position, renderResult.FailureReason);
                    }
                }
            });

            _lastCompositeResults.Clear();
            _lastCompositeResults.AddRange(renderResults);
            RefreshSampleCards();
            UpdateWarningsTab();
            UpdateReviewCardsButtonState();

            LoggerHelper.Information("MAINFORM: Combine completed successfully. Output folder: {OutFolder}", outFolder);
            AppLogger.Info("MainForm", "Export completed. OutputFolder={OutputFolder}, Selected={Selected}, Processed={Processed}, SkippedIncomplete={SkippedIncomplete}, Failed={Failed}",
                outFolder, selectedEntries.Count, processed, skippedIncomplete, failed);

            string message =
                $"Annotated PNG export complete.\r\n\r\n" +
                $"Selected: {selectedEntries.Count}\r\n" +
                $"Processed: {processed}\r\n" +
                $"Skipped incomplete: {skippedIncomplete}\r\n" +
                $"Failed: {failed}\r\n\r\n" +
                $"Output folder:\r\n{outFolder}";

            if (showCompletionMessage)
            {
                MessageBox.Show(this,
                    autoOpenOutputFolder
                        ? $"Selected: {selectedEntries.Count}\nProcessed: {processed}\nSkipped incomplete: {skippedIncomplete}\nFailed: {failed}\n\nOutput folder opened automatically."
                        : message,
                    "Done – Annotated PNGs Exported",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            if (autoOpenOutputFolder)
                OpenFolderIfExists(outFolder, "output folder");

            return new WizardActionResult
            {
                Success = true,
                Message = message,
                OutputFolder = outFolder,
                SelectedSamples = selectedEntries.Count,
                Processed = processed,
                SkippedIncomplete = skippedIncomplete,
                Failed = failed
            };
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Fatal error during combine pipeline");
            AppLogger.Error("MainForm", ex, "Export failed. ProjectRoot={ProjectRoot}, OutputFolder={OutputFolder}", _selectedRootPath ?? "(none)", outFolder);
            string message = $"Error exporting annotated PNGs:\n{ex.Message}";
            if (showCompletionMessage)
                MessageBox.Show(this, message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            return WizardActionResult.Fail(message);
        }
        finally
        {
            _exportRunning = false;
            progressBar.Visible = false;
            btnCombine.Enabled = true;
            UseWaitCursor = false;
            UpdateWorkflowButtonStates("export finished cleanup");
        }
    }

    private bool EnsureLabelsForExport()
    {
        if (_currentMapping is null)
            return false;

        bool anyMissingLabel = _currentMapping.Values
            .SelectMany(project => project.Values)
            .Any(sample => !string.IsNullOrWhiteSpace(sample.RawPath) &&
                           string.IsNullOrWhiteSpace(sample.LabelPath));

        if (!anyMissingLabel)
            return true;

        DialogResult choice = MessageBox.Show(
            this,
            "Some samples are missing label images.\r\n\r\n" +
            "Yes = Select a labels folder manually\r\n" +
            "No = Auto-find labels inside the chosen labels/project folder\r\n" +
            "Cancel = Stop",
            "Labels Missing",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);

        if (choice == DialogResult.Cancel)
            return false;

        if (choice == DialogResult.Yes)
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = "Select folder containing label images",
                UseDescriptionForTitle = true
            };

            if (fbd.ShowDialog(this) != DialogResult.OK)
                return false;

            txtLabelFolder.Text = fbd.SelectedPath;
            _mapper.AttachLabelsFromFolder(_currentMapping, fbd.SelectedPath);
            RefreshResultsGrid();
            return true;
        }

        string fallbackLabelFolder = !string.IsNullOrWhiteSpace(txtLabelFolder.Text)
            ? txtLabelFolder.Text.Trim()
            : (_selectedRootPath ?? string.Empty);

        if (string.IsNullOrWhiteSpace(fallbackLabelFolder) || !Directory.Exists(fallbackLabelFolder))
        {
            MessageBox.Show(this, "Labels/project folder is missing or invalid.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        _mapper.AttachLabelsFromFolder(_currentMapping, fallbackLabelFolder);
        RefreshResultsGrid();
        return true;
    }


    private bool EnsureLabelsAndMasksForCombine()
    {
        if (_currentMapping is null)
            return false;

        bool anyMissingLabel = _currentMapping.Values
            .SelectMany(project => project.Values)
            .Any(sample => !string.IsNullOrWhiteSpace(sample.RawPath) &&
                           string.IsNullOrWhiteSpace(sample.LabelPath));

        if (anyMissingLabel)
        {
            DialogResult choice = MessageBox.Show(
                this,
                "Some samples are missing labels.\n\n" +
                "Yes = Select a labels folder manually\n" +
                "No = Auto-find labels inside the chosen labels/project folder\n" +
                "Cancel = Stop",
                "Labels Missing",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (choice == DialogResult.Cancel)
                return false;

            if (choice == DialogResult.Yes)
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = "Select folder containing label images",
                    UseDescriptionForTitle = true
                };

                if (fbd.ShowDialog(this) != DialogResult.OK)
                    return false;

                txtLabelFolder.Text = fbd.SelectedPath;

                try
                {
                    _mapper.AttachLabelsFromFolder(_currentMapping, fbd.SelectedPath);
                    RefreshResultsGrid();
                }
                catch (Exception ex)
                {
                    LoggerHelper.Error(ex, "MAINFORM: Failed to attach labels during combine");
                    MessageBox.Show(this, $"Failed to attach labels:\n{ex.Message}", "Label Attach Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            else
            {
                string fallbackLabelFolder = !string.IsNullOrWhiteSpace(txtLabelFolder.Text)
                    ? txtLabelFolder.Text.Trim()
                    : (_selectedRootPath ?? string.Empty);

                if (string.IsNullOrWhiteSpace(fallbackLabelFolder) || !Directory.Exists(fallbackLabelFolder))
                {
                    MessageBox.Show(this, "Labels/project folder is missing or invalid.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                try
                {
                    _mapper.AttachLabelsFromFolder(_currentMapping, fallbackLabelFolder);
                    RefreshResultsGrid();
                }
                catch (Exception ex)
                {
                    LoggerHelper.Error(ex, "MAINFORM: Failed to auto-attach labels during combine");
                    MessageBox.Show(this, $"Failed to attach labels:\n{ex.Message}", "Label Attach Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        bool anyMissingMask = _currentMapping.Values
            .SelectMany(project => project.Values)
            .Any(sample => !string.IsNullOrWhiteSpace(sample.RawPath) &&
                           !string.IsNullOrWhiteSpace(sample.LabelPath) &&
                           string.IsNullOrWhiteSpace(sample.MaskPath));

        if (anyMissingMask)
        {
            DialogResult choice = MessageBox.Show(
                this,
                "Some samples are missing masks.\n\n" +
                "Yes = Select a mask folder manually\n" +
                "No = Auto-find masks inside the chosen masks/project folder\n" +
                "Cancel = Stop",
                "Masks Missing",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (choice == DialogResult.Cancel)
                return false;

            if (choice == DialogResult.Yes)
            {
                using var fbd = new FolderBrowserDialog
                {
                    Description = "Select folder containing mask images",
                    UseDescriptionForTitle = true
                };

                if (fbd.ShowDialog(this) != DialogResult.OK)
                    return false;

                txtMaskFolder.Text = fbd.SelectedPath;

                try
                {
                    _mapper.AttachMasksFromFolder(_currentMapping, fbd.SelectedPath);
                    RefreshResultsGrid();
                }
                catch (Exception ex)
                {
                    LoggerHelper.Error(ex, "MAINFORM: Failed to attach masks during combine");
                    MessageBox.Show(this, $"Failed to attach masks:\n{ex.Message}", "Mask Attach Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            else
            {
                string fallbackMaskFolder = !string.IsNullOrWhiteSpace(txtMaskFolder.Text)
                    ? txtMaskFolder.Text.Trim()
                    : (_selectedRootPath ?? string.Empty);

                if (string.IsNullOrWhiteSpace(fallbackMaskFolder) || !Directory.Exists(fallbackMaskFolder))
                {
                    MessageBox.Show(this, "Masks/project folder is missing or invalid.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                try
                {
                    _mapper.AttachMasksFromFolder(_currentMapping, fallbackMaskFolder);
                    RefreshResultsGrid();
                }
                catch (Exception ex)
                {
                    LoggerHelper.Error(ex, "MAINFORM: Failed to auto-attach masks during combine");
                    MessageBox.Show(this, $"Failed to attach masks:\n{ex.Message}", "Mask Attach Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        return true;
    }

    private string GetCurrentProjectNameSafe()
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
            return GetProjectNameForCurrentRoot();

        string currentProject = GetProjectNameForCurrentRoot();
        return _currentMapping.ContainsKey(currentProject) ? currentProject : _currentMapping.Keys.First();
    }

    private List<SampleEntry> GetSelectedSampleEntriesFromGrid()
    {
        var entries = new List<SampleEntry>();

        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.IsNewRow)
                continue;

            bool isChecked = row.Cells["colSelect"].Value is bool b && b;
            if (!isChecked)
                continue;

            if (row.Tag is SampleEntry entry)
                entries.Add(entry);
        }

        return entries;
    }

    private static string FormatPositionList(List<string> positions)
    {
        if (positions.Count == 0)
            return "None";

        if (positions.Count <= 20)
            return string.Join(", ", positions);

        return string.Join(", ", positions.Take(20)) + $" ... (+{positions.Count - 20} more)";
    }

    private void Btnxls_Click(object sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Export table clicked. ProjectRoot={ProjectRoot}", _selectedRootPath ?? "(none)");
        ApplySelectedSampleType();
        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            MessageBox.Show(this, "Please scan first and run Combine.", "No data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_excelService == null)
        {
            MessageBox.Show(this, "Excel export service not initialized.\nPlease restart the application.", "Internal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string defaultFolder = txtOutputFolder.Text?.Trim() ?? "";
        string fileName = "Delamination_Summary_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx";

        try
        {
            string? savedPath = _excelService.ExportDelaminationSummary(
                _currentMapping,
                defaultFolder: defaultFolder,
                suggestedFileName: fileName,
                projectRoot: _selectedRootPath ?? string.Empty);

            if (!string.IsNullOrEmpty(savedPath))
            {
                MessageBox.Show($"Excel summary created successfully!\n\nSaved to:\n{savedPath}",
                    "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "EXCELSERVICE: Failed to export delamination summary");
            MessageBox.Show($"Error creating Excel file:\n{ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void outLinklabel_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        string? folderPath = outLinklabel.Tag as string;
        OpenFolderIfExists(folderPath, "output folder");
    }

    private void lnkRawSource_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        string? folderPath = lnkRawSource.Tag as string;
        OpenFolderIfExists(folderPath, "raw source folder");
    }

    private void OpenFolderIfExists(string? folderPath, string description)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            MessageBox.Show(this, $"No {description} is available yet.", "No Folder",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!Directory.Exists(folderPath))
        {
            MessageBox.Show(this, $"The folder does not exist:\n{folderPath}", "Folder Not Found",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = folderPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Could not open folder {FolderPath}", folderPath);
            MessageBox.Show(this, $"Could not open folder:\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ResetAnalysisWorkflowState(string reason)
    {
        _scanMapCompleted = false;
        _delamMethodSelected = false;
        _colorAnalysisModeEnabled = false;
        AppLogger.Info("MainForm", "Analysis workflow state reset. Reason={Reason}", reason);
        UpdateWorkflowButtonStates(reason);
    }

    private void UpdateWorkflowButtonStates(string reason = "state refresh")
    {
        bool hasSelectedRaw = _selectedGridSample is not null &&
                              !string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) &&
                              File.Exists(_selectedGridSample.RawPath);
        bool analyseDelamEnabled = _scanMapCompleted && !_scanRunning && !_delamAnalysisRunning;
        bool analyseImagesEnabled = _colorAnalysisModeEnabled && hasSelectedRaw && !_scanRunning && !_delamAnalysisRunning;

        if (btnAnalyzeDelam is not null)
        {
            if (_lastAnalyseDelamEnabled != analyseDelamEnabled)
            {
                AppLogger.Info("MainForm", "Analyse Delam enabled state changed. Enabled={Enabled}, Reason={Reason}, ScanMapCompleted={ScanMapCompleted}",
                    analyseDelamEnabled, reason, _scanMapCompleted);
                _lastAnalyseDelamEnabled = analyseDelamEnabled;
            }

            btnAnalyzeDelam.Enabled = analyseDelamEnabled;
            btnAnalyzeDelam.Text = _scanMapCompleted ? "Analyse delam" : "Analyse delam (scan first)";
            btnAnalyzeDelam.BackColor = analyseDelamEnabled ? UiAccentDark : UiBorder;
            btnAnalyzeDelam.ForeColor = analyseDelamEnabled ? Color.White : UiMuted;
            btnAnalyzeDelam.UseVisualStyleBackColor = false;
        }

        if (btnAnalyzeImageColor is not null)
        {
            if (_lastAnalyseImagesEnabled != analyseImagesEnabled)
            {
                AppLogger.Info("MainForm", "Analyze Images enabled state changed. Enabled={Enabled}, Reason={Reason}, ColorAnalysisModeEnabled={ColorMode}, HasSelectedRaw={HasSelectedRaw}",
                    analyseImagesEnabled, reason, _colorAnalysisModeEnabled, hasSelectedRaw);
                _lastAnalyseImagesEnabled = analyseImagesEnabled;
            }

            btnAnalyzeImageColor.Enabled = analyseImagesEnabled;
            btnAnalyzeImageColor.Text = _colorAnalysisModeEnabled ? "Analyze image" : "Analyze image (choose color mode)";
            btnAnalyzeImageColor.BackColor = analyseImagesEnabled ? UiCardAlt : UiBorder;
            btnAnalyzeImageColor.ForeColor = analyseImagesEnabled ? UiText : UiMuted;
            btnAnalyzeImageColor.UseVisualStyleBackColor = false;
        }

        if (btnReviewSampleRoi is not null)
        {
            btnReviewSampleRoi.Visible = false;
            btnReviewSampleRoi.Enabled = false;
        }

        if (btnAcceptAutoRoi is not null)
        {
            btnAcceptAutoRoi.Visible = false;
            btnAcceptAutoRoi.Enabled = false;
        }
    }

    private void UpdateReviewCardsButtonState()
    {
        if (btnReviewCards is not null)
        {
            var samples = GetCurrentProjectEntries();
            btnReviewCards.Enabled = samples is not null && samples.Values.Any(s => !string.IsNullOrWhiteSpace(s.RawPath) && File.Exists(s.RawPath));
        }
        UpdateWorkflowButtonStates("review card state refresh");
        EvaluateWorkflowProgress();
    }



    private void btnBrowseDetectionFolder_Click(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select detection-optimized C-scan image folder",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(_detectionImageFolder) ? _detectionImageFolder : (_selectedRootPath ?? string.Empty)
        };

        if (fbd.ShowDialog(this) != DialogResult.OK)
            return;

        _detectionImageFolder = fbd.SelectedPath;
        txtDetectionFolder.Text = _detectionImageFolder;
        toolTipMain.SetToolTip(txtDetectionFolder, _detectionImageFolder);

        if (_currentMapping is not null && _currentMapping.Count > 0)
        {
            try
            {
                int linked = _mapper.AttachDetectionImagesFromFolder(_currentMapping, _detectionImageFolder);
                RefreshResultsGrid();
                MessageBox.Show(this,
                    $"Detection image folder linked.\n\nLinked detection image(s): {linked}",
                    "Detection source linked",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                LoggerHelper.Error(ex, "MAINFORM: Failed while attaching detection images from {DetectionFolder}", _detectionImageFolder);
                MessageBox.Show(this, $"Failed to attach detection images:\n{ex.Message}", "Detection Source Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        UpdatePhase1StatusCards();
    }

    private void btnClearDetectionFolder_Click(object? sender, EventArgs e)
    {
        _detectionImageFolder = null;
        txtDetectionFolder.Text = string.Empty;

        if (_currentMapping is not null)
        {
            foreach (var sample in _currentMapping.Values.SelectMany(project => project.Values))
                sample.DetectionPath = null;
            RefreshResultsGrid();
        }

        UpdatePhase1StatusCards();
    }

    private void btnDetectionDiagnostics_Click(object? sender, EventArgs e)
    {
        if (_selectedGridSample is null)
        {
            MessageBox.Show(this, "Select a sample row first.", "No sample selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplySelectedSampleType();
        using var form = new SampleDetectionDiagnosticsForm(_selectedGridSample, GetSelectedSampleType(), _selectedRootPath);
        form.ShowDialog(this);
    }


    private void btnSampleDetectorTest_Click(object? sender, EventArgs e)
    {
        string? initialFolder = _selectedSampleFolderPath;
        if (string.IsNullOrWhiteSpace(initialFolder) && !string.IsNullOrWhiteSpace(_zgtRawImageFolder))
            initialFolder = _zgtRawImageFolder;
        if (string.IsNullOrWhiteSpace(initialFolder) && !string.IsNullOrWhiteSpace(_selectedRootPath))
            initialFolder = _selectedRootPath;

        using var form = new SampleDetectorTestForm(initialFolder, GetSelectedSampleType());
        form.ShowDialog(this);
    }

    private void btnTrainMlFallback_Click(object? sender, EventArgs e)
    {
        if (_currentMapping is null || _currentMapping.Count == 0)
        {
            MessageBox.Show(this, "Scan/map samples before training the fallback model.", "No samples", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplySelectedSampleType();
        var samples = _currentMapping.Values
            .SelectMany(project => project.Values)
            .Where(sample => !string.IsNullOrWhiteSpace(sample.RawPath) && File.Exists(sample.RawPath))
            .OrderBy(sample => sample.Position, SamplePositionComparer.Instance)
            .ToList();

        if (samples.Count == 0)
        {
            MessageBox.Show(this, "No raw images are available for fallback model training.", "No raw images", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var form = new MlFallbackTrainingForm(samples, GetSelectedSampleType(), _selectedRootPath);
        form.ShowDialog(this);
    }


    private bool EnsurePresetChoiceBeforeSampleDetectionReview(SampleType type)
    {
        bool hasActivePreset = PresetManager.GetActivePresetsForType(type).Count > 0;
        if (hasActivePreset)
            return true;

        DialogResult choice = MessageBox.Show(this,
            "No active sample-size preset is selected for this sample type.\r\n\r\n" +
            "If you create a preset, the review window will compare CV-detected boundaries against that trusted sample size.\r\n" +
            "If you continue without a preset, the review window will use batch median area deviation instead:\r\n" +
            "  0-15% deviation: Auto Detected\r\n" +
            "  15-25% deviation: Review recommended\r\n" +
            "  >25% deviation: Manual review required\r\n\r\n" +
            "Do you want to create a preset now?",
            "No active preset selected",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button1);

        if (choice == DialogResult.Cancel)
            return false;

        if (choice == DialogResult.No)
        {
            PresetManager.SetActivePresetSelection(type, PresetManager.ActivePresetNone);
            RefreshPresetSelectionControls(preserveSelection: true);
            return true;
        }

        OpenAddPresetDialog();
        bool createdActivePreset = PresetManager.GetActivePresetsForType(type).Count > 0;
        if (createdActivePreset)
            return true;

        DialogResult continueWithout = MessageBox.Show(this,
            "No preset was created or selected. Continue using batch median area deviation instead?",
            "Continue without preset?",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (continueWithout == DialogResult.Yes)
        {
            PresetManager.SetActivePresetSelection(type, PresetManager.ActivePresetNone);
            RefreshPresetSelectionControls(preserveSelection: true);
            return true;
        }

        return false;
    }

    private void btnReviewCards_Click(object? sender, EventArgs e)
    {
        var samples = GetCurrentProjectEntries()?.Values
            .OrderBy(s => s.Position, SamplePositionComparer.Instance)
            .ToList() ?? new List<SampleEntry>();

        if (samples.Count == 0)
        {
            MessageBox.Show(this, "Run 'Scan and map' before opening the sample detection review.", "No samples", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplySelectedSampleType();
        if (!EnsurePresetChoiceBeforeSampleDetectionReview(GetSelectedSampleType()))
            return;

        _reviewCardsOpened = true;
        EvaluateWorkflowProgress();
        using var form = new SampleDetectionReviewForm(samples, GetSelectedSampleType(), _selectedRootPath, _lastCompositeResults);
        form.ShowDialog(this);
        if (form.RoiStateChanged)
            RecalculateCompositeResultsForSamplesIfPossible(samples);
        RefreshResultsGrid();
        EvaluateWorkflowProgress();
    }

    private void dgvResults_SelectionChanged(object? sender, EventArgs e)
    {
        UpdatePreviewFromSelectedRow();
    }

    private void addsampleBtn_Click(object? sender, EventArgs e)
    {
        OpenAddPresetDialog();
    }


    private void UpdatePreviewFromSelectedRow()
    {
        if (dgvResults.SelectedRows.Count == 0)
        {
            _selectedGridSample = null;
            ClearPreviewImages();
            chkMaskAvailable.Checked = false;
            lblPreviewSample.Text = "Selected sample: -";
            UpdatePreviewButtonsState();
            return;
        }

        if (dgvResults.SelectedRows[0].Tag is not SampleEntry sample)
        {
            _selectedGridSample = null;
            ClearPreviewImages();
            chkMaskAvailable.Checked = false;
            lblPreviewSample.Text = "Selected sample: -";
            UpdatePreviewButtonsState();
            return;
        }

        _selectedGridSample = sample;
        lblPreviewSample.Text = $"Selected sample: {sample.Position}";
        LoadPreviewImage(picRawPreview, sample.RawPath);
        LoadPreviewImage(picLabelPreview, sample.LabelPath);
        chkMaskAvailable.Checked = !string.IsNullOrWhiteSpace(sample.MaskPath);
        UpdatePreviewButtonsState();
    }

    private void LoadPreviewImage(PictureBox pictureBox, string? imagePath)
    {
        ClearPictureBox(pictureBox);

        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            return;

        try
        {
            using var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);

            // Memory optimization: previews do not need to keep full-resolution SAM images in RAM.
            // The original file path is still used for Open Raw/Open Label/Open Mask and export.
            pictureBox.Image = CreateScaledPreviewBitmap(img, pictureBox.ClientSize);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed to load preview image {ImagePath}", imagePath);
        }
    }

    private static Bitmap CreateScaledPreviewBitmap(Image source, Size targetControlSize)
    {
        int maxWidth = Math.Max(640, targetControlSize.Width > 0 ? targetControlSize.Width * 2 : 1200);
        int maxHeight = Math.Max(480, targetControlSize.Height > 0 ? targetControlSize.Height * 2 : 1200);

        double scale = Math.Min(1.0, Math.Min(maxWidth / (double)source.Width, maxHeight / (double)source.Height));
        int width = Math.Max(1, (int)Math.Round(source.Width * scale));
        int height = Math.Max(1, (int)Math.Round(source.Height * scale));

        var preview = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(preview);
        g.Clear(Color.FromArgb(10, 15, 25));
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        g.DrawImage(source, new Rectangle(0, 0, width, height));
        return preview;
    }

    private void ClearPreviewImages()
    {
        ClearPictureBox(picRawPreview);
        ClearPictureBox(picLabelPreview);
    }

    private static void ClearPictureBox(PictureBox pictureBox)
    {
        if (pictureBox.Image is null)
            return;

        var old = pictureBox.Image;
        pictureBox.Image = null;
        old.Dispose();
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("MainForm", "Form loaded. ProjectRoot={ProjectRoot}, SampleFolder={SampleFolder}, SourceMode={SourceMode}",
            _selectedRootPath ?? "(none)",
            _selectedSampleFolderPath ?? "(none)",
            _rawSourceMode);
        UpdateWorkflowButtonStates("form load");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("MainForm", "Form closed. CloseReason={CloseReason}, ProjectRoot={ProjectRoot}", e.CloseReason, _selectedRootPath ?? "(none)");
        ClearPreviewImages();

        dgvResults.DataSource = null;
        dgvResults.Rows.Clear();
        _selectedGridSample = null;
        _currentMapping = null;
        _lastZgtImportResult = null;
        _lastCompositeResults.Clear();

        base.OnFormClosed(e);
    }

    private void UpdatePreviewButtonsState()
    {
        btnOpenRaw.Enabled = _selectedGridSample is not null && !string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) && File.Exists(_selectedGridSample.RawPath);
        btnOpenLabel.Enabled = _selectedGridSample is not null && !string.IsNullOrWhiteSpace(_selectedGridSample.LabelPath) && File.Exists(_selectedGridSample.LabelPath);
        btnOpenMask.Enabled = _selectedGridSample is not null && !string.IsNullOrWhiteSpace(_selectedGridSample.MaskPath) && File.Exists(_selectedGridSample.MaskPath);

        // The duplicate Review ROI and Keep Auto actions are intentionally hidden in the right preview.
        // Users should review ROI from the sample cards/review workflow.
        btnReviewSampleRoi.Visible = false;
        btnReviewSampleRoi.Enabled = false;
        btnAcceptAutoRoi.Visible = false;
        btnAcceptAutoRoi.Enabled = false;

        UpdateWorkflowButtonStates("selected sample preview state changed");
        UpdateSelectedRoiReviewStateLabel();
        EvaluateWorkflowProgress();
    }

    private void UpdateSelectedRoiReviewStateLabel()
    {
        if (lblRoiReviewState is null)
            return;

        if (_selectedGridSample is null || string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) || !File.Exists(_selectedGridSample.RawPath))
        {
            lblRoiReviewState.Text = "ROI review: select a sample row.";
            lblRoiReviewState.ForeColor = UiMuted;
            return;
        }

        var store = GetRoiCorrectionStoreSafe();
        var correction = store?.Get(_selectedGridSample.Project, _selectedGridSample.Position);
        if (RoiReviewPolicy.HasManualOverride(correction))
        {
            lblRoiReviewState.Text = "ROI review: manually overridden.";
            lblRoiReviewState.ForeColor = UiSuccess;
        }
        else if (RoiReviewPolicy.HasAutoDetectionMetadata(correction))
        {
            lblRoiReviewState.Text = RoiReviewPolicy.RequiresManualReview(correction)
                ? "ROI review: auto detected; manual review required."
                : "ROI review: auto detected, not manually overridden.";
            lblRoiReviewState.ForeColor = RoiReviewPolicy.RequiresManualReview(correction) ? UiWarning : UiMuted;
        }
        else
        {
            lblRoiReviewState.Text = "ROI review: run sample detection or open Review / Adjust Sample ROI.";
            lblRoiReviewState.ForeColor = UiWarning;
        }
    }

    private void btnReviewSampleRoi_Click(object? sender, EventArgs e)
    {
        if (_selectedGridSample is null || string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) || !File.Exists(_selectedGridSample.RawPath))
        {
            MessageBox.Show(this, "Select a sample row with a raw image first.", "No sample selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplySelectedSampleType();
        using var form = new SampleRoiReviewForm(_selectedGridSample, GetSelectedSampleType(), _selectedRootPath);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            RecalculateCompositeForSampleIfPossible(_selectedGridSample);
            RefreshSampleCards();
            UpdateWarningsTab();
            UpdateSelectedRoiReviewStateLabel();
            EvaluateWorkflowProgress();
        }
    }

    private void btnAcceptAutoRoi_Click(object? sender, EventArgs e)
    {
        if (_selectedGridSample is null || string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) || !File.Exists(_selectedGridSample.RawPath))
        {
            MessageBox.Show(this, "Select a sample row with a raw image first.", "No sample selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            ApplySelectedSampleType();
            string detectionPath = !string.IsNullOrWhiteSpace(_selectedGridSample.DetectionPath) && File.Exists(_selectedGridSample.DetectionPath)
                ? _selectedGridSample.DetectionPath
                : _selectedGridSample.RawPath!;

            var detection = SamFinalRoiDetector.Detect(detectionPath, GetSelectedSampleType(), null, null, saveDebugOverlays: false, saveFinalReviewOverlay: false);
            if (!detection.Success)
            {
                MessageBox.Show(this, "Automatic ROI detection failed. Open Review / adjust sample ROI and correct the borders manually.", "Detection failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var img = Image.FromFile(detectionPath);
            var active = SampleRoiUtility.Clamp(SampleRoiUtility.ToDrawingRect(detection.SampleRect), img.Width, img.Height);
            var tsv = SampleRoiUtility.DeriveTsvRect(active, GetSelectedSampleType(), new Size(img.Width, img.Height));
            var record = new RoiDetectionRecord
            {
                Project = _selectedGridSample.Project,
                Position = _selectedGridSample.Position,
                ImagePath = detectionPath,
                ImageSize = new Size(img.Width, img.Height),
                AutoRect = active,
                Detection = detection,
                FailureReason = detection.FailureReason
            };
            var confidence = RoiConfidenceService.Evaluate(record, GetSelectedSampleType(), batchStats: null);
            var store = GetRoiCorrectionStoreSafe();
            store?.Upsert(new SampleRoiCorrection
            {
                Project = _selectedGridSample.Project,
                Position = _selectedGridSample.Position,
                ImageFileName = Path.GetFileName(detectionPath),
                ImagePath = detectionPath,
                Kind = SampleRoiCorrectionKind.AutoDetected,
                Reviewed = false,
                ManualAdjusted = false,
                AutoRect = active,
                ActiveRect = active,
                RecalculatedTsvRect = tsv,
                DetectionConfidence = confidence.Score,
                DetectionConfidenceLevel = confidence.Level,
                Notes = "Latest auto ROI kept from MainForm preview. It remains editable and does not override future detector improvements unless saved as manual."
            });

            RecalculateCompositeForSampleIfPossible(_selectedGridSample);
            RefreshSampleCards();
            UpdateWarningsTab();
            UpdateSelectedRoiReviewStateLabel();
            EvaluateWorkflowProgress();
            MessageBox.Show(this, $"Latest auto ROI kept for {_selectedGridSample.Position}.\r\nArea reference: {confidence.CardText}", "Auto detection kept", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed to accept auto ROI for selected sample");
            MessageBox.Show(this, "Failed to accept auto ROI:\r\n" + ex.Message, "ROI error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnWorkflowBack_Click(object? sender, EventArgs e)
    {
        GuidedWorkflowStep previous = _currentWorkflowStep switch
        {
            GuidedWorkflowStep.ImageSource => GuidedWorkflowStep.DataCollection,
            GuidedWorkflowStep.SampleDetection => GuidedWorkflowStep.ImageSource,
            GuidedWorkflowStep.VerifySampleRoi => GuidedWorkflowStep.SampleDetection,
            GuidedWorkflowStep.DefectQuantification => GuidedWorkflowStep.VerifySampleRoi,
            GuidedWorkflowStep.ReviewResults => GuidedWorkflowStep.DefectQuantification,
            GuidedWorkflowStep.Export => GuidedWorkflowStep.ReviewResults,
            _ => GuidedWorkflowStep.DataCollection
        };

        FocusWorkflowStep(previous);
    }

    private void FocusWorkflowStep(GuidedWorkflowStep step)
    {
        switch (step)
        {
            case GuidedWorkflowStep.DataCollection:
                txtRootPath.Focus();
                lblWorkflowInstruction.Text = "Back to Step 1: verify or change the project folder.";
                break;
            case GuidedWorkflowStep.ImageSource:
                cboSampleFolder.Focus();
                lblWorkflowInstruction.Text = "Back to Step 2: verify the image source or open the ZGT parser.";
                break;
            case GuidedWorkflowStep.SampleDetection:
                btnScan.Focus();
                lblWorkflowInstruction.Text = "Back to Step 3: run or re-run sample detection/mapping.";
                break;
            case GuidedWorkflowStep.VerifySampleRoi:
                btnReviewSampleRoi.Focus();
                lblWorkflowInstruction.Text = "Back to Step 4: review or adjust the active sample ROI.";
                break;
            case GuidedWorkflowStep.DefectQuantification:
                btnAnalyzeImageColor.Focus();
                lblWorkflowInstruction.Text = "Back to Step 5: choose mask-based or manual color-based defect quantification.";
                break;
            case GuidedWorkflowStep.ReviewResults:
                btnReviewCards.Focus();
                lblWorkflowInstruction.Text = "Back to Step 6: review result cards.";
                break;
        }
    }

    private void dgvResults_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
            return;

        if (dgvResults.Columns[e.ColumnIndex].Name == "colSelect")
            dgvResults.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void dgvResults_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        if (dgvResults.IsCurrentCellDirty)
            dgvResults.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void dgvResults_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
            return;

        if (dgvResults.Columns[e.ColumnIndex].Name == "colSelect")
        {
            bool isSelected = dgvResults.Rows[e.RowIndex].Cells["colSelect"].Value is bool b && b;
            string position = dgvResults.Rows[e.RowIndex].Tag is SampleEntry sample ? sample.Position : "(unknown)";
            AppLogger.Info("MainForm", "Card/grid selection changed. Position={Position}, Selected={Selected}", position, isSelected);
            RefreshSampleCards();
        }
    }

    private void btnSelectAll_Click(object? sender, EventArgs e)
    {
        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (!row.IsNewRow)
                row.Cells["colSelect"].Value = true;
        }
        dgvResults.EndEdit();
        dgvResults.Refresh();
        AppLogger.Info("MainForm", "Card/grid selection changed. Action=SelectAll");
        RefreshSampleCards();
    }


    private int SelectAllCompleteSamplesInGrid()
    {
        int selected = 0;

        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.IsNewRow)
                continue;

            bool shouldSelect = row.Tag is SampleEntry sample && sample.IsComplete;
            row.Cells["colSelect"].Value = shouldSelect;

            if (shouldSelect)
                selected++;
        }

        dgvResults.EndEdit();
        dgvResults.Refresh();
        AppLogger.Info("MainForm", "Card/grid selection changed. Action=SelectAllComplete, Selected={Selected}", selected);
        RefreshSampleCards();
        return selected;
    }

    private int SelectAllSamplesWithRawInGrid()
    {
        int selected = 0;

        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (row.IsNewRow)
                continue;

            bool shouldSelect = row.Tag is SampleEntry sample &&
                                !string.IsNullOrWhiteSpace(sample.RawPath) &&
                                File.Exists(sample.RawPath);
            row.Cells["colSelect"].Value = shouldSelect;

            if (shouldSelect)
                selected++;
        }

        dgvResults.EndEdit();
        dgvResults.Refresh();
        AppLogger.Info("MainForm", "Card/grid selection changed. Action=SelectAllRaw, Selected={Selected}", selected);
        RefreshSampleCards();
        return selected;
    }


    private void btnUnselectAll_Click(object? sender, EventArgs e)
    {
        foreach (DataGridViewRow row in dgvResults.Rows)
        {
            if (!row.IsNewRow)
                row.Cells["colSelect"].Value = false;
        }
        dgvResults.EndEdit();
        dgvResults.Refresh();
        AppLogger.Info("MainForm", "Card/grid selection changed. Action=UnselectAll");
        RefreshSampleCards();
    }


    private void btnAnalyzeImageColor_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("MainForm", "Manual color quantification clicked. SelectedPosition={Position}, ColorAnalysisModeEnabled={ColorMode}", _selectedGridSample?.Position ?? "(none)", _colorAnalysisModeEnabled);
        if (!_colorAnalysisModeEnabled)
        {
            AppLogger.Warning("MainForm", "Manual color quantification button ignored because color workflow was not selected through Analyse Delam.");
            MessageBox.Show(this, "Choose Analyse delam, then choose the color-based/manual color method before using Analyze image.", "Color workflow not active", MessageBoxButtons.OK, MessageBoxIcon.Information);
            UpdateWorkflowButtonStates("manual color click blocked before color method");
            return;
        }
        if (_selectedGridSample is null || string.IsNullOrWhiteSpace(_selectedGridSample.RawPath) || !File.Exists(_selectedGridSample.RawPath))
        {
            MessageBox.Show(this, "Select a sample row with a raw/SAM image first.", "No image selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            ApplySelectedSampleType();
            AppLogger.Info("MainForm", "Manual color quantification opened. Position={Position}, SampleType={SampleType}",
                _selectedGridSample.Position, GetSelectedSampleType());
            using var form = new SamColorDelamQuantificationForm(_selectedGridSample, GetSelectedSampleType(), _selectedRootPath);
            var dialogResult = form.ShowDialog(this);
            if (dialogResult == DialogResult.OK && form.SavedCompositeResult is not null)
            {
                _lastCompositeResults.Add(form.SavedCompositeResult);
                AppLogger.Info("MainForm", "Manual color quantification saved. Position={Position}, Output={OutputPath}",
                    form.SavedCompositeResult.SampleName, form.SavedCompositeResult.OutputPath);
                UpdateReviewCardsButtonState();
                MessageBox.Show(this,
                    "Manual color quantification was saved and added to the result cards.",
                    "Color quantification saved",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else if (dialogResult == DialogResult.OK)
            {
                AppLogger.Info("MainForm", "Manual color quantification confirmed without a saved composite result. Position={Position}",
                    _selectedGridSample.Position);
            }
            else
            {
                AppLogger.Info("MainForm", "Manual color quantification cancelled. Position={Position}, DialogResult={DialogResult}",
                    _selectedGridSample.Position, dialogResult);
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Failed to open manual color quantifier");
            AppLogger.Error("MainForm", ex, "Manual color quantification failed/open error. SelectedPosition={Position}", _selectedGridSample?.Position ?? "(none)");
            MessageBox.Show(this, $"Could not open image quantifier:\n{ex.Message}", "Image quantifier error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnOpenRaw_Click(object? sender, EventArgs e)
    {
        OpenFileIfExists(_selectedGridSample?.RawPath, "raw image");
    }

    private void btnOpenLabel_Click(object? sender, EventArgs e)
    {
        OpenFileIfExists(_selectedGridSample?.LabelPath, "label image");
    }

    private void btnOpenMask_Click(object? sender, EventArgs e)
    {
        OpenFileIfExists(_selectedGridSample?.MaskPath, "mask image");
    }

    private void OpenFileIfExists(string? filePath, string description)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            MessageBox.Show(this, $"No {description} is available for the selected sample.", "No File",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!File.Exists(filePath))
        {
            MessageBox.Show(this, $"The file does not exist:\n{filePath}", "File Not Found",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "MAINFORM: Could not open file {FilePath}", filePath);
            MessageBox.Show(this, $"Could not open file:\n{ex.Message}", "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void addsampleBtn_Click_1(object sender, EventArgs e)
    {
        OpenAddPresetDialog();
    }

    private void OpenAddPresetDialog()
    {
        SampleType type = GetSelectedSampleType();
        using var form = new Forms.AddPresetForm(type);

        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        if (!string.IsNullOrWhiteSpace(form.CreatedPresetId))
            PresetManager.SetActivePresetSelection(type, form.CreatedPresetId);

        RefreshPresetSelectionControls(preserveSelection: true);
        ApplySelectedSampleType();

        LoggerHelper.Information(
            "MAINFORM: New preset created. SampleType={SampleType}, ActivePresetSelection={Selection}",
            type, PresetManager.GetActivePresetSelection(type));
        AppLogger.Info("MainForm", "Preset saved/created. SampleType={SampleType}, ActivePresetSelection={Selection}",
            type, PresetManager.GetActivePresetSelection(type));
    }

    private void openWizBtn_Click(object? sender, EventArgs e)
    {
        LoggerHelper.Information("WIZARD: Wizard mode opened by user");

        using var wizard = new WizardForm(this);        // ← Use WizardForm, not Forms.WizardForm
        wizard.ShowDialog(this);

        LoggerHelper.Information("WIZARD: Wizard mode closed");
    }
    // ──────────────────────────────────────────────────────────────
    // PUBLIC WRAPPER METHODS FOR WIZARD MODE
    // These methods are awaitable / result-returning so WizardForm can
    // show exact completion status instead of guessing after async void.
    // ──────────────────────────────────────────────────────────────

    public WizardActionResult Wizard_SelectProjectFolder()
    {
        LoggerHelper.Information("WIZARD → Step 1: Selecting project folder");

        string before = txtRootPath.Text?.Trim() ?? string.Empty;
        BtnBrowse_Click(null, EventArgs.Empty);
        string after = txtRootPath.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(after))
            return WizardActionResult.Fail("No project folder selected yet.");

        string message = string.Equals(before, after, StringComparison.OrdinalIgnoreCase)
            ? $"Project folder is selected:\r\n{after}"
            : $"Project folder updated:\r\n{after}";

        return new WizardActionResult
        {
            Success = true,
            Message = message,
            ProjectFolder = after,
            SampleFolder = GetSelectedSampleFolderOrRoot(),
            LabelFolder = txtLabelFolder.Text?.Trim(),
            MaskFolder = txtMaskFolder.Text?.Trim(),
            Items = Wizard_GetSampleFolderDisplayItems()
        };
    }

    public WizardActionResult Wizard_PopulateSampleFolders()
    {
        LoggerHelper.Information("WIZARD → Step 2: Populating sample folder candidates");

        if (string.IsNullOrWhiteSpace(_selectedRootPath) || !Directory.Exists(_selectedRootPath))
            return WizardActionResult.Fail("Please select a valid project folder first.");

        PopulateSampleFolderCandidates();
        List<string> items = Wizard_GetSampleFolderDisplayItems();

        return new WizardActionResult
        {
            Success = true,
            Message = $"Found {items.Count} sample-folder candidate(s). Selected:\r\n{GetSelectedSampleFolderOrRoot()}",
            ProjectFolder = _selectedRootPath,
            SampleFolder = GetSelectedSampleFolderOrRoot(),
            CandidateCount = items.Count,
            Items = items
        };
    }

    public List<string> Wizard_GetSampleFolderDisplayItems()
    {
        var items = new List<string>();

        foreach (object? item in cboSampleFolder.Items)
        {
            if (item is null)
                continue;

            items.Add(item.ToString() ?? string.Empty);
        }

        return items;
    }

    public int Wizard_GetSelectedSampleFolderIndex()
    {
        return cboSampleFolder.SelectedIndex;
    }

    public WizardActionResult Wizard_SetSelectedSampleFolderByIndex(int index)
    {
        if (index < 0 || index >= cboSampleFolder.Items.Count)
            return WizardActionResult.Fail("Please choose a valid sample folder candidate.");

        cboSampleFolder.SelectedIndex = index;
        UpdateSelectedSampleFolderFromUi();

        return new WizardActionResult
        {
            Success = true,
            Message = $"Selected sample folder:\r\n{GetSelectedSampleFolderOrRoot()}",
            ProjectFolder = _selectedRootPath,
            SampleFolder = GetSelectedSampleFolderOrRoot(),
            CandidateCount = cboSampleFolder.Items.Count
        };
    }

    public string Wizard_GetProjectFolderPath()
    {
        string path = txtRootPath.Text?.Trim() ?? string.Empty;
        LoggerHelper.Debug("WIZARD: Requested current project folder path = {Path}", path);
        return path;
    }

    public string Wizard_GetSelectedSampleFolderPath()
    {
        return GetSelectedSampleFolderOrRoot();
    }

    public string Wizard_GetSelectedSampleFolderDisplay()
    {
        return cboSampleFolder.Text?.Trim() ?? string.Empty;
    }

    public string Wizard_GetLabelFolderPath()
    {
        return txtLabelFolder.Text?.Trim() ?? string.Empty;
    }

    public string Wizard_GetMaskFolderPath()
    {
        return txtMaskFolder.Text?.Trim() ?? string.Empty;
    }

    public string Wizard_GetOutputFolderPath()
    {
        return txtOutputFolder.Text?.Trim() ?? string.Empty;
    }

    public WizardActionResult Wizard_AutoFillLabelAndMaskFolders()
    {
        if (string.IsNullOrWhiteSpace(_selectedRootPath) || !Directory.Exists(_selectedRootPath))
            return WizardActionResult.Fail("Please select a valid project folder first.");

        var labelGuess = FindBestImageFolderByFileTokens(_selectedRootPath, new[] { "label" });
        var maskGuess = FindBestImageFolderByFileTokens(_selectedRootPath, new[] { "mask", "binaryimageall", "maskedimageall" });

        string labelFolder = labelGuess.Folder ?? _selectedRootPath;
        string maskFolder = maskGuess.Folder ?? _selectedRootPath;

        txtLabelFolder.Text = labelFolder;
        txtMaskFolder.Text = maskFolder;

        return new WizardActionResult
        {
            Success = true,
            Message =
                $"Label folder set to:\r\n{labelFolder}\r\n\r\n" +
                $"Mask folder set to:\r\n{maskFolder}\r\n\r\n" +
                $"Detected label-like files in chosen folder: {labelGuess.Count}\r\n" +
                $"Detected mask-like files in chosen folder: {maskGuess.Count}",
            LabelFolder = labelFolder,
            MaskFolder = maskFolder,
            LinkedLabels = labelGuess.Count,
            LinkedMasks = maskGuess.Count
        };
    }

    public WizardActionResult Wizard_ApplyLabelAndMaskFolders(string labelFolder, string maskFolder)
    {
        if (!string.IsNullOrWhiteSpace(labelFolder) && !Directory.Exists(labelFolder))
            return WizardActionResult.Fail($"Label folder does not exist:\r\n{labelFolder}");

        if (!string.IsNullOrWhiteSpace(maskFolder) && !Directory.Exists(maskFolder))
            return WizardActionResult.Fail($"Mask folder does not exist:\r\n{maskFolder}");

        txtLabelFolder.Text = labelFolder?.Trim() ?? string.Empty;
        txtMaskFolder.Text = maskFolder?.Trim() ?? string.Empty;

        return new WizardActionResult
        {
            Success = true,
            Message =
                $"Label folder applied:\r\n{txtLabelFolder.Text}\r\n\r\n" +
                $"Mask folder applied:\r\n{txtMaskFolder.Text}",
            LabelFolder = txtLabelFolder.Text,
            MaskFolder = txtMaskFolder.Text
        };
    }

    public async Task<WizardActionResult> Wizard_PerformScanAsync()
    {
        LoggerHelper.Information("WIZARD → Step 4: Performing full scan");
        return await RunScanAsync(showCompletionMessage: false, selectAllCompleteAfterScan: true);
    }

    public async Task<WizardActionResult> Wizard_PerformCombineAsync()
    {
        LoggerHelper.Information("WIZARD → Step 5: Creating annotated images");
        return await RunCombineAsync(
            showCompletionMessage: false,
            autoOpenOutputFolder: false,
            autoSelectCompleteIfNone: true);
    }

    public WizardActionResult Wizard_SelectAllCompleteSamples()
    {
        int selected = SelectAllCompleteSamplesInGrid();

        return new WizardActionResult
        {
            Success = selected > 0,
            Message = selected > 0
                ? $"Selected {selected} complete sample(s) for output."
                : "No complete samples are available to select. Please run the scan first or check labels/masks.",
            SelectedSamples = selected
        };
    }

    public string Wizard_GetScanInputSummary()
    {
        return
            $"Project folder:\r\n{Wizard_GetProjectFolderPath()}\r\n\r\n" +
            $"Sample folder:\r\n{Wizard_GetSelectedSampleFolderPath()}\r\n\r\n" +
            $"Label search folder:\r\n{Wizard_GetLabelFolderPath()}\r\n\r\n" +
            $"Mask search folder:\r\n{Wizard_GetMaskFolderPath()}";
    }

    public string Wizard_GetCombineInputSummary()
    {
        int selected = GetSelectedSampleEntriesFromGrid().Count;
        var currentProject = GetCurrentProjectEntries();
        int totalSamples = currentProject?.Count ?? 0;
        int completeSamples = currentProject?.Values.Count(s => s.IsComplete) ?? 0;

        return
            $"Mapped samples: {totalSamples}\r\n" +
            $"Complete samples: {completeSamples}\r\n" +
            $"Selected for output: {selected}\r\n\r\n" +
            $"Output will be created automatically under:\r\n" +
            $"{Path.Combine(Wizard_GetProjectFolderPath(), "Outputs", "<timestamp>")}";
    }

    public void Wizard_UpdateOutputDisplay(string? folder)
    {
        LoggerHelper.Information("WIZARD: Updating output folder display to {Folder}", folder ?? "(none)");
        UpdateOutputFolderDisplay(folder);
    }

    private static bool IsWizardSupportedImageName(string fileName)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff";
    }

    private static bool FileNameContainsAnyToken(string fileName, IEnumerable<string> tokens)
    {
        string lower = fileName.ToLowerInvariant();
        return tokens.Any(token => lower.Contains(token));
    }

    private static (string? Folder, int Count) FindBestImageFolderByFileTokens(string rootFolder, string[] tokens)
    {
        if (string.IsNullOrWhiteSpace(rootFolder) || !Directory.Exists(rootFolder))
            return (null, 0);

        var bestFolder = default(string);
        int bestCount = 0;

        IEnumerable<string> folders;
        try
        {
            folders = Directory.EnumerateDirectories(rootFolder, "*", SearchOption.AllDirectories).Prepend(rootFolder).ToList();
        }
        catch
        {
            folders = new[] { rootFolder };
        }

        foreach (string folder in folders)
        {
            int count = 0;

            try
            {
                foreach (string file in Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly))
                {
                    string name = Path.GetFileName(file);
                    if (IsWizardSupportedImageName(name) && FileNameContainsAnyToken(name, tokens))
                        count++;
                }
            }
            catch
            {
                continue;
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestFolder = folder;
            }
        }

        return (bestFolder, bestCount);
    }


}