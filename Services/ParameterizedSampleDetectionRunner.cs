using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System.Diagnostics;
using CvPoint = OpenCvSharp.Point;
using CvSize = OpenCvSharp.Size;

namespace RFGAN.SampleMapper.Services;

public sealed class ParameterizedSampleDetectionRunner
{
    private sealed class Candidate
    {
        public Rect Rect { get; init; }
        public CvPoint[] Contour { get; init; } = Array.Empty<CvPoint>();
        public double Area { get; init; }
        public double Solidity { get; init; }
        public double Rectangularity { get; init; }
        public double AspectRatio { get; init; }
        public double EdgeStrength { get; init; }
        public double Score { get; init; }
    }

    public DetectionCalibrationResult Run(
        string imagePath,
        UnifiedSampleDetectionPreset? preset,
        SampleType sampleType,
        Rect? referenceRect = null)
    {
        SampleDetectionParameters parameters = UnifiedPresetGeometryHelper.BuildEffectiveDetectionParameters(preset);
        return RunInternal(imagePath, parameters, sampleType, preset?.Clone(), referenceRect);
    }

    public DetectionCalibrationResult Run(
        string imagePath,
        SampleDetectionParameters parameters,
        SampleType sampleType,
        Rect? referenceRect = null)
    {
        SampleDetectionParameters effective = (parameters ?? SampleDetectionParameters.CreateDefault()).Clone();
        return RunInternal(imagePath, effective, sampleType, null, referenceRect);
    }

    private DetectionCalibrationResult RunInternal(
        string imagePath,
        SampleDetectionParameters parameters,
        SampleType sampleType,
        UnifiedSampleDetectionPreset? activePresetSnapshot,
        Rect? referenceRect = null)
    {
        var sw = Stopwatch.StartNew();
        var result = new DetectionCalibrationResult
        {
            SourceImagePath = imagePath,
            ActivePresetName = activePresetSnapshot?.PresetName ?? string.Empty,
            ActivePresetSnapshot = activePresetSnapshot?.Clone(),
            EffectiveDetectionParameters = parameters.Clone()
        };

        try
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                result.FailureReason = "Load one SAM image first.";
                return result;
            }

            using Mat raw = Cv2.ImRead(imagePath, ImreadModes.Unchanged);
            if (raw.Empty())
            {
                result.FailureReason = "OpenCV could not read the selected image.";
                return result;
            }

            LoggerHelper.Information(
                "Detection started using preset: {PresetName}. Effective threshold mode: {ThresholdMode}. Effective CLAHE enabled: {ClaheEnabled}. Effective expected geometry: {ExpectedWidth}x{ExpectedHeight} +/- {WidthTol:P1}x{HeightTol:P1}",
                string.IsNullOrWhiteSpace(result.ActivePresetName) ? "<default>" : result.ActivePresetName,
                parameters.ThresholdMode,
                parameters.EnableClahe,
                parameters.ExpectedWidth,
                parameters.ExpectedHeight,
                parameters.WidthTolerance,
                parameters.HeightTolerance);

            using Mat gray = ConvertToGray(raw);
            AddStage(result, 1, "raw", "Raw", "Original SAM C-scan image loaded from disk.", raw);
            AddStage(result, 2, "grayscale", "Grayscale", "Color input converted to a single intensity channel.", gray);

            using Mat normalized = Normalize(gray, parameters);
            AddStage(result, 3, "normalized_8bit", "Normalized 8-bit", "Image converted to 8-bit using min/max or percentile normalization.", normalized);

            using Mat clahe = ApplyClahe(normalized, parameters);
            AddStage(result, 4, "clahe", "CLAHE", parameters.EnableClahe ? "Local contrast enhanced with CLAHE." : "CLAHE disabled; normalized image passed through.", clahe);

            using Mat blur = ApplyBlur(clahe, parameters);
            AddStage(result, 5, "blur", "Blur", $"Denoising mode: {parameters.BlurType}.", blur);

            using Mat threshold = ApplyThreshold(blur, parameters);
            AddStage(result, 6, "threshold", "Threshold", $"Foreground mask from {parameters.ThresholdMode} thresholding.", threshold);

            using Mat morphOpen = ApplyMorphology(threshold, MorphTypes.Open, parameters.OpenKernelSize, parameters.OpenIterations, parameters.KernelShape);
            AddStage(result, 7, "morph_open", "Morph open", "Small isolated foreground speckles removed.", morphOpen);

            using Mat morphClose = ApplyMorphology(morphOpen, MorphTypes.Close, parameters.CloseKernelSize, parameters.CloseIterations, parameters.KernelShape);
            if (parameters.FillHoles)
                FillBinaryHoles(morphClose);
            AddStage(result, 8, "morph_close", "Morph close", "Foreground gaps closed; optional hole filling applied.", morphClose);

            var candidates = FindAndScoreCandidates(morphClose, blur, parameters);
            result.CandidateCount = candidates.Count;
            result.ConfidenceEvolution.Add(new DetectionConfidencePoint
            {
                Stage = 1,
                Name = "Candidate scoring",
                CandidateCount = candidates.Count,
                Confidence = candidates.Count == 0 ? 0 : Clamp01(candidates.Max(c => c.Score)),
                Roi = candidates.Count == 0 ? new Rect() : candidates.OrderByDescending(c => c.Score).First().Rect
            });
            AddStage(result, 9, "contours", "Contours", $"{candidates.Count} rectangular candidate(s) survived filtering.", DrawCandidates(blur, candidates));

