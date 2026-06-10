using RFGAN.SampleMapper.Models;
using DrawingRect = System.Drawing.Rectangle;
using CvRect = OpenCvSharp.Rect;
using CvSize = OpenCvSharp.Size;

namespace RFGAN.SampleMapper.Services;

public static class UnifiedPresetGeometryHelper
{
    public static SpecialRelativeRoi ConvertAbsoluteSpecialRoiToRelative(DrawingRect outerRoi, DrawingRect specialRoi, string name = "TSV", string type = "TSV")
    {
        if (outerRoi.Width <= 0 || outerRoi.Height <= 0)
            return new SpecialRelativeRoi { Name = name, Type = type, Enabled = false };

        return new SpecialRelativeRoi
        {
            Name = string.IsNullOrWhiteSpace(name) ? type : name.Trim(),
            Type = string.IsNullOrWhiteSpace(type) ? "Custom" : type.Trim(),
            RelativeX = Clamp01((specialRoi.X - outerRoi.X) / (double)outerRoi.Width),
            RelativeY = Clamp01((specialRoi.Y - outerRoi.Y) / (double)outerRoi.Height),
            RelativeWidth = Clamp01(specialRoi.Width / (double)outerRoi.Width),
            RelativeHeight = Clamp01(specialRoi.Height / (double)outerRoi.Height),
            Enabled = true
        };
    }

    public static SpecialRelativeRoi ConvertAbsoluteSpecialRoiToRelative(CvRect outerRoi, CvRect specialRoi, string name = "TSV", string type = "TSV")
        => ConvertAbsoluteSpecialRoiToRelative(ToDrawing(outerRoi), ToDrawing(specialRoi), name, type);

    public static DrawingRect ConvertRelativeSpecialRoiToAbsolute(DrawingRect outerRoi, SpecialRelativeRoi roi)
    {
        if (outerRoi.Width <= 0 || outerRoi.Height <= 0 || !roi.Enabled)
            return DrawingRect.Empty;

        int x = outerRoi.X + (int)Math.Round(roi.RelativeX * outerRoi.Width);
        int y = outerRoi.Y + (int)Math.Round(roi.RelativeY * outerRoi.Height);
        int w = Math.Max(1, (int)Math.Round(roi.RelativeWidth * outerRoi.Width));
        int h = Math.Max(1, (int)Math.Round(roi.RelativeHeight * outerRoi.Height));
        return new DrawingRect(x, y, w, h);
    }

    public static CvRect GetSpecialRoiAbsoluteRectangle(CvRect finalSampleRoi, SpecialRelativeRoi roi)
    {
        DrawingRect absolute = ConvertRelativeSpecialRoiToAbsolute(ToDrawing(finalSampleRoi), roi);
        return new CvRect(absolute.X, absolute.Y, absolute.Width, absolute.Height);
    }

    public static List<SpecialRelativeRoi> UpdateSpecialRoisWhenOuterRoiChanges(DrawingRect oldOuterRoi, DrawingRect newOuterRoi, IEnumerable<SpecialRelativeRoi> existingRelativeRois)
    {
        // Special ROIs are intentionally stored in normalized coordinates relative to the
        // outer sample ROI. Keeping the relative values unchanged is what makes the ROI
        // move and scale when the detected/final outer ROI changes.
        return existingRelativeRois.Select(r => r.Clone()).ToList();
    }

    public static SampleDetectionParameters BuildEffectiveDetectionParameters(UnifiedSampleDetectionPreset? preset)
    {
        var p = preset?.DetectionParameters?.Clone() ?? SampleDetectionParameters.CreateDefault();
        ApplyGeometryToDetectionParameters(p, preset?.Geometry);
        return p;
    }

    public static void ApplyGeometryToDetectionParameters(SampleDetectionParameters p, SampleGeometrySettings? geometry)
    {
        if (geometry is null)
            return;

        if (geometry.ExpectedWidth > 0)
            p.ExpectedWidth = geometry.ExpectedWidth;
        if (geometry.ExpectedHeight > 0)
            p.ExpectedHeight = geometry.ExpectedHeight;

        if (geometry.WidthTolerance > 0 && p.ExpectedWidth > 0)
            p.WidthTolerance = Math.Clamp(geometry.WidthTolerance / (double)Math.Max(1, p.ExpectedWidth), 0.001, 2.0);
        if (geometry.HeightTolerance > 0 && p.ExpectedHeight > 0)
            p.HeightTolerance = Math.Clamp(geometry.HeightTolerance / (double)Math.Max(1, p.ExpectedHeight), 0.001, 2.0);

        double aspect = geometry.ExpectedAspectRatio;
        if (aspect <= 0 && p.ExpectedWidth > 0 && p.ExpectedHeight > 0)
            aspect = p.ExpectedWidth / (double)p.ExpectedHeight;

        if (aspect > 0)
        {
            double tol = Math.Max(p.WidthTolerance, p.HeightTolerance);
            p.AspectRatioMin = Math.Max(0.01, aspect * (1.0 - Math.Min(0.95, tol * 1.5)));
            p.AspectRatioMax = Math.Max(p.AspectRatioMin + 0.01, aspect * (1.0 + Math.Min(2.0, tol * 1.5)));
        }
    }

    public static List<SpecialAbsoluteRoiResult> GetAbsoluteSpecialRois(CvRect finalSampleRoi, IEnumerable<SpecialRelativeRoi>? rois, CvSize imageSize)
    {
        var list = new List<SpecialAbsoluteRoiResult>();
        if (rois is null)
            return list;

        foreach (SpecialRelativeRoi roi in rois.Where(r => r.Enabled))
        {
            CvRect rect = ClampRect(GetSpecialRoiAbsoluteRectangle(finalSampleRoi, roi), imageSize);
            if (rect.Width <= 0 || rect.Height <= 0)
                continue;

            list.Add(new SpecialAbsoluteRoiResult { Name = roi.Name, Type = roi.Type, Rect = rect });
        }
        return list;
    }

    public static CvRect ClampRect(CvRect rect, CvSize size)
    {
        if (size.Width <= 0 || size.Height <= 0 || rect.Width <= 0 || rect.Height <= 0)
            return new CvRect();
        int x1 = Math.Clamp(rect.X, 0, Math.Max(0, size.Width - 1));
        int y1 = Math.Clamp(rect.Y, 0, Math.Max(0, size.Height - 1));
        int x2 = Math.Clamp(rect.Right, x1 + 1, size.Width);
        int y2 = Math.Clamp(rect.Bottom, y1 + 1, size.Height);
        return new CvRect(x1, y1, Math.Max(1, x2 - x1), Math.Max(1, y2 - y1));
    }

    private static DrawingRect ToDrawing(CvRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);
    private static double Clamp01(double v) => Math.Clamp(v, 0.0, 1.0);
}
