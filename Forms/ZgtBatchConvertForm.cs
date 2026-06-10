using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.Serialization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RFGAN.SampleMapper.Services;
using System.Text.Json;
using System.Text.RegularExpressions;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Forms;

public partial class ZgtBatchConvertForm : Form
{
    private static readonly Color ZgtUiBg = Color.FromArgb(15, 23, 42);
    private static readonly Color ZgtUiPanel = Color.FromArgb(17, 24, 39);
    private static readonly Color ZgtUiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color ZgtUiCardAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color ZgtUiBorder = Color.FromArgb(55, 65, 81);
    private static readonly Color ZgtUiText = Color.FromArgb(229, 231, 235);
    private static readonly Color ZgtUiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color ZgtUiAccent = Color.FromArgb(34, 211, 238);
    private static readonly Color ZgtUiAccentDark = Color.FromArgb(8, 145, 178);

    private ZgtIndex? _currentZgt;
    private Bitmap? _maskBitmap;
    private Bitmap? _cscanBitmap;
    private short[]? _currentTrace;
    private string? _selectedZgtPath;

    private int _selectedPixelX = -1;
    private int _selectedPixelY = -1;

    private int _gateStart = 10;
    private int _gateLength = 30;

    private bool _dragGateStart;
    private bool _dragGateEnd;

    private bool _syncingGateUi; //new field
    private bool _syncingSubGateUi;

    // When the user clicks a colored XGate slice in the A-scan preview,
    // the main C-scan preview can temporarily show that slice without
    // changing the main XGate slider/length values.
    private GateWindow? _selectedPreviewXGate;

    // Live C-scan preview update fields
    private readonly System.Windows.Forms.Timer _liveCscanTimer = new();
    private bool _liveCscanPreviewRunning;
    private bool _liveCscanPreviewPending;

    private const int MaxContactSheetSlices = 80;
    private const int MaxGifFrames = 200;
    private const int MaxAscanSliceLabels = 14;

    private static readonly Color[] SubGatePalette =
    {
        Color.FromArgb(255, 77, 109),
        Color.FromArgb(52, 152, 219),
        Color.FromArgb(46, 204, 113),
        Color.FromArgb(241, 196, 15),
        Color.FromArgb(155, 89, 182),
        Color.FromArgb(230, 126, 34),
        Color.FromArgb(26, 188, 156),
        Color.FromArgb(231, 76, 60),
        Color.FromArgb(52, 73, 94),
        Color.FromArgb(127, 140, 141)
    };

    private sealed class GateWindow
    {
        public int Index { get; init; }
        public int Start { get; init; }
        public int End { get; init; }

        public int Length => End - Start;
        public string RangeTag => $"{Start}_{End}";
        public string Name => $"X_{Index}";
        public string DisplayText => $"{Name}: [{Start}, {End})";
    }

    private sealed class AscanPreviewTrace
    {
        public required short[] Trace { get; init; }
        public int X { get; init; }
        public int Y { get; init; }
    }

    private sealed class AutoDetectionCandidate
    {
        public required string Label { get; init; }
        public ZgtCscanMode Mode { get; init; }
        public required string ImagePath { get; init; }
        public SamDetectionResult Detection { get; init; } = new();
        public double Score { get; set; }
    }

    //new settings
    private sealed class PersistedZgtSettings
    {
        public int GateStart { get; set; } = 10;
        public int GateLength { get; set; } = 30;
        public string Mode { get; set; } = nameof(ZgtCscanMode.GateAbsPeak);
        public string LastInputFolder { get; set; } = string.Empty;
        public bool LiveCscanUpdate { get; set; }
        public bool AutoDetectionFromFullWaveform { get; set; } = true;

        public bool EnableSubGateSlicing { get; set; }
        public string SubGateMode { get; set; } = "Equal";
        public int EqualSliceCount { get; set; } = 5;
        public int SliceWidth { get; set; } = 10;
        public int SliceStep { get; set; } = 10;
        public bool ExportFullGate { get; set; } = true;
        public bool ExportSubGatePngs { get; set; } = true;
        public bool ExportContactSheet { get; set; } = true;

        public bool ExportZWindowGif { get; set; }
        public int GifGateWidth { get; set; } = 30;
        public int GifStep { get; set; } = 30;
        public int GifDelayMs { get; set; } = 120;
        public bool IncludeAscanPreviewInGif { get; set; } = true;
    }

    private static readonly Regex PositionRegex = new(
        @"X\s*(\d+)\s*Y\s*(\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ZGateRegex = new(
        @"Z\s*Gate\s*(\d+)|ZGate\s*(\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private bool _settingsPromptShown;
    private readonly string _runStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

    public string? InitialInputFolder { get; set; }

    /// <summary>
    /// Project root supplied by MainForm. When set, automatic ZGT discovery is
    /// constrained to this folder so the parser cannot accidentally use ZGT
    /// files from another project.
    /// </summary>
    public string? ProjectRootFolder { get; set; }

    public ZgtBatchConvertResult? LastResult { get; private set; }

    // === NEW: Visual tray map fields ===
    private Panel? _trayScrollPanel;
    private TableLayoutPanel? _trayTable;
    private readonly Dictionary<string, CheckBox> _positionCheckBoxes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _positionToFilePath = new(StringComparer.OrdinalIgnoreCase);
    private int _maxX = 0;
    private int _maxY = 0;

    public ZgtBatchConvertForm()
    {
        InitializeComponent();
        AppLogger.Info("ZgtBatchConvertForm", "Constructed. RunStamp={RunStamp}", _runStamp);
        RepairPreviewUiAfterDesignerChanges();
        Shown += (_, _) => ApplyPreviewSplitterDistance();

        // Initialize tooltip and "?" help button
        InitializeCscanHelpControls();

        cmbCscanMode.DataSource = Enum.GetValues(typeof(ZgtCscanMode));
        cmbCscanMode.SelectedItem = ZgtCscanMode.GateAbsPeak;
        cmbCscanMode.SelectedIndexChanged += cmbCscanMode_SelectedIndexChanged;

        _liveCscanTimer.Interval = 180; // debounce delay after XGate changes
        _liveCscanTimer.Tick += LiveCscanTimer_Tick;

        trkGateStart.Minimum = 0;
        trkGateStart.Maximum = 100;
        trkGateStart.Value = _gateStart;
        trkGateStart.TickStyle = TickStyle.None;

        nudGateLength.Minimum = 1;
        nudGateLength.Maximum = 1000000;
        nudGateLength.Value = _gateLength;

        ConfigureSubGateUiDefaults();

        UpdateGateUi();
        UpdateSubGateUiState();
        lblSelectedPixel.Text = "Selected pixel: none";
        UpdateUiState();

        ApplyZgtScientificDarkTheme();
    }

    private void ApplyZgtScientificDarkTheme()
    {
        Text = "ZGT Scientific Inspector / Batch Extractor";
        BackColor = ZgtUiBg;
        ForeColor = ZgtUiText;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

        ApplyZgtThemeRecursive(this);
        StyleZgtPrimaryButton(btnGeneratePreview);
        StyleZgtPrimaryButton(btnExportSelected);
        StyleZgtSecondaryButton(btnBrowseInput);
        StyleZgtSecondaryButton(btnBrowseOutput);
        StyleZgtSecondaryButton(btnFindZgtFiles);
        StyleZgtSecondaryButton(btnSelectAll);
        StyleZgtSecondaryButton(btnSelectNone);
        if (btnCscanHelp is not null)
            StyleZgtSecondaryButton(btnCscanHelp);
    }

    private void ApplyZgtThemeRecursive(Control root)
    {
        foreach (Control c in root.Controls)
        {
            switch (c)
            {
                case LinkLabel link:
                    link.LinkColor = ZgtUiAccent;
                    link.ActiveLinkColor = Color.White;
                    link.VisitedLinkColor = ZgtUiAccent;
                    link.ForeColor = ZgtUiAccent;
                    link.BackColor = Color.Transparent;
                    break;

                case Label label:
                    if (label.ForeColor == SystemColors.ControlText || label.ForeColor == Color.Black)
                        label.ForeColor = ZgtUiText;
                    else if (label.ForeColor == Color.DimGray)
                        label.ForeColor = ZgtUiMuted;
                    label.BackColor = Color.Transparent;
                    break;

                case GroupBox group:
                    group.BackColor = ZgtUiCard;
                    group.ForeColor = ZgtUiText;
                    break;

                case SplitContainer split:
                    split.BackColor = ZgtUiBg;
                    split.Panel1.BackColor = ZgtUiBg;
                    split.Panel2.BackColor = ZgtUiBg;
                    break;

                case TabControl tab:
                    tab.BackColor = ZgtUiCard;
                    tab.ForeColor = ZgtUiText;
                    break;

                // TabPage inherits from Panel, so it must be handled before Panel.
                case TabPage page:
                    page.BackColor = ZgtUiCard;
                    page.ForeColor = ZgtUiText;
                    page.UseVisualStyleBackColor = false;
                    break;

                case Panel panel:
                    if (panel == panelFolderBar)
                        panel.BackColor = Color.FromArgb(11, 18, 32);
                    else if (panel == panelAscan || panel == panelTrayMapHost)
                        panel.BackColor = Color.FromArgb(10, 15, 25);
                    else
                        panel.BackColor = ZgtUiPanel;
                    break;

                case TextBox textBox:
                    textBox.BackColor = Color.FromArgb(15, 23, 42);
                    textBox.ForeColor = ZgtUiText;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;

                case ComboBox combo:
                    combo.BackColor = Color.FromArgb(15, 23, 42);
                    combo.ForeColor = ZgtUiText;
                    combo.FlatStyle = FlatStyle.Flat;
                    break;

                case CheckedListBox checkedList:
                    checkedList.BackColor = Color.FromArgb(15, 23, 42);
                    checkedList.ForeColor = ZgtUiText;
                    checkedList.BorderStyle = BorderStyle.FixedSingle;
                    break;

                case CheckBox checkBox:
                    checkBox.ForeColor = ZgtUiMuted;
                    checkBox.BackColor = Color.Transparent;
                    break;

                case RadioButton radio:
                    radio.ForeColor = ZgtUiMuted;
                    radio.BackColor = Color.Transparent;
                    break;

                case NumericUpDown nud:
                    nud.BackColor = Color.FromArgb(15, 23, 42);
                    nud.ForeColor = ZgtUiText;
                    break;

                case PictureBox pictureBox:
                    pictureBox.BackColor = Color.FromArgb(10, 15, 25);
                    break;
            }

            ApplyZgtThemeRecursive(c);
        }
    }

    private static void StyleZgtPrimaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = ZgtUiAccent;
        button.BackColor = ZgtUiAccentDark;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
    }

