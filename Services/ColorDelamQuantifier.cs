using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using CvPoint = OpenCvSharp.Point;
using DrawingPoint = System.Drawing.Point;
using DrawingRectangle = System.Drawing.Rectangle;

namespace RFGAN.SampleMapper.Services;

public static class ColorDelamQuantifier
{
    public static ColorDelamQuantificationResult AnalyzeAndSave(
        string imagePath,
        string outputPath,
        ColorDelamQuantificationSettings settings,
        SamDetectionResult? detection = null,
        string? sampleName = null)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            return new ColorDelamQuantificationResult
            {
                Success = false,
                FailureReason = "Image file does not exist.",
                InputPath = imagePath ?? string.Empty,
                OutputPath = outputPath ?? string.Empty
            };
        }

        if (!settings.HasPickedColor)
        {
            return new ColorDelamQuantificationResult
            {
                Success = false,
                FailureReason = "No defect color has been picked.",
                InputPath = imagePath,
                OutputPath = outputPath ?? string.Empty
            };
        }

        try
        {
            using var source = LoadBitmapUnlocked(imagePath);
            var result = Analyze(source, settings, detection, sampleName ?? Path.GetFileNameWithoutExtension(imagePath));
            result.InputPath = imagePath;
            result.OutputPath = outputPath;

            if (!result.Success)
                return result;

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            using var annotated = CreateAnnotatedImage(source, settings, detection, result);
            annotated.Save(outputPath, ImageFormat.Png);
            return result;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "COLOR QUANTIFIER: Failed to analyze image {ImagePath}", imagePath);
            return new ColorDelamQuantificationResult
            {
                Success = false,
                FailureReason = ex.Message,
                InputPath = imagePath,
                OutputPath = outputPath ?? string.Empty
            };
        }
    }

    public static ColorDelamQuantificationResult Analyze(
        Bitmap source,
        ColorDelamQuantificationSettings settings,
        SamDetectionResult? detection = null,
        string? sampleName = null)
    {
        int width = source.Width;
        int height = source.Height;

        using Mat roiMask = BuildRoiMask(width, height, settings, detection, out string roiDescription, out bool usedDetected, out bool usedManual);
        int roiPixels = Cv2.CountNonZero(roiMask);

        if (roiPixels <= 0)
        {
            return new ColorDelamQuantificationResult
            {
                Success = false,
                FailureReason = "The selected ROI contains zero pixels. Check the detected sample boundary or manual ROI.",
                ImageWidth = width,
                ImageHeight = height,
                SampleName = sampleName ?? string.Empty,
                RoiDescription = roiDescription,
                PickedColor = settings.PickedColor,
                ColorRuleDescription = settings.DescribeColorRule(),
                UsedDetectedSampleRoi = usedDetected,
                UsedManualRoi = usedManual,
                DetectionConfidence = detection?.Confidence ?? 0,
                DetectionConfidenceLevel = detection?.ConfidenceLevel ?? string.Empty,
                Warnings = detection?.Warnings ?? new List<string>()
            };
        }

        using Mat matchMask = BuildColorMatchMask(source, settings, roiMask);

        if (settings.RemoveSmallBlobs && settings.MinimumBlobArea > 1)
            RemoveSmallConnectedComponents(matchMask, settings.MinimumBlobArea);

        using Mat finalMask = new();
        Cv2.BitwiseAnd(matchMask, roiMask, finalMask);
        int matchedPixels = Cv2.CountNonZero(finalMask);

        int tsvRoiPixels = 0;
        int tsvMatchedPixels = 0;
        bool usedTsvRoi = settings.RoiMode == ColorQuantificationRoiMode.DetectedTsv ||
                          settings.RoiMode == ColorQuantificationRoiMode.DetectedTsvAndManualRoi;
        using (Mat? tsvMask = BuildDetectedTsvMask(width, height, detection))
        {
            if (tsvMask is not null)
            {
                using var tsvInRoi = new Mat();
                Cv2.BitwiseAnd(tsvMask, roiMask, tsvInRoi);
                tsvRoiPixels = Cv2.CountNonZero(tsvInRoi);
                using var tsvMatch = new Mat();
                Cv2.BitwiseAnd(finalMask, tsvInRoi, tsvMatch);
                tsvMatchedPixels = Cv2.CountNonZero(tsvMatch);
            }
        }

        return new ColorDelamQuantificationResult
        {
            Success = true,
            SampleName = sampleName ?? string.Empty,
            ImageWidth = width,
            ImageHeight = height,
            RoiPixels = roiPixels,
            MatchedPixels = matchedPixels,
            DelamPercent = roiPixels > 0 ? 100.0 * matchedPixels / roiPixels : 0.0,
            TsvRoiPixels = tsvRoiPixels,
            TsvMatchedPixels = tsvMatchedPixels,
            TsvDelamPercent = tsvRoiPixels > 0 ? 100.0 * tsvMatchedPixels / tsvRoiPixels : 0.0,
            UsedTsvRoi = usedTsvRoi,
            PickedColor = settings.PickedColor,
            RoiDescription = roiDescription,
            ColorRuleDescription = settings.DescribeColorRule(),
            UsedDetectedSampleRoi = usedDetected,
            UsedManualRoi = usedManual,
            DetectionConfidence = detection?.Confidence ?? 0,
            DetectionConfidenceLevel = detection?.ConfidenceLevel ?? string.Empty,
            Warnings = detection?.Warnings ?? new List<string>()
        };
    }

    public static Bitmap CreateAnnotatedPreview(
        Bitmap source,
        ColorDelamQuantificationSettings settings,
        SamDetectionResult? detection,
        ColorDelamQuantificationResult result)
    {
        return CreateAnnotatedImage(source, settings, detection, result);
    }

    public static SamDetectionResult DetectSampleForImage(string imagePath, SampleType sampleType, string? debugOutputDir = null)
    {
        // Keep the manual color form and all other sample detection entry points on the same
        // final refined ROI path. The color form still draws its own live overlay, but the
        // returned rectangle/polygon now comes from the shared detector service.
        return SamFinalRoiDetector.Detect(
            imagePath,
            sampleType,
            debugOutputDir,
            Path.GetFileNameWithoutExtension(imagePath) + "_ColorQuantifier",
            saveDebugOverlays: false,
            saveFinalReviewOverlay: true);
    }

    private static Bitmap LoadBitmapUnlocked(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var loaded = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
        var clone = new Bitmap(loaded.Width, loaded.Height, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(clone);
        g.DrawImage(loaded, 0, 0, loaded.Width, loaded.Height);
        return clone;
    }

    private static Mat BuildRoiMask(
        int width,
        int height,
        ColorDelamQuantificationSettings settings,
        SamDetectionResult? detection,
        out string description,
        out bool usedDetected,
        out bool usedManual)
    {
        var full = new Mat(height, width, MatType.CV_8UC1, Scalar.All(255));
        usedDetected = false;
        usedManual = false;

        Mat? sampleMask = null;
        Mat? manualMask = null;

        try
        {
            switch (settings.RoiMode)
            {
                case ColorQuantificationRoiMode.FullImage:
                    description = "Full image ROI";
                    return full;

                case ColorQuantificationRoiMode.DetectedSample:
                    sampleMask = BuildDetectedSampleMask(width, height, detection);
                    usedDetected = true;
                    description = detection is { Success: true }
                        ? "Detected sample ROI"
                        : "Detected sample ROI requested, but detection was unavailable";
                    return sampleMask ?? new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));

                case ColorQuantificationRoiMode.ManualRoi:
                    manualMask = BuildManualMask(width, height, settings.ManualRoi);
                    usedManual = true;
                    description = settings.ManualRoi.Describe();
                    return manualMask ?? new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));

                case ColorQuantificationRoiMode.DetectedSampleAndManualRoi:
                    sampleMask = BuildDetectedSampleMask(width, height, detection);
                    manualMask = BuildManualMask(width, height, settings.ManualRoi);
                    usedDetected = true;
                    usedManual = true;
                    using (sampleMask ??= new Mat(height, width, MatType.CV_8UC1, Scalar.All(0)))
                    using (manualMask ??= new Mat(height, width, MatType.CV_8UC1, Scalar.All(0)))
                    {
                        var combined = new Mat();
                        Cv2.BitwiseAnd(sampleMask, manualMask, combined);
                        description = "Intersection of detected sample ROI and " + settings.ManualRoi.Describe();
                        return combined;
                    }

                case ColorQuantificationRoiMode.DetectedTsv:
                    sampleMask = BuildDetectedTsvMask(width, height, detection);
                    usedDetected = true;
                    description = detection is { Success: true, TsvRect: not null }
                        ? "Detected TSV ROI"
                        : "Detected TSV ROI requested, but TSV detection was unavailable";
                    return sampleMask ?? new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));

                case ColorQuantificationRoiMode.DetectedTsvAndManualRoi:
                    sampleMask = BuildDetectedTsvMask(width, height, detection);
                    manualMask = BuildManualMask(width, height, settings.ManualRoi);
                    usedDetected = true;
                    usedManual = true;
                    using (sampleMask ??= new Mat(height, width, MatType.CV_8UC1, Scalar.All(0)))
                    using (manualMask ??= new Mat(height, width, MatType.CV_8UC1, Scalar.All(0)))
                    {
                        var combined = new Mat();
                        Cv2.BitwiseAnd(sampleMask, manualMask, combined);
                        description = "Intersection of detected TSV ROI and " + settings.ManualRoi.Describe();
                        return combined;
                    }

                default:
                    description = "Full image ROI";
                    return full;
            }
        }
        finally
        {
            if (settings.RoiMode != ColorQuantificationRoiMode.FullImage)
                full.Dispose();
        }
    }

    private static Mat? BuildDetectedSampleMask(int width, int height, SamDetectionResult? detection)
    {
        if (detection is not { Success: true })
            return null;

        var mask = new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));
        if (detection.SamplePolygon.Length >= 3)
        {
            Cv2.FillPoly(mask, new[] { detection.SamplePolygon }, Scalar.All(255));
        }
        else if (detection.SampleRect.Width > 1 && detection.SampleRect.Height > 1)
        {
            Cv2.Rectangle(mask, detection.SampleRect, Scalar.All(255), -1);
        }
        return mask;
    }

    private static Mat? BuildDetectedTsvMask(int width, int height, SamDetectionResult? detection)
    {
        if (detection is not { Success: true } || detection.TsvRect is null)
            return null;

        Rect tsv = detection.TsvRect.Value;
        int x = Math.Clamp(tsv.X, 0, width - 1);
        int y = Math.Clamp(tsv.Y, 0, height - 1);
        int x2 = Math.Clamp(tsv.X + tsv.Width, 0, width);
        int y2 = Math.Clamp(tsv.Y + tsv.Height, 0, height);
        if (x2 <= x || y2 <= y)
            return null;

        var mask = new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));
        Cv2.Rectangle(mask, new Rect(x, y, x2 - x, y2 - y), Scalar.All(255), -1);
        return mask;
    }

    private static Mat? BuildManualMask(int width, int height, ManualRoiDefinition manual)
    {
        if (!manual.HasValidRoi)
            return null;

        var mask = new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));
        if (manual.Shape == ManualRoiShape.Rectangle)
        {
            var r = ClampRect(manual.Rectangle, width, height);
            if (r.Width > 0 && r.Height > 0)
                Cv2.Rectangle(mask, new Rect(r.X, r.Y, r.Width, r.Height), Scalar.All(255), -1);
        }
        else
        {
            CvPoint[] points = manual.PolygonPoints
                .Select(p => new CvPoint(Math.Clamp(p.X, 0, width - 1), Math.Clamp(p.Y, 0, height - 1)))
                .ToArray();
            if (points.Length >= 3)
                Cv2.FillPoly(mask, new[] { points }, Scalar.All(255));
        }
        return mask;
    }

    private static DrawingRectangle ClampRect(DrawingRectangle r, int width, int height)
    {
        int x1 = Math.Clamp(Math.Min(r.Left, r.Right), 0, width - 1);
        int y1 = Math.Clamp(Math.Min(r.Top, r.Bottom), 0, height - 1);
        int x2 = Math.Clamp(Math.Max(r.Left, r.Right), 0, width);
        int y2 = Math.Clamp(Math.Max(r.Top, r.Bottom), 0, height);
        return DrawingRectangle.FromLTRB(x1, y1, Math.Max(x1, x2), Math.Max(y1, y2));
    }

    private static Mat BuildColorMatchMask(Bitmap source, ColorDelamQuantificationSettings settings, Mat roiMask)
    {
        using Bitmap bitmap = source.PixelFormat == PixelFormat.Format24bppRgb
            ? (Bitmap)source.Clone()
            : source.Clone(new DrawingRectangle(0, 0, source.Width, source.Height), PixelFormat.Format24bppRgb);

        int width = bitmap.Width;
        int height = bitmap.Height;
        var output = new Mat(height, width, MatType.CV_8UC1, Scalar.All(0));

        BitmapData data = bitmap.LockBits(new DrawingRectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            int bytes = Math.Abs(stride) * height;
            byte[] buffer = new byte[bytes];
            Marshal.Copy(data.Scan0, buffer, 0, bytes);

            var maskIndexer = output.GetGenericIndexer<byte>();
            var roiIndexer = roiMask.GetGenericIndexer<byte>();
            ToHsv(settings.PickedColor.R, settings.PickedColor.G, settings.PickedColor.B, out double pickedH, out double pickedS, out double pickedV);

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < width; x++)
                {
                    if (roiIndexer[y, x] == 0)
                        continue;

                    int i = row + x * 3;
                    byte b = buffer[i + 0];
                    byte g = buffer[i + 1];
                    byte r = buffer[i + 2];

                    ToHsv(r, g, b, out double h, out double s, out double v);
                    double hueDelta = Math.Abs(h - pickedH);
                    if (hueDelta > 180.0)
                        hueDelta = 360.0 - hueDelta;

                    bool matches =
                        hueDelta <= settings.HueTolerance &&
                        Math.Abs(s - pickedS) <= settings.SaturationTolerance &&
                        Math.Abs(v - pickedV) <= settings.ValueTolerance &&
                        v >= settings.MinimumValue;

                    if (matches)
                        maskIndexer[y, x] = 255;
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return output;
    }

    private static void RemoveSmallConnectedComponents(Mat mask, int minBlobArea)
    {
        using var labels = new Mat();
        using var stats = new Mat();
        using var centroids = new Mat();
        int components = Cv2.ConnectedComponentsWithStats(mask, labels, stats, centroids);
        if (components <= 1)
            return;

        var clean = new Mat(mask.Rows, mask.Cols, MatType.CV_8UC1, Scalar.All(0));
        for (int label = 1; label < components; label++)
        {
            int area = stats.At<int>(label, 4);
            if (area >= minBlobArea)
            {
                using var component = new Mat();
                Cv2.InRange(labels, new Scalar(label), new Scalar(label), component);
                clean.SetTo(255, component);
            }
        }

        clean.CopyTo(mask);
        clean.Dispose();
    }

    private static Bitmap CreateAnnotatedImage(
        Bitmap source,
        ColorDelamQuantificationSettings settings,
        SamDetectionResult? detection,
        ColorDelamQuantificationResult result)
    {
        int width = source.Width;
        int height = source.Height;

        using Mat roiMask = BuildRoiMask(width, height, settings, detection, out _, out _, out _);
        using Mat matchMask = BuildColorMatchMask(source, settings, roiMask);
        if (settings.RemoveSmallBlobs && settings.MinimumBlobArea > 1)
            RemoveSmallConnectedComponents(matchMask, settings.MinimumBlobArea);
        Cv2.BitwiseAnd(matchMask, roiMask, matchMask);

        var annotated = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(annotated))
        {
            g.DrawImage(source, 0, 0, width, height);
        }

        using var overlay = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var indexer = matchMask.GetGenericIndexer<byte>();
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (indexer[y, x] != 0)
                    overlay.SetPixel(x, y, Color.FromArgb(135, 255, 0, 0));
            }
        }

        using (Graphics g = Graphics.FromImage(annotated))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(overlay, 0, 0);
            DrawRoiOutlines(g, settings, detection);
            DrawStatsBox(g, width, result);
        }

        return annotated;
    }

    private static void DrawRoiOutlines(Graphics g, ColorDelamQuantificationSettings settings, SamDetectionResult? detection)
    {
        using var samplePen = new Pen(Color.FromArgb(230, 34, 211, 238), 2f);
        using var tsvPen = new Pen(Color.FromArgb(235, 217, 70, 239), 2f) { DashStyle = DashStyle.Dot };
        using var manualPen = new Pen(Color.FromArgb(230, 245, 158, 11), 2f) { DashStyle = DashStyle.Dash };

        if ((settings.RoiMode == ColorQuantificationRoiMode.DetectedSample ||
             settings.RoiMode == ColorQuantificationRoiMode.DetectedSampleAndManualRoi) &&
            detection is { Success: true })
        {
            if (detection.SamplePolygon.Length >= 3)
            {
                DrawingPoint[] pts = detection.SamplePolygon.Select(p => new DrawingPoint(p.X, p.Y)).ToArray();
                g.DrawPolygon(samplePen, pts);
            }
            else if (detection.SampleRect.Width > 1 && detection.SampleRect.Height > 1)
            {
                g.DrawRectangle(samplePen, detection.SampleRect.X, detection.SampleRect.Y, detection.SampleRect.Width, detection.SampleRect.Height);
            }
        }

        if ((settings.RoiMode == ColorQuantificationRoiMode.DetectedTsv ||
             settings.RoiMode == ColorQuantificationRoiMode.DetectedTsvAndManualRoi) &&
            detection?.TsvRect is Rect tsvRect)
        {
            g.DrawRectangle(tsvPen, tsvRect.X, tsvRect.Y, tsvRect.Width, tsvRect.Height);
        }

        if (settings.RoiMode == ColorQuantificationRoiMode.ManualRoi ||
            settings.RoiMode == ColorQuantificationRoiMode.DetectedSampleAndManualRoi ||
            settings.RoiMode == ColorQuantificationRoiMode.DetectedTsvAndManualRoi)
        {
            if (settings.ManualRoi.Shape == ManualRoiShape.Rectangle && settings.ManualRoi.Rectangle.Width > 1 && settings.ManualRoi.Rectangle.Height > 1)
                g.DrawRectangle(manualPen, settings.ManualRoi.Rectangle);
            else if (settings.ManualRoi.Shape == ManualRoiShape.Polygon && settings.ManualRoi.PolygonPoints.Count >= 3)
                g.DrawPolygon(manualPen, settings.ManualRoi.PolygonPoints.ToArray());
        }
    }

    private static void DrawStatsBox(Graphics g, int imageWidth, ColorDelamQuantificationResult result)
    {
        string text =
            $"Manual color delam estimate\n" +
            $"Delam: {result.DelamPercent:F2}%\n" +
            $"Matched: {result.MatchedPixels:N0} px\n" +
            $"ROI: {result.RoiPixels:N0} px\n" +
            (result.TsvRoiPixels > 0 ? $"TSV: {result.TsvDelamPercent:F2}% ({result.TsvMatchedPixels:N0}/{result.TsvRoiPixels:N0} px)\n" : string.Empty) +
            $"Color: RGB({result.PickedColor.R},{result.PickedColor.G},{result.PickedColor.B})";

        using var font = new Font("Segoe UI", 9f, FontStyle.Bold);
        using var smallFont = new Font("Segoe UI", 8f, FontStyle.Regular);
        SizeF size = g.MeasureString(text, font, 260);
        int boxW = Math.Min(300, Math.Max(245, (int)Math.Ceiling(size.Width) + 18));
        int boxH = Math.Max(118, (int)Math.Ceiling(size.Height) + 18);
        int x = Math.Max(8, imageWidth - boxW - 12);
        int y = 12;

        using var bg = new SolidBrush(Color.FromArgb(205, 15, 23, 42));
        using var border = new Pen(Color.FromArgb(230, 34, 211, 238), 1.5f);
        using var fg = new SolidBrush(Color.White);
        g.FillRectangle(bg, x, y, boxW, boxH);
        g.DrawRectangle(border, x, y, boxW, boxH);
        g.DrawString(text, font, fg, new RectangleF(x + 9, y + 9, boxW - 18, boxH - 18));
    }

    private static void ToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
    {
        double rd = r / 255.0;
        double gd = g / 255.0;
        double bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd));
        double min = Math.Min(rd, Math.Min(gd, bd));
        double delta = max - min;

        if (delta == 0)
            h = 0;
        else if (max == rd)
            h = 60.0 * (((gd - bd) / delta) % 6.0);
        else if (max == gd)
            h = 60.0 * (((bd - rd) / delta) + 2.0);
        else
            h = 60.0 * (((rd - gd) / delta) + 4.0);

        if (h < 0)
            h += 360.0;

        s = max <= 0 ? 0 : (delta / max) * 255.0;
        v = max * 255.0;
    }
}
