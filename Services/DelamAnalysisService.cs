using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using CvPoint = OpenCvSharp.Point;
using CvRect = OpenCvSharp.Rect;
using CvSize = OpenCvSharp.Size;

namespace RFGAN.SampleMapper.Services;

public sealed class DelamAnalysisService
{
    public const double WholeSampleFailThresholdPercent = 5.0;

    public DelamAnalysisResult AnalyzeSample(
        SampleEntry sample,
        SampleType sampleType,
        DelamAnalysisMethod method,
        string projectRoot,
        ColorDelamQuantificationSettings? colorSettings = null,
        byte maskThreshold = 20)
    {
        if (sample is null)
            throw new ArgumentNullException(nameof(sample));

        LoggerHelper.Information("DELAM ANALYSIS SERVICE: Starting sample {Position}. Method={Method}, Raw={RawPath}, Mask={MaskPath}, Detection={DetectionPath}",
            sample.Position, method, sample.RawPath, sample.MaskPath, sample.DetectionPath);

        DelamAnalysisResult result = method == DelamAnalysisMethod.ColorRange
            ? AnalyzeColorRange(sample, sampleType, projectRoot, colorSettings, maskThreshold)
            : AnalyzeMask(sample, sampleType, projectRoot, maskThreshold);

        if (result.Success)
        {
            LoggerHelper.Information("DELAM ANALYSIS SERVICE: Completed sample {Position}. Method={Method}, ROI={RoiSource}, Whole={Whole:0.##}%, TSV={Tsv:0.##}%, Auto={Auto}, Final={Final}",
                result.Position, result.MethodLabel, result.RoiSource, result.WholeDelamPercent, result.TsvDelamPercent, result.AutoDecisionText, result.FinalDecisionText);
        }
        else
        {
            LoggerHelper.Warning("DELAM ANALYSIS SERVICE: Sample {Position} failed. Method={Method}, Reason={Reason}",
                result.Position, result.MethodLabel, result.FailureReason);
        }

        return result;
    }

