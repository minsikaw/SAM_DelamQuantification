using OpenCvSharp;
using System;
using System.IO;

namespace RFGAN.SampleMapper.Services;

/// <summary>
/// Shared final sample-ROI detection entry point.
///
/// Compatibility facade for existing forms. It now delegates into
/// SampleDetectionService so the active versioned CV model/inspection recipe is
/// used project-wide without rewriting every form at once. New code should call
/// ISampleDetectionService directly.
/// </summary>
public static class SamFinalRoiDetector
{
    public static SamDetectionResult Detect(
        string imagePath,
        SampleType sampleType,
        string? debugOutputDir = null,
        string? debugBaseName = null,
        bool saveDebugOverlays = true,
        bool saveFinalReviewOverlay = true)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            return new SamDetectionResult
            {
                Success = false,
                FailureReason = $"Image file was not found: {imagePath}",
                SampleType = sampleType,
                ConfidenceLevel = "Failed",
                ManualReviewRecommended = true
            };
        }

        string baseName = string.IsNullOrWhiteSpace(debugBaseName)
            ? Path.GetFileNameWithoutExtension(imagePath)
            : debugBaseName;

        var request = new SampleDetectionRequest
        {
            ImagePath = imagePath,
            SampleType = sampleType,
            SaveDiagnostics = saveDebugOverlays,
            DiagnosticsOutputDir = debugOutputDir,
            DiagnosticsBaseName = baseName,
            AllowLegacyFallback = true
        };

        SamDetectionResult result = SampleDetectionService.Default.Detect(request);
        result.SampleType = sampleType;

        if (saveFinalReviewOverlay && !string.IsNullOrWhiteSpace(debugOutputDir) && result.Success)
        {
            SaveFinalRoiReviewOverlay(imagePath, result, debugOutputDir, baseName);
        }

        return result;
    }

    public static void SaveFinalRoiReviewOverlay(
        string imagePath,
        SamDetectionResult result,
        string debugOutputDir,
        string debugBaseName)
    {
        try
        {
            Directory.CreateDirectory(debugOutputDir);

            using Mat src = Cv2.ImRead(imagePath, ImreadModes.Color);
            if (src.Empty())
                return;

            using Mat vis = src.Clone();

            // Draw the exact final output ROI from SamDetectionResult, not an early candidate.
            if (result.SamplePolygon is { Length: >= 3 })
            {
                using Mat overlay = vis.Clone();
                Cv2.FillPoly(overlay, new[] { result.SamplePolygon }, new Scalar(255, 255, 0), LineTypes.AntiAlias);
                Cv2.AddWeighted(overlay, 0.18, vis, 0.82, 0, vis);
                Cv2.Polylines(vis, new[] { result.SamplePolygon }, true, new Scalar(255, 255, 0), 2, LineTypes.AntiAlias);
            }

            if (result.SampleRect.Width > 0 && result.SampleRect.Height > 0)
                Cv2.Rectangle(vis, result.SampleRect, new Scalar(0, 255, 0), 2, LineTypes.AntiAlias);

            if (result.TsvRect.HasValue && result.TsvRect.Value.Width > 0 && result.TsvRect.Value.Height > 0)
                Cv2.Rectangle(vis, result.TsvRect.Value, new Scalar(0, 0, 255), 2, LineTypes.AntiAlias);

            string title = $"Final shared ROI | {result.ConfidenceLevel} | {result.Confidence:P0}";
            int labelY = Math.Max(22, result.SampleRect.Y - 10);
            int labelX = Math.Clamp(result.SampleRect.X, 4, Math.Max(4, vis.Cols - 360));

            int labelWidth = Math.Max(1, Math.Min(350, vis.Cols - labelX));
            Cv2.Rectangle(vis, new Rect(Math.Max(0, labelX - 3), Math.Max(0, labelY - 18), labelWidth, 23), new Scalar(0, 0, 0), -1);
            Cv2.PutText(vis, title, new OpenCvSharp.Point(labelX, labelY), HersheyFonts.HersheySimplex, 0.48, new Scalar(255, 255, 255), 1, LineTypes.AntiAlias);
            Cv2.PutText(vis, "green=final rect, cyan=final polygon, red=TSV ROI", new OpenCvSharp.Point(5, Math.Min(vis.Rows - 8, 18)), HersheyFonts.HersheySimplex, 0.42, new Scalar(255, 255, 255), 1, LineTypes.AntiAlias);

            string outputPath = Path.Combine(debugOutputDir, $"{debugBaseName}_00_final_shared_roi_overlay.png");
            vis.SaveImage(outputPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("FINAL ROI DETECTOR: Could not save final ROI review overlay. Image={Image}, Error={Error}", imagePath, ex.Message);
        }
    }

}