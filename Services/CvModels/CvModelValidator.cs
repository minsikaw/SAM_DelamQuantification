using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class CvModelValidator
{
    private static readonly HashSet<string> SupportedBackends = new(StringComparer.OrdinalIgnoreCase)
    {
        CvBackendTypes.ClassicalOpenCv
    };

    public CvModelValidationResult Validate(CvModelManifest? model)
    {
        var result = new CvModelValidationResult();
        if (model is null)
        {
            result.Errors.Add("Model manifest is empty or could not be parsed.");
            return result;
        }

        if (model.SchemaVersion <= 0)
            result.Errors.Add("SchemaVersion must be greater than zero.");
        if (string.IsNullOrWhiteSpace(model.ModelId))
            result.Errors.Add("ModelId is missing.");
        if (string.IsNullOrWhiteSpace(model.ModelVersion))
            result.Errors.Add("ModelVersion is missing.");
        if (string.IsNullOrWhiteSpace(model.BackendType))
            result.Errors.Add("BackendType is missing.");
        else if (!SupportedBackends.Contains(model.BackendType))
            result.Errors.Add($"BackendType '{model.BackendType}' is not supported by this build. Supported: {string.Join(", ", SupportedBackends)}.");

        if (!Enum.TryParse<SampleType>(model.SampleType, true, out _))
            result.Errors.Add($"SampleType '{model.SampleType}' is invalid.");

        ValidateAcceptancePolicy(model.AcceptancePolicy, result);
        ValidateParameters(model.Parameters ?? model.UnifiedPreset?.DetectionParameters, result);
        ValidateGeometry(model.UnifiedPreset, result);

        if (model.UnifiedPreset is null && model.Parameters is null)
            result.Errors.Add("No Parameters or UnifiedPreset section was found. The model has no detection recipe.");

        if (string.IsNullOrWhiteSpace(model.DisplayName))
            result.Warnings.Add("DisplayName is empty; ModelId will be used in the UI.");
        if (model.UnifiedPreset is null)
            result.Warnings.Add("No UnifiedPreset geometry was embedded; detector will run with parameter-only geometry priors.");

        return result;
    }

    private static void ValidateAcceptancePolicy(CvModelAcceptancePolicy? p, CvModelValidationResult result)
    {
        if (p is null)
        {
            result.Errors.Add("AcceptancePolicy is missing.");
            return;
        }

        ValidateUnitRange(p.HighConfidence, nameof(p.HighConfidence), result);
        ValidateUnitRange(p.MediumConfidence, nameof(p.MediumConfidence), result);
        ValidateUnitRange(p.ManualReviewBelow, nameof(p.ManualReviewBelow), result);
        ValidateUnitRange(p.FailBelow, nameof(p.FailBelow), result);

        if (p.HighConfidence < p.MediumConfidence)
            result.Errors.Add("HighConfidence must be greater than or equal to MediumConfidence.");
        if (p.MediumConfidence < p.FailBelow)
            result.Errors.Add("MediumConfidence must be greater than or equal to FailBelow.");
        if (p.ManualReviewBelow < p.FailBelow)
            result.Warnings.Add("ManualReviewBelow is lower than FailBelow. Failed detections may not be flagged separately for review.");

        ValidateConfidenceWeights(p.Weights, result);
    }


    private static void ValidateConfidenceWeights(CvModelConfidenceWeights? weights, CvModelValidationResult result)
    {
        if (weights is null)
        {
            result.Errors.Add("Confidence weights are missing.");
            return;
        }

        ValidateUnitRange(weights.Geometry, nameof(weights.Geometry), result);
        ValidateUnitRange(weights.EdgeStrength, nameof(weights.EdgeStrength), result);
        ValidateUnitRange(weights.Rectangularity, nameof(weights.Rectangularity), result);
        ValidateUnitRange(weights.Solidity, nameof(weights.Solidity), result);
        ValidateUnitRange(weights.BatchConsistency, nameof(weights.BatchConsistency), result);

        double sum = weights.Sum;
        if (sum <= 0)
            result.Errors.Add("Confidence weights must have a positive sum.");
        else if (Math.Abs(sum - 1.0) > 0.05)
            result.Warnings.Add($"Confidence weights sum to {sum:0.###}; they will be normalized during scoring.");

        if (weights.Geometry < 0.30)
            result.Warnings.Add("Geometry confidence weight is below 0.30. For SAM delam quantification, width/height preset fit should normally dominate confidence.");
    }

    private static void ValidateParameters(SampleDetectionParameters? p, CvModelValidationResult result)
    {
        if (p is null)
        {
            result.Errors.Add("Detection parameters are missing.");
            return;
        }

        if (p.LowerPercentile < 0 || p.LowerPercentile > 100)
            result.Errors.Add("LowerPercentile must be within 0..100.");
        if (p.UpperPercentile < 0 || p.UpperPercentile > 100)
            result.Errors.Add("UpperPercentile must be within 0..100.");
        if (p.NormalizeMode == SampleDetectionNormalizeMode.Percentile && p.UpperPercentile <= p.LowerPercentile)
            result.Errors.Add("UpperPercentile must be greater than LowerPercentile for percentile normalization.");

        if (p.EnableClahe)
        {
            if (p.ClaheClipLimit <= 0 || p.ClaheClipLimit > 20)
                result.Errors.Add("ClaheClipLimit must be within 0..20.");
            if (p.ClaheTileGridSize < 2 || p.ClaheTileGridSize > 64)
                result.Errors.Add("ClaheTileGridSize must be within 2..64.");
        }

        ValidateOddKernel(p.BlurKernelSize, nameof(p.BlurKernelSize), result, allowOne: true);
        ValidateOddKernel(p.OpenKernelSize, nameof(p.OpenKernelSize), result, allowOne: true);
        ValidateOddKernel(p.CloseKernelSize, nameof(p.CloseKernelSize), result, allowOne: true);
        ValidateOddKernel(p.AdaptiveBlockSize, nameof(p.AdaptiveBlockSize), result, allowOne: false);

        if (p.ManualThresholdValue < 0 || p.ManualThresholdValue > 255)
            result.Errors.Add("ManualThresholdValue must be within 0..255.");
        ValidateUnitRange(p.MinAreaFraction, nameof(p.MinAreaFraction), result);
        ValidateUnitRange(p.MaxAreaFraction, nameof(p.MaxAreaFraction), result);
        if (p.MaxAreaFraction <= p.MinAreaFraction)
            result.Errors.Add("MaxAreaFraction must be greater than MinAreaFraction.");

        if (p.MinWidth < 1 || p.MinHeight < 1)
            result.Errors.Add("MinWidth and MinHeight must be positive.");
        ValidateUnitRange(p.MinSolidity, nameof(p.MinSolidity), result);
        ValidateUnitRange(p.MinRectangularity, nameof(p.MinRectangularity), result);
        if (p.AspectRatioMin <= 0 || p.AspectRatioMax <= p.AspectRatioMin)
            result.Errors.Add("AspectRatioMin/AspectRatioMax are invalid.");

        ValidateUnitRange(p.WidthTolerance, nameof(p.WidthTolerance), result, max: 2.0);
        ValidateUnitRange(p.HeightTolerance, nameof(p.HeightTolerance), result, max: 2.0);
        ValidateUnitRange(p.OccupancyThreshold, nameof(p.OccupancyThreshold), result);
        ValidateUnitRange(p.MaxShrinkFractionPerSide, nameof(p.MaxShrinkFractionPerSide), result);
        ValidateUnitRange(p.SnapStrength, nameof(p.SnapStrength), result);

        if (p.SearchRadius < 0 || p.SearchRadius > 2000)
            result.Errors.Add("SearchRadius must be within 0..2000 pixels.");
        if (p.SearchBandWidth < 1 || p.SearchBandWidth > 1000)
            result.Errors.Add("SearchBandWidth must be within 1..1000 pixels.");
        if (p.MaxSnapDistance < 0 || p.MaxSnapDistance > 2000)
            result.Errors.Add("MaxSnapDistance must be within 0..2000 pixels.");

        if (p.ExpectedWidth < 0 || p.ExpectedHeight < 0)
            result.Errors.Add("ExpectedWidth/ExpectedHeight cannot be negative.");
        if ((p.ExpectedWidth == 0) != (p.ExpectedHeight == 0))
            result.Warnings.Add("Only one expected dimension is set. Preset-size snapping may be unstable.");
    }

    private static void ValidateGeometry(UnifiedSampleDetectionPreset? preset, CvModelValidationResult result)
    {
        if (preset?.Geometry is null)
            return;

        var g = preset.Geometry;
        if (g.ExpectedWidth < 0 || g.ExpectedHeight < 0)
            result.Errors.Add("Geometry ExpectedWidth/ExpectedHeight cannot be negative.");
        if (g.ExpectedWidthNorm < 0 || g.ExpectedWidthNorm > 1 || g.ExpectedHeightNorm < 0 || g.ExpectedHeightNorm > 1)
            result.Errors.Add("Geometry ExpectedWidthNorm/ExpectedHeightNorm must be within 0..1.");
        if (g.WidthTolerance < 0 || g.HeightTolerance < 0)
            result.Errors.Add("Geometry WidthTolerance/HeightTolerance cannot be negative.");
        if (g.ExpectedWidth <= 0 || g.ExpectedHeight <= 0)
            result.Warnings.Add("Geometry does not contain positive expected sample width and height in pixels. Resolution-normalized confidence may be less reliable.");
        if ((g.ExpectedWidthNorm <= 0 || g.ExpectedHeightNorm <= 0) && (g.ReferenceImageWidth <= 0 || g.ReferenceImageHeight <= 0))
            result.Warnings.Add("Geometry does not contain normalized sample width/height or reference image resolution. The detector will fall back to absolute pixel scoring.");

        foreach (SpecialRelativeRoi roi in g.SpecialRois.Where(r => r.Enabled))
        {
            if (roi.RelativeWidth <= 0 || roi.RelativeHeight <= 0)
                result.Errors.Add($"Special ROI '{roi.Name}' has non-positive relative width/height.");
            if (roi.RelativeX < 0 || roi.RelativeY < 0 || roi.RelativeX + roi.RelativeWidth > 1.0 || roi.RelativeY + roi.RelativeHeight > 1.0)
                result.Errors.Add($"Special ROI '{roi.Name}' must stay inside the outer sample ROI in relative coordinates.");
        }
    }

    private static void ValidateOddKernel(int value, string name, CvModelValidationResult result, bool allowOne)
    {
        int min = allowOne ? 1 : 3;
        if (value < min)
        {
            result.Errors.Add($"{name} must be >= {min}.");
            return;
        }
        if (value % 2 == 0)
            result.Errors.Add($"{name} must be an odd number.");
    }

    private static void ValidateUnitRange(double value, string name, CvModelValidationResult result, double min = 0.0, double max = 1.0)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
            result.Errors.Add($"{name} must be within {min:0.###}..{max:0.###}.");
    }
}
