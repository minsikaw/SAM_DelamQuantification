using OpenCvSharp;
using System.Text.Json;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class SampleFallbackModelMetadata
{
    public int Version { get; set; } = 1;
    public string ModelType { get; set; } = "PrototypeTemplateFallback";
    public string SampleType { get; set; } = RFGAN.SampleMapper.Services.SampleType.RfGanWithTsv.ToString();
    public int TrainingImageCount { get; set; }
    public double NormWidth { get; set; }
    public double NormHeight { get; set; }
    public double NormCenterX { get; set; }
    public double NormCenterY { get; set; }
    public int TemplateWidth { get; set; } = 96;
    public int TemplateHeight { get; set; } = 144;
    public double MinMatchScore { get; set; } = 0.18;
    public DateTime TrainedAtUtc { get; set; } = DateTime.UtcNow;
    public List<string> TrainingSamples { get; set; } = new();
}

public sealed class SampleFallbackTrainingResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int InputCount { get; init; }
    public int TrainedCount { get; init; }
    public int SkippedCount => Math.Max(0, InputCount - TrainedCount);
    public string ModelDirectory { get; init; } = string.Empty;
    public SampleFallbackModelMetadata? Metadata { get; init; }
}

public static class SampleFallbackPrototypeModel
{
    private const string MetadataFileName = "fallback_model.json";
    private const string TemplateFileName = "sample_edge_template.png";

    public static string? ActiveModelDirectory { get; private set; }

    public static void SetActiveModelDirectory(string? modelDirectory)
    {
        ActiveModelDirectory = string.IsNullOrWhiteSpace(modelDirectory) ? null : modelDirectory;
    }

    public static bool HasActiveModel =>
        !string.IsNullOrWhiteSpace(ActiveModelDirectory) &&
        File.Exists(Path.Combine(ActiveModelDirectory, MetadataFileName)) &&
        File.Exists(Path.Combine(ActiveModelDirectory, TemplateFileName));

