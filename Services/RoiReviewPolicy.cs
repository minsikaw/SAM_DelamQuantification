using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

/// <summary>
/// Single source of truth for sample ROI review terminology and thresholds.
/// Preset similarity and batch-area deviation are consistency checks, not ML probabilities.
/// </summary>
public static class RoiReviewPolicy
{
    public const double PresetSimilarityManualReviewThreshold = 0.80;
    public const double BatchAutoDetectedMaxDeviationPercent = 15.0;
    public const double BatchReviewRecommendedMaxDeviationPercent = 25.0;

    // Backward-compatible name used by older code paths. It now maps to preset similarity threshold.
    public const double ManualReviewThreshold = PresetSimilarityManualReviewThreshold;

    public const string StatusAutoDetected = "Auto Detected";
    public const string StatusReviewRecommended = "Review recommended";
    public const string StatusManualReviewRequired = "Manual review required";
    public const string StatusManuallyOverridden = "Manually Overridden";
    public const string StatusFailed = "Failed";
    public const string StatusPending = "Detection pending";

    public static bool HasManualOverride(SampleRoiCorrection? correction)
        => correction?.ManualAdjusted == true && correction.HasActiveRect;

    public static bool HasAutoDetectionMetadata(SampleRoiCorrection? correction)
        => correction is not null
           && !correction.ManualAdjusted
           && !string.Equals(correction.DetectionConfidenceLevel, "Failed", StringComparison.OrdinalIgnoreCase)
           && (correction.AutoRect.Width > 1 || correction.ActiveRect.Width > 1 || correction.DetectionConfidence > 0 || !string.IsNullOrWhiteSpace(correction.DetectionConfidenceLevel));

    public static bool IsFailedAutoDetection(SampleRoiCorrection? correction)
        => correction is not null
           && !correction.ManualAdjusted
           && string.Equals(correction.DetectionConfidenceLevel, "Failed", StringComparison.OrdinalIgnoreCase);

    public static bool RequiresManualReview(RoiConfidenceBreakdown? breakdown, double? legacyFallbackScore = null)
    {
        if (breakdown is not null)
        {
            if (string.Equals(breakdown.Level, "Failed", StringComparison.OrdinalIgnoreCase))
                return true;

            if (breakdown.PresetMatchScore is double presetScore)
                return presetScore < PresetSimilarityManualReviewThreshold;

            if (breakdown.AreaDeviationFromBatchPercent is double batchDeviation)
                return Math.Abs(batchDeviation) > BatchReviewRecommendedMaxDeviationPercent;

            return false;
        }

        // Legacy fallback only. New UI should prefer preset similarity or batch deviation.
        return legacyFallbackScore.HasValue && legacyFallbackScore.Value > 0 && legacyFallbackScore.Value < PresetSimilarityManualReviewThreshold;
    }

    public static bool RequiresManualReview(SampleRoiCorrection? correction)
    {
        if (HasManualOverride(correction))
            return false;
        if (IsFailedAutoDetection(correction))
            return true;
        return false;
    }

    public static bool ReviewRecommended(RoiConfidenceBreakdown? breakdown)
    {
        if (breakdown is null || RequiresManualReview(breakdown))
            return false;

        if (breakdown.PresetMatchScore.HasValue)
            return false;

        if (breakdown.AreaDeviationFromBatchPercent is double batchDeviation)
        {
            double abs = Math.Abs(batchDeviation);
            return abs > BatchAutoDetectedMaxDeviationPercent && abs <= BatchReviewRecommendedMaxDeviationPercent;
        }

        return false;
    }

    public static string GetConfidenceLevel(double score)
    {
        if (score >= PresetSimilarityManualReviewThreshold) return "High";
        if (score >= 0.65) return "Medium";
        if (score >= 0.40) return "Low";
        return "Very low";
    }

    public static string GetCardStatus(SampleRoiCorrection? correction, RoiConfidenceBreakdown? breakdown, double? legacyFallbackScore, bool failed)
    {
        if (failed || IsFailedAutoDetection(correction) || string.Equals(breakdown?.Level, "Failed", StringComparison.OrdinalIgnoreCase))
            return StatusFailed;
        if (HasManualOverride(correction))
            return StatusManuallyOverridden;
        if (RequiresManualReview(breakdown, legacyFallbackScore) || RequiresManualReview(correction))
            return StatusManualReviewRequired;
        if (ReviewRecommended(breakdown))
            return StatusReviewRecommended;
        if (breakdown is not null || HasAutoDetectionMetadata(correction))
            return StatusAutoDetected;
        return StatusPending;
    }
}