            Candidate? selected = candidates.OrderByDescending(c => c.Score).FirstOrDefault();
            if (selected is null)
            {
                result.FailureReason = "No candidate survived the contour filters. Lower min area/rectangularity/solidity or adjust thresholding.";
                result.Warnings.Add(result.FailureReason);
                result.ProcessingTimeMs = sw.ElapsedMilliseconds;
                return result;
            }

            result.InitialCandidateRect = selected.Rect;
            result.SelectedCandidateScore = selected.Score;
            result.Rectangularity = selected.Rectangularity;
            result.Solidity = selected.Solidity;
            result.EdgeStrength = selected.EdgeStrength;
            AddStage(result, 10, "selected_candidate", "Selected candidate", "Highest-scoring candidate before local refinement.", DrawRects(blur, selected.Rect, null, null, null, null, null));

            Rect projection = parameters.EnableProjectionRefinement
                ? RefineByProjection(morphClose, selected.Rect, parameters)
                : selected.Rect;
            projection = ApplyPadding(projection, parameters.PaddingAfterProjection, blur.Size());
            result.ProjectionRect = projection;
            result.ConfidenceEvolution.Add(new DetectionConfidencePoint
            {
                Stage = 2,
                Name = "Projection refinement",
                CandidateCount = candidates.Count,
                Confidence = RefinedConfidence(selected.Rect, projection, selected.Score),
                Roi = projection
            });
            AddStage(result, 11, "projection_refinement", "Projection refinement", "ROI refined from row/column foreground occupancy.", DrawRects(blur, selected.Rect, projection, null, null, null, null));

            Rect presetSnapped = parameters.EnablePresetSnap
                ? RefineByPresetSnap(blur, projection, parameters)
                : projection;

            Rect edgeSnapped = parameters.EnableEdgeSnap
                ? RefineByEdgeSnap(blur, presetSnapped, parameters)
                : presetSnapped;
            edgeSnapped = ApplyPadding(edgeSnapped, parameters.PaddingAfterSnap, blur.Size());
            result.EdgeSnappedRect = edgeSnapped;
            result.ConfidenceEvolution.Add(new DetectionConfidencePoint
            {
                Stage = 3,
                Name = "Edge snap",
                CandidateCount = candidates.Count,
                Confidence = RefinedConfidence(projection, edgeSnapped, selected.Score),
                Roi = edgeSnapped
            });
            AddStage(result, 12, "edge_snap", "Edge snap", "Edges snapped inward to the strongest local boundary energy.", DrawRects(blur, selected.Rect, projection, edgeSnapped, null, null, null));

            Rect final = ApplyPadding(edgeSnapped, parameters.FinalPadding, blur.Size());
            if (parameters.ClipToImageBounds)
                final = ClampRect(final, blur.Size());
            result.FinalRect = final;
            result.FinalPolygon = RectToPolygon(final);
            result.MaskPixelCount = Math.Max(0, final.Width * final.Height);

            result.SpecialRois = UnifiedPresetGeometryHelper.GetAbsoluteSpecialRois(
                final,
                activePresetSnapshot?.Geometry?.SpecialRois,
                blur.Size());

            SpecialAbsoluteRoiResult? tsvFromPreset = result.SpecialRois
                .FirstOrDefault(r => r.Type.Equals("TSV", StringComparison.OrdinalIgnoreCase));
            if (tsvFromPreset is not null)
            {
                result.TsvRect = tsvFromPreset.Rect;
                LoggerHelper.Information(
                    "TSV ROI converted from relative to absolute: {X},{Y},{W},{H}",
                    tsvFromPreset.Rect.X, tsvFromPreset.Rect.Y, tsvFromPreset.Rect.Width, tsvFromPreset.Rect.Height);
            }
            else if (sampleType == SampleType.RfGanWithTsv)
            {
                result.TsvRect = DeriveTsvRect(final, blur.Size(), SamProfiles.Get(sampleType));
            }

            result.StructuralConfidence = ComputeStructuralConfidence(result, selected, parameters, referenceRect);
            result.ConfidenceEvolution.Add(new DetectionConfidencePoint
            {
                Stage = 4,
                Name = "Final ROI sanity",
                CandidateCount = candidates.Count,
                Confidence = result.StructuralConfidence,
                Roi = final
            });

            AddStage(result, 13, "final_roi", "Final ROI", "Final rectangle/polygon used by calibration mode.", DrawRects(blur, selected.Rect, projection, edgeSnapped, final, result.TsvRect, referenceRect));
            AddStage(result, 14, "final_mask", "Final mask", "White pixels are the sample denominator mask.", BuildMaskImage(final, blur.Size()));
            if (result.TsvRect.HasValue)
                AddStage(result, 15, "tsv_roi", "TSV ROI", "TSV ROI derived from the final sample rectangle.", DrawRects(blur, null, null, null, final, result.TsvRect, referenceRect));

            result.Comparison = referenceRect.HasValue
                ? RoiComparisonMetrics.FromRects(final, referenceRect.Value)
                : RoiComparisonMetrics.Empty(final);

            if (result.StructuralConfidence < 0.50)
                result.Warnings.Add("Low structural confidence; manually inspect candidate and refinement stages.");
            if (result.TsvRect is null && sampleType == SampleType.RfGanWithTsv)
                result.Warnings.Add("TSV ROI was not available; check sample type/profile.");

