using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using System;
using DrawingSize = System.Drawing.Size;
using DrawingRect = System.Drawing.Rectangle;
using System.Linq;
using CvRect = OpenCvSharp.Rect;

namespace RFGAN.SampleMapper.Services;

public static class SampleRoiUtility
{
    public static DrawingRect ToDrawingRect(CvRect r) => new(r.X, r.Y, r.Width, r.Height);

    public static CvRect ToCvRect(DrawingRect r) => new(r.X, r.Y, r.Width, r.Height);

    public static DrawingRect Clamp(DrawingRect rect, int width, int height)
    {
        int x1 = Math.Clamp(Math.Min(rect.Left, rect.Right), 0, Math.Max(0, width - 1));
        int y1 = Math.Clamp(Math.Min(rect.Top, rect.Bottom), 0, Math.Max(0, height - 1));
        int x2 = Math.Clamp(Math.Max(rect.Left, rect.Right), x1 + 1, Math.Max(1, width));
        int y2 = Math.Clamp(Math.Max(rect.Top, rect.Bottom), y1 + 1, Math.Max(1, height));
        return DrawingRect.FromLTRB(x1, y1, x2, y2);
    }

    public static DrawingRect DeriveTsvRect(DrawingRect sampleRect, SampleType sampleType, DrawingSize imageSize)
    {
        var profile = SamProfiles.Get(sampleType);
        if (!profile.HasTsv || sampleRect.Width <= 1 || sampleRect.Height <= 1)
            return DrawingRect.Empty;

        int tx1 = sampleRect.X + (int)Math.Round(profile.TsvFracX1 * sampleRect.Width);
        int tx2 = sampleRect.X + (int)Math.Round(profile.TsvFracX2 * sampleRect.Width);
        int ty1 = sampleRect.Y + (int)Math.Round(profile.TsvFracY1 * sampleRect.Height);
        int ty2 = sampleRect.Y + (int)Math.Round(profile.TsvFracY2 * sampleRect.Height);
        return Clamp(DrawingRect.FromLTRB(tx1, ty1, tx2, ty2), imageSize.Width, imageSize.Height);
    }

    public static OpenCvSharp.Point[] RectToPolygon(DrawingRect r)
    {
        return new[]
        {
            new OpenCvSharp.Point(r.Left, r.Top),
            new OpenCvSharp.Point(Math.Max(r.Left, r.Right - 1), r.Top),
            new OpenCvSharp.Point(Math.Max(r.Left, r.Right - 1), Math.Max(r.Top, r.Bottom - 1)),
            new OpenCvSharp.Point(r.Left, Math.Max(r.Top, r.Bottom - 1))
        };
    }

    public static SamDetectionResult ApplyCorrection(
        SamDetectionResult autoDetection,
        SampleRoiCorrection? correction,
        SampleType sampleType,
        DrawingSize imageSize)
    {
        if (autoDetection is null || correction is null || !correction.ManualAdjusted || !correction.HasActiveRect)
            return autoDetection;

        DrawingRect active = Clamp(correction.ActiveRect, imageSize.Width, imageSize.Height);
        DrawingRect tsv = correction.RecalculatedTsvRect.Width > 1 && correction.RecalculatedTsvRect.Height > 1
            ? Clamp(correction.RecalculatedTsvRect, imageSize.Width, imageSize.Height)
            : DeriveTsvRect(active, sampleType, imageSize);

        var adjusted = new SamDetectionResult
        {
            Success = true,
            SampleRect = ToCvRect(active),
            TsvRect = tsv.Width > 1 && tsv.Height > 1 ? ToCvRect(tsv) : null,
            SamplePolygon = RectToPolygon(active),
            SampleMaskAreaPixels = Math.Max(0, active.Width * active.Height),
            Confidence = autoDetection.Confidence,
            ConfidenceLevel = autoDetection.ConfidenceLevel,
            Warnings = autoDetection.Warnings?.ToList() ?? new System.Collections.Generic.List<string>(),
            UsedFallbackDetector = autoDetection.UsedFallbackDetector,
            FailureReason = autoDetection.FailureReason,
            SampleType = sampleType,
            ProfileName = autoDetection.ProfileName,
            Diagnostics = autoDetection.Diagnostics
        };

        adjusted.Warnings.Insert(0, "Sample ROI was manually overridden and replaces the automatic detector output.");

        return adjusted;
    }
}
