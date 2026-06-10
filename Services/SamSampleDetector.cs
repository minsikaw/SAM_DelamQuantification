using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RFGAN.SampleMapper.Services;

public sealed class SamSampleDetector
{
    private readonly SamDetectionProfile _profile;
    private readonly SampleType _sampleType;
    private readonly List<SamplePreset>? _presetOverride;
    private List<SamplePreset> _presetsForType;

    private sealed class Candidate
    {
        public string DiagnosticId { get; set; } = string.Empty;
        public OpenCvSharp.Point[] Contour { get; set; } = Array.Empty<OpenCvSharp.Point>();
        public Rect Rect { get; set; }
        public double ContourArea { get; set; }
        public double Solidity { get; set; }
        public double Extent { get; set; }
        public double CenterScore { get; set; }
        public bool TouchesBorder { get; set; }
        public bool InTopBand { get; set; }
        public double AspectRatio { get; set; }
        public double PresetFitScore { get; set; }
        public double PresetOversizePenalty { get; set; }
        public string PresetFitSummary { get; set; } = string.Empty;
        public double Score { get; set; }
    }

    private sealed class PresetFitInfo
    {
        public bool HasPreset { get; set; }
        public double FitScore { get; set; } = 1.0;
        public double OversizePenalty { get; set; }
        public bool HardOversize { get; set; }
        public string Summary { get; set; } = "no preset";
    }

    public SamSampleDetector(SamDetectionProfile profile)
        : this(profile, presetOverride: null)
    {
    }

    public SamSampleDetector(SamDetectionProfile profile, IEnumerable<SamplePreset>? presetOverride)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _presetOverride = presetOverride?.ToList();

        _sampleType = profile.Name.Contains("RFGaN", StringComparison.OrdinalIgnoreCase)
            ? SampleType.RfGanWithTsv
            : SampleType.GenericSam;

        _presetsForType = _presetOverride is not null
            ? _presetOverride.ToList()
            : PresetManager.GetActivePresetsForType(_sampleType);

