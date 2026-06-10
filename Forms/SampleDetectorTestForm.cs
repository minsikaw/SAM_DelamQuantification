using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO.Compression;
using System.Text.Json;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectorTestForm : Form
{
    private sealed class DetectorTestItem
    {
        public bool Selected { get; set; }
        public string FilePath { get; init; } = string.Empty;
        public string FileName => Path.GetFileName(FilePath);
        public SamDetectionResult? Result { get; set; }
        public string DebugDir { get; set; } = string.Empty;
        public string Status => Result is null ? "Not run" : Result.Success ? Result.ConfidenceLevel : "Failed";
        public string Confidence => Result is null ? "-" : Result.Confidence.ToString("F3");
        public string SampleRect => Result is null || !Result.Success
            ? "-"
            : $"{Result.SampleRect.X},{Result.SampleRect.Y},{Result.SampleRect.Width},{Result.SampleRect.Height}";
        public string Warnings => Result is null
            ? string.Empty
            : Result.Success
                ? string.Join(" | ", Result.Warnings.Take(2))
                : Result.FailureReason;
    }

    private readonly List<DetectorTestItem> _items = new();
    private string? _debugRoot;
    private bool _suppressSelectionPreview;

    private TabPage? _tabTestImage;
    private TabPage? _tabModelManager;
    private TabPage? _tabDiagnostics;
    private CvModelTestModeForm? _embeddedTestImageForm;
    private CvModelManagerForm? _embeddedModelManagerForm;


    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color Header = Color.FromArgb(11, 18, 32);
    private static readonly Color Card = Color.FromArgb(31, 41, 55);
    private static readonly Color CardAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color Border = Color.FromArgb(55, 65, 81);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color Accent = Color.FromArgb(34, 211, 238);
    private static readonly Color AccentDark = Color.FromArgb(8, 145, 178);
    private static readonly Color Success = Color.FromArgb(34, 197, 94);
    private static readonly Color Warning = Color.FromArgb(245, 158, 11);
    private static readonly Color Danger = Color.FromArgb(239, 68, 68);

    private static readonly string[] ImageExtensions =
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"
    };

    public SampleDetectorTestForm(string? initialFolder = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeUi();
        AppLogger.Info("SampleDetectorTestForm", "Constructed. InitialFolder={InitialFolder}, DefaultSampleType={SampleType}",
            initialFolder ?? "(none)", defaultSampleType);
        _txtFolder.Text = initialFolder ?? string.Empty;
        _cboSampleType.DataSource = Enum.GetValues(typeof(SampleType));
        _cboSampleType.SelectedItem = defaultSampleType;
        LoadImageListIfFolderExists();
        InitializeCalibrationStudio(defaultSampleType, initialFolder);
        InitializeCvStudioWorkspace(defaultSampleType, initialFolder);
    }

    private void InitializeCvStudioWorkspace(SampleType defaultSampleType, string? initialFolderOrImage)
    {
        Text = "CV Studio";
        lblTitle.Text = "CV Studio";
        lblSubtitle.Text = "One workspace for testing, designing, validating, activating, and benchmarking sample-detection CV models.";
        _tabCalibration.Text = "CV Model Designer";
        _tabBatch.Text = "Batch Benchmark";
        _btnCvModelTestMode.Visible = false;
        _btnCalSavePreset.Text = "Export model JSON";
        _btnCalLoadPreset.Text = "Load model/preset";
        _btnCalExportAll.Text = "Export diagnostics";
        _lblCalPreset.Text = "Base model / preset";

        string? initialImage = ResolveInitialImage(initialFolderOrImage);

        _tabTestImage = CreateStudioTab("Test Image");
        _tabModelManager = CreateStudioTab("CV Model Manager");
        _tabDiagnostics = CreateStudioTab("Diagnostics");

        _tabMain.SuspendLayout();
        _tabMain.Controls.Clear();
        _tabMain.Controls.Add(_tabTestImage);
        _tabMain.Controls.Add(_tabCalibration);
        _tabMain.Controls.Add(_tabModelManager);
        _tabMain.Controls.Add(_tabBatch);
        _tabMain.Controls.Add(_tabDiagnostics);
        _tabMain.SelectedTab = _tabTestImage;
        _tabMain.ResumeLayout();

        EmbedFormInTab(_tabTestImage, _embeddedTestImageForm = new CvModelTestModeForm(initialImage, defaultSampleType));
        EmbedFormInTab(_tabModelManager, _embeddedModelManagerForm = new CvModelManagerForm(initialImage, defaultSampleType));
        BuildDiagnosticsTab(_tabDiagnostics);

        AppLogger.Info("CvStudio", "CV Studio workspace initialized. InitialImage={InitialImage}, InitialPath={InitialPath}", initialImage ?? "(none)", initialFolderOrImage ?? "(none)");
    }

    private static TabPage CreateStudioTab(string text) => new()
    {
        Text = text,
        BackColor = Bg,
        ForeColor = TextMain,
        Padding = new Padding(0)
    };

    private void EmbedFormInTab(TabPage tab, Form form)
    {
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Dock = DockStyle.Fill;
        tab.Controls.Add(form);
        form.Show();
    }

    private void BuildDiagnosticsTab(TabPage tab)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Bg,
            Padding = new Padding(24)
        };

        var title = new Label
        {
            Text = "Diagnostics / Stage Viewer",
            AutoSize = true,
            ForeColor = TextMain,
            Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
            Location = new Point(24, 24)
        };

        var description = new Label
        {
            Text = "Use this tab to open the detailed diagnostic viewer for the selected batch result. The Test Image and CV Model Designer tabs also show live stage images directly.",
            ForeColor = TextMuted,
            Location = new Point(24, 64),
            Size = new Size(920, 44)
        };

        var openSelected = new Button
        {
            Text = "Open diagnostics for selected batch item",
            Location = new Point(24, 126),
            Size = new Size(270, 34),
            BackColor = CardAlt,
            ForeColor = TextMain,
            FlatStyle = FlatStyle.Flat
        };
        openSelected.FlatAppearance.BorderColor = Border;
        openSelected.Click += (_, _) => _btnViewDiagnostics_Click(this, EventArgs.Empty);

        var hint = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(10, 15, 25),
            ForeColor = TextMuted,
            Location = new Point(24, 180),
            Size = new Size(940, 170),
            Text = "Recommended diagnostic workflow:" + Environment.NewLine +
                   "1. Use Test Image for one-image active-model verification." + Environment.NewLine +
                   "2. Use CV Model Designer to tune parameters and export a model JSON." + Environment.NewLine +
                   "3. Use CV Model Manager to import, validate, quick-test, and activate the model." + Environment.NewLine +
                   "4. Use Batch Benchmark to stress-test the active model on a folder before production delam analysis."
        };

        panel.Controls.Add(title);
        panel.Controls.Add(description);
        panel.Controls.Add(openSelected);
        panel.Controls.Add(hint);
        tab.Controls.Add(panel);
    }

    private static string? ResolveInitialImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        if (File.Exists(path) && IsImageFile(path))
            return path;
        if (Directory.Exists(path))
        {
            try
            {
                return Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                    .FirstOrDefault(IsImageFile);
            }
            catch
            {
                return null;
            }
        }
        return null;
    }

    private void DisposeEmbeddedCvStudioForms()
    {
        _embeddedTestImageForm?.Dispose();
        _embeddedTestImageForm = null;
        _embeddedModelManagerForm?.Dispose();
        _embeddedModelManagerForm = null;
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("SampleDetectorTestForm", "Form loaded. Folder={Folder}, ItemCount={ItemCount}, SampleType={SampleType}",
            _txtFolder.Text, _items.Count, _cboSampleType.SelectedItem);
    }

    private void InitializeUi()
    {
        InitializeComponent();
        AddGridColumns();
    }

    private void AddGridColumns()
    {
        if (_grid.Columns.Count > 0)
            return;

        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.Selected),
            HeaderText = "Use",
            Width = 48
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.FileName),
            HeaderText = "File",
            Width = 230,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.Status),
            HeaderText = "Status",
            Width = 90,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.Confidence),
            HeaderText = "Conf.",
            Width = 70,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.SampleRect),
            HeaderText = "Sample rect",
            Width = 150,
            ReadOnly = true
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(DetectorTestItem.Warnings),
            HeaderText = "Warnings / failure",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            ReadOnly = true
        });
    }

    private void _btnBrowse_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Browse folder clicked. CurrentFolder={Folder}", _txtFolder.Text);
        BrowseFolder();
    }

    private async void _btnRun_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Run detector clicked. Folder={Folder}, ItemCount={ItemCount}, SampleType={SampleType}",
            _txtFolder.Text, _items.Count, _cboSampleType.SelectedItem);
        await RunDetectorAsync();
    }

    private void _btnViewDiagnostics_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "View diagnostics clicked. SelectedFile={SelectedFile}", GetCurrentItem()?.FilePath ?? "(none)");
        ViewSelectedDiagnostics();
    }

    private void _btnExportSelected_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Export selected clicked");
        ExportPackages(GetCheckedOrSelectedItems(), failedOnly: false);
    }

    private void _btnExportFailed_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Export failed/low-confidence clicked");
        ExportPackages(GetFailedOrLowConfidenceItems(), failedOnly: true);
    }

    private void _btnOpenDebugRoot_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Open debug root clicked. DebugRoot={DebugRoot}", _debugRoot ?? "(none)");
        OpenDebugRoot();
    }

    private void _btnCvModelTestMode_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Open CV model test mode clicked. SelectedFile={SelectedFile}", GetCurrentItem()?.FilePath ?? "(none)");
        OpenCvModelTestMode();
    }
    private void _chkIncludeSubfolders_CheckedChanged(object? sender, EventArgs e) => LoadImageListIfFolderExists();
    private void _grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (!_suppressSelectionPreview)
            PreviewSelectedResult();
    }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select folder containing sample detection test images"
        };

        if (!string.IsNullOrWhiteSpace(_txtFolder.Text) && Directory.Exists(_txtFolder.Text))
            dialog.SelectedPath = _txtFolder.Text;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            AppLogger.Info("SampleDetectorTestForm", "Folder selected. Folder={Folder}", dialog.SelectedPath);
            _txtFolder.Text = dialog.SelectedPath;
            LoadImageListIfFolderExists();
        }
        else
        {
            AppLogger.Info("SampleDetectorTestForm", "Folder selection cancelled");
        }
    }

    private void LoadImageListIfFolderExists()
    {
        _suppressSelectionPreview = true;
        try
        {
            _items.Clear();
            _grid.DataSource = null;
            _grid.ClearSelection();
            ClearPreviewImages();
            _log.Clear();

            string folder = _txtFolder.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                _lblStatus.Text = "Choose a folder containing SAM/ZGT-exported image files.";
                return;
            }

            var option = _chkIncludeSubfolders.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            var files = Directory.EnumerateFiles(folder, "*.*", option)
                .Where(IsImageFile)
                .Where(path => !path.Contains("_DetectorTestDebug", StringComparison.OrdinalIgnoreCase))
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (string file in files)
                _items.Add(new DetectorTestItem { FilePath = file });

            _grid.DataSource = _items;
            _grid.ClearSelection();
            if (_items.Count > 0 && _grid.Rows.Count > 0)
                _grid.Rows[0].Selected = true;

            _lblStatus.Text = $"Loaded {_items.Count} image file(s). Press Run detector to generate diagnostics.";
            AppendLog($"Loaded {_items.Count} images from {folder}");
            AppLogger.Info("SampleDetectorTestForm", "Image list loaded. Folder={Folder}, Count={Count}, IncludeSubfolders={IncludeSubfolders}",
                folder, _items.Count, _chkIncludeSubfolders.Checked);
        }
        finally
        {
            _suppressSelectionPreview = false;
        }
    }

    private async Task RunDetectorAsync()
    {
        if (_items.Count == 0)
        {
            LoadImageListIfFolderExists();
            if (_items.Count == 0)
            {
                MessageBox.Show(this, "No image files found in the selected folder.", "Run detector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        string folder = _txtFolder.Text.Trim();
        AppLogger.Info("SampleDetectorTestForm", "Detection started. Folder={Folder}, ItemCount={ItemCount}", folder, _items.Count);
        _debugRoot = Path.Combine(folder, "_DetectorTestDebug", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(_debugRoot);

        var sampleType = (SampleType)(_cboSampleType.SelectedItem ?? SampleType.RfGanWithTsv);
        _btnRun.Enabled = false;
        _progress.Value = 0;
        _log.Clear();
        _previewPanel.Controls.Clear();
        AppendLog($"Debug root: {_debugRoot}");
        AppendLog($"Sample type: {sampleType}");

        try
        {
            int success = 0;
            int failed = 0;
            int fallback = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                DetectorTestItem item = _items[i];
                string baseName = MakeSafeName(Path.GetFileNameWithoutExtension(item.FilePath));
                string debugDir = Path.Combine(_debugRoot, baseName);
                Directory.CreateDirectory(debugDir);

                SamDetectionResult result = await Task.Run(() =>
                {
                    return SamFinalRoiDetector.Detect(
                        item.FilePath,
                        sampleType,
                        debugDir,
                        baseName,
                        saveDebugOverlays: true,
                        saveFinalReviewOverlay: true);
                });

                item.Result = result;
                item.DebugDir = debugDir;
                item.Selected = !result.Success || result.ConfidenceLevel.Equals("Low", StringComparison.OrdinalIgnoreCase) || result.UsedFallbackDetector;

                if (result.Success) success++; else failed++;
                if (result.UsedFallbackDetector) fallback++;

                AppendLog($"{item.FileName}: {item.Status}, conf={item.Confidence}, rect={item.SampleRect}" +
                          (result.Warnings.Count > 0 ? ", warn=" + result.Warnings[0] : string.Empty));

                _progress.Value = (int)Math.Round((i + 1) * 100.0 / _items.Count);
                _grid.Refresh();
                _lblStatus.Text = $"Processed {i + 1}/{_items.Count}. Success={success}, Failed={failed}, Fallback={fallback}.";
                Application.DoEvents();
            }

            _grid.Refresh();
            _lblStatus.Text = $"Finished. Success={success}, Failed={failed}, Fallback={fallback}. Debug root: {_debugRoot}";
            AppLogger.Info("SampleDetectorTestForm", "Detection completed. Success={Success}, Failed={Failed}, Fallback={Fallback}, DebugRoot={DebugRoot}",
                success, failed, fallback, _debugRoot);
            PreviewSelectedResult();
        }
        catch (Exception ex)
        {
            AppLogger.Error("SampleDetectorTestForm", ex, "Detector test failed. Folder={Folder}, DebugRoot={DebugRoot}", folder, _debugRoot ?? "(none)");
            MessageBox.Show(this, "Detector test failed:\n" + ex.Message, "Run detector", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLog("Run failed: " + ex);
        }
        finally
        {
            _btnRun.Enabled = true;
        }
    }


    private void OpenCvModelTestMode()
    {
        string? imagePath = GetCurrentItem()?.FilePath;
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            imagePath = null;

        var sampleType = (SampleType)(_cboSampleType.SelectedItem ?? SampleType.RfGanWithTsv);
        using var form = new CvModelTestModeForm(imagePath, sampleType);
        form.ShowDialog(this);
    }

    private void ViewSelectedDiagnostics()
    {
        DetectorTestItem? item = GetCurrentItem();
        if (item is null)
        {
            MessageBox.Show(this, "Select an image row first.", "View diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (item.Result is null)
        {
            MessageBox.Show(this, "Run the detector first for this folder.", "View diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        PreviewItem(item);
    }

    private void PreviewSelectedResult()
    {
        DetectorTestItem? item = GetCurrentItem();
        if (item is not null && item.Result is not null)
            PreviewItem(item);
    }

    private void PreviewItem(DetectorTestItem item)
    {
        ClearPreviewImages();

        AddPipelineOverviewCard(item);

        List<PipelineDebugStage> stages = BuildPipelineStages(item);
        for (int i = 0; i < stages.Count; i++)
        {
            if (i > 0)
                AddFlowArrow(stages[i - 1].Title, stages[i].Title);

            AddPipelineStageCard(stages[i]);
        }

        AppendLog("--- Selected diagnostics ---");
        AppendLog(item.FileName);
        if (item.Result is not null)
        {
            AppendLog($"Status: {item.Status}, Confidence: {item.Confidence}");
            AppendLog($"Sample rect: {item.SampleRect}");
            if (!string.IsNullOrWhiteSpace(item.Result.FailureReason))
                AppendLog("Failure: " + item.Result.FailureReason);
            foreach (string warning in item.Result.Warnings)
                AppendLog("Warning: " + warning);
        }
    }

    private sealed class PipelineDebugStage
    {
        public int Order { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Purpose { get; init; } = string.Empty;
        public string TuneWhen { get; init; } = string.Empty;
        public string FineTuneTargets { get; init; } = string.Empty;
        public int[] RelatedStepIndices { get; init; } = Array.Empty<int>();
        public List<string> ImagePaths { get; } = new();
        public List<SamDetectionStep> RelatedSteps { get; } = new();
    }

    private List<PipelineDebugStage> BuildPipelineStages(DetectorTestItem item)
    {
        var images = new List<string>();
        if (!string.IsNullOrWhiteSpace(item.DebugDir) && Directory.Exists(item.DebugDir))
            images = Directory.GetFiles(item.DebugDir, "*.png").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase).ToList();

        PipelineDebugStage Stage(int order, string title, string purpose, string tuneWhen, string targets, int[] relatedSteps, params string[] imageKeywords)
        {
            var stage = new PipelineDebugStage
            {
                Order = order,
                Title = title,
                Purpose = purpose,
                TuneWhen = tuneWhen,
                FineTuneTargets = targets,
                RelatedStepIndices = relatedSteps
            };

            if (item.Result?.Diagnostics?.Steps is not null)
            {
                stage.RelatedSteps.AddRange(item.Result.Diagnostics.Steps
                    .Where(s => relatedSteps.Contains(s.Index))
                    .OrderBy(s => s.Index));
            }

            foreach (string path in images)
            {
                string name = Path.GetFileName(path);
                if (imageKeywords.Any(k => name.Contains(k, StringComparison.OrdinalIgnoreCase)))
                    stage.ImagePaths.Add(path);
            }

            return stage;
        }

        var stages = new List<PipelineDebugStage>
        {
            Stage(0,
                "0. Input image / detection source",
                "The original image given to the detector. This is the source from which every later mask, contour and polygon is derived.",
                "Tune here if the sample is visually weak, the wrong gate/export was selected, or the detection image contains stronger artifacts than the sample.",
                "ZGT gate choice, C-scan mode, contrast/export settings, detection-source selection.",
                Array.Empty<int>()),

            Stage(1,
                "1. Preprocessing: threshold + cleanup",
                "The detector converts the image into a binary foreground mask: likely sample pixels become white and background becomes black. Morphology then removes small speckles and fills small holes.",
                "Tune here if the threshold image already loses the sample, or if the cleaned mask deletes useful sample edges / connects the sample to background artifacts.",
                "contrast normalization, threshold policy, open/close kernel sizes, nuisance-zone suppression, border-connected suppression.",
                new[] { 1 },
                "_01_threshold", "_02_cleaned"),

            Stage(2,
                "2. Candidate extraction + contour scoring",
                "The cleaned mask is split into blobs. Each blob becomes a possible sample candidate and receives a score based on geometry and preset fit.",
                "Tune here if the correct blob is visible but the detector chooses another blob, or if too many artifacts become candidates.",
                "area range, solidity, extent, aspect ratio penalty, center prior, preset fit weight, oversize penalty.",
                new[] { 2 },
                "_03_candidates"),

            Stage(3,
                "3. Fallback search when contour detection is weak",
                "If contours are missing or low confidence, the detector searches for a sample-sized rectangle using preset geometry, edges, contrast and internal TSV-like structure.",
                "Tune here if the cleaned mask is bad but the sample is still obvious in the raw image, or if fallback finds a rectangle shifted into a halo/artifact.",
                "preset dimensions, global-window score threshold, edge-energy weights, internal-structure score, fallback confidence trigger.",
                new[] { 3, 4 },
                "_04_structural_fallback", "_06_ml_fallback"),

            Stage(4,
                "4. Selected polygon + local refinement",
                "The best candidate is converted into a working rectangle, then refined by projection, preset-window snapping and inward edge snapping.",
                "Tune here if the green box is close but too wide/tall, sticks to acoustic halo, or cuts into the real die boundary.",
                "projection occupancy, preset-window snap search margin, edge-snap search/shrink fraction, final padding.",
                new[] { 5, 6, 7, 8, 9 },
                "_04_chosen_sample"),

            Stage(5,
                "5. Final sample mask + TSV ROI",
                "The final sample polygon is built and the TSV rectangle is derived from the sample geometry. The first image in this stage is the shared final ROI overlay used by the color quantifier and MainForm result pipeline.",
                "Tune here if the final sample denominator is wrong, the TSV box is misplaced, or the result should use a polygon/eroded mask instead of a simple rectangle.",
                "sample-mask extraction, TSV fractions, final mask erosion/padding, confidence/warning thresholds.",
                new[] { 9, 10 },
                "_00_final_shared_roi_overlay", "_05_sample_plus_tsv", "_06_sample_area_mask")
        };

        stages[0].ImagePaths.Add(item.FilePath);

        var assigned = stages.SelectMany(s => s.ImagePaths).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extraImages = images.Where(p => !assigned.Contains(p)).ToList();
        if (extraImages.Count > 0)
        {
            var extra = new PipelineDebugStage
            {
                Order = 99,
                Title = "Extra debug images",
                Purpose = "Additional debug outputs saved by the detector or TSV cropper that do not match the standard pipeline naming rules.",
                TuneWhen = "Use these when a custom/debug-only image explains a failure that is not visible in the standard stages.",
                FineTuneTargets = "debug export naming, extra overlays, detector-specific temporary diagnostics."
            };
            extra.ImagePaths.AddRange(extraImages);
            stages.Add(extra);
        }

        return stages.OrderBy(s => s.Order).ToList();
    }

    private void AddPipelineOverviewCard(DetectorTestItem item)
    {
        int width = GetFlowCardWidth();
        var card = new Panel
        {
            Width = width,
            Height = 138,
            BackColor = Card,
            Margin = new Padding(7),
            Padding = new Padding(12)
        };
        card.Paint += PaintCardBorder;

        var title = new Label
        {
            Text = "Pipeline flow view",
            ForeColor = Accent,
            Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
            Location = new Point(12, 10),
            Size = new Size(width - 24, 24)
        };

        string status = item.Result is null
            ? "Not run"
            : $"{item.Status}  |  confidence {item.Confidence}  |  rect {item.SampleRect}";

        var summary = new Label
        {
            Text = $"Selected image: {item.FileName}\nResult: {status}",
            ForeColor = TextMain,
            Location = new Point(12, 40),
            Size = new Size(width - 24, 38)
        };

        var guide = new Label
        {
            Text = "Read this panel from top to bottom. The final ROI stage now shows the same refined sample box used by the manual color quantifier, MainForm result cards, and mask/ZGT pipeline.",
            ForeColor = TextMuted,
            Location = new Point(12, 82),
            Size = new Size(width - 24, 42)
        };

        card.Controls.AddRange(new Control[] { title, summary, guide });
        _previewPanel.Controls.Add(card);
    }

    private void AddFlowArrow(string previousTitle, string nextTitle)
    {
        int width = GetFlowCardWidth();
        var arrow = new Label
        {
            Text = "↓",
            Width = width,
            Height = 26,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Accent,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            Margin = new Padding(7, 0, 7, 0),
            BackColor = Bg
        };
        _previewPanel.Controls.Add(arrow);
    }

    private void AddPipelineStageCard(PipelineDebugStage stage)
    {
        int width = GetFlowCardWidth();
        int imageCount = Math.Max(1, stage.ImagePaths.Count);
        int columns = Math.Max(1, (width - 42) / 190);
        int rows = (int)Math.Ceiling(imageCount / (double)columns);
        int imageAreaHeight = stage.ImagePaths.Count == 0 ? 45 : rows * 292;
        int textHeight = stage.RelatedSteps.Count > 0 ? 142 : 118;

        var card = new Panel
        {
            Width = width,
            Height = textHeight + imageAreaHeight + 22,
            BackColor = Card,
            Margin = new Padding(7),
            Padding = new Padding(12)
        };
        card.Paint += PaintCardBorder;

        var title = new Label
        {
            Text = stage.Title,
            ForeColor = TextMain,
            Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
            Location = new Point(12, 10),
            Size = new Size(width - 24, 24)
        };

        var purpose = new Label
        {
            Text = "Purpose: " + stage.Purpose,
            ForeColor = TextMuted,
            Location = new Point(12, 38),
            Size = new Size(width - 24, 40)
        };

        var tune = new Label
        {
            Text = "Tune if: " + stage.TuneWhen,
            ForeColor = Color.FromArgb(252, 211, 77),
            Location = new Point(12, 78),
            Size = new Size(width - 24, 34)
        };

        var targets = new Label
        {
            Text = "Fine-tune targets: " + stage.FineTuneTargets,
            ForeColor = TextMuted,
            Location = new Point(12, 112),
            Size = new Size(width - 24, 22)
        };

        int imageTop = 140;
        card.Controls.AddRange(new Control[] { title, purpose, tune, targets });

        if (stage.RelatedSteps.Count > 0)
        {
            var stepSummary = new Label
            {
                Text = BuildRelatedStepSummary(stage.RelatedSteps),
                ForeColor = Color.FromArgb(186, 230, 253),
                Location = new Point(12, 136),
                Size = new Size(width - 24, 38)
            };
            card.Controls.Add(stepSummary);
            imageTop = 180;
        }

        var imagesPanel = new FlowLayoutPanel
        {
            Location = new Point(12, imageTop),
            Size = new Size(width - 24, card.Height - imageTop - 12),
            BackColor = Color.Transparent,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = false
        };

        if (stage.ImagePaths.Count == 0)
        {
            var none = new Label
            {
                Text = "No image was saved for this stage in this run. Check the candidate score table or enable/save debug overlays if needed.",
                ForeColor = TextMuted,
                AutoSize = false,
                Size = new Size(width - 44, 34),
                TextAlign = ContentAlignment.MiddleLeft
            };
            imagesPanel.Controls.Add(none);
        }
        else
        {
            foreach (string imagePath in stage.ImagePaths)
                AddImageCard(imagesPanel, MakeReadableDebugTitle(imagePath), imagePath, compact: true);
        }

        card.Controls.Add(imagesPanel);
        _previewPanel.Controls.Add(card);
    }

    private string BuildRelatedStepSummary(List<SamDetectionStep> steps)
    {
        var parts = new List<string>();
        foreach (SamDetectionStep step in steps.OrderBy(s => s.Index))
        {
            string score = string.Empty;
            if (step.Candidates.Count > 0)
            {
                SamDetectionCandidateSnapshot best = step.Candidates
                    .OrderByDescending(c => c.Score)
                    .First();
                score = $", best={best.CandidateId} score={best.Score:F3}";
            }

            parts.Add($"S{step.Index}: {step.Name} ({step.Candidates.Count} candidate(s){score})");
        }

        return string.Join("   |   ", parts);
    }

    private int GetFlowCardWidth()
    {
        int available = _previewPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 24;
        return Math.Max(520, available);
    }

    private static string MakeReadableDebugTitle(string imagePath)
    {
        string name = Path.GetFileNameWithoutExtension(imagePath);
        int idx = name.IndexOf('_');
        if (idx >= 0 && idx + 1 < name.Length)
        {
            // Keep the numeric debug suffix and remove the long sample prefix where possible.
            int debugIdx = name.LastIndexOf("_0", StringComparison.OrdinalIgnoreCase);
            if (debugIdx >= 0 && debugIdx + 1 < name.Length)
                name = name[(debugIdx + 1)..];
        }

        return name
            .Replace("_", " ")
            .Replace("threshold", "threshold mask", StringComparison.OrdinalIgnoreCase)
            .Replace("cleaned", "cleaned mask", StringComparison.OrdinalIgnoreCase)
            .Replace("candidates", "candidate overlay", StringComparison.OrdinalIgnoreCase)
            .Replace("chosen sample", "chosen/refined sample", StringComparison.OrdinalIgnoreCase)
            .Replace("final shared roi overlay", "final shared ROI overlay", StringComparison.OrdinalIgnoreCase)
            .Replace("sample plus tsv", "sample + TSV overlay", StringComparison.OrdinalIgnoreCase)
            .Replace("sample area mask", "sample area mask", StringComparison.OrdinalIgnoreCase)
            .Replace("structural fallback", "structural fallback", StringComparison.OrdinalIgnoreCase)
            .Replace("ml fallback", "template fallback", StringComparison.OrdinalIgnoreCase);
    }

    private void AddImageCard(string title, string imagePath)
    {
        AddImageCard(_previewPanel, title, imagePath, compact: false);
    }

    private void AddImageCard(Control parent, string title, string imagePath, bool compact)
    {
        if (!File.Exists(imagePath)) return;

        int w = compact ? 178 : 225;
        int h = compact ? 276 : 390;
        int picW = compact ? 162 : 205;
        int picH = compact ? 186 : 290;
        int btnTop = compact ? 238 : 346;

        var card = new Panel
        {
            Width = w,
            Height = h,
            BackColor = compact ? Color.FromArgb(24, 32, 46) : Card,
            Margin = new Padding(6),
            Padding = new Padding(8)
        };
        card.Paint += PaintCardBorder;

        var lbl = new Label
        {
            Text = title,
            ForeColor = TextMain,
            Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
            Location = new Point(8, 8),
            Size = new Size(picW, 36)
        };

        var pic = new PictureBox
        {
            Location = new Point(8, 48),
            Size = new Size(picW, picH),
            BackColor = Color.FromArgb(10, 15, 25),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        pic.Image = LoadPreviewBitmap(imagePath, pic.Width, pic.Height);
        pic.DoubleClick += (_, _) => OpenFile(imagePath);

        var open = new Button
        {
            Text = "Open",
            Location = new Point(8, btnTop),
            Size = new Size(picW, 28)
        };
        StyleSecondary(open);
        open.Click += (_, _) => OpenFile(imagePath);

        card.Controls.AddRange(new Control[] { lbl, pic, open });
        parent.Controls.Add(card);
    }

    private void ExportPackages(List<DetectorTestItem> items, bool failedOnly)
    {
        if (items.Count == 0)
        {
            string msg = failedOnly
                ? "No failed/low-confidence results are available to export."
                : "No checked or selected rows are available to export.";
            MessageBox.Show(this, msg, "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Export detector test diagnostics package",
            Filter = "ZIP package (*.zip)|*.zip",
            FileName = $"SampleDetectorTest_{DateTime.Now:yyyyMMdd_HHmmss}.zip",
            AddExtension = true,
            DefaultExt = "zip"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        string staging = Path.Combine(Path.GetTempPath(), "RFGAN_DetectorTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(staging);
            var manifest = new List<object>();

            foreach (DetectorTestItem item in items)
            {
                string sampleDirName = MakeSafeName(Path.GetFileNameWithoutExtension(item.FilePath));
                string sampleDir = Path.Combine(staging, sampleDirName);
                string imagesDir = Path.Combine(sampleDir, "images");
                string debugDir = Path.Combine(sampleDir, "debug_steps");
                Directory.CreateDirectory(imagesDir);
                Directory.CreateDirectory(debugDir);

                string inputRelative = CopyIfExists(item.FilePath, imagesDir, "input_image");
                var copiedDebug = new List<string>();
                if (!string.IsNullOrWhiteSpace(item.DebugDir) && Directory.Exists(item.DebugDir))
                {
                    foreach (string file in Directory.GetFiles(item.DebugDir, "*.*", SearchOption.AllDirectories))
                    {
                        string relative = Path.GetRelativePath(item.DebugDir, file);
                        string dest = Path.Combine(debugDir, relative);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        File.Copy(file, dest, overwrite: true);
                        copiedDebug.Add(Path.Combine(sampleDirName, "debug_steps", relative).Replace('\\', '/'));
                    }
                }

                var metadata = BuildItemMetadata(item, inputRelative, copiedDebug.ToArray());
                var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(Path.Combine(sampleDir, "metadata.json"), JsonSerializer.Serialize(metadata, jsonOptions));
                manifest.Add(metadata);
            }

            File.WriteAllText(Path.Combine(staging, "manifest.json"), JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(Path.Combine(staging, "README_FOR_CHATGPT.txt"), BuildPackageReadme());

            if (File.Exists(dialog.FileName))
                File.Delete(dialog.FileName);
            ZipFile.CreateFromDirectory(staging, dialog.FileName, CompressionLevel.Optimal, includeBaseDirectory: false);

            MessageBox.Show(this, $"Exported {items.Count} diagnostic package item(s).", "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
            AppendLog("Exported package: " + dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export diagnostics:\n" + ex.Message, "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLog("Export failed: " + ex);
        }
        finally
        {
            try
            {
                if (Directory.Exists(staging))
                    Directory.Delete(staging, recursive: true);
            }
            catch { }
        }
    }

    private object BuildItemMetadata(DetectorTestItem item, string inputRelative, string[] debugFiles)
    {
        SamDetectionResult? r = item.Result;
        return new
        {
            exportedAt = DateTime.Now.ToString("O"),
            fileName = item.FileName,
            sourcePath = item.FilePath,
            inputFile = inputRelative,
            status = item.Status,
            confidence = r?.Confidence,
            confidenceLevel = r?.ConfidenceLevel,
            success = r?.Success,
            failureReason = r?.FailureReason,
            usedFallbackDetector = r?.UsedFallbackDetector,
            sampleRect = r is null ? null : RectToMetadata(r.SampleRect),
            tsvRect = r?.TsvRect is null ? null : RectToMetadata(r.TsvRect.Value),
            sampleMaskAreaPixels = r?.SampleMaskAreaPixels,
            samplePolygon = r?.SamplePolygon.Select(p => new { x = p.X, y = p.Y }).ToArray(),
            warnings = r?.Warnings.ToArray() ?? Array.Empty<string>(),
            debugFiles
        };
    }

    private static object RectToMetadata(OpenCvSharp.Rect rect)
    {
        return new
        {
            x = rect.X,
            y = rect.Y,
            width = rect.Width,
            height = rect.Height,
            right = rect.Right,
            bottom = rect.Bottom,
            area = rect.Width * rect.Height
        };
    }

    private List<DetectorTestItem> GetCheckedOrSelectedItems()
    {
        _grid.EndEdit();
        var checkedItems = _items.Where(x => x.Selected).ToList();
        if (checkedItems.Count > 0)
            return checkedItems;

        return _grid.SelectedRows.Cast<DataGridViewRow>()
            .Where(r => r.Index >= 0 && r.Index < _items.Count)
            .Select(r => _items[r.Index])
            .Distinct()
            .ToList();
    }

    private List<DetectorTestItem> GetFailedOrLowConfidenceItems()
    {
        return _items
            .Where(x => x.Result is not null &&
                        (!x.Result.Success ||
                         x.Result.ConfidenceLevel.Equals("Low", StringComparison.OrdinalIgnoreCase) ||
                         x.Result.UsedFallbackDetector))
            .ToList();
    }

    private DetectorTestItem? GetCurrentItem()
    {
        // DataGridView can fire SelectionChanged while DataSource is being reset.
        // During that transient state CurrentRow.DataBoundItem can ask the CurrencyManager
        // for an index that no longer exists, causing IndexOutOfRangeException.
        // Use row indices with explicit bounds checks instead of directly trusting DataBoundItem.
        if (_items.Count == 0 || _grid.Rows.Count == 0)
            return null;

        int rowIndex = _grid.CurrentRow?.Index ?? -1;
        if (rowIndex >= 0 && rowIndex < _items.Count)
            return _items[rowIndex];

        foreach (DataGridViewRow row in _grid.SelectedRows)
        {
            if (row.Index >= 0 && row.Index < _items.Count)
                return _items[row.Index];
        }

        return null;
    }

    private void OpenDebugRoot()
    {
        if (string.IsNullOrWhiteSpace(_debugRoot) || !Directory.Exists(_debugRoot))
        {
            string folder = _txtFolder.Text.Trim();
            if (!Directory.Exists(folder)) return;
            _debugRoot = Path.Combine(folder, "_DetectorTestDebug");
            Directory.CreateDirectory(_debugRoot);
        }
        OpenFile(_debugRoot);
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _items.Count) return;
        var item = _items[e.RowIndex];
        if (item.Result is null) return;

        if (!item.Result.Success)
        {
            _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(80, 30, 34);
            _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.White;
        }
        else if (item.Result.UsedFallbackDetector || item.Result.ConfidenceLevel.Equals("Low", StringComparison.OrdinalIgnoreCase))
        {
            _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(78, 55, 20);
            _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.White;
        }
        else
        {
            _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(18, 63, 42);
            _grid.Rows[e.RowIndex].DefaultCellStyle.ForeColor = TextMain;
        }
    }

    private void ClearPreviewImages()
    {
        foreach (Control control in _previewPanel.Controls)
            DisposeControlImages(control);
        _previewPanel.Controls.Clear();
    }

    private static void DisposeControlImages(Control control)
    {
        if (control is PictureBox pb)
        {
            var img = pb.Image;
            pb.Image = null;
            img?.Dispose();
        }
        foreach (Control child in control.Controls)
            DisposeControlImages(child);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("SampleDetectorTestForm", "Form closed. CloseReason={CloseReason}, Folder={Folder}, ItemCount={ItemCount}, DebugRoot={DebugRoot}",
            e.CloseReason, _txtFolder.Text, _items.Count, _debugRoot ?? "(none)");
        ClearPreviewImages();
        DisposeCalibrationResources();
        DisposeEmbeddedCvStudioForms();
        base.OnFormClosed(e);
    }

    private static bool IsImageFile(string path)
    {
        string ext = Path.GetExtension(path);
        return ImageExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase);
    }

    private static Image LoadPreviewBitmap(string path, int maxW, int maxH)
    {
        using var original = Image.FromFile(path);
        double scale = Math.Min(maxW / (double)original.Width, maxH / (double)original.Height);
        scale = Math.Min(1.0, Math.Max(0.05, scale));
        int w = Math.Max(1, (int)Math.Round(original.Width * scale));
        int h = Math.Max(1, (int)Math.Round(original.Height * scale));
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Black);
        g.DrawImage(original, 0, 0, w, h);
        return bmp;
    }

    private static string CopyIfExists(string? sourcePath, string destinationDirectory, string preferredNameWithoutExtension)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            return string.Empty;

        string ext = Path.GetExtension(sourcePath);
        string destination = Path.Combine(destinationDirectory, preferredNameWithoutExtension + ext);
        File.Copy(sourcePath, destination, overwrite: true);
        return Path.Combine(Path.GetFileName(Path.GetDirectoryName(destinationDirectory) ?? string.Empty), Path.GetFileName(destinationDirectory), Path.GetFileName(destination)).Replace('\\', '/');
    }

    private static string BuildPackageReadme()
    {
        return
            "RF GaN CV Studio Package" + Environment.NewLine +
            "==========================================" + Environment.NewLine + Environment.NewLine +
            "This package was exported from the standalone detector test form." + Environment.NewLine +
            "It is intended for reviewing and modifying the CV sample detection algorithm." + Environment.NewLine + Environment.NewLine +
            "Contents:" + Environment.NewLine +
            "- manifest.json: summary of all exported test items" + Environment.NewLine +
            "- <sample>/images/input_image.*: source image used by the detector" + Environment.NewLine +
            "- <sample>/debug_steps/*.png: threshold, cleaned mask, candidates, fallback overlays and final TSV/sample overlay" + Environment.NewLine +
            "- <sample>/metadata.json: confidence, warnings, failure reason, sample rectangle and TSV rectangle" + Environment.NewLine + Environment.NewLine +
            "Upload this ZIP when asking an LLM or engineer to diagnose CV failures." + Environment.NewLine;
    }

    private void AppendLog(string message)
    {
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        AppLogger.Info("SampleDetectorTestForm", message);
    }

    private static Label MakeLabel(string text, Point location, Size size)
    {
        return new Label
        {
            Text = text,
            Location = location,
            Size = size,
            ForeColor = TextMuted,
            BackColor = Color.Transparent
        };
    }

    private static void PaintCardBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control c) return;
        using var pen = new Pen(Border, 1);
        e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
    }

    private static void StylePrimary(Button button)
    {
        button.BackColor = AccentDark;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Accent;
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleSecondary(Button button)
    {
        button.BackColor = CardAlt;
        button.ForeColor = TextMain;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Border;
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleTextBox(TextBox textBox)
    {
        textBox.BackColor = Color.FromArgb(15, 23, 42);
        textBox.ForeColor = TextMain;
        textBox.BorderStyle = BorderStyle.FixedSingle;
    }

    private static void StyleCombo(ComboBox combo)
    {
        combo.BackColor = Color.FromArgb(15, 23, 42);
        combo.ForeColor = TextMain;
        combo.FlatStyle = FlatStyle.Flat;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
    }

    private static string MakeSafeName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "sample" : value.Replace(' ', '_');
    }

    private static void OpenFile(string path)
    {
        try { Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true }); }
        catch { }
    }
}
