using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using DrawingRect = System.Drawing.Rectangle;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectionReviewForm : Form
{
    private readonly List<SampleEntry> _samples;
    private readonly SampleType _sampleType;
    private readonly string? _projectRoot;
    private readonly RoiCorrectionStore? _store;
    private readonly Dictionary<string, CompositeRenderResult> _resultsByPosition;
    private readonly Dictionary<string, SampleDetectionCardControl> _cardsByPosition = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RoiDetectionRecord> _recordsByPosition = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RoiConfidenceBreakdown> _confidenceByPosition = new(StringComparer.OrdinalIgnoreCase);
    private RoiBatchStatistics? _batchStats;
    private bool _metricsBuildStarted;
    private SampleEntry? _selectedSample;
    private SampleRoiCorrection? _selectedCorrection;
    private SamDetectionResult? _selectedAutoDetection;
    private DrawingRect _selectedAutoRect = DrawingRect.Empty;
    private DrawingRect _selectedActiveRect = DrawingRect.Empty;
    private DrawingRect _selectedTsvRect = DrawingRect.Empty;
    private Size _previewImageNativeSize = Size.Empty;

    private static readonly Color UiBg = Color.FromArgb(15, 23, 42);
    private static readonly Color UiPanel = Color.FromArgb(17, 24, 39);
    private static readonly Color UiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiSuccess = Color.FromArgb(34, 197, 94);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);
    private static readonly Color UiDanger = Color.FromArgb(239, 68, 68);
    private static readonly Color UiInfo = Color.FromArgb(34, 211, 238);

    public bool RoiStateChanged { get; private set; }

    public SampleDetectionReviewForm(IEnumerable<SampleEntry> samples, SampleType sampleType, string? projectRoot, IEnumerable<CompositeRenderResult>? renderResults = null)
    {
        _samples = samples?.OrderBy(s => s.Position, SamplePositionComparer.Instance).ToList() ?? new List<SampleEntry>();
        _sampleType = sampleType;
        _projectRoot = projectRoot;
        if (!string.IsNullOrWhiteSpace(projectRoot) && Directory.Exists(projectRoot))
            _store = new RoiCorrectionStore(projectRoot);

        _resultsByPosition = (renderResults ?? Enumerable.Empty<CompositeRenderResult>())
            .GroupBy(r => NormalizePositionFromResultName(r.SampleName), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

        InitializeComponent();
        AppLogger.Info("SampleDetectionReviewForm", "Constructed. SampleCount={SampleCount}, SampleType={SampleType}, ProjectRoot={ProjectRoot}",
            _samples.Count, _sampleType, _projectRoot ?? "(none)");
        ConfigureAfterDesigner();
        PopulateCards();

        if (_samples.Count > 0)
            SelectSample(_samples[0]);
    }

    private sealed class SamplePositionComparer : IComparer<string?>
    {
        public static readonly SamplePositionComparer Instance = new();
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
            var m = System.Text.RegularExpressions.Regex.Match(value, @"X\s*(\d+)\s*Y\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!m.Success)
                return (int.MaxValue, int.MaxValue);
            return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("SampleDetectionReviewForm", "Form loaded. SampleCount={SampleCount}, ProjectRoot={ProjectRoot}", _samples.Count, _projectRoot ?? "(none)");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("SampleDetectionReviewForm", "Form closed. CloseReason={CloseReason}, RoiStateChanged={RoiStateChanged}", e.CloseReason, RoiStateChanged);
        base.OnFormClosed(e);
    }

    private void ConfigureAfterDesigner()
    {
        btnOpenRoiReview.Click += (_, _) => OpenRoiReviewForSelected();
        btnAcceptAuto.Click += (_, _) => AcceptAutoForSelected();
        btnResetManual.Click += (_, _) => ResetManualForSelected();
        btnEditCvParameters.Click += (_, _) => OpenCvParameterTestForSelected();
        btnClose.Click += (_, _) => Close();
        chkShowAreaOutliersOnly.CheckedChanged += (_, _) => ApplyAreaOutlierFilter();
        picPreview.Paint += PicPreview_Paint;
        picAreaDistribution.Paint += PicAreaDistribution_Paint;
        Shown += async (_, _) => await BuildDetectionMetricsAsync();
        ApplyButtonStyle(btnOpenRoiReview, primary: true);
        ApplyButtonStyle(btnAcceptAuto, primary: false);
        ApplyButtonStyle(btnResetManual, primary: false);
        ApplyButtonStyle(btnEditCvParameters, primary: false);
        ApplyButtonStyle(btnClose, primary: false);
    }

    private static void ApplyButtonStyle(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? UiInfo : Color.FromArgb(55, 65, 81);
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = primary ? Color.FromArgb(8, 145, 178) : UiCard;
        button.ForeColor = UiText;
        button.UseVisualStyleBackColor = false;
    }

    private void PopulateCards()
    {
        flowCards.SuspendLayout();
        try
        {
            foreach (Control old in flowCards.Controls)
                old.Dispose();
            flowCards.Controls.Clear();
            _cardsByPosition.Clear();

            foreach (var sample in _samples)
            {
                if (chkShowAreaOutliersOnly.Checked && !IsAreaOutlierSample(sample))
                    continue;

                var card = new SampleDetectionCardControl();
                var correction = _store?.Get(sample.Project, sample.Position);
                var result = GetResultForSample(sample);
                _confidenceByPosition.TryGetValue(NormalizePosition(sample.Position), out var confidence);
                card.SetData(sample, correction, result, confidence);
                card.SampleSelected += (_, s) => SelectSample(s);
                card.ReviewRequested += (_, s) =>
                {
                    SelectSample(s);
                    OpenRoiReviewForSelected();
                };
                flowCards.Controls.Add(card);
                _cardsByPosition[sample.Position] = card;
            }
        }
        finally
        {
            flowCards.ResumeLayout(true);
        }

        UpdateSummary();
    }


    private static bool IsManualOverride(SampleRoiCorrection? correction)
        => RoiReviewPolicy.HasManualOverride(correction);

    private static bool RequiresManualReview(RoiConfidenceBreakdown? breakdown, double? fallbackScore = null)
        => RoiReviewPolicy.RequiresManualReview(breakdown, fallbackScore);

    private void UpdateSummary()
    {
        int total = _samples.Count;
        int manual = _samples.Count(s => IsManualOverride(_store?.Get(s.Project, s.Position)));
        int needsManualReview = _samples.Count(NeedsManualReviewByConfidence);
        int reviewRecommended = _samples.Count(s =>
        {
            string key = NormalizePosition(s.Position);
            return _confidenceByPosition.TryGetValue(key, out var breakdown) && RoiReviewPolicy.ReviewRecommended(breakdown);
        });
        int missingRaw = _samples.Count(s => string.IsNullOrWhiteSpace(s.RawPath) || !File.Exists(s.RawPath));
        int failed = _recordsByPosition.Count > 0
            ? _recordsByPosition.Values.Count(r => !r.Success)
            : _samples.Count(s => GetResultForSample(s)?.DetectionFailed == true);
        int autoDetected = Math.Max(0, total - manual - failed - missingRaw - needsManualReview - reviewRecommended);
        lblSummary.Text = $"{total} samples | {autoDetected} auto detected | {reviewRecommended} review recommended | {needsManualReview} manual review required | {manual} manually overridden | {failed} failed | {missingRaw} missing raw image(s)";
    }

    private CompositeRenderResult? GetResultForSample(SampleEntry sample)
    {
        if (_resultsByPosition.TryGetValue(NormalizePosition(sample.Position), out var exact))
            return exact;
        if (!string.IsNullOrWhiteSpace(sample.RawPath))
        {
            string rawName = Path.GetFileNameWithoutExtension(sample.RawPath);
            if (_resultsByPosition.TryGetValue(NormalizePositionFromResultName(rawName), out var byName))
                return byName;
        }
        return null;
    }

    private void SelectSample(SampleEntry sample)
    {
        AppLogger.Info("SampleDetectionReviewForm", "Sample card selected. Position={Position}, Project={Project}, HasRaw={HasRaw}, HasDetection={HasDetection}",
            sample.Position, sample.Project, File.Exists(sample.RawPath ?? string.Empty), File.Exists(sample.DetectionPath ?? string.Empty));
        _selectedSample = sample;
        _selectedCorrection = _store?.Get(sample.Project, sample.Position);
        _selectedAutoDetection = null;
        _selectedAutoRect = DrawingRect.Empty;
        _selectedActiveRect = DrawingRect.Empty;
        _selectedTsvRect = DrawingRect.Empty;

        foreach (var pair in _cardsByPosition)
            pair.Value.IsSelectedCard = string.Equals(pair.Key, sample.Position, StringComparison.OrdinalIgnoreCase);

        lblSelectedTitle.Text = $"Selected sample: {sample.Position}";
        LoadPreview(sample);
        RefreshSelectedDetectionState(sample);
        UpdateSelectedDetails();
        UpdateActionState();
    }

    private void LoadPreview(SampleEntry sample)
    {
        Image? old = picPreview.Image;
        picPreview.Image = null;
        old?.Dispose();
        _previewImageNativeSize = Size.Empty;

        string? path = File.Exists(sample.DetectionPath ?? string.Empty) ? sample.DetectionPath : sample.RawPath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return;

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var img = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
            _previewImageNativeSize = img.Size;
            picPreview.Image = new Bitmap(img);
        }
        catch
        {
            _previewImageNativeSize = Size.Empty;
        }
    }

    private void RefreshSelectedDetectionState(SampleEntry sample)
    {
        string key = NormalizePosition(sample.Position);
        if (_recordsByPosition.TryGetValue(key, out var record))
        {
            _selectedAutoDetection = record.Detection;
            _selectedAutoRect = record.Success ? record.AutoRect : DrawingRect.Empty;
            ApplyActiveRectFromCorrectionOrAuto(record.ImageSize);
            picPreview.Invalidate();
            picAreaDistribution.Invalidate();
            return;
        }

        string? detectionPath = GetImagePathForSample(sample);
        if (string.IsNullOrWhiteSpace(detectionPath) || !File.Exists(detectionPath))
            return;

        try
        {
            record = DetectRecord(sample, detectionPath);
            _selectedAutoDetection = record.Detection;
            _selectedAutoRect = record.Success ? record.AutoRect : DrawingRect.Empty;
            ApplyActiveRectFromCorrectionOrAuto(record.ImageSize);
        }
        catch
        {
            // Keep preview functional even if detector fails here.
        }

        picPreview.Invalidate();
        picAreaDistribution.Invalidate();
    }

    private void ApplyActiveRectFromCorrectionOrAuto(Size imageSize)
    {
        if (_selectedCorrection?.ManualAdjusted == true && _selectedCorrection.HasActiveRect)
        {
            _selectedActiveRect = SampleRoiUtility.Clamp(_selectedCorrection.ActiveRect, imageSize.Width, imageSize.Height);
            _selectedTsvRect = _selectedCorrection.RecalculatedTsvRect.Width > 1
                ? SampleRoiUtility.Clamp(_selectedCorrection.RecalculatedTsvRect, imageSize.Width, imageSize.Height)
                : SampleRoiUtility.DeriveTsvRect(_selectedActiveRect, _sampleType, imageSize);
        }
        else
        {
            _selectedActiveRect = _selectedAutoRect;
            _selectedTsvRect = SampleRoiUtility.DeriveTsvRect(_selectedActiveRect, _sampleType, imageSize);
        }
    }

    private void UpdateSelectedDetails()
    {
        if (_selectedSample is null)
            return;

        var result = GetResultForSample(_selectedSample);
        bool manual = IsManualOverride(_selectedCorrection);
        string roiSource = manual ? "Manually Overridden" : "Auto Detected";
        _confidenceByPosition.TryGetValue(NormalizePosition(_selectedSample.Position), out var breakdown);

        string areaReference = FormatAreaCheck(breakdown);
        string recommendation = BuildReviewRecommendation(manual, breakdown);

        lblSelectedDetails.Text =
            $"ROI source: {roiSource}\r\n" +
            $"Area reference: {areaReference}\r\n" +
            $"Recommendation: {recommendation}\r\n" +
            $"Whole delam: {(result?.Success == true ? result.WholeDelamPercent.ToString("0.##") + "%" : "pending")}\r\n" +
            $"TSV delam: {(result?.Success == true ? result.TsvDelamPercent.ToString("0.##") + "%" : "pending")}\r\n" +
            $"Raw: {(File.Exists(_selectedSample.RawPath ?? string.Empty) ? Path.GetFileName(_selectedSample.RawPath) : "missing")}\r\n" +
            $"Detection source: {(File.Exists(_selectedSample.DetectionPath ?? string.Empty) ? Path.GetFileName(_selectedSample.DetectionPath) : "raw image")}";

        var warnings = new List<string>();
        if (result?.DetectionWarnings is { Count: > 0 })
            warnings.AddRange(result.DetectionWarnings.Take(3));
        if (breakdown?.Reasons is { Count: > 0 })
            warnings.AddRange(breakdown.Reasons.Take(2));
        if (manual)
            warnings.Insert(0, "Manually overridden: exported/calculated values use the user-defined sample boundary.");
        else if (RoiReviewPolicy.RequiresManualReview(breakdown))
            warnings.Insert(0, "Manual review required: preset similarity is below 80% or batch-area deviation exceeds 25%.");
        else if (RoiReviewPolicy.ReviewRecommended(breakdown))
            warnings.Insert(0, "Review recommended: ROI area deviates 15-25% from the batch median.");
        if (warnings.Count == 0)
            warnings.Add("No warnings for the selected sample.");
        lblSelectedWarnings.Text = "Warnings: " + string.Join(" | ", warnings);
        lblSelectedWarnings.ForeColor = warnings.Any(w => w.Contains("Manually overridden", StringComparison.OrdinalIgnoreCase)) ? UiInfo :
            warnings.Any(w => w.Contains("required", StringComparison.OrdinalIgnoreCase) || w.Contains("recommended", StringComparison.OrdinalIgnoreCase)) ? UiWarning : UiMuted;
    }

    private static string BuildReviewRecommendation(bool manual, RoiConfidenceBreakdown? breakdown)
    {
        if (manual)
            return "Manually overridden; calculations use the user-defined boundary.";
        if (breakdown is null)
            return "Area check pending.";
        if (string.Equals(breakdown.Level, "Failed", StringComparison.OrdinalIgnoreCase))
            return "Detection failed; manual boundary is required.";
        if (RoiReviewPolicy.RequiresManualReview(breakdown))
            return "Manual review required.";
        if (RoiReviewPolicy.ReviewRecommended(breakdown))
            return "Review recommended.";
        return "Auto detected.";
    }

    private void UpdateActionState()
    {
        bool hasSample = _selectedSample is not null && File.Exists(_selectedSample.RawPath ?? string.Empty);
        btnOpenRoiReview.Enabled = hasSample;
        btnAcceptAuto.Enabled = hasSample;
        btnResetManual.Enabled = _selectedSample is not null && _selectedCorrection?.ManualAdjusted == true;
        btnEditCvParameters.Enabled = hasSample;
    }

    private void OpenRoiReviewForSelected()
    {
        AppLogger.Info("SampleDetectionReviewForm", "Open ROI review requested. SelectedPosition={Position}", _selectedSample?.Position ?? "(none)");
        if (_selectedSample is null || string.IsNullOrWhiteSpace(_selectedSample.RawPath) || !File.Exists(_selectedSample.RawPath))
        {
            MessageBox.Show(this, "Select a sample card with a raw image first.", "No sample selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var form = new SampleRoiReviewForm(_selectedSample, _sampleType, _projectRoot);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            AppLogger.Info("SampleDetectionReviewForm", "ROI review saved/applied. Position={Position}", _selectedSample.Position);
            RoiStateChanged = true;
            RefreshCardAndSelection(_selectedSample);
        }
    }

    private void AcceptAutoForSelected()
    {
        AppLogger.Info("SampleDetectionReviewForm", "Accept automatic ROI requested. SelectedPosition={Position}", _selectedSample?.Position ?? "(none)");
        if (_selectedSample is null || string.IsNullOrWhiteSpace(_selectedSample.RawPath) || !File.Exists(_selectedSample.RawPath))
            return;

        try
        {
            string detectionPath = File.Exists(_selectedSample.DetectionPath ?? string.Empty) ? _selectedSample.DetectionPath! : _selectedSample.RawPath!;
            var detection = SamFinalRoiDetector.Detect(detectionPath, _sampleType, null, null, saveDebugOverlays: false, saveFinalReviewOverlay: false);
            if (!detection.Success)
            {
                AppLogger.Warning("SampleDetectionReviewForm", "Automatic ROI detection failed while accepting auto ROI. Position={Position}, FailureReason={FailureReason}",
                    _selectedSample.Position, detection.FailureReason);
                MessageBox.Show(this, "Automatic ROI detection failed. Open ROI Review and correct the borders manually.", "Detection failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var img = Image.FromFile(detectionPath);
            var active = SampleRoiUtility.Clamp(SampleRoiUtility.ToDrawingRect(detection.SampleRect), img.Width, img.Height);
            var tsv = SampleRoiUtility.DeriveTsvRect(active, _sampleType, new Size(img.Width, img.Height));
            var record = new RoiDetectionRecord
            {
                Project = _selectedSample.Project,
                Position = _selectedSample.Position,
                ImagePath = detectionPath,
                ImageSize = new Size(img.Width, img.Height),
                AutoRect = active,
                Detection = detection,
                FailureReason = detection.FailureReason
            };
            var confidence = RoiConfidenceService.Evaluate(record, _sampleType, _batchStats);
            _store?.Upsert(new SampleRoiCorrection
            {
                Project = _selectedSample.Project,
                Position = _selectedSample.Position,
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
                Notes = "Auto-detected ROI kept from Sample Detection Review. Latest auto detection remains active unless a manual override is saved."
            });

            AppLogger.Info("SampleDetectionReviewForm", "Automatic ROI accepted. Position={Position}, ActiveRect={ActiveRect}, TsvRect={TsvRect}, Confidence={Confidence:0.000}",
                _selectedSample.Position, active, tsv, confidence.Score);
            RoiStateChanged = true;
            RefreshCardAndSelection(_selectedSample);
        }
        catch (Exception ex)
        {
            AppLogger.Error("SampleDetectionReviewForm", ex, "Failed to accept automatic ROI. Position={Position}", _selectedSample?.Position ?? "(none)");
            MessageBox.Show(this, "Failed to accept auto ROI:\r\n" + ex.Message, "ROI error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ResetManualForSelected()
    {
        AppLogger.Info("SampleDetectionReviewForm", "Reset manual ROI requested. SelectedPosition={Position}", _selectedSample?.Position ?? "(none)");
        if (_selectedSample is null)
            return;

        var result = MessageBox.Show(this,
            $"Remove the saved manual override for {_selectedSample.Position}? The active ROI will return to automatic detection until manually overridden again.",
            "Reset manual override",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
            return;

        _store?.Remove(_selectedSample.Project, _selectedSample.Position);
        AppLogger.Info("SampleDetectionReviewForm", "Manual ROI reset. Position={Position}, Project={Project}", _selectedSample.Position, _selectedSample.Project);
        RoiStateChanged = true;
        RefreshCardAndSelection(_selectedSample);
    }

    private void OpenCvParameterTestForSelected()
    {
        AppLogger.Info("SampleDetectionReviewForm", "Open CV parameter test requested. SelectedPosition={Position}", _selectedSample?.Position ?? "(none)");
        if (_selectedSample is null)
            return;

        string? path = File.Exists(_selectedSample.DetectionPath ?? string.Empty) ? _selectedSample.DetectionPath : _selectedSample.RawPath;
        using var form = new CvModelTestModeForm(path, _sampleType);
        form.ShowDialog(this);
    }

    private void RefreshCardAndSelection(SampleEntry sample)
    {
        _selectedCorrection = _store?.Get(sample.Project, sample.Position);
        RebuildReferenceMetricsFromActiveRois();
        if (chkShowAreaOutliersOnly.Checked)
        {
            PopulateCards();
        }
        else if (_cardsByPosition.TryGetValue(sample.Position, out var card))
        {
            _confidenceByPosition.TryGetValue(NormalizePosition(sample.Position), out var confidence);
            card.SetData(sample, _selectedCorrection, GetResultForSample(sample), confidence);
        }

        if (_cardsByPosition.ContainsKey(sample.Position))
            SelectSample(sample);
        else
            ApplyAreaOutlierFilter();

        UpdateSummary();
        picAreaDistribution.Invalidate();
    }


    private void ApplyAreaOutlierFilter()
    {
        PopulateCards();
        if (_selectedSample is not null && _cardsByPosition.ContainsKey(_selectedSample.Position))
        {
            SelectSample(_selectedSample);
            return;
        }

        var firstVisible = flowCards.Controls.OfType<SampleDetectionCardControl>()
            .Select(c => c.Sample)
            .FirstOrDefault(s => s is not null);
        if (firstVisible is not null)
            SelectSample(firstVisible);
        else
        {
            lblSelectedTitle.Text = "Selected sample: -";
            lblSelectedDetails.Text = chkShowAreaOutliersOnly.Checked
                ? "No area outliers/manual-review samples matched the current filter."
                : "Select a sample card to inspect ROI source, area reference, and available files.";
            lblSelectedWarnings.Text = "Warnings: -";
            Image? oldPreview = picPreview.Image;
            picPreview.Image = null;
            oldPreview?.Dispose();
            _selectedSample = null;
        }
    }

    private bool IsAreaOutlierSample(SampleEntry sample)
    {
        string key = NormalizePosition(sample.Position);
        if (!_recordsByPosition.TryGetValue(key, out var record))
            return false;
        if (!record.Success)
            return true;

        _confidenceByPosition.TryGetValue(key, out var breakdown);
        return RoiReviewPolicy.RequiresManualReview(breakdown) || RoiReviewPolicy.ReviewRecommended(breakdown);
    }

    private bool NeedsManualReviewByConfidence(SampleEntry sample)
    {
        string key = NormalizePosition(sample.Position);
        if (_confidenceByPosition.TryGetValue(key, out var breakdown))
            return RoiReviewPolicy.RequiresManualReview(breakdown);
        var correction = _store?.Get(sample.Project, sample.Position);
        return RoiReviewPolicy.RequiresManualReview(correction);
    }

    private List<RoiDetectionRecord> GetDistributionRecords()
    {
        var list = new List<RoiDetectionRecord>();
        foreach (var record in _recordsByPosition.Values)
        {
            if (!record.Success || record.Area <= 0)
                continue;
            var activeRect = record.AutoRect;
            var correction = _store?.Get(record.Project, record.Position);
            if (correction?.ManualAdjusted == true && correction.HasActiveRect)
                activeRect = SampleRoiUtility.Clamp(correction.ActiveRect, record.ImageSize.Width, record.ImageSize.Height);

            list.Add(new RoiDetectionRecord
            {
                Project = record.Project,
                Position = record.Position,
                ImagePath = record.ImagePath,
                ImageSize = record.ImageSize,
                AutoRect = activeRect,
                Detection = record.Detection,
                FailureReason = record.FailureReason
            });
        }
        return list;
    }

    private double GetActiveAreaForDistribution(RoiDetectionRecord record)
    {
        var correction = _store?.Get(record.Project, record.Position);
        if (correction?.ManualAdjusted == true && correction.HasActiveRect)
        {
            var rect = SampleRoiUtility.Clamp(correction.ActiveRect, record.ImageSize.Width, record.ImageSize.Height);
            return Math.Max(0, rect.Width) * Math.Max(0, rect.Height);
        }
        return record.Area;
    }


    private void RebuildReferenceMetricsFromActiveRois()
    {
        var activeRecords = GetDistributionRecords();
        _batchStats = RoiConfidenceService.BuildBatchStatistics(activeRecords);
        var activeByPosition = activeRecords.ToDictionary(r => NormalizePosition(r.Position), r => r, StringComparer.OrdinalIgnoreCase);

        _confidenceByPosition.Clear();
        foreach (var pair in _recordsByPosition)
        {
            RoiDetectionRecord evaluationRecord = activeByPosition.TryGetValue(pair.Key, out var activeRecord)
                ? activeRecord
                : pair.Value;
            _confidenceByPosition[pair.Key] = RoiConfidenceService.Evaluate(evaluationRecord, _sampleType, _batchStats);
        }
    }

    private async Task BuildDetectionMetricsAsync()
    {
        if (_metricsBuildStarted || _samples.Count == 0)
            return;
        _metricsBuildStarted = true;

        SetBusy(true, "Detecting sample boundaries...", "Building ROI geometry statistics.");
        btnOpenRoiReview.Enabled = false;
        btnAcceptAuto.Enabled = false;
        btnResetManual.Enabled = false;
        btnEditCvParameters.Enabled = false;

        var progress = new Progress<string>(detail => SetBusy(true, "Detecting sample boundaries...", detail));

        try
        {
            var records = await Task.Run(() =>
            {
                var list = new List<RoiDetectionRecord>();
                int index = 0;
                foreach (var sample in _samples)
                {
                    index++;
                    string? path = GetImagePathForSample(sample);
                    ((IProgress<string>)progress).Report($"Analyzing {sample.Position} ({index}/{_samples.Count})");
                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    {
                        list.Add(new RoiDetectionRecord
                        {
                            Project = sample.Project,
                            Position = sample.Position,
                            FailureReason = "Missing raw/detection image."
                        });
                        continue;
                    }

                    list.Add(DetectRecord(sample, path));
                }
                return list;
            });

            _recordsByPosition.Clear();
            foreach (var record in records)
                _recordsByPosition[NormalizePosition(record.Position)] = record;

            RebuildReferenceMetricsFromActiveRois();

            if (chkShowAreaOutliersOnly.Checked)
            {
                PopulateCards();
            }
            else
            {
                foreach (var sample in _samples)
                {
                    if (_cardsByPosition.TryGetValue(sample.Position, out var card))
                    {
                        _confidenceByPosition.TryGetValue(NormalizePosition(sample.Position), out var confidence);
                        card.SetData(sample, _store?.Get(sample.Project, sample.Position), GetResultForSample(sample), confidence);
                    }
                }
            }

            if (_selectedSample is not null && _cardsByPosition.ContainsKey(_selectedSample.Position))
                SelectSample(_selectedSample);
            else
                ApplyAreaOutlierFilter();
            UpdateSummary();
            picAreaDistribution.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not build ROI area-reference statistics:\r\n" + ex.Message, "Detection statistics", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            SetBusy(false, string.Empty, string.Empty);
            UpdateActionState();
        }
    }

    private RoiDetectionRecord DetectRecord(SampleEntry sample, string detectionPath)
    {
        try
        {
            var detection = SamFinalRoiDetector.Detect(detectionPath, _sampleType, null, null, saveDebugOverlays: false, saveFinalReviewOverlay: false);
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

            return record;
        }
        catch (Exception ex)
        {
            return new RoiDetectionRecord
            {
                Project = sample.Project,
                Position = sample.Position,
                ImagePath = detectionPath,
                FailureReason = ex.Message
            };
        }
    }

    private string? GetImagePathForSample(SampleEntry sample)
        => File.Exists(sample.DetectionPath ?? string.Empty) ? sample.DetectionPath : sample.RawPath;

    private void SetBusy(bool visible, string title, string detail)
    {
        pnlBusyOverlay.Visible = visible;
        pnlBusyOverlay.BringToFront();
        lblBusyTitle.Text = title;
        lblBusyDetail.Text = detail;
        if (visible)
            progressBusy.Style = ProgressBarStyle.Marquee;
    }

    private static string FormatAreaCheck(RoiConfidenceBreakdown? breakdown)
    {
        if (breakdown is null)
            return "pending";
        if (breakdown.HasPreset && breakdown.AreaDeviationFromPresetPercent.HasValue)
            return breakdown.PresetMatchScore.HasValue
                ? $"preset similarity {breakdown.PresetMatchScore.Value:P0}, area {breakdown.AreaDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}%"
                : $"preset area {breakdown.AreaDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}%";
        if (breakdown.AreaDeviationFromBatchPercent.HasValue)
            return $"batch {breakdown.AreaDeviationFromBatchPercent.Value:+0.0;-0.0;0.0}%";
        return "detector only";
    }

    private static bool RectsNearlyEqual(DrawingRect a, DrawingRect b)
    {
        return Math.Abs(a.Left - b.Left) <= 1
            && Math.Abs(a.Top - b.Top) <= 1
            && Math.Abs(a.Width - b.Width) <= 2
            && Math.Abs(a.Height - b.Height) <= 2;
    }

    private void PicPreview_Paint(object? sender, PaintEventArgs e)
    {
        if (picPreview.Image is null || _previewImageNativeSize.Width <= 0 || _previewImageNativeSize.Height <= 0)
            return;

        Rectangle imageRect = GetImageDisplayRectangle(picPreview);
        if (imageRect.Width <= 0 || imageRect.Height <= 0)
            return;

        bool activeIsAuto = RectsNearlyEqual(_selectedAutoRect, _selectedActiveRect);
        if (!activeIsAuto)
            DrawMappedRect(e.Graphics, imageRect, _selectedAutoRect, _previewImageNativeSize, Color.FromArgb(230, 34, 211, 238), dash: true, width: 2f);
        DrawMappedRect(e.Graphics, imageRect, _selectedActiveRect, _previewImageNativeSize, Color.FromArgb(245, 250, 204, 21), dash: false, width: 3f);
        DrawMappedRect(e.Graphics, imageRect, _selectedTsvRect, _previewImageNativeSize, Color.FromArgb(235, 217, 70, 239), dash: true, width: 2f);
    }

    private static void DrawMappedRect(Graphics g, Rectangle imageRect, DrawingRect sourceRect, Size sourceSize, Color color, bool dash, float width)
    {
        if (sourceRect.Width <= 1 || sourceRect.Height <= 1)
            return;

        float sx = imageRect.Width / (float)sourceSize.Width;
        float sy = imageRect.Height / (float)sourceSize.Height;
        var mapped = new RectangleF(
            imageRect.Left + sourceRect.Left * sx,
            imageRect.Top + sourceRect.Top * sy,
            sourceRect.Width * sx,
            sourceRect.Height * sy);
        using var pen = new Pen(color, width) { DashStyle = dash ? DashStyle.Dash : DashStyle.Solid };
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawRectangle(pen, mapped.X, mapped.Y, mapped.Width, mapped.Height);
    }

    private static Rectangle GetImageDisplayRectangle(PictureBox pb)
    {
        if (pb.Image is null)
            return Rectangle.Empty;
        float imageAspect = pb.Image.Width / (float)pb.Image.Height;
        float boxAspect = pb.ClientSize.Width / (float)Math.Max(1, pb.ClientSize.Height);
        if (boxAspect > imageAspect)
        {
            int h = pb.ClientSize.Height;
            int w = (int)Math.Round(h * imageAspect);
            return new Rectangle((pb.ClientSize.Width - w) / 2, 0, w, h);
        }
        else
        {
            int w = pb.ClientSize.Width;
            int h = (int)Math.Round(w / imageAspect);
            return new Rectangle(0, (pb.ClientSize.Height - h) / 2, w, h);
        }
    }

    private void PicAreaDistribution_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Color.FromArgb(8, 13, 24));

        var records = GetDistributionRecords();
        if (records.Count == 0)
        {
            using var muted = new SolidBrush(UiMuted);
            e.Graphics.DrawString("Active ROI area distribution will appear after detection.", Font, muted, new PointF(12, 18));
            return;
        }

        var activeStats = RoiConfidenceService.BuildBatchStatistics(records);
        var bins = RoiConfidenceService.BuildHistogram(records, 10);
        if (bins.Count == 0)
            return;

        Rectangle plot = new Rectangle(42, 22, Math.Max(40, picAreaDistribution.Width - 62), Math.Max(30, picAreaDistribution.Height - 52));
        using var axisPen = new Pen(Color.FromArgb(75, 85, 99));
        using var barBrush = new SolidBrush(Color.FromArgb(70, 34, 211, 238));
        using var textBrush = new SolidBrush(UiMuted);
        using var selectedPen = new Pen(Color.FromArgb(245, 250, 204, 21), 2f);
        using var medianPen = new Pen(Color.FromArgb(34, 197, 94), 2f) { DashStyle = DashStyle.Dash };
        using var presetPen = new Pen(Color.FromArgb(217, 70, 239), 2f) { DashStyle = DashStyle.Dot };

        e.Graphics.DrawRectangle(axisPen, plot);
        int maxCount = Math.Max(1, bins.Max(b => b.Count));
        double min = bins.First().Start;
        double max = bins.Last().End;
        double range = Math.Max(1, max - min);

        for (int i = 0; i < bins.Count; i++)
        {
            var bin = bins[i];
            float x1 = plot.Left + (float)((bin.Start - min) / range * plot.Width);
            float x2 = plot.Left + (float)((bin.End - min) / range * plot.Width);
            float barW = Math.Max(2, x2 - x1 - 2);
            float barH = (float)(bin.Count / (double)maxCount * (plot.Height - 6));
            e.Graphics.FillRectangle(barBrush, x1 + 1, plot.Bottom - barH, barW, barH);
        }

        if (activeStats.MedianArea > 0)
        {
            float mx = plot.Left + (float)((activeStats.MedianArea - min) / range * plot.Width);
            e.Graphics.DrawLine(medianPen, mx, plot.Top, mx, plot.Bottom);
        }

        if (_selectedSample is not null && records.FirstOrDefault(r => string.Equals(NormalizePosition(r.Position), NormalizePosition(_selectedSample.Position), StringComparison.OrdinalIgnoreCase)) is { Success: true } selected)
        {
            float sx = plot.Left + (float)((selected.Area - min) / range * plot.Width);
            e.Graphics.DrawLine(selectedPen, sx, plot.Top, sx, plot.Bottom);

            var preset = RoiConfidenceService.ChooseBestPreset(_sampleType, selected);
            if (preset is not null && selected.ImageSize.Width > 0 && selected.ImageSize.Height > 0)
            {
                double presetArea = preset.NormWidth * selected.ImageSize.Width * preset.NormHeight * selected.ImageSize.Height;
                float px = plot.Left + (float)((presetArea - min) / range * plot.Width);
                e.Graphics.DrawLine(presetPen, px, plot.Top, px, plot.Bottom);
            }
        }

        e.Graphics.DrawString("Active ROI area distribution", Font, textBrush, new PointF(10, 4));
        e.Graphics.DrawString("green=active median  yellow=selected active ROI  magenta=preset", new Font(Font.FontFamily, 7.5f), textBrush, new PointF(10, picAreaDistribution.Height - 20));
    }

    private static string NormalizePositionFromResultName(string value)
    {
        var match = System.Text.RegularExpressions.Regex.Match(value ?? string.Empty, @"X\s*(\d+)\s*Y\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success ? $"X{match.Groups[1].Value} Y{match.Groups[2].Value}".ToUpperInvariant() : NormalizePosition(value);
    }

    private static string NormalizePosition(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();
}
