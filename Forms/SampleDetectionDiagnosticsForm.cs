using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO.Compression;
using System.Text.Json;
using System.Windows.Forms;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using CvPoint = OpenCvSharp.Point;
using CvRect = OpenCvSharp.Rect;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectionDiagnosticsForm : Form
{
    private readonly SampleEntry? _sample;
    private readonly SampleType _sampleType;
    private readonly string _debugRoot;

    private string? _lastDebugDir;
    private SamDetectionResult? _lastResult;
    private readonly List<PlotPointInfo> _plotPoints = new();
    private readonly List<StepConfidenceInfo> _confidencePoints = new();
    private string _selectedCandidateId = string.Empty;

    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color HeaderBg = Color.FromArgb(11, 18, 32);
    private static readonly Color Panel = Color.FromArgb(31, 41, 55);
    private static readonly Color Border = Color.FromArgb(55, 65, 81);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color Accent = Color.FromArgb(34, 211, 238);
    private static readonly Color AccentDark = Color.FromArgb(8, 145, 178);
    private static readonly Color Warning = Color.FromArgb(245, 158, 11);

    private sealed class PlotPointInfo
    {
        public int StepIndex { get; set; }
        public string StepName { get; set; } = string.Empty;
        public string CandidateId { get; set; } = string.Empty;
        public double Score { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    private sealed class StepConfidenceInfo
    {
        public int StepIndex { get; set; }
        public string StepName { get; set; } = string.Empty;
        public string CandidateId { get; set; } = string.Empty;
        public double Confidence { get; set; }
        public string Rating { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public SampleDetectionDiagnosticsForm(SampleEntry? sample, SampleType sampleType, string? projectRoot)
    {
        _sample = sample;
        _sampleType = sampleType;
        _debugRoot = Path.Combine(
            string.IsNullOrWhiteSpace(projectRoot) ? Path.GetTempPath() : projectRoot,
            "Outputs",
            "_DetectionDiagnostics");

        InitializeComponent();
        ApplyTheme();
        BuildCandidateGridColumns();
        Shown += (_, _) => RunDiagnostics();
    }

    private void ApplyTheme()
    {
        BackColor = Bg;
        ForeColor = TextMain;

        headerPanel.BackColor = HeaderBg;
        _title.ForeColor = TextMain;
        _status.ForeColor = _sample is null ? Warning : TextMuted;
        _status.Text = _sample is null ? "No sample selected" : $"Sample: {_sample.Position}";

        splitMain.BackColor = Bg;
        _imagePanel.BackColor = Bg;

        diagnosticsTabs.BackColor = Bg;
        foreach (TabPage page in diagnosticsTabs.TabPages)
        {
            page.BackColor = Bg;
            page.ForeColor = TextMain;
        }

        _plotHint.ForeColor = TextMuted;
        _plotHint.BackColor = Bg;
        _scorePlotPanel.BackColor = Color.FromArgb(10, 15, 25);

        _logBox.BackColor = Color.FromArgb(10, 15, 25);
        _logBox.ForeColor = TextMain;
        _logBox.BorderStyle = BorderStyle.FixedSingle;

        _candidateGrid.BackgroundColor = Color.FromArgb(10, 15, 25);
        _candidateGrid.GridColor = Border;
        _candidateGrid.BorderStyle = BorderStyle.FixedSingle;
        _candidateGrid.EnableHeadersVisualStyles = false;
        _candidateGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(17, 24, 39);
        _candidateGrid.ColumnHeadersDefaultCellStyle.ForeColor = TextMain;
        _candidateGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(17, 24, 39);
        _candidateGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextMain;
        _candidateGrid.DefaultCellStyle.BackColor = Color.FromArgb(15, 23, 42);
        _candidateGrid.DefaultCellStyle.ForeColor = TextMain;
        _candidateGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(8, 47, 73);
        _candidateGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        _candidateGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(20, 30, 45);
        _candidateGrid.RowTemplate.Height = 28;

        StylePrimary(_btnRun);
        StylePrimary(_btnExportPackage);
        StyleSecondary(_btnOpenFolder);
    }

    private void BuildCandidateGridColumns()
    {
        _candidateGrid.Columns.Clear();
        _candidateGrid.Columns.Add("StepIndex", "Step");
        _candidateGrid.Columns.Add("StepName", "Stage");
        _candidateGrid.Columns.Add("CandidateId", "Candidate");
        _candidateGrid.Columns.Add("Rank", "Rank");
        _candidateGrid.Columns.Add("Score", "Raw score");
        _candidateGrid.Columns.Add("StepConfidence", "Step confidence %");
        _candidateGrid.Columns.Add("ConfidenceReason", "Confidence reason");
        _candidateGrid.Columns.Add("Status", "Status");
        _candidateGrid.Columns.Add("Source", "Source");
        _candidateGrid.Columns.Add("Rect", "Rect X,Y,W,H");
        _candidateGrid.Columns.Add("AreaFraction", "Area %");
        _candidateGrid.Columns.Add("Solidity", "Solidity");
        _candidateGrid.Columns.Add("Extent", "Extent");
        _candidateGrid.Columns.Add("PresetFit", "Preset fit");
        _candidateGrid.Columns.Add("PolygonPoints", "Polygon pts");
        _candidateGrid.Columns.Add("Notes", "Notes");

        _candidateGrid.Columns["ConfidenceReason"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _candidateGrid.Columns["Notes"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    private void BtnRun_Click(object? sender, EventArgs e) => RunDiagnostics();
    private void BtnExportPackage_Click(object? sender, EventArgs e) => ExportDiagnosticsPackage();
    private void BtnOpenFolder_Click(object? sender, EventArgs e) => OpenDebugFolder();

    private void CandidateGrid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_candidateGrid.SelectedRows.Count > 0)
            _selectedCandidateId = Convert.ToString(_candidateGrid.SelectedRows[0].Cells["CandidateId"].Value) ?? string.Empty;
        else
            _selectedCandidateId = string.Empty;

        _scorePlotPanel.Invalidate();
    }

    private void RunDiagnostics()
    {
        _imagePanel.Controls.Clear();
        _candidateGrid.Rows.Clear();
        _plotPoints.Clear();
        _confidencePoints.Clear();
        _selectedCandidateId = string.Empty;
        _scorePlotPanel.Invalidate();
        _logBox.Clear();

        if (_sample is null || string.IsNullOrWhiteSpace(_sample.RawPath) || !File.Exists(_sample.RawPath))
        {
            AppendLog("No valid raw image is selected. Select a row with a raw image first.");
            return;
        }

        string safeName = MakeSafeFileName(_sample.Position);
        string debugDir = Path.Combine(_debugRoot, safeName + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(debugDir);
        _lastDebugDir = debugDir;
        _lastResult = null;

        try
        {
            string detectionSourcePath = !string.IsNullOrWhiteSpace(_sample.DetectionPath) && File.Exists(_sample.DetectionPath)
                ? _sample.DetectionPath
                : _sample.RawPath;

            AppendLog($"Raw/measurement image: {_sample.RawPath}");
            AppendLog($"Detection source image: {detectionSourcePath}");
            AppendLog($"Debug output: {debugDir}");

            SamDetectionResult result = SamFinalRoiDetector.Detect(
                detectionSourcePath,
                _sampleType,
                debugDir,
                Path.GetFileNameWithoutExtension(detectionSourcePath),
                saveDebugOverlays: true,
                saveFinalReviewOverlay: true);
            if (!string.Equals(Path.GetFullPath(detectionSourcePath), Path.GetFullPath(_sample.RawPath), StringComparison.OrdinalIgnoreCase))
                result.Warnings.Insert(0, "Diagnostics used the detection-optimized C-scan source instead of the raw/measurement image.");
            _lastResult = result;

            AppendLog(result.Success
                ? $"Detection success. Confidence={result.Confidence:F3}, Level={result.ConfidenceLevel}, Fallback={result.UsedFallbackDetector}"
                : $"Detection failed: {result.FailureReason}");

            AppendDiagnosticsSummary(result.Diagnostics);
            AppendConfidenceSummary(result.Diagnostics, result);

            if (result.Warnings.Count > 0)
            {
                AppendLog("Warnings:");
                foreach (string warning in result.Warnings)
                    AppendLog(" - " + warning);
            }

            AddImageCard("Raw / measurement image", _sample.RawPath);
            if (!string.IsNullOrWhiteSpace(_sample.DetectionPath) && File.Exists(_sample.DetectionPath))
                AddImageCard("Detection-optimized C-scan", _sample.DetectionPath);

            foreach (string image in Directory.GetFiles(debugDir, "*.png").OrderBy(Path.GetFileName))
                AddImageCard(Path.GetFileName(image), image);

            PopulateCandidateGrid(result.Diagnostics);
            _scorePlotPanel.Invalidate();

            _status.Text = result.Success
                ? $"Sample: {_sample.Position} | {result.ConfidenceLevel} ({result.Confidence:F2}) | Steps={result.Diagnostics.Steps.Count}"
                : $"Sample: {_sample.Position} | failed | Steps={result.Diagnostics.Steps.Count}";
            _status.ForeColor = result.Success ? Accent : Warning;
        }
        catch (Exception ex)
        {
            AppendLog("Diagnostics failed: " + ex.Message);
        }
    }

    private void AppendDiagnosticsSummary(SamDetectionDiagnostics diagnostics)
    {
        if (diagnostics.Steps.Count == 0)
        {
            AppendLog("No structured detector trace was returned.");
            return;
        }

        AppendLog($"Structured trace: {diagnostics.Steps.Count} step(s), image={diagnostics.ImageWidth}x{diagnostics.ImageHeight}, profile={diagnostics.ProfileName}");
        foreach (SamDetectionStep step in diagnostics.Steps.OrderBy(s => s.Index))
        {
            string scoreText = step.Candidates.Count == 0
                ? "no candidate scores"
                : $"{step.Candidates.Count} candidate(s), best={step.Candidates.Max(c => c.Score):F3}";
            AppendLog($"Step {step.Index:00} - {step.Name}: {scoreText}");
        }
    }

    private void AppendConfidenceSummary(SamDetectionDiagnostics diagnostics, SamDetectionResult result)
    {
        if (diagnostics.Steps.Count == 0)
            return;

        AppendLog("Confidence evolution:");
        foreach (StepConfidenceInfo point in BuildStepConfidencePoints(diagnostics, result))
            AppendLog($" - Step {point.StepIndex:00} {point.StepName}: {point.Confidence * 100.0:F1}% ({point.Rating}) - {point.Reason}");
    }

    private void PopulateCandidateGrid(SamDetectionDiagnostics diagnostics)
    {
        _candidateGrid.Rows.Clear();
        _plotPoints.Clear();
        _confidencePoints.Clear();

        var confidenceByStep = BuildStepConfidencePoints(diagnostics, _lastResult).ToDictionary(p => p.StepIndex, p => p);
        _confidencePoints.AddRange(confidenceByStep.Values.OrderBy(p => p.StepIndex));

        foreach (SamDetectionStep step in diagnostics.Steps.OrderBy(s => s.Index))
        {
            confidenceByStep.TryGetValue(step.Index, out StepConfidenceInfo? stepConfidence);

            foreach (SamDetectionCandidateSnapshot candidate in step.Candidates.OrderBy(c => c.Rank))
            {
                double areaFraction = GetMetric(candidate, "area_fraction", GetMetric(candidate, "rect_area_fraction", 0));
                double solidity = GetMetric(candidate, "solidity", double.NaN);
                double extent = GetMetric(candidate, "extent", double.NaN);
                double presetFit = GetMetric(candidate, "preset_fit", double.NaN);

                int rowIndex = _candidateGrid.Rows.Add(
                    step.Index,
                    step.Name,
                    candidate.CandidateId,
                    candidate.Rank,
                    candidate.Score.ToString("F4"),
                    stepConfidence is null ? "-" : (stepConfidence.Confidence * 100.0).ToString("F1"),
                    stepConfidence?.Reason ?? string.Empty,
                    candidate.Status,
                    candidate.Source,
                    FormatRect(candidate.Rect),
                    (areaFraction * 100.0).ToString("F2"),
                    FormatMetric(solidity),
                    FormatMetric(extent),
                    FormatMetric(presetFit),
                    candidate.Polygon.Length,
                    candidate.Notes);

                DataGridViewRow row = _candidateGrid.Rows[rowIndex];
                row.Tag = candidate;
                ApplyRowStyle(row, candidate);

                _plotPoints.Add(new PlotPointInfo
                {
                    StepIndex = step.Index,
                    StepName = step.Name,
                    CandidateId = candidate.CandidateId,
                    Score = candidate.Score,
                    Status = candidate.Status
                });
            }
        }

        if (_candidateGrid.Rows.Count > 0)
        {
            _candidateGrid.ClearSelection();
            _candidateGrid.Rows[0].Selected = true;
        }
    }

    private static List<StepConfidenceInfo> BuildStepConfidencePoints(SamDetectionDiagnostics diagnostics, SamDetectionResult? result)
    {
        var points = new List<StepConfidenceInfo>();
        var orderedSteps = diagnostics.Steps.OrderBy(s => s.Index).ToList();
        SamDetectionCandidateSnapshot? finalCandidate = FindFinalReferenceCandidate(orderedSteps);
        double resultConfidence = result is null ? double.NaN : Clamp01(result.Confidence);

        foreach (SamDetectionStep step in orderedSteps)
        {
            SamDetectionCandidateSnapshot? candidate = SelectRepresentativeCandidate(step);
            double confidence = EstimateStepConfidence(step, candidate, finalCandidate, resultConfidence, result?.Success ?? false);
            points.Add(new StepConfidenceInfo
            {
                StepIndex = step.Index,
                StepName = step.Name,
                CandidateId = candidate?.CandidateId ?? string.Empty,
                Confidence = confidence,
                Rating = ConfidenceRating(confidence),
                Reason = BuildConfidenceReason(step, candidate, finalCandidate, confidence, resultConfidence)
            });
        }

        return points;
    }

    private static SamDetectionCandidateSnapshot? SelectRepresentativeCandidate(SamDetectionStep step)
    {
        if (step.Candidates.Count == 0)
            return null;

        SamDetectionCandidateSnapshot? final = step.Candidates.FirstOrDefault(c =>
            c.Status.Contains("Final", StringComparison.OrdinalIgnoreCase));
        if (final is not null)
            return final;

        SamDetectionCandidateSnapshot? selected = step.Candidates.FirstOrDefault(c =>
            c.Status.Contains("Selected", StringComparison.OrdinalIgnoreCase));
        if (selected is not null)
            return selected;

        return step.Candidates.OrderBy(c => c.Rank).ThenByDescending(c => c.Score).First();
    }

    private static SamDetectionCandidateSnapshot? FindFinalReferenceCandidate(List<SamDetectionStep> orderedSteps)
    {
        foreach (SamDetectionStep step in orderedSteps.OrderByDescending(s => s.Index))
        {
            SamDetectionCandidateSnapshot? final = step.Candidates.FirstOrDefault(c =>
                c.Status.Contains("Final", StringComparison.OrdinalIgnoreCase));
            if (final is not null)
                return final;

            SamDetectionCandidateSnapshot? selected = step.Candidates.FirstOrDefault(c =>
                c.Status.Contains("Selected", StringComparison.OrdinalIgnoreCase));
            if (selected is not null)
                return selected;
        }

        return null;
    }

    private static double EstimateStepConfidence(
        SamDetectionStep step,
        SamDetectionCandidateSnapshot? candidate,
        SamDetectionCandidateSnapshot? finalCandidate,
        double resultConfidence,
        bool resultSuccess)
    {
        if (candidate is null)
        {
            double preprocessingBase = step.Name.Contains("preprocess", StringComparison.OrdinalIgnoreCase) ? 0.62 : 0.35;
            if (resultSuccess)
                preprocessingBase += 0.10;
            if (!double.IsNaN(resultConfidence))
                preprocessingBase = 0.65 * preprocessingBase + 0.35 * resultConfidence;
            return Clamp01(preprocessingBase);
        }

        double geometry = EstimateGeometryConfidence(candidate);
        double finalSimilarity = finalCandidate is null ? geometry : EstimateFinalSimilarity(candidate, finalCandidate);
        double statusBonus = candidate.Status.Contains("Final", StringComparison.OrdinalIgnoreCase) ? 0.08 :
                             candidate.Status.Contains("Selected", StringComparison.OrdinalIgnoreCase) ? 0.05 :
                             candidate.Status.Contains("Best", StringComparison.OrdinalIgnoreCase) ? 0.03 : 0.0;
        double stageMaturity = EstimateStageMaturity(step.Index, step.Name);

        double confidence =
            0.46 * geometry +
            0.28 * finalSimilarity +
            0.18 * stageMaturity +
            statusBonus;

        if (candidate.Status.Contains("Final", StringComparison.OrdinalIgnoreCase) && !double.IsNaN(resultConfidence))
            confidence = 0.35 * confidence + 0.65 * resultConfidence;
        else if (step.Index >= 9 && !double.IsNaN(resultConfidence))
            confidence = 0.55 * confidence + 0.45 * resultConfidence;

        return Clamp01(confidence);
    }

    private static double EstimateGeometryConfidence(SamDetectionCandidateSnapshot candidate)
    {
        double area = GetMetric(candidate, "area_fraction", GetMetric(candidate, "rect_area_fraction", GetMetric(candidate, "mask_area_fraction", double.NaN)));
        double solidity = GetMetric(candidate, "solidity", double.NaN);
        double extent = GetMetric(candidate, "extent", double.NaN);
        double center = GetMetric(candidate, "center_score", double.NaN);
        double presetFit = GetMetric(candidate, "preset_fit", double.NaN);
        double touchesBorder = GetMetric(candidate, "touches_border", 0.0);
        double topBand = GetMetric(candidate, "top_band", 0.0);

        double areaScore = double.IsNaN(area) ? 0.72 : EstimateAreaPlausibility(area);
        double solidityScore = double.IsNaN(solidity) ? 0.78 : Clamp01(solidity);
        double extentScore = double.IsNaN(extent) ? 0.76 : Clamp01(extent);
        double centerScore = double.IsNaN(center) ? 0.74 : Clamp01(center);
        double presetScore = double.IsNaN(presetFit) || presetFit <= 0.0 ? 0.76 : Clamp01(presetFit);
        double artifactScore = 1.0 - 0.38 * Clamp01(touchesBorder) - 0.22 * Clamp01(topBand);

        return Clamp01(
            0.18 * areaScore +
            0.17 * solidityScore +
            0.17 * extentScore +
            0.16 * centerScore +
            0.22 * presetScore +
            0.10 * artifactScore);
    }

    private static double EstimateAreaPlausibility(double areaFraction)
    {
        // SAM sample regions are normally neither tiny speckles nor almost the whole image.
        // The plateau keeps this generic while still penalizing obvious artifacts.
        if (areaFraction <= 0.0)
            return 0.0;
        if (areaFraction >= 0.02 && areaFraction <= 0.70)
            return 1.0;
        if (areaFraction < 0.02)
            return Clamp01(areaFraction / 0.02);
        return Clamp01(1.0 - (areaFraction - 0.70) / 0.25);
    }

    private static double EstimateFinalSimilarity(SamDetectionCandidateSnapshot candidate, SamDetectionCandidateSnapshot finalCandidate)
    {
        double iou = RectIoU(candidate.Rect, finalCandidate.Rect);
        double areaSimilarity = RectAreaSimilarity(candidate.Rect, finalCandidate.Rect);
        double centerSimilarity = RectCenterSimilarity(candidate.Rect, finalCandidate.Rect);

        return Clamp01(0.55 * iou + 0.25 * areaSimilarity + 0.20 * centerSimilarity);
    }

    private static double EstimateStageMaturity(int stepIndex, string stepName)
    {
        if (stepName.Contains("preprocess", StringComparison.OrdinalIgnoreCase))
            return 0.55;
        if (stepName.Contains("contour", StringComparison.OrdinalIgnoreCase))
            return 0.62;
        if (stepName.Contains("selected", StringComparison.OrdinalIgnoreCase))
            return 0.72;
        if (stepName.Contains("projection", StringComparison.OrdinalIgnoreCase))
            return 0.80;
        if (stepName.Contains("preset", StringComparison.OrdinalIgnoreCase))
            return 0.86;
        if (stepName.Contains("edge", StringComparison.OrdinalIgnoreCase))
            return 0.92;
        if (stepName.Contains("final", StringComparison.OrdinalIgnoreCase) || stepName.Contains("mask", StringComparison.OrdinalIgnoreCase))
            return 0.98;

        return Clamp01(0.55 + stepIndex * 0.04);
    }

    private static string BuildConfidenceReason(
        SamDetectionStep step,
        SamDetectionCandidateSnapshot? candidate,
        SamDetectionCandidateSnapshot? finalCandidate,
        double confidence,
        double resultConfidence)
    {
        if (candidate is null)
            return step.Name.Contains("preprocess", StringComparison.OrdinalIgnoreCase)
                ? "image preprocessing completed; confidence is preliminary because no ROI exists yet"
                : "no candidate was available at this step";

        double geometry = EstimateGeometryConfidence(candidate);
        double similarity = finalCandidate is null ? double.NaN : EstimateFinalSimilarity(candidate, finalCandidate);
        string similarityText = double.IsNaN(similarity) ? "no final reference" : $"final similarity {similarity * 100.0:F0}%";
        string resultText = double.IsNaN(resultConfidence) ? string.Empty : $", final detector confidence {resultConfidence * 100.0:F0}%";

        if (candidate.Status.Contains("Final", StringComparison.OrdinalIgnoreCase))
            return $"final sample mask/polygon; geometry {geometry * 100.0:F0}%{resultText}";
        if (step.Name.Contains("edge", StringComparison.OrdinalIgnoreCase))
            return $"edge-snapped rectangle; geometry {geometry * 100.0:F0}%, {similarityText}";
        if (step.Name.Contains("projection", StringComparison.OrdinalIgnoreCase))
            return $"projection-refined ROI; geometry {geometry * 100.0:F0}%, {similarityText}";
        if (step.Name.Contains("preset", StringComparison.OrdinalIgnoreCase))
            return $"preset/window-constrained ROI; geometry {geometry * 100.0:F0}%, {similarityText}";
        if (step.Name.Contains("contour", StringComparison.OrdinalIgnoreCase))
            return $"best contour candidate; geometry {geometry * 100.0:F0}%, {similarityText}";

        return $"representative candidate {candidate.CandidateId}; geometry {geometry * 100.0:F0}%, {similarityText}";
    }

    private static string ConfidenceRating(double confidence)
    {
        if (confidence >= 0.78)
            return "High";
        if (confidence >= 0.50)
            return "Medium";
        return "Low";
    }

    private static double RectIoU(CvRect a, CvRect b)
    {
        int x1 = Math.Max(a.X, b.X);
        int y1 = Math.Max(a.Y, b.Y);
        int x2 = Math.Min(a.Right, b.Right);
        int y2 = Math.Min(a.Bottom, b.Bottom);
        int interW = Math.Max(0, x2 - x1);
        int interH = Math.Max(0, y2 - y1);
        double intersection = interW * interH;
        double areaA = Math.Max(1.0, a.Width * a.Height);
        double areaB = Math.Max(1.0, b.Width * b.Height);
        double union = Math.Max(1.0, areaA + areaB - intersection);
        return Clamp01(intersection / union);
    }

    private static double RectAreaSimilarity(CvRect a, CvRect b)
    {
        double areaA = Math.Max(1.0, a.Width * a.Height);
        double areaB = Math.Max(1.0, b.Width * b.Height);
        return Clamp01(Math.Min(areaA, areaB) / Math.Max(areaA, areaB));
    }

    private static double RectCenterSimilarity(CvRect a, CvRect b)
    {
        double ax = a.X + a.Width / 2.0;
        double ay = a.Y + a.Height / 2.0;
        double bx = b.X + b.Width / 2.0;
        double by = b.Y + b.Height / 2.0;
        double distance = Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        double scale = Math.Sqrt(Math.Max(1.0, b.Width * b.Width + b.Height * b.Height));
        return Clamp01(1.0 - distance / Math.Max(1.0, scale));
    }

    private static double Clamp01(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return 0.0;
        return Math.Max(0.0, Math.Min(1.0, value));
    }

    private static double GetMetric(SamDetectionCandidateSnapshot candidate, string key, double fallback)
    {
        return candidate.Metrics.TryGetValue(key, out double value) ? value : fallback;
    }

    private static string FormatMetric(double value)
    {
        return double.IsNaN(value) ? "-" : value.ToString("F3");
    }

    private static string FormatRect(CvRect rect)
    {
        return $"{rect.X},{rect.Y},{rect.Width},{rect.Height}";
    }

    private void ApplyRowStyle(DataGridViewRow row, SamDetectionCandidateSnapshot candidate)
    {
        bool isFinal = candidate.Status.Contains("Final", StringComparison.OrdinalIgnoreCase);
        bool isSelected = candidate.Status.Contains("Selected", StringComparison.OrdinalIgnoreCase);
        bool isBest = candidate.Status.Contains("Best", StringComparison.OrdinalIgnoreCase);

        if (isFinal)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(22, 63, 44);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(220, 252, 231);
        }
        else if (isSelected)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(12, 48, 74);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(224, 242, 254);
        }
        else if (isBest)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(54, 44, 20);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(254, 243, 199);
        }
    }

    private void ScorePlotPanel_Paint(object? sender, PaintEventArgs e)
    {
        DrawScorePlot(e.Graphics, _scorePlotPanel.ClientRectangle);
    }

    private void DrawScorePlot(Graphics g, Rectangle bounds)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(10, 15, 25));

        using var axisPen = new Pen(Border, 1);
        using var gridPen = new Pen(Color.FromArgb(35, 45, 62), 1);
        using var highBandBrush = new SolidBrush(Color.FromArgb(26, 20, 83, 45));
        using var mediumBandBrush = new SolidBrush(Color.FromArgb(22, 78, 64, 18));
        using var lowBandBrush = new SolidBrush(Color.FromArgb(18, 76, 29, 29));
        using var textBrush = new SolidBrush(TextMuted);
        using var mainBrush = new SolidBrush(TextMain);
        using var accentBrush = new SolidBrush(Accent);
        using var font = new Font("Segoe UI", 8F);
        using var titleFont = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        using var labelFont = new Font("Segoe UI", 7.5F);

        if (_confidencePoints.Count == 0)
        {
            g.DrawString("Run diagnostics to see detector confidence evolution.", titleFont, mainBrush, new PointF(18, 18));
            return;
        }

        Rectangle plot = Rectangle.FromLTRB(bounds.Left + 62, bounds.Top + 34, bounds.Right - 30, bounds.Bottom - 70);
        if (plot.Width < 80 || plot.Height < 80)
            return;

        int minStep = _confidencePoints.Min(p => p.StepIndex);
        int maxStep = _confidencePoints.Max(p => p.StepIndex);

        // Confidence bands: low < 50%, medium 50-78%, high >= 78%.
        RectangleF highBand = RectangleF.FromLTRB(plot.Left, ConfidenceToY(1.00, plot), plot.Right, ConfidenceToY(0.78, plot));
        RectangleF mediumBand = RectangleF.FromLTRB(plot.Left, ConfidenceToY(0.78, plot), plot.Right, ConfidenceToY(0.50, plot));
        RectangleF lowBand = RectangleF.FromLTRB(plot.Left, ConfidenceToY(0.50, plot), plot.Right, plot.Bottom);
        g.FillRectangle(highBandBrush, highBand);
        g.FillRectangle(mediumBandBrush, mediumBand);
        g.FillRectangle(lowBandBrush, lowBand);

        for (int i = 0; i <= 5; i++)
        {
            double confidence = i / 5.0;
            float y = ConfidenceToY(confidence, plot);
            g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
            g.DrawString((confidence * 100.0).ToString("F0") + "%", font, textBrush, new PointF(bounds.Left + 12, y - 8));
        }

        foreach (StepConfidenceInfo point in _confidencePoints.OrderBy(p => p.StepIndex))
        {
            float x = StepToX(point.StepIndex, minStep, maxStep, plot);
            g.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
            g.DrawString(point.StepIndex.ToString(), font, textBrush, new PointF(x - 4, plot.Bottom + 8));
        }

        g.DrawRectangle(axisPen, plot);
        g.DrawString("Detector confidence evolution", titleFont, mainBrush, new PointF(plot.Left, bounds.Top + 8));
        g.DrawString("step", font, textBrush, new PointF(plot.Right - 24, plot.Bottom + 38));
        g.DrawString("confidence", font, textBrush, new PointF(bounds.Left + 8, plot.Top - 23));
        using var highTextBrush = new SolidBrush(Color.FromArgb(187, 247, 208));
        using var mediumTextBrush = new SolidBrush(Color.FromArgb(254, 240, 138));
        using var lowTextBrush = new SolidBrush(Color.FromArgb(254, 202, 202));
        g.DrawString("High", labelFont, highTextBrush, new PointF(plot.Right - 42, ConfidenceToY(0.89, plot) - 8));
        g.DrawString("Medium", labelFont, mediumTextBrush, new PointF(plot.Right - 58, ConfidenceToY(0.64, plot) - 8));
        g.DrawString("Low", labelFont, lowTextBrush, new PointF(plot.Right - 38, ConfidenceToY(0.25, plot) - 8));

        using var linePen = new Pen(Accent, 3f);
        using var pointBrush = new SolidBrush(Accent);
        using var outlinePen = new Pen(Color.FromArgb(220, 255, 255, 255), 1f);

        PointF? previous = null;
        foreach (StepConfidenceInfo point in _confidencePoints.OrderBy(p => p.StepIndex))
        {
            float x = StepToX(point.StepIndex, minStep, maxStep, plot);
            float y = ConfidenceToY(point.Confidence, plot);
            var current = new PointF(x, y);

            if (previous.HasValue)
                g.DrawLine(linePen, previous.Value, current);

            float radius = point.Rating == "High" ? 5.0f : 4.0f;
            g.FillEllipse(pointBrush, x - radius, y - radius, radius * 2, radius * 2);
            g.DrawEllipse(outlinePen, x - radius, y - radius, radius * 2, radius * 2);

            string valueLabel = (point.Confidence * 100.0).ToString("F0") + "%";
            g.DrawString(valueLabel, labelFont, mainBrush, new PointF(x - 12, y - 22));

            previous = current;
        }

        DrawConfidenceLegend(g, plot, font);
    }

    private static float ConfidenceToY(double confidence, Rectangle plot)
    {
        confidence = Clamp01(confidence);
        return plot.Bottom - (float)(confidence * plot.Height);
    }

    private void DrawConfidenceLegend(Graphics g, Rectangle plot, Font font)
    {
        int x = plot.Left + 8;
        int y = plot.Top + 8;
        var legendRect = new Rectangle(x - 6, y - 6, 265, 72);
        using var bgBrush = new SolidBrush(Color.FromArgb(205, 10, 15, 25));
        using var borderPen = new Pen(Border, 1);
        using var accentBrush = new SolidBrush(Accent);
        using var textBrush = new SolidBrush(TextMuted);
        using var mainBrush = new SolidBrush(TextMain);

        g.FillRectangle(bgBrush, legendRect);
        g.DrawRectangle(borderPen, legendRect);
        g.FillEllipse(accentBrush, x, y + 4, 8, 8);
        g.DrawString("Step confidence", font, mainBrush, x + 14, y);
        g.DrawString("Computed from geometry, final-ROI similarity,", font, textBrush, x, y + 20);
        g.DrawString("stage maturity, and final detector confidence.", font, textBrush, x, y + 38);
    }

    private static bool IsImportantStatus(string status)
    {
        return status.Contains("Selected", StringComparison.OrdinalIgnoreCase) ||
               status.Contains("Final", StringComparison.OrdinalIgnoreCase) ||
               status.Contains("fallback", StringComparison.OrdinalIgnoreCase);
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
        int height = 22 + items.Count * 18;
        var legendRect = new Rectangle(x - 6, y - 6, 150, Math.Min(height, plot.Height - 12));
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

    private void AddImageCard(string title, string imagePath)
    {
        if (!File.Exists(imagePath))
            return;

        var card = new Panel
        {
            Width = 245,
            Height = 435,
            BackColor = Panel,
            Margin = new Padding(8),
            Padding = new Padding(10)
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        var lbl = new Label
        {
            Text = title,
            ForeColor = TextMain,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
            Location = new Point(10, 10),
            Size = new Size(220, 36)
        };

        var pic = new PictureBox
        {
            Location = new Point(10, 54),
            Size = new Size(220, 340),
            BackColor = Color.FromArgb(10, 15, 25),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        pic.Image = LoadPreviewBitmap(imagePath, pic.Width, pic.Height);
        pic.DoubleClick += (_, _) => OpenFile(imagePath);

        var open = new Button
        {
            Text = "Open",
            Location = new Point(10, 400),
            Size = new Size(220, 28)
        };
        StyleSecondary(open);
        open.Click += (_, _) => OpenFile(imagePath);

        card.Controls.AddRange(new Control[] { lbl, pic, open });
        _imagePanel.Controls.Add(card);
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

    private void AppendLog(string text)
    {
        _logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine);
    }

    private void ExportDiagnosticsPackage()
    {
        if (_sample is null || string.IsNullOrWhiteSpace(_sample.RawPath) || !File.Exists(_sample.RawPath))
        {
            MessageBox.Show(this, "Select a sample with a valid raw image first.", "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_lastDebugDir) || !Directory.Exists(_lastDebugDir))
            RunDiagnostics();

        if (string.IsNullOrWhiteSpace(_lastDebugDir) || !Directory.Exists(_lastDebugDir))
        {
            MessageBox.Show(this, "No diagnostics folder was generated.", "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string safeName = MakeSafeFileName(_sample.Position);
        string defaultName = $"DetectionDiagnostics_{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.zip";

        using var dialog = new SaveFileDialog
        {
            Title = "Export detection diagnostics package",
            Filter = "ZIP package (*.zip)|*.zip",
            FileName = defaultName,
            AddExtension = true,
            DefaultExt = "zip"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        string stagingRoot = Path.Combine(Path.GetTempPath(), "RFGAN_Diagnostics_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(stagingRoot);

            string imagesDir = Path.Combine(stagingRoot, "images");
            string debugDir = Path.Combine(stagingRoot, "debug_steps");
            string masksDir = Path.Combine(stagingRoot, "masks_and_labels");
            Directory.CreateDirectory(imagesDir);
            Directory.CreateDirectory(debugDir);
            Directory.CreateDirectory(masksDir);

            string rawRelative = CopyIfExists(_sample.RawPath, imagesDir, "raw_measurement_image");
            string detectionRelative = CopyIfExists(_sample.DetectionPath, imagesDir, "detection_optimized_image");
            string labelRelative = CopyIfExists(_sample.LabelPath, masksDir, "label_image");
            string maskRelative = CopyIfExists(_sample.MaskPath, masksDir, "delam_mask");

            var debugFiles = new List<string>();
            foreach (string file in Directory.GetFiles(_lastDebugDir, "*.*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(_lastDebugDir, file);
                string destination = Path.Combine(debugDir, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(file, destination, overwrite: true);
                debugFiles.Add(Path.Combine("debug_steps", relative).Replace('\\', '/'));
            }

            var profile = SamProfiles.Get(_sampleType);
            var metadata = new
            {
                exportedAt = DateTime.Now.ToString("O"),
                purpose = "Diagnostic package for improving RF GaN SAM sample detection CV algorithm",
                sample = new
                {
                    _sample.Project,
                    _sample.Position,
                    rawPath = _sample.RawPath,
                    detectionPath = _sample.DetectionPath,
                    labelPath = _sample.LabelPath,
                    maskPath = _sample.MaskPath,
                    _sample.IsComplete,
                    rawFile = rawRelative,
                    detectionFile = detectionRelative,
                    labelFile = labelRelative,
                    maskFile = maskRelative
                },
                detection = _lastResult is null ? null : new
                {
                    _lastResult.Success,
                    _lastResult.FailureReason,
                    _lastResult.Confidence,
                    _lastResult.ConfidenceLevel,
                    _lastResult.UsedFallbackDetector,
                    _lastResult.ProfileName,
                    SampleType = _lastResult.SampleType.ToString(),
                    sampleRect = RectToMetadata(_lastResult.SampleRect),
                    tsvRect = _lastResult.TsvRect.HasValue ? RectToMetadata(_lastResult.TsvRect.Value) : null,
                    _lastResult.SampleMaskAreaPixels,
                    samplePolygon = _lastResult.SamplePolygon.Select(p => new { x = p.X, y = p.Y }).ToArray(),
                    warnings = _lastResult.Warnings.ToArray(),
                    structuredDiagnostics = _lastResult.Diagnostics
                },
                profile,
                debugFiles = debugFiles.OrderBy(x => x).ToArray(),
                notes = new[]
                {
                    "Upload this ZIP when asking for CV algorithm changes.",
                    "It contains the raw image, optional label/mask, generated debug steps, detection result metadata, and the active detector profile.",
                    "The structuredDiagnostics object records each detector step, polygon/rectangle candidates, raw scores, metrics and final ROI confidence trend.",
                    "Useful focus areas: threshold/cleaned mask behavior, candidate rejection reason, oversized contour selection, fallback detector behavior, sample/TSV rectangle accuracy and confidence discontinuities."
                }
            };

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(Path.Combine(stagingRoot, "diagnostics_metadata.json"), JsonSerializer.Serialize(metadata, jsonOptions));
            File.WriteAllText(Path.Combine(stagingRoot, "diagnostics_log.txt"), _logBox.Text);
            File.WriteAllText(Path.Combine(stagingRoot, "candidate_scores.csv"), BuildCandidateCsv());
            File.WriteAllText(Path.Combine(stagingRoot, "confidence_evolution.csv"), BuildConfidenceCsv());
            File.WriteAllText(Path.Combine(stagingRoot, "README_FOR_CHATGPT.txt"), BuildReadmeText());

            if (File.Exists(dialog.FileName))
                File.Delete(dialog.FileName);

            ZipFile.CreateFromDirectory(stagingRoot, dialog.FileName, CompressionLevel.Optimal, includeBaseDirectory: false);

            AppendLog("Exported diagnostics package: " + dialog.FileName);
            MessageBox.Show(this, "Diagnostics package exported successfully. You can upload this ZIP for CV algorithm review.", "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export diagnostics package:\n" + ex.Message, "Export diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendLog("Export failed: " + ex.Message);
        }
        finally
        {
            try
            {
                if (Directory.Exists(stagingRoot))
                    Directory.Delete(stagingRoot, recursive: true);
            }
            catch { }
        }
    }

    private string BuildCandidateCsv()
    {
        var lines = new List<string>
        {
            string.Join(",", _candidateGrid.Columns.Cast<DataGridViewColumn>().Select(c => CsvEscape(c.Name)))
        };

        foreach (DataGridViewRow row in _candidateGrid.Rows)
        {
            if (row.IsNewRow)
                continue;

            string[] values = new string[_candidateGrid.Columns.Count];
            for (int i = 0; i < _candidateGrid.Columns.Count; i++)
                values[i] = CsvEscape(Convert.ToString(row.Cells[i].Value) ?? string.Empty);
            lines.Add(string.Join(",", values));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private string BuildConfidenceCsv()
    {
        var lines = new List<string>
        {
            "step_index,step_name,candidate_id,confidence_percent,rating,reason"
        };

        foreach (StepConfidenceInfo point in _confidencePoints.OrderBy(p => p.StepIndex))
        {
            lines.Add(string.Join(",", new[]
            {
                CsvEscape(point.StepIndex.ToString()),
                CsvEscape(point.StepName),
                CsvEscape(point.CandidateId),
                CsvEscape((point.Confidence * 100.0).ToString("F1")),
                CsvEscape(point.Rating),
                CsvEscape(point.Reason)
            }));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string CsvEscape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }

    private static string CopyIfExists(string? sourcePath, string destinationDirectory, string preferredNameWithoutExtension)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            return string.Empty;

        string ext = Path.GetExtension(sourcePath);
        string destination = Path.Combine(destinationDirectory, preferredNameWithoutExtension + ext);
        File.Copy(sourcePath, destination, overwrite: true);
        return Path.Combine(Path.GetFileName(destinationDirectory), Path.GetFileName(destination)).Replace('\\', '/');
    }

    private static object RectToMetadata(CvRect rect)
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

    private static string BuildReadmeText()
    {
        return
            "RF GaN SAM Sample Detection Diagnostic Package" + Environment.NewLine +
            "=============================================" + Environment.NewLine + Environment.NewLine +
            "Upload this ZIP together with your question when asking for improvements to the sample detection algorithm." + Environment.NewLine + Environment.NewLine +
            "Contents:" + Environment.NewLine +
            "- images/raw_measurement_image.*: raw/measurement image used for final overlay and quantification" + Environment.NewLine +
            "- images/detection_optimized_image.*: optional detection C-scan used only for sample boundary detection" + Environment.NewLine +
            "- masks_and_labels/: optional label/delamination mask files if available" + Environment.NewLine +
            "- debug_steps/: threshold, cleaned mask, candidates, refined sample, TSV overlay, fallback overlay if produced" + Environment.NewLine +
            "- diagnostics_metadata.json: sample paths, detector profile, confidence, warnings, rectangles, polygons and structured per-stage score trace" + Environment.NewLine +
            "- candidate_scores.csv: table shown in the diagnostics UI; contains raw candidate scores and per-step confidence" + Environment.NewLine +
            "- confidence_evolution.csv: normalized 0-100% confidence value for each detector step" + Environment.NewLine +
            "- diagnostics_log.txt: log shown in the diagnostics form" + Environment.NewLine + Environment.NewLine +
            "When reporting an issue, mention which output image is correct/incorrect and what the expected sample boundary should be." + Environment.NewLine;
    }

    private void OpenDebugFolder()
    {
        Directory.CreateDirectory(_debugRoot);
        OpenFile(_debugRoot);
    }

    private static void OpenFile(string path)
    {
        try { Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true }); }
        catch { }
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
        button.BackColor = Color.FromArgb(39, 52, 71);
        button.ForeColor = TextMain;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Border;
        button.UseVisualStyleBackColor = false;
    }

    private static string MakeSafeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "sample" : value.Replace(' ', '_');
    }
}