    private DelamAnalysisResult AnalyzeMask(SampleEntry sample, SampleType sampleType, string projectRoot, byte maskThreshold)
    {
        var result = CreateBaseResult(sample, DelamAnalysisMethod.Mask);
        result.MethodLabel = "Mask";
        LoggerHelper.Debug("DELAM ANALYSIS SERVICE: Mask analysis validation for {Position}", sample.Position);

        if (string.IsNullOrWhiteSpace(sample.RawPath) || !File.Exists(sample.RawPath))
            return Fail(result, "Raw image is missing.");
        if (string.IsNullOrWhiteSpace(sample.MaskPath) || !File.Exists(sample.MaskPath))
            return Fail(result, "Mask image is missing. Attach masks or choose Color-range analysis.");

        try
        {
            using var raw = new Bitmap(sample.RawPath);
            using var mask = new Bitmap(sample.MaskPath);
            if (raw.Width != mask.Width || raw.Height != mask.Height)
                return Fail(result, "Raw and mask image sizes do not match.");

            var detection = ResolveActiveDetection(sample, sampleType, projectRoot, new System.Drawing.Size(raw.Width, raw.Height), out string roiSource);
            if (!detection.Success)
                return Fail(result, "Sample ROI is unavailable: " + detection.FailureReason);

            FillRoiMetadata(result, detection, roiSource);
            LoggerHelper.Debug("DELAM ANALYSIS SERVICE: {Position} active ROI resolved. ROI={RoiSource}, SampleRect={SampleRect}, TsvRect={TsvRect}",
                sample.Position, roiSource, result.SampleRect, result.TsvRect);

            using var sampleMask = BuildSampleAreaMask(detection, raw.Width, raw.Height);
            int sampleArea = Math.Max(0, Cv2.CountNonZero(sampleMask));
            Rectangle tsvRect = detection.TsvRect.HasValue
                ? new Rectangle(detection.TsvRect.Value.X, detection.TsvRect.Value.Y, detection.TsvRect.Value.Width, detection.TsvRect.Value.Height)
                : Rectangle.Empty;
            int tsvArea = !tsvRect.IsEmpty ? CountMaskPixelsInsideRect(sampleMask, tsvRect) : 0;

            int wholeDelamPixels = 0;
            int tsvDelamPixels = 0;
            for (int y = 0; y < mask.Height; y++)
            {
                for (int x = 0; x < mask.Width; x++)
                {
                    if (!IsMaskPixelDelamination(mask.GetPixel(x, y), maskThreshold))
                        continue;
                    bool insideSample = sampleMask.At<byte>(y, x) != 0;
                    if (!insideSample)
                        continue;
                    wholeDelamPixels++;
                    if (!tsvRect.IsEmpty && x >= tsvRect.Left && x < tsvRect.Right && y >= tsvRect.Top && y < tsvRect.Bottom)
                        tsvDelamPixels++;
                }
            }

            result.Success = true;
            result.SampleAreaPixels = sampleArea;
            result.WholeDelamPixels = wholeDelamPixels;
            result.WholeDelamPercent = sampleArea > 0 ? Math.Round(100.0 * wholeDelamPixels / sampleArea, 2) : 0;
            result.TsvAreaPixels = tsvArea;
            result.TsvDelamPixels = tsvDelamPixels;
            result.TsvDelamPercent = tsvArea > 0 ? Math.Round(100.0 * tsvDelamPixels / tsvArea, 2) : 0;
            ApplyAutoDecision(result);
            return result;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "DELAM ANALYSIS: Mask analysis failed for {Position}", sample.Position);
            return Fail(result, ex.Message);
        }
    }

    private DelamAnalysisResult AnalyzeColorRange(SampleEntry sample, SampleType sampleType, string projectRoot, ColorDelamQuantificationSettings? settings, byte maskThreshold)
    {
        var result = CreateBaseResult(sample, DelamAnalysisMethod.ColorRange);
        result.MethodLabel = "Color range";
        LoggerHelper.Debug("DELAM ANALYSIS SERVICE: Color-range analysis validation for {Position}", sample.Position);

        if (string.IsNullOrWhiteSpace(sample.RawPath) || !File.Exists(sample.RawPath))
            return Fail(result, "Raw image is missing.");

        settings ??= ProjectColorSettingsStore.Load(projectRoot);
        if (settings is null || !settings.HasPickedColor)
            return Fail(result, "No global project color range is saved. Open the color quantification tool once and save the selected color/range for this project.");

        try
        {
            using var raw = new Bitmap(sample.RawPath);
            var detection = ResolveActiveDetection(sample, sampleType, projectRoot, new System.Drawing.Size(raw.Width, raw.Height), out string roiSource);
            if (!detection.Success)
                return Fail(result, "Sample ROI is unavailable: " + detection.FailureReason);

            settings.RoiMode = ColorQuantificationRoiMode.DetectedSample;
            var colorResult = ColorDelamQuantifier.Analyze(raw, settings, detection, sample.Position);
            if (!colorResult.Success)
                return Fail(result, colorResult.FailureReason);

            FillRoiMetadata(result, detection, roiSource);
            result.Success = true;
            result.SampleAreaPixels = colorResult.RoiPixels;
            result.WholeDelamPixels = colorResult.MatchedPixels;
            result.WholeDelamPercent = Math.Round(colorResult.DelamPercent, 2);
            result.TsvAreaPixels = colorResult.TsvRoiPixels;
            result.TsvDelamPixels = colorResult.TsvMatchedPixels;
            result.TsvDelamPercent = Math.Round(colorResult.TsvDelamPercent, 2);
            result.ColorRuleDescription = colorResult.ColorRuleDescription;
            result.Warnings.AddRange(colorResult.Warnings ?? Array.Empty<string>());
            ApplyAutoDecision(result);
            return result;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "DELAM ANALYSIS: Color-range analysis failed for {Position}", sample.Position);
            return Fail(result, ex.Message);
        }
    }

    private static DelamAnalysisResult CreateBaseResult(SampleEntry sample, DelamAnalysisMethod method)
        => new()
        {
            Project = sample.Project,
            Position = sample.Position,
            RawImagePath = sample.RawPath ?? string.Empty,
            LabelImagePath = sample.LabelPath ?? string.Empty,
            MaskImagePath = sample.MaskPath ?? string.Empty,
            DetectionImagePath = sample.DetectionPath ?? string.Empty,
            Method = method,
            AnalysedAt = DateTime.Now
        };

    private static DelamAnalysisResult Fail(DelamAnalysisResult result, string reason)
    {
        result.Success = false;
        result.FailureReason = reason;
        result.AutoFailed = false;
        result.AutoDecisionReason = "Analysis could not be completed.";
        result.Warnings.Add(reason);
        return result;
    }

    private static void ApplyAutoDecision(DelamAnalysisResult result)
    {
        result.AutoFailed = result.WholeDelamPercent >= WholeSampleFailThresholdPercent;
        result.AutoDecisionReason = result.AutoFailed
            ? $"Whole-sample delamination is {result.WholeDelamPercent:0.##}% ≥ {WholeSampleFailThresholdPercent:0.##}%."
            : $"Whole-sample delamination is {result.WholeDelamPercent:0.##}% < {WholeSampleFailThresholdPercent:0.##}%.";
    }

    private static void FillRoiMetadata(DelamAnalysisResult result, SamDetectionResult detection, string roiSource)
    {
        result.RoiSource = roiSource;
        result.SampleRect = new Rectangle(detection.SampleRect.X, detection.SampleRect.Y, detection.SampleRect.Width, detection.SampleRect.Height);
        if (detection.TsvRect.HasValue)
            result.TsvRect = new Rectangle(detection.TsvRect.Value.X, detection.TsvRect.Value.Y, detection.TsvRect.Value.Width, detection.TsvRect.Value.Height);
    }

    private static SamDetectionResult ResolveActiveDetection(SampleEntry sample, SampleType sampleType, string projectRoot, System.Drawing.Size imageSize, out string roiSource)
    {
        roiSource = RoiReviewPolicy.StatusAutoDetected;
        var correction = new RoiCorrectionStore(projectRoot).Get(sample.Project, sample.Position);
        if (correction is not null && correction.HasActiveRect)
        {
            LoggerHelper.Debug("DELAM ANALYSIS SERVICE: Using stored active ROI for {Project}/{Position}. ManualAdjusted={ManualAdjusted}",
                sample.Project, sample.Position, correction.ManualAdjusted);
            Rectangle active = SampleRoiUtility.Clamp(correction.ActiveRect, imageSize.Width, imageSize.Height);
            Rectangle tsv = correction.RecalculatedTsvRect.Width > 1 && correction.RecalculatedTsvRect.Height > 1
                ? SampleRoiUtility.Clamp(correction.RecalculatedTsvRect, imageSize.Width, imageSize.Height)
                : SampleRoiUtility.DeriveTsvRect(active, sampleType, imageSize);

            roiSource = correction.ManualAdjusted ? RoiReviewPolicy.StatusManuallyOverridden : RoiReviewPolicy.StatusAutoDetected;
            return BuildDetectionFromRect(active, tsv, sampleType, roiSource);
        }

        string detectionPath = !string.IsNullOrWhiteSpace(sample.DetectionPath) && File.Exists(sample.DetectionPath)
            ? sample.DetectionPath
            : sample.RawPath ?? string.Empty;

        LoggerHelper.Debug("DELAM ANALYSIS SERVICE: No active manual ROI for {Project}/{Position}. Running final ROI detector on {DetectionPath}",
            sample.Project, sample.Position, detectionPath);

        var detection = SamFinalRoiDetector.Detect(detectionPath, sampleType, null, null, false, false);
        roiSource = RoiReviewPolicy.StatusAutoDetected;
        return detection;
    }

    private static SamDetectionResult BuildDetectionFromRect(Rectangle sampleRect, Rectangle tsvRect, SampleType sampleType, string source)
    {
        return new SamDetectionResult
        {
            Success = true,
            SampleRect = new CvRect(sampleRect.X, sampleRect.Y, sampleRect.Width, sampleRect.Height),
            TsvRect = tsvRect.Width > 1 && tsvRect.Height > 1 ? new CvRect(tsvRect.X, tsvRect.Y, tsvRect.Width, tsvRect.Height) : null,
            SamplePolygon = SampleRoiUtility.RectToPolygon(sampleRect),
            SampleMaskAreaPixels = sampleRect.Width * sampleRect.Height,
            Confidence = 0,
            ConfidenceLevel = source,
            Warnings = new List<string>(),
            SampleType = sampleType,
            ProfileName = SamProfiles.Get(sampleType).Name
        };
    }

    private static Mat BuildSampleAreaMask(SamDetectionResult detection, int width, int height)
    {
        var sampleMask = new Mat(new CvSize(width, height), MatType.CV_8UC1, Scalar.Black);
        if (detection.SamplePolygon is { Length: >= 3 })
        {
            CvPoint[] pts = detection.SamplePolygon;
            Cv2.FillPoly(sampleMask, new[] { pts }, new Scalar(255));
            if (Cv2.CountNonZero(sampleMask) > 0)
                return sampleMask;
            sampleMask.SetTo(Scalar.Black);
        }
        var r = ClampRect(detection.SampleRect, new CvSize(width, height));
        if (r.Width > 0 && r.Height > 0)
            Cv2.Rectangle(sampleMask, r, new Scalar(255), -1);
        return sampleMask;
    }

    private static int CountMaskPixelsInsideRect(Mat binaryMask, Rectangle rect)
    {
        var r = ClampRect(new CvRect(rect.X, rect.Y, rect.Width, rect.Height), binaryMask.Size());
        if (r.Width <= 0 || r.Height <= 0)
            return 0;
        using var roi = new Mat(binaryMask, r);
        return Cv2.CountNonZero(roi);
    }

    private static CvRect ClampRect(CvRect rect, CvSize size)
    {
        int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 1));
        int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 1));
        int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
        int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);
        return new CvRect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static bool IsMaskPixelDelamination(Color c, byte threshold)
    {
        int maxRgb = Math.Max(c.R, Math.Max(c.G, c.B));
        int meanRgb = (c.R + c.G + c.B) / 3;
        bool hasVisibleRgb = maxRgb > threshold || meanRgb > threshold;
        bool redMaskPixel = c.R > threshold && c.R >= c.G && c.R >= c.B;
        bool alphaSignal = c.A > threshold && maxRgb > 0;
        return hasVisibleRgb || redMaskPixel || alphaSignal;
    }
}
