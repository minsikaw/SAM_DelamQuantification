using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RFGAN.SampleMapper.Services
{
    public sealed record CompositeRenderResult(
        string SampleName,
        bool Success,
        bool DetectionFailed,
        string FailureReason,
        string OutputPath,
        double WholeDelamPercent = 0,
        double TsvDelamPercent = 0,
        int WholeDelamPixels = 0,
        int TsvDelamPixels = 0,
        double DetectionConfidence = 0,
        string DetectionConfidenceLevel = "",
        bool UsedFallbackDetector = false,
        IReadOnlyList<string>? DetectionWarnings = null,
        string DetectionSourcePath = "",
        bool UsedDetectionOptimizedSource = false,
        string AnalysisMethod = "Mask/ZGT pipeline",
        string RoiDescription = "",
        string ColorRuleDescription = ""
    );

    public class ImageCombiner
    {
        public SampleType CurrentSampleType { get; private set; } = SampleType.RfGanWithTsv;

        public ImageCombiner()
        {
        }

        public void SetSampleType(SampleType sampleType)
        {
            CurrentSampleType = sampleType;
            LoggerHelper.Information("IMAGE COMBINER: Sample type set to {SampleType}", sampleType);
        }

        public CompositeRenderResult CreateAnnotatedComposite(
            string rawPath,
            string labelPath,
            string maskPath,
            string outputPath,
            string? detectionImagePath = null,
            float labelScale = 0.22f,
            int bottomMargin = 20,
            int sidePadding = 20,
            float labelBrightnessBoost = 1.6f,
            byte labelThreshold = 35,
            float contrastStretch = 1.3f,
            byte maskThreshold = 20,
            SampleRoiCorrection? roiCorrection = null)
        {
            string sampleName = Path.GetFileNameWithoutExtension(rawPath);

            LoggerHelper.Information("IMAGE COMBINER: Creating annotated composite. Sample={Sample}, Mode={Mode}",
                sampleName, CurrentSampleType);

            try
            {
                using var raw = new Bitmap(rawPath);
                using var labelOriginal = new Bitmap(labelPath);
                using var mask = new Bitmap(maskPath);

                if (raw.Width != mask.Width || raw.Height != mask.Height)
                    throw new InvalidOperationException("Raw and mask sizes do not match.");

                string outDir = Path.GetDirectoryName(outputPath)!;
                string detectionDebugDir = Path.Combine(outDir, "_Detection_Debug");

                string detectionSourcePath = rawPath;
                bool usedDetectionOptimizedSource = false;
                var detectionSourceWarnings = new List<string>();

                if (!string.IsNullOrWhiteSpace(detectionImagePath) && File.Exists(detectionImagePath))
                {
                    try
                    {
                        using var detectionBmp = new Bitmap(detectionImagePath);
                        if (detectionBmp.Width == raw.Width && detectionBmp.Height == raw.Height)
                        {
                            detectionSourcePath = detectionImagePath;
                            usedDetectionOptimizedSource = !string.Equals(
                                Path.GetFullPath(rawPath),
                                Path.GetFullPath(detectionImagePath),
                                StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            detectionSourceWarnings.Add(
                                $"Detection image size mismatch ({detectionBmp.Width}x{detectionBmp.Height}) vs raw image ({raw.Width}x{raw.Height}); raw image was used for detection.");
                        }
                    }
                    catch (Exception exDetectionSource)
                    {
                        detectionSourceWarnings.Add($"Could not read detection image; raw image was used for detection. {exDetectionSource.Message}");
                    }
                }

                string detectionDebugName = usedDetectionOptimizedSource
                    ? sampleName + "_DetectionSource"
                    : sampleName;

                SamDetectionResult detection = SamFinalRoiDetector.Detect(
                    detectionSourcePath,
                    CurrentSampleType,
                    detectionDebugDir,
                    detectionDebugName,
                    saveDebugOverlays: true,
                    saveFinalReviewOverlay: true);

                if (detection.Success && roiCorrection?.ManualAdjusted == true && roiCorrection.HasActiveRect)
                {
                    detection = SampleRoiUtility.ApplyCorrection(
                        detection,
                        roiCorrection,
                        CurrentSampleType,
                        new System.Drawing.Size(raw.Width, raw.Height));
                }

                if (usedDetectionOptimizedSource)
                {
                    detection.Warnings.Insert(0,
                        "Sample boundary was detected on a detection-optimized C-scan gate; raw image/mask were still used for quantification.");
                }

                foreach (string warning in detectionSourceWarnings)
                    detection.Warnings.Add(warning);

                using var labelProcessed = PrepareLabelForOverlay(labelOriginal, labelThreshold, labelBrightnessBoost, contrastStretch);
                using var labelRotated = RotateImageClockwise90(labelProcessed);

                int targetW = Math.Max(20, (int)(labelRotated.Width * labelScale));
                int targetH = Math.Max(20, (int)(labelRotated.Height * labelScale));

                using var labelSmall = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb);
                using (var gScale = Graphics.FromImage(labelSmall))
                {
                    gScale.Clear(Color.Transparent);
                    gScale.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    gScale.DrawImage(labelRotated, 0, 0, targetW, targetH);
                }

                using var result = new Bitmap(raw.Width, raw.Height, PixelFormat.Format24bppRgb);
                using var g = Graphics.FromImage(result);
                g.Clear(Color.Black);
                g.DrawImage(raw, 0, 0);

                int labelX = (raw.Width - targetW) / 2;
                int labelY = raw.Height - targetH - bottomMargin;
                labelX = Math.Clamp(labelX, sidePadding, Math.Max(sidePadding, raw.Width - targetW - sidePadding));
                g.DrawImage(labelSmall, labelX, labelY);

                if (!detection.Success)
                {
                    DrawDetectionFailureBox(g, raw.Width, sampleName, detection.FailureReason);
                    Directory.CreateDirectory(outDir);
                    result.Save(outputPath, ImageFormat.Png);

                    LoggerHelper.Warning("IMAGE COMBINER: Detection failed for sample {Sample}. Reason={Reason}",
                        sampleName, detection.FailureReason);

                    return new CompositeRenderResult(
                        SampleName: sampleName,
                        Success: false,
                        DetectionFailed: true,
                        FailureReason: detection.FailureReason,
                        OutputPath: outputPath,
                        DetectionConfidence: detection.Confidence,
                        DetectionConfidenceLevel: detection.ConfidenceLevel,
                        UsedFallbackDetector: detection.UsedFallbackDetector,
                        DetectionWarnings: detection.Warnings,
                        DetectionSourcePath: detectionSourcePath,
                        UsedDetectionOptimizedSource: usedDetectionOptimizedSource);
                }

                Rectangle sampleRect = new Rectangle(
                    detection.SampleRect.X,
                    detection.SampleRect.Y,
                    detection.SampleRect.Width,
                    detection.SampleRect.Height);

                using var sampleAreaMask = BuildSampleAreaMask(detection, mask.Width, mask.Height);

                double wholeDelamPercent = 0;
                double tsvDelamPercent = 0;
                int wholeDelamPixels = 0;
                int tsvDelamPixels = 0;

                if (CurrentSampleType == SampleType.GenericSam)
                {
                    var stats = OverlayMaskAndCalculateSampleStats(g, mask, maskThreshold, sampleRect, sampleAreaMask);
                    wholeDelamPercent = stats.DelamPercent;
                    wholeDelamPixels = stats.DelamPixels;
                    DrawStatisticsBoxGeneric(g, stats, sampleRect, detection.SamplePolygon);
                }
                else
                {
                    Rectangle tsvRect = detection.TsvRect.HasValue
                        ? new Rectangle(detection.TsvRect.Value.X, detection.TsvRect.Value.Y, detection.TsvRect.Value.Width, detection.TsvRect.Value.Height)
                        : Rectangle.Empty;

                    if (tsvRect.Width <= 0 || tsvRect.Height <= 0)
                    {
                        DrawDetectionFailureBox(g, raw.Width, sampleName, "TSV rectangle could not be derived.");
                        Directory.CreateDirectory(outDir);
                        result.Save(outputPath, ImageFormat.Png);

                        LoggerHelper.Warning("IMAGE COMBINER: TSV rect missing for sample {Sample}", sampleName);

                        return new CompositeRenderResult(
                            SampleName: sampleName,
                            Success: false,
                            DetectionFailed: true,
                            FailureReason: "TSV rectangle could not be derived.",
                            OutputPath: outputPath,
                            DetectionConfidence: detection.Confidence,
                            DetectionConfidenceLevel: detection.ConfidenceLevel,
                            UsedFallbackDetector: detection.UsedFallbackDetector,
                            DetectionWarnings: detection.Warnings,
                        DetectionSourcePath: detectionSourcePath,
                        UsedDetectionOptimizedSource: usedDetectionOptimizedSource);
                    }

                    var stats = OverlayMaskAndCalculateRfGanStats(g, mask, maskThreshold, sampleRect, tsvRect, sampleAreaMask);
                    wholeDelamPercent = stats.WholeSampleDelamPercent;
                    tsvDelamPercent = stats.TsvDelamPercent;
                    wholeDelamPixels = stats.WholeSampleDelamPixels;
                    tsvDelamPixels = stats.TsvDelamPixels;
                    DrawStatisticsBoxRfGan(g, stats, sampleRect, tsvRect, detection.SamplePolygon);
                }

                Directory.CreateDirectory(outDir);
                result.Save(outputPath, ImageFormat.Png);

                LoggerHelper.Information("IMAGE COMBINER: Annotated composite saved successfully. Output={Output}", outputPath);

                return new CompositeRenderResult(
                    SampleName: sampleName,
                    Success: true,
                    DetectionFailed: false,
                    FailureReason: string.Empty,
                    OutputPath: outputPath,
                    WholeDelamPercent: wholeDelamPercent,
                    TsvDelamPercent: tsvDelamPercent,
                    WholeDelamPixels: wholeDelamPixels,
                    TsvDelamPixels: tsvDelamPixels,
                    DetectionConfidence: detection.Confidence,
                    DetectionConfidenceLevel: detection.ConfidenceLevel,
                    UsedFallbackDetector: detection.UsedFallbackDetector,
                    DetectionWarnings: detection.Warnings,
                    DetectionSourcePath: detectionSourcePath,
                    UsedDetectionOptimizedSource: usedDetectionOptimizedSource,
                    RoiDescription: roiCorrection?.ManualAdjusted == true && roiCorrection.HasActiveRect
                        ? "Manually overridden sample ROI"
                        : "Auto-detected sample ROI");
            }
            catch (Exception ex)
            {
                LoggerHelper.Error(ex, "IMAGE COMBINER: Failed to create composite for sample {Sample}", sampleName);

                return new CompositeRenderResult(
                    SampleName: sampleName,
                    Success: false,
                    DetectionFailed: false,
                    FailureReason: ex.Message,
                    OutputPath: outputPath);
            }
        }

        private static SampleStats OverlayMaskAndCalculateSampleStats(
            Graphics g,
            Bitmap mask,
            byte threshold,
            Rectangle sampleRect,
            Mat sampleAreaMask)
        {
            int sampleMaskPixels = 0;
            int sampleArea = Math.Max(0, Cv2.CountNonZero(sampleAreaMask));

            using var overlay = new Bitmap(mask.Width, mask.Height, PixelFormat.Format32bppArgb);

            for (int y = 0; y < mask.Height; y++)
            {
                for (int x = 0; x < mask.Width; x++)
                {
                    Color c = mask.GetPixel(x, y);
                    bool isDelam = IsMaskPixelDelamination(c, threshold);
                    bool isInsideSample = sampleAreaMask.At<byte>(y, x) != 0;

                    if (isDelam)
                    {
                        if (isInsideSample)
                            sampleMaskPixels++;

                        overlay.SetPixel(x, y, Color.FromArgb(120, 255, 0, 0));
                    }
                    else
                    {
                        overlay.SetPixel(x, y, Color.Transparent);
                    }
                }
            }

            g.DrawImage(overlay, 0, 0);

            double samplePercent = sampleArea > 0
                ? 100.0 * sampleMaskPixels / sampleArea
                : 0.0;

            return new SampleStats
            {
                SampleAreaPixels = sampleArea,
                DelamPixels = sampleMaskPixels,
                DelamPercent = samplePercent,
                SampleRect = sampleRect
            };
        }

        private static RfGanStats OverlayMaskAndCalculateRfGanStats(
            Graphics g,
            Bitmap mask,
            byte threshold,
            Rectangle sampleRect,
            Rectangle tsvRect,
            Mat sampleAreaMask)
        {
            int tsvMaskPixels = 0;
            int wholeSampleMaskPixels = 0;

            int sampleArea = Math.Max(0, Cv2.CountNonZero(sampleAreaMask));
            int tsvArea = CountMaskPixelsInsideRect(sampleAreaMask, tsvRect);

            using var overlay = new Bitmap(mask.Width, mask.Height, PixelFormat.Format32bppArgb);

            for (int y = 0; y < mask.Height; y++)
            {
                for (int x = 0; x < mask.Width; x++)
                {
                    Color c = mask.GetPixel(x, y);
                    bool isDelam = IsMaskPixelDelamination(c, threshold);
                    bool isInsideSample = sampleAreaMask.At<byte>(y, x) != 0;
                    bool isInsideTsv =
                        x >= tsvRect.X && x < tsvRect.Right &&
                        y >= tsvRect.Y && y < tsvRect.Bottom;

                    if (isDelam)
                    {
                        if (isInsideSample)
                            wholeSampleMaskPixels++;

                        if (isInsideSample && isInsideTsv)
                            tsvMaskPixels++;

                        overlay.SetPixel(x, y, Color.FromArgb(120, 255, 0, 0));
                    }
                    else
                    {
                        overlay.SetPixel(x, y, Color.Transparent);
                    }
                }
            }

            g.DrawImage(overlay, 0, 0);

            double tsvPercent = tsvArea > 0 ? 100.0 * tsvMaskPixels / tsvArea : 0.0;
            double wholeSamplePercent = sampleArea > 0 ? 100.0 * wholeSampleMaskPixels / sampleArea : 0.0;

            return new RfGanStats
            {
                SampleAreaPixels = sampleArea,
                WholeSampleDelamPixels = wholeSampleMaskPixels,
                WholeSampleDelamPercent = wholeSamplePercent,
                TsvAreaPixels = tsvArea,
                TsvDelamPixels = tsvMaskPixels,
                TsvDelamPercent = tsvPercent,
                SampleRect = sampleRect,
                TsvRect = tsvRect
            };
        }

        private static Mat BuildSampleAreaMask(SamDetectionResult detection, int width, int height)
        {
            var sampleMask = new Mat(new OpenCvSharp.Size(width, height), MatType.CV_8UC1, Scalar.Black);

            // First try the polygon/mask produced by the detector.
            // If OpenCV cannot fill it for any reason, immediately fall back to the rectangle.
            if (detection.HasSampleMask)
            {
                OpenCvSharp.Point[] polygon = SanitizePolygon(detection.SamplePolygon, width, height);

                if (polygon.Length >= 3)
                {
                    try
                    {
                        Cv2.FillPoly(sampleMask, new[] { polygon }, new Scalar(255));

                        int polygonArea = Cv2.CountNonZero(sampleMask);
                        if (polygonArea > 0)
                            return sampleMask;

                        LoggerHelper.Warning(
                            "IMAGE COMBINER: Detector returned a sample polygon, but the filled sample mask area was zero. Falling back to sample rectangle. Rect={X},{Y},{W},{H}",
                            detection.SampleRect.X, detection.SampleRect.Y, detection.SampleRect.Width, detection.SampleRect.Height);
                    }
                    catch (Exception ex)
                    {
                        LoggerHelper.Warning(
                            "IMAGE COMBINER: Could not rasterize sample polygon. Falling back to sample rectangle. Error={Error}",
                            ex.Message);
                    }

                    sampleMask.SetTo(Scalar.Black);
                }
            }

            // Safe fallback: use the detected sample rectangle.
            // This prevents the statistics from becoming 0 even if polygon rasterization fails.
            Rect r = ClampRect(detection.SampleRect, new OpenCvSharp.Size(width, height));

            if (r.Width > 0 && r.Height > 0)
                Cv2.Rectangle(sampleMask, r, new Scalar(255), -1);

            int rectArea = Cv2.CountNonZero(sampleMask);
            if (rectArea <= 0)
            {
                LoggerHelper.Warning(
                    "IMAGE COMBINER: Sample mask area is still zero after rectangle fallback. Image={Width}x{Height}, Rect={X},{Y},{W},{H}",
                    width, height, detection.SampleRect.X, detection.SampleRect.Y, detection.SampleRect.Width, detection.SampleRect.Height);
            }

            return sampleMask;
        }

        private static OpenCvSharp.Point[] SanitizePolygon(OpenCvSharp.Point[] polygon, int width, int height)
        {
            if (polygon is null || polygon.Length < 3)
                return Array.Empty<OpenCvSharp.Point>();

            var pts = polygon
                .Select(p => new OpenCvSharp.Point(
                    Math.Clamp(p.X, 0, Math.Max(0, width - 1)),
                    Math.Clamp(p.Y, 0, Math.Max(0, height - 1))))
                .ToList();

            // Remove consecutive duplicates. FillPoly can behave poorly with degenerate polygons.
            var cleaned = new List<OpenCvSharp.Point>();
            foreach (var pt in pts)
            {
                if (cleaned.Count == 0 || cleaned[^1] != pt)
                    cleaned.Add(pt);
            }

            if (cleaned.Count > 1 && cleaned[0] == cleaned[^1])
                cleaned.RemoveAt(cleaned.Count - 1);

            return cleaned.Count >= 3 ? cleaned.ToArray() : Array.Empty<OpenCvSharp.Point>();
        }

        private static bool IsMaskPixelDelamination(Color c, byte threshold)
        {
            // Handles red defect masks and grayscale/white masks.
            int maxRgb = Math.Max(c.R, Math.Max(c.G, c.B));
            int meanRgb = (c.R + c.G + c.B) / 3;

            bool hasVisibleRgb = maxRgb > threshold || meanRgb > threshold;
            bool redMaskPixel = c.R > threshold && c.R >= c.G && c.R >= c.B;
            bool alphaSignal = c.A > threshold && maxRgb > 0;

            return hasVisibleRgb || redMaskPixel || alphaSignal;
        }

        private static int CountMaskPixelsInsideRect(Mat binaryMask, Rectangle rect)
        {
            Rect r = ClampRect(
                new Rect(rect.X, rect.Y, rect.Width, rect.Height),
                binaryMask.Size());

            if (r.Width <= 0 || r.Height <= 0)
                return 0;

            using var roi = new Mat(binaryMask, r);
            return Cv2.CountNonZero(roi);
        }

        private static Rect ClampRect(Rect rect, OpenCvSharp.Size size)
        {
            int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 1));
            int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 1));
            int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
            int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);

            return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
        }

        private static void DrawStatisticsBoxGeneric(
            Graphics g,
            SampleStats stats,
            Rectangle sampleRect,
            OpenCvSharp.Point[] samplePolygon)
        {
            string text =
                $"Delam %: {stats.DelamPercent:F2}%\n" +
                $"Sample area: {stats.SampleAreaPixels}\n" +
                $"Delam area: {stats.DelamPixels}";

            using var font = new Font("Segoe UI", 11, FontStyle.Bold);
            SizeF textSize = g.MeasureString(text, font);
            var box = new RectangleF(10, 10, textSize.Width + 20, textSize.Height + 20);

            using var bgBrush = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            using var borderPen = new Pen(Color.Lime, 2);
            using var samplePen = new Pen(Color.Lime, 2);

            g.FillRectangle(bgBrush, box);
            g.DrawRectangle(borderPen, box.X, box.Y, box.Width, box.Height);
            g.DrawString(text, font, Brushes.White, box.X + 10, box.Y + 10);
            DrawSampleBoundary(g, samplePen, sampleRect, samplePolygon);
        }

        private static void DrawStatisticsBoxRfGan(
            Graphics g,
            RfGanStats stats,
            Rectangle sampleRect,
            Rectangle tsvRect,
            OpenCvSharp.Point[] samplePolygon)
        {
            string text =
                $"TSV Delam %: {stats.TsvDelamPercent:F2}%\n" +
                $"Delam %: {stats.WholeSampleDelamPercent:F2}%\n" +
                $"Sample area: {stats.SampleAreaPixels}\n" +
                $"Delam area: {stats.WholeSampleDelamPixels}";

            using var font = new Font("Segoe UI", 11, FontStyle.Bold);
            SizeF textSize = g.MeasureString(text, font);
            var box = new RectangleF(10, 10, textSize.Width + 20, textSize.Height + 20);

            using var bgBrush = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            using var borderPen = new Pen(Color.Lime, 2);
            using var samplePen = new Pen(Color.Lime, 2);
            using var tsvPen = new Pen(Color.Red, 2);

            g.FillRectangle(bgBrush, box);
            g.DrawRectangle(borderPen, box.X, box.Y, box.Width, box.Height);
            g.DrawString(text, font, Brushes.White, box.X + 10, box.Y + 10);
            DrawSampleBoundary(g, samplePen, sampleRect, samplePolygon);
            g.DrawRectangle(tsvPen, tsvRect);
        }

        private static void DrawSampleBoundary(
            Graphics g,
            Pen pen,
            Rectangle fallbackRect,
            OpenCvSharp.Point[] samplePolygon)
        {
            if (samplePolygon.Length >= 3)
            {
                var pts = samplePolygon
                    .Select(p => new System.Drawing.Point(p.X, p.Y))
                    .ToArray();

                if (pts.Length >= 3)
                {
                    g.DrawPolygon(pen, pts);
                    return;
                }
            }

            g.DrawRectangle(pen, fallbackRect);
        }

        private static void DrawDetectionFailureBox(Graphics g, int imageWidth, string sampleName, string reason)
        {
            string text =
                $"Sample detection failed\n" +
                $"Sample: {sampleName}\n" +
                $"Reason: {reason}";

            using var font = new Font("Segoe UI", 11, FontStyle.Bold);
            SizeF textSize = g.MeasureString(text, font);
            float boxWidth = Math.Min(imageWidth - 20, textSize.Width + 20);
            var box = new RectangleF(10, 10, boxWidth, textSize.Height + 20);

            using var bgBrush = new SolidBrush(Color.FromArgb(170, 50, 0, 0));
            using var borderPen = new Pen(Color.Red, 2);

            g.FillRectangle(bgBrush, box);
            g.DrawRectangle(borderPen, box.X, box.Y, box.Width, box.Height);
            g.DrawString(text, font, Brushes.White, box.X + 10, box.Y + 10);
        }

        private static Bitmap PrepareLabelForOverlay(
            Bitmap original,
            byte threshold = 50,
            float brightnessBoost = 0.8f,
            float contrastStretch = 2.0f,
            float gamma = 1.35f)
        {
            var bmp = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.DrawImage(original, 0, 0);
            }

            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int intensity = (c.R + c.G + c.B) / 3;

                    if (intensity < threshold)
                    {
                        bmp.SetPixel(x, y, Color.Transparent);
                    }
                    else
                    {
                        float normalized = (intensity - threshold) / (float)(255 - threshold);
                        float stretched = Math.Clamp(normalized * contrastStretch, 0f, 1f);
                        float boosted = Math.Clamp(stretched * brightnessBoost, 0f, 1f);
                        float gammaCorrected = (float)Math.Pow(boosted, gamma);

                        int finalValue = (int)(gammaCorrected * 255);
                        finalValue = Math.Clamp(finalValue, 0, 255);

                        bmp.SetPixel(x, y, Color.FromArgb(255, finalValue, finalValue, finalValue));
                    }
                }
            }

            return bmp;
        }

        private static Bitmap RotateImageClockwise90(Bitmap source)
        {
            Bitmap rotated = new Bitmap(source.Height, source.Width, PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(rotated))
            {
                g.TranslateTransform(rotated.Width / 2f, rotated.Height / 2f);
                g.RotateTransform(90);
                g.TranslateTransform(-source.Width / 2f, -source.Height / 2f);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0);
            }

            return rotated;
        }

        private sealed class SampleStats
        {
            public int SampleAreaPixels { get; set; }
            public int DelamPixels { get; set; }
            public double DelamPercent { get; set; }
            public Rectangle SampleRect { get; set; }
        }

        private sealed class RfGanStats
        {
            public int SampleAreaPixels { get; set; }
            public int WholeSampleDelamPixels { get; set; }
            public double WholeSampleDelamPercent { get; set; }
            public int TsvAreaPixels { get; set; }
            public int TsvDelamPixels { get; set; }
            public double TsvDelamPercent { get; set; }
            public Rectangle SampleRect { get; set; }
            public Rectangle TsvRect { get; set; }
        }


        public CompositeRenderResult CreateAnnotatedCompositeFromAnalysisResult(
            string rawPath,
            string labelPath,
            string? maskPath,
            string outputPath,
            DelamAnalysisResult analysis,
            float labelScale = 0.24f,
            int bottomMargin = 50,
            int sidePadding = 50,
            float labelBrightnessBoost = 0.85f,
            byte labelThreshold = 95,
            float contrastStretch = 2.3f,
            byte maskThreshold = 20)
        {
            string sampleName = Path.GetFileNameWithoutExtension(rawPath);
            try
            {
                using var raw = new Bitmap(rawPath);
                using var labelOriginal = new Bitmap(labelPath);

                using var labelProcessed = PrepareLabelForOverlay(labelOriginal, labelThreshold, labelBrightnessBoost, contrastStretch);
                using var labelRotated = RotateImageClockwise90(labelProcessed);
                int targetW = Math.Max(20, (int)(labelRotated.Width * labelScale));
                int targetH = Math.Max(20, (int)(labelRotated.Height * labelScale));

                using var labelSmall = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb);
                using (var gScale = Graphics.FromImage(labelSmall))
                {
                    gScale.Clear(Color.Transparent);
                    gScale.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    gScale.DrawImage(labelRotated, 0, 0, targetW, targetH);
                }

                using var result = new Bitmap(raw.Width, raw.Height, PixelFormat.Format24bppRgb);
                using var g = Graphics.FromImage(result);
                g.Clear(Color.Black);
                g.DrawImage(raw, 0, 0);

                if (analysis.Method == DelamAnalysisMethod.Mask && !string.IsNullOrWhiteSpace(maskPath) && File.Exists(maskPath))
                {
                    using var mask = new Bitmap(maskPath);
                    if (mask.Width == raw.Width && mask.Height == raw.Height)
                        DrawMaskOverlayOnly(g, mask, maskThreshold);
                }

                int labelX = (raw.Width - targetW) / 2;
                int labelY = raw.Height - targetH - bottomMargin;
                labelX = Math.Clamp(labelX, sidePadding, Math.Max(sidePadding, raw.Width - targetW - sidePadding));
                g.DrawImage(labelSmall, labelX, labelY);

                DrawStoredAnalysisBox(g, analysis, raw.Width);

                using var samplePen = new Pen(analysis.RoiSource.Contains("Manual", StringComparison.OrdinalIgnoreCase) ? Color.DeepSkyBlue : Color.Lime, 2);
                if (analysis.SampleRect.Width > 1 && analysis.SampleRect.Height > 1)
                    g.DrawRectangle(samplePen, analysis.SampleRect);

                if (analysis.TsvRect.Width > 1 && analysis.TsvRect.Height > 1)
                {
                    using var tsvPen = new Pen(Color.Red, 2);
                    g.DrawRectangle(tsvPen, analysis.TsvRect);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
                result.Save(outputPath, ImageFormat.Png);

                return new CompositeRenderResult(
                    SampleName: sampleName,
                    Success: analysis.Success,
                    DetectionFailed: false,
                    FailureReason: analysis.FailureReason,
                    OutputPath: outputPath,
                    WholeDelamPercent: analysis.WholeDelamPercent,
                    TsvDelamPercent: analysis.TsvDelamPercent,
                    WholeDelamPixels: analysis.WholeDelamPixels,
                    TsvDelamPixels: analysis.TsvDelamPixels,
                    DetectionWarnings: analysis.Warnings,
                    DetectionSourcePath: analysis.DetectionImagePath,
                    AnalysisMethod: analysis.MethodLabel,
                    RoiDescription: analysis.RoiSource,
                    ColorRuleDescription: analysis.ColorRuleDescription);
            }
            catch (Exception ex)
            {
                LoggerHelper.Error(ex, "IMAGE COMBINER: Failed to render stored analysis for sample {Sample}", sampleName);
                return new CompositeRenderResult(sampleName, false, false, ex.Message, outputPath);
            }
        }

        private static void DrawMaskOverlayOnly(Graphics g, Bitmap mask, byte threshold)
        {
            using var overlay = new Bitmap(mask.Width, mask.Height, PixelFormat.Format32bppArgb);
            for (int y = 0; y < mask.Height; y++)
            {
                for (int x = 0; x < mask.Width; x++)
                {
                    Color c = mask.GetPixel(x, y);
                    overlay.SetPixel(x, y, IsMaskPixelDelamination(c, threshold)
                        ? Color.FromArgb(120, 255, 0, 0)
                        : Color.Transparent);
                }
            }
            g.DrawImage(overlay, 0, 0);
        }

        private static void DrawStoredAnalysisBox(Graphics g, DelamAnalysisResult analysis, int imageWidth)
        {
            string manualLine = analysis.HasManualDecision
                ? $"Final: {analysis.FinalDecisionText} — Manual Selection"
                : $"Final: {analysis.FinalDecisionText}";

            string text =
                $"Method: {analysis.MethodLabel}\n" +
                $"ROI: {analysis.RoiSource}\n" +
                $"Whole delam: {analysis.WholeDelamPercent:F2}%\n" +
                $"TSV delam: {analysis.TsvDelamPercent:F2}%\n" +
                $"Auto: {analysis.AutoDecisionText}\n" +
                manualLine;

            using var font = new Font("Segoe UI", 11, FontStyle.Bold);
            SizeF textSize = g.MeasureString(text, font);
            var box = new RectangleF(10, 10, Math.Min(imageWidth - 20, textSize.Width + 20), textSize.Height + 20);

            using var bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            using var borderPen = new Pen(analysis.FinalFailed ? Color.Red : Color.Lime, 2);
            g.FillRectangle(bgBrush, box);
            g.DrawRectangle(borderPen, box.X, box.Y, box.Width, box.Height);
            g.DrawString(text, font, Brushes.White, box.X + 10, box.Y + 10);
        }

        public record DelamSummary(
            string SampleName,
            int TsvDelamPixels,
            double TsvDelamPercent,
            int WholeDelamPixels,
            double WholeDelamPercent
        );

        public DelamSummary GetDelaminationStats(
            string rawPath,
            string maskPath,
            byte maskThreshold = 20,
            string? detectionImagePath = null,
            SampleRoiCorrection? roiCorrection = null)
        {
            using var rawBmp = new Bitmap(rawPath);
            using var maskBmp = new Bitmap(maskPath);

            string detectionSourcePath = rawPath;
            if (!string.IsNullOrWhiteSpace(detectionImagePath) && File.Exists(detectionImagePath))
            {
                try
                {
                    using var detectionBmp = new Bitmap(detectionImagePath);
                    if (detectionBmp.Width == rawBmp.Width && detectionBmp.Height == rawBmp.Height)
                        detectionSourcePath = detectionImagePath;
                }
                catch
                {
                    detectionSourcePath = rawPath;
                }
            }

            SamDetectionResult detection = SamFinalRoiDetector.Detect(
                detectionSourcePath,
                CurrentSampleType,
                debugOutputDir: null,
                debugBaseName: Path.GetFileNameWithoutExtension(detectionSourcePath),
                saveDebugOverlays: false,
                saveFinalReviewOverlay: false);

            if (detection.Success && roiCorrection?.ManualAdjusted == true && roiCorrection.HasActiveRect)
            {
                detection = SampleRoiUtility.ApplyCorrection(
                    detection,
                    roiCorrection,
                    CurrentSampleType,
                    new System.Drawing.Size(rawBmp.Width, rawBmp.Height));
            }

            if (!detection.Success)
            {
                LoggerHelper.Warning("IMAGE COMBINER: Delam stats fallback because detection failed for {Raw}. Reason={Reason}",
                    rawPath, detection.FailureReason);

                return new DelamSummary(
                    SampleName: Path.GetFileNameWithoutExtension(rawPath),
                    TsvDelamPixels: 0,
                    TsvDelamPercent: 0,
                    WholeDelamPixels: 0,
                    WholeDelamPercent: 0);
            }

            using var sampleAreaMask = BuildSampleAreaMask(detection, maskBmp.Width, maskBmp.Height);

            int wholeSampleDelam = 0;
            int tsvDelam = 0;
            Rectangle tsvRect = Rectangle.Empty;

            if (CurrentSampleType == SampleType.RfGanWithTsv && detection.TsvRect.HasValue)
                tsvRect = new Rectangle(detection.TsvRect.Value.X, detection.TsvRect.Value.Y, detection.TsvRect.Value.Width, detection.TsvRect.Value.Height);

            for (int y = 0; y < maskBmp.Height; y++)
            {
                for (int x = 0; x < maskBmp.Width; x++)
                {
                    Color c = maskBmp.GetPixel(x, y);
                    bool isDelam = IsMaskPixelDelamination(c, maskThreshold);

                    if (!isDelam)
                        continue;

                    bool isInsideSample = sampleAreaMask.At<byte>(y, x) != 0;

                    if (isInsideSample)
                        wholeSampleDelam++;

                    if (CurrentSampleType == SampleType.RfGanWithTsv &&
                        !tsvRect.IsEmpty &&
                        isInsideSample &&
                        x >= tsvRect.X && x < tsvRect.Right &&
                        y >= tsvRect.Y && y < tsvRect.Bottom)
                    {
                        tsvDelam++;
                    }
                }
            }

            int wholeSampleArea = Math.Max(0, Cv2.CountNonZero(sampleAreaMask));
            int tsvArea = !tsvRect.IsEmpty ? CountMaskPixelsInsideRect(sampleAreaMask, tsvRect) : 0;

            return new DelamSummary(
                SampleName: Path.GetFileNameWithoutExtension(rawPath),
                TsvDelamPixels: tsvDelam,
                TsvDelamPercent: tsvArea > 0 ? Math.Round(100.0 * tsvDelam / tsvArea, 2) : 0,
                WholeDelamPixels: wholeSampleDelam,
                WholeDelamPercent: wholeSampleArea > 0 ? Math.Round(100.0 * wholeSampleDelam / wholeSampleArea, 2) : 0
            );
        }
    }
}