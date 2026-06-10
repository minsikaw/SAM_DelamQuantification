using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using DrawingRect = System.Drawing.Rectangle;

namespace RFGAN.SampleMapper.Services;

public sealed class RoiDetectionRecord
{
    public string Project { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public Size ImageSize { get; set; } = Size.Empty;
    public DrawingRect AutoRect { get; set; } = DrawingRect.Empty;
    public SamDetectionResult? Detection { get; set; }
    public bool Success => Detection?.Success == true && AutoRect.Width > 1 && AutoRect.Height > 1;
    public string FailureReason { get; set; } = string.Empty;

    public double Area => Math.Max(0, AutoRect.Width) * Math.Max(0, AutoRect.Height);
    public double AspectRatio => AutoRect.Height > 0 ? AutoRect.Width / (double)AutoRect.Height : 0;
    public double AreaFraction => ImageSize.Width > 0 && ImageSize.Height > 0 ? Area / (ImageSize.Width * (double)ImageSize.Height) : 0;
    public double WidthFraction => ImageSize.Width > 0 ? AutoRect.Width / (double)ImageSize.Width : 0;
    public double HeightFraction => ImageSize.Height > 0 ? AutoRect.Height / (double)ImageSize.Height : 0;
}

public sealed class RoiBatchStatistics
{
    public int Count { get; set; }
    public double MeanArea { get; set; }
    public double MedianArea { get; set; }
    public double AreaStdDev { get; set; }
    public double AreaMadSigma { get; set; }
    public double MedianAspectRatio { get; set; }
    public double AspectMadSigma { get; set; }
    public double MinArea { get; set; }
    public double MaxArea { get; set; }

    public bool HasEnoughSamples => Count >= 3 && MedianArea > 0;
}

public sealed class RoiHistogramBin
{
    public double Start { get; set; }
    public double End { get; set; }
    public int Count { get; set; }
}

public sealed class RoiConfidenceBreakdown
{
    /// <summary>
    /// Preset similarity score when a preset exists. Batch mode also stores a consistency score here for backward compatibility,
    /// but UI must not label this as detector confidence.
    /// </summary>
    public double Score { get; set; }
    public string Level { get; set; } = "Pending";
    public string Summary { get; set; } = string.Empty;
    public string PresetName { get; set; } = string.Empty;
    public bool HasPreset => !string.IsNullOrWhiteSpace(PresetName);

    public double? PresetMatchScore { get; set; }
    public double? BatchConsistencyScore { get; set; }
    public double? DetectorStructuralScore { get; set; }
    public double? AspectScore { get; set; }

    public double? PresetExpectedArea { get; set; }
    public double? AreaDeviationFromPresetPercent { get; set; }
    public double? WidthDeviationFromPresetPercent { get; set; }
    public double? HeightDeviationFromPresetPercent { get; set; }
    public double? AspectDeviationFromPresetPercent { get; set; }

    public double? BatchMedianArea { get; set; }
    public double? AreaDeviationFromBatchPercent { get; set; }
    public double? AreaRobustZ { get; set; }

    public List<string> Reasons { get; set; } = new();

    public string CardText
    {
        get
        {
            if (PresetMatchScore.HasValue)
                return $"Preset similarity: {PresetMatchScore.Value:P0}";
            if (AreaDeviationFromBatchPercent.HasValue)
                return $"Batch area: {AreaDeviationFromBatchPercent.Value:+0.0;-0.0;0.0}% from median";
            return "Area check: pending";
        }
    }