    public static SampleFallbackTrainingResult Train(
        IEnumerable<SampleEntry> samples,
        SampleType sampleType,
        string modelDirectory,
        Action<string>? log = null)
    {
        var sampleList = samples
            .Where(s => !string.IsNullOrWhiteSpace(s.RawPath) && File.Exists(s.RawPath))
            .ToList();

        Directory.CreateDirectory(modelDirectory);
        string datasetImagesDir = Path.Combine(modelDirectory, "dataset", "images");
        string datasetMasksDir = Path.Combine(modelDirectory, "dataset", "sample_masks");
        string datasetMetaDir = Path.Combine(modelDirectory, "dataset", "metadata");
        Directory.CreateDirectory(datasetImagesDir);
        Directory.CreateDirectory(datasetMasksDir);
        Directory.CreateDirectory(datasetMetaDir);

        int templateW = 96;
        int templateH = 144;
        using var accumulator = new Mat(new OpenCvSharp.Size(templateW, templateH), MatType.CV_32FC1, Scalar.Black);
        int trainedCount = 0;
        double sumNormW = 0;
        double sumNormH = 0;
        double sumNormCx = 0;
        double sumNormCy = 0;
        var trainedNames = new List<string>();
        var cropper = new TsvCropper(sampleType) { SaveDebugOverlays = false };

        foreach (SampleEntry sample in sampleList)
        {
            string rawPath = sample.RawPath!;
            string safeName = MakeSafeFileName(string.IsNullOrWhiteSpace(sample.Position)
                ? Path.GetFileNameWithoutExtension(rawPath)
                : sample.Position.Replace(" ", "_"));

            try
            {
                SamDetectionResult detection = cropper.GetDetection(rawPath, null, safeName);
                if (!detection.Success)
                {
                    log?.Invoke($"Skipped {sample.Position}: detector did not produce a reliable training mask ({detection.FailureReason}).");
                    continue;
                }

                using var src = Cv2.ImRead(rawPath, ImreadModes.Unchanged);
                if (src.Empty())
                {
                    log?.Invoke($"Skipped {sample.Position}: image could not be loaded.");
                    continue;
                }

                using var gray = ConvertToGray(src);
                using var img8 = ToUint8(gray);
                Rect rect = ClampRect(detection.SampleRect, img8.Size());
                if (rect.Width < 8 || rect.Height < 8)
                {
                    log?.Invoke($"Skipped {sample.Position}: detected rectangle is too small.");
                    continue;
                }

                using var crop = new Mat(img8, rect);
                using var cropNorm = BuildEdgeRepresentation(crop);
                using var resized = new Mat();
                Cv2.Resize(cropNorm, resized, new OpenCvSharp.Size(templateW, templateH), 0, 0, InterpolationFlags.Area);
                using var resized32 = new Mat();
                resized.ConvertTo(resized32, MatType.CV_32FC1);
                Cv2.Add(accumulator, resized32, accumulator);

                using var sampleMask = new Mat(img8.Size(), MatType.CV_8UC1, Scalar.Black);
                OpenCvSharp.Point[] polygon = detection.SamplePolygon.Length >= 3
                    ? detection.SamplePolygon
                    : RectToPolygon(rect);
                Cv2.FillPoly(sampleMask, new[] { polygon }, Scalar.White);

                string imageOut = Path.Combine(datasetImagesDir, safeName + ".png");
                string maskOut = Path.Combine(datasetMasksDir, safeName + "_sample_mask.png");
                string metaOut = Path.Combine(datasetMetaDir, safeName + ".json");
                img8.SaveImage(imageOut);
                sampleMask.SaveImage(maskOut);

                var meta = new
                {
                    sample.Position,
                    RawPath = rawPath,
                    Rect = new { rect.X, rect.Y, rect.Width, rect.Height },
                    detection.Confidence,
                    detection.ConfidenceLevel,
                    detection.Warnings,
                    detection.UsedFallbackDetector,
                    TimestampUtc = DateTime.UtcNow
                };
                File.WriteAllText(metaOut, JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true }));

                trainedCount++;
                trainedNames.Add(sample.Position);
                sumNormW += rect.Width / (double)Math.Max(1, img8.Width);
                sumNormH += rect.Height / (double)Math.Max(1, img8.Height);
                sumNormCx += (rect.X + rect.Width / 2.0) / Math.Max(1.0, img8.Width);
                sumNormCy += (rect.Y + rect.Height / 2.0) / Math.Max(1.0, img8.Height);

                log?.Invoke($"Accepted {sample.Position}: training mask exported.");
            }
            catch (Exception ex)
            {
                log?.Invoke($"Skipped {sample.Position}: {ex.Message}");
            }
        }

        if (trainedCount == 0)
        {
            return new SampleFallbackTrainingResult
            {
                Success = false,
                Message = "No successful detections were available for training. Use manual correction/approved masks first.",
                InputCount = sampleList.Count,
                TrainedCount = 0,
                ModelDirectory = modelDirectory
            };
        }

        using var avg32 = new Mat();
        Cv2.Multiply(accumulator, 1.0 / trainedCount, avg32);
        using var template8 = new Mat();
        avg32.ConvertTo(template8, MatType.CV_8UC1);
        string templatePath = Path.Combine(modelDirectory, TemplateFileName);
        template8.SaveImage(templatePath);

        var metadata = new SampleFallbackModelMetadata
        {
            SampleType = sampleType.ToString(),
            TrainingImageCount = trainedCount,
            NormWidth = sumNormW / trainedCount,
            NormHeight = sumNormH / trainedCount,
            NormCenterX = sumNormCx / trainedCount,
            NormCenterY = sumNormCy / trainedCount,
            TemplateWidth = templateW,
            TemplateHeight = templateH,
            TrainedAtUtc = DateTime.UtcNow,
            TrainingSamples = trainedNames
        };

        File.WriteAllText(
            Path.Combine(modelDirectory, MetadataFileName),
            JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));

        SetActiveModelDirectory(modelDirectory);

        return new SampleFallbackTrainingResult
        {
            Success = true,
            Message = $"Fallback model trained from {trainedCount} successful sample detections.",
            InputCount = sampleList.Count,
            TrainedCount = trainedCount,
            ModelDirectory = modelDirectory,
            Metadata = metadata
        };
    }

    public static bool TryDetect(
        string rawPath,
        SamDetectionProfile profile,
        out Rect sampleRect,
        out double score,
        out string modelInfo)
    {
        sampleRect = new Rect();
        score = 0;
        modelInfo = string.Empty;

        if (!HasActiveModel || string.IsNullOrWhiteSpace(ActiveModelDirectory))
            return false;

        try
        {
            string metadataPath = Path.Combine(ActiveModelDirectory, MetadataFileName);
            string templatePath = Path.Combine(ActiveModelDirectory, TemplateFileName);
            SampleFallbackModelMetadata? metadata = JsonSerializer.Deserialize<SampleFallbackModelMetadata>(File.ReadAllText(metadataPath));
            if (metadata is null)
                return false;

            using var src = Cv2.ImRead(rawPath, ImreadModes.Unchanged);
            if (src.Empty())
                return false;

            using var gray = ConvertToGray(src);
            using var img8 = ToUint8(gray);
            using var imageEdges = BuildEdgeRepresentation(img8);
            using var template = Cv2.ImRead(templatePath, ImreadModes.Grayscale);
            if (template.Empty())
                return false;

            int expectedW = Math.Clamp((int)Math.Round(metadata.NormWidth * img8.Width), 8, img8.Width - 1);
            int expectedH = Math.Clamp((int)Math.Round(metadata.NormHeight * img8.Height), 8, img8.Height - 1);

            double bestScore = double.NegativeInfinity;
            Rect bestRect = new Rect();
            double[] scales = { 0.84, 0.92, 1.00, 1.08, 1.16 };

            foreach (double scale in scales)
            {
                int w = Math.Clamp((int)Math.Round(expectedW * scale), 8, img8.Width - 1);
                int h = Math.Clamp((int)Math.Round(expectedH * scale), 8, img8.Height - 1);
                if (w >= img8.Width || h >= img8.Height)
                    continue;

                using var templateScaled = new Mat();
                Cv2.Resize(template, templateScaled, new OpenCvSharp.Size(w, h), 0, 0, InterpolationFlags.Area);

                using var match = new Mat();
                Cv2.MatchTemplate(imageEdges, templateScaled, match, TemplateMatchModes.CCoeffNormed);
                Cv2.MinMaxLoc(match, out _, out double maxVal, out _, out OpenCvSharp.Point maxLoc);

                double centerPenalty = ComputeCenterPenalty(maxLoc, w, h, img8.Size(), metadata);
                double adjusted = maxVal - centerPenalty;

                if (adjusted > bestScore)
                {
                    bestScore = adjusted;
                    bestRect = new Rect(maxLoc.X, maxLoc.Y, w, h);
                }
            }

            double minScore = Math.Max(0.05, metadata.MinMatchScore);
            if (bestRect.Width <= 0 || bestScore < minScore)
            {
                modelInfo = $"Fallback template rejected. score={bestScore:F3}, min={minScore:F3}";
                return false;
            }

            sampleRect = ClampRect(bestRect, img8.Size());
            score = Math.Clamp(bestScore, 0.0, 1.0);
            modelInfo = $"Prototype fallback model: {metadata.TrainingImageCount} training samples, score={score:F3}";
            return true;
        }
        catch (Exception ex)
        {
            modelInfo = "Fallback model error: " + ex.Message;
            return false;
        }
    }

    private static double ComputeCenterPenalty(OpenCvSharp.Point topLeft, int w, int h, OpenCvSharp.Size size, SampleFallbackModelMetadata metadata)
    {
        double cx = (topLeft.X + w / 2.0) / Math.Max(1.0, size.Width);
        double cy = (topLeft.Y + h / 2.0) / Math.Max(1.0, size.Height);
        double dx = cx - metadata.NormCenterX;
        double dy = cy - metadata.NormCenterY;
        return 0.08 * Math.Sqrt(dx * dx + dy * dy);
    }

    private static Mat BuildEdgeRepresentation(Mat img8)
    {
        var blur = new Mat();
        Cv2.GaussianBlur(img8, blur, new OpenCvSharp.Size(3, 3), 0);
        var edges = new Mat();
        Cv2.Canny(blur, edges, 35, 125);
        blur.Dispose();
        return edges;
    }

    private static Mat ConvertToGray(Mat src)
    {
        if (src.Channels() == 1) return src.Clone();
        if (src.Channels() == 4) return src.CvtColor(ColorConversionCodes.BGRA2GRAY);
        return src.CvtColor(ColorConversionCodes.BGR2GRAY);
    }

    private static Mat ToUint8(Mat src)
    {
        if (src.Type() == MatType.CV_8UC1)
            return src.Clone();

        using var f = new Mat();
        src.ConvertTo(f, MatType.CV_32F);
        Cv2.MinMaxLoc(f, out double minVal, out double maxVal);
        if (maxVal - minVal < 1e-6)
            return new Mat(src.Size(), MatType.CV_8UC1, Scalar.Black);

        using var scaled = new Mat();
        Cv2.Subtract(f, minVal, scaled);
        Cv2.Divide(scaled, maxVal - minVal, scaled);
        Cv2.Multiply(scaled, 255.0, scaled);
        var norm = new Mat();
        scaled.ConvertTo(norm, MatType.CV_8UC1);
        return norm;
    }

    private static Rect ClampRect(Rect rect, OpenCvSharp.Size size)
    {
        int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 2));
        int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 2));
        int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
        int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);
        return new Rect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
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

    private static string MakeSafeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return value.Replace(' ', '_');
    }
}
