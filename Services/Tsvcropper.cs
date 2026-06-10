using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace RFGAN.SampleMapper.Services;

public class TsvResult
{
    public string TsvPath { get; set; } = string.Empty;
    public Rect SampleRect { get; set; }
    public Rect TsvRect { get; set; }
}

public class TsvCropper
{
    private SampleType _sampleType;
    private SamDetectionProfile _profile;
    private SamSampleDetector _detector;

    public bool SaveDebugOverlays { get; set; } = true;

    public TsvCropper(SampleType sampleType = SampleType.RfGanWithTsv)
    {
        _sampleType = sampleType;
        _profile = SamProfiles.Get(sampleType);
        _detector = new SamSampleDetector(_profile);
    }

    public void SetSampleType(SampleType sampleType)
    {
        _sampleType = sampleType;
        _profile = SamProfiles.Get(sampleType);
        _detector = new SamSampleDetector(_profile);

        LoggerHelper.Information("TSV CROPPER: Sample type switched to {SampleType} with profile {Profile}",
            sampleType, _profile.Name);
    }

    public SamDetectionResult GetDetection(string rawPath, string? debugOutputDir = null, string? debugBaseName = null)
    {
        using var orig = Cv2.ImRead(rawPath, ImreadModes.Unchanged);
        if (orig.Empty())
        {
            return new SamDetectionResult
            {
                Success = false,
                FailureReason = $"Could not read image: {rawPath}",
                SampleType = _sampleType,
                ProfileName = _profile.Name
            };
        }

        using var gray = ConvertToGray(orig);

        var result = _detector.Detect(gray, debugOutputDir, debugBaseName ?? Path.GetFileNameWithoutExtension(rawPath));
        result.SampleType = _sampleType;
        result.ProfileName = _profile.Name;
        SamDetectionDiagnostics classicalDiagnostics = result.Diagnostics;

        if (!result.Success && SampleFallbackPrototypeModel.TryDetect(rawPath, _profile, out Rect fallbackRect, out double fallbackScore, out string modelInfo))
        {
            LoggerHelper.Warning(
                "TSV CROPPER: Classical detector failed; ML/template fallback accepted. Rect={X},{Y},{W},{H}, Score={Score:F3}, Info={Info}",
                fallbackRect.X, fallbackRect.Y, fallbackRect.Width, fallbackRect.Height, fallbackScore, modelInfo);

            result = new SamDetectionResult
            {
                Success = true,
                SampleRect = fallbackRect,
                SamplePolygon = RectToPolygon(fallbackRect),
                SampleMaskAreaPixels = Math.Max(1, fallbackRect.Width * fallbackRect.Height),
                Confidence = fallbackScore,
                ConfidenceLevel = fallbackScore >= 0.45 ? "ML-Fallback" : "Low",
                UsedFallbackDetector = true,
                ProfileName = _profile.Name,
                SampleType = _sampleType,
                Warnings = new List<string>
                {
                    "Classical CV detector failed; trained fallback model supplied the sample rectangle.",
                    modelInfo,
                    "Manual review is recommended before using this result for final reporting."
                },
                Diagnostics = classicalDiagnostics
            };

            result.Diagnostics.Steps.Add(new SamDetectionStep
            {
                Index = result.Diagnostics.Steps.Count == 0 ? 1 : result.Diagnostics.Steps.Max(s => s.Index) + 1,
                Name = "Prototype/template fallback",
                Description = modelInfo,
                Candidates = new List<SamDetectionCandidateSnapshot>
                {
                    new()
                    {
                        CandidateId = "M001",
                        Rank = 1,
                        Source = "Template/prototype fallback",
                        Status = "Final fallback",
                        Score = fallbackScore,
                        Rect = fallbackRect,
                        Polygon = RectToPolygon(fallbackRect),
                        Metrics = new Dictionary<string, double>
                        {
                            ["area_fraction"] = Math.Max(1.0, fallbackRect.Width * fallbackRect.Height) / Math.Max(1.0, gray.Cols * gray.Rows)
                        },
                        Notes = modelInfo
                    }
                }
            });

            if (!string.IsNullOrWhiteSpace(debugOutputDir))
                SaveFallbackDebugOverlay(gray, fallbackRect, debugOutputDir, debugBaseName ?? Path.GetFileNameWithoutExtension(rawPath), modelInfo);
        }

        if (!result.Success)
            return result;

        if (_sampleType == SampleType.RfGanWithTsv && _profile.HasTsv)
        {
            Rect tsvRect = DeriveTsvRectFromSample(result.SampleRect, gray.Size());
            result.TsvRect = tsvRect;

            LoggerHelper.Information("TSV CROPPER: RFGaN TSV rect derived. Sample={SX},{SY},{SW},{SH}, TSV={TX},{TY},{TW},{TH}",
                result.SampleRect.X, result.SampleRect.Y, result.SampleRect.Width, result.SampleRect.Height,
                tsvRect.X, tsvRect.Y, tsvRect.Width, tsvRect.Height);

            if (SaveDebugOverlays && !string.IsNullOrWhiteSpace(debugOutputDir))
            {
                using var img8 = ToUint8(gray);
                using var vis = img8.CvtColor(ColorConversionCodes.GRAY2BGR);
                Cv2.Rectangle(vis, result.SampleRect, new Scalar(0, 255, 0), 2);

                if (result.SamplePolygon.Length >= 3)
                    Cv2.Polylines(vis, new[] { result.SamplePolygon }, true, new Scalar(255, 0, 255), 2, LineTypes.AntiAlias);

                Cv2.Rectangle(vis, tsvRect, new Scalar(0, 0, 255), 3);
                Directory.CreateDirectory(debugOutputDir);
                vis.SaveImage(Path.Combine(debugOutputDir, $"{debugBaseName}_05_sample_plus_tsv.png"));
            }
        }

        return result;
    }