    public string ToDetailText()
    {
        var lines = new List<string>();

        if (HasPreset)
        {
            lines.Add($"Preset: {PresetName}");
            if (PresetMatchScore.HasValue)
                lines.Add($"Preset similarity: {PresetMatchScore.Value:P0}");
            if (AreaDeviationFromPresetPercent.HasValue)
                lines.Add($"Preset area deviation: {AreaDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}%");
            if (WidthDeviationFromPresetPercent.HasValue && HeightDeviationFromPresetPercent.HasValue)
                lines.Add($"Preset W/H deviation: {WidthDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}% / {HeightDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}%");
        }
        else if (AreaDeviationFromBatchPercent.HasValue)
        {
            lines.Add($"Batch area deviation: {AreaDeviationFromBatchPercent.Value:+0.0;-0.0;0.0}% from median");
        }
        else
        {
            lines.Add("No preset or stable batch-area reference available.");
        }

        if (BatchMedianArea.HasValue)
            lines.Add($"Batch median area: {BatchMedianArea.Value:N0} px²");

        if (!string.IsNullOrWhiteSpace(Summary))
            lines.Add(Summary);

        if (Reasons.Count > 0)
            lines.Add("Reason: " + string.Join(" | ", Reasons.Take(3)));

        return string.Join("\r\n", lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    }
}

public static class RoiConfidenceService
{
    public static RoiBatchStatistics BuildBatchStatistics(IEnumerable<RoiDetectionRecord> records)
    {
        var valid = records.Where(r => r.Success && r.Area > 0).ToList();
        var stats = new RoiBatchStatistics { Count = valid.Count };
        if (valid.Count == 0)
            return stats;

        var areas = valid.Select(r => r.Area).OrderBy(v => v).ToArray();
        var aspects = valid.Select(r => r.AspectRatio).Where(v => v > 0).OrderBy(v => v).ToArray();
        stats.MinArea = areas.First();
        stats.MaxArea = areas.Last();
        stats.MeanArea = areas.Average();
        stats.MedianArea = Median(areas);
        stats.AreaStdDev = StdDev(areas, stats.MeanArea);
        stats.AreaMadSigma = RobustSigma(areas, stats.MedianArea);
        stats.MedianAspectRatio = aspects.Length > 0 ? Median(aspects) : 0;
        stats.AspectMadSigma = aspects.Length > 0 ? RobustSigma(aspects, stats.MedianAspectRatio) : 0;
        return stats;
    }

    public static List<RoiHistogramBin> BuildHistogram(IEnumerable<RoiDetectionRecord> records, int binCount = 12)
    {
        var areas = records.Where(r => r.Success && r.Area > 0).Select(r => r.Area).OrderBy(v => v).ToArray();
        var bins = new List<RoiHistogramBin>();
        if (areas.Length == 0)
            return bins;

        double min = areas.First();
        double max = areas.Last();
        if (Math.Abs(max - min) < 1e-6)
        {
            bins.Add(new RoiHistogramBin { Start = min * 0.95, End = max * 1.05 + 1, Count = areas.Length });
            return bins;
        }

        binCount = Math.Clamp(binCount, 4, 30);
        double step = (max - min) / binCount;
        for (int i = 0; i < binCount; i++)
            bins.Add(new RoiHistogramBin { Start = min + i * step, End = i == binCount - 1 ? max + 0.001 : min + (i + 1) * step, Count = 0 });

        foreach (double area in areas)
        {
            int idx = Math.Clamp((int)Math.Floor((area - min) / step), 0, bins.Count - 1);
            bins[idx].Count++;
        }
        return bins;
    }

    public static RoiConfidenceBreakdown Evaluate(RoiDetectionRecord record, SampleType sampleType, RoiBatchStatistics? batchStats)
    {
        if (!record.Success)
        {
            return new RoiConfidenceBreakdown
            {
                Score = 0,
                Level = "Failed",
                Summary = string.IsNullOrWhiteSpace(record.FailureReason) ? "Automatic ROI detection failed." : record.FailureReason,
                Reasons = new List<string> { "No valid sample rectangle was produced." }
            };
        }

        SamplePreset? preset = ChooseBestPreset(sampleType, record);
        return Evaluate(record, preset, batchStats);
    }

