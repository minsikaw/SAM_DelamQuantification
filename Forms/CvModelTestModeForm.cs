using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class CvModelTestModeForm : Form
{
    private sealed class PresetChoice
    {
        public string DisplayName { get; init; } = string.Empty;
        public UnifiedSampleDetectionPreset? Preset { get; init; }
        public override string ToString() => DisplayName;
    }

    private readonly List<OpenCvSharp.Point> _manualPolygon = new();
    private readonly List<CvBenchmarkScoreRow> _scoreRows = new();

    private Bitmap? _loadedBitmap;
    private string _loadedImagePath = string.Empty;
    private bool _drawingReference;
    private CvBenchmarkReference? _reference;
    private SamDetectionResult? _lastResult;
    private string _debugRoot = string.Empty;
    private string? _selectedCandidateId;
    private int? _selectedStep;

    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color Header = Color.FromArgb(11, 18, 32);
    private static readonly Color Panel = Color.FromArgb(31, 41, 55);
    private static readonly Color PanelAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color Border = Color.FromArgb(55, 65, 81);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color Accent = Color.FromArgb(34, 211, 238);
    private static readonly Color AccentDark = Color.FromArgb(8, 145, 178);
    private static readonly Color Yellow = Color.FromArgb(250, 204, 21);
    private static readonly Color Red = Color.FromArgb(248, 113, 113);
    private static readonly Color Green = Color.FromArgb(74, 222, 128);

    public CvModelTestModeForm(string? initialImagePath = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeComponent();
        AppLogger.Info("CvModelTestModeForm", "Constructed. InitialImage={InitialImage}, DefaultSampleType={SampleType}",
            initialImagePath ?? "(none)", defaultSampleType);
        ApplyTheme();
        ConfigureGrid();

        cboSampleType.DataSource = Enum.GetValues(typeof(SampleType));
        cboSampleType.SelectedItem = defaultSampleType;
        ReloadPresetChoices();

        if (!string.IsNullOrWhiteSpace(initialImagePath) && File.Exists(initialImagePath))
            LoadImage(initialImagePath);
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("CvModelTestModeForm", "Form loaded. LoadedImage={LoadedImage}, ManualReferencePoints={PointCount}",
            string.IsNullOrWhiteSpace(_loadedImagePath) ? "(none)" : _loadedImagePath, _manualPolygon.Count);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Form closed. CloseReason={CloseReason}, LoadedImage={LoadedImage}, DebugRoot={DebugRoot}",
            e.CloseReason, string.IsNullOrWhiteSpace(_loadedImagePath) ? "(none)" : _loadedImagePath, string.IsNullOrWhiteSpace(_debugRoot) ? "(none)" : _debugRoot);
        base.OnFormClosed(e);
    }

    private void ApplyTheme()
    {
        BackColor = Bg;
        ForeColor = TextMain;
        headerPanel.BackColor = Header;
        controlPanel.BackColor = Panel;
        imageHostPanel.BackColor = Bg;
        picImage.BackColor = Color.FromArgb(10, 15, 25);
        scorePlotPanel.BackColor = Color.FromArgb(10, 15, 25);
        lblTitle.ForeColor = TextMain;
        lblSubtitle.ForeColor = TextMuted;
        lblStatus.ForeColor = TextMuted;
        lblHint.ForeColor = TextMuted;

        StyleTextBox(txtImagePath);
        StyleTextBox(txtReferenceInfo);
        StyleTextBox(txtLog);
        StyleCombo(cboSampleType);
        StyleCombo(cboPreset);
        StyleSecondary(btnBrowseImage);
        StyleSecondary(btnDrawReference);
        StyleSecondary(btnFinishPolygon);
        StyleSecondary(btnClearPolygon);
        StyleSecondary(btnCvModelManager);
        btnCvModelManager.Visible = false; // CV Model Manager is now a first-class CV Studio tab.
        StylePrimary(btnRunTest);
        chkUseReferenceAsDetectorPrior.ForeColor = TextMuted;
        chkUseReferenceAsDetectorPrior.BackColor = Color.Transparent;
    }

    private void ConfigureGrid()
    {
        gridScores.AutoGenerateColumns = false;
        gridScores.BackgroundColor = Panel;
        gridScores.BorderStyle = BorderStyle.None;
        gridScores.GridColor = Border;
        gridScores.EnableHeadersVisualStyles = false;
        gridScores.ColumnHeadersDefaultCellStyle.BackColor = Header;
        gridScores.ColumnHeadersDefaultCellStyle.ForeColor = TextMain;
        gridScores.DefaultCellStyle.BackColor = Color.FromArgb(24, 32, 46);
        gridScores.DefaultCellStyle.ForeColor = TextMain;
        gridScores.DefaultCellStyle.SelectionBackColor = AccentDark;
        gridScores.DefaultCellStyle.SelectionForeColor = Color.White;
        gridScores.Columns.Clear();

        AddTextColumn(nameof(CvBenchmarkScoreRow.Step), "Step", 54);
        AddTextColumn(nameof(CvBenchmarkScoreRow.Stage), "Stage", 165);
        AddTextColumn(nameof(CvBenchmarkScoreRow.CandidateId), "Candidate", 82);
        AddTextColumn(nameof(CvBenchmarkScoreRow.Rank), "Rank", 52);
        AddTextColumn(nameof(CvBenchmarkScoreRow.NormalizedScore), "Norm. score", 90, "F1");
        AddTextColumn(nameof(CvBenchmarkScoreRow.IouScore), "IoU %", 72, "F1");
        AddTextColumn(nameof(CvBenchmarkScoreRow.SizeScore), "Size %", 72, "F1");
        AddTextColumn(nameof(CvBenchmarkScoreRow.AspectScore), "Aspect %", 78, "F1");
        AddTextColumn(nameof(CvBenchmarkScoreRow.CenterScore), "Center %", 78, "F1");
        AddTextColumn(nameof(CvBenchmarkScoreRow.Status), "Status", 110);
        AddTextColumn(nameof(CvBenchmarkScoreRow.Source), "Source", 145);
        AddTextColumn(nameof(CvBenchmarkScoreRow.Rect), "Rect X,Y,W,H", 120);
        AddTextColumn(nameof(CvBenchmarkScoreRow.Notes), "Notes", 240);
    }

    private void AddTextColumn(string propertyName, string headerText, int width, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = headerText,
            Width = width,
            ReadOnly = true
        };
        if (!string.IsNullOrWhiteSpace(format))
            column.DefaultCellStyle.Format = format;
        gridScores.Columns.Add(column);
    }

    private void BtnBrowseImage_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Browse image clicked. CurrentImage={CurrentImage}", txtImagePath.Text);
        using var dialog = new OpenFileDialog
        {
            Title = "Select one SAM C-scan image for CV model testing",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files (*.*)|*.*"
        };

        if (!string.IsNullOrWhiteSpace(txtImagePath.Text) && File.Exists(txtImagePath.Text))
            dialog.InitialDirectory = Path.GetDirectoryName(txtImagePath.Text);

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            AppLogger.Info("CvModelTestModeForm", "Image selected. Path={ImagePath}", dialog.FileName);
            LoadImage(dialog.FileName);
        }
        else
        {
            AppLogger.Info("CvModelTestModeForm", "Image selection cancelled");
        }
    }

    private void LoadImage(string path)
    {
        try
        {
            DisposeImages();
            _loadedBitmap = new Bitmap(path);
            _loadedImagePath = path;
            txtImagePath.Text = path;
            picImage.Image = _loadedBitmap;
            _manualPolygon.Clear();
            _drawingReference = false;
            _lastResult = null;
            _scoreRows.Clear();
            gridScores.DataSource = null;
            _selectedCandidateId = null;
            _selectedStep = null;
            AppendLog("Loaded image: " + path);
            lblStatus.Text = $"Loaded {Path.GetFileName(path)} ({_loadedBitmap.Width} × {_loadedBitmap.Height}). Select a preset reference or draw a polygon.";
            UpdateReferenceFromPresetOrManual();
            picImage.Invalidate();
            scorePlotPanel.Invalidate();
        }
        catch (Exception ex)
        {
            AppLogger.Error("CvModelTestModeForm", ex, "Could not load image. Path={ImagePath}", path);
            MessageBox.Show(this, "Could not load image:\n" + ex.Message, "Load image", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CboSampleType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Sample type selected. SampleType={SampleType}", cboSampleType.SelectedItem);
        ReloadPresetChoices();
        UpdateReferenceFromPresetOrManual();
    }

    private void ReloadPresetChoices()
    {
        if (cboSampleType.SelectedItem is not SampleType sampleType)
            sampleType = SampleType.RfGanWithTsv;

        var choices = new List<PresetChoice>();
        List<UnifiedSampleDetectionPreset> presets = UnifiedSampleDetectionPresetStore.LoadAll()
            .Where(p => p.ParsedSampleType == sampleType || p.IsBuiltIn)
            .ToList();
        if (presets.Count == 0)
        {
            choices.Add(new PresetChoice { DisplayName = "No preset available — draw manually" });
        }
        else
        {
            foreach (UnifiedSampleDetectionPreset preset in presets)
                choices.Add(new PresetChoice { DisplayName = preset.PresetName, Preset = preset });
        }

        cboPreset.DataSource = choices;
        string activeId = PresetManager.GetActivePresetSelection(sampleType);
        if (!string.IsNullOrWhiteSpace(activeId) && activeId != PresetManager.ActivePresetAuto && activeId != PresetManager.ActivePresetNone)
        {
            int idx = choices.FindIndex(c => c.Preset?.Id == activeId);
            if (idx >= 0)
                cboPreset.SelectedIndex = idx;
        }
    }

    private void CboPreset_SelectedIndexChanged(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Unified preset selected. Preset={Preset}", cboPreset.SelectedItem?.ToString() ?? "(none)");
        if (!_drawingReference)
            UpdateReferenceFromPresetOrManual();
    }

    private void UpdateReferenceFromPresetOrManual()
    {
        if (_loadedBitmap is null)
        {
            _reference = null;
            txtReferenceInfo.Text = "Load an image first.";
            return;
        }

        if (_manualPolygon.Count >= 3)
        {
            _reference = CvBenchmarkEvaluator.FromPolygon(_manualPolygon, _loadedBitmap.Width, _loadedBitmap.Height, "Manual reference polygon", "Manual drawing");
        }
        else if (cboPreset.SelectedItem is PresetChoice { Preset: not null } choice)
        {
            _reference = CvBenchmarkEvaluator.FromPreset(choice.Preset.ToLegacySamplePresetBridge(), _loadedBitmap.Width, _loadedBitmap.Height);
        }
        else
        {
            _reference = null;
        }

        UpdateReferenceInfo();
        picImage.Invalidate();
    }

    private void BtnDrawReference_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Draw reference clicked. LoadedImage={LoadedImage}", _loadedImagePath);
        if (_loadedBitmap is null)
        {
            MessageBox.Show(this, "Load an image first.", "Draw reference", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _manualPolygon.Clear();
        _drawingReference = true;
        _reference = null;
        lblStatus.Text = "Drawing reference: left-click polygon corners on the image. Right-click removes the last point. Double-click or press Finish polygon to close.";
        txtReferenceInfo.Text = "Manual drawing started. Click around the true sample boundary.";
        picImage.Invalidate();
    }

    private void BtnFinishPolygon_Click(object? sender, EventArgs e)
    {
        FinishManualPolygon();
    }

    private void BtnClearPolygon_Click(object? sender, EventArgs e)
    {
        _manualPolygon.Clear();
        _drawingReference = false;
        UpdateReferenceFromPresetOrManual();
        lblStatus.Text = "Manual polygon cleared. The selected preset is used if available.";
        picImage.Invalidate();
    }

    private void FinishManualPolygon()
    {
        if (_manualPolygon.Count < 3)
        {
            MessageBox.Show(this, "At least three points are required for a reference polygon.", "Finish polygon", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _drawingReference = false;
        UpdateReferenceFromPresetOrManual();
        lblStatus.Text = "Manual reference polygon accepted. Run the CV test to benchmark every detector step against it.";
    }

    private void PicImage_MouseClick(object? sender, MouseEventArgs e)
    {
        if (!_drawingReference || _loadedBitmap is null)
            return;

        if (e.Button == MouseButtons.Right)
        {
            if (_manualPolygon.Count > 0)
                _manualPolygon.RemoveAt(_manualPolygon.Count - 1);
            picImage.Invalidate();
            return;
        }

        if (e.Button != MouseButtons.Left)
            return;

        if (TryMapPictureBoxPointToImage(e.Location, out OpenCvSharp.Point imagePoint))
        {
            _manualPolygon.Add(imagePoint);
            lblStatus.Text = $"Manual reference: {_manualPolygon.Count} point(s). Double-click or press Finish polygon when done.";
            picImage.Invalidate();
        }
    }

    private void PicImage_MouseDoubleClick(object? sender, MouseEventArgs e)
    {
        if (_drawingReference)
            FinishManualPolygon();
    }

    private async void BtnRunTest_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "Run CV test clicked. LoadedImage={LoadedImage}, SampleType={SampleType}, Preset={Preset}",
            _loadedImagePath, cboSampleType.SelectedItem, cboPreset.SelectedItem?.ToString() ?? "(none)");
        await RunCvTestAsync();
    }

    private async Task RunCvTestAsync()
    {
        if (_loadedBitmap is null || string.IsNullOrWhiteSpace(_loadedImagePath) || !File.Exists(_loadedImagePath))
        {
            MessageBox.Show(this, "Select one image first.", "Run CV test", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        UpdateReferenceFromPresetOrManual();
        if (_reference is null || !_reference.IsValid)
        {
            MessageBox.Show(this, "No benchmark reference is available. Select a preset or draw a reference polygon first.", "Run CV test", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (cboSampleType.SelectedItem is not SampleType sampleType)
            sampleType = SampleType.RfGanWithTsv;

        btnRunTest.Enabled = false;
        _scoreRows.Clear();
        gridScores.DataSource = null;
        _lastResult = null;
        _selectedCandidateId = null;
        _selectedStep = null;
        txtLog.Clear();
        AppLogger.Info("CvModelTestModeForm", "Detection started. Image={ImagePath}", _loadedImagePath);
        AppendLog("CV test started.");
        AppendLog($"Benchmark: {_reference.Name} ({_reference.Source})");
        if ((cboPreset.SelectedItem as PresetChoice)?.Preset is UnifiedSampleDetectionPreset selectedPreset)
            AppendLog($"Active unified preset: {selectedPreset.PresetName}; threshold={selectedPreset.DetectionParameters.ThresholdMode}; CLAHE={selectedPreset.DetectionParameters.EnableClahe}");
        else
            AppendLog("No preset selected — using default detection parameters.");

        try
        {
            string baseName = MakeSafeName(Path.GetFileNameWithoutExtension(_loadedImagePath));
            string parent = Path.GetDirectoryName(_loadedImagePath) ?? Path.GetTempPath();
            _debugRoot = Path.Combine(parent, "_CvModelTestMode", DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + baseName);
            Directory.CreateDirectory(_debugRoot);
            Rect? referenceRect = _reference?.BoundingRect;

            UnifiedSampleDetectionPreset? activePreset = (cboPreset.SelectedItem as PresetChoice)?.Preset?.Clone();
            if (activePreset is not null && chkUseReferenceAsDetectorPrior.Checked && _reference is { IsValid: true })
            {
                Rect r = _reference.BoundingRect;
                activePreset.Geometry.OuterRoiPixels = new Rectangle(r.X, r.Y, r.Width, r.Height);
                activePreset.Geometry.ExpectedWidth = r.Width;
                activePreset.Geometry.ExpectedHeight = r.Height;
                activePreset.Geometry.WidthTolerance = Math.Max(1, (int)Math.Round(r.Width * Math.Clamp(activePreset.DetectionParameters.WidthTolerance, 0.02, 0.50)));
                activePreset.Geometry.HeightTolerance = Math.Max(1, (int)Math.Round(r.Height * Math.Clamp(activePreset.DetectionParameters.HeightTolerance, 0.02, 0.50)));
                activePreset.Geometry.ExpectedAspectRatio = r.Width / (double)Math.Max(1, r.Height);
            }

            SamDetectionResult result = await Task.Run(() =>
            {
                CvModelManifest activeModel = CvModelRegistry.Default.GetActiveModel(sampleType).Clone();
                if (activePreset is not null)
                {
                    SampleDetectionParameters effectiveParameters = UnifiedPresetGeometryHelper.BuildEffectiveDetectionParameters(activePreset);
                    activePreset.DetectionParameters = effectiveParameters.Clone();
                    activeModel.UnifiedPreset = activePreset.Clone();
                    activeModel.Parameters = effectiveParameters.Clone();
                    activeModel.DisplayName = $"{activePreset.PresetName} / {activeModel.DisplayName}";
                    activeModel.Metadata["cv_test_mode_preset"] = activePreset.PresetName;
                }

                var request = new SampleDetectionRequest
                {
                    ImagePath = _loadedImagePath,
                    SampleType = sampleType,
                    LockedModel = activeModel,
                    ManualReferenceRect = referenceRect,
                    SaveDiagnostics = true,
                    DiagnosticsOutputDir = _debugRoot,
                    DiagnosticsBaseName = baseName,
                    AllowLegacyFallback = false
                };

                return SampleDetectionService.Default.Detect(request);
            });

            _lastResult = result;
            _scoreRows.AddRange(CvBenchmarkEvaluator.Evaluate(result.Diagnostics, _reference));
            gridScores.DataSource = null;
            gridScores.DataSource = _scoreRows;

            if (_scoreRows.Count > 0)
            {
                var finalOrBest = _scoreRows
                    .OrderByDescending(r => IsImportantStatus(r.Status))
                    .ThenByDescending(r => r.Step)
                    .ThenByDescending(r => r.NormalizedScore)
                    .First();
                _selectedCandidateId = finalOrBest.CandidateId;
                _selectedStep = finalOrBest.Step;
            }

            AppLogger.Info("CvModelTestModeForm", "Detection completed. Success={Success}, Confidence={Confidence:0.000}, Level={Level}, DebugRoot={DebugRoot}",
                result.Success, result.Confidence, result.ConfidenceLevel, _debugRoot);
            AppendLog($"Detection success: {result.Success}, confidence={result.Confidence:F3}, level={result.ConfidenceLevel}");
            AppendLog($"CV model: {result.ModelId} {result.ModelVersion}; backend={result.ModelBackendType}; hash={result.ModelConfigHash}");
            if (!result.Success)
                AppendLog("Failure: " + result.FailureReason);
            foreach (string warning in result.Warnings)
                AppendLog("Warning: " + warning);

            var finalScore = _scoreRows
                .Where(r => r.Status.Contains("Final", StringComparison.OrdinalIgnoreCase) || r.Step == _scoreRows.Max(x => x.Step))
                .OrderByDescending(r => r.Step)
                .ThenByDescending(r => r.NormalizedScore)
                .FirstOrDefault();

            if (finalScore is not null)
                lblStatus.Text = $"CV test complete. Final/reference normalized score: {finalScore.NormalizedScore:F1}/100. Debug folder: {_debugRoot}";
            else
                lblStatus.Text = $"CV test complete, but no candidate polygons were recorded. Debug folder: {_debugRoot}";

            UpdateReferenceInfo();
            picImage.Invalidate();
            scorePlotPanel.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "CV test failed:\n" + ex.Message, "Run CV test", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLog("CV test failed: " + ex);
        }
        finally
        {
            btnRunTest.Enabled = true;
        }
    }

    private static SamDetectionResult BuildSamResultFromCalibration(DetectionCalibrationResult calibration, SampleType sampleType, string profileName, int imageWidth, int imageHeight)
    {
        var diagnostics = new SamDetectionDiagnostics
        {
            ProfileName = profileName,
            ImageWidth = Math.Max(0, imageWidth),
            ImageHeight = Math.Max(0, imageHeight)
        };

        AddCalibrationStep(diagnostics, 1, "Initial candidate", calibration.InitialCandidateRect, calibration.SelectedCandidateScore, "Initial", "Candidate selected by unified parameterized detector.");
        AddCalibrationStep(diagnostics, 2, "Projection refinement", calibration.ProjectionRect, calibration.StructuralConfidence, "Projection", "Projection-refined ROI from unified parameterized detector.");
        AddCalibrationStep(diagnostics, 3, "Edge snap", calibration.EdgeSnappedRect, calibration.StructuralConfidence, "Edge", "Edge-snapped ROI from unified parameterized detector.");
        AddCalibrationStep(diagnostics, 4, "Final ROI", calibration.FinalRect, calibration.StructuralConfidence, "Final", "Final ROI produced using active unified preset parameters.");

        return new SamDetectionResult
        {
            Success = calibration.Success,
            FailureReason = calibration.FailureReason,
            SampleRect = calibration.FinalRect,
            TsvRect = calibration.TsvRect,
            SamplePolygon = calibration.FinalPolygon,
            SampleMaskAreaPixels = calibration.MaskPixelCount,
            Confidence = calibration.StructuralConfidence,
            ConfidenceLevel = calibration.StructuralConfidence >= 0.75 ? "High" : calibration.StructuralConfidence >= 0.50 ? "Medium" : "Low",
            Warnings = calibration.Warnings.ToList(),
            UsedFallbackDetector = false,
            SampleType = sampleType,
            ProfileName = profileName,
            Diagnostics = diagnostics
        };
    }

    private static void AddCalibrationStep(SamDetectionDiagnostics diagnostics, int index, string name, Rect rect, double score, string status, string notes)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        diagnostics.Steps.Add(new SamDetectionStep
        {
            Index = index,
            Name = name,
            Description = notes,
            Candidates = new List<SamDetectionCandidateSnapshot>
            {
                new()
                {
                    CandidateId = $"U{index:000}",
                    Rank = 1,
                    Source = "Unified parameterized detector",
                    Status = status,
                    Score = score,
                    Rect = rect,
                    Polygon = CvBenchmarkEvaluator.RectToPolygon(rect),
                    Metrics = new Dictionary<string, double>
                    {
                        ["score"] = score,
                        ["width"] = rect.Width,
                        ["height"] = rect.Height
                    },
                    Notes = notes
                }
            }
        });
    }

    private static Mat ConvertToGray(Mat src)
    {
        if (src.Empty())
            return new Mat();

        var gray = new Mat();
        if (src.Channels() == 1)
        {
            src.CopyTo(gray);
        }
        else if (src.Channels() == 3)
        {
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);
        }
        else if (src.Channels() == 4)
        {
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGRA2GRAY);
        }
        else
        {
            using var normalized = new Mat();
            src.ConvertTo(normalized, MatType.CV_8UC1);
            normalized.CopyTo(gray);
        }

        return gray;
    }

    private void GridScores_SelectionChanged(object? sender, EventArgs e)
    {
        if (gridScores.CurrentRow?.DataBoundItem is CvBenchmarkScoreRow row)
        {
            _selectedCandidateId = row.CandidateId;
            _selectedStep = row.Step;
            picImage.Invalidate();
            scorePlotPanel.Invalidate();
        }
    }

    private void PicImage_Paint(object? sender, PaintEventArgs e)
    {
        if (_loadedBitmap is null)
            return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF imageRect = GetImageDisplayRectangle();

        if (_reference is { IsValid: true })
            DrawPolygon(e.Graphics, _reference.Polygon, imageRect, Yellow, 2.5f, fillAlpha: 24);

        if (_manualPolygon.Count > 0)
        {
            DrawPolygon(e.Graphics, _manualPolygon.ToArray(), imageRect, Red, 2f, fillAlpha: _drawingReference ? 12 : 0, close: !_drawingReference && _manualPolygon.Count >= 3);
            foreach (OpenCvSharp.Point p in _manualPolygon)
            {
                PointF screen = ImageToPictureBoxPoint(p, imageRect);
                using var brush = new SolidBrush(Red);
                e.Graphics.FillEllipse(brush, screen.X - 4, screen.Y - 4, 8, 8);
            }
        }

        OpenCvSharp.Point[] selectedPolygon = GetSelectedCandidatePolygon();
        if (selectedPolygon.Length >= 3)
            DrawPolygon(e.Graphics, selectedPolygon, imageRect, Accent, 3.0f, fillAlpha: 18);

        if (_lastResult is { Success: true, SamplePolygon.Length: >= 3 })
            DrawPolygon(e.Graphics, _lastResult.SamplePolygon, imageRect, Green, 2.0f, fillAlpha: 0);
    }

    private OpenCvSharp.Point[] GetSelectedCandidatePolygon()
    {
        if (_lastResult is null || string.IsNullOrWhiteSpace(_selectedCandidateId))
            return Array.Empty<OpenCvSharp.Point>();

        foreach (SamDetectionStep step in _lastResult.Diagnostics.Steps.OrderByDescending(s => s.Index))
        {
            if (_selectedStep.HasValue && step.Index != _selectedStep.Value)
                continue;

            SamDetectionCandidateSnapshot? match = step.Candidates.FirstOrDefault(c => c.CandidateId == _selectedCandidateId);
            if (match is not null)
                return match.Polygon.Length >= 3 ? match.Polygon : CvBenchmarkEvaluator.RectToPolygon(match.Rect);
        }

        foreach (SamDetectionStep step in _lastResult.Diagnostics.Steps.OrderByDescending(s => s.Index))
        {
            SamDetectionCandidateSnapshot? match = step.Candidates.FirstOrDefault(c => c.CandidateId == _selectedCandidateId);
            if (match is not null)
                return match.Polygon.Length >= 3 ? match.Polygon : CvBenchmarkEvaluator.RectToPolygon(match.Rect);
        }

        return Array.Empty<OpenCvSharp.Point>();
    }

    private void ScorePlotPanel_Paint(object? sender, PaintEventArgs e)
    {
        DrawNormalizedScorePlot(e.Graphics, scorePlotPanel.ClientRectangle);
    }

    private void DrawNormalizedScorePlot(Graphics g, Rectangle bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(10, 15, 25));

        using var axisPen = new Pen(Border, 1);
        using var gridPen = new Pen(Color.FromArgb(35, 45, 62), 1);
        using var textBrush = new SolidBrush(TextMuted);
        using var mainBrush = new SolidBrush(TextMain);
        using var font = new Font("Segoe UI", 8F);
        using var titleFont = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);

        if (_scoreRows.Count == 0)
        {
            g.DrawString("Run the CV test to see normalized benchmark score trends.", titleFont, mainBrush, new PointF(18, 18));
            return;
        }

        Rectangle plot = Rectangle.FromLTRB(bounds.Left + 62, bounds.Top + 32, bounds.Right - 28, bounds.Bottom - 54);
        if (plot.Width < 80 || plot.Height < 80)
            return;

        int minStep = _scoreRows.Min(p => p.Step);
        int maxStep = _scoreRows.Max(p => p.Step);
        double minScore = 0.0;
        double maxScore = 100.0;

        for (int i = 0; i <= 5; i++)
        {
            float y = plot.Bottom - i * plot.Height / 5f;
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            double score = minScore + i * (maxScore - minScore) / 5.0;
            g.DrawString(score.ToString("F0"), font, textBrush, new PointF(bounds.Left + 18, y - 8));
        }

        for (int step = minStep; step <= maxStep; step++)
        {
            float x = StepToX(step, minStep, maxStep, plot);
            g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
            g.DrawString(step.ToString(), font, textBrush, new PointF(x - 4, plot.Bottom + 6));
        }

        g.DrawRectangle(axisPen, plot);
        g.DrawString("Normalized candidate score trend (higher is better)", titleFont, mainBrush, new PointF(plot.Left, bounds.Top + 8));
        g.DrawString("step", font, textBrush, new PointF(plot.Right - 24, plot.Bottom + 28));
        g.DrawString("score / 100", font, textBrush, new PointF(bounds.Left + 8, plot.Top - 20));

        var grouped = _scoreRows
            .GroupBy(r => r.CandidateId)
            .OrderByDescending(gp => gp.Key == _selectedCandidateId || gp.Any(r => IsImportantStatus(r.Status)))
            .ThenByDescending(gp => gp.Max(r => r.NormalizedScore))
            .ToList();

        int colorIndex = 0;
        var legend = new List<(string Id, Color Color, bool Highlight)>();

        foreach (var group in grouped)
        {
            bool highlight = group.Key == _selectedCandidateId || group.Any(r => IsImportantStatus(r.Status));
            Color color = highlight ? Accent : PickPlotColor(colorIndex++);
            using var pen = new Pen(color, highlight ? 3f : 1.4f);
            using var brush = new SolidBrush(color);

            PointF? previous = null;
            foreach (CvBenchmarkScoreRow point in group.OrderBy(r => r.Step))
            {
                float x = StepToX(point.Step, minStep, maxStep, plot);
                float y = ScoreToY(point.NormalizedScore, minScore, maxScore, plot);
                var current = new PointF(x, y);
                if (previous.HasValue)
                    g.DrawLine(pen, previous.Value, current);
                float radius = highlight ? 4.5f : 3.0f;
                g.FillEllipse(brush, x - radius, y - radius, radius * 2, radius * 2);
                previous = current;
            }

            if (legend.Count < 12)
                legend.Add((group.Key, color, highlight));
        }

        DrawLegend(g, legend, plot, font);
    }

    private static float StepToX(int step, int minStep, int maxStep, Rectangle plot)
    {
        if (maxStep == minStep)
            return plot.Left + plot.Width / 2f;
        return plot.Left + (float)((step - minStep) / (double)(maxStep - minStep) * plot.Width);
    }

    private static float ScoreToY(double score, double minScore, double maxScore, Rectangle plot)
    {
        if (Math.Abs(maxScore - minScore) < 1e-9)
            return plot.Top + plot.Height / 2f;
        return plot.Bottom - (float)((score - minScore) / (maxScore - minScore) * plot.Height);
    }

    private static bool IsImportantStatus(string status)
    {
        return status.Contains("Selected", StringComparison.OrdinalIgnoreCase) ||
               status.Contains("Final", StringComparison.OrdinalIgnoreCase) ||
               status.Contains("fallback", StringComparison.OrdinalIgnoreCase);
    }

    private static Color PickPlotColor(int index)
    {
        Color[] colors =
        {
            Color.FromArgb(251, 146, 60),
            Color.FromArgb(167, 139, 250),
            Color.FromArgb(74, 222, 128),
            Color.FromArgb(96, 165, 250),
            Color.FromArgb(244, 114, 182),
            Color.FromArgb(250, 204, 21),
            Color.FromArgb(45, 212, 191),
            Color.FromArgb(248, 113, 113)
        };
        return colors[index % colors.Length];
    }

    private void DrawLegend(Graphics g, List<(string Id, Color Color, bool Highlight)> items, Rectangle plot, Font font)
    {
        if (items.Count == 0)
            return;

        int x = plot.Left + 8;
        int y = plot.Top + 8;
        using var bgBrush = new SolidBrush(Color.FromArgb(190, 10, 15, 25));
        using var borderPen = new Pen(Border, 1);
        var legendRect = new Rectangle(x - 6, y - 6, 160, Math.Min(22 + items.Count * 18, plot.Height - 12));
        g.FillRectangle(bgBrush, legendRect);
        g.DrawRectangle(borderPen, legendRect);

        for (int i = 0; i < items.Count && y + 14 < legendRect.Bottom; i++)
        {
            var item = items[i];
            using var brush = new SolidBrush(item.Color);
            using var textBrush = new SolidBrush(item.Highlight ? TextMain : TextMuted);
            g.FillEllipse(brush, x, y + 4, 8, 8);
            g.DrawString(item.Highlight ? item.Id + " *" : item.Id, font, textBrush, x + 14, y);
            y += 18;
        }
    }

    private void UpdateReferenceInfo()
    {
        var sb = new StringBuilder();
        if (_reference is null || !_reference.IsValid)
        {
            sb.AppendLine("No valid benchmark reference.");
            sb.AppendLine("Select a preset or draw a manual polygon around the true sample boundary.");
        }
        else
        {
            sb.AppendLine("Benchmark reference");
            sb.AppendLine("===================");
            sb.AppendLine($"Name: {_reference.Name}");
            sb.AppendLine($"Source: {_reference.Source}");
            sb.AppendLine($"Image size: {_reference.ImageWidth} × {_reference.ImageHeight}");
            sb.AppendLine($"Bounding rect: {_reference.BoundingRect.X}, {_reference.BoundingRect.Y}, {_reference.BoundingRect.Width}, {_reference.BoundingRect.Height}");
            sb.AppendLine($"Polygon points: {_reference.Polygon.Length}");
            sb.AppendLine($"Area pixels: {_reference.AreaPixels:F0}");
            sb.AppendLine($"Area fraction: {_reference.AreaFraction:P3}");
            sb.AppendLine($"Aspect ratio: {_reference.AspectRatio:F3}");
            sb.AppendLine($"Center: {_reference.Center.X:F1}, {_reference.Center.Y:F1}");
            sb.AppendLine();
            sb.AppendLine("Normalized score formula");
            sb.AppendLine("========================");
            sb.AppendLine("Score = 52% IoU + 18% size match + 15% aspect match + 15% center match");
            sb.AppendLine("Range: 0–100, higher is better.");
            sb.AppendLine("This score is benchmark-relative, so it is more meaningful across stages than the detector's internal raw score.");
        }

        if (_lastResult is not null)
        {
            sb.AppendLine();
            sb.AppendLine("Last detector result");
            sb.AppendLine("====================");
            sb.AppendLine($"Success: {_lastResult.Success}");
            sb.AppendLine($"Confidence: {_lastResult.Confidence:F3} ({_lastResult.ConfidenceLevel})");
            sb.AppendLine($"Used fallback: {_lastResult.UsedFallbackDetector}");
            sb.AppendLine($"Debug folder: {_debugRoot}");
            foreach (string warning in _lastResult.Warnings)
                sb.AppendLine("Warning: " + warning);
        }

        txtReferenceInfo.Text = sb.ToString();
    }

    private RectangleF GetImageDisplayRectangle()
    {
        if (_loadedBitmap is null)
            return RectangleF.Empty;

        float imageAspect = _loadedBitmap.Width / (float)_loadedBitmap.Height;
        float boxAspect = picImage.ClientSize.Width / (float)Math.Max(1, picImage.ClientSize.Height);
        int drawWidth;
        int drawHeight;
        int drawX;
        int drawY;

        if (imageAspect > boxAspect)
        {
            drawWidth = picImage.ClientSize.Width;
            drawHeight = (int)(drawWidth / imageAspect);
            drawX = 0;
            drawY = (picImage.ClientSize.Height - drawHeight) / 2;
        }
        else
        {
            drawHeight = picImage.ClientSize.Height;
            drawWidth = (int)(drawHeight * imageAspect);
            drawX = (picImage.ClientSize.Width - drawWidth) / 2;
            drawY = 0;
        }

        return new RectangleF(drawX, drawY, drawWidth, drawHeight);
    }

    private bool TryMapPictureBoxPointToImage(System.Drawing.Point mousePoint, out OpenCvSharp.Point imagePoint)
    {
        imagePoint = default;
        if (_loadedBitmap is null)
            return false;

        RectangleF rect = GetImageDisplayRectangle();
        if (!rect.Contains(mousePoint))
            return false;

        double nx = (mousePoint.X - rect.Left) / Math.Max(1.0, rect.Width);
        double ny = (mousePoint.Y - rect.Top) / Math.Max(1.0, rect.Height);
        int x = Math.Clamp((int)Math.Round(nx * (_loadedBitmap.Width - 1)), 0, _loadedBitmap.Width - 1);
        int y = Math.Clamp((int)Math.Round(ny * (_loadedBitmap.Height - 1)), 0, _loadedBitmap.Height - 1);
        imagePoint = new OpenCvSharp.Point(x, y);
        return true;
    }

    private PointF ImageToPictureBoxPoint(OpenCvSharp.Point p, RectangleF imageRect)
    {
        if (_loadedBitmap is null)
            return PointF.Empty;
        float x = imageRect.Left + (float)(p.X / (double)Math.Max(1, _loadedBitmap.Width - 1) * imageRect.Width);
        float y = imageRect.Top + (float)(p.Y / (double)Math.Max(1, _loadedBitmap.Height - 1) * imageRect.Height);
        return new PointF(x, y);
    }

    private void DrawPolygon(Graphics g, OpenCvSharp.Point[] polygon, RectangleF imageRect, Color color, float width, int fillAlpha, bool close = true)
    {
        if (_loadedBitmap is null || polygon.Length < 2)
            return;

        PointF[] pts = polygon.Select(p => ImageToPictureBoxPoint(p, imageRect)).ToArray();
        using var pen = new Pen(color, width);
        if (close && pts.Length >= 3)
        {
            if (fillAlpha > 0)
            {
                using var fill = new SolidBrush(Color.FromArgb(fillAlpha, color));
                g.FillPolygon(fill, pts);
            }
            g.DrawPolygon(pen, pts);
        }
        else
        {
            g.DrawLines(pen, pts);
        }
    }

    private void BtnCvModelManager_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("CvModelTestModeForm", "CV Model Manager opened. CurrentImage={CurrentImage}, SampleType={SampleType}", _loadedImagePath, cboSampleType.SelectedItem);
        SampleType sampleType = cboSampleType.SelectedItem is SampleType selected ? selected : SampleType.RfGanWithTsv;
        using var form = new CvModelManagerForm(_loadedImagePath, sampleType);
        form.ShowDialog(this);
        ReloadPresetChoices();
        AppendLog("CV Model Manager closed. Active model changes now apply to new detection runs.");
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
        button.BackColor = PanelAlt;
        button.ForeColor = TextMain;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Border;
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleTextBox(TextBox textBox)
    {
        textBox.BackColor = Color.FromArgb(10, 15, 25);
        textBox.ForeColor = TextMain;
        textBox.BorderStyle = BorderStyle.FixedSingle;
    }

    private static void StyleCombo(ComboBox combo)
    {
        combo.BackColor = Color.FromArgb(10, 15, 25);
        combo.ForeColor = TextMain;
        combo.FlatStyle = FlatStyle.Flat;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
    }

    private void AppendLog(string message)
    {
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        AppLogger.Info("CvModelTestModeForm", message);
    }

    private static string MakeSafeName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "sample" : value.Replace(' ', '_');
    }

    private void DisposeImages()
    {
        if (picImage != null)
            picImage.Image = null;
        _loadedBitmap?.Dispose();
        _loadedBitmap = null;
    }
}