            result.Success = true;
            result.ProcessingTimeMs = sw.ElapsedMilliseconds;
            return result;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.FailureReason = ex.Message;
            result.ProcessingTimeMs = sw.ElapsedMilliseconds;
            LoggerHelper.Error(ex, "Calibration runner failed for {ImagePath}", imagePath);
            return result;
        }
    }

    private static Mat ConvertToGray(Mat src)
    {
        if (src.Channels() == 1)
            return src.Clone();

        var gray = new Mat();
        Cv2.CvtColor(src, gray, src.Channels() == 4 ? ColorConversionCodes.BGRA2GRAY : ColorConversionCodes.BGR2GRAY);
        return gray;
    }

    private static Mat Normalize(Mat gray, SampleDetectionParameters p)
    {
        using Mat f = new();
        gray.ConvertTo(f, MatType.CV_32F);

        double low;
        double high;
        if (p.NormalizeMode == SampleDetectionNormalizeMode.Percentile)
            (low, high) = EstimatePercentileRange(f, p.LowerPercentile, p.UpperPercentile);
        else
            Cv2.MinMaxLoc(f, out low, out high);

        if (Math.Abs(high - low) < 1e-9)
            high = low + 1.0;

        var dst = new Mat();
        using Mat highMat = new(f.Size(), MatType.CV_32F, new Scalar(high));
        using Mat lowMat = new(f.Size(), MatType.CV_32F, new Scalar(low));
        Cv2.Min(f, highMat, f);
        Cv2.Max(f, lowMat, f);
        f.ConvertTo(dst, MatType.CV_8U, 255.0 / (high - low), -low * 255.0 / (high - low));
        if (p.InvertImage)
            Cv2.BitwiseNot(dst, dst);
        return dst;
    }

    private static (double Low, double High) EstimatePercentileRange(Mat f, double lowPercentile, double highPercentile)
    {
        int count = f.Rows * f.Cols;
        var values = new float[count];
        int i = 0;
        for (int y = 0; y < f.Rows; y++)
        for (int x = 0; x < f.Cols; x++)
            values[i++] = f.At<float>(y, x);
        Array.Sort(values);
        int loIdx = Math.Clamp((int)Math.Round((lowPercentile / 100.0) * (values.Length - 1)), 0, values.Length - 1);
        int hiIdx = Math.Clamp((int)Math.Round((highPercentile / 100.0) * (values.Length - 1)), 0, values.Length - 1);
        if (hiIdx <= loIdx)
            hiIdx = Math.Min(values.Length - 1, loIdx + 1);
        return (values[loIdx], values[hiIdx]);
    }

    private static Mat ApplyClahe(Mat normalized, SampleDetectionParameters p)
    {
        if (!p.EnableClahe)
            return normalized.Clone();
        int tile = Math.Clamp(p.ClaheTileGridSize, 2, 64);
        var dst = new Mat();
        using var clahe = Cv2.CreateCLAHE(Math.Max(0.1, p.ClaheClipLimit), new CvSize(tile, tile));
        clahe.Apply(normalized, dst);
        return dst;
    }

    private static Mat ApplyBlur(Mat src, SampleDetectionParameters p)
    {
        var dst = new Mat();
        int k = Odd(p.BlurKernelSize, 1, 99);
        switch (p.BlurType)
        {
            case SampleDetectionBlurType.None:
                return src.Clone();
            case SampleDetectionBlurType.Median:
                Cv2.MedianBlur(src, dst, Math.Max(3, k));
                break;
            case SampleDetectionBlurType.Bilateral:
                Cv2.BilateralFilter(src, dst, Math.Max(3, k), 40, 40);
                break;
            case SampleDetectionBlurType.Gaussian:
            default:
                Cv2.GaussianBlur(src, dst, new CvSize(Math.Max(3, k), Math.Max(3, k)), p.BlurSigma);
                break;
        }
        return dst;
    }

    private static Mat ApplyThreshold(Mat src, SampleDetectionParameters p)
    {
        var dst = new Mat();
        switch (p.ThresholdMode)
        {
            case SampleDetectionThresholdMode.Manual:
                Cv2.Threshold(src, dst, Math.Clamp(p.ManualThresholdValue + p.ThresholdOffset, 0, 255), 255, ThresholdTypes.Binary);
                break;
            case SampleDetectionThresholdMode.AdaptiveMean:
                Cv2.AdaptiveThreshold(src, dst, 255, AdaptiveThresholdTypes.MeanC, ThresholdTypes.Binary, Odd(p.AdaptiveBlockSize, 3, 301), p.AdaptiveC + p.ThresholdOffset);
                break;
            case SampleDetectionThresholdMode.AdaptiveGaussian:
                Cv2.AdaptiveThreshold(src, dst, 255, AdaptiveThresholdTypes.GaussianC, ThresholdTypes.Binary, Odd(p.AdaptiveBlockSize, 3, 301), p.AdaptiveC + p.ThresholdOffset);
                break;
            case SampleDetectionThresholdMode.Otsu:
            default:
                double otsu = Cv2.Threshold(src, dst, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
                if (Math.Abs(p.ThresholdOffset) > 0.001)
                    Cv2.Threshold(src, dst, Math.Clamp(otsu + p.ThresholdOffset, 0, 255), 255, ThresholdTypes.Binary);
                break;
        }

        if (p.AutoInvertThreshold && Cv2.CountNonZero(dst) > dst.Rows * dst.Cols * 0.60)
            Cv2.BitwiseNot(dst, dst);
        if (p.InvertThreshold)
            Cv2.BitwiseNot(dst, dst);
        return dst;
    }

    private static Mat ApplyMorphology(Mat src, MorphTypes type, int kernelSize, int iterations, SampleDetectionKernelShape shape)
    {
        if (iterations <= 0)
            return src.Clone();
        var dst = new Mat();
        MorphShapes morphShape = shape switch
        {
            SampleDetectionKernelShape.Ellipse => MorphShapes.Ellipse,
            SampleDetectionKernelShape.Cross => MorphShapes.Cross,
            _ => MorphShapes.Rect
        };
        int k = Odd(kernelSize, 1, 101);
        using Mat kernel = Cv2.GetStructuringElement(morphShape, new CvSize(k, k));
        Cv2.MorphologyEx(src, dst, type, kernel, iterations: Math.Max(1, iterations));
        return dst;
    }

    private static void FillBinaryHoles(Mat binary)
    {
        using Mat flood = binary.Clone();
        Cv2.FloodFill(flood, new CvPoint(0, 0), new Scalar(255));
        Cv2.BitwiseNot(flood, flood);
        Cv2.BitwiseOr(binary, flood, binary);
    }

    private static List<Candidate> FindAndScoreCandidates(Mat binary, Mat intensity, SampleDetectionParameters p)
    {
        Cv2.FindContours(binary, out CvPoint[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        var candidates = new List<Candidate>();
        double imageArea = Math.Max(1.0, binary.Rows * binary.Cols);

        foreach (CvPoint[] contour in contours)
        {
            double area = Math.Abs(Cv2.ContourArea(contour));
            Rect rect = Cv2.BoundingRect(contour);
            if (rect.Width < p.MinWidth || rect.Height < p.MinHeight)
                continue;

            double areaFrac = area / imageArea;
            if (areaFrac < p.MinAreaFraction || areaFrac > p.MaxAreaFraction)
                continue;

            if (p.RejectBorderTouching && TouchesBorder(rect, binary.Size(), p.BorderMargin))
                continue;

            double aspect = rect.Height <= 0 ? 999 : rect.Width / (double)rect.Height;
            if (aspect < p.AspectRatioMin || aspect > p.AspectRatioMax)
                continue;

            CvPoint[] hull = Cv2.ConvexHull(contour);
            double hullArea = Math.Max(1.0, Math.Abs(Cv2.ContourArea(hull)));
            double solidity = area / hullArea;
            double rectangularity = area / Math.Max(1.0, rect.Width * rect.Height);
            if (solidity < p.MinSolidity || rectangularity < p.MinRectangularity)
                continue;

            double edge = EstimateEdgeStrength(intensity, rect);
            double center = CenterPrior(rect, binary.Size());
            double aspectScore = 1.0 - Math.Min(1.0, Math.Abs(Math.Log(Math.Max(0.05, aspect))) / Math.Log(Math.Max(1.1, p.AspectRatioMax)));
            double areaScore = 1.0 - Math.Min(1.0, Math.Abs(areaFrac - 0.20) / 0.40);
            double presetScore = PresetFit(rect, p);
            double borderPenalty = TouchesBorder(rect, binary.Size(), Math.Max(1, p.BorderMargin * 3)) ? p.BorderPenalty : 0.0;
            double topPenalty = rect.Y < binary.Rows * 0.12 ? p.TopBandPenalty : 0.0;
            double oversizePenalty = PresetOversizePenalty(rect, p) * p.OversizePenalty;

            double positive =
                p.AreaWeight * Clamp01(areaScore) +
                p.AspectRatioWeight * Clamp01(aspectScore) +
                p.RectangularityWeight * Clamp01(rectangularity) +
                p.SolidityWeight * Clamp01(solidity) +
                p.CenterWeight * Clamp01(center) +
                p.EdgeStrengthWeight * Clamp01(edge) +
                p.PresetFitWeight * Clamp01(presetScore);

            double weights = Math.Max(0.001,
                p.AreaWeight + p.AspectRatioWeight + p.RectangularityWeight + p.SolidityWeight +
                p.CenterWeight + p.EdgeStrengthWeight + p.PresetFitWeight);

            double score = Clamp01((positive / weights) - borderPenalty - topPenalty - oversizePenalty);
            candidates.Add(new Candidate
            {
                Rect = rect,
                Contour = contour,
                Area = area,
                Solidity = solidity,
                Rectangularity = rectangularity,
                AspectRatio = aspect,
                EdgeStrength = edge,
                Score = score
            });
        }

        return candidates.OrderByDescending(c => c.Score).ToList();
    }

    private static Rect RefineByProjection(Mat binary, Rect current, SampleDetectionParameters p)
    {
        Rect rect = ClampRect(current, binary.Size());
        if (rect.Width < 4 || rect.Height < 4)
            return rect;

        using Mat roi = new(binary, rect);
        int[] cols = new int[roi.Cols];
        int[] rows = new int[roi.Rows];
        for (int y = 0; y < roi.Rows; y++)
        for (int x = 0; x < roi.Cols; x++)
        {
            if (roi.At<byte>(y, x) == 0)
                continue;
            cols[x]++;
            rows[y]++;
        }

        cols = Smooth(cols, p.ProfileSmoothingWindow);
        rows = Smooth(rows, p.ProfileSmoothingWindow);

        int colThr = Math.Max(1, (int)Math.Round(roi.Rows * p.OccupancyThreshold));
        int rowThr = Math.Max(1, (int)Math.Round(roi.Cols * p.OccupancyThreshold));
        var colRun = FindLargestRun(cols, colThr, p.MinimumRunLength);
        var rowRun = FindLargestRun(rows, rowThr, p.MinimumRunLength);
        if (colRun is null || rowRun is null)
            return rect;

        Rect refined = new(rect.X + colRun.Value.Start, rect.Y + rowRun.Value.Start,
            colRun.Value.End - colRun.Value.Start + 1,
            rowRun.Value.End - rowRun.Value.Start + 1);
        refined = ClampRect(refined, binary.Size());

        double leftShrink = (refined.Left - rect.Left) / (double)Math.Max(1, rect.Width);
        double rightShrink = (rect.Right - refined.Right) / (double)Math.Max(1, rect.Width);
        double topShrink = (refined.Top - rect.Top) / (double)Math.Max(1, rect.Height);
        double bottomShrink = (rect.Bottom - refined.Bottom) / (double)Math.Max(1, rect.Height);
        double maxShrink = new[] { leftShrink, rightShrink, topShrink, bottomShrink }.Max();
        return maxShrink > p.MaxShrinkFractionPerSide ? rect : refined;
    }

    private static Rect RefineByPresetSnap(Mat intensity, Rect current, SampleDetectionParameters p)
    {
        if (p.ExpectedWidth <= 0 || p.ExpectedHeight <= 0 || p.SnapStrength <= 0)
            return current;

        int wMin = Math.Max(4, (int)Math.Round(p.ExpectedWidth * (1.0 - p.WidthTolerance)));
        int wMax = Math.Max(wMin, (int)Math.Round(p.ExpectedWidth * (1.0 + p.WidthTolerance)));
        int hMin = Math.Max(4, (int)Math.Round(p.ExpectedHeight * (1.0 - p.HeightTolerance)));
        int hMax = Math.Max(hMin, (int)Math.Round(p.ExpectedHeight * (1.0 + p.HeightTolerance)));

        int cx = current.X + current.Width / 2;
        int cy = current.Y + current.Height / 2;
        Rect best = current;
        double bestScore = double.NegativeInfinity;
        int step = Math.Max(2, Math.Min(12, Math.Max(p.ExpectedWidth, p.ExpectedHeight) / 30));

        for (int h = hMin; h <= hMax; h += Math.Max(1, (hMax - hMin) / 3 + 1))
        for (int w = wMin; w <= wMax; w += Math.Max(1, (wMax - wMin) / 3 + 1))
        for (int dy = -p.SearchRadius; dy <= p.SearchRadius; dy += step)
        for (int dx = -p.SearchRadius; dx <= p.SearchRadius; dx += step)
        {
            Rect r = ClampRect(new Rect(cx + dx - w / 2, cy + dy - h / 2, w, h), intensity.Size());
            double score = EstimateEdgeStrength(intensity, r) - 0.10 * CenterDistanceNorm(r, current);
            if (score > bestScore)
            {
                bestScore = score;
                best = r;
            }
        }

        double s = Clamp01(p.SnapStrength);
        Rect blended = new(
            (int)Math.Round(current.X * (1 - s) + best.X * s),
            (int)Math.Round(current.Y * (1 - s) + best.Y * s),
            (int)Math.Round(current.Width * (1 - s) + best.Width * s),
            (int)Math.Round(current.Height * (1 - s) + best.Height * s));
        return ClampRect(blended, intensity.Size());
    }

    private static Rect RefineByEdgeSnap(Mat intensity, Rect current, SampleDetectionParameters p)
    {
        Rect rect = ClampRect(current, intensity.Size());
        if (rect.Width < 8 || rect.Height < 8)
            return rect;

        using Mat roi = new(intensity, rect);
        using Mat edges = BuildEdgeImage(roi, p);
        int maxDx = Math.Max(1, Math.Min(p.MaxSnapDistance, rect.Width / 3));
        int maxDy = Math.Max(1, Math.Min(p.MaxSnapDistance, rect.Height / 3));
        int bandX = Math.Max(1, Math.Min(p.SearchBandWidth, rect.Width / 2));
        int bandY = Math.Max(1, Math.Min(p.SearchBandWidth, rect.Height / 2));

        int left = FindVerticalEdge(edges, 0, maxDx, bandY, true, p);
        int right = FindVerticalEdge(edges, rect.Width - 1 - maxDx, rect.Width - 1, bandY, false, p);
        int top = FindHorizontalEdge(edges, 0, maxDy, bandX, true, p);
        int bottom = FindHorizontalEdge(edges, rect.Height - 1 - maxDy, rect.Height - 1, bandX, false, p);

        if (right <= left + 3 || bottom <= top + 3)
            return rect;

        return ClampRect(new Rect(rect.X + left, rect.Y + top, right - left + 1, bottom - top + 1), intensity.Size());
    }

    private static Mat BuildEdgeImage(Mat roi, SampleDetectionParameters p)
    {
        var edges = new Mat();
        if (p.GradientMethod == SampleDetectionGradientMethod.Canny)
        {
            Cv2.Canny(roi, edges, 40, 120);
            return edges;
        }

        using Mat gx = new();
        using Mat gy = new();
        using Mat ax = new();
        using Mat ay = new();
        if (p.GradientMethod == SampleDetectionGradientMethod.Scharr)
        {
            Cv2.Scharr(roi, gx, MatType.CV_16S, 1, 0);
            Cv2.Scharr(roi, gy, MatType.CV_16S, 0, 1);
        }
        else
        {
            Cv2.Sobel(roi, gx, MatType.CV_16S, 1, 0, 3);
            Cv2.Sobel(roi, gy, MatType.CV_16S, 0, 1, 3);
        }
        Cv2.ConvertScaleAbs(gx, ax);
        Cv2.ConvertScaleAbs(gy, ay);
        Cv2.AddWeighted(ax, 0.5, ay, 0.5, 0, edges);
        return edges;
    }

    private static int FindVerticalEdge(Mat edges, int start, int end, int yPad, bool preferLow, SampleDetectionParameters p)
    {
        start = Math.Clamp(start, 0, edges.Cols - 1);
        end = Math.Clamp(end, 0, edges.Cols - 1);
        if (end < start) (start, end) = (end, start);
        double best = double.NegativeInfinity;
        int bestX = preferLow ? start : end;
        for (int x = start; x <= end; x++)
        {
            double sum = 0;
            int count = 0;
            for (int y = yPad; y < edges.Rows - yPad; y++)
            {
                sum += edges.At<byte>(y, x);
                count++;
            }
            double score = count <= 0 ? 0 : sum / count;
            double dist = preferLow ? (x - start) / (double)Math.Max(1, end - start) : (end - x) / (double)Math.Max(1, end - start);
            score *= 1.0 - 0.15 * dist;
            if (score > best && score >= p.EdgeThreshold)
            {
                best = score;
                bestX = x;
            }
        }
        return bestX;
    }

    private static int FindHorizontalEdge(Mat edges, int start, int end, int xPad, bool preferLow, SampleDetectionParameters p)
    {
        start = Math.Clamp(start, 0, edges.Rows - 1);
        end = Math.Clamp(end, 0, edges.Rows - 1);
        if (end < start) (start, end) = (end, start);
        double best = double.NegativeInfinity;
        int bestY = preferLow ? start : end;
        for (int y = start; y <= end; y++)
        {
            double sum = 0;
            int count = 0;
            for (int x = xPad; x < edges.Cols - xPad; x++)
            {
                sum += edges.At<byte>(y, x);
                count++;
            }
            double score = count <= 0 ? 0 : sum / count;
            double dist = preferLow ? (y - start) / (double)Math.Max(1, end - start) : (end - y) / (double)Math.Max(1, end - start);
            score *= 1.0 - 0.15 * dist;
            if (score > best && score >= p.EdgeThreshold)
            {
                best = score;
                bestY = y;
            }
        }
        return bestY;
    }

    private static double ComputeStructuralConfidence(DetectionCalibrationResult r, Candidate selected, SampleDetectionParameters p, Rect? reference)
    {
        double candidate = selected.Score;
        double areaPlausibility = 1.0 - Math.Min(1.0, Math.Abs((r.FinalRect.Width * r.FinalRect.Height) / Math.Max(1.0, selected.Rect.Width * selected.Rect.Height) - 1.0));
        double edge = selected.EdgeStrength;
        double projectionStability = RectSimilarity(r.InitialCandidateRect, r.ProjectionRect);
        double snapStability = RectSimilarity(r.ProjectionRect, r.EdgeSnappedRect);
        double sanity = r.FinalRect.Width > 3 && r.FinalRect.Height > 3 ? 1.0 : 0.0;
        double tsv = r.TsvAvailable ? 1.0 : 0.75;
        double referenceScore = reference.HasValue ? RoiComparisonMetrics.FromRects(r.FinalRect, reference.Value).IoU : 0.80;

        return Clamp01(0.26 * candidate + 0.13 * areaPlausibility + 0.16 * edge +
                       0.13 * projectionStability + 0.12 * snapStability + 0.10 * sanity + 0.05 * tsv + 0.05 * referenceScore);
    }

    private static Mat DrawCandidates(Mat gray, IEnumerable<Candidate> candidates)
    {
        Mat vis = ToBgr(gray);
        int i = 0;
        foreach (Candidate c in candidates.Take(20))
        {
            Scalar color = i == 0 ? new Scalar(0, 255, 0) : new Scalar(0, 190, 255);
            Cv2.Rectangle(vis, c.Rect, color, i == 0 ? 2 : 1, LineTypes.AntiAlias);
            Cv2.PutText(vis, $"{i + 1}:{c.Score:F2}", new CvPoint(c.Rect.X, Math.Max(12, c.Rect.Y - 3)), HersheyFonts.HersheySimplex, 0.4, color, 1, LineTypes.AntiAlias);
            i++;
        }
        return vis;
    }

    private static Mat DrawRects(Mat gray, Rect? initial, Rect? projection, Rect? edge, Rect? final, Rect? tsv, Rect? reference)
    {
        Mat vis = ToBgr(gray);
        if (initial.HasValue) Cv2.Rectangle(vis, initial.Value, new Scalar(0, 190, 255), 1, LineTypes.AntiAlias);
        if (projection.HasValue) Cv2.Rectangle(vis, projection.Value, new Scalar(255, 170, 0), 2, LineTypes.AntiAlias);
        if (edge.HasValue) Cv2.Rectangle(vis, edge.Value, new Scalar(255, 0, 255), 2, LineTypes.AntiAlias);
        if (final.HasValue)
        {
            using Mat overlay = vis.Clone();
            Cv2.Rectangle(overlay, final.Value, new Scalar(0, 255, 0), -1, LineTypes.AntiAlias);
            Cv2.AddWeighted(overlay, 0.16, vis, 0.84, 0, vis);
            Cv2.Rectangle(vis, final.Value, new Scalar(0, 255, 0), 2, LineTypes.AntiAlias);
        }
        if (tsv.HasValue) Cv2.Rectangle(vis, tsv.Value, new Scalar(0, 0, 255), 2, LineTypes.AntiAlias);
        if (reference.HasValue) Cv2.Rectangle(vis, reference.Value, new Scalar(255, 255, 255), 2, LineTypes.AntiAlias);
        Cv2.PutText(vis, "orange=initial, blue=projection, magenta=edge, green=final, red=TSV, white=reference", new CvPoint(6, Math.Min(vis.Rows - 8, 18)), HersheyFonts.HersheySimplex, 0.42, new Scalar(255, 255, 255), 1, LineTypes.AntiAlias);
        return vis;
    }

    private static Mat BuildMaskImage(Rect final, CvSize size)
    {
        var mask = Mat.Zeros(size, MatType.CV_8UC1).ToMat();
        Cv2.Rectangle(mask, final, new Scalar(255), -1);
        return mask;
    }

    private static Mat ToBgr(Mat src)
    {
        if (src.Channels() == 3)
            return src.Clone();
        var bgr = new Mat();
        Cv2.CvtColor(src, bgr, ColorConversionCodes.GRAY2BGR);
        return bgr;
    }

    private static void AddStage(DetectionCalibrationResult result, int order, string key, string title, string caption, Mat image)
    {
        Mat stored = image.Channels() == 1 ? image.Clone() : image.Clone();
        result.Stages.Add(new DetectionStageImage
        {
            Order = order,
            Key = key,
            Title = title,
            Caption = caption,
            Image = stored
        });
    }

    public static void ExportAll(string outputFolder, DetectionCalibrationResult result, SampleDetectionParameters parameters)
        => ExportAll(outputFolder, result, parameters, null);

    public static void ExportAll(string outputFolder, DetectionCalibrationResult result, SampleDetectionParameters parameters, UnifiedSampleDetectionPreset? activePreset)
    {
        Directory.CreateDirectory(outputFolder);
        foreach (DetectionStageImage stage in result.Stages.OrderBy(s => s.Order))
        {
            string fileName = $"{stage.Order:00}_{stage.Key}.png";
            stage.Image.SaveImage(Path.Combine(outputFolder, fileName));
        }

        File.WriteAllLines(Path.Combine(outputFolder, "captions.txt"), result.Stages
            .OrderBy(s => s.Order)
            .Select(s => $"{s.Order:00}_{s.Key}.png\t{s.Title}\t{s.Caption}"));

        var jsonOptions = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
        jsonOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        jsonOptions.Converters.Add(new DrawingRectangleJsonConverter());
        var parameterExport = new
        {
            ActivePresetName = activePreset?.PresetName ?? result.ActivePresetName,
            UnifiedPreset = activePreset ?? result.ActivePresetSnapshot,
            EffectiveDetectionParameters = parameters
        };
        File.WriteAllText(Path.Combine(outputFolder, "parameters.json"), System.Text.Json.JsonSerializer.Serialize(parameterExport, jsonOptions));

        var metrics = new
        {
            result.Success,
            result.FailureReason,
            confidenceNote = "Structural confidence, not statistical probability.",
            result.StructuralConfidence,
            result.CandidateCount,
            result.SelectedCandidateScore,
            result.FinalRect,
            result.InitialCandidateRect,
            result.ProjectionRect,
            result.EdgeSnappedRect,
            result.TsvRect,
            result.SpecialRois,
            result.ActivePresetName,
            result.RoiArea,
            result.AspectRatio,
            result.Rectangularity,
            result.Solidity,
            result.EdgeStrength,
            result.MaskPixelCount,
            result.ProcessingTimeMs,
            result.Warnings,
            result.Comparison
        };
        File.WriteAllText(Path.Combine(outputFolder, "metrics.json"), System.Text.Json.JsonSerializer.Serialize(metrics, jsonOptions));

        File.WriteAllLines(Path.Combine(outputFolder, "confidence_evolution.csv"),
            new[] { "stage,name,confidence,candidate_count,x,y,width,height" }.Concat(result.ConfidenceEvolution.Select(p =>
                $"{p.Stage},\"{p.Name.Replace("\"", "\"\"")}\",{p.Confidence:F6},{p.CandidateCount},{p.Roi.X},{p.Roi.Y},{p.Roi.Width},{p.Roi.Height}")));
    }

    private static Rect DeriveTsvRect(Rect sampleRect, CvSize imageSize, SamDetectionProfile profile)
    {
        if (!profile.HasTsv)
            return new Rect();
        int x = sampleRect.X + (int)Math.Round(sampleRect.Width * profile.TsvFracX1);
        int y = sampleRect.Y + (int)Math.Round(sampleRect.Height * profile.TsvFracY1);
        int w = (int)Math.Round(sampleRect.Width * (profile.TsvFracX2 - profile.TsvFracX1));
        int h = (int)Math.Round(sampleRect.Height * (profile.TsvFracY2 - profile.TsvFracY1));
        return ClampRect(new Rect(x, y, Math.Max(1, w), Math.Max(1, h)), imageSize);
    }

    private static CvPoint[] RectToPolygon(Rect rect) => new[]
    {
        new CvPoint(rect.Left, rect.Top),
        new CvPoint(rect.Right, rect.Top),
        new CvPoint(rect.Right, rect.Bottom),
        new CvPoint(rect.Left, rect.Bottom)
    };

    private static Rect ApplyPadding(Rect rect, int padding, CvSize size)
        => ClampRect(new Rect(rect.X - padding, rect.Y - padding, rect.Width + 2 * padding, rect.Height + 2 * padding), size);

    private static Rect ClampRect(Rect rect, CvSize size)
    {
        int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 1));
        int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 1));
        int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
        int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static int Odd(int value, int min, int max)
    {
        value = Math.Clamp(value, min, max);
        if (value % 2 == 0)
            value++;
        return Math.Clamp(value, min, max | 1);
    }

    private static bool TouchesBorder(Rect rect, CvSize size, int margin)
        => rect.Left <= margin || rect.Top <= margin || rect.Right >= size.Width - margin || rect.Bottom >= size.Height - margin;

    private static double EstimateEdgeStrength(Mat intensity, Rect rect)
    {
        rect = ClampRect(rect, intensity.Size());
        using Mat roi = new(intensity, rect);
        using Mat edges = BuildEdgeImage(roi, new SampleDetectionParameters());
        double borderSum = 0;
        int count = 0;
        for (int x = 0; x < edges.Cols; x++)
        {
            borderSum += edges.At<byte>(0, x);
            borderSum += edges.At<byte>(edges.Rows - 1, x);
            count += 2;
        }
        for (int y = 0; y < edges.Rows; y++)
        {
            borderSum += edges.At<byte>(y, 0);
            borderSum += edges.At<byte>(y, edges.Cols - 1);
            count += 2;
        }
        return Clamp01((borderSum / Math.Max(1, count)) / 255.0 * 2.2);
    }

    private static double CenterPrior(Rect rect, CvSize size)
    {
        double cx = rect.X + rect.Width / 2.0;
        double cy = rect.Y + rect.Height / 2.0;
        double dx = Math.Abs(cx - size.Width / 2.0) / Math.Max(1, size.Width / 2.0);
        double dy = Math.Abs(cy - size.Height / 2.0) / Math.Max(1, size.Height / 2.0);
        return Clamp01(1.0 - 0.5 * (dx + dy));
    }

    private static double PresetFit(Rect rect, SampleDetectionParameters p)
    {
        if (p.ExpectedWidth <= 0 || p.ExpectedHeight <= 0)
            return 0.65;
        double dw = Math.Abs(rect.Width - p.ExpectedWidth) / Math.Max(1.0, p.ExpectedWidth);
        double dh = Math.Abs(rect.Height - p.ExpectedHeight) / Math.Max(1.0, p.ExpectedHeight);
        return Clamp01(1.0 - 0.5 * (dw / Math.Max(0.001, p.WidthTolerance) + dh / Math.Max(0.001, p.HeightTolerance)));
    }

    private static double PresetOversizePenalty(Rect rect, SampleDetectionParameters p)
    {
        if (p.ExpectedWidth <= 0 || p.ExpectedHeight <= 0)
            return 0.0;
        double ow = Math.Max(0, rect.Width - p.ExpectedWidth * (1.0 + p.WidthTolerance)) / Math.Max(1.0, p.ExpectedWidth);
        double oh = Math.Max(0, rect.Height - p.ExpectedHeight * (1.0 + p.HeightTolerance)) / Math.Max(1.0, p.ExpectedHeight);
        return Clamp01(0.5 * (ow + oh));
    }

    private static double CenterDistanceNorm(Rect a, Rect b)
    {
        double acx = a.X + a.Width / 2.0;
        double acy = a.Y + a.Height / 2.0;
        double bcx = b.X + b.Width / 2.0;
        double bcy = b.Y + b.Height / 2.0;
        return Math.Sqrt((acx - bcx) * (acx - bcx) + (acy - bcy) * (acy - bcy)) / Math.Max(1.0, Math.Sqrt(b.Width * b.Width + b.Height * b.Height));
    }

    private static int[] Smooth(int[] values, int window)
    {
        window = Math.Max(1, window);
        if (window <= 1) return values;
        int radius = window / 2;
        int[] smoothed = new int[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            int sum = 0;
            int count = 0;
            for (int j = i - radius; j <= i + radius; j++)
            {
                if (j < 0 || j >= values.Length) continue;
                sum += values[j];
                count++;
            }
            smoothed[i] = count == 0 ? values[i] : (int)Math.Round(sum / (double)count);
        }
        return smoothed;
    }

    private static (int Start, int End)? FindLargestRun(int[] values, int threshold, int minLength)
    {
        int bestS = -1, bestE = -1, cur = -1;
        for (int i = 0; i < values.Length; i++)
        {
            bool active = values[i] >= threshold;
            if (active && cur < 0) cur = i;
            if ((!active || i == values.Length - 1) && cur >= 0)
            {
                int end = active && i == values.Length - 1 ? i : i - 1;
                if (end - cur + 1 >= minLength && end - cur > bestE - bestS)
                {
                    bestS = cur;
                    bestE = end;
                }
                cur = -1;
            }
        }
        return bestS < 0 ? null : (bestS, bestE);
    }

    private static double RectSimilarity(Rect a, Rect b)
    {
        if (a.Width <= 0 || a.Height <= 0 || b.Width <= 0 || b.Height <= 0)
            return 0;
        double interLeft = Math.Max(a.Left, b.Left);
        double interTop = Math.Max(a.Top, b.Top);
        double interRight = Math.Min(a.Right, b.Right);
        double interBottom = Math.Min(a.Bottom, b.Bottom);
        double inter = Math.Max(0, interRight - interLeft) * Math.Max(0, interBottom - interTop);
        double union = Math.Max(1, a.Width * a.Height + b.Width * b.Height - inter);
        return Clamp01(inter / union);
    }

    private static double RefinedConfidence(Rect before, Rect after, double baseScore)
        => Clamp01(0.65 * baseScore + 0.35 * RectSimilarity(before, after));

    private static double Clamp01(double v) => Math.Clamp(v, 0.0, 1.0);
}