        LoggerHelper.Information(
            "SAM DETECTOR: Initialized with profile '{Profile}'. ActivePresetSelection={Selection}. Loaded {PresetCount} active preset(s) for {SampleType}. OverridePresets={OverridePresets}",
            _profile.Name, PresetManager.GetActivePresetSelection(_sampleType), _presetsForType.Count, _sampleType, _presetOverride is not null);
    }

    public SamDetectionResult Detect(Mat gray, string? debugOutputDir = null, string? debugBaseName = null)
    {
        if (gray is null || gray.Empty())
        {
            return new SamDetectionResult
            {
                Success = false,
                FailureReason = "Input image is empty.",
                ProfileName = _profile.Name
            };
        }

        string baseName = string.IsNullOrWhiteSpace(debugBaseName) ? "sample" : debugBaseName;
        var diagnostics = new SamDetectionDiagnostics
        {
            ProfileName = _profile.Name,
            ImageWidth = gray.Cols,
            ImageHeight = gray.Rows
        };

        try
        {
            RefreshActivePresets();

            using var img8Base = ToUint8(gray);
            using var img8 = _profile.UseLocalContrastNormalization
                ? NormalizeContrast(img8Base)
                : img8Base.Clone();

            using var blur = new Mat();
            Cv2.GaussianBlur(img8, blur, new OpenCvSharp.Size(5, 5), 0);

            using var threshold = new Mat();
            Cv2.Threshold(blur, threshold, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            if (Cv2.CountNonZero(threshold) > gray.Rows * gray.Cols * 0.60)
                Cv2.BitwiseNot(threshold, threshold);

            int openK = MakeOddKernel(gray.Size(), _profile.OpenKernelFraction, minimum: 3);
            int closeK = MakeOddKernel(gray.Size(), _profile.CloseKernelFraction, minimum: 7);

            using var openKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(openK, openK));
            using var closeKernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(closeK, closeK));

            using var opened = new Mat();
            using var cleaned = new Mat();

            Cv2.MorphologyEx(threshold, opened, MorphTypes.Open, openKernel, iterations: 1);
            Cv2.MorphologyEx(opened, cleaned, MorphTypes.Close, closeKernel, iterations: 1);

            if (_profile.RemoveBorderConnectedForeground)
                RemoveBorderConnectedForeground(cleaned);

            ApplyNuisanceZoneSuppression(cleaned, gray.Size());

            Cv2.FindContours(cleaned, out OpenCvSharp.Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

            if (debugOutputDir is not null)
            {
                Directory.CreateDirectory(debugOutputDir);
                threshold.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_01_threshold.png"));
                cleaned.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_02_cleaned.png"));
            }

            diagnostics.Steps.Add(new SamDetectionStep
            {
                Index = 1,
                Name = "Preprocessing",
                Description = $"Contrast normalization, Otsu thresholding, morphology, nuisance-zone suppression. Contours after cleanup: {contours.Length}."
            });

            if (contours.Length == 0)
            {
                LoggerHelper.Warning("SAM DETECTOR: No contours found after artifact suppression. Profile={Profile}", _profile.Name);
            }

            var candidates = ScoreCandidates(gray.Size(), contours);
            AssignDiagnosticIds(candidates, "C");
            AddCandidateStep(diagnostics, 2, "Contour candidate scoring",
                "External contours found in the cleaned binary mask and scored using area, solidity, extent, center position, aspect ratio and preset fit.",
                candidates, gray.Size());

            if (debugOutputDir is not null)
                SaveCandidateDebugImage(img8, candidates, debugOutputDir, baseName);

            Candidate? bestCandidate = candidates.OrderByDescending(c => c.Score).FirstOrDefault();
            Candidate? second = candidates.OrderByDescending(c => c.Score).Skip(1).FirstOrDefault();
            bool usedFallbackDetector = false;
            double fallbackScore = double.NegativeInfinity;

            if (bestCandidate is null ||
                ComputeConfidence(bestCandidate.Score, second?.Score ?? (bestCandidate.Score - 0.25)) < _profile.LowConfidenceFallbackTrigger)
            {
                if (TryFindGlobalPresetWindow(img8, gray.Size(), out Rect fallbackRect, out fallbackScore))
                {
                    Candidate fallbackCandidate = BuildCandidateFromRect(fallbackRect, gray.Size(), fallbackScore);
                    fallbackCandidate.DiagnosticId = "G001";
                    AddCandidateStep(diagnostics, 3, "Global preset-window fallback",
                        "Fallback searched the full image for the best sample-sized rectangle based on preset geometry, border edges, contrast, foreground occupancy and internal structure.",
                        new[] { fallbackCandidate }, gray.Size());

                    if (bestCandidate is null || fallbackCandidate.Score > bestCandidate.Score ||
                        ComputeConfidence(bestCandidate.Score, second?.Score ?? (bestCandidate.Score - 0.25)) < _profile.MediumConfidenceThreshold)
                    {
                        bestCandidate = fallbackCandidate;
                        usedFallbackDetector = true;
                        LoggerHelper.Information(
                            "SAM DETECTOR: Global preset-window fallback selected. Rect={X},{Y},{W},{H}, Score={Score:F3}",
                            fallbackRect.X, fallbackRect.Y, fallbackRect.Width, fallbackRect.Height, fallbackScore);
                    }
                }
            }

            // Last-resort structural fallback for noisy SAM gates:
            // If threshold/morphology removed the sample, search the original detection image
            // for a sample-sized rectangle with strong borders and internal vertical RF-GaN structure.
            if (bestCandidate is null ||
                ComputeConfidence(bestCandidate.Score, second?.Score ?? (bestCandidate.Score - 0.25)) < _profile.LowConfidenceFallbackTrigger)
            {
                if (TryFindStructuralSampleWindow(img8, gray.Size(), debugOutputDir, baseName, out Rect structuralRect, out double structuralScore))
                {
                    Candidate structuralCandidate = BuildCandidateFromRect(structuralRect, gray.Size(), structuralScore);
                    structuralCandidate.DiagnosticId = "S001";
                    structuralCandidate.PresetFitSummary = "structural edge/texture fallback; " + structuralCandidate.PresetFitSummary;
                    AddCandidateStep(diagnostics, 4, "Structural fallback",
                        "Last-resort rectangular search using Sobel/Canny edge energy, internal vertical TSV-like structure, local contrast, texture and position prior.",
                        new[] { structuralCandidate }, gray.Size());

                    if (bestCandidate is null || structuralCandidate.Score > bestCandidate.Score ||
                        ComputeConfidence(bestCandidate.Score, second?.Score ?? (bestCandidate.Score - 0.25)) < _profile.MediumConfidenceThreshold)
                    {
                        bestCandidate = structuralCandidate;
                        usedFallbackDetector = true;
                        fallbackScore = structuralScore;
                        LoggerHelper.Information(
                            "SAM DETECTOR: Structural fallback selected. Rect={X},{Y},{W},{H}, Score={Score:F3}",
                            structuralRect.X, structuralRect.Y, structuralRect.Width, structuralRect.Height, structuralScore);
                    }
                }
            }

            if (bestCandidate is null)
            {
                LoggerHelper.Warning("SAM DETECTOR: No valid candidates survived scoring and fallback failed. Profile={Profile}", _profile.Name);
                return new SamDetectionResult
                {
                    Success = false,
                    FailureReason = "No valid sample candidates survived scoring. Check preset size tolerance or image contrast.",
                    ProfileName = _profile.Name,
                    ConfidenceLevel = "Failed",
                    Warnings = new List<string> { "No valid sample candidates survived scoring.", "Global preset-window fallback did not find a reliable sample-sized rectangle.", "Structural edge/texture fallback did not find a reliable sample-sized rectangle." },
                    Diagnostics = diagnostics
                };
            }

            Candidate best = bestCandidate;
            if (string.IsNullOrWhiteSpace(best.DiagnosticId))
                best.DiagnosticId = usedFallbackDetector ? "F001" : "C001";

            Rect initial = best.Rect;
            Rect projectionRefined = _profile.UseProjectionRefinement
                ? RefineRectByProjection(img8, initial, gray.Size())
                : initial;

            Rect presetSnapped = _profile.UsePresetWindowSnap
                ? RefineRectByPresetWindow(img8, projectionRefined, gray.Size())
                : projectionRefined;

            Rect edgeSnapped = _profile.UseEdgeSnapRefinement
                ? RefineRectByEdgeSnap(img8, presetSnapped, gray.Size())
                : presetSnapped;

            Rect padded = PadRect(edgeSnapped, gray.Size(), _profile.PaddingFraction);

            AddRectStep(diagnostics, 5, "Selected initial polygon", best.DiagnosticId, initial, best.Score, gray.Size(), "Selected candidate before local refinement.");
            AddRectStep(diagnostics, 6, "Projection refinement", best.DiagnosticId, projectionRefined, ScoreRectForDiagnostics(img8, projectionRefined, gray.Size()), gray.Size(), "Rectangle refined from foreground row/column occupancy.");
            AddRectStep(diagnostics, 7, "Preset-window snap", best.DiagnosticId, presetSnapped, ScoreRectForDiagnostics(img8, presetSnapped, gray.Size()), gray.Size(), "Preset-sized local window search result.");
            AddRectStep(diagnostics, 8, "Inward edge snap", best.DiagnosticId, edgeSnapped, ScoreRectForDiagnostics(img8, edgeSnapped, gray.Size()), gray.Size(), "Each side pulled inward to the strongest local boundary edge.");
            AddRectStep(diagnostics, 9, "Final padded rectangle", best.DiagnosticId, padded, ScoreRectForDiagnostics(img8, padded, gray.Size()), gray.Size(), "Final rectangle used before polygon mask extraction.");

            double confidence = ComputeConfidence(best.Score, second?.Score ?? (best.Score - 0.25));

            SampleMaskInfo sampleMask = BuildSampleMaskPolygon(img8, padded, gray.Size(), debugOutputDir, baseName);
            AddPolygonStep(diagnostics, 10, "Sample mask polygon", best.DiagnosticId, sampleMask.Polygon, padded, ScoreRectForDiagnostics(img8, padded, gray.Size()), gray.Size(), sampleMask.AreaPixels, "Polygon/mask used as the delamination denominator.");
            List<string> warnings = BuildDetectionWarnings(best, second, initial, padded, sampleMask, gray.Size(), usedFallbackDetector, fallbackScore, confidence);
            string confidenceLevel = GetConfidenceLevel(confidence, warnings);

            if (debugOutputDir is not null)
                SaveChosenDebugImage(img8, initial, projectionRefined, presetSnapped, edgeSnapped, padded, sampleMask.Polygon, debugOutputDir, baseName);

            LoggerHelper.Information(
                "SAM DETECTOR: Success. Profile={Profile}, InitialRect={IX},{IY},{IW},{IH}, ProjectionRect={PX},{PY},{PW},{PH}, PresetRect={SX},{SY},{SW},{SH}, EdgeRect={EX},{EY},{EW},{EH}, FinalRect={FX},{FY},{FW},{FH}, MaskArea={MaskArea}, Confidence={Confidence:F3}, CandidateCount={CandidateCount}, PresetFit={PresetFit}",
                _profile.Name,
                initial.X, initial.Y, initial.Width, initial.Height,
                projectionRefined.X, projectionRefined.Y, projectionRefined.Width, projectionRefined.Height,
                presetSnapped.X, presetSnapped.Y, presetSnapped.Width, presetSnapped.Height,
                edgeSnapped.X, edgeSnapped.Y, edgeSnapped.Width, edgeSnapped.Height,
                padded.X, padded.Y, padded.Width, padded.Height,
                sampleMask.AreaPixels,
                confidence, candidates.Count, best.PresetFitSummary);

            return new SamDetectionResult
            {
                Success = true,
                SampleRect = padded,
                SamplePolygon = sampleMask.Polygon,
                SampleMaskAreaPixels = sampleMask.AreaPixels,
                Confidence = confidence,
                ConfidenceLevel = confidenceLevel,
                Warnings = warnings,
                UsedFallbackDetector = usedFallbackDetector,
                ProfileName = _profile.Name,
                Diagnostics = diagnostics
            };
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "SAM DETECTOR: Fatal error. Profile={Profile}", _profile.Name);

            return new SamDetectionResult
            {
                Success = false,
                FailureReason = ex.Message,
                ProfileName = _profile.Name,
                Diagnostics = diagnostics
            };
        }
    }


    private void RefreshActivePresets()
    {
        if (_presetOverride is not null)
        {
            _presetsForType = _presetOverride.ToList();
            LoggerHelper.Debug(
                "SAM DETECTOR: Using {Count} override preset(s) for {SampleType}",
                _presetsForType.Count, _sampleType);
            return;
        }

        _presetsForType = PresetManager.GetActivePresetsForType(_sampleType);

        LoggerHelper.Debug(
            "SAM DETECTOR: Refreshed active preset selection. SampleType={SampleType}, Selection={Selection}, ActivePresetCount={Count}",
            _sampleType, PresetManager.GetActivePresetSelection(_sampleType), _presetsForType.Count);
    }

    private static void AssignDiagnosticIds(List<Candidate> candidates, string prefix)
    {
        int index = 1;
        foreach (Candidate candidate in candidates.OrderByDescending(c => c.Score))
        {
            if (string.IsNullOrWhiteSpace(candidate.DiagnosticId))
                candidate.DiagnosticId = $"{prefix}{index:000}";
            index++;
        }
    }

    private static void AddCandidateStep(
        SamDetectionDiagnostics diagnostics,
        int index,
        string name,
        string description,
        IEnumerable<Candidate> candidates,
        OpenCvSharp.Size imageSize)
    {
        var ordered = candidates.OrderByDescending(c => c.Score).ToList();
        var step = new SamDetectionStep
        {
            Index = index,
            Name = name,
            Description = description
        };

        for (int i = 0; i < ordered.Count; i++)
            step.Candidates.Add(ToCandidateSnapshot(ordered[i], i + 1, imageSize));

        diagnostics.Steps.Add(step);
    }

    private static SamDetectionCandidateSnapshot ToCandidateSnapshot(Candidate candidate, int rank, OpenCvSharp.Size imageSize)
    {
        double imageArea = Math.Max(1.0, imageSize.Width * imageSize.Height);
        double rectArea = Math.Max(1.0, candidate.Rect.Width * candidate.Rect.Height);

        return new SamDetectionCandidateSnapshot
        {
            CandidateId = string.IsNullOrWhiteSpace(candidate.DiagnosticId) ? $"C{rank:000}" : candidate.DiagnosticId,
            Rank = rank,
            Source = candidate.PresetFitSummary.Contains("fallback", StringComparison.OrdinalIgnoreCase) ? "Fallback rectangle" : "Cleaned-mask contour",
            Status = rank == 1 ? "Best at this stage" : "Candidate",
            Score = candidate.Score,
            Rect = candidate.Rect,
            Polygon = candidate.Contour.Length >= 3 ? candidate.Contour : RectToPolygon(candidate.Rect),
            Metrics = new Dictionary<string, double>
            {
                ["area_fraction"] = rectArea / imageArea,
                ["contour_area"] = candidate.ContourArea,
                ["solidity"] = candidate.Solidity,
                ["extent"] = candidate.Extent,
                ["center_score"] = candidate.CenterScore,
                ["aspect_ratio"] = candidate.AspectRatio,
                ["preset_fit"] = candidate.PresetFitScore,
                ["preset_oversize_penalty"] = candidate.PresetOversizePenalty,
                ["touches_border"] = candidate.TouchesBorder ? 1.0 : 0.0,
                ["top_band"] = candidate.InTopBand ? 1.0 : 0.0
            },
            Notes = candidate.PresetFitSummary
        };
    }

    private static void AddRectStep(
        SamDetectionDiagnostics diagnostics,
        int index,
        string name,
        string candidateId,
        Rect rect,
        double score,
        OpenCvSharp.Size imageSize,
        string description)
    {
        double imageArea = Math.Max(1.0, imageSize.Width * imageSize.Height);
        double rectArea = Math.Max(1.0, rect.Width * rect.Height);
        var fitMetrics = new Dictionary<string, double>
        {
            ["area_fraction"] = rectArea / imageArea,
            ["aspect_ratio"] = Math.Max((double)rect.Width / Math.Max(1, rect.Height), (double)rect.Height / Math.Max(1, rect.Width)),
            ["touches_border"] = CountTouchedBorders(rect, imageSize) > 0 ? 1.0 : 0.0
        };

        diagnostics.Steps.Add(new SamDetectionStep
        {
            Index = index,
            Name = name,
            Description = description,
            Candidates = new List<SamDetectionCandidateSnapshot>
            {
                new()
                {
                    CandidateId = candidateId,
                    Rank = 1,
                    Source = "Selected/refined rectangle",
                    Status = "Selected",
                    Score = score,
                    Rect = rect,
                    Polygon = RectToPolygon(rect),
                    Metrics = fitMetrics,
                    Notes = description
                }
            }
        });
    }

    private static void AddPolygonStep(
        SamDetectionDiagnostics diagnostics,
        int index,
        string name,
        string candidateId,
        OpenCvSharp.Point[] polygon,
        Rect rect,
        double score,
        OpenCvSharp.Size imageSize,
        int maskAreaPixels,
        string description)
    {
        double imageArea = Math.Max(1.0, imageSize.Width * imageSize.Height);

        diagnostics.Steps.Add(new SamDetectionStep
        {
            Index = index,
            Name = name,
            Description = description,
            Candidates = new List<SamDetectionCandidateSnapshot>
            {
                new()
                {
                    CandidateId = candidateId,
                    Rank = 1,
                    Source = "Final polygon mask",
                    Status = "Final",
                    Score = score,
                    Rect = rect,
                    Polygon = polygon.Length >= 3 ? polygon : RectToPolygon(rect),
                    Metrics = new Dictionary<string, double>
                    {
                        ["mask_area_pixels"] = maskAreaPixels,
                        ["mask_area_fraction"] = maskAreaPixels / imageArea,
                        ["rect_area_fraction"] = Math.Max(1.0, rect.Width * rect.Height) / imageArea
                    },
                    Notes = description
                }
            }
        });
    }

    private double ScoreRectForDiagnostics(Mat img8, Rect rect, OpenCvSharp.Size imageSize)
    {
        try
        {
            Rect clamped = ClampRect(rect, imageSize);
            using var blur = new Mat();
            Cv2.GaussianBlur(img8, blur, new OpenCvSharp.Size(3, 3), 0);

            using var edges = new Mat();
            Cv2.Canny(blur, edges, 45, 135);

            using var bin = BuildBinaryForeground(blur);

            double[,] edgeIntegral = BuildIntegralU8(edges);
            double[,] grayIntegral = BuildIntegralU8(blur);
            double[,] binIntegral = BuildIntegralU8(bin);
            var fullImage = new Rect(0, 0, imageSize.Width, imageSize.Height);
            double score = ScorePresetWindow(clamped, fullImage, imageSize, edgeIntegral, grayIntegral, binIntegral);

            PresetFitInfo fit = EvaluatePresetFit(clamped, imageSize);
            if (fit.HasPreset)
            {
                score += _profile.PresetFitWeight * fit.FitScore;
                score -= _profile.PresetOversizePenaltyWeight * fit.OversizePenalty;
            }

            return score;
        }
        catch
        {
            return 0.0;
        }
    }

    private List<Candidate> ScoreCandidates(OpenCvSharp.Size imageSize, OpenCvSharp.Point[][] contours)
    {
        var candidates = new List<Candidate>();

        double imageArea = imageSize.Width * imageSize.Height;
        double cx0 = imageSize.Width / 2.0;
        double cy0 = imageSize.Height / 2.0;
        double diag = Math.Sqrt(cx0 * cx0 + cy0 * cy0);
        int topBandLimit = (int)Math.Round(_profile.TopBandFraction * imageSize.Height);

        for (int i = 0; i < contours.Length; i++)
        {
            OpenCvSharp.Point[] contour = contours[i];
            double contourArea = Cv2.ContourArea(contour);
            if (contourArea <= 1)
                continue;

            Rect rect = Cv2.BoundingRect(contour);
            double rectArea = rect.Width * rect.Height;

            if (rectArea < _profile.MinAreaFraction * imageArea)
            {
                LoggerHelper.Debug("SAM DETECTOR: Candidate rejected by min area. Rect={X},{Y},{W},{H}, Area={Area}",
                    rect.X, rect.Y, rect.Width, rect.Height, rectArea);
                continue;
            }

            if (rectArea > _profile.MaxAreaFraction * imageArea)
            {
                LoggerHelper.Debug("SAM DETECTOR: Candidate rejected by max area. Rect={X},{Y},{W},{H}, Area={Area}",
                    rect.X, rect.Y, rect.Width, rect.Height, rectArea);
                continue;
            }

            int borderTouchCount = CountTouchedBorders(rect, imageSize);
            double rectAreaFraction = rectArea / Math.Max(1.0, imageArea);
            if (_profile.RejectLargeBorderConnectedCandidates &&
                borderTouchCount >= _profile.BorderConnectedMinTouchCount &&
                rectAreaFraction > _profile.BorderConnectedMaxAreaFraction)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Candidate rejected as large border-connected artifact. Rect={X},{Y},{W},{H}, AreaFrac={AreaFrac:F3}, TouchCount={TouchCount}",
                    rect.X, rect.Y, rect.Width, rect.Height, rectAreaFraction, borderTouchCount);
                continue;
            }

            PresetFitInfo fit = EvaluatePresetFit(rect, imageSize);
            if (_profile.UsePresetHardSizeFilter && fit.HardOversize)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Candidate rejected by preset oversize. Rect={X},{Y},{W},{H}, Fit={Fit}",
                    rect.X, rect.Y, rect.Width, rect.Height, fit.Summary);
                continue;
            }

            OpenCvSharp.Point[] hullPoints = Cv2.ConvexHull(contour);
            double hullArea = Math.Max(1.0, Cv2.ContourArea(hullPoints));
            double solidity = contourArea / hullArea;
            double extent = contourArea / Math.Max(1.0, rectArea);

            double aspect = Math.Max((double)rect.Width / Math.Max(1, rect.Height), (double)rect.Height / Math.Max(1, rect.Width));

            double cx = rect.X + rect.Width / 2.0;
            double cy = rect.Y + rect.Height / 2.0;
            double centerDist = Math.Sqrt((cx - cx0) * (cx - cx0) + (cy - cy0) * (cy - cy0)) / Math.Max(1.0, diag);
            double centerScore = 1.0 - Math.Clamp(centerDist, 0.0, 1.0);

            bool touchesBorder =
                rect.X <= 1 ||
                rect.Y <= 1 ||
                rect.Right >= imageSize.Width - 2 ||
                rect.Bottom >= imageSize.Height - 2;

            bool inTopBand = cy < topBandLimit;

            double areaNorm = Math.Sqrt(rectArea / imageArea);
            double aspectPenalty = Math.Max(0.0, aspect - _profile.MaxAspectRatio);

            double score =
                _profile.AreaWeight * areaNorm +
                _profile.SolidityWeight * solidity +
                _profile.ExtentWeight * extent +
                _profile.CenterWeight * centerScore -
                _profile.BorderPenaltyWeight * (touchesBorder ? 1.0 : 0.0) -
                _profile.TopBandPenaltyWeight * (inTopBand ? 1.0 : 0.0) -
                _profile.AspectPenaltyWeight * aspectPenalty;

            if (fit.HasPreset)
            {
                score += _profile.PresetFitWeight * fit.FitScore;
                score -= _profile.PresetOversizePenaltyWeight * fit.OversizePenalty;
            }

            var candidate = new Candidate
            {
                Contour = contour,
                Rect = rect,
                ContourArea = contourArea,
                Solidity = solidity,
                Extent = extent,
                CenterScore = centerScore,
                TouchesBorder = touchesBorder,
                InTopBand = inTopBand,
                AspectRatio = aspect,
                PresetFitScore = fit.HasPreset ? fit.FitScore : 0.0,
                PresetOversizePenalty = fit.OversizePenalty,
                PresetFitSummary = fit.Summary,
                Score = score
            };

            candidates.Add(candidate);

            LoggerHelper.Debug(
                "SAM DETECTOR: Candidate scored. Rect={X},{Y},{W},{H}, ContourArea={ContourArea:F1}, Solidity={Solidity:F3}, Extent={Extent:F3}, CenterScore={CenterScore:F3}, Aspect={Aspect:F3}, Border={TouchesBorder}, TopBand={InTopBand}, PresetFit={PresetFit:F3}, OversizePenalty={OversizePenalty:F3}, Score={Score:F4}, FitSummary={FitSummary}",
                rect.X, rect.Y, rect.Width, rect.Height, contourArea, solidity, extent, centerScore, aspect,
                touchesBorder, inTopBand, candidate.PresetFitScore, candidate.PresetOversizePenalty, score, fit.Summary);
        }

        return candidates;
    }

    private PresetFitInfo EvaluatePresetFit(Rect rect, OpenCvSharp.Size imageSize)
    {
        if (_presetsForType.Count == 0)
            return new PresetFitInfo { HasPreset = false };

        double imageArea = Math.Max(1.0, imageSize.Width * imageSize.Height);
        double rectArea = Math.Max(1.0, rect.Width * rect.Height);

        double bestDimensionError = double.PositiveInfinity;
        double bestFit = 0.0;
        double bestOversizePenalty = 0.0;
        bool bestHardOversize = false;
        string bestSummary = string.Empty;

        foreach (SamplePreset preset in _presetsForType)
        {
            double expectedW = Math.Max(1.0, preset.NormWidth * imageSize.Width);
            double expectedH = Math.Max(1.0, preset.NormHeight * imageSize.Height);
            double expectedArea = Math.Max(1.0, preset.AreaFraction * imageArea);

            EvaluateOneOrientation(expectedW, expectedH, expectedArea, allowSwapped: false);
            EvaluateOneOrientation(expectedH, expectedW, expectedArea, allowSwapped: true);

            void EvaluateOneOrientation(double expW, double expH, double expArea, bool allowSwapped)
            {
                double widthErr = Math.Abs(rect.Width - expW) / expW;
                double heightErr = Math.Abs(rect.Height - expH) / expH;
                double areaErr = Math.Abs(rectArea - expArea) / expArea;

                double widthOversize = Math.Max(0.0, rect.Width / expW - 1.0);
                double heightOversize = Math.Max(0.0, rect.Height / expH - 1.0);
                double areaOversize = Math.Max(0.0, rectArea / expArea - 1.0);

                bool hardOversize =
                    widthOversize > _profile.PresetMaxWidthOversizeFraction ||
                    heightOversize > _profile.PresetMaxHeightOversizeFraction ||
                    areaOversize > _profile.PresetMaxAreaOversizeFraction;

                double dimensionError = 0.38 * widthErr + 0.38 * heightErr + 0.24 * areaErr;
                double fitScore = Math.Exp(-3.0 * dimensionError);

                double oversizePenalty =
                    0.40 * Math.Max(0.0, widthOversize - _profile.PresetMaxWidthOversizeFraction * 0.5) +
                    0.40 * Math.Max(0.0, heightOversize - _profile.PresetMaxHeightOversizeFraction * 0.5) +
                    0.20 * Math.Max(0.0, areaOversize - _profile.PresetMaxAreaOversizeFraction * 0.5);

                if (dimensionError < bestDimensionError)
                {
                    bestDimensionError = dimensionError;
                    bestFit = fitScore;
                    bestOversizePenalty = oversizePenalty;
                    bestHardOversize = hardOversize;
                    bestSummary =
                        $"preset='{preset.Name}', expected={expW:F1}x{expH:F1}{(allowSwapped ? " swapped" : "")}, " +
                        $"err(w={widthErr:F2},h={heightErr:F2},area={areaErr:F2}), " +
                        $"over(w={widthOversize:F2},h={heightOversize:F2},area={areaOversize:F2}), fit={fitScore:F2}";
                }
            }
        }

        return new PresetFitInfo
        {
            HasPreset = true,
            FitScore = bestFit,
            OversizePenalty = bestOversizePenalty,
            HardOversize = bestHardOversize,
            Summary = bestSummary
        };
    }


    private sealed class ExpectedRectInfo
    {
        public bool HasPreset { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string Summary { get; set; } = "no preset";
    }

    private void ApplyNuisanceZoneSuppression(Mat binaryMask, OpenCvSharp.Size imageSize)
    {
        if (!_profile.UseNuisanceZoneSuppression || binaryMask.Empty())
            return;

        int top = (int)Math.Round(imageSize.Height * _profile.IgnoreTopFraction);
        int bottom = (int)Math.Round(imageSize.Height * _profile.IgnoreBottomFraction);

        if (top > 0)
            Cv2.Rectangle(binaryMask, new Rect(0, 0, imageSize.Width, Math.Min(top, imageSize.Height)), Scalar.Black, -1);

        if (bottom > 0)
        {
            int y = Math.Max(0, imageSize.Height - bottom);
            Cv2.Rectangle(binaryMask, new Rect(0, y, imageSize.Width, imageSize.Height - y), Scalar.Black, -1);
        }
    }


    private static void RemoveBorderConnectedForeground(Mat binaryMask)
    {
        if (binaryMask.Empty() || binaryMask.Type() != MatType.CV_8UC1)
            return;

        int rows = binaryMask.Rows;
        int cols = binaryMask.Cols;
        var queue = new Queue<OpenCvSharp.Point>();

        void EnqueueIfForeground(int x, int y)
        {
            if (x < 0 || y < 0 || x >= cols || y >= rows)
                return;

            if (binaryMask.At<byte>(y, x) == 0)
                return;

            binaryMask.Set<byte>(y, x, 0);
            queue.Enqueue(new OpenCvSharp.Point(x, y));
        }

        for (int x = 0; x < cols; x++)
        {
            EnqueueIfForeground(x, 0);
            EnqueueIfForeground(x, rows - 1);
        }

        for (int y = 0; y < rows; y++)
        {
            EnqueueIfForeground(0, y);
            EnqueueIfForeground(cols - 1, y);
        }

        while (queue.Count > 0)
        {
            OpenCvSharp.Point p = queue.Dequeue();
            EnqueueIfForeground(p.X + 1, p.Y);
            EnqueueIfForeground(p.X - 1, p.Y);
            EnqueueIfForeground(p.X, p.Y + 1);
            EnqueueIfForeground(p.X, p.Y - 1);
        }
    }

    private bool TryFindGlobalPresetWindow(Mat img8, OpenCvSharp.Size imageSize, out Rect bestRect, out double bestScore)
    {
        bestRect = new Rect();
        bestScore = double.NegativeInfinity;

        if (!_profile.UseGlobalPresetWindowFallback || _presetsForType.Count == 0)
            return false;

        Rect localBestRect = new Rect();
        double localBestScore = double.NegativeInfinity;

        try
        {
            using var blur = new Mat();
            Cv2.GaussianBlur(img8, blur, new OpenCvSharp.Size(3, 3), 0);

            using var edges = new Mat();
            Cv2.Canny(blur, edges, 45, 135);

            using var bin = BuildBinaryForeground(blur);

            double[,] edgeIntegral = BuildIntegralU8(edges);
            double[,] grayIntegral = BuildIntegralU8(blur);
            double[,] binIntegral = BuildIntegralU8(bin);

            var searchRect = new Rect(0, 0, imageSize.Width, imageSize.Height);
            int step = Math.Max(2, _profile.PresetWindowSnapPixelStep * 2);

            foreach (SamplePreset preset in _presetsForType)
            {
                EvaluatePresetSize(preset.NormWidth * imageSize.Width, preset.NormHeight * imageSize.Height);
                EvaluatePresetSize(preset.NormHeight * imageSize.Width, preset.NormWidth * imageSize.Height);
            }

            void EvaluatePresetSize(double expectedW, double expectedH)
            {
                if (expectedW < 6 || expectedH < 6)
                    return;

                for (double scale = _profile.PresetWindowSnapScaleMin;
                     scale <= _profile.PresetWindowSnapScaleMax + 1e-6;
                     scale += Math.Max(0.01, _profile.PresetWindowSnapScaleStep))
                {
                    int targetW = Math.Clamp((int)Math.Round(expectedW * scale), 6, imageSize.Width);
                    int targetH = Math.Clamp((int)Math.Round(expectedH * scale), 6, imageSize.Height);

                    if (targetW >= imageSize.Width || targetH >= imageSize.Height)
                        continue;

                    int maxX = imageSize.Width - targetW;
                    int maxY = imageSize.Height - targetH;

                    for (int y = 0; y <= maxY; y += step)
                    {
                        for (int x = 0; x <= maxX; x += step)
                        {
                            var local = new Rect(x, y, targetW, targetH);
                            double score = ScorePresetWindow(local, searchRect, imageSize, edgeIntegral, grayIntegral, binIntegral);

                            if (score > localBestScore)
                            {
                                localBestScore = score;
                                localBestRect = local;
                            }
                        }
                    }
                }
            }

            bestRect = localBestRect;
            bestScore = localBestScore;

            bool accepted = bestRect.Width > 0 && bestRect.Height > 0 && bestScore >= _profile.GlobalPresetWindowMinScore;
            if (!accepted)
            {
                LoggerHelper.Debug("SAM DETECTOR: Global preset-window fallback rejected. BestScore={Score:F3}, Min={Min:F3}",
                    bestScore, _profile.GlobalPresetWindowMinScore);
            }

            return accepted;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("SAM DETECTOR: Global preset-window fallback failed. Error={Error}", ex.Message);
            return false;
        }
    }


    private bool TryFindStructuralSampleWindow(
        Mat img8,
        OpenCvSharp.Size imageSize,
        string? debugOutputDir,
        string baseName,
        out Rect bestRect,
        out double bestScore)
    {
        bestRect = new Rect();
        bestScore = double.NegativeInfinity;

        try
        {
            using var blur = new Mat();
            Cv2.GaussianBlur(img8, blur, new OpenCvSharp.Size(3, 3), 0);

            using var sobelX = new Mat();
            using var sobelY = new Mat();
            using var absX = new Mat();
            using var absY = new Mat();
            Cv2.Sobel(blur, sobelX, MatType.CV_16S, 1, 0, 3);
            Cv2.Sobel(blur, sobelY, MatType.CV_16S, 0, 1, 3);
            Cv2.ConvertScaleAbs(sobelX, absX);
            Cv2.ConvertScaleAbs(sobelY, absY);

            using var gray32 = new Mat();
            blur.ConvertTo(gray32, MatType.CV_32FC1);
            using var graySquared = new Mat();
            Cv2.Multiply(gray32, gray32, graySquared);

            double[,] xIntegral = BuildIntegralU8(absX);
            double[,] yIntegral = BuildIntegralU8(absY);
            double[,] grayIntegral = BuildIntegralU8(blur);
            double[,] graySquaredIntegral = BuildIntegralFloat(graySquared);

            int bottomLimit = imageSize.Height - (int)Math.Round(imageSize.Height * Math.Max(0.0, _profile.IgnoreBottomFraction));
            bottomLimit = Math.Clamp(bottomLimit, imageSize.Height / 2, imageSize.Height);

            int topStart = Math.Max(0, (int)Math.Round(imageSize.Height * Math.Max(0.02, _profile.IgnoreTopFraction)));
            int step = Math.Max(2, _profile.PresetWindowSnapPixelStep);

            var sizes = BuildStructuralFallbackSizes(imageSize).ToList();
            if (sizes.Count == 0)
                return false;

            var topHits = new List<(Rect Rect, double Score)>();

            foreach ((int targetW, int targetH) in sizes)
            {
                if (targetW < 8 || targetH < 8 || targetW >= imageSize.Width || targetH >= imageSize.Height)
                    continue;

                int maxX = imageSize.Width - targetW;
                int maxY = Math.Min(imageSize.Height - targetH, bottomLimit - targetH);
                if (maxY <= topStart)
                    continue;

                for (int y = topStart; y <= maxY; y += step)
                {
                    for (int x = 0; x <= maxX; x += step)
                    {
                        var rect = new Rect(x, y, targetW, targetH);
                        double score = ScoreStructuralWindow(rect, imageSize, xIntegral, yIntegral, grayIntegral, graySquaredIntegral);

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestRect = rect;
                        }

                        AddTopHit(topHits, rect, score, keep: 8);
                    }
                }
            }

            bool accepted = bestRect.Width > 0 && bestRect.Height > 0 && bestScore >= 3.15;

            if (!string.IsNullOrWhiteSpace(debugOutputDir))
                SaveStructuralFallbackDebugImage(img8, topHits, bestRect, bestScore, accepted, debugOutputDir, baseName);

            if (!accepted)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Structural fallback rejected. BestScore={Score:F3}, BestRect={X},{Y},{W},{H}",
                    bestScore, bestRect.X, bestRect.Y, bestRect.Width, bestRect.Height);
            }

            return accepted;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("SAM DETECTOR: Structural fallback failed. Error={Error}", ex.Message);
            return false;
        }
    }

    private IEnumerable<(int Width, int Height)> BuildStructuralFallbackSizes(OpenCvSharp.Size imageSize)
    {
        var seen = new HashSet<string>();

        IEnumerable<(double W, double H)> baseSizes;
        if (_presetsForType.Count > 0)
        {
            baseSizes = _presetsForType.SelectMany(p => new[]
            {
                (p.NormWidth * imageSize.Width, p.NormHeight * imageSize.Height),
                (p.NormHeight * imageSize.Width, p.NormWidth * imageSize.Height)
            });
        }
        else if (_sampleType == SampleType.RfGanWithTsv)
        {
            // Conservative default for the RF-GaN packages currently used in this workflow.
            // It intentionally covers a range around the observed sample silhouette rather than
            // relying on a user preset. Users can still improve this by teaching a preset later.
            baseSizes = new[]
            {
                (0.34 * imageSize.Width, 0.28 * imageSize.Height),
                (0.30 * imageSize.Width, 0.25 * imageSize.Height),
                (0.38 * imageSize.Width, 0.30 * imageSize.Height)
            };
        }
        else
        {
            yield break;
        }

        foreach ((double baseW, double baseH) in baseSizes)
        {
            for (double scale = 0.82; scale <= 1.22 + 1e-6; scale += 0.05)
            {
                int w = Math.Clamp((int)Math.Round(baseW * scale), 8, imageSize.Width - 2);
                int h = Math.Clamp((int)Math.Round(baseH * scale), 8, imageSize.Height - 2);
                if (w <= 0 || h <= 0)
                    continue;

                string key = $"{w}x{h}";
                if (seen.Add(key))
                    yield return (w, h);
            }
        }
    }

    private double ScoreStructuralWindow(
        Rect rect,
        OpenCvSharp.Size imageSize,
        double[,] xIntegral,
        double[,] yIntegral,
        double[,] grayIntegral,
        double[,] graySquaredIntegral)
    {
        double area = Math.Max(1.0, rect.Width * rect.Height);
        int band = Math.Max(2, (int)Math.Round(Math.Min(rect.Width, rect.Height) * 0.05));

        Rect leftBand = new Rect(rect.X, rect.Y, band, rect.Height);
        Rect rightBand = new Rect(rect.Right - band, rect.Y, band, rect.Height);
        Rect topBand = new Rect(rect.X, rect.Y, rect.Width, band);
        Rect bottomBand = new Rect(rect.X, rect.Bottom - band, rect.Width, band);

        double leftEdge = SumIntegral(xIntegral, leftBand) / (255.0 * Math.Max(1, leftBand.Width * leftBand.Height));
        double rightEdge = SumIntegral(xIntegral, rightBand) / (255.0 * Math.Max(1, rightBand.Width * rightBand.Height));
        double topEdge = SumIntegral(yIntegral, topBand) / (255.0 * Math.Max(1, topBand.Width * topBand.Height));
        double bottomEdge = SumIntegral(yIntegral, bottomBand) / (255.0 * Math.Max(1, bottomBand.Width * bottomBand.Height));
        double borderScore = Math.Clamp((leftEdge + rightEdge + 0.85 * topEdge + 0.85 * bottomEdge) / 3.70, 0.0, 1.0);

        int marginX = Math.Max(2, (int)Math.Round(rect.Width * 0.18));
        int marginY = Math.Max(2, (int)Math.Round(rect.Height * 0.12));
        Rect inner = new Rect(
            rect.X + marginX,
            rect.Y + marginY,
            Math.Max(1, rect.Width - 2 * marginX),
            Math.Max(1, rect.Height - 2 * marginY));

        double innerArea = Math.Max(1.0, inner.Width * inner.Height);
        double internalVerticalScore = Math.Clamp(SumIntegral(xIntegral, inner) / (255.0 * innerArea), 0.0, 1.0);

        double mean = SumIntegral(grayIntegral, inner) / innerArea;
        double meanSquared = SumIntegral(graySquaredIntegral, inner) / innerArea;
        double variance = Math.Max(0.0, meanSquared - mean * mean);
        double std = Math.Sqrt(variance);
        double textureScore = Math.Clamp(std / 45.0, 0.0, 1.0);
        double meanScore = Math.Clamp(1.0 - Math.Abs(mean - 175.0) / 120.0, 0.0, 1.0);

        int outerMargin = Math.Max(3, (int)Math.Round(Math.Min(rect.Width, rect.Height) * 0.10));
        Rect outer = ClampLocalRect(
            new Rect(rect.X - outerMargin, rect.Y - outerMargin, rect.Width + 2 * outerMargin, rect.Height + 2 * outerMargin),
            imageSize);
        double outerArea = Math.Max(1.0, outer.Width * outer.Height);
        double ringArea = Math.Max(1.0, outerArea - area);
        double ringMean = (SumIntegral(grayIntegral, outer) - SumIntegral(grayIntegral, rect)) / ringArea;
        double contrastScore = Math.Clamp(Math.Abs(mean - ringMean) / 120.0, 0.0, 1.0);

        double cx = (rect.X + rect.Width / 2.0) / Math.Max(1.0, imageSize.Width);
        double cy = (rect.Y + rect.Height / 2.0) / Math.Max(1.0, imageSize.Height);
        double xPrior = Math.Clamp(1.0 - Math.Abs(cx - 0.50) / 0.35, 0.0, 1.0);
        double yPrior = Math.Clamp(1.0 - Math.Abs(cy - 0.55) / 0.40, 0.0, 1.0);
        double positionScore = 0.5 * xPrior + 0.5 * yPrior;

        double uniformPenalty = 0.0;
        if ((mean > 240.0 && std < 10.0) || (mean < 25.0 && std < 8.0))
            uniformPenalty = 0.80;

        double borderPenalty = CountTouchedBorders(rect, imageSize) > 0 ? 0.40 : 0.0;
        int bottomLimit = imageSize.Height - (int)Math.Round(imageSize.Height * Math.Max(0.0, _profile.IgnoreBottomFraction));
        double bottomPenalty = _profile.IgnoreBottomFraction > 0 && rect.Bottom > bottomLimit ? 0.55 : 0.0;
        double topPenalty = rect.Y < imageSize.Height * Math.Max(0.02, _profile.IgnoreTopFraction) ? 0.25 : 0.0;

        return
            2.50 * borderScore +
            2.20 * internalVerticalScore +
            1.20 * textureScore +
            0.80 * meanScore +
            0.60 * contrastScore +
            0.50 * positionScore -
            uniformPenalty -
            borderPenalty -
            bottomPenalty -
            topPenalty;
    }

    private static void AddTopHit(List<(Rect Rect, double Score)> hits, Rect rect, double score, int keep)
    {
        hits.Add((rect, score));
        hits.Sort((a, b) => b.Score.CompareTo(a.Score));
        if (hits.Count > keep)
            hits.RemoveRange(keep, hits.Count - keep);
    }

    private static void SaveStructuralFallbackDebugImage(
        Mat img8,
        List<(Rect Rect, double Score)> topHits,
        Rect bestRect,
        double bestScore,
        bool accepted,
        string debugOutputDir,
        string baseName)
    {
        try
        {
            using var vis = new Mat();
            Cv2.CvtColor(img8, vis, ColorConversionCodes.GRAY2BGR);

            int rank = 1;
            foreach ((Rect rect, double score) in topHits.OrderByDescending(h => h.Score))
            {
                Scalar color = rank == 1 ? new Scalar(0, 255, 255) : new Scalar(255, 180, 0);
                Cv2.Rectangle(vis, rect, color, rank == 1 ? 2 : 1);
                Cv2.PutText(vis, $"S{rank}:{score:F2}", new OpenCvSharp.Point(rect.X, Math.Max(12, rect.Y - 3)),
                    HersheyFonts.HersheySimplex, 0.35, color, 1);
                rank++;
            }

            if (bestRect.Width > 0 && bestRect.Height > 0)
            {
                Scalar bestColor = accepted ? new Scalar(0, 255, 0) : new Scalar(0, 0, 255);
                Cv2.Rectangle(vis, bestRect, bestColor, 2);
                Cv2.PutText(vis, $"structural fallback {(accepted ? "accepted" : "rejected")} {bestScore:F2}",
                    new OpenCvSharp.Point(4, 16), HersheyFonts.HersheySimplex, 0.45, bestColor, 1);
            }

            vis.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_04_structural_fallback.png"));
        }
        catch
        {
            // Debug export must never break detection.
        }
    }

    private static double[,] BuildIntegralFloat(Mat src32)
    {
        double[,] integral = new double[src32.Rows + 1, src32.Cols + 1];

        for (int y = 0; y < src32.Rows; y++)
        {
            double rowSum = 0.0;
            for (int x = 0; x < src32.Cols; x++)
            {
                rowSum += src32.At<float>(y, x);
                integral[y + 1, x + 1] = integral[y, x + 1] + rowSum;
            }
        }

        return integral;
    }

    private Candidate BuildCandidateFromRect(Rect rect, OpenCvSharp.Size imageSize, double fallbackScore)
    {
        PresetFitInfo fit = EvaluatePresetFit(rect, imageSize);
        double area = Math.Max(1.0, rect.Width * rect.Height);
        double cx0 = imageSize.Width / 2.0;
        double cy0 = imageSize.Height / 2.0;
        double cx = rect.X + rect.Width / 2.0;
        double cy = rect.Y + rect.Height / 2.0;
        double diag = Math.Sqrt(cx0 * cx0 + cy0 * cy0);
        double centerDist = Math.Sqrt((cx - cx0) * (cx - cx0) + (cy - cy0) * (cy - cy0)) / Math.Max(1.0, diag);
        double centerScore = 1.0 - Math.Clamp(centerDist, 0.0, 1.0);

        return new Candidate
        {
            Rect = ClampRect(rect, imageSize),
            ContourArea = area,
            Solidity = 1.0,
            Extent = 1.0,
            CenterScore = centerScore,
            TouchesBorder = CountTouchedBorders(rect, imageSize) > 0,
            InTopBand = rect.Y < imageSize.Height * _profile.TopBandFraction,
            AspectRatio = Math.Max((double)rect.Width / Math.Max(1, rect.Height), (double)rect.Height / Math.Max(1, rect.Width)),
            PresetFitScore = fit.HasPreset ? fit.FitScore : 0.0,
            PresetOversizePenalty = fit.OversizePenalty,
            PresetFitSummary = "global fallback; " + fit.Summary,
            Score = fallbackScore + (fit.HasPreset ? _profile.PresetFitWeight * fit.FitScore : 0.0)
        };
    }

    private ExpectedRectInfo GetBestExpectedSize(OpenCvSharp.Size imageSize, Rect referenceRect)
    {
        if (_presetsForType.Count == 0)
            return new ExpectedRectInfo { HasPreset = false };

        double imageArea = Math.Max(1.0, imageSize.Width * imageSize.Height);
        double refArea = Math.Max(1.0, referenceRect.Width * referenceRect.Height);

        double bestError = double.PositiveInfinity;
        ExpectedRectInfo best = new ExpectedRectInfo { HasPreset = false };

        foreach (SamplePreset preset in _presetsForType)
        {
            double expectedW = Math.Max(2.0, preset.NormWidth * imageSize.Width);
            double expectedH = Math.Max(2.0, preset.NormHeight * imageSize.Height);
            double expectedArea = Math.Max(4.0, preset.AreaFraction * imageArea);

            Evaluate(expectedW, expectedH, expectedArea, swapped: false);
            Evaluate(expectedH, expectedW, expectedArea, swapped: true);

            void Evaluate(double w, double h, double area, bool swapped)
            {
                double widthErr = Math.Abs(referenceRect.Width - w) / Math.Max(1.0, w);
                double heightErr = Math.Abs(referenceRect.Height - h) / Math.Max(1.0, h);
                double areaErr = Math.Abs(refArea - area) / Math.Max(1.0, area);
                double error = 0.42 * widthErr + 0.42 * heightErr + 0.16 * areaErr;

                if (error < bestError)
                {
                    bestError = error;
                    best = new ExpectedRectInfo
                    {
                        HasPreset = true,
                        Width = w,
                        Height = h,
                        Summary = $"{preset.Name}: {w:F1}x{h:F1}{(swapped ? " swapped" : "")}"
                    };
                }
            }
        }

        return best;
    }

    private Rect RefineRectByPresetWindow(Mat img8, Rect currentRect, OpenCvSharp.Size imageSize)
    {
        try
        {
            ExpectedRectInfo expected = GetBestExpectedSize(imageSize, currentRect);
            if (!expected.HasPreset)
                return currentRect;

            double expectedArea = Math.Max(1.0, expected.Width * expected.Height);
            double currentArea = Math.Max(1.0, currentRect.Width * currentRect.Height);
            double widthOversize = currentRect.Width / Math.Max(1.0, expected.Width) - 1.0;
            double heightOversize = currentRect.Height / Math.Max(1.0, expected.Height) - 1.0;
            double areaOversize = currentArea / expectedArea - 1.0;

            bool shouldSnap =
                widthOversize > _profile.PresetWindowSnapOversizeTriggerFraction ||
                heightOversize > _profile.PresetWindowSnapOversizeTriggerFraction ||
                areaOversize > _profile.PresetWindowSnapOversizeTriggerFraction * 1.5;

            if (!shouldSnap)
                return currentRect;

            int marginPx = Math.Max(4, (int)Math.Round(Math.Max(expected.Width, expected.Height) * _profile.PresetWindowSnapSearchMarginFraction));
            Rect searchRect = ExpandRectByPixels(currentRect, imageSize, marginPx);

            if (searchRect.Width < 6 || searchRect.Height < 6)
                return currentRect;

            using var roi = new Mat(img8, searchRect);
            using var blur = new Mat();
            Cv2.GaussianBlur(roi, blur, new OpenCvSharp.Size(3, 3), 0);

            using var edges = new Mat();
            Cv2.Canny(blur, edges, 45, 135);

            using var bin = BuildBinaryForeground(blur);

            double[,] edgeIntegral = BuildIntegralU8(edges);
            double[,] grayIntegral = BuildIntegralU8(blur);
            double[,] binIntegral = BuildIntegralU8(bin);

            int step = Math.Max(1, _profile.PresetWindowSnapPixelStep);
            double bestScore = double.NegativeInfinity;
            Rect bestLocal = new Rect();

            for (double scale = _profile.PresetWindowSnapScaleMin;
                 scale <= _profile.PresetWindowSnapScaleMax + 1e-6;
                 scale += Math.Max(0.01, _profile.PresetWindowSnapScaleStep))
            {
                int targetW = Math.Clamp((int)Math.Round(expected.Width * scale), 4, searchRect.Width);
                int targetH = Math.Clamp((int)Math.Round(expected.Height * scale), 4, searchRect.Height);

                if (targetW > searchRect.Width || targetH > searchRect.Height)
                    continue;

                int maxX = searchRect.Width - targetW;
                int maxY = searchRect.Height - targetH;

                for (int y = 0; y <= maxY; y += step)
                {
                    for (int x = 0; x <= maxX; x += step)
                    {
                        Rect local = new Rect(x, y, targetW, targetH);
                        double score = ScorePresetWindow(local, searchRect, imageSize, edgeIntegral, grayIntegral, binIntegral);

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestLocal = local;
                        }
                    }
                }
            }

            if (bestScore < _profile.PresetWindowSnapMinScore || bestLocal.Width <= 0 || bestLocal.Height <= 0)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Preset-window snap rejected by score. Current={X},{Y},{W},{H}, Expected={Expected}, BestScore={Score:F3}",
                    currentRect.X, currentRect.Y, currentRect.Width, currentRect.Height, expected.Summary, bestScore);
                return currentRect;
            }

            Rect snapped = new Rect(
                searchRect.X + bestLocal.X,
                searchRect.Y + bestLocal.Y,
                bestLocal.Width,
                bestLocal.Height);

            snapped = ClampRect(snapped, imageSize);

            LoggerHelper.Debug(
                "SAM DETECTOR: Preset-window snap accepted. Current={CX},{CY},{CW},{CH}, Snapped={SX},{SY},{SW},{SH}, Expected={Expected}, Score={Score:F3}",
                currentRect.X, currentRect.Y, currentRect.Width, currentRect.Height,
                snapped.X, snapped.Y, snapped.Width, snapped.Height,
                expected.Summary, bestScore);

            return snapped;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("SAM DETECTOR: Preset-window snap failed, using current rectangle. Error={Error}", ex.Message);
            return currentRect;
        }
    }

    private double ScorePresetWindow(
        Rect local,
        Rect searchRect,
        OpenCvSharp.Size imageSize,
        double[,] edgeIntegral,
        double[,] grayIntegral,
        double[,] binIntegral)
    {
        double area = Math.Max(1.0, local.Width * local.Height);
        int ring = Math.Max(2, (int)Math.Round(Math.Min(local.Width, local.Height) * 0.035));

        Rect inner = new Rect(
            local.X + ring,
            local.Y + ring,
            Math.Max(1, local.Width - 2 * ring),
            Math.Max(1, local.Height - 2 * ring));

        double edgeAll = SumIntegral(edgeIntegral, local);
        double edgeInner = inner.Width > 0 && inner.Height > 0 ? SumIntegral(edgeIntegral, inner) : 0.0;
        double borderArea = Math.Max(1.0, area - inner.Width * inner.Height);
        double edgeBorderScore = Math.Clamp((edgeAll - edgeInner) / (255.0 * borderArea), 0.0, 1.0);

        int outerMargin = Math.Max(3, (int)Math.Round(Math.Min(local.Width, local.Height) * 0.08));
        Rect outer = ClampLocalRect(new Rect(local.X - outerMargin, local.Y - outerMargin, local.Width + 2 * outerMargin, local.Height + 2 * outerMargin), new OpenCvSharp.Size(searchRect.Width, searchRect.Height));

        double insideMean = SumIntegral(grayIntegral, local) / area;
        double outerArea = Math.Max(1.0, outer.Width * outer.Height);
        double ringArea = Math.Max(1.0, outerArea - area);
        double ringMean = (SumIntegral(grayIntegral, outer) - SumIntegral(grayIntegral, local)) / ringArea;
        double contrastScore = Math.Clamp(Math.Abs(insideMean - ringMean) / 255.0, 0.0, 1.0);

        double foregroundOcc = Math.Clamp(SumIntegral(binIntegral, local) / (255.0 * area), 0.0, 1.0);
        double occupancyScore = 1.0 - Math.Clamp(Math.Abs(foregroundOcc - 0.50) / 0.50, 0.0, 1.0);

        double cx = searchRect.X + local.X + local.Width / 2.0;
        double cy = searchRect.Y + local.Y + local.Height / 2.0;
        double imageCx = imageSize.Width / 2.0;
        double imageCy = imageSize.Height / 2.0;
        double diag = Math.Sqrt(imageCx * imageCx + imageCy * imageCy);
        double centerDist = Math.Sqrt((cx - imageCx) * (cx - imageCx) + (cy - imageCy) * (cy - imageCy)) / Math.Max(1.0, diag);
        double centerScore = 1.0 - Math.Clamp(centerDist, 0.0, 1.0);

        Rect global = new Rect(searchRect.X + local.X, searchRect.Y + local.Y, local.Width, local.Height);
        double borderPenalty = CountTouchedBorders(global, imageSize) > 0 ? 0.35 : 0.0;

        int topLimit = (int)Math.Round(imageSize.Height * Math.Max(_profile.TopBandFraction, _profile.IgnoreTopFraction));
        double topPenalty = global.Y < topLimit ? 0.18 : 0.0;

        int bottomLimit = imageSize.Height - (int)Math.Round(imageSize.Height * _profile.IgnoreBottomFraction);
        double bottomPenalty = _profile.IgnoreBottomFraction > 0 && global.Bottom > bottomLimit ? 0.45 : 0.0;

        double internalStructureScore = _profile.UseInternalStructureScore
            ? ComputeInternalVerticalStructureScore(grayIntegral, local)
            : 0.0;

        return
            2.20 * edgeBorderScore +
            1.10 * contrastScore +
            0.35 * occupancyScore +
            0.45 * centerScore +
            _profile.InternalStructureWeight * internalStructureScore -
            borderPenalty -
            topPenalty -
            bottomPenalty;
    }


    private static double ComputeInternalVerticalStructureScore(double[,] grayIntegral, Rect local)
    {
        if (local.Width < 8 || local.Height < 8)
            return 0.0;

        int innerMarginX = Math.Max(2, (int)Math.Round(local.Width * 0.18));
        int innerMarginY = Math.Max(2, (int)Math.Round(local.Height * 0.10));
        int x1 = local.X + innerMarginX;
        int x2 = local.Right - innerMarginX;
        int y1 = local.Y + innerMarginY;
        int y2 = local.Bottom - innerMarginY;

        if (x2 <= x1 + 3 || y2 <= y1 + 3)
            return 0.0;

        int cols = x2 - x1;
        double[] profile = new double[cols];
        for (int i = 0; i < cols; i++)
        {
            var columnRect = new Rect(x1 + i, y1, 1, y2 - y1);
            profile[i] = SumIntegral(grayIntegral, columnRect) / Math.Max(1, columnRect.Height);
        }

        double mean = profile.Average();
        double variance = profile.Select(v => (v - mean) * (v - mean)).Average();
        double contrast = Math.Clamp(Math.Sqrt(variance) / 64.0, 0.0, 1.0);

        int transitions = 0;
        for (int i = 1; i < profile.Length; i++)
        {
            if ((profile[i - 1] - mean) * (profile[i] - mean) < 0)
                transitions++;
        }

        double transitionScore = Math.Clamp(transitions / 8.0, 0.0, 1.0);
        return 0.65 * contrast + 0.35 * transitionScore;
    }

    private Rect RefineRectByEdgeSnap(Mat img8, Rect currentRect, OpenCvSharp.Size imageSize)
    {
        try
        {
            Rect rect = ClampRect(currentRect, imageSize);
            if (rect.Width < 8 || rect.Height < 8)
                return currentRect;

            using var roi = new Mat(img8, rect);
            using var blur = new Mat();
            Cv2.GaussianBlur(roi, blur, new OpenCvSharp.Size(3, 3), 0);

            using var sobelX = new Mat();
            using var sobelY = new Mat();
            using var absX = new Mat();
            using var absY = new Mat();

            Cv2.Sobel(blur, sobelX, MatType.CV_16S, 1, 0, 3);
            Cv2.Sobel(blur, sobelY, MatType.CV_16S, 0, 1, 3);
            Cv2.ConvertScaleAbs(sobelX, absX);
            Cv2.ConvertScaleAbs(sobelY, absY);

            int maxShrinkX = Math.Clamp((int)Math.Round(rect.Width * _profile.EdgeSnapMaxShrinkFraction), 1, Math.Max(1, rect.Width / 2 - 2));
            int maxShrinkY = Math.Clamp((int)Math.Round(rect.Height * _profile.EdgeSnapMaxShrinkFraction), 1, Math.Max(1, rect.Height / 2 - 2));

            int left = FindBestVerticalEdge(absX, 0, maxShrinkX, preferNearStart: true);
            int right = FindBestVerticalEdge(absX, rect.Width - 1 - maxShrinkX, rect.Width - 1, preferNearStart: false);
            int top = FindBestHorizontalEdge(absY, 0, maxShrinkY, preferNearStart: true);
            int bottom = FindBestHorizontalEdge(absY, rect.Height - 1 - maxShrinkY, rect.Height - 1, preferNearStart: false);

            if (right <= left + 3 || bottom <= top + 3)
                return currentRect;

            Rect snapped = new Rect(
                rect.X + left,
                rect.Y + top,
                right - left + 1,
                bottom - top + 1);

            snapped = ClampRect(snapped, imageSize);

            double areaRatio = (snapped.Width * snapped.Height) / Math.Max(1.0, rect.Width * rect.Height);
            if (areaRatio < _profile.EdgeSnapMinAreaKeepFraction)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Edge snap rejected by area ratio. Current={CX},{CY},{CW},{CH}, Snapped={SX},{SY},{SW},{SH}, Ratio={Ratio:F2}",
                    rect.X, rect.Y, rect.Width, rect.Height,
                    snapped.X, snapped.Y, snapped.Width, snapped.Height, areaRatio);
                return currentRect;
            }

            LoggerHelper.Debug(
                "SAM DETECTOR: Edge snap accepted. Current={CX},{CY},{CW},{CH}, Snapped={SX},{SY},{SW},{SH}, Ratio={Ratio:F2}",
                rect.X, rect.Y, rect.Width, rect.Height,
                snapped.X, snapped.Y, snapped.Width, snapped.Height, areaRatio);

            return snapped;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("SAM DETECTOR: Edge snap failed, using current rectangle. Error={Error}", ex.Message);
            return currentRect;
        }
    }

    private static int FindBestVerticalEdge(Mat absX, int startX, int endX, bool preferNearStart)
    {
        startX = Math.Clamp(startX, 0, Math.Max(0, absX.Cols - 1));
        endX = Math.Clamp(endX, 0, Math.Max(0, absX.Cols - 1));
        if (endX < startX)
            (startX, endX) = (endX, startX);

        double bestScore = double.NegativeInfinity;
        int bestX = preferNearStart ? startX : endX;
        int span = Math.Max(1, endX - startX);

        for (int x = startX; x <= endX; x++)
        {
            double sum = 0.0;
            for (int y = 0; y < absX.Rows; y++)
                sum += absX.At<byte>(y, x);

            double mean = sum / Math.Max(1, absX.Rows);
            double distNorm = preferNearStart
                ? (x - startX) / (double)span
                : (endX - x) / (double)span;

            double score = mean * (1.0 - 0.22 * distNorm);

            if (score > bestScore)
            {
                bestScore = score;
                bestX = x;
            }
        }

        return bestX;
    }

    private static int FindBestHorizontalEdge(Mat absY, int startY, int endY, bool preferNearStart)
    {
        startY = Math.Clamp(startY, 0, Math.Max(0, absY.Rows - 1));
        endY = Math.Clamp(endY, 0, Math.Max(0, absY.Rows - 1));
        if (endY < startY)
            (startY, endY) = (endY, startY);

        double bestScore = double.NegativeInfinity;
        int bestY = preferNearStart ? startY : endY;
        int span = Math.Max(1, endY - startY);

        for (int y = startY; y <= endY; y++)
        {
            double sum = 0.0;
            for (int x = 0; x < absY.Cols; x++)
                sum += absY.At<byte>(y, x);

            double mean = sum / Math.Max(1, absY.Cols);
            double distNorm = preferNearStart
                ? (y - startY) / (double)span
                : (endY - y) / (double)span;

            double score = mean * (1.0 - 0.22 * distNorm);

            if (score > bestScore)
            {
                bestScore = score;
                bestY = y;
            }
        }

        return bestY;
    }

    private static Mat BuildBinaryForeground(Mat src8)
    {
        var bin = new Mat();
        Cv2.Threshold(src8, bin, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

        int nonZero = Cv2.CountNonZero(bin);
        if (nonZero > bin.Rows * bin.Cols * 0.70)
            Cv2.BitwiseNot(bin, bin);

        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(3, 3));
        Cv2.MorphologyEx(bin, bin, MorphTypes.Open, kernel, iterations: 1);
        Cv2.MorphologyEx(bin, bin, MorphTypes.Close, kernel, iterations: 1);

        return bin;
    }

    private static double[,] BuildIntegralU8(Mat src8)
    {
        double[,] integral = new double[src8.Rows + 1, src8.Cols + 1];

        for (int y = 0; y < src8.Rows; y++)
        {
            double rowSum = 0.0;
            for (int x = 0; x < src8.Cols; x++)
            {
                rowSum += src8.At<byte>(y, x);
                integral[y + 1, x + 1] = integral[y, x + 1] + rowSum;
            }
        }

        return integral;
    }

    private static double SumIntegral(double[,] integral, Rect rect)
    {
        int rows = integral.GetLength(0) - 1;
        int cols = integral.GetLength(1) - 1;

        int x1 = Math.Clamp(rect.X, 0, cols);
        int y1 = Math.Clamp(rect.Y, 0, rows);
        int x2 = Math.Clamp(rect.Right, x1, cols);
        int y2 = Math.Clamp(rect.Bottom, y1, rows);

        return integral[y2, x2] - integral[y1, x2] - integral[y2, x1] + integral[y1, x1];
    }

    private static Rect ClampLocalRect(Rect rect, OpenCvSharp.Size size)
    {
        int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 1));
        int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 1));
        int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
        int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private Rect RefineRectByProjection(Mat img8, Rect initialRect, OpenCvSharp.Size imageSize)
    {
        try
        {
            Rect expanded = ExpandRect(initialRect, imageSize, _profile.ProjectionMarginFraction);
            if (expanded.Width <= 4 || expanded.Height <= 4)
                return initialRect;

            using var roi = new Mat(img8, expanded);
            using var blur = new Mat();
            Cv2.GaussianBlur(roi, blur, new OpenCvSharp.Size(3, 3), 0);

            using var bin = new Mat();
            Cv2.Threshold(blur, bin, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            // In normal SAM exports the sample is brighter than the black background. If a rare inversion
            // happens, keep foreground as the minority/central material rather than the whole background.
            int nonZero = Cv2.CountNonZero(bin);
            if (nonZero > bin.Rows * bin.Cols * 0.75)
                Cv2.BitwiseNot(bin, bin);

            using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(3, 3));
            Cv2.MorphologyEx(bin, bin, MorphTypes.Open, kernel, iterations: 1);
            Cv2.MorphologyEx(bin, bin, MorphTypes.Close, kernel, iterations: 1);

            int[] colCounts = new int[bin.Cols];
            int[] rowCounts = new int[bin.Rows];

            for (int y = 0; y < bin.Rows; y++)
            {
                for (int x = 0; x < bin.Cols; x++)
                {
                    if (bin.At<byte>(y, x) == 0)
                        continue;

                    colCounts[x]++;
                    rowCounts[y]++;
                }
            }

            int minColCount = Math.Max(2, (int)Math.Round(bin.Rows * _profile.ProjectionOccupancyFraction));
            int minRowCount = Math.Max(2, (int)Math.Round(bin.Cols * _profile.ProjectionOccupancyFraction));

            var colRun = FindLargestRun(colCounts, minColCount);
            var rowRun = FindLargestRun(rowCounts, minRowCount);

            if (colRun is null || rowRun is null)
            {
                LoggerHelper.Debug("SAM DETECTOR: Projection refinement skipped; no stable projection run found. Initial={X},{Y},{W},{H}",
                    initialRect.X, initialRect.Y, initialRect.Width, initialRect.Height);
                return initialRect;
            }

            Rect refined = new Rect(
                expanded.X + colRun.Value.Start,
                expanded.Y + rowRun.Value.Start,
                Math.Max(1, colRun.Value.End - colRun.Value.Start + 1),
                Math.Max(1, rowRun.Value.End - rowRun.Value.Start + 1));

            refined = ClampRect(refined, imageSize);

            double initialArea = Math.Max(1.0, initialRect.Width * initialRect.Height);
            double refinedArea = Math.Max(1.0, refined.Width * refined.Height);
            double areaRatio = refinedArea / initialArea;

            if (areaRatio < _profile.ProjectionMinAreaKeepFraction ||
                areaRatio > _profile.ProjectionMaxAreaGrowFraction)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Projection refinement rejected by area ratio. Initial={IX},{IY},{IW},{IH}, Refined={RX},{RY},{RW},{RH}, Ratio={Ratio:F2}",
                    initialRect.X, initialRect.Y, initialRect.Width, initialRect.Height,
                    refined.X, refined.Y, refined.Width, refined.Height, areaRatio);
                return initialRect;
            }

            LoggerHelper.Debug(
                "SAM DETECTOR: Projection refinement accepted. Initial={IX},{IY},{IW},{IH}, Refined={RX},{RY},{RW},{RH}, Ratio={Ratio:F2}",
                initialRect.X, initialRect.Y, initialRect.Width, initialRect.Height,
                refined.X, refined.Y, refined.Width, refined.Height, areaRatio);

            return refined;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("SAM DETECTOR: Projection refinement failed, using initial rectangle. Error={Error}", ex.Message);
            return initialRect;
        }
    }

    private static (int Start, int End)? FindLargestRun(int[] values, int threshold)
    {
        int bestStart = -1;
        int bestEnd = -1;
        int currentStart = -1;

        for (int i = 0; i < values.Length; i++)
        {
            bool active = values[i] >= threshold;
            if (active && currentStart < 0)
                currentStart = i;

            bool endsHere = (!active || i == values.Length - 1) && currentStart >= 0;
            if (!endsHere)
                continue;

            int currentEnd = active && i == values.Length - 1 ? i : i - 1;
            if (bestStart < 0 || currentEnd - currentStart > bestEnd - bestStart)
            {
                bestStart = currentStart;
                bestEnd = currentEnd;
            }

            currentStart = -1;
        }

        if (bestStart < 0 || bestEnd < bestStart)
            return null;

        return (bestStart, bestEnd);
    }

    private sealed class SampleMaskInfo
    {
        public OpenCvSharp.Point[] Polygon { get; set; } = Array.Empty<OpenCvSharp.Point>();
        public int AreaPixels { get; set; }
    }

    private SampleMaskInfo BuildSampleMaskPolygon(
        Mat img8,
        Rect finalRect,
        OpenCvSharp.Size imageSize,
        string? debugOutputDir,
        string baseName)
    {
        try
        {
            Rect workRect = ExpandRect(finalRect, imageSize, marginFraction: 0.12);
            if (workRect.Width < 4 || workRect.Height < 4)
                return BuildRectMaskInfo(finalRect, imageSize);

            using var roi = new Mat(img8, workRect);
            using var blur = new Mat();
            Cv2.GaussianBlur(roi, blur, new OpenCvSharp.Size(3, 3), 0);

            using var otsu = new Mat();
            Cv2.Threshold(blur, otsu, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            using var inv = new Mat();
            Cv2.BitwiseNot(otsu, inv);

            SampleMaskInfo? best = null;
            double bestScore = double.NegativeInfinity;

            EvaluateSampleMaskOrientation(otsu, inverted: false, workRect, finalRect, imageSize, ref best, ref bestScore);
            EvaluateSampleMaskOrientation(inv, inverted: true, workRect, finalRect, imageSize, ref best, ref bestScore);

            if (best is null || best.Polygon.Length < 3 || best.AreaPixels <= 0)
            {
                LoggerHelper.Debug(
                    "SAM DETECTOR: Sample polygon fallback to rectangle. Rect={X},{Y},{W},{H}",
                    finalRect.X, finalRect.Y, finalRect.Width, finalRect.Height);

                return BuildRectMaskInfo(finalRect, imageSize);
            }

            if (!string.IsNullOrWhiteSpace(debugOutputDir))
                SaveSampleMaskDebug(img8, best.Polygon, finalRect, debugOutputDir, baseName);

            return best;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning(
                "SAM DETECTOR: Sample polygon extraction failed. Falling back to rectangle. Error={Error}",
                ex.Message);

            return BuildRectMaskInfo(finalRect, imageSize);
        }
    }

    private static void EvaluateSampleMaskOrientation(
        Mat binary,
        bool inverted,
        Rect workRect,
        Rect finalRect,
        OpenCvSharp.Size imageSize,
        ref SampleMaskInfo? best,
        ref double bestScore)
    {
        using var cleaned = binary.Clone();

        int k = MakeOddKernel(new OpenCvSharp.Size(workRect.Width, workRect.Height), 0.020, minimum: 3);
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(k, k));

        Cv2.MorphologyEx(cleaned, cleaned, MorphTypes.Close, kernel, iterations: 2);
        Cv2.MorphologyEx(cleaned, cleaned, MorphTypes.Open, kernel, iterations: 1);

        Cv2.FindContours(
            cleaned,
            out OpenCvSharp.Point[][] contours,
            out _,
            RetrievalModes.External,
            ContourApproximationModes.ApproxSimple);

        foreach (OpenCvSharp.Point[] contourLocal in contours)
        {
            double areaLocal = Math.Abs(Cv2.ContourArea(contourLocal));
            if (areaLocal < Math.Max(12.0, finalRect.Width * finalRect.Height * 0.35))
                continue;

            if (areaLocal > workRect.Width * workRect.Height * 0.96)
                continue;

            Rect localRect = Cv2.BoundingRect(contourLocal);
            Rect fullRect = new Rect(
                workRect.X + localRect.X,
                workRect.Y + localRect.Y,
                localRect.Width,
                localRect.Height);

            double iou = RectIoU(fullRect, finalRect);
            if (iou < 0.25)
                continue;

            double cx = fullRect.X + fullRect.Width / 2.0;
            double cy = fullRect.Y + fullRect.Height / 2.0;
            double targetCx = finalRect.X + finalRect.Width / 2.0;
            double targetCy = finalRect.Y + finalRect.Height / 2.0;
            double centerDist = Math.Sqrt((cx - targetCx) * (cx - targetCx) + (cy - targetCy) * (cy - targetCy));
            double centerNorm = centerDist / Math.Max(1.0, Math.Sqrt(finalRect.Width * finalRect.Width + finalRect.Height * finalRect.Height));
            double centerScore = 1.0 - Math.Clamp(centerNorm, 0.0, 1.0);

            double rectArea = Math.Max(1.0, finalRect.Width * finalRect.Height);
            double areaRatio = areaLocal / rectArea;
            double areaFit = Math.Exp(-2.0 * Math.Abs(Math.Log(Math.Max(0.05, areaRatio))));

            bool touchesWorkBorder =
                localRect.X <= 1 ||
                localRect.Y <= 1 ||
                localRect.Right >= workRect.Width - 2 ||
                localRect.Bottom >= workRect.Height - 2;

            double borderPenalty = touchesWorkBorder ? 0.35 : 0.0;
            double inversionPenalty = inverted ? 0.10 : 0.0;

            double score = 1.25 * iou + 0.85 * centerScore + 0.70 * areaFit - borderPenalty - inversionPenalty;

            OpenCvSharp.Point[] contourFull = contourLocal
                .Select(pt => new OpenCvSharp.Point(pt.X + workRect.X, pt.Y + workRect.Y))
                .ToArray();

            OpenCvSharp.Point[] hull = Cv2.ConvexHull(contourFull);
            double perimeter = Cv2.ArcLength(hull, true);
            double epsilon = Math.Max(1.0, 0.006 * perimeter);
            OpenCvSharp.Point[] polygon = Cv2.ApproxPolyDP(hull, epsilon, true);

            if (polygon.Length < 3)
                continue;

            polygon = polygon
                .Select(pt => new OpenCvSharp.Point(
                    Math.Clamp(pt.X, 0, imageSize.Width - 1),
                    Math.Clamp(pt.Y, 0, imageSize.Height - 1)))
                .ToArray();

            int maskArea = CountPolygonPixels(polygon, imageSize);
            if (maskArea <= 0)
                continue;

            // Keep the polygon from becoming a larger denominator than the bounding rectangle.
            // This is a safety guard against accidentally selecting the background contour.
            double polygonVsRect = maskArea / Math.Max(1.0, finalRect.Width * finalRect.Height);
            if (polygonVsRect < 0.35 || polygonVsRect > 1.12)
                continue;

            if (score > bestScore)
            {
                bestScore = score;
                best = new SampleMaskInfo
                {
                    Polygon = polygon,
                    AreaPixels = maskArea
                };
            }
        }
    }

    private static SampleMaskInfo BuildRectMaskInfo(Rect rect, OpenCvSharp.Size imageSize)
    {
        Rect r = ClampRect(rect, imageSize);
        OpenCvSharp.Point[] polygon = RectToPolygon(r);
        return new SampleMaskInfo
        {
            Polygon = polygon,
            AreaPixels = Math.Max(1, r.Width * r.Height)
        };
    }

    private static OpenCvSharp.Point[] RectToPolygon(Rect r)
    {
        return new[]
        {
            new OpenCvSharp.Point(r.X, r.Y),
            new OpenCvSharp.Point(r.Right - 1, r.Y),
            new OpenCvSharp.Point(r.Right - 1, r.Bottom - 1),
            new OpenCvSharp.Point(r.X, r.Bottom - 1)
        };
    }

    private static int CountPolygonPixels(OpenCvSharp.Point[] polygon, OpenCvSharp.Size imageSize)
    {
        using var mask = Mat.Zeros(imageSize, MatType.CV_8UC1);
        Cv2.FillPoly(mask, new[] { polygon }, Scalar.White);
        return Cv2.CountNonZero(mask);
    }

    private static double RectIoU(Rect a, Rect b)
    {
        int x1 = Math.Max(a.X, b.X);
        int y1 = Math.Max(a.Y, b.Y);
        int x2 = Math.Min(a.Right, b.Right);
        int y2 = Math.Min(a.Bottom, b.Bottom);

        double inter = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
        double union = Math.Max(1.0, a.Width * a.Height + b.Width * b.Height - inter);
        return inter / union;
    }



    private List<string> BuildDetectionWarnings(
        Candidate best,
        Candidate? second,
        Rect initialRect,
        Rect finalRect,
        SampleMaskInfo sampleMask,
        OpenCvSharp.Size imageSize,
        bool usedFallbackDetector,
        double fallbackScore,
        double confidence)
    {
        var warnings = new List<string>();

        // Using a fallback detector is not automatically a failure.
        // In several noisy SAM gates the threshold/contour branch is weak,
        // but the structural/preset fallback can still return a very good sample box.
        // Only warn about fallback usage when the final confidence is not high;
        // otherwise preserve the UsedFallbackDetector flag in metadata/diagnostics without
        // forcing an otherwise good detection to appear as Medium/failed.
        if (usedFallbackDetector && confidence < _profile.HighConfidenceThreshold)
            warnings.Add("Fallback detector used because contour confidence was weak; review recommended.");

        if (confidence < _profile.MediumConfidenceThreshold)
            warnings.Add("Low detector confidence; manual review recommended.");
        else if (confidence < _profile.HighConfidenceThreshold)
            warnings.Add("Medium detector confidence; review recommended for noisy samples.");

        if (CountTouchedBorders(finalRect, imageSize) > 0)
            warnings.Add("Final sample rectangle touches image border.");

        double areaFraction = finalRect.Width * finalRect.Height / Math.Max(1.0, imageSize.Width * imageSize.Height);
        if (areaFraction > _profile.BorderConnectedMaxAreaFraction)
            warnings.Add("Detected sample area is large relative to image; possible background merge.");

        PresetFitInfo finalFit = EvaluatePresetFit(finalRect, imageSize);
        if (finalFit.HasPreset && finalFit.FitScore < 0.45)
            warnings.Add("Detected sample size differs strongly from active preset.");

        if (sampleMask.AreaPixels <= 0)
            warnings.Add("Sample mask area is zero; rectangle fallback may be required.");

        if (second is not null && Math.Abs(best.Score - second.Score) < 0.10)
            warnings.Add("Top two sample candidates have similar scores.");

        double rectChange = 1.0 - RectIoU(initialRect, finalRect);
        if (rectChange > 0.70)
            warnings.Add("Large refinement shift between initial and final sample region.");

        if (usedFallbackDetector && fallbackScore < _profile.GlobalPresetWindowMinScore + 0.12)
            warnings.Add("Fallback score is close to the acceptance threshold.");

        return warnings;
    }

    private string GetConfidenceLevel(double confidence, List<string> warnings)
    {
        if (confidence >= _profile.HighConfidenceThreshold && warnings.Count == 0)
            return "High";

        if (confidence >= _profile.MediumConfidenceThreshold)
            return "Medium";

        return "Low";
    }

    private static int CountTouchedBorders(Rect rect, OpenCvSharp.Size imageSize)
    {
        int count = 0;
        if (rect.X <= 1) count++;
        if (rect.Y <= 1) count++;
        if (rect.Right >= imageSize.Width - 2) count++;
        if (rect.Bottom >= imageSize.Height - 2) count++;
        return count;
    }

    private static Rect ExpandRectByPixels(Rect rect, OpenCvSharp.Size size, int margin)
    {
        int x1 = Math.Max(0, rect.X - margin);
        int y1 = Math.Max(0, rect.Y - margin);
        int x2 = Math.Min(size.Width, rect.Right + margin);
        int y2 = Math.Min(size.Height, rect.Bottom + margin);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static int MakeOddKernel(OpenCvSharp.Size size, double fraction, int minimum)
    {
        int k = Math.Max(minimum, (int)Math.Round(Math.Min(size.Width, size.Height) * fraction));
        if (k % 2 == 0) k++;
        return k;
    }

    private static Rect PadRect(Rect rect, OpenCvSharp.Size size, double paddingFraction)
    {
        int pad = (int)Math.Round(Math.Min(size.Width, size.Height) * paddingFraction);

        int x1 = Math.Max(0, rect.X - pad);
        int y1 = Math.Max(0, rect.Y - pad);
        int x2 = Math.Min(size.Width, rect.Right + pad);
        int y2 = Math.Min(size.Height, rect.Bottom + pad);

        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static Rect ExpandRect(Rect rect, OpenCvSharp.Size size, double marginFraction)
    {
        int margin = Math.Max(2, (int)Math.Round(Math.Min(rect.Width, rect.Height) * marginFraction));
        int x1 = Math.Max(0, rect.X - margin);
        int y1 = Math.Max(0, rect.Y - margin);
        int x2 = Math.Min(size.Width, rect.Right + margin);
        int y2 = Math.Min(size.Height, rect.Bottom + margin);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static Rect ClampRect(Rect rect, OpenCvSharp.Size size)
    {
        int x1 = Math.Max(0, rect.X);
        int y1 = Math.Max(0, rect.Y);
        int x2 = Math.Min(size.Width, rect.Right);
        int y2 = Math.Min(size.Height, rect.Bottom);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static double ComputeConfidence(double best, double second)
    {
        double gap = best - second;
        return Math.Clamp(0.55 + gap, 0.0, 1.0);
    }

    private static void SaveCandidateDebugImage(Mat img8, List<Candidate> candidates, string debugOutputDir, string baseName)
    {
        using var vis = new Mat();
        Cv2.CvtColor(img8, vis, ColorConversionCodes.GRAY2BGR);

        var ordered = candidates.OrderByDescending(c => c.Score).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            var c = ordered[i];
            Scalar color = i == 0 ? new Scalar(0, 255, 0) : new Scalar(0, 215, 255);

            Cv2.Rectangle(vis, c.Rect, color, 2);
            Cv2.PutText(
                vis,
                $"{i + 1}:{c.Score:F2} fit:{c.PresetFitScore:F2}",
                new OpenCvSharp.Point(c.Rect.X, Math.Max(15, c.Rect.Y - 5)),
                HersheyFonts.HersheySimplex,
                0.45,
                color,
                1,
                LineTypes.AntiAlias);
        }

        vis.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_03_candidates.png"));
    }

    private static void SaveChosenDebugImage(
        Mat img8,
        Rect initialRect,
        Rect projectionRect,
        Rect presetSnappedRect,
        Rect edgeSnappedRect,
        Rect finalRect,
        OpenCvSharp.Point[] samplePolygon,
        string debugOutputDir,
        string baseName)
    {
        using var vis = new Mat();
        Cv2.CvtColor(img8, vis, ColorConversionCodes.GRAY2BGR);

        // Yellow = initial contour bounding box.
        // Cyan = projection-refined box.
        // Orange = preset-guided window snap.
        // Blue = inward edge snap.
        // Green = final output rectangle.
        // Magenta = sample area polygon used for delamination denominator.
        Cv2.Rectangle(vis, initialRect, new Scalar(0, 215, 255), 2);
        Cv2.Rectangle(vis, projectionRect, new Scalar(255, 255, 0), 2);
        Cv2.Rectangle(vis, presetSnappedRect, new Scalar(0, 140, 255), 2);
        Cv2.Rectangle(vis, edgeSnappedRect, new Scalar(255, 0, 0), 2);
        Cv2.Rectangle(vis, finalRect, new Scalar(0, 255, 0), 2);

        if (samplePolygon.Length >= 3)
            Cv2.Polylines(vis, new[] { samplePolygon }, true, new Scalar(255, 0, 255), 2, LineTypes.AntiAlias);

        Cv2.PutText(
            vis,
            "yellow=initial, cyan=projection, orange=preset snap, blue=edge snap, green=final",
            new OpenCvSharp.Point(Math.Max(5, finalRect.X), Math.Max(20, finalRect.Y - 8)),
            HersheyFonts.HersheySimplex,
            0.38,
            new Scalar(0, 255, 0),
            1,
            LineTypes.AntiAlias);

        vis.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_04_chosen_sample.png"));
    }

    private static void SaveSampleMaskDebug(
        Mat img8,
        OpenCvSharp.Point[] samplePolygon,
        Rect finalRect,
        string debugOutputDir,
        string baseName)
    {
        using var vis = new Mat();
        Cv2.CvtColor(img8, vis, ColorConversionCodes.GRAY2BGR);

        using var fill = Mat.Zeros(img8.Size(), MatType.CV_8UC3);
        Cv2.FillPoly(fill, new[] { samplePolygon }, new Scalar(255, 0, 255));
        Cv2.AddWeighted(vis, 1.0, fill, 0.28, 0.0, vis);

        Cv2.Rectangle(vis, finalRect, new Scalar(0, 255, 0), 2);
        Cv2.Polylines(vis, new[] { samplePolygon }, true, new Scalar(255, 0, 255), 2, LineTypes.AntiAlias);

        Cv2.PutText(
            vis,
            "magenta filled region = sample area denominator",
            new OpenCvSharp.Point(8, 20),
            HersheyFonts.HersheySimplex,
            0.45,
            new Scalar(255, 0, 255),
            1,
            LineTypes.AntiAlias);

        vis.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_06_sample_area_mask.png"));
    }


    private Mat NormalizeContrast(Mat src8)
    {
        try
        {
            var dst = new Mat();
            int tile = Math.Clamp(_profile.ClaheTileGridSize, 2, 32);
            using var clahe = Cv2.CreateCLAHE(_profile.ClaheClipLimit, new OpenCvSharp.Size(tile, tile));
            clahe.Apply(src8, dst);
            return dst;
        }
        catch (Exception ex)
        {
            LoggerHelper.Debug("SAM DETECTOR: CLAHE contrast normalization failed; using histogram equalization. Error={Error}", ex.Message);
            var dst = new Mat();
            Cv2.EqualizeHist(src8, dst);
            return dst;
        }
    }

    private static Mat ToUint8(Mat src)
    {
        if (src.Type() == MatType.CV_8UC1)
            return src.Clone();

        using var f = new Mat();
        src.ConvertTo(f, MatType.CV_32F);

        Cv2.MinMaxLoc(f, out double minVal, out double maxVal);

        if (maxVal - minVal < 1e-6)
            return Mat.Zeros(src.Size(), MatType.CV_8UC1);

        using var shifted = new Mat();
        using var scaled = new Mat();
        using var norm = new Mat();

        Cv2.Subtract(f, new Scalar(minVal), shifted);
        Cv2.Divide(shifted, new Scalar(maxVal - minVal), scaled);
        Cv2.Multiply(scaled, new Scalar(255.0), scaled);
        scaled.ConvertTo(norm, MatType.CV_8UC1);

        return norm.Clone();
    }
}