    public (Rect sampleRect, Rect tsvRect) GetSampleAndTsvRects(string rawPath, string? debugOutputDir = null, string? debugBaseName = null)
    {
        var result = GetDetection(rawPath, debugOutputDir, debugBaseName);

        if (!result.Success)
            throw new InvalidOperationException(result.FailureReason);

        return (result.SampleRect, result.TsvRect ?? new Rect());
    }

    public TsvResult Process(string rawPath, string tsvOutputPath, string? debugOverlayPath = null)
    {
        if (_sampleType != SampleType.RfGanWithTsv)
            throw new InvalidOperationException("TSV cropping is only available for RFGaN mode.");

        var detection = GetDetection(rawPath,
            debugOutputDir: debugOverlayPath is null ? null : Path.GetDirectoryName(debugOverlayPath),
            debugBaseName: Path.GetFileNameWithoutExtension(debugOverlayPath ?? rawPath));

        if (!detection.Success || detection.TsvRect is null)
            throw new InvalidOperationException(detection.FailureReason);

        using var orig = Cv2.ImRead(rawPath, ImreadModes.Unchanged);
        using var gray = ConvertToGray(orig);
        using var tsvView = new Mat(gray, detection.TsvRect.Value);
        using var tsvCopy = tsvView.Clone();

        Directory.CreateDirectory(Path.GetDirectoryName(tsvOutputPath)!);
        tsvCopy.SaveImage(tsvOutputPath);

        if (SaveDebugOverlays && debugOverlayPath != null)
        {
            using var vis = gray.CvtColor(ColorConversionCodes.GRAY2BGR);
            vis.Rectangle(detection.SampleRect, new Scalar(0, 255, 0), 2);

            if (detection.SamplePolygon.Length >= 3)
                Cv2.Polylines(vis, new[] { detection.SamplePolygon }, true, new Scalar(255, 0, 255), 2, LineTypes.AntiAlias);

            vis.Rectangle(detection.TsvRect.Value, new Scalar(0, 0, 255), 3);
            Directory.CreateDirectory(Path.GetDirectoryName(debugOverlayPath)!);
            vis.SaveImage(debugOverlayPath);
        }

        return new TsvResult
        {
            TsvPath = tsvOutputPath,
            SampleRect = detection.SampleRect,
            TsvRect = detection.TsvRect.Value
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

    private static void SaveFallbackDebugOverlay(Mat gray, Rect fallbackRect, string debugOutputDir, string baseName, string modelInfo)
    {
        try
        {
            using var img8 = ToUint8(gray);
            using var vis = img8.CvtColor(ColorConversionCodes.GRAY2BGR);
            Cv2.Rectangle(vis, fallbackRect, new Scalar(0, 165, 255), 3);
            Cv2.PutText(
                vis,
                "ML/template fallback",
                new OpenCvSharp.Point(Math.Max(4, fallbackRect.X), Math.Max(20, fallbackRect.Y - 8)),
                HersheyFonts.HersheySimplex,
                0.45,
                new Scalar(0, 165, 255),
                1,
                LineTypes.AntiAlias);

            Directory.CreateDirectory(debugOutputDir);
            vis.SaveImage(Path.Combine(debugOutputDir, $"{baseName}_06_ml_fallback.png"));
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("TSV CROPPER: Could not save fallback debug overlay. Error={Error}", ex.Message);
        }
    }

    private Rect DeriveTsvRectFromSample(Rect sampleRect, OpenCvSharp.Size imageSize)
    {
        int tx1 = sampleRect.X + (int)Math.Round(_profile.TsvFracX1 * sampleRect.Width);
        int tx2 = sampleRect.X + (int)Math.Round(_profile.TsvFracX2 * sampleRect.Width);
        int ty1 = sampleRect.Y + (int)Math.Round(_profile.TsvFracY1 * sampleRect.Height);
        int ty2 = sampleRect.Y + (int)Math.Round(_profile.TsvFracY2 * sampleRect.Height);

        Rect r = new Rect(tx1, ty1, Math.Max(1, tx2 - tx1), Math.Max(1, ty2 - ty1));
        return ClampRect(r, imageSize.Width, imageSize.Height);
    }

    private static Rect ClampRect(Rect r, int width, int height)
    {
        int x1 = Math.Max(0, r.X);
        int y1 = Math.Max(0, r.Y);
        int x2 = Math.Min(width, r.Right);
        int y2 = Math.Min(height, r.Bottom);

        if (x2 <= x1 + 1 || y2 <= y1 + 1)
            return new Rect(0, 0, width, height);

        return new Rect(x1, y1, x2 - x1, y2 - y1);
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
            return Mat.Zeros(src.Size(), MatType.CV_8UC1);

        using var scaled = new Mat();
        Cv2.Subtract(f, minVal, scaled);
        Cv2.Divide(scaled, maxVal - minVal, scaled);
        Cv2.Multiply(scaled, 255.0, scaled);

        using var norm = new Mat();
        scaled.ConvertTo(norm, MatType.CV_8UC1);

        return norm.Clone();
    }

    public static (int X, int Y)? ParseXyFromFilename(string filename)
    {
        var m = Regex.Match(filename, @"X\s*(\d+)\s*[\s_]*Y\s*(\d+)", RegexOptions.IgnoreCase);
        if (m.Success) return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));

        m = Regex.Match(filename, @"X(\d+)[\s_]*Y(\d+)", RegexOptions.IgnoreCase);
        if (m.Success) return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));

        return null;
    }
}