    public static RoiConfidenceBreakdown Evaluate(RoiDetectionRecord record, SamplePreset? preset, RoiBatchStatistics? batchStats)
    {
        var breakdown = new RoiConfidenceBreakdown();
        var reasons = breakdown.Reasons;

        double detectorScore = Math.Clamp(record.Detection?.Confidence ?? 0.0, 0.0, 1.0);
        breakdown.DetectorStructuralScore = detectorScore;

        double? presetScore = null;
        double? batchScore = null;
        double? aspectScore = null;

        if (preset is not null && record.ImageSize.Width > 0 && record.ImageSize.Height > 0)
        {
            double expectedW = Math.Max(1.0, preset.NormWidth * record.ImageSize.Width);
            double expectedH = Math.Max(1.0, preset.NormHeight * record.ImageSize.Height);
            double expectedArea = expectedW * expectedH;
            double expectedAspect = expectedH > 0 ? expectedW / expectedH : 0;
            double tolerance = Math.Clamp(preset.ToleranceFraction <= 0 ? 0.10 : preset.ToleranceFraction, 0.02, 0.50);

            double areaDev = SafeRelativeDeviation(record.Area, expectedArea);
            double widthDev = SafeRelativeDeviation(record.AutoRect.Width, expectedW);
            double heightDev = SafeRelativeDeviation(record.AutoRect.Height, expectedH);
            double aspectDev = expectedAspect > 0 ? SafeRelativeDeviation(record.AspectRatio, expectedAspect) : 0;

            breakdown.PresetName = preset.Name;
            breakdown.PresetExpectedArea = expectedArea;
            breakdown.AreaDeviationFromPresetPercent = areaDev * 100.0;
            breakdown.WidthDeviationFromPresetPercent = widthDev * 100.0;
            breakdown.HeightDeviationFromPresetPercent = heightDev * 100.0;
            breakdown.AspectDeviationFromPresetPercent = aspectDev * 100.0;

            double areaScore = DeviationToScore(Math.Abs(areaDev), tolerance);
            double widthScore = DeviationToScore(Math.Abs(widthDev), tolerance);
            double heightScore = DeviationToScore(Math.Abs(heightDev), tolerance);
            double presetAspectScore = DeviationToScore(Math.Abs(aspectDev), Math.Max(0.04, tolerance * 0.85));
            presetScore = 0.44 * areaScore + 0.22 * widthScore + 0.22 * heightScore + 0.12 * presetAspectScore;
            aspectScore = presetAspectScore;

            if (presetScore >= RoiReviewPolicy.PresetSimilarityManualReviewThreshold)
                reasons.Add($"Detected ROI is similar to preset '{preset.Name}'.");
            else
                reasons.Add($"Preset similarity is below {RoiReviewPolicy.PresetSimilarityManualReviewThreshold:P0}; check the boundary manually.");
        }

        if (batchStats?.HasEnoughSamples == true && batchStats.MedianArea > 0)
        {
            double areaDevBatch = SafeRelativeDeviation(record.Area, batchStats.MedianArea);
            double sigma = batchStats.AreaMadSigma > 1 ? batchStats.AreaMadSigma : Math.Max(1, batchStats.MedianArea * 0.03);
            double robustZ = Math.Abs(record.Area - batchStats.MedianArea) / sigma;
            batchScore = ZToScore(robustZ);
            breakdown.BatchMedianArea = batchStats.MedianArea;
            breakdown.AreaDeviationFromBatchPercent = areaDevBatch * 100.0;
            breakdown.AreaRobustZ = robustZ;

            double absDev = Math.Abs(areaDevBatch * 100.0);
            if (!presetScore.HasValue)
            {
                if (absDev <= RoiReviewPolicy.BatchAutoDetectedMaxDeviationPercent)
                    reasons.Add($"ROI area is within ±{RoiReviewPolicy.BatchAutoDetectedMaxDeviationPercent:0}% of the batch median.");
                else if (absDev <= RoiReviewPolicy.BatchReviewRecommendedMaxDeviationPercent)
                    reasons.Add($"ROI area deviates {absDev:0.0}% from the batch median; review is recommended.");
                else
                    reasons.Add($"ROI area deviates {absDev:0.0}% from the batch median; manual review is required.");
            }

            if (batchStats.MedianAspectRatio > 0)
            {
                double aspectSigma = batchStats.AspectMadSigma > 0.01 ? batchStats.AspectMadSigma : Math.Max(0.01, batchStats.MedianAspectRatio * 0.03);
                double aspectZ = Math.Abs(record.AspectRatio - batchStats.MedianAspectRatio) / aspectSigma;
                double batchAspectScore = ZToScore(aspectZ);
                aspectScore = aspectScore.HasValue ? 0.6 * aspectScore.Value + 0.4 * batchAspectScore : batchAspectScore;
            }
        }
        else if (!presetScore.HasValue)
        {
            reasons.Add("No preset is active and there are not enough valid samples to calculate a stable batch median.");
        }

        breakdown.PresetMatchScore = presetScore;
        breakdown.BatchConsistencyScore = batchScore;
        breakdown.AspectScore = aspectScore;

        if (presetScore.HasValue)
        {
            breakdown.Score = Math.Clamp(presetScore.Value, 0, 1);
            breakdown.Level = breakdown.Score >= RoiReviewPolicy.PresetSimilarityManualReviewThreshold
                ? "Preset match OK"
                : "Preset mismatch";
        }
        else if (breakdown.AreaDeviationFromBatchPercent.HasValue)
        {
            breakdown.Score = Math.Clamp(batchScore ?? 0, 0, 1);
            double abs = Math.Abs(breakdown.AreaDeviationFromBatchPercent.Value);
            if (abs <= RoiReviewPolicy.BatchAutoDetectedMaxDeviationPercent)
                breakdown.Level = RoiReviewPolicy.StatusAutoDetected;
            else if (abs <= RoiReviewPolicy.BatchReviewRecommendedMaxDeviationPercent)
                breakdown.Level = RoiReviewPolicy.StatusReviewRecommended;
            else
                breakdown.Level = RoiReviewPolicy.StatusManualReviewRequired;
        }
        else
        {
            breakdown.Score = 0;
            breakdown.Level = "Pending";
        }

        breakdown.Summary = BuildSummary(breakdown);
        return breakdown;
    }

