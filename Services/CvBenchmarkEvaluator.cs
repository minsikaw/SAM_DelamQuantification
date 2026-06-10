using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RFGAN.SampleMapper.Services;

public sealed class CvBenchmarkReference
{
    public string Name { get; set; } = "Reference polygon";
    public string Source { get; set; } = "Manual polygon";
    public OpenCvSharp.Point[] Polygon { get; set; } = Array.Empty<OpenCvSharp.Point>();
    public Rect BoundingRect { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public double AreaPixels { get; set; }
    public double AreaFraction { get; set; }
    public double AspectRatio { get; set; }
    public OpenCvSharp.Point2d Center { get; set; }

    public bool IsValid => Polygon.Length >= 3 && ImageWidth > 0 && ImageHeight > 0 && AreaPixels > 0;
}

public sealed class CvBenchmarkScoreRow
{
    public int Step { get; set; }
    public string Stage { get; set; } = string.Empty;
    public string CandidateId { get; set; } = string.Empty;
    public int Rank { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public double NormalizedScore { get; set; }
    public double IouScore { get; set; }
    public double SizeScore { get; set; }
    public double AspectScore { get; set; }
    public double CenterScore { get; set; }
    public double CandidateAreaFraction { get; set; }
    public double ReferenceAreaFraction { get; set; }
    public string Rect { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

public static class CvBenchmarkEvaluator
{
    public static CvBenchmarkReference FromPreset(SamplePreset preset, int imageWidth, int imageHeight)
    {
        int x = ClampToInt(Math.Round(preset.NormLeft * imageWidth), 0, Math.Max(0, imageWidth - 1));
        int y = ClampToInt(Math.Round(preset.NormTop * imageHeight), 0, Math.Max(0, imageHeight - 1));
        int w = ClampToInt(Math.Round(preset.NormWidth * imageWidth), 1, Math.Max(1, imageWidth - x));
        int h = ClampToInt(Math.Round(preset.NormHeight * imageHeight), 1, Math.Max(1, imageHeight - y));
        var rect = new Rect(x, y, w, h);
        return FromPolygon(RectToPolygon(rect), imageWidth, imageHeight, preset.Name, "Preset rectangle");
    }

    public static CvBenchmarkReference FromPolygon(IEnumerable<OpenCvSharp.Point> polygon, int imageWidth, int imageHeight, string name, string source)
    {
        OpenCvSharp.Point[] pts = polygon
            .Select(p => new OpenCvSharp.Point(
                Math.Clamp(p.X, 0, Math.Max(0, imageWidth - 1)),
                Math.Clamp(p.Y, 0, Math.Max(0, imageHeight - 1))))
            .ToArray();

        if (pts.Length < 3)
        {
            return new CvBenchmarkReference
            {
                Name = name,
                Source = source,
                ImageWidth = imageWidth,
                ImageHeight = imageHeight
            };
        }

        Rect rect = Cv2.BoundingRect(pts);
        double area = Math.Abs(Cv2.ContourArea(pts));
        if (area <= 0)
            area = Math.Max(1, rect.Width * rect.Height);

        double aspect = Math.Max(
            rect.Width / (double)Math.Max(1, rect.Height),
            rect.Height / (double)Math.Max(1, rect.Width));

        var center = new OpenCvSharp.Point2d(rect.X + rect.Width / 2.0, rect.Y + rect.Height / 2.0);
        double imageArea = Math.Max(1.0, imageWidth * imageHeight);

        return new CvBenchmarkReference
        {
            Name = name,
            Source = source,
            Polygon = pts,
            BoundingRect = rect,
            ImageWidth = imageWidth,
            ImageHeight = imageHeight,
            AreaPixels = area,
            AreaFraction = area / imageArea,
            AspectRatio = aspect,
            Center = center
        };
    }

    public static SamplePreset ToTemporaryPreset(CvBenchmarkReference reference, SampleType sampleType)
    {
        Rect r = reference.BoundingRect;
        return new SamplePreset
        {
            Id = "__CV_TEST_REFERENCE__",
            Name = reference.Name,
            SampleType = sampleType,
            NormLeft = r.X / (double)Math.Max(1, reference.ImageWidth),
            NormTop = r.Y / (double)Math.Max(1, reference.ImageHeight),
            NormWidth = r.Width / (double)Math.Max(1, reference.ImageWidth),
            NormHeight = r.Height / (double)Math.Max(1, reference.ImageHeight),
            ReferenceImagePath = reference.Source
        };
    }

    public static List<CvBenchmarkScoreRow> Evaluate(SamDetectionDiagnostics diagnostics, CvBenchmarkReference reference)
    {
        var rows = new List<CvBenchmarkScoreRow>();
        if (!reference.IsValid)
            return rows;

        foreach (SamDetectionStep step in diagnostics.Steps.OrderBy(s => s.Index))
        {
            foreach (SamDetectionCandidateSnapshot candidate in step.Candidates.OrderBy(c => c.Rank))
            {
                OpenCvSharp.Point[] polygon = candidate.Polygon.Length >= 3
                    ? candidate.Polygon
                    : RectToPolygon(candidate.Rect);

                var metrics = ScoreCandidate(reference, polygon, candidate.Rect);
                rows.Add(new CvBenchmarkScoreRow
                {
                    Step = step.Index,
                    Stage = step.Name,
                    CandidateId = candidate.CandidateId,
                    Rank = candidate.Rank,
                    Status = candidate.Status,
                    Source = candidate.Source,
                    NormalizedScore = metrics.NormalizedScore,
                    IouScore = metrics.IouScore,
                    SizeScore = metrics.SizeScore,
                    AspectScore = metrics.AspectScore,
                    CenterScore = metrics.CenterScore,
                    CandidateAreaFraction = metrics.CandidateAreaFraction,
                    ReferenceAreaFraction = reference.AreaFraction,
                    Rect = $"{candidate.Rect.X},{candidate.Rect.Y},{candidate.Rect.Width},{candidate.Rect.Height}",
                    Notes = candidate.Notes
                });
            }
        }

        return rows;
    }

    private static (double NormalizedScore, double IouScore, double SizeScore, double AspectScore, double CenterScore, double CandidateAreaFraction) ScoreCandidate(
        CvBenchmarkReference reference,
        OpenCvSharp.Point[] candidatePolygon,
        Rect candidateRect)
    {
        double candidateArea = Math.Abs(Cv2.ContourArea(candidatePolygon));
        if (candidateArea <= 0)
            candidateArea = Math.Max(1, candidateRect.Width * candidateRect.Height);

        double imageArea = Math.Max(1.0, reference.ImageWidth * reference.ImageHeight);
        double candidateAreaFraction = candidateArea / imageArea;

        double iou = ComputePolygonIou(reference, candidatePolygon);
        double size = SimilarityRatio(candidateArea, reference.AreaPixels);

        double candAspect = Math.Max(
            candidateRect.Width / (double)Math.Max(1, candidateRect.Height),
            candidateRect.Height / (double)Math.Max(1, candidateRect.Width));
        double aspect = LogRatioSimilarity(candAspect, reference.AspectRatio);

        double cx = candidateRect.X + candidateRect.Width / 2.0;
        double cy = candidateRect.Y + candidateRect.Height / 2.0;
        double dx = cx - reference.Center.X;
        double dy = cy - reference.Center.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double diag = Math.Sqrt(reference.ImageWidth * reference.ImageWidth + reference.ImageHeight * reference.ImageHeight);
        double center = 1.0 - Math.Clamp(dist / Math.Max(1.0, diag * 0.35), 0.0, 1.0);

        // 0-100, higher is better. IoU dominates because it measures overlap, while
        // area/aspect/center stabilize the score when only rectangles are available.
        double normalized = 100.0 * (
            0.52 * iou +
            0.18 * size +
            0.15 * aspect +
            0.15 * center);

        return (Math.Clamp(normalized, 0.0, 100.0), iou * 100.0, size * 100.0, aspect * 100.0, center * 100.0, candidateAreaFraction);
    }

    private static double ComputePolygonIou(CvBenchmarkReference reference, OpenCvSharp.Point[] candidatePolygon)
    {
        using var refMask = new Mat(new OpenCvSharp.Size(reference.ImageWidth, reference.ImageHeight), MatType.CV_8UC1, Scalar.Black);
        using var candMask = new Mat(new OpenCvSharp.Size(reference.ImageWidth, reference.ImageHeight), MatType.CV_8UC1, Scalar.Black);
        using var intersection = new Mat();
        using var union = new Mat();

        Cv2.FillPoly(refMask, new[] { reference.Polygon }, Scalar.White);
        Cv2.FillPoly(candMask, new[] { candidatePolygon }, Scalar.White);
        Cv2.BitwiseAnd(refMask, candMask, intersection);
        Cv2.BitwiseOr(refMask, candMask, union);

        double interCount = Cv2.CountNonZero(intersection);
        double unionCount = Cv2.CountNonZero(union);
        if (unionCount <= 0)
            return 0.0;
        return Math.Clamp(interCount / unionCount, 0.0, 1.0);
    }

    private static double SimilarityRatio(double a, double b)
    {
        a = Math.Max(1.0, a);
        b = Math.Max(1.0, b);
        return Math.Clamp(Math.Min(a, b) / Math.Max(a, b), 0.0, 1.0);
    }

    private static double LogRatioSimilarity(double a, double b)
    {
        a = Math.Max(1e-6, a);
        b = Math.Max(1e-6, b);
        double error = Math.Abs(Math.Log(a / b));
        return Math.Clamp(1.0 - error / Math.Log(3.0), 0.0, 1.0);
    }

    public static OpenCvSharp.Point[] RectToPolygon(Rect rect) => new[]
    {
        new OpenCvSharp.Point(rect.X, rect.Y),
        new OpenCvSharp.Point(rect.Right, rect.Y),
        new OpenCvSharp.Point(rect.Right, rect.Bottom),
        new OpenCvSharp.Point(rect.X, rect.Bottom)
    };

    private static int ClampToInt(double value, int min, int max)
    {
        if (max < min)
            max = min;
        return Math.Clamp((int)value, min, max);
    }
}