    private static void StyleZgtSecondaryButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = ZgtUiBorder;
        button.BackColor = ZgtUiCardAlt;
        button.ForeColor = ZgtUiText;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
    }

    /// <summary>
    /// Designer edits can accidentally move the preview controls into a hidden SplitContainer panel
    /// or remove event subscriptions. This method repairs the expected preview hierarchy at runtime.
    ///
    /// Final layout:
    /// Left side  = tray positions + compact valid-pixel map + log.
    /// Right side = large C-scan preview/export settings + A-scan preview.
    /// </summary>
    private void RepairPreviewUiAfterDesignerChanges()
    {
        RestorePreviewEventHandlers();

        ArrangeLeftPanelWithCompactValidPixelMap();
        ArrangeRightPreviewPanel();

        // If a split panel was hidden/collapsed in the Designer, unhide the panels required
        // for the C-scan, A-scan and pixel-selection previews.
        splitMain.Panel1Collapsed = false;
        splitMain.Panel2Collapsed = false;
        splitRightVertical.Panel1Collapsed = false;
        splitRightVertical.Panel2Collapsed = false;

        EnsureControlAndParentsVisible(grpFiles);
        EnsureControlAndParentsVisible(grpPreview);
        EnsureControlAndParentsVisible(grpAscan);
        EnsureControlAndParentsVisible(panelAscan);
        EnsureControlAndParentsVisible(grpMask);
        EnsureControlAndParentsVisible(picMask);

        panelAscan.BringToFront();
        picMask.BringToFront();
    }

    private void ArrangeLeftPanelWithCompactValidPixelMap()
    {
        RehomeControl(grpFiles, splitMain.Panel1, DockStyle.Fill);

        TableLayoutPanel? leftLayout = grpFiles.Controls
            .OfType<TableLayoutPanel>()
            .FirstOrDefault(p => p.Name == "leftPreviewLayout");

        if (leftLayout == null)
        {
            leftLayout = new TableLayoutPanel
            {
                Name = "leftPreviewLayout",
                ColumnCount = 1,
                RowCount = 4,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            grpFiles.Controls.Add(leftLayout);
        }

        leftLayout.SuspendLayout();
        try
        {
            leftLayout.Controls.Clear();
            leftLayout.ColumnStyles.Clear();
            leftLayout.RowStyles.Clear();

            leftLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));   // select buttons/count
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 152F));  // tray map
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // compact valid-pixel map
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140F));  // log

            PrepareLayoutChild(panelFileButtons);
            PrepareLayoutChild(panelTrayMapHost);
            PrepareLayoutChild(grpMask);
            PrepareLayoutChild(txtLog);

            leftLayout.Controls.Add(panelFileButtons, 0, 0);
            leftLayout.Controls.Add(panelTrayMapHost, 0, 1);
            leftLayout.Controls.Add(grpMask, 0, 2);
            leftLayout.Controls.Add(txtLog, 0, 3);

            grpMask.Text = "2. Valid-pixel map / click a pixel";
            grpMask.MinimumSize = new Size(0, 170);
            picMask.SizeMode = PictureBoxSizeMode.Zoom;
            picMask.Dock = DockStyle.Fill;
        }
        finally
        {
            leftLayout.ResumeLayout(true);
        }

        leftLayout.BringToFront();
    }

    private void ArrangeRightPreviewPanel()
    {
        RehomeControl(splitRightVertical, splitMain.Panel2, DockStyle.Fill);
        splitRightVertical.Orientation = Orientation.Horizontal;
        splitRightVertical.Panel1Collapsed = false;
        splitRightVertical.Panel2Collapsed = false;

        // The old splitTopPreview/splitBottom containers are no longer needed for the requested UI.
        // Removing them from their panels prevents hidden/collapsed Panel1 settings from stealing space.
        RemoveFromParentIfPresent(splitTopPreview);
        RemoveFromParentIfPresent(splitBottom);

        RehomeControl(grpPreview, splitRightVertical.Panel1, DockStyle.Fill);
        RehomeControl(grpAscan, splitRightVertical.Panel2, DockStyle.Fill);
        RehomeControl(panelAscan, grpAscan, DockStyle.Fill);
        RehomeControl(picMask, grpMask, DockStyle.Fill);

        grpPreview.Text = "3. C-scan preview and export settings";
        grpAscan.Text = "4. A-scan XGate preview — drag green limits; X-axis in ns";

        ApplyPreviewSplitterDistance();
    }

    private void ApplyPreviewSplitterDistance()
    {
        int totalHeight = splitRightVertical.Height;
        if (totalHeight < 520)
        {
            return;
        }

        int desiredAscanHeight = Math.Min(290, Math.Max(220, totalHeight / 3));
        int desiredTopHeight = totalHeight - desiredAscanHeight - splitRightVertical.SplitterWidth;
        int safeTopHeight = Math.Max(320, desiredTopHeight);
        int maxTopHeight = Math.Max(320, totalHeight - 180 - splitRightVertical.SplitterWidth);

        splitRightVertical.SplitterDistance = Math.Min(safeTopHeight, maxTopHeight);
    }

    private static void PrepareLayoutChild(Control child)
    {
        child.Dock = DockStyle.Fill;
        child.Margin = new Padding(3);
        child.Visible = true;
        child.Enabled = true;
    }

    private static void RemoveFromParentIfPresent(Control control)
    {
        control.Parent?.Controls.Remove(control);
        control.Visible = false;
    }

    private static void RehomeControl(Control child, Control intendedParent, DockStyle dockStyle)
    {
        if (child.Parent != intendedParent)
        {
            child.Parent?.Controls.Remove(child);
            intendedParent.Controls.Add(child);
        }

        child.Dock = dockStyle;
        child.Visible = true;
        child.Enabled = true;
    }

    private static void EnsureControlAndParentsVisible(Control control)
    {
        for (Control? current = control; current != null; current = current.Parent)
        {
            // IMPORTANT:
            // Do not set Visible=true on the top-level Form here.
            // This method is called from the constructor before MainForm calls ShowDialog().
            // If we make the ZgtBatchConvertForm visible inside its own constructor,
            // ShowDialog() later throws:
            // "Form that is already visible cannot be displayed as a modal dialog box."
            if (current is Form)
            {
                current.Enabled = true;
                break;
            }

            current.Visible = true;
            current.Enabled = true;
        }
    }

    private void RestorePreviewEventHandlers()
    {
        // Detach first so this remains idempotent even if the Designer also contains the events.
        picMask.MouseClick -= picMask_MouseClick;
        picMask.MouseClick += picMask_MouseClick;
        picMask.Paint -= picMask_Paint;
        picMask.Paint += picMask_Paint;

        panelAscan.Paint -= panelAscan_Paint;
        panelAscan.Paint += panelAscan_Paint;
        panelAscan.MouseDown -= panelAscan_MouseDown;
        panelAscan.MouseDown += panelAscan_MouseDown;
        panelAscan.MouseMove -= panelAscan_MouseMove;
        panelAscan.MouseMove += panelAscan_MouseMove;
        panelAscan.MouseUp -= panelAscan_MouseUp;
        panelAscan.MouseUp += panelAscan_MouseUp;
    }

    private void ConfigureSubGateUiDefaults()
    {
        _syncingSubGateUi = true;
        try
        {
            nudEqualSlices.Minimum = 1;
            nudEqualSlices.Maximum = 500;
            nudEqualSlices.Value = 5;

            nudSliceWidth.Minimum = 1;
            nudSliceWidth.Maximum = 1_000_000;
            nudSliceWidth.Value = 10;

            nudSliceStep.Minimum = 1;
            nudSliceStep.Maximum = 1_000_000;
            nudSliceStep.Value = 10;

            nudGifGateWidth.Minimum = 1;
            nudGifGateWidth.Maximum = 1_000_000;
            nudGifGateWidth.Value = _gateLength;

            nudGifStep.Minimum = 1;
            nudGifStep.Maximum = 1_000_000;
            nudGifStep.Value = _gateLength;

            nudGifDelayMs.Minimum = 20;
            nudGifDelayMs.Maximum = 5000;
            nudGifDelayMs.Increment = 20;
            nudGifDelayMs.Value = 120;

            rbEqualSlices.Checked = true;
            chkExportFullGate.Checked = true;
            chkExportSubGatePngs.Checked = true;
            chkExportContactSheet.Checked = true;
            chkExportZWindowGif.Checked = false;
            chkGifIncludeAscanPreview.Checked = true;
        }
        finally
        {
            _syncingSubGateUi = false;
        }
    }

    protected override void OnShown(EventArgs e) //new try recall last settings
    {
        base.OnShown(e);
        AppLogger.Info("ZgtBatchConvertForm", "Form shown. ProjectRoot={ProjectRoot}, InitialInputFolder={InitialInputFolder}, InputText={InputFolder}",
            ProjectRootFolder ?? "(none)", InitialInputFolder ?? "(none)", txtInputFolder.Text);

        if (!_settingsPromptShown)
        {
            _settingsPromptShown = true;
            TryRecallLastSettings();
        }

        ApplyProjectScopedInputDefaults(forceProjectRoot: true);
        UpdateUiState();
    }

    private static string GetSettingsPath()
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RFGAN.SampleMapper");

        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "zgt_batch_settings.json");
    }

    private void TryRecallLastSettings()
    {
        string settingsPath = GetSettingsPath();
        if (!File.Exists(settingsPath))
            return;

        try
        {
            PersistedZgtSettings? settings =
                JsonSerializer.Deserialize<PersistedZgtSettings>(File.ReadAllText(settingsPath));

            if (settings is null)
                return;

            DialogResult choice = MessageBox.Show(
                this,
                "Recall last used ZGT export settings?",
                "Recall settings",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (choice != DialogResult.Yes)
                return;

            _gateStart = Math.Max(0, settings.GateStart);
            _gateLength = Math.Max(1, settings.GateLength);

            if (Enum.TryParse<ZgtCscanMode>(settings.Mode, out var parsed))
                cmbCscanMode.SelectedItem = parsed;

            chkLiveCscanUpdate.Checked = settings.LiveCscanUpdate;
            chkAutoDetectionFromFullWaveform.Checked = settings.AutoDetectionFromFullWaveform;

            if (Directory.Exists(settings.LastInputFolder) &&
                (string.IsNullOrWhiteSpace(ProjectRootFolder) || IsPathInsideOrEqual(settings.LastInputFolder, ProjectRootFolder)))
            {
                txtInputFolder.Text = settings.LastInputFolder;
                txtOutputFolder.Text = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);
            }

            _syncingSubGateUi = true;
            try
            {
                chkEnableSubGates.Checked = settings.EnableSubGateSlicing;
                rbEqualSlices.Checked = !string.Equals(settings.SubGateMode, "Sliding", StringComparison.OrdinalIgnoreCase);
                rbSlidingWindow.Checked = string.Equals(settings.SubGateMode, "Sliding", StringComparison.OrdinalIgnoreCase);

                nudEqualSlices.Value = Math.Clamp(settings.EqualSliceCount, (int)nudEqualSlices.Minimum, (int)nudEqualSlices.Maximum);
                nudSliceWidth.Value = Math.Clamp(settings.SliceWidth, (int)nudSliceWidth.Minimum, (int)nudSliceWidth.Maximum);
                nudSliceStep.Value = Math.Clamp(settings.SliceStep, (int)nudSliceStep.Minimum, (int)nudSliceStep.Maximum);

                chkExportFullGate.Checked = settings.ExportFullGate;
                chkExportSubGatePngs.Checked = settings.ExportSubGatePngs;
                chkExportContactSheet.Checked = settings.ExportContactSheet;

                chkExportZWindowGif.Checked = settings.ExportZWindowGif;
                nudGifGateWidth.Value = Math.Clamp(settings.GifGateWidth, (int)nudGifGateWidth.Minimum, (int)nudGifGateWidth.Maximum);
                nudGifStep.Value = Math.Clamp(settings.GifStep, (int)nudGifStep.Minimum, (int)nudGifStep.Maximum);
                nudGifDelayMs.Value = Math.Clamp(settings.GifDelayMs, (int)nudGifDelayMs.Minimum, (int)nudGifDelayMs.Maximum);
                chkGifIncludeAscanPreview.Checked = settings.IncludeAscanPreviewInGif;
            }
            finally
            {
                _syncingSubGateUi = false;
            }

            UpdateGateUi();
            UpdateSubGateUiState();
        }
        catch
        {
            // ignore corrupt settings
        }
    }

    private void SaveCurrentSettings()
    {
        try
        {
            var settings = new PersistedZgtSettings
            {
                GateStart = _gateStart,
                GateLength = _gateLength,
                Mode = ((ZgtCscanMode)cmbCscanMode.SelectedItem!).ToString(),
                LastInputFolder = txtInputFolder.Text.Trim(),
                LiveCscanUpdate = chkLiveCscanUpdate.Checked,
                AutoDetectionFromFullWaveform = chkAutoDetectionFromFullWaveform.Checked,

                EnableSubGateSlicing = chkEnableSubGates.Checked,
                SubGateMode = rbSlidingWindow.Checked ? "Sliding" : "Equal",
                EqualSliceCount = (int)nudEqualSlices.Value,
                SliceWidth = (int)nudSliceWidth.Value,
                SliceStep = (int)nudSliceStep.Value,
                ExportFullGate = chkExportFullGate.Checked,
                ExportSubGatePngs = chkExportSubGatePngs.Checked,
                ExportContactSheet = chkExportContactSheet.Checked,

                ExportZWindowGif = chkExportZWindowGif.Checked,
                GifGateWidth = (int)nudGifGateWidth.Value,
                GifStep = (int)nudGifStep.Value,
                GifDelayMs = (int)nudGifDelayMs.Value,
                IncludeAscanPreviewInGif = chkGifIncludeAscanPreview.Checked
            };

            File.WriteAllText(
                GetSettingsPath(),
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // non-fatal
        }
    }

    private void ApplyProjectScopedInputDefaults(bool forceProjectRoot)
    {
        string? projectRoot = !string.IsNullOrWhiteSpace(ProjectRootFolder) && Directory.Exists(ProjectRootFolder)
            ? ProjectRootFolder
            : null;

        if (projectRoot is not null && (forceProjectRoot || string.IsNullOrWhiteSpace(txtInputFolder.Text)))
            txtInputFolder.Text = projectRoot;
        else if (string.IsNullOrWhiteSpace(txtInputFolder.Text) &&
                 !string.IsNullOrWhiteSpace(InitialInputFolder) &&
                 Directory.Exists(InitialInputFolder))
            txtInputFolder.Text = InitialInputFolder;

        if (string.IsNullOrWhiteSpace(txtOutputFolder.Text))
            txtOutputFolder.Text = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);
    }

    private string GetProjectScopedOutputBaseFolder()
    {
        if (!string.IsNullOrWhiteSpace(ProjectRootFolder) && Directory.Exists(ProjectRootFolder))
            return ProjectRootFolder;

        string folder = txtInputFolder.Text.Trim();
        return Directory.Exists(folder) ? folder : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    private string GetProjectScopedSearchRoot()
    {
        if (!string.IsNullOrWhiteSpace(ProjectRootFolder) && Directory.Exists(ProjectRootFolder))
            return ProjectRootFolder;

        if (!string.IsNullOrWhiteSpace(InitialInputFolder) && Directory.Exists(InitialInputFolder))
            return InitialInputFolder;

        string folder = txtInputFolder.Text.Trim();
        return Directory.Exists(folder) ? folder : string.Empty;
    }

    private static bool IsPathInsideOrEqual(string childPath, string parentPath)
    {
        try
        {
            string child = Path.GetFullPath(childPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string parent = Path.GetFullPath(parentPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return child.StartsWith(parent, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static List<string> EnumeratePreferredZgtFiles(string folder)
    {
        return Directory.EnumerateFiles(folder, "*.zgt", SearchOption.AllDirectories)
            .Where(f =>
                Path.GetFileName(f).Contains("zgate1", StringComparison.OrdinalIgnoreCase) ||
                !Regex.IsMatch(Path.GetFileName(f), @"z\s*gate\s*\d+", RegexOptions.IgnoreCase))
            .OrderBy(Path.GetFileName)
            .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private string? ResolveZgtSearchFolderFromProject()
    {
        string searchRoot = GetProjectScopedSearchRoot();
        if (string.IsNullOrWhiteSpace(searchRoot) || !Directory.Exists(searchRoot))
            return null;

        var zgtFiles = EnumeratePreferredZgtFiles(searchRoot);
        if (zgtFiles.Count == 0)
            return searchRoot;

        var candidateFolders = zgtFiles
            .Select(Path.GetDirectoryName)
            .Where(path => !string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            .Select(path => path!)
            .GroupBy(path => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparer.OrdinalIgnoreCase)
            .Select(group => new ZgtFolderChoice
            {
                FolderPath = group.First(),
                FileCount = zgtFiles.Count(file => string.Equals(
                    Path.GetFullPath(Path.GetDirectoryName(file) ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    group.Key,
                    StringComparison.OrdinalIgnoreCase))
            })
            .OrderByDescending(choice => choice.FileCount)
            .ThenBy(choice => choice.DisplayName(searchRoot), StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (candidateFolders.Count == 0)
            return searchRoot;

        if (candidateFolders.Count == 1)
        {
            AppendLog($"Auto-selected ZGT folder: {candidateFolders[0].FolderPath}");
            return candidateFolders[0].FolderPath;
        }

        string? selected = PromptForZgtFolderChoice(candidateFolders, searchRoot);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            AppendLog($"Selected ZGT folder: {selected}");
            return selected;
        }

        return null;
    }

    private sealed class ZgtFolderChoice
    {
        public string FolderPath { get; init; } = string.Empty;
        public int FileCount { get; init; }

        public string DisplayName(string root)
        {
            string rel;
            try
            {
                rel = Path.GetRelativePath(root, FolderPath);
            }
            catch
            {
                rel = FolderPath;
            }

            if (string.IsNullOrWhiteSpace(rel) || rel == ".")
                rel = Path.GetFileName(FolderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            return $"{rel}   ({FileCount} ZGT file{(FileCount == 1 ? string.Empty : "s")})";
        }

        public override string ToString() => FolderPath;
    }

    private string? PromptForZgtFolderChoice(List<ZgtFolderChoice> choices, string root)
    {
        using var form = new Form
        {
            Text = "Choose ZGT input folder",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(720, 420),
            MinimizeBox = false,
            MaximizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            BackColor = ZgtUiBg,
            ForeColor = ZgtUiText
        };

        var label = new Label
        {
            Text = "Multiple folders containing ZGT files were found inside the active project. Choose which folder to use:",
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(12),
            ForeColor = ZgtUiText
        };

        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = ZgtUiCard,
            ForeColor = ZgtUiText,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 9f)
        };

        foreach (var choice in choices)
            list.Items.Add(choice.DisplayName(root));
        if (list.Items.Count > 0)
            list.SelectedIndex = 0;

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12), BackColor = ZgtUiPanel };
        var ok = new Button { Text = "Use selected folder", DialogResult = DialogResult.OK, Width = 150, Dock = DockStyle.Right };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90, Dock = DockStyle.Right };
        bottom.Controls.Add(ok);
        bottom.Controls.Add(cancel);
        form.Controls.Add(list);
        form.Controls.Add(bottom);
        form.Controls.Add(label);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        if (form.ShowDialog(this) != DialogResult.OK || list.SelectedIndex < 0)
            return null;

        return choices[list.SelectedIndex].FolderPath;
    }

    private static string BuildDefaultOutputFolder(string inputFolder, bool detectionSource = false)
    {
        string folderName = detectionSource ? "_ZgtDetectionPng" : "_ZgtExportedPng";
        string baseFolder = Path.Combine(inputFolder, folderName);
        if (!Directory.Exists(baseFolder))
            return baseFolder;

        return baseFolder + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
    }

    private static string ExtractPositionKeyFromFileName(string path)
    {
        Match match = PositionRegex.Match(Path.GetFileNameWithoutExtension(path));
        if (!match.Success)
            return string.Empty;

        return $"X{match.Groups[1].Value} Y{match.Groups[2].Value}";
    }

    /// <summary>
    /// Configures C-scan help tooltips. The help button itself is Designer-owned so
    /// it remains visible and editable in Visual Studio Designer.
    /// </summary>
    private void InitializeCscanHelpControls()
    {
        if (toolTip1 == null)
            toolTip1 = new System.Windows.Forms.ToolTip(components);

        toolTip1.AutoPopDelay = 45000;
        toolTip1.InitialDelay = 600;
        toolTip1.ReshowDelay = 200;
        toolTip1.ShowAlways = true;

        toolTip1.SetToolTip(lblCscanMode, "Select the method used to generate the C-scan image from the ultrasonic A-scan data.");
        toolTip1.SetToolTip(cmbCscanMode, "Different modes highlight different features. Click '?' for details.");
        toolTip1.SetToolTip(btnCscanHelp, "Click for detailed explanation of each C-scan mode");
        toolTip1.SetToolTip(chkLiveCscanUpdate, "When enabled, changing the XGate start, XGate length, or C-scan mode automatically regenerates the C-scan preview.");
        toolTip1.SetToolTip(chkExportAsDetectionSource, "Exports images intended only for sample boundary detection. The main measurement image/mask remain used for final quantification.");
        toolTip1.SetToolTip(chkAutoDetectionFromFullWaveform, "When exporting a detection source, generate full-waveform PeakToPeak and AbsPeak C-scans, run the sample detector on both, compare the rectangles, and keep the better detection image.");
        toolTip1.SetToolTip(panelAscan, "A-scan preview. Drag the green XGate limits to adjust the main XGate. Colored bands show XGate slices. Click a colored slice to jump the C-scan preview to that slice. The X-axis is shown in nanoseconds when Header[2] contains the sample rate in MS/s.");
        toolTip1.SetToolTip(chkEnableSubGates, "When enabled, the selected main XGate is split into colored XGate slices shown in the A-scan preview.");
        toolTip1.SetToolTip(chkExportZWindowGif, "Creates an animated depth sweep through the Z trace using the selected C-scan mode.");
        toolTip1.SetToolTip(chkGifIncludeAscanPreview, "When enabled, each GIF frame gets a bottom A-scan preview with the active XGate window highlighted and an ns X-axis.");
    }

    private static string ExtractZGateToken(string path)
    {
        Match match = ZGateRegex.Match(Path.GetFileNameWithoutExtension(path));
        if (!match.Success)
            return "ZGate1";

        string gateNumber = match.Groups[1].Success
            ? match.Groups[1].Value
            : match.Groups[2].Value;

        return $"ZGate{gateNumber}";
    }

    private string BuildRawPngBaseName(string zgtPath)
    {
        string pos = ExtractPositionKeyFromFileName(zgtPath);
        string zgate = ExtractZGateToken(zgtPath);

        if (!string.IsNullOrWhiteSpace(pos))
            return $"RawImageAll {pos} {zgate}";

        return $"RawImageAll {Path.GetFileNameWithoutExtension(zgtPath)}";
    }

    private string MakeUniqueOutputPath(string outputFolder, string baseNameWithoutExtension)
    {
        return MakeUniqueOutputPath(outputFolder, baseNameWithoutExtension, ".png");
    }

    private string MakeUniqueOutputPath(string outputFolder, string baseNameWithoutExtension, string extension)
    {
        string safeExtension = extension.StartsWith(".") ? extension : "." + extension;
        string outputPath = Path.Combine(outputFolder, baseNameWithoutExtension + safeExtension);
        if (!File.Exists(outputPath))
            return outputPath;

        int i = 1;
        while (true)
        {
            string candidate = Path.Combine(outputFolder, $"{baseNameWithoutExtension}_{_runStamp}_{i}{safeExtension}");
            if (!File.Exists(candidate))
                return candidate;

            i++;
        }
    }


    private void UpdateGateUi()
    {
        _syncingGateUi = true;
        try
        {
            if (_currentZgt != null)
            {
                int maxStart = Math.Max(0, _currentZgt.TraceLength - 2);
                trkGateStart.Minimum = 0;
                trkGateStart.Maximum = maxStart;
                trkGateStart.LargeChange = Math.Max(1, _currentZgt.TraceLength / 50);
                trkGateStart.SmallChange = 1;
            }

            if (_currentZgt != null)
                _gateStart = Math.Clamp(_gateStart, 0, Math.Max(0, _currentZgt.TraceLength - 2));

            if (trkGateStart.Maximum >= trkGateStart.Minimum)
            {
                int safeValue = Math.Clamp(_gateStart, trkGateStart.Minimum, trkGateStart.Maximum);
                if (trkGateStart.Value != safeValue)
                    trkGateStart.Value = safeValue;
            }

            if (nudGateLength.Value != _gateLength)
                nudGateLength.Value = _gateLength;

            lblGateStartValue.Text = _gateStart.ToString();
            lblGateEndValue.Text = (_gateStart + _gateLength).ToString();

            if (_currentZgt != null)
            {
                int maxTrace = Math.Max(1, _currentZgt.TraceLength);

                nudSliceWidth.Maximum = maxTrace;
                nudSliceStep.Maximum = maxTrace;
                nudGifGateWidth.Maximum = maxTrace;
                nudGifStep.Maximum = maxTrace;

                if (nudSliceWidth.Value > maxTrace) nudSliceWidth.Value = maxTrace;
                if (nudSliceStep.Value > maxTrace) nudSliceStep.Value = maxTrace;
                if (nudGifGateWidth.Value > maxTrace) nudGifGateWidth.Value = maxTrace;
                if (nudGifStep.Value > maxTrace) nudGifStep.Value = maxTrace;
            }

            UpdateSubGatePreviewSummary();
        }
        finally
        {
            _syncingGateUi = false;
        }
    }

    private void SubGateUi_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncingSubGateUi)
            return;

        ClearSelectedPreviewXGate(invalidate: false);
        UpdateSubGateUiState();
    }

    private void UpdateSubGateUiState()
    {
        bool subGateEnabled = chkEnableSubGates.Checked;
        bool equalMode = rbEqualSlices.Checked;
        bool gifEnabled = chkExportZWindowGif.Checked;

        rbEqualSlices.Enabled = subGateEnabled;
        rbSlidingWindow.Enabled = subGateEnabled;

        lblEqualSlices.Enabled = subGateEnabled && equalMode;
        nudEqualSlices.Enabled = subGateEnabled && equalMode;

        lblSliceWidth.Enabled = subGateEnabled && !equalMode;
        nudSliceWidth.Enabled = subGateEnabled && !equalMode;
        lblSliceStep.Enabled = subGateEnabled && !equalMode;
        nudSliceStep.Enabled = subGateEnabled && !equalMode;

        chkExportFullGate.Enabled = subGateEnabled;
        chkExportSubGatePngs.Enabled = subGateEnabled;
        chkExportContactSheet.Enabled = subGateEnabled;

        lblGifGateWidth.Enabled = gifEnabled;
        nudGifGateWidth.Enabled = gifEnabled;
        lblGifStep.Enabled = gifEnabled;
        nudGifStep.Enabled = gifEnabled;
        lblGifDelay.Enabled = gifEnabled;
        nudGifDelayMs.Enabled = gifEnabled;
        chkGifIncludeAscanPreview.Enabled = gifEnabled;

        string modeText = equalMode
            ? $"{nudEqualSlices.Value:0} equal XGate(s)"
            : $"sliding width={nudSliceWidth.Value:0}, step={nudSliceStep.Value:0}";

        grpSubGateExport.Text = subGateEnabled
            ? $"XGate slicing enabled: {modeText}"
            : "XGate slicing";

        grpGifExport.Text = gifEnabled
            ? $"Z-window GIF enabled: width={nudGifGateWidth.Value:0}, step={nudGifStep.Value:0}"
            : "Z-window GIF";

        UpdateSubGatePreviewSummary();
        panelAscan.Invalidate();
    }

    private void UpdateSubGatePreviewSummary()
    {
        if (lblSubGatePreview == null)
            return;

        if (_currentZgt == null)
        {
            lblSubGatePreview.Text = "Preview: load a ZGT file to see XGate ranges.";
            return;
        }

        var (g0, g1) = _currentZgt.ResolveGateSamples(_gateStart, _gateLength);

        if (!chkEnableSubGates.Checked)
        {
            lblSubGatePreview.Text = $"Preview: main XGate [{g0}, {g1}) = {FormatWindowNs(_currentZgt, g0, g1)} only.";
            return;
        }

        GateWindow? selectedPreviewGate = GetSelectedPreviewXGateIfValid(_currentZgt, g0, g1);

        try
        {
            List<GateWindow> windows = BuildSubGateWindows(_currentZgt, g0, g1);
            string mode = rbEqualSlices.Checked ? "equal" : "sliding";

            string selectedText = selectedPreviewGate == null
                ? string.Empty
                : $"   |   C-scan showing {selectedPreviewGate.Name} [{selectedPreviewGate.Start},{selectedPreviewGate.End}) = {FormatWindowNs(_currentZgt, selectedPreviewGate.Start, selectedPreviewGate.End)}";

            if (windows.Count <= 6)
            {
                lblSubGatePreview.Text = "Preview: " + string.Join("  |  ", windows.Select(w => $"{w.Name} [{w.Start},{w.End})")) + selectedText;
            }
            else
            {
                GateWindow first = windows[0];
                GateWindow last = windows[^1];
                lblSubGatePreview.Text = $"Preview: {windows.Count} {mode} XGates from [{g0}, {g1}). First {first.Name} [{first.Start},{first.End}), last {last.Name} [{last.Start},{last.End}).{selectedText}";
            }
        }
        catch (Exception ex)
        {
            lblSubGatePreview.Text = $"Preview: invalid XGate settings ({ex.Message}).";
        }
    }

    private Rectangle GetAscanPlotRect()
    {
        // Extra bottom margin is reserved for the nanosecond X-axis tick labels.
        return new Rectangle(
            54,
            22,
            Math.Max(50, panelAscan.Width - 78),
            Math.Max(50, panelAscan.Height - 64));
    }

    private static double? GetSampleIntervalNs(ZgtIndex? zgt)
    {
        return zgt?.SampleIntervalNsIfHeader2IsMsps;
    }

    private static double SampleToNs(ZgtIndex? zgt, int sampleIndex)
    {
        double dtNs = GetSampleIntervalNs(zgt) ?? 1.0;
        return Math.Max(0, sampleIndex) * dtNs;
    }

    private static string FormatNs(double ns)
    {
        if (Math.Abs(ns) >= 1000)
            return ns.ToString("0");

        if (Math.Abs(ns) >= 100)
            return ns.ToString("0.0");

        return ns.ToString("0.##");
    }

    private static string FormatSampleBoundary(ZgtIndex? zgt, int sampleIndex)
    {
        if (GetSampleIntervalNs(zgt).HasValue)
            return $"{FormatNs(SampleToNs(zgt, sampleIndex))} ns";

        return $"sample {sampleIndex}";
    }

    private static string FormatWindowNs(ZgtIndex? zgt, int start, int end)
    {
        if (GetSampleIntervalNs(zgt).HasValue)
            return $"{FormatNs(SampleToNs(zgt, start))}–{FormatNs(SampleToNs(zgt, end))} ns";

        return $"samples [{start}, {end})";
    }


    private void UpdateUiState()
    {
        bool hasFile = _currentZgt != null;

        btnGeneratePreview.Enabled = hasFile;
        // NEW: use tray checkboxes instead of clbZgtFiles.CheckedItems
        bool hasSelection = _positionCheckBoxes.Values.Any(chk => chk.Checked && chk.Enabled);
        btnExportSelected.Enabled = hasSelection && !string.IsNullOrWhiteSpace(txtOutputFolder.Text);
        trkGateStart.Enabled = hasFile;
        nudGateLength.Enabled = hasFile;
        cmbCscanMode.Enabled = hasFile;
        chkLiveCscanUpdate.Enabled = hasFile;
        chkAutoDetectionFromFullWaveform.Enabled = chkExportAsDetectionSource.Checked;
        picMask.Enabled = hasFile;
        panelAscan.Enabled = hasFile;
        btnSelectAll.Enabled = _positionToFilePath.Count > 0;
        btnSelectNone.Enabled = _positionToFilePath.Count > 0;
        UpdateZgtWorkflowGuidance();
    }

    private void UpdateZgtWorkflowGuidance()
    {
        bool hasInput = !string.IsNullOrWhiteSpace(txtInputFolder.Text) && Directory.Exists(txtInputFolder.Text.Trim());
        bool hasFiles = _positionToFilePath.Count > 0;
        bool hasLoadedPreview = _currentZgt is not null;
        bool hasSelection = _positionCheckBoxes.Values.Any(chk => chk.Checked && chk.Enabled);
        bool hasOutput = !string.IsNullOrWhiteSpace(txtOutputFolder.Text);

        var statuses = new Dictionary<GuidedWorkflowStep, WorkflowStepVisualStatus>
        {
            [GuidedWorkflowStep.DataCollection] = hasInput ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Error,
            [GuidedWorkflowStep.ImageSource] = hasFiles ? WorkflowStepVisualStatus.Complete : (hasInput ? WorkflowStepVisualStatus.Current : WorkflowStepVisualStatus.NotStarted),
            [GuidedWorkflowStep.SampleDetection] = hasLoadedPreview ? WorkflowStepVisualStatus.Complete : (hasFiles ? WorkflowStepVisualStatus.Current : WorkflowStepVisualStatus.NotStarted),
            [GuidedWorkflowStep.VerifySampleRoi] = WorkflowStepVisualStatus.NotStarted,
            [GuidedWorkflowStep.DefectQuantification] = hasSelection ? WorkflowStepVisualStatus.Complete : (hasLoadedPreview ? WorkflowStepVisualStatus.Current : WorkflowStepVisualStatus.NotStarted),
            [GuidedWorkflowStep.ReviewResults] = WorkflowStepVisualStatus.NotStarted,
            [GuidedWorkflowStep.Export] = hasSelection && hasOutput ? WorkflowStepVisualStatus.Current : WorkflowStepVisualStatus.NotStarted
        };

        GuidedWorkflowStep current = !hasInput
            ? GuidedWorkflowStep.DataCollection
            : !hasFiles
                ? GuidedWorkflowStep.ImageSource
                : !hasLoadedPreview
                    ? GuidedWorkflowStep.SampleDetection
                    : !hasSelection
                        ? GuidedWorkflowStep.DefectQuantification
                        : GuidedWorkflowStep.Export;

        workflowStepBar?.SetWorkflow(current, statuses);
        if (lblWorkflowInstruction is not null)
        {
            lblWorkflowInstruction.Text = current switch
            {
                GuidedWorkflowStep.DataCollection => "Select the folder containing ZGT files.",
                GuidedWorkflowStep.ImageSource => "Click Find ZGT files and choose tray positions.",
                GuidedWorkflowStep.SampleDetection => "Select a file and generate/inspect a C-scan preview.",
                GuidedWorkflowStep.DefectQuantification => "Select the ZGT positions to export as SAM images.",
                GuidedWorkflowStep.Export => "Export selected PNGs; use them as raw/detection images in MainForm.",
                _ => "ZGT workflow ready."
            };
        }
    }

    private void AppendLog(string text)
    {
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
        AppLogger.Info("ZgtBatchConvertForm", text);
    }

    private void btnBrowseInput_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Browse input clicked. CurrentInput={InputFolder}, ProjectRoot={ProjectRoot}",
            txtInputFolder.Text, ProjectRootFolder ?? "(none)");
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select folder containing ZGT files",
            UseDescriptionForTitle = true
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
        {
            if (!string.IsNullOrWhiteSpace(ProjectRootFolder) && Directory.Exists(ProjectRootFolder) &&
                !IsPathInsideOrEqual(fbd.SelectedPath, ProjectRootFolder))
            {
                MessageBox.Show(this,
                    "The ZGT input must be inside the active project folder. Please choose a folder under:\n" + ProjectRootFolder,
                    "Folder outside project",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            AppLogger.Info("ZgtBatchConvertForm", "Input folder selected. Folder={Folder}", fbd.SelectedPath);
            txtInputFolder.Text = fbd.SelectedPath;
            txtOutputFolder.Text = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);
        }

        UpdateUiState();
    }

    private void btnBrowseOutput_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Browse output clicked. CurrentOutput={OutputFolder}", txtOutputFolder.Text);
        using var fbd = new FolderBrowserDialog
        {
            Description = "Select output folder for PNG images",
            UseDescriptionForTitle = true
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
        {
            AppLogger.Info("ZgtBatchConvertForm", "Output folder selected. Folder={Folder}", fbd.SelectedPath);
            txtOutputFolder.Text = fbd.SelectedPath;
        }

        UpdateUiState();
    }

    private void btnFindZgtFiles_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Find ZGT files clicked. ProjectRoot={ProjectRoot}, InputFolder={InputFolder}", ProjectRootFolder ?? "(none)", txtInputFolder.Text);
        string? folder = ResolveZgtSearchFolderFromProject();
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            MessageBox.Show(this, "Please select a valid project/input folder first.", "Invalid folder",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        txtInputFolder.Text = folder;
        txtOutputFolder.Text = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);

        var files = EnumeratePreferredZgtFiles(folder);
        AppLogger.Info("ZgtBatchConvertForm", "ZGT search completed. Folder={Folder}, Count={Count}", folder, files.Count);

        if (files.Count == 0)
        {
            MessageBox.Show(this,
                "No ZGT files were found inside:\n" + folder,
                "No ZGT files",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        // === NEW: Build position map (one file per unique X Y position) ===
        _positionToFilePath.Clear();
        _maxX = 0;
        _maxY = 0;

        foreach (string file in files)
        {
            string pos = ExtractPositionKeyFromFileName(file);
            if (!string.IsNullOrEmpty(pos))
            {
                _positionToFilePath[pos] = file; // last one wins (ZGate1 preferred by filter)
            }
        }

        // Determine grid dimensions
        foreach (var pos in _positionToFilePath.Keys)
        {
            var (x, y) = ParsePosition(pos);
            if (x > 0 && y > 0)
            {
                _maxX = Math.Max(_maxX, x);
                _maxY = Math.Max(_maxY, y);
            }
        }

        lblFoundCount.Text = $"{_positionToFilePath.Count} position(s) ({_maxX}×{_maxY})";
        AppendLog($"Found {_positionToFilePath.Count} unique ZGT positions. Grid size: {_maxX}×{_maxY}");

        BuildTrayMap();

        UpdateUiState();

        // Auto-load first position for preview (like old listbox)
        if (_positionToFilePath.Count > 0)
        {
            string firstPos = _positionToFilePath.Keys.FirstOrDefault() ?? string.Empty;
            if (!string.IsNullOrEmpty(firstPos) && _positionToFilePath.TryGetValue(firstPos, out var firstFile))
            {
                LoadSelectedZgt(firstFile);
            }
        }
    }

    /// <summary>
    /// NEW: Parses "X12 Y5" into (12,5). Returns (-1,-1) on failure.
    /// </summary>
    private (int X, int Y) ParsePosition(string posKey)
    {
        var match = PositionRegex.Match(posKey);
        if (match.Success &&
            int.TryParse(match.Groups[1].Value, out int x) &&
            int.TryParse(match.Groups[2].Value, out int y))
        {
            return (x, y);
        }
        return (-1, -1);
    }

    /// <summary>
    /// Builds the compact tray map using fixed-size square cells.
    /// The map is placed inside panelTrayMapHost so it no longer overlaps the header controls
    /// and therefore Y1 / X header labels remain visible.
    /// </summary>
    private void BuildTrayMap()
    {
        if (_trayScrollPanel == null)
        {
            _trayScrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                Padding = new Padding(6)
            };

            _trayTable = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.None,
                Location = new Point(6, 6),
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
                BackColor = Color.White,
                Margin = new Padding(0),
                Padding = new Padding(0),
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };

            _trayScrollPanel.Controls.Add(_trayTable);

            // The old CheckedListBox stays as a designer-visible fallback, but the tray view replaces it at runtime.
            if (clbZgtFiles.Parent != null)
                clbZgtFiles.Visible = false;

            panelTrayMapHost.Controls.Clear();
            panelTrayMapHost.Controls.Add(_trayScrollPanel);
            panelTrayMapHost.BringToFront();
        }

        if (_trayTable == null)
            return;

        _trayTable.SuspendLayout();
        try
        {
            _trayTable.Controls.Clear();
            _trayTable.RowStyles.Clear();
            _trayTable.ColumnStyles.Clear();
            _positionCheckBoxes.Clear();

            if (_maxX <= 0 || _maxY <= 0 || _positionToFilePath.Count == 0)
                return;

            // Compact equal-size cells. 30 px keeps even a 22-wide tray readable in the left panel.
            const int cellSize = 30;
            const int headerHeight = 24;
            const int yLabelWidth = 40;

            int desiredHeight = headerHeight + (_maxY * cellSize) + 28;
            panelTrayMapHost.Height = Math.Min(260, Math.Max(116, desiredHeight));

            _trayTable.ColumnCount = _maxX + 1;
            _trayTable.RowCount = _maxY + 1;

            _trayTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, yLabelWidth));
            for (int x = 1; x <= _maxX; x++)
                _trayTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, cellSize));

            _trayTable.RowStyles.Add(new RowStyle(SizeType.Absolute, headerHeight));
            for (int y = 1; y <= _maxY; y++)
                _trayTable.RowStyles.Add(new RowStyle(SizeType.Absolute, cellSize));

            _trayTable.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                Margin = new Padding(0),
                BackColor = Color.White
            }, 0, 0);

            for (int x = 1; x <= _maxX; x++)
            {
                var lblX = new Label
                {
                    Text = $"X{x}",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0),
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 60, 130),
                    BackColor = Color.White
                };
                _trayTable.Controls.Add(lblX, x, 0);
            }

            for (int y = 1; y <= _maxY; y++)
            {
                var lblY = new Label
                {
                    Text = $"Y{y}",
                    TextAlign = ContentAlignment.MiddleCenter,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0),
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 60, 130),
                    BackColor = Color.White
                };
                _trayTable.Controls.Add(lblY, 0, y);

                for (int x = 1; x <= _maxX; x++)
                {
                    string posKey = $"X{x} Y{y}";
                    bool hasFile = _positionToFilePath.ContainsKey(posKey);

                    var chk = new CheckBox
                    {
                        Appearance = Appearance.Button,
                        Dock = DockStyle.Fill,
                        FlatStyle = FlatStyle.Flat,
                        CheckAlign = ContentAlignment.MiddleCenter,
                        TextAlign = ContentAlignment.MiddleCenter,
                        Text = hasFile ? "✓" : string.Empty,
                        Tag = posKey,
                        Enabled = hasFile,
                        Checked = hasFile,
                        AutoCheck = true,
                        Margin = new Padding(2),
                        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                        ForeColor = Color.White,
                        BackColor = hasFile ? Color.FromArgb(46, 184, 79) : Color.FromArgb(235, 235, 235),
                        UseVisualStyleBackColor = false,
                        Cursor = hasFile ? Cursors.Hand : Cursors.Default
                    };

                    chk.FlatAppearance.BorderSize = 1;
                    chk.FlatAppearance.BorderColor = hasFile ? Color.FromArgb(31, 137, 58) : Color.Silver;
                    chk.FlatAppearance.CheckedBackColor = Color.FromArgb(46, 184, 79);
                    chk.FlatAppearance.MouseOverBackColor = hasFile ? Color.FromArgb(77, 205, 104) : Color.FromArgb(235, 235, 235);
                    chk.FlatAppearance.MouseDownBackColor = hasFile ? Color.FromArgb(31, 137, 58) : Color.FromArgb(235, 235, 235);

                    if (hasFile)
                    {
                        string fileName = Path.GetFileName(_positionToFilePath[posKey]);
                        toolTip1.SetToolTip(chk, $"{posKey}\n{fileName}\nGreen/check = export this position\nClick = preview this position");
                    }
                    else
                    {
                        toolTip1.SetToolTip(chk, $"{posKey}\nNo ZGT file found for this tray position.");
                    }

                    chk.CheckedChanged += PositionCheckBox_CheckedChanged;
                    chk.Click += PositionCheckBox_Click;

                    _positionCheckBoxes[posKey] = chk;
                    _trayTable.Controls.Add(chk, x, y);
                }
            }
        }
        finally
        {
            _trayTable.ResumeLayout(true);
            _trayTable.PerformLayout();
        }
    }

    private void PositionCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (sender is CheckBox chk && chk.Tag is string posKey)
        {
            bool hasFile = _positionToFilePath.ContainsKey(posKey);

            if (!hasFile)
            {
                chk.Text = string.Empty;
                chk.ForeColor = Color.DimGray;
                chk.BackColor = Color.FromArgb(235, 235, 235);
                chk.FlatAppearance.BorderColor = Color.Silver;
            }
            else if (chk.Checked)
            {
                chk.Text = "✓";
                chk.ForeColor = Color.White;
                chk.BackColor = Color.FromArgb(46, 184, 79);
                chk.FlatAppearance.BorderColor = Color.FromArgb(31, 137, 58);
            }
            else
            {
                chk.Text = string.Empty;
                chk.ForeColor = Color.DimGray;
                chk.BackColor = Color.FromArgb(238, 248, 241);
                chk.FlatAppearance.BorderColor = Color.FromArgb(190, 210, 195);
            }
        }
        UpdateUiState();
    }

    private void PositionCheckBox_Click(object? sender, EventArgs e)
    {
        if (sender is CheckBox chk &&
            chk.Tag is string posKey &&
            _positionToFilePath.TryGetValue(posKey, out string? filePath) &&
            !string.IsNullOrEmpty(filePath))
        {
            LoadSelectedZgt(filePath);
        }
    }

    private void btnSelectAll_Click(object sender, EventArgs e)
    {
        foreach (var chk in _positionCheckBoxes.Values)
        {
            if (chk.Enabled)
                chk.Checked = true;
        }
        UpdateUiState();
    }

    private void btnSelectNone_Click(object sender, EventArgs e)
    {
        foreach (var chk in _positionCheckBoxes.Values)
        {
            chk.Checked = false;
        }
        UpdateUiState();
    }

    private void clbZgtFiles_SelectedIndexChanged(object sender, EventArgs e)
    {
        // OLD listbox logic - kept for safety but never used now (listbox is hidden)
        if (clbZgtFiles.SelectedItem is not string zgtPath)
            return;

        LoadSelectedZgt(zgtPath);
    }

    private void clbZgtFiles_ItemCheck(object sender, ItemCheckEventArgs e)
    {
        BeginInvoke(new Action(UpdateUiState));
    }

    private void LoadSelectedZgt(string zgtPath)
    {
        try
        {
            _selectedZgtPath = zgtPath;

            // Memory optimization: release the previous file preview buffers before loading a new ZGT.
            DisposePreviewImages();
            DisposeMaskBitmap();
            _currentTrace = null;
            _currentZgt = null;
            _selectedPreviewXGate = null;

            _currentZgt = ZgtParser.Parse(zgtPath);

            _maskBitmap = _currentZgt.BuildMaskBitmap();
            picMask.Image = _maskBitmap;

            _selectedPixelX = -1;
            _selectedPixelY = -1;

            _gateStart = Math.Clamp(_gateStart, 0, Math.Max(0, _currentZgt.TraceLength - 2));
            _gateLength = Math.Clamp(_gateLength, 1, Math.Max(1, _currentZgt.TraceLength - _gateStart));

            nudGateLength.Maximum = _currentZgt.TraceLength;
            UpdateGateUi();
            lblSelectedPixel.Text = "Selected pixel: none";

            lblFileInfo.Text =
                $"File: {Path.GetFileName(zgtPath)}{Environment.NewLine}" +
                $"Size: {_currentZgt.Width} x {_currentZgt.Height}{Environment.NewLine}" +
                $"Trace length: {_currentZgt.TraceLength}{Environment.NewLine}" +
                $"Header[2]: {_currentZgt.RawHeader[2]}";

            panelAscan.Invalidate();
            AppendLog($"Loaded {Path.GetFileName(zgtPath)}");
            ScheduleLiveCscanUpdate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Failed to open ZGT", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLog($"ERROR loading {zgtPath}: {ex.Message}");
        }

        UpdateUiState();
    }

    private void DisposePreviewImages()
    {
        if (_cscanBitmap != null)
        {
            picCscan.Image = null;
            _cscanBitmap.Dispose();
            _cscanBitmap = null;
        }
    }

    private void DisposeMaskBitmap()
    {
        if (_maskBitmap != null)
        {
            picMask.Image = null;
            _maskBitmap.Dispose();
            _maskBitmap = null;
        }
    }

    private void btnGeneratePreview_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Generate preview clicked. SelectedZgt={SelectedZgt}, Mode={Mode}, GateStart={GateStart}, GateLength={GateLength}",
            _selectedZgtPath ?? "(none)", cmbCscanMode.SelectedItem, trkGateStart.Value, nudGateLength.Value);
        // The button regenerates the normal/main XGate preview.
        // Clicking a colored XGate slice in the A-scan plot uses a temporary
        // preview override instead.
        ClearSelectedPreviewXGate(invalidate: false);
        GenerateCscanPreview(showErrors: true, appendLog: true);
    }

    private void cmbCscanMode_SelectedIndexChanged(object? sender, EventArgs e)
    {
        ScheduleLiveCscanUpdate();
    }

    private void chkLiveCscanUpdate_CheckedChanged(object sender, EventArgs e)
    {
        if (chkLiveCscanUpdate.Checked)
            ScheduleLiveCscanUpdate(immediate: true);
    }

    private void ScheduleLiveCscanUpdate(bool immediate = false)
    {
        if (_currentZgt == null || !chkLiveCscanUpdate.Checked || _syncingGateUi)
            return;

        if (immediate)
        {
            _liveCscanTimer.Stop();
            GenerateCscanPreview(showErrors: false, appendLog: false);
            return;
        }

        // Restart the timer every time the user moves the gate.
        // This debounces expensive C-scan rebuilds while still feeling live.
        _liveCscanTimer.Stop();
        _liveCscanTimer.Start();
    }

    private void LiveCscanTimer_Tick(object? sender, EventArgs e)
    {
        _liveCscanTimer.Stop();
        GenerateCscanPreview(showErrors: false, appendLog: false);
    }

    private void GenerateCscanPreview(bool showErrors, bool appendLog)
    {
        if (_currentZgt == null)
            return;

        // Avoid re-entering preview generation if events fire while a preview is being built.
        if (_liveCscanPreviewRunning)
        {
            _liveCscanPreviewPending = true;
            return;
        }

        _liveCscanPreviewRunning = true;
        btnGeneratePreview.Enabled = false;

        try
        {
            _gateStart = trkGateStart.Value;
            _gateLength = (int)nudGateLength.Value;

            ClampGateToTrace();
            UpdateGateUi();

            var mode = (ZgtCscanMode)cmbCscanMode.SelectedItem!;
            var (mainG0, mainG1) = _currentZgt.ResolveGateSamples(_gateStart, _gateLength);
            GateWindow? selectedPreviewGate = GetSelectedPreviewXGateIfValid(_currentZgt, mainG0, mainG1);

            int previewG0 = selectedPreviewGate?.Start ?? mainG0;
            int previewG1 = selectedPreviewGate?.End ?? mainG1;

            float[,] cscan = mode == ZgtCscanMode.RuntimeMap
                ? _currentZgt.BuildCscan(mode)
                : _currentZgt.BuildCscan(mode, previewG0, previewG1);

            DisposePreviewImages();
            _cscanBitmap = ZgtImageExporter.CreateBitmapFromFloatImage(cscan);
            picCscan.Image = _cscanBitmap;

            if (appendLog)
            {
                string gateLabel = selectedPreviewGate == null
                    ? $"main XGate [{previewG0}, {previewG1})"
                    : $"{selectedPreviewGate.Name} [{previewG0}, {previewG1})";

                AppendLog($"Generated preview: {mode} {gateLabel}");
            }

            UpdateSubGatePreviewSummary();
            panelAscan.Invalidate();
        }
        catch (Exception ex)
        {
            if (showErrors)
                MessageBox.Show(this, ex.Message, "Preview failed", MessageBoxButtons.OK, MessageBoxIcon.Error);

            AppendLog($"ERROR preview: {ex.Message}");
        }
        finally
        {
            _liveCscanPreviewRunning = false;
            UpdateUiState();

            if (_liveCscanPreviewPending)
            {
                _liveCscanPreviewPending = false;
                ScheduleLiveCscanUpdate();
            }
        }
    }

    private void trkGateStart_Scroll(object sender, EventArgs e)
    {
        if (_syncingGateUi)
            return;

        ClearSelectedPreviewXGate(invalidate: false);
        _gateStart = trkGateStart.Value;
        ClampGateToTrace();
        UpdateGateUi();
        panelAscan.Invalidate();
        ScheduleLiveCscanUpdate();
    }

    private void nudGateLength_ValueChanged(object sender, EventArgs e)
    {
        if (_syncingGateUi)
            return;

        ClearSelectedPreviewXGate(invalidate: false);
        _gateLength = (int)nudGateLength.Value;
        ClampGateToTrace();
        UpdateGateUi();
        panelAscan.Invalidate();
        ScheduleLiveCscanUpdate();
    }

    private void ClampGateToTrace()
    {
        if (_currentZgt == null)
            return;

        _gateStart = Math.Clamp(_gateStart, 0, Math.Max(0, _currentZgt.TraceLength - 2));
        _gateLength = Math.Clamp(_gateLength, 1, Math.Max(1, _currentZgt.TraceLength - _gateStart));
    }

    private void picMask_MouseClick(object sender, MouseEventArgs e)
    {
        if (_currentZgt == null || _maskBitmap == null)
            return;

        if (!TryMapPictureBoxPointToImage(picMask, e.Location, _maskBitmap.Size, out int x, out int y))
            return;

        x = Math.Clamp(x, 0, _currentZgt.Width - 1);
        y = Math.Clamp(y, 0, _currentZgt.Height - 1);

        if (!_currentZgt.IsValid(x, y))
        {
            lblSelectedPixel.Text = $"Selected pixel: ({x}, {y}) invalid";
            AppendLog($"Pixel ({x},{y}) invalid.");
            return;
        }

        _selectedPixelX = x;
        _selectedPixelY = y;
        _currentTrace = _currentZgt.GetTrace(x, y);
        lblSelectedPixel.Text = $"Selected pixel: ({x}, {y})";

        panelAscan.Invalidate();
        picMask.Invalidate();
        AppendLog($"Selected pixel ({x},{y}), runtime={_currentZgt.GetRuntimeValue(x, y)}");
    }

    private static bool TryMapPictureBoxPointToImage(PictureBox pb, Point location, Size imageSize, out int imgX, out int imgY)
    {
        imgX = 0;
        imgY = 0;

        if (pb.Image == null)
            return false;

        Rectangle rect = GetImageDisplayRectangle(pb, imageSize);
        if (!rect.Contains(location))
            return false;

        float scaleX = (float)imageSize.Width / rect.Width;
        float scaleY = (float)imageSize.Height / rect.Height;

        imgX = (int)((location.X - rect.X) * scaleX);
        imgY = (int)((location.Y - rect.Y) * scaleY);
        return true;
    }

    private static Rectangle GetImageDisplayRectangle(PictureBox pb, Size imageSize)
    {
        if (pb.SizeMode != PictureBoxSizeMode.Zoom)
            return new Rectangle(0, 0, pb.Width, pb.Height);

        float imageRatio = (float)imageSize.Width / imageSize.Height;
        float boxRatio = (float)pb.Width / pb.Height;

        if (imageRatio > boxRatio)
        {
            int drawWidth = pb.Width;
            int drawHeight = (int)(pb.Width / imageRatio);
            int top = (pb.Height - drawHeight) / 2;
            return new Rectangle(0, top, drawWidth, drawHeight);
        }
        else
        {
            int drawHeight = pb.Height;
            int drawWidth = (int)(pb.Height * imageRatio);
            int left = (pb.Width - drawWidth) / 2;
            return new Rectangle(left, 0, drawWidth, drawHeight);
        }
    }

    private void picMask_Paint(object sender, PaintEventArgs e)
    {
        if (_currentZgt == null || _maskBitmap == null || _selectedPixelX < 0 || _selectedPixelY < 0)
            return;

        Rectangle rect = GetImageDisplayRectangle(picMask, _maskBitmap.Size);

        float px = rect.X + (_selectedPixelX + 0.5f) * rect.Width / _currentZgt.Width;
        float py = rect.Y + (_selectedPixelY + 0.5f) * rect.Height / _currentZgt.Height;

        using Pen pen = new Pen(Color.Red, 2f);
        e.Graphics.DrawEllipse(pen, px - 4, py - 4, 8, 8);
    }

    private void panelAscan_Paint(object sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Color.White);

        Rectangle plotRect = GetAscanPlotRect();

        using Pen axisPen = new Pen(Color.FromArgb(70, 70, 70), 1f);
        e.Graphics.DrawRectangle(axisPen, plotRect);

        DrawAscanGrid(e.Graphics, plotRect, _currentTrace?.Length ?? _currentZgt?.TraceLength ?? 0);

        if (_currentTrace == null || _currentTrace.Length < 2)
        {
            using var infoBrush = new SolidBrush(Color.DimGray);
            e.Graphics.DrawString("Click a valid pixel in the silhouette map to inspect its A-scan.", Font, infoBrush, 50, 25);
            DrawAscanGatePreviewWithoutTrace(e.Graphics, plotRect);
            return;
        }

        int totalSamples = _currentTrace.Length;
        int g0 = Math.Clamp(_gateStart, 0, totalSamples - 1);
        int g1 = Math.Clamp(_gateStart + _gateLength, g0 + 1, totalSamples);

        DrawMainGateAndSubGateBands(e.Graphics, plotRect, totalSamples, g0, g1);

        short min = _currentTrace.Min();
        short max = _currentTrace.Max();
        if (min == max) max = (short)(min + 1);

        PointF[] pts = new PointF[totalSamples];
        for (int i = 0; i < totalSamples; i++)
        {
            float x = SampleToScreenX(i, totalSamples, plotRect);
            float norm = (_currentTrace[i] - min) / (float)(max - min);
            float y = plotRect.Bottom - norm * plotRect.Height;
            pts[i] = new PointF(x, y);
        }

        using Pen tracePen = new Pen(Color.Black, 1.2f);
        e.Graphics.DrawLines(tracePen, pts);

        DrawMainGateBoundaryLines(e.Graphics, plotRect, totalSamples, g0, g1);
        DrawSubGateTags(e.Graphics, plotRect, totalSamples);

        using var txtBrush = new SolidBrush(Color.FromArgb(25, 70, 130));
        e.Graphics.DrawString(
            $"Pixel: ({_selectedPixelX},{_selectedPixelY})   Main XGate: [{g0}, {g1}) = {FormatWindowNs(_currentZgt, g0, g1)}   Samples: {totalSamples}",
            Font, txtBrush, plotRect.Left + 5, plotRect.Top + 4);
    }

    private void DrawAscanGrid(Graphics g, Rectangle plotRect, int totalSamples)
    {
        using Pen gridPen = new Pen(Color.FromArgb(230, 230, 230), 1f);
        using Pen tickPen = new Pen(Color.FromArgb(90, 90, 90), 1f);
        using Font axisFont = new Font("Segoe UI", 7.2f, FontStyle.Regular);
        using Font axisTitleFont = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        using Brush axisBrush = new SolidBrush(Color.FromArgb(70, 70, 70));
        using StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };

        totalSamples = Math.Max(1, totalSamples);

        for (int i = 0; i <= 5; i++)
        {
            float x = plotRect.Left + i * plotRect.Width / 5f;
            if (i > 0 && i < 5)
                g.DrawLine(gridPen, x, plotRect.Top, x, plotRect.Bottom);

            g.DrawLine(tickPen, x, plotRect.Bottom, x, plotRect.Bottom + 4);

            int sample = totalSamples <= 1
                ? 0
                : (int)Math.Round(i * (totalSamples - 1) / 5.0);

            string tick = GetSampleIntervalNs(_currentZgt).HasValue
                ? FormatNs(SampleToNs(_currentZgt, sample))
                : sample.ToString();

            g.DrawString(tick, axisFont, axisBrush, new RectangleF(x - 32, plotRect.Bottom + 5, 64, 15), center);
        }

        for (int i = 1; i < 4; i++)
        {
            float y = plotRect.Top + i * plotRect.Height / 4f;
            g.DrawLine(gridPen, plotRect.Left, y, plotRect.Right, y);
        }

        string xAxisTitle = GetSampleIntervalNs(_currentZgt).HasValue
            ? "Time (ns)"
            : "Sample index";

        g.DrawString(xAxisTitle, axisTitleFont, axisBrush,
            new RectangleF(plotRect.Left, plotRect.Bottom + 22, plotRect.Width, 16), center);

        g.DrawString("Amplitude (a.u.)", axisFont, axisBrush, plotRect.Left - 51, plotRect.Top + 2);
    }

    private void DrawAscanGatePreviewWithoutTrace(Graphics g, Rectangle plotRect)
    {
        if (_currentZgt == null)
            return;

        int totalSamples = Math.Max(1, _currentZgt.TraceLength);
        var (g0, g1) = _currentZgt.ResolveGateSamples(_gateStart, _gateLength);
        DrawMainGateAndSubGateBands(g, plotRect, totalSamples, g0, g1);
        DrawMainGateBoundaryLines(g, plotRect, totalSamples, g0, g1);
        DrawSubGateTags(g, plotRect, totalSamples);
    }

    private void DrawMainGateAndSubGateBands(Graphics g, Rectangle plotRect, int totalSamples, int g0, int g1)
    {
        float gx0 = SampleBoundaryToScreenX(g0, totalSamples, plotRect);
        float gx1 = SampleBoundaryToScreenX(g1, totalSamples, plotRect);

        using Brush mainBrush = new SolidBrush(Color.FromArgb(chkEnableSubGates.Checked ? 22 : 45, Color.SeaGreen));
        g.FillRectangle(mainBrush, gx0, plotRect.Top, Math.Max(1, gx1 - gx0), plotRect.Height);

        if (!chkEnableSubGates.Checked || _currentZgt == null)
            return;

        List<GateWindow> windows;
        try
        {
            windows = BuildSubGateWindows(_currentZgt, g0, g1);
        }
        catch
        {
            return;
        }

        for (int i = 0; i < windows.Count; i++)
        {
            GateWindow window = windows[i];
            Color color = GetSubGateColor(i);
            float sx0 = SampleBoundaryToScreenX(window.Start, totalSamples, plotRect);
            float sx1 = SampleBoundaryToScreenX(window.End, totalSamples, plotRect);

            using Brush brush = new SolidBrush(Color.FromArgb(42, color));
            using Pen pen = new Pen(Color.FromArgb(190, color), 1f);
            g.FillRectangle(brush, sx0, plotRect.Top, Math.Max(1, sx1 - sx0), plotRect.Height);
            g.DrawLine(pen, sx0, plotRect.Top, sx0, plotRect.Bottom);
            g.DrawLine(pen, sx1, plotRect.Top, sx1, plotRect.Bottom);
        }

        GateWindow? selectedPreviewGate = GetSelectedPreviewXGateIfValid(_currentZgt, g0, g1);
        if (selectedPreviewGate != null)
        {
            float sx0 = SampleBoundaryToScreenX(selectedPreviewGate.Start, totalSamples, plotRect);
            float sx1 = SampleBoundaryToScreenX(selectedPreviewGate.End, totalSamples, plotRect);
            RectangleF selectedRect = new RectangleF(sx0, plotRect.Top + 1, Math.Max(2, sx1 - sx0), plotRect.Height - 2);

            using Pen selectedPen = new Pen(Color.FromArgb(255, 128, 0), 2.4f);
            g.DrawRectangle(selectedPen, selectedRect.X, selectedRect.Y, selectedRect.Width, selectedRect.Height);
        }
    }

    private void DrawMainGateBoundaryLines(Graphics g, Rectangle plotRect, int totalSamples, int g0, int g1)
    {
        float gx0 = SampleBoundaryToScreenX(g0, totalSamples, plotRect);
        float gx1 = SampleBoundaryToScreenX(g1, totalSamples, plotRect);

        using Pen startPen = new Pen(Color.FromArgb(0, 130, 70), 2.2f);
        using Pen endPen = new Pen(Color.FromArgb(0, 90, 55), 2.2f);
        g.DrawLine(startPen, gx0, plotRect.Top, gx0, plotRect.Bottom);
        g.DrawLine(endPen, gx1, plotRect.Top, gx1, plotRect.Bottom);
    }

    private void DrawSubGateTags(Graphics g, Rectangle plotRect, int totalSamples)
    {
        if (!chkEnableSubGates.Checked || _currentZgt == null)
            return;

        List<GateWindow> windows;
        try
        {
            var (g0, g1) = _currentZgt.ResolveGateSamples(_gateStart, _gateLength);
            windows = BuildSubGateWindows(_currentZgt, g0, g1);
        }
        catch
        {
            return;
        }

        if (windows.Count == 0)
            return;

        using Font tagFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using Font smallFont = new Font("Segoe UI", 7f, FontStyle.Regular);
        using StringFormat centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        int labelEvery = windows.Count <= MaxAscanSliceLabels
            ? 1
            : Math.Max(1, (int)Math.Ceiling(windows.Count / (double)MaxAscanSliceLabels));

        for (int i = 0; i < windows.Count; i++)
        {
            bool drawLabel = i == 0 || i == windows.Count - 1 || i % labelEvery == 0;
            if (!drawLabel)
                continue;

            GateWindow window = windows[i];
            Color color = GetSubGateColor(i);
            float sx0 = SampleBoundaryToScreenX(window.Start, totalSamples, plotRect);
            float sx1 = SampleBoundaryToScreenX(window.End, totalSamples, plotRect);
            float centerX = (sx0 + sx1) / 2f;

            string tag = windows.Count <= 10
                ? $"{window.Name} [{window.Start},{window.End})"
                : window.Name;

            SizeF size = g.MeasureString(tag, tagFont);
            float tagWidth = Math.Min(Math.Max(34, size.Width + 8), 90);
            tagWidth = Math.Min(tagWidth, Math.Max(20, plotRect.Width - 6));

            float minTagX = plotRect.Left + 2;
            float maxTagX = Math.Max(minTagX, plotRect.Right - tagWidth - 2);
            float tagX = Math.Clamp(centerX - tagWidth / 2f, minTagX, maxTagX);
            RectangleF tagRect = new RectangleF(tagX, plotRect.Bottom - 21, tagWidth, 17);

            using Brush backBrush = new SolidBrush(Color.FromArgb(230, color));
            using Pen borderPen = new Pen(Color.FromArgb(255, color), 1f);
            using Brush textBrush = new SolidBrush(GetReadableTextColor(color));
            g.FillRectangle(backBrush, tagRect);
            g.DrawRectangle(borderPen, tagRect.X, tagRect.Y, tagRect.Width, tagRect.Height);
            g.DrawString(tag, tagFont, textBrush, tagRect, centerFormat);
        }

        if (windows.Count > MaxAscanSliceLabels)
        {
            using Brush brush = new SolidBrush(Color.DimGray);
            g.DrawString($"Showing representative XGate tags only ({windows.Count} total)", smallFont, brush, plotRect.Left + 6, plotRect.Bottom - 39);
        }
    }

    private static Color GetSubGateColor(int index)
    {
        if (SubGatePalette.Length == 0)
            return Color.DeepSkyBlue;

        return SubGatePalette[Math.Abs(index) % SubGatePalette.Length];
    }

    private static Color GetReadableTextColor(Color background)
    {
        double luminance = (0.299 * background.R + 0.587 * background.G + 0.114 * background.B) / 255.0;
        return luminance > 0.58 ? Color.Black : Color.White;
    }

    private GateWindow? GetSelectedPreviewXGateIfValid(ZgtIndex zgt, int mainStart, int mainEnd)
    {
        if (_selectedPreviewXGate == null)
            return null;

        if (_selectedPreviewXGate.Start < mainStart ||
            _selectedPreviewXGate.End > mainEnd ||
            _selectedPreviewXGate.End <= _selectedPreviewXGate.Start ||
            _selectedPreviewXGate.End > zgt.TraceLength)
        {
            _selectedPreviewXGate = null;
            return null;
        }

        return _selectedPreviewXGate;
    }

    private void ClearSelectedPreviewXGate(bool invalidate = true)
    {
        if (_selectedPreviewXGate == null)
            return;

        _selectedPreviewXGate = null;

        if (invalidate)
        {
            UpdateSubGatePreviewSummary();
            panelAscan.Invalidate();
        }
    }

    private int GetAscanInteractiveSampleCount()
    {
        if (_currentTrace != null && _currentTrace.Length > 1)
            return _currentTrace.Length;

        return Math.Max(0, _currentZgt?.TraceLength ?? 0);
    }

    private bool TryGetSubGateWindowAtPoint(Point point, int totalSamples, Rectangle plotRect, out GateWindow window)
    {
        window = null!;

        if (_currentZgt == null || !chkEnableSubGates.Checked || totalSamples <= 1)
            return false;

        // Accept clicks inside the plot and also on the small label strip near the bottom.
        Rectangle clickRect = Rectangle.FromLTRB(plotRect.Left, plotRect.Top, plotRect.Right, plotRect.Bottom + 4);
        if (!clickRect.Contains(point))
            return false;

        List<GateWindow> windows;
        try
        {
            var (g0, g1) = _currentZgt.ResolveGateSamples(_gateStart, _gateLength);
            windows = BuildSubGateWindows(_currentZgt, g0, g1);
        }
        catch
        {
            return false;
        }

        foreach (GateWindow candidate in windows)
        {
            float sx0 = SampleBoundaryToScreenX(candidate.Start, totalSamples, plotRect);
            float sx1 = SampleBoundaryToScreenX(candidate.End, totalSamples, plotRect);

            if (point.X >= sx0 && point.X <= sx1)
            {
                window = candidate;
                return true;
            }
        }

        return false;
    }

    private void SelectPreviewXGate(GateWindow window)
    {
        if (_currentZgt == null)
            return;

        _selectedPreviewXGate = new GateWindow
        {
            Index = window.Index,
            Start = window.Start,
            End = window.End
        };

        UpdateSubGatePreviewSummary();
        panelAscan.Invalidate();
        GenerateCscanPreview(showErrors: true, appendLog: true);
    }

    private static float SampleToScreenX(int sampleIndex, int totalSamples, Rectangle plotRect)
    {
        if (totalSamples <= 1)
            return plotRect.Left;

        int safeIndex = Math.Clamp(sampleIndex, 0, totalSamples - 1);
        return plotRect.Left + safeIndex / (float)(totalSamples - 1) * plotRect.Width;
    }

    private static float SampleBoundaryToScreenX(int sampleIndex, int totalSamples, Rectangle plotRect)
    {
        if (totalSamples <= 0)
            return plotRect.Left;

        int safeIndex = Math.Clamp(sampleIndex, 0, totalSamples);
        return plotRect.Left + safeIndex / (float)totalSamples * plotRect.Width;
    }

    private int ScreenXToBoundarySample(int screenX, int totalSamples, Rectangle plotRect)
    {
        float t = (screenX - plotRect.Left) / (float)Math.Max(1, plotRect.Width);
        t = Math.Clamp(t, 0f, 1f);
        return (int)Math.Round(t * totalSamples);
    }

    private void panelAscan_MouseDown(object sender, MouseEventArgs e)
    {
        if (_currentZgt == null || e.Button != MouseButtons.Left)
            return;

        Rectangle plotRect = GetAscanPlotRect();
        int totalSamples = GetAscanInteractiveSampleCount();
        if (totalSamples <= 1)
            return;

        int g0 = Math.Clamp(_gateStart, 0, totalSamples - 1);
        int g1 = Math.Clamp(_gateStart + _gateLength, g0 + 1, totalSamples);

        float gx0 = SampleBoundaryToScreenX(g0, totalSamples, plotRect);
        float gx1 = SampleBoundaryToScreenX(g1, totalSamples, plotRect);

        // Keep boundary dragging highest priority. This avoids accidentally jumping
        // the C-scan when the user intended to drag the main XGate limit.
        if (Math.Abs(e.X - gx0) <= 8f)
        {
            ClearSelectedPreviewXGate(invalidate: false);
            _dragGateStart = true;
            return;
        }

        if (Math.Abs(e.X - gx1) <= 8f)
        {
            ClearSelectedPreviewXGate(invalidate: false);
            _dragGateEnd = true;
            return;
        }

        if (TryGetSubGateWindowAtPoint(e.Location, totalSamples, plotRect, out GateWindow clickedWindow))
        {
            SelectPreviewXGate(clickedWindow);
        }
    }

    private void panelAscan_MouseMove(object sender, MouseEventArgs e)
    {
        if (_currentZgt == null)
            return;

        Rectangle plotRect = GetAscanPlotRect();
        int totalSamples = GetAscanInteractiveSampleCount();
        if (totalSamples <= 1)
            return;

        int g0 = Math.Clamp(_gateStart, 0, totalSamples - 1);
        int g1 = Math.Clamp(_gateStart + _gateLength, g0 + 1, totalSamples);

        float gx0 = SampleBoundaryToScreenX(g0, totalSamples, plotRect);
        float gx1 = SampleBoundaryToScreenX(g1, totalSamples, plotRect);

        bool nearStart = Math.Abs(e.X - gx0) <= 8f;
        bool nearEnd = Math.Abs(e.X - gx1) <= 8f;
        bool overSubGate = TryGetSubGateWindowAtPoint(e.Location, totalSamples, plotRect, out _);

        if (nearStart || nearEnd || _dragGateStart || _dragGateEnd)
            panelAscan.Cursor = Cursors.SizeWE;
        else if (overSubGate)
            panelAscan.Cursor = Cursors.Hand;
        else
            panelAscan.Cursor = Cursors.Default;

        if (!_dragGateStart && !_dragGateEnd)
            return;

        int sample = ScreenXToBoundarySample(e.X, totalSamples, plotRect);

        if (_dragGateStart)
        {
            sample = Math.Clamp(sample, 0, Math.Max(0, g1 - 1));
            _gateStart = sample;
            _gateLength = Math.Max(1, g1 - _gateStart);
        }
        else if (_dragGateEnd)
        {
            sample = Math.Clamp(sample, _gateStart + 1, totalSamples);
            _gateLength = sample - _gateStart;
        }

        ClearSelectedPreviewXGate(invalidate: false);
        ClampGateToTrace();
        UpdateGateUi();
        panelAscan.Invalidate();
        ScheduleLiveCscanUpdate();
    }

    private void panelAscan_MouseUp(object sender, MouseEventArgs e)
    {
        _dragGateStart = false;
        _dragGateEnd = false;
        panelAscan.Invalidate();
    }

    private static string BuildAnalysisFilePrefix(string zgtPath)
    {
        string pos = ExtractPositionKeyFromFileName(zgtPath).Replace(" ", "_");
        string zgate = ExtractZGateToken(zgtPath);

        if (!string.IsNullOrWhiteSpace(pos))
            return $"{pos}_{zgate}";

        return Path.GetFileNameWithoutExtension(zgtPath);
    }

    private List<GateWindow> BuildSubGateWindows(ZgtIndex zgt, int mainStart, int mainEnd)
    {
        int gateStart = Math.Clamp(mainStart, 0, Math.Max(0, zgt.TraceLength - 1));
        int gateEnd = Math.Clamp(mainEnd, gateStart + 1, zgt.TraceLength);
        int totalLength = gateEnd - gateStart;

        var windows = new List<GateWindow>();

        if (rbEqualSlices.Checked)
        {
            int count = Math.Clamp((int)nudEqualSlices.Value, 1, Math.Max(1, totalLength));

            for (int i = 0; i < count; i++)
            {
                int start = gateStart + (int)Math.Floor(i * totalLength / (double)count);
                int end = gateStart + (int)Math.Floor((i + 1) * totalLength / (double)count);

                if (end <= start)
                    end = Math.Min(gateEnd, start + 1);

                windows.Add(new GateWindow
                {
                    Index = i + 1,
                    Start = start,
                    End = end
                });
            }

            return windows;
        }

        int width = Math.Clamp((int)nudSliceWidth.Value, 1, totalLength);
        int step = Math.Clamp((int)nudSliceStep.Value, 1, totalLength);
        int index = 1;

        for (int start = gateStart; start + width <= gateEnd; start += step)
        {
            windows.Add(new GateWindow
            {
                Index = index++,
                Start = start,
                End = start + width
            });

            if (windows.Count > 10_000)
                throw new InvalidOperationException("Too many sliding XGates were requested. Increase the step size.");
        }

        if (windows.Count == 0)
        {
            windows.Add(new GateWindow { Index = 1, Start = gateStart, End = gateEnd });
            return windows;
        }

        GateWindow last = windows[^1];
        if (last.End < gateEnd)
        {
            int start = Math.Max(gateStart, gateEnd - width);

            if (start > last.Start)
            {
                windows.Add(new GateWindow
                {
                    Index = index,
                    Start = start,
                    End = gateEnd
                });
            }
        }

        return windows;
    }

    private List<GateWindow> BuildGifWindows(ZgtIndex zgt, out int actualStep)
    {
        int width = Math.Clamp((int)nudGifGateWidth.Value, 1, zgt.TraceLength);
        int requestedStep = Math.Clamp((int)nudGifStep.Value, 1, zgt.TraceLength);
        actualStep = requestedStep;

        List<GateWindow> BuildWithStep(int step)
        {
            var windows = new List<GateWindow>();
            int index = 1;

            for (int start = 0; start + width <= zgt.TraceLength; start += step)
            {
                windows.Add(new GateWindow
                {
                    Index = index++,
                    Start = start,
                    End = start + width
                });

                if (windows.Count > MaxGifFrames + 5)
                    break;
            }

            if (windows.Count == 0)
                windows.Add(new GateWindow { Index = 1, Start = 0, End = zgt.TraceLength });

            GateWindow last = windows[^1];
            if (last.End < zgt.TraceLength)
            {
                int start = Math.Max(0, zgt.TraceLength - width);
                if (start > last.Start)
                {
                    windows.Add(new GateWindow
                    {
                        Index = windows.Count + 1,
                        Start = start,
                        End = zgt.TraceLength
                    });
                }
            }

            return windows;
        }

        var result = BuildWithStep(actualStep);

        if (result.Count <= MaxGifFrames)
            return result;

        int adjustedStep = Math.Max(
            requestedStep,
            (int)Math.Ceiling((zgt.TraceLength - width) / (double)Math.Max(1, MaxGifFrames - 1)));

        actualStep = Math.Max(1, adjustedStep);
        result = BuildWithStep(actualStep);

        if (result.Count > MaxGifFrames)
            result = result.Take(MaxGifFrames).ToList();

        return result;
    }

    private static Bitmap CreateContactSheet(IReadOnlyList<(Bitmap Bitmap, string Label)> frames)
    {
        if (frames.Count == 0)
            throw new InvalidOperationException("No frames were provided for the contact sheet.");

        const int thumbMax = 180;
        const int labelHeight = 24;
        const int padding = 8;

        int columns = Math.Min(5, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(frames.Count))));
        int rows = (int)Math.Ceiling(frames.Count / (double)columns);

        int cellWidth = thumbMax + padding * 2;
        int cellHeight = thumbMax + labelHeight + padding * 2;

        Bitmap sheet = new Bitmap(columns * cellWidth, rows * cellHeight, PixelFormat.Format24bppRgb);

        using Graphics g = Graphics.FromImage(sheet);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.SmoothingMode = SmoothingMode.None;

        using Font labelFont = new Font("Segoe UI", 8f, FontStyle.Regular);
        using Brush labelBrush = new SolidBrush(Color.Black);
        using Pen borderPen = new Pen(Color.LightGray, 1f);

        for (int i = 0; i < frames.Count; i++)
        {
            int col = i % columns;
            int row = i / columns;

            Rectangle cell = new Rectangle(col * cellWidth, row * cellHeight, cellWidth, cellHeight);
            g.DrawRectangle(borderPen, cell);

            Bitmap bmp = frames[i].Bitmap;
            float scale = Math.Min(thumbMax / (float)bmp.Width, thumbMax / (float)bmp.Height);
            int drawW = Math.Max(1, (int)Math.Round(bmp.Width * scale));
            int drawH = Math.Max(1, (int)Math.Round(bmp.Height * scale));
            int x = cell.Left + padding + (thumbMax - drawW) / 2;
            int y = cell.Top + padding;

            g.DrawImage(bmp, new Rectangle(x, y, drawW, drawH));
            g.DrawString(frames[i].Label, labelFont, labelBrush, cell.Left + padding, cell.Bottom - labelHeight);
        }

        return sheet;
    }

    private AscanPreviewTrace? BuildGifAscanPreviewForExport(ZgtIndex zgt, string zgtPath)
    {
        if (_currentTrace != null &&
            _selectedPixelX >= 0 &&
            _selectedPixelY >= 0 &&
            !string.IsNullOrWhiteSpace(_selectedZgtPath) &&
            string.Equals(Path.GetFullPath(_selectedZgtPath), Path.GetFullPath(zgtPath), StringComparison.OrdinalIgnoreCase))
        {
            return new AscanPreviewTrace
            {
                Trace = (short[])_currentTrace.Clone(),
                X = _selectedPixelX,
                Y = _selectedPixelY
            };
        }

        return TryBuildRepresentativeAscanPreview(zgt);
    }

    private static AscanPreviewTrace? TryBuildRepresentativeAscanPreview(ZgtIndex zgt)
    {
        int centerX = zgt.Width / 2;
        int centerY = zgt.Height / 2;

        int bestX = -1;
        int bestY = -1;
        long bestDistance = long.MaxValue;

        for (int y = 0; y < zgt.Height; y++)
        {
            for (int x = 0; x < zgt.Width; x++)
            {
                if (!zgt.IsValid(x, y))
                    continue;

                long dx = x - centerX;
                long dy = y - centerY;
                long distance = dx * dx + dy * dy;

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestX = x;
                    bestY = y;
                }
            }
        }

        if (bestX < 0 || bestY < 0)
            return null;

        try
        {
            return new AscanPreviewTrace
            {
                Trace = zgt.GetTrace(bestX, bestY),
                X = bestX,
                Y = bestY
            };
        }
        catch
        {
            return null;
        }
    }

    private static Bitmap CreateGifFrame(
        Bitmap source,
        string label,
        ZgtIndex? zgt = null,
        GateWindow? window = null,
        AscanPreviewTrace? ascanPreview = null)
    {
        bool includeAscan = zgt != null && window != null && ascanPreview != null && ascanPreview.Trace.Length > 1;
        int footerHeight = includeAscan ? 142 : 32;
        int frameWidth = includeAscan ? Math.Max(source.Width, 440) : source.Width;
        int cscanX = (frameWidth - source.Width) / 2;

        Bitmap frame = new Bitmap(frameWidth, source.Height + footerHeight, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(frame);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawImage(source, new Rectangle(cscanX, 0, source.Width, source.Height));

        using Font font = new Font("Segoe UI", 9f, FontStyle.Bold);
        using Brush brush = new SolidBrush(Color.Black);
        g.DrawString(label, font, brush, 6, source.Height + 5);

        if (includeAscan)
        {
            Rectangle plotRect = new Rectangle(54, source.Height + 42, frameWidth - 78, 70);
            DrawGifAscanPreview(g, plotRect, zgt!, ascanPreview!, window!);
        }

        return frame;
    }

    private static void DrawGifAscanPreview(Graphics g, Rectangle plotRect, ZgtIndex zgt, AscanPreviewTrace preview, GateWindow window)
    {
        short[] trace = preview.Trace;
        int totalSamples = trace.Length;

        using Pen axisPen = new Pen(Color.FromArgb(70, 70, 70), 1f);
        using Pen gridPen = new Pen(Color.FromArgb(226, 226, 226), 1f);
        using Pen tracePen = new Pen(Color.Black, 1.1f);
        using Pen gatePen = new Pen(Color.FromArgb(0, 120, 70), 1.8f);
        using Brush gateBrush = new SolidBrush(Color.FromArgb(38, Color.SeaGreen));
        using Font axisFont = new Font("Segoe UI", 7f, FontStyle.Regular);
        using Font titleFont = new Font("Segoe UI", 8f, FontStyle.Bold);
        using Brush textBrush = new SolidBrush(Color.FromArgb(45, 45, 45));
        using StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };

        g.DrawRectangle(axisPen, plotRect);

        for (int i = 1; i < 5; i++)
        {
            float x = plotRect.Left + i * plotRect.Width / 5f;
            g.DrawLine(gridPen, x, plotRect.Top, x, plotRect.Bottom);
        }

        for (int i = 1; i < 3; i++)
        {
            float y = plotRect.Top + i * plotRect.Height / 3f;
            g.DrawLine(gridPen, plotRect.Left, y, plotRect.Right, y);
        }

        int g0 = Math.Clamp(window.Start, 0, Math.Max(0, totalSamples - 1));
        int g1 = Math.Clamp(window.End, g0 + 1, totalSamples);
        float gx0 = SampleBoundaryToScreenX(g0, totalSamples, plotRect);
        float gx1 = SampleBoundaryToScreenX(g1, totalSamples, plotRect);
        g.FillRectangle(gateBrush, gx0, plotRect.Top, Math.Max(1, gx1 - gx0), plotRect.Height);
        g.DrawLine(gatePen, gx0, plotRect.Top, gx0, plotRect.Bottom);
        g.DrawLine(gatePen, gx1, plotRect.Top, gx1, plotRect.Bottom);

        short min = trace.Min();
        short max = trace.Max();
        if (min == max) max = (short)(min + 1);

        PointF[] pts = new PointF[totalSamples];
        for (int i = 0; i < totalSamples; i++)
        {
            float x = SampleToScreenX(i, totalSamples, plotRect);
            float norm = (trace[i] - min) / (float)(max - min);
            float y = plotRect.Bottom - norm * plotRect.Height;
            pts[i] = new PointF(x, y);
        }

        g.DrawLines(tracePen, pts);
        g.DrawRectangle(axisPen, plotRect);

        for (int i = 0; i <= 5; i++)
        {
            float x = plotRect.Left + i * plotRect.Width / 5f;
            int sample = totalSamples <= 1 ? 0 : (int)Math.Round(i * (totalSamples - 1) / 5.0);
            string tick = GetSampleIntervalNs(zgt).HasValue
                ? FormatNs(SampleToNs(zgt, sample))
                : sample.ToString();
            g.DrawString(tick, axisFont, textBrush, new RectangleF(x - 30, plotRect.Bottom + 3, 60, 14), center);
        }

        string title = $"A-scan preview at pixel ({preview.X},{preview.Y}) — {window.Name}: {FormatWindowNs(zgt, g0, g1)}";
        g.DrawString(title, titleFont, textBrush, plotRect.Left, plotRect.Top - 20);
        g.DrawString(GetSampleIntervalNs(zgt).HasValue ? "Time (ns)" : "Sample index", axisFont, textBrush,
            new RectangleF(plotRect.Left, plotRect.Bottom + 17, plotRect.Width, 16), center);
    }

    private static ImageCodecInfo GetGifEncoder()
    {
        return ImageCodecInfo.GetImageEncoders()
            .First(codec => codec.FormatID == ImageFormat.Gif.Guid);
    }

    private static PropertyItem CreatePropertyItem(int id, short type, byte[] value)
    {
        var item = (PropertyItem)FormatterServices.GetUninitializedObject(typeof(PropertyItem));
        item.Id = id;
        item.Type = type;
        item.Len = value.Length;
        item.Value = value;
        return item;
    }

    private static byte[] CreateGifDelayBytes(int frameCount, int delayMs)
    {
        int delayCentiseconds = Math.Max(1, delayMs / 10);
        byte[] bytes = new byte[frameCount * 4];

        for (int i = 0; i < frameCount; i++)
        {
            bytes[i * 4 + 0] = (byte)(delayCentiseconds & 0xFF);
            bytes[i * 4 + 1] = (byte)((delayCentiseconds >> 8) & 0xFF);
            bytes[i * 4 + 2] = 0;
            bytes[i * 4 + 3] = 0;
        }

        return bytes;
    }

    private static void SaveAnimatedGif(IReadOnlyList<Bitmap> frames, string outputPath, int delayMs)
    {
        if (frames.Count == 0)
            throw new InvalidOperationException("No GIF frames were generated.");

        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        if (frames.Count == 1)
        {
            frames[0].Save(outputPath, ImageFormat.Gif);
            return;
        }

        ImageCodecInfo gifEncoder = GetGifEncoder();
        var saveEncoder = System.Drawing.Imaging.Encoder.SaveFlag;

        using EncoderParameters encoderParams = new EncoderParameters(1);
        Bitmap firstFrame = frames[0];

        try
        {
            firstFrame.SetPropertyItem(CreatePropertyItem(0x5100, 4, CreateGifDelayBytes(frames.Count, delayMs)));
            firstFrame.SetPropertyItem(CreatePropertyItem(0x5101, 3, new byte[] { 0, 0 })); // infinite loop
        }
        catch
        {
            // Some GDI+ installations reject manually created GIF property items.
            // The GIF is still saved, but the viewer may use its default frame delay.
        }

        encoderParams.Param[0] = new EncoderParameter(saveEncoder, (long)EncoderValue.MultiFrame);
        firstFrame.Save(outputPath, gifEncoder, encoderParams);

        encoderParams.Param[0] = new EncoderParameter(saveEncoder, (long)EncoderValue.FrameDimensionTime);
        for (int i = 1; i < frames.Count; i++)
            firstFrame.SaveAdd(frames[i], encoderParams);

        encoderParams.Param[0] = new EncoderParameter(saveEncoder, (long)EncoderValue.Flush);
        firstFrame.SaveAdd(encoderParams);
    }

    private void AddResultItem(
        ZgtBatchConvertResult result,
        string zgtPath,
        string generatedPath)
    {
        result.Items.Add(new ZgtBatchConvertItem
        {
            SourceZgtPath = zgtPath,
            GeneratedPngPath = generatedPath,
            Position = ExtractPositionKeyFromFileName(zgtPath),
            SourceCreatedLocal = File.GetCreationTime(zgtPath),
            GeneratedAtLocal = DateTime.Now
        });
    }

    private string ExportAutoDetectionSourceFromZgt(
        ZgtIndex zgt,
        string zgtPath,
        string outputFolder,
        string rawBaseName,
        string analysisPrefix,
        Action<int> setFileProgress)
    {
        // Auto detection-source export deliberately ignores the interactive XGate.
        // It creates two full-waveform structural C-scans, tests the same detector on both,
        // compares the resulting rectangles, and keeps the more reliable one as the detection image.
        string candidateFolder = Path.Combine(outputFolder, "_AutoDetectionCandidates");
        string diagnosticsRoot = Path.Combine(outputFolder, "_AutoDetectionDiagnostics", analysisPrefix);
        string metadataFolder = Path.Combine(outputFolder, "_AutoDetectionMetadata");
        Directory.CreateDirectory(candidateFolder);
        Directory.CreateDirectory(diagnosticsRoot);
        Directory.CreateDirectory(metadataFolder);

        var candidateSpecs = new[]
        {
            (Label: "PeakToPeak", Mode: ZgtCscanMode.PeakToPeak),
            (Label: "AbsPeak", Mode: ZgtCscanMode.AbsPeak)
        };

        var candidates = new List<AutoDetectionCandidate>();
        // Use the same final ROI detector as the manual color quantifier and MainForm result pipeline.
        // This keeps sample boxes consistent across ZGT preview, test bench and result cards.

        for (int i = 0; i < candidateSpecs.Length; i++)
        {
            var spec = candidateSpecs[i];
            float[,] image = zgt.BuildCscan(spec.Mode); // full waveform: [0, TraceLength)
            using Bitmap bmp = ZgtImageExporter.CreateBitmapFromFloatImage(image);

            string candidateBase = $"{analysisPrefix}_AutoDetect_{spec.Label}_FullWaveform";
            string candidatePath = MakeUniqueOutputPath(candidateFolder, candidateBase);
            ZgtImageExporter.SaveBitmap(bmp, candidatePath);

            string debugDir = Path.Combine(diagnosticsRoot, spec.Label);
            SamDetectionResult detection = SamFinalRoiDetector.Detect(
                candidatePath,
                SampleType.RfGanWithTsv,
                debugDir,
                candidateBase,
                saveDebugOverlays: true,
                saveFinalReviewOverlay: true);

            candidates.Add(new AutoDetectionCandidate
            {
                Label = spec.Label,
                Mode = spec.Mode,
                ImagePath = candidatePath,
                Detection = detection,
                Score = ScoreAutoDetectionCandidate(detection)
            });

            AppendLog($"Auto detection candidate {spec.Label}: {(detection.Success ? "success" : "failed")}, confidence={detection.Confidence:0.00}, rect={FormatRect(detection.SampleRect)}");
            setFileProgress(20 + (i + 1) * 20);
        }

        ApplyCandidateAgreementBonus(candidates);

        AutoDetectionCandidate? best = candidates
            .Where(c => c.Detection.Success)
            .OrderByDescending(c => c.Score)
            .FirstOrDefault();

        if (best is null)
        {
            SaveAutoDetectionMetadata(zgtPath, outputFolder, analysisPrefix, candidates, null, null);
            throw new InvalidOperationException("Automatic detection-source extraction failed: neither full-waveform PeakToPeak nor AbsPeak produced a valid sample rectangle.");
        }

        string finalBase = $"{rawBaseName}_AutoBest_{best.Label}_FullWaveform";
        string finalPath = MakeUniqueOutputPath(outputFolder, finalBase);
        File.Copy(best.ImagePath, finalPath);

        string? comparisonPath = TrySaveAutoDetectionComparisonOverlay(outputFolder, analysisPrefix, candidates, best);
        SaveAutoDetectionMetadata(zgtPath, outputFolder, analysisPrefix, candidates, best, comparisonPath);

        AppendLog($"Auto detection selected {best.Label}: score={best.Score:0.00}, confidence={best.Detection.Confidence:0.00}, rect={FormatRect(best.Detection.SampleRect)}");
        setFileProgress(90);
        return finalPath;
    }

    private static double ScoreAutoDetectionCandidate(SamDetectionResult detection)
    {
        if (!detection.Success)
            return -100.0;

        double score = detection.Confidence;

        if (string.Equals(detection.ConfidenceLevel, "High", StringComparison.OrdinalIgnoreCase))
            score += 0.25;
        else if (string.Equals(detection.ConfidenceLevel, "Medium", StringComparison.OrdinalIgnoreCase))
            score += 0.10;

        OpenCvSharp.Rect r = detection.SampleRect;
        if (r.Width > 0 && r.Height > 0)
        {
            double aspect = r.Width / (double)r.Height;
            // RFGaN target usually appears as a vertical rectangle in the C-scan view.
            // This is only a soft preference; the detector result still dominates.
            double aspectScore = 1.0 - Math.Min(1.0, Math.Abs(aspect - 0.45) / 0.45);
            score += 0.15 * aspectScore;

            double area = r.Width * (double)r.Height;
            if (area > 100)
                score += 0.05;
        }

        if (detection.UsedFallbackDetector)
            score -= 0.03; // tiny penalty only; a strong fallback should still win

        if (detection.Warnings.Count > 0)
            score -= Math.Min(0.12, detection.Warnings.Count * 0.025);

        return score;
    }

    private static void ApplyCandidateAgreementBonus(List<AutoDetectionCandidate> candidates)
    {
        var successful = candidates.Where(c => c.Detection.Success).ToList();
        if (successful.Count < 2)
            return;

        for (int i = 0; i < successful.Count; i++)
        {
            for (int j = i + 1; j < successful.Count; j++)
            {
                double iou = RectIou(successful[i].Detection.SampleRect, successful[j].Detection.SampleRect);
                double sizeAgreement = RectSizeAgreement(successful[i].Detection.SampleRect, successful[j].Detection.SampleRect);
                double agreement = 0.65 * iou + 0.35 * sizeAgreement;

                if (agreement > 0.35)
                {
                    double bonus = 0.18 * agreement;
                    successful[i].Score += bonus;
                    successful[j].Score += bonus;
                }
            }
        }
    }

    private static double RectIou(OpenCvSharp.Rect a, OpenCvSharp.Rect b)
    {
        if (a.Width <= 0 || a.Height <= 0 || b.Width <= 0 || b.Height <= 0)
            return 0.0;

        int x1 = Math.Max(a.X, b.X);
        int y1 = Math.Max(a.Y, b.Y);
        int x2 = Math.Min(a.Right, b.Right);
        int y2 = Math.Min(a.Bottom, b.Bottom);

        int iw = Math.Max(0, x2 - x1);
        int ih = Math.Max(0, y2 - y1);
        double intersection = iw * (double)ih;
        double union = a.Width * (double)a.Height + b.Width * (double)b.Height - intersection;
        return union <= 0 ? 0.0 : intersection / union;
    }

    private static double RectSizeAgreement(OpenCvSharp.Rect a, OpenCvSharp.Rect b)
    {
        if (a.Width <= 0 || a.Height <= 0 || b.Width <= 0 || b.Height <= 0)
            return 0.0;

        double wr = Math.Min(a.Width, b.Width) / (double)Math.Max(a.Width, b.Width);
        double hr = Math.Min(a.Height, b.Height) / (double)Math.Max(a.Height, b.Height);
        return Math.Clamp((wr + hr) * 0.5, 0.0, 1.0);
    }

    private static string FormatRect(OpenCvSharp.Rect r)
    {
        return r.Width <= 0 || r.Height <= 0
            ? "-"
            : $"x={r.X}, y={r.Y}, w={r.Width}, h={r.Height}";
    }

    private static object RectDto(OpenCvSharp.Rect r)
    {
        return new { x = r.X, y = r.Y, width = r.Width, height = r.Height };
    }

    private string? TrySaveAutoDetectionComparisonOverlay(
        string outputFolder,
        string analysisPrefix,
        IReadOnlyList<AutoDetectionCandidate> candidates,
        AutoDetectionCandidate best)
    {
        try
        {
            string comparisonFolder = Path.Combine(outputFolder, "_AutoDetectionComparison");
            Directory.CreateDirectory(comparisonFolder);

            using Bitmap bmp = new Bitmap(best.ImagePath);
            using Graphics g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (AutoDetectionCandidate c in candidates)
            {
                if (!c.Detection.Success)
                    continue;

                Color color = c.Label.Contains("PeakToPeak", StringComparison.OrdinalIgnoreCase)
                    ? Color.DeepSkyBlue
                    : Color.Orange;

                using Pen pen = new Pen(color, 2);
                g.DrawRectangle(pen, new Rectangle(c.Detection.SampleRect.X, c.Detection.SampleRect.Y, c.Detection.SampleRect.Width, c.Detection.SampleRect.Height));
                using Brush brush = new SolidBrush(color);
                g.DrawString($"{c.Label} {c.Score:0.00}", Font, brush, Math.Max(2, c.Detection.SampleRect.X), Math.Max(2, c.Detection.SampleRect.Y - 18));
            }

            using Pen bestPen = new Pen(Color.Lime, 3);
            g.DrawRectangle(bestPen, new Rectangle(best.Detection.SampleRect.X, best.Detection.SampleRect.Y, best.Detection.SampleRect.Width, best.Detection.SampleRect.Height));

            string comparisonPath = MakeUniqueOutputPath(comparisonFolder, $"{analysisPrefix}_AutoDetect_comparison");
            bmp.Save(comparisonPath, ImageFormat.Png);
            return comparisonPath;
        }
        catch (Exception ex)
        {
            AppendLog($"Auto detection comparison overlay skipped: {ex.Message}");
            return null;
        }
    }

    private static void SaveAutoDetectionMetadata(
        string zgtPath,
        string outputFolder,
        string analysisPrefix,
        IReadOnlyList<AutoDetectionCandidate> candidates,
        AutoDetectionCandidate? best,
        string? comparisonPath)
    {
        string metadataFolder = Path.Combine(outputFolder, "_AutoDetectionMetadata");
        Directory.CreateDirectory(metadataFolder);

        var metadata = new
        {
            sourceZgtPath = zgtPath,
            exportedAtLocal = DateTime.Now,
            strategy = "Full-waveform C-scan comparison: PeakToPeak vs AbsPeak",
            selected = best is null ? null : new
            {
                label = best.Label,
                mode = best.Mode.ToString(),
                imagePath = best.ImagePath,
                score = best.Score,
                success = best.Detection.Success,
                confidence = best.Detection.Confidence,
                confidenceLevel = best.Detection.ConfidenceLevel,
                sampleRect = RectDto(best.Detection.SampleRect),
                usedFallbackDetector = best.Detection.UsedFallbackDetector,
                warnings = best.Detection.Warnings
            },
            comparisonOverlayPath = comparisonPath,
            candidates = candidates.Select(c => new
            {
                label = c.Label,
                mode = c.Mode.ToString(),
                imagePath = c.ImagePath,
                score = c.Score,
                success = c.Detection.Success,
                failureReason = c.Detection.FailureReason,
                confidence = c.Detection.Confidence,
                confidenceLevel = c.Detection.ConfidenceLevel,
                sampleRect = RectDto(c.Detection.SampleRect),
                tsvRect = c.Detection.TsvRect.HasValue ? RectDto(c.Detection.TsvRect.Value) : null,
                usedFallbackDetector = c.Detection.UsedFallbackDetector,
                warnings = c.Detection.Warnings
            }).ToList()
        };

        string metadataPath = Path.Combine(metadataFolder, $"{analysisPrefix}_auto_detection.json");
        File.WriteAllText(metadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void btnExportSelected_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Export selected clicked. InputFolder={InputFolder}, OutputFolder={OutputFolder}, DetectionMode={DetectionMode}",
            txtInputFolder.Text, txtOutputFolder.Text, chkExportAsDetectionSource.Checked);
        // === NEW: collect from tray checkboxes instead of clbZgtFiles ===
        var selectedFiles = _positionCheckBoxes
            .Where(kvp => kvp.Value.Checked && kvp.Value.Enabled)
            .Select(kvp => kvp.Key)
            .Where(pos => _positionToFilePath.ContainsKey(pos))
            .Select(pos => _positionToFilePath[pos])
            .ToList();

        if (selectedFiles.Count == 0)
        {
            MessageBox.Show(this, "Please select at least one position in the tray map.", "Nothing selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool exportAsDetectionSource = chkExportAsDetectionSource.Checked;
        bool autoDetectionFromFullWaveform = exportAsDetectionSource && chkAutoDetectionFromFullWaveform.Checked;
        string outputFolder = txtOutputFolder.Text.Trim();
        if (string.IsNullOrWhiteSpace(outputFolder))
        {
            if (!Directory.Exists(txtInputFolder.Text.Trim()))
            {
                MessageBox.Show(this, "Please choose an output folder.", "Missing output folder",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            outputFolder = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);
            txtOutputFolder.Text = outputFolder;
        }

        Directory.CreateDirectory(outputFolder);

        AppLogger.Info("ZgtBatchConvertForm", "Export started. SelectedCount={Count}, OutputFolder={OutputFolder}", selectedFiles.Count, outputFolder);

        bool subGateEnabled = chkEnableSubGates.Checked;
        bool exportFullGate = !subGateEnabled || chkExportFullGate.Checked;
        bool exportSubGatePngs = subGateEnabled && chkExportSubGatePngs.Checked;
        bool exportContactSheet = subGateEnabled && chkExportContactSheet.Checked;
        bool exportGif = chkExportZWindowGif.Checked;

        if (autoDetectionFromFullWaveform)
        {
            // Auto detection export produces exactly one selected full-waveform detection PNG per ZGT.
            // User XGate/subgate/GIF options are intentionally ignored for this mode.
            exportFullGate = false;
            exportSubGatePngs = false;
            exportContactSheet = false;
            exportGif = false;
            AppendLog("Auto detection-source export enabled: generating full-waveform PeakToPeak and AbsPeak C-scans, running detector on both, and saving the best one.");
        }
        else if (exportAsDetectionSource && !exportFullGate)
        {
            exportFullGate = true;
            AppendLog("Detection-source export requires one full-gate PNG per position; full XGate export was enabled for this run.");
        }

        if (!autoDetectionFromFullWaveform && !exportFullGate && !exportSubGatePngs && !exportContactSheet && !exportGif)
        {
            MessageBox.Show(
                this,
                "No export option is selected. Enable at least one of: full XGate, XGate PNGs, contact-sheet, or Z-window GIF.",
                "Nothing to export",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        int ok = 0;
        int fail = 0;
        var mode = (ZgtCscanMode)cmbCscanMode.SelectedItem!;

        _gateStart = trkGateStart.Value;
        _gateLength = (int)nudGateLength.Value;
        ClampGateToTrace();
        UpdateGateUi();

        progressBar.Visible = true;
        progressBar.Style = ProgressBarStyle.Continuous;
        progressBar.Minimum = 0;
        progressBar.Maximum = Math.Max(100, selectedFiles.Count * 100);
        progressBar.Value = 0;
        progressBar.Refresh();

        string originalExportButtonText = btnExportSelected.Text;
        btnExportSelected.Text = $"Exporting 0/{selectedFiles.Count}";
        btnExportSelected.Enabled = false;
        btnFindZgtFiles.Enabled = false;
        UseWaitCursor = true;
        Application.DoEvents();

        void SetExportProgress(int fileIndex, int percentWithinFile)
        {
            percentWithinFile = Math.Clamp(percentWithinFile, 0, 100);
            int value = Math.Clamp(fileIndex * 100 + percentWithinFile, progressBar.Minimum, progressBar.Maximum);
            progressBar.Value = value;
            progressBar.Refresh();
            Application.DoEvents();
        }

        var result = new ZgtBatchConvertResult
        {
            InputFolder = txtInputFolder.Text.Trim(),
            OutputFolder = outputFolder,
            ExportedAtLocal = DateTime.Now,
            ExportPurpose = exportAsDetectionSource ? "Detection" : "Measurement"
        };

        try
        {
            string subGateFolder = Path.Combine(outputFolder, "XGateSlices");
            string contactSheetFolder = Path.Combine(outputFolder, "XGateContactSheets");
            string gifFolder = Path.Combine(outputFolder, "ZWindowGifs");

            for (int fileIndex = 0; fileIndex < selectedFiles.Count; fileIndex++)
            {
                string zgtPath = selectedFiles[fileIndex];
                bool createdSomethingForThisFile = false;

                try
                {
                    btnExportSelected.Text = $"Exporting {fileIndex + 1}/{selectedFiles.Count}";
                    btnExportSelected.Refresh();
                    SetExportProgress(fileIndex, 0);

                    var zgt = ZgtParser.Parse(zgtPath);
                    SetExportProgress(fileIndex, 10);
                    var (g0, g1) = zgt.ResolveGateSamples(_gateStart, _gateLength);
                    string rawBaseName = BuildRawPngBaseName(zgtPath);
                    string analysisPrefix = BuildAnalysisFilePrefix(zgtPath);

                    if (exportAsDetectionSource)
                    {
                        rawBaseName += "_Detection";
                        analysisPrefix += "_Detection";
                    }

                    if (autoDetectionFromFullWaveform)
                    {
                        string autoDetectionPath = ExportAutoDetectionSourceFromZgt(
                            zgt,
                            zgtPath,
                            outputFolder,
                            rawBaseName,
                            analysisPrefix,
                            percent => SetExportProgress(fileIndex, percent));

                        AddResultItem(result, zgtPath, autoDetectionPath);
                        AppendLog($"Saved auto-selected detection C-scan: {autoDetectionPath}");
                        SetExportProgress(fileIndex, 100);
                        createdSomethingForThisFile = true;
                        ok++;
                        continue;
                    }

                    if (mode == ZgtCscanMode.RuntimeMap && (subGateEnabled || exportGif))
                    {
                        AppendLog($"RuntimeMap ignores gates. XGates/GIF skipped for {Path.GetFileName(zgtPath)}.");
                    }

                    if (exportFullGate)
                    {
                        float[,] image = mode == ZgtCscanMode.RuntimeMap
                            ? zgt.BuildCscan(mode)
                            : zgt.BuildCscan(mode, g0, g1);

                        using Bitmap bmp = ZgtImageExporter.CreateBitmapFromFloatImage(image);

                        string fullName = (subGateEnabled || exportGif)
                            ? $"{rawBaseName}_full_{g0}_{g1}"
                            : rawBaseName;

                        string outPath = MakeUniqueOutputPath(outputFolder, fullName);
                        ZgtImageExporter.SaveBitmap(bmp, outPath);

                        AddResultItem(result, zgtPath, outPath);
                        AppendLog($"Saved full XGate: {outPath}");
                        SetExportProgress(fileIndex, 30);
                        createdSomethingForThisFile = true;
                    }

                    if (mode != ZgtCscanMode.RuntimeMap && (exportSubGatePngs || exportContactSheet))
                    {
                        var windows = BuildSubGateWindows(zgt, g0, g1);

                        if (windows.Count == 0)
                            throw new InvalidOperationException("No XGate windows were generated.");

                        List<(Bitmap Bitmap, string Label)> contactFrames = new();

                        try
                        {
                            foreach (GateWindow window in windows)
                            {
                                float[,] image = zgt.BuildCscan(mode, window.Start, window.End);
                                using Bitmap bmp = ZgtImageExporter.CreateBitmapFromFloatImage(image);

                                if (exportSubGatePngs)
                                {
                                    string sliceName = $"{analysisPrefix}_{window.Name}_{window.RangeTag}";
                                    string slicePath = MakeUniqueOutputPath(subGateFolder, sliceName);
                                    ZgtImageExporter.SaveBitmap(bmp, slicePath);

                                    AddResultItem(result, zgtPath, slicePath);
                                    AppendLog($"Saved XGate slice: {slicePath}");
                                    createdSomethingForThisFile = true;
                                }

                                if (exportContactSheet && windows.Count <= MaxContactSheetSlices)
                                {
                                    contactFrames.Add((new Bitmap(bmp), window.DisplayText));
                                }

                                int xgateProgress = 30 + (int)Math.Round(30.0 * window.Index / Math.Max(1, windows.Count));
                                SetExportProgress(fileIndex, xgateProgress);
                            }

                            if (exportContactSheet)
                            {
                                if (windows.Count > MaxContactSheetSlices)
                                {
                                    AppendLog($"Skipped contact-sheet for {Path.GetFileName(zgtPath)} because {windows.Count} XGates exceed the limit of {MaxContactSheetSlices}.");
                                }
                                else
                                {
                                    using Bitmap sheet = CreateContactSheet(contactFrames);
                                    string sheetName = $"{analysisPrefix}_XGates_contactsheet_{g0}_{g1}";
                                    string sheetPath = MakeUniqueOutputPath(contactSheetFolder, sheetName);
                                    ZgtImageExporter.SaveBitmap(sheet, sheetPath);

                                    AddResultItem(result, zgtPath, sheetPath);
                                    AppendLog($"Saved contact-sheet: {sheetPath}");
                                    SetExportProgress(fileIndex, 65);
                                    createdSomethingForThisFile = true;
                                }
                            }
                        }
                        finally
                        {
                            foreach (var frame in contactFrames)
                                frame.Bitmap.Dispose();
                        }
                    }

                    if (mode != ZgtCscanMode.RuntimeMap && exportGif)
                    {
                        int actualStep;
                        var gifWindows = BuildGifWindows(zgt, out actualStep);

                        if (actualStep != (int)nudGifStep.Value)
                            AppendLog($"GIF step auto-adjusted from {nudGifStep.Value:0} to {actualStep} for {Path.GetFileName(zgtPath)} to keep frame count <= {MaxGifFrames}.");

                        List<Bitmap> gifFrames = new();
                        AscanPreviewTrace? gifAscanPreview = chkGifIncludeAscanPreview.Checked
                            ? BuildGifAscanPreviewForExport(zgt, zgtPath)
                            : null;

                        if (chkGifIncludeAscanPreview.Checked && gifAscanPreview == null)
                            AppendLog($"A-scan GIF preview skipped for {Path.GetFileName(zgtPath)} because no valid representative trace was found.");

                        try
                        {
                            for (int gifIndex = 0; gifIndex < gifWindows.Count; gifIndex++)
                            {
                                GateWindow window = gifWindows[gifIndex];
                                float[,] image = zgt.BuildCscan(mode, window.Start, window.End);
                                using Bitmap bmp = ZgtImageExporter.CreateBitmapFromFloatImage(image);
                                string frameLabel = $"{Path.GetFileNameWithoutExtension(zgtPath)}  {window.Name}: {FormatWindowNs(zgt, window.Start, window.End)}";
                                gifFrames.Add(CreateGifFrame(bmp, frameLabel, zgt, window, gifAscanPreview));

                                int gifProgress = 65 + (int)Math.Round(30.0 * (gifIndex + 1) / Math.Max(1, gifWindows.Count));
                                SetExportProgress(fileIndex, gifProgress);
                            }

                            string gifName = $"{analysisPrefix}_zwindow_{gifWindows.First().Start}_{gifWindows.Last().End}_w{nudGifGateWidth.Value:0}_s{actualStep}";
                            string gifPath = MakeUniqueOutputPath(gifFolder, gifName, ".gif");
                            SaveAnimatedGif(gifFrames, gifPath, (int)nudGifDelayMs.Value);

                            AppendLog($"Saved Z-window GIF ({gifFrames.Count} frames): {gifPath}");
                            SetExportProgress(fileIndex, 98);
                            createdSomethingForThisFile = true;
                        }
                        finally
                        {
                            foreach (Bitmap frame in gifFrames)
                                frame.Dispose();
                        }
                    }

                    if (createdSomethingForThisFile)
                        ok++;
                }
                catch (Exception exOne)
                {
                    AppLogger.Error("ZgtBatchConvertForm", exOne, "Export failed for one ZGT. File={ZgtFile}", zgtPath);
                    AppendLog($"FAILED: {Path.GetFileName(zgtPath)} -> {exOne.Message}");
                    fail++;
                }
                finally
                {
                    SetExportProgress(fileIndex, 100);
                    btnExportSelected.Text = $"Exporting {fileIndex + 1}/{selectedFiles.Count}";
                    btnExportSelected.Refresh();
                }
            }

            SaveCurrentSettings();
            LastResult = result;
            AppLogger.Info("ZgtBatchConvertForm", "Export completed. Ok={Ok}, Fail={Fail}, OutputFolder={OutputFolder}, ResultItems={ResultItems}",
                ok, fail, outputFolder, result.Items.Count);

            if (ok > 0)
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            MessageBox.Show(this,
                $"No files were created.\nFailed: {fail}",
                "Batch export failed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        finally
        {
            progressBar.Visible = false;
            progressBar.Value = 0;
            btnExportSelected.Text = originalExportButtonText;
            btnFindZgtFiles.Enabled = true;
            UseWaitCursor = false;
            UpdateUiState();
        }
    }

    private void chkExportAsDetectionSource_CheckedChanged(object? sender, EventArgs e)
    {
        if (Directory.Exists(txtInputFolder.Text.Trim()))
        {
            string current = txtOutputFolder.Text.Trim();
            bool looksLikePreviousDefault = string.IsNullOrWhiteSpace(current)
                || current.Contains("_ZgtExportedPng", StringComparison.OrdinalIgnoreCase)
                || current.Contains("_ZgtDetectionPng", StringComparison.OrdinalIgnoreCase);

            if (looksLikePreviousDefault)
                txtOutputFolder.Text = BuildDefaultOutputFolder(GetProjectScopedOutputBaseFolder(), chkExportAsDetectionSource.Checked);
        }

        btnExportSelected.Text = chkExportAsDetectionSource.Checked
            ? "Export selected as detection source"
            : "Export selected positions";

        chkAutoDetectionFromFullWaveform.Enabled = chkExportAsDetectionSource.Checked;

        AppendLog(chkExportAsDetectionSource.Checked
            ? "Export mode: Detection-optimized C-scan source. These PNGs are intended for sample boundary detection only."
            : "Export mode: Measurement/report C-scan source.");

        UpdateUiState();
    }

    private void txtOutputFolder_TextChanged(object sender, EventArgs e)
    {
        UpdateUiState();
    }

    private void btnCscanHelp_Click(object sender, EventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "C-scan help opened");
        using var helpForm = new CscanModeHelpForm();
        helpForm.ShowDialog(this);
    }


    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("ZgtBatchConvertForm", "Form closed. CloseReason={CloseReason}, InputFolder={InputFolder}, OutputFolder={OutputFolder}, LastResultItems={ResultItems}",
            e.CloseReason, txtInputFolder.Text, txtOutputFolder.Text, LastResult?.Items.Count ?? 0);
        _liveCscanTimer.Stop();
        _liveCscanTimer.Dispose();

        DisposePreviewImages();
        DisposeMaskBitmap();

        _currentTrace = null;
        _currentZgt = null;
        _selectedPreviewXGate = null;

        // Cleanup tray
        if (_trayTable != null)
        {
            _trayTable.Dispose();
            _trayTable = null;
        }

        base.OnFormClosed(e);
    }
}