    public static SamplePreset? ChooseBestPreset(SampleType sampleType, RoiDetectionRecord record)
    {
        var presets = PresetManager.GetActivePresetsForType(sampleType);
        if (presets.Count == 0 || record.ImageSize.Width <= 0 || record.ImageSize.Height <= 0 || record.Area <= 0)
            return null;

        return presets
            .Select(p => new
            {
                Preset = p,
                Error = PresetDistance(p, record)
            })
            .OrderBy(x => x.Error)
            .FirstOrDefault()?.Preset;
    }

    private static double PresetDistance(SamplePreset preset, RoiDetectionRecord record)
    {
        double expectedAreaFrac = Math.Max(1e-9, preset.AreaFraction);
        double expectedAspect = preset.AspectRatio > 0 ? preset.AspectRatio : 1.0;
        double areaErr = Math.Abs(SafeRelativeDeviation(record.AreaFraction, expectedAreaFrac));
        double aspectErr = Math.Abs(SafeRelativeDeviation(record.AspectRatio, expectedAspect));
        double widthErr = Math.Abs(SafeRelativeDeviation(record.WidthFraction, Math.Max(1e-9, preset.NormWidth)));
        double heightErr = Math.Abs(SafeRelativeDeviation(record.HeightFraction, Math.Max(1e-9, preset.NormHeight)));
        return 0.45 * areaErr + 0.25 * aspectErr + 0.15 * widthErr + 0.15 * heightErr;
    }

    private static string BuildSummary(RoiConfidenceBreakdown b)
    {
        if (b.Level == "Failed")
            return b.Summary;
        if (b.HasPreset)
            return b.AreaDeviationFromPresetPercent.HasValue
                ? $"Preset-based geometry check ({b.AreaDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}% area deviation)."
                : "Preset-based geometry check.";
        if (b.AreaDeviationFromBatchPercent.HasValue)
            return $"Batch-median area check ({b.AreaDeviationFromBatchPercent.Value:+0.0;-0.0;0.0}% from median).";
        return "No active preset and no stable batch median available.";
    }

    private static double DeviationToScore(double absRelativeDeviation, double tolerance)
    {
        tolerance = Math.Clamp(tolerance, 0.02, 0.50);
        if (absRelativeDeviation <= tolerance)
            return 1.0 - 0.25 * (absRelativeDeviation / tolerance);
        if (absRelativeDeviation <= 3.0 * tolerance)
            return 0.75 * (1.0 - ((absRelativeDeviation - tolerance) / (2.0 * tolerance)));
        return 0.0;
    }

    private static double ZToScore(double robustZ)
    {
        robustZ = Math.Max(0, robustZ);
        if (robustZ <= 1.0)
            return 1.0 - 0.20 * robustZ;
        if (robustZ <= 2.0)
            return 0.80 - 0.25 * (robustZ - 1.0);
        if (robustZ <= 3.0)
            return 0.55 - 0.35 * (robustZ - 2.0);
        return Math.Max(0.05, 0.20 - 0.04 * (robustZ - 3.0));
    }

    private static double SafeRelativeDeviation(double actual, double expected)
        => Math.Abs(expected) < 1e-9 ? 0 : (actual - expected) / expected;

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
            return 0;
        int mid = values.Count / 2;
        return values.Count % 2 == 1 ? values[mid] : (values[mid - 1] + values[mid]) / 2.0;
    }

    private static double RobustSigma(IReadOnlyList<double> sortedValues, double median)
    {
        if (sortedValues.Count == 0)
            return 0;
        var deviations = sortedValues.Select(v => Math.Abs(v - median)).OrderBy(v => v).ToArray();
        double mad = Median(deviations);
        return mad > 0 ? 1.4826 * mad : 0;
    }

    private static double StdDev(IReadOnlyList<double> values, double mean)
    {
        if (values.Count <= 1)
            return 0;
        double variance = values.Sum(v => Math.Pow(v - mean, 2)) / (values.Count - 1);
        return Math.Sqrt(Math.Max(0, variance));
    }
}
