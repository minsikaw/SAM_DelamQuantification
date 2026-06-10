using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using CvPoint = OpenCvSharp.Point;

namespace RFGAN.SampleMapper.Services;

public sealed class ClassicalOpenCvDetectionBackend : ICvDetectionBackend
{
    public string BackendType => CvBackendTypes.ClassicalOpenCv;

    public SamDetectionResult Detect(SampleDetectionRequest request, CvModelManifest model)
    {
        string imagePath = request.EffectiveImagePath;
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            return CreateFailure($"Image file was not found: {imagePath}", request.SampleType, model);
        }

        var runner = new ParameterizedSampleDetectionRunner();
        DetectionCalibrationResult calibration;
        UnifiedSampleDetectionPreset? preset = model.GetPresetSnapshot();
        SampleDetectionParameters parameters = model.GetEffectiveParameters();

        if (preset is not null)
        {
            // Keep the imported/model parameters authoritative while preserving geometry from the preset snapshot.
            preset.DetectionParameters = parameters.Clone();
            calibration = runner.Run(imagePath, preset, request.SampleType, request.ManualReferenceRect);
        }
        else
        {
            calibration = runner.Run(imagePath, parameters, request.SampleType, request.ManualReferenceRect);
        }

        using (calibration)
        {
            if (!calibration.Success && request.AllowLegacyFallback)
            {
                SamDetectionResult legacy = RunLegacyFallback(imagePath, request, model, calibration.FailureReason);
                if (legacy.Success)
                    return legacy;
            }

            SamDetectionResult result = ToSamDetectionResult(calibration, request.SampleType, model);

            bool saveStages = request.SaveDiagnostics || model.DiagnosticsPolicy.SaveStagesByDefault;
            if (saveStages && !string.IsNullOrWhiteSpace(request.DiagnosticsOutputDir))
            {
                string output = request.DiagnosticsOutputDir!;
                ParameterizedSampleDetectionRunner.ExportAll(output, calibration, parameters, preset);
                if (model.DiagnosticsPolicy.SaveMetadataSidecar)
                    CvDetectionAuditWriter.WriteResultSidecar(output, result, request, model);
            }

            return result;
        }
    }

    private static SamDetectionResult RunLegacyFallback(string imagePath, SampleDetectionRequest request, CvModelManifest model, string newEngineFailure)
    {
        try
        {
            var cropper = new TsvCropper(request.SampleType)
            {
                SaveDebugOverlays = request.SaveDiagnostics
            };

            SamDetectionResult fallback = cropper.GetDetection(imagePath, request.DiagnosticsOutputDir, request.DiagnosticsBaseName);
            fallback.ModelId = model.ModelId;
            fallback.ModelVersion = model.ModelVersion;
            fallback.ModelConfigHash = model.ConfigHash;
            fallback.ModelBackendType = $"{model.BackendType}+LegacyFallback";
            fallback.ModelConfigPath = model.SourceFile;
            fallback.DetectionTimestamp = DateTime.Now;
            fallback.ManualReviewRecommended = true;
            fallback.Warnings.Add("Parameterized CV model failed and legacy TSV cropper fallback was used. Manual review is recommended.");
            fallback.Warnings.Add("Parameterized failure: " + newEngineFailure);
            fallback.UsedFallbackDetector = true;
            return fallback;
        }
        catch (Exception ex)
        {
            SamDetectionResult failure = CreateFailure($"Parameterized detector failed ({newEngineFailure}) and legacy fallback also failed: {ex.Message}", request.SampleType, model);
            failure.Warnings.Add("Both detector paths failed.");
            return failure;
        }
    }

    private static SamDetectionResult ToSamDetectionResult(DetectionCalibrationResult calibration, SampleType sampleType, CvModelManifest model)
    {
        CvConfidenceBreakdown confidenceBreakdown = ComputeGeometryAwareConfidence(calibration, model);
        double confidence = confidenceBreakdown.FinalConfidence;
        string level = calibration.Success ? model.AcceptancePolicy.ToLevel(confidence) : "Failed";
        bool manualReview = calibration.Success && model.AcceptancePolicy.RequiresManualReview(confidence);

        var result = new SamDetectionResult
        {
            Success = calibration.Success,
            FailureReason = calibration.FailureReason,
            SampleRect = calibration.FinalRect,
            TsvRect = calibration.TsvRect,
            SamplePolygon = calibration.FinalPolygon?.Length >= 3 ? calibration.FinalPolygon : RectToPolygon(calibration.FinalRect),
            SampleMaskAreaPixels = Math.Max(0, calibration.MaskPixelCount),
            Confidence = confidence,
            ConfidenceLevel = level,
            Warnings = calibration.Warnings.ToList(),
            UsedFallbackDetector = false,
            SampleType = sampleType,
            ProfileName = $"{model.DisplayName} ({model.ModelVersion})",
            Diagnostics = BuildDiagnostics(calibration, model),
            ModelId = model.ModelId,
            ModelVersion = model.ModelVersion,
            ModelConfigHash = model.ConfigHash,
            ModelBackendType = model.BackendType,
            ModelConfigPath = model.SourceFile,
            ActivePresetId = model.UnifiedPreset?.Id ?? string.Empty,
            ActivePresetName = model.UnifiedPreset?.PresetName ?? calibration.ActivePresetName,
            DetectionTimestamp = DateTime.Now,
            ManualReviewRecommended = manualReview
        };

        AddConfidenceBreakdownToDiagnostics(result.Diagnostics, confidenceBreakdown);

        if (confidenceBreakdown.GeometryFallbackUsed)
            result.Warnings.Add("Geometry confidence used fallback expected dimensions because the active model/preset does not contain complete normalized reference geometry.");

        if (manualReview)
            result.Warnings.Add($"Confidence {confidence:0.000} is below manual-review threshold {model.AcceptancePolicy.ManualReviewBelow:0.000} for model {model.ModelId} {model.ModelVersion}.");

        return result;
    }

    private static void AddConfidenceBreakdownToDiagnostics(SamDetectionDiagnostics diagnostics, CvConfidenceBreakdown b)
    {
        SamDetectionCandidateSnapshot? candidate = diagnostics.Steps
            .OrderByDescending(s => s.Index)
            .SelectMany(s => s.Candidates)
            .FirstOrDefault();

        if (candidate is null)
            return;

        candidate.Metrics["final_confidence_geometry_weighted"] = b.FinalConfidence;
        candidate.Metrics["geometry_width_height_score"] = b.GeometryScore;
        candidate.Metrics["preset_width_score"] = b.WidthScore;
        candidate.Metrics["preset_height_score"] = b.HeightScore;
        candidate.Metrics["edge_score"] = b.EdgeScore;
        candidate.Metrics["rectangularity_score"] = b.RectangularityScore;
        candidate.Metrics["solidity_score"] = b.SolidityScore;
        candidate.Metrics["batch_stability_score"] = b.BatchConsistencyScore;
        candidate.Metrics["expected_width_norm"] = b.ExpectedWidthNorm;
        candidate.Metrics["expected_height_norm"] = b.ExpectedHeightNorm;
        candidate.Metrics["detected_width_norm"] = b.DetectedWidthNorm;
        candidate.Metrics["detected_height_norm"] = b.DetectedHeightNorm;
        candidate.Notes += $" | geometry-aware confidence={b.FinalConfidence:0.000}; widthScore={b.WidthScore:0.000}; heightScore={b.HeightScore:0.000}";
    }

    private sealed record CvConfidenceBreakdown(
        double FinalConfidence,
        double GeometryScore,
        double WidthScore,
        double HeightScore,
        double EdgeScore,
        double RectangularityScore,
        double SolidityScore,
        double BatchConsistencyScore,
        double ExpectedWidthNorm,
        double ExpectedHeightNorm,
        double DetectedWidthNorm,
        double DetectedHeightNorm,
        bool GeometryFallbackUsed);

    private static CvConfidenceBreakdown ComputeGeometryAwareConfidence(DetectionCalibrationResult calibration, CvModelManifest model)
    {
        CvModelConfidenceWeights weights = model.AcceptancePolicy?.Weights ?? CvModelConfidenceWeights.CreateGeometryDominantDefault();
        double weightSum = Math.Max(0.0001, weights.Sum);
        int imageW = Math.Max(1, calibration.Stages.FirstOrDefault()?.Image.Width ?? 0);
        int imageH = Math.Max(1, calibration.Stages.FirstOrDefault()?.Image.Height ?? 0);
        if ((imageW <= 1 || imageH <= 1) && !string.IsNullOrWhiteSpace(calibration.SourceImagePath) && File.Exists(calibration.SourceImagePath))
        {
            using Mat probe = Cv2.ImRead(calibration.SourceImagePath, ImreadModes.Grayscale);
            if (!probe.Empty())
            {
                imageW = Math.Max(1, probe.Width);
                imageH = Math.Max(1, probe.Height);
            }
        }

        SampleGeometrySettings? geometry = model.UnifiedPreset?.Geometry;
        SampleDetectionParameters parameters = model.GetEffectiveParameters();
        bool fallback = false;

        double expectedWNorm = 0;
        double expectedHNorm = 0;
        if (geometry is not null)
        {
            expectedWNorm = geometry.ExpectedWidthNorm > 0
                ? geometry.ExpectedWidthNorm
                : geometry.ExpectedWidth > 0 && geometry.ReferenceImageWidth > 0
                    ? geometry.ExpectedWidth / (double)Math.Max(1, geometry.ReferenceImageWidth)
                    : 0;
            expectedHNorm = geometry.ExpectedHeightNorm > 0
                ? geometry.ExpectedHeightNorm
                : geometry.ExpectedHeight > 0 && geometry.ReferenceImageHeight > 0
                    ? geometry.ExpectedHeight / (double)Math.Max(1, geometry.ReferenceImageHeight)
                    : 0;
        }

        if (expectedWNorm <= 0 && parameters.ExpectedWidth > 0)
        {
            expectedWNorm = parameters.ExpectedWidth / (double)imageW;
            fallback = true;
        }
        if (expectedHNorm <= 0 && parameters.ExpectedHeight > 0)
        {
            expectedHNorm = parameters.ExpectedHeight / (double)imageH;
            fallback = true;
        }

        double detectedWNorm = calibration.FinalRect.Width / (double)imageW;
        double detectedHNorm = calibration.FinalRect.Height / (double)imageH;

        double widthTol = ResolveToleranceFraction(geometry?.WidthTolerance ?? 0, geometry?.ExpectedWidth ?? 0, parameters.WidthTolerance);
        double heightTol = ResolveToleranceFraction(geometry?.HeightTolerance ?? 0, geometry?.ExpectedHeight ?? 0, parameters.HeightTolerance);

        double widthScore = ScoreDimensionFit(detectedWNorm, expectedWNorm, widthTol);
        double heightScore = ScoreDimensionFit(detectedHNorm, expectedHNorm, heightTol);
        if (expectedWNorm <= 0 || expectedHNorm <= 0)
        {
            widthScore = expectedWNorm <= 0 ? 0.50 : widthScore;
            heightScore = expectedHNorm <= 0 ? 0.50 : heightScore;
            fallback = true;
        }

        double geometryScore = Clamp01(0.5 * widthScore + 0.5 * heightScore);
        double edgeScore = Clamp01(calibration.EdgeStrength);
        double rectangularityScore = Clamp01(calibration.Rectangularity);
        double solidityScore = Clamp01(calibration.Solidity);
        double stabilityScore = Clamp01(0.50 * RectSimilarity(calibration.InitialCandidateRect, calibration.ProjectionRect) +
                                       0.50 * RectSimilarity(calibration.ProjectionRect, calibration.EdgeSnappedRect));

        double final = Clamp01((weights.Geometry * geometryScore +
                                weights.EdgeStrength * edgeScore +
                                weights.Rectangularity * rectangularityScore +
                                weights.Solidity * solidityScore +
                                weights.BatchConsistency * stabilityScore) / weightSum);

        return new CvConfidenceBreakdown(final, geometryScore, widthScore, heightScore, edgeScore, rectangularityScore, solidityScore, stabilityScore, expectedWNorm, expectedHNorm, detectedWNorm, detectedHNorm, fallback);
    }

    private static double ResolveToleranceFraction(int tolerancePixels, int expectedPixels, double fallbackFraction)
    {
        if (tolerancePixels > 0 && expectedPixels > 0)
            return Math.Clamp(tolerancePixels / (double)Math.Max(1, expectedPixels), 0.01, 2.0);
        return Math.Clamp(fallbackFraction, 0.01, 2.0);
    }

    private static double ScoreDimensionFit(double detectedNorm, double expectedNorm, double toleranceFraction)
    {
        if (detectedNorm <= 0 || expectedNorm <= 0)
            return 0.0;
        double relativeError = Math.Abs(detectedNorm - expectedNorm) / Math.Max(0.0001, expectedNorm);
        return Clamp01(1.0 - relativeError / Math.Max(0.0001, toleranceFraction));
    }

    private static double RectSimilarity(Rect a, Rect b)
    {
        if (a.Width <= 0 || a.Height <= 0 || b.Width <= 0 || b.Height <= 0)
            return 0.0;
        double interLeft = Math.Max(a.Left, b.Left);
        double interTop = Math.Max(a.Top, b.Top);
        double interRight = Math.Min(a.Right, b.Right);
        double interBottom = Math.Min(a.Bottom, b.Bottom);
        double interArea = Math.Max(0, interRight - interLeft) * Math.Max(0, interBottom - interTop);
        double unionArea = Math.Max(1, a.Width * a.Height + b.Width * b.Height - interArea);
        return Clamp01(interArea / unionArea);
    }

    private static double Clamp01(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Clamp(value, 0.0, 1.0);

    private static SamDetectionDiagnostics BuildDiagnostics(DetectionCalibrationResult calibration, CvModelManifest model)
    {
        var diagnostics = new SamDetectionDiagnostics
        {
            ProfileName = $"{model.ModelId} {model.ModelVersion}",
            ImageWidth = calibration.Stages.FirstOrDefault()?.Image.Width ?? 0,
            ImageHeight = calibration.Stages.FirstOrDefault()?.Image.Height ?? 0
        };

        foreach (DetectionConfidencePoint point in calibration.ConfidenceEvolution.OrderBy(p => p.Stage))
        {
            diagnostics.Steps.Add(new SamDetectionStep
            {
                Index = point.Stage,
                Name = point.Name,
                Description = $"Candidate count={point.CandidateCount}, confidence={point.Confidence:0.000}",
                Candidates = new List<SamDetectionCandidateSnapshot>
                {
                    new()
                    {
                        CandidateId = $"M{point.Stage:000}",
                        Rank = 1,
                        Source = model.BackendType,
                        Status = point.Stage == calibration.ConfidenceEvolution.Max(p => p.Stage) ? "Final" : "Intermediate",
                        Score = point.Confidence,
                        Rect = point.Roi,
                        Polygon = RectToPolygon(point.Roi),
                        Metrics = new Dictionary<string, double>
                        {
                            ["confidence"] = point.Confidence,
                            ["candidate_count"] = point.CandidateCount
                        },
                        Notes = $"Model={model.ModelId}, Version={model.ModelVersion}, Hash={model.ConfigHash}"
                    }
                }
            });
        }

        if (diagnostics.Steps.Count == 0 && calibration.Success)
        {
            diagnostics.Steps.Add(new SamDetectionStep
            {
                Index = 1,
                Name = "Final ROI",
                Description = "Final ROI produced by parameterized CV model.",
                Candidates = new List<SamDetectionCandidateSnapshot>
                {
                    new()
                    {
                        CandidateId = "M001",
                        Rank = 1,
                        Source = model.BackendType,
                        Status = "Final",
                        Score = calibration.StructuralConfidence,
                        Rect = calibration.FinalRect,
                        Polygon = RectToPolygon(calibration.FinalRect)
                    }
                }
            });
        }

        return diagnostics;
    }

    private static CvPoint[] RectToPolygon(Rect rect) => new[]
    {
        new CvPoint(rect.Left, rect.Top),
        new CvPoint(rect.Right, rect.Top),
        new CvPoint(rect.Right, rect.Bottom),
        new CvPoint(rect.Left, rect.Bottom)
    };

    private static SamDetectionResult CreateFailure(string reason, SampleType sampleType, CvModelManifest model) => new()
    {
        Success = false,
        FailureReason = reason,
        SampleType = sampleType,
        ConfidenceLevel = "Failed",
        ProfileName = $"{model.DisplayName} ({model.ModelVersion})",
        ModelId = model.ModelId,
        ModelVersion = model.ModelVersion,
        ModelConfigHash = model.ConfigHash,
        ModelBackendType = model.BackendType,
        ModelConfigPath = model.SourceFile,
        DetectionTimestamp = DateTime.Now,
        ManualReviewRecommended = true
    };
}
