using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CvPoint = OpenCvSharp.Point;
using CvRect = OpenCvSharp.Rect;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class DelamAnalysisOverlayPreviewForm : Form
{
    private readonly string _projectRoot;
    private readonly DelamAnalysisResult _result;
    private Bitmap? _previewBitmap;

    public DelamAnalysisOverlayPreviewForm(string projectRoot, DelamAnalysisResult result)
    {
        _projectRoot = projectRoot ?? string.Empty;
        _result = result ?? throw new ArgumentNullException(nameof(result));
        InitializeComponent();
        Load += (_, _) => LoadPreview();
        FormClosed += (_, _) => DisposePreviewBitmap();
    }

    private void LoadPreview()
    {
        try
        {
            LoggerHelper.Information("DELAM OVERLAY PREVIEW: Rendering preview for {Position}. Method={Method}",
                _result.Position, _result.MethodLabel);

            if (string.IsNullOrWhiteSpace(_result.RawImagePath) || !File.Exists(_result.RawImagePath))
                throw new FileNotFoundException("Raw image is missing for the selected sample.", _result.RawImagePath);

            _previewBitmap = RenderOverlayPreview(_result);
            picturePreview.Image = _previewBitmap;
            lblTitle.Text = $"{_result.Position} — {(_result.FinalFailed ? "FAIL" : "PASS")}{(_result.HasManualDecision ? " — Manual Selection" : string.Empty)}";
            lblSubtitle.Text = _result.Method == DelamAnalysisMethod.ColorRange
                ? "Red overlay = saved project color-range match. Cyan/green = sample ROI. Magenta = TSV ROI."
                : "Red overlay = delamination mask pixels. Cyan/green = sample ROI. Magenta = TSV ROI.";
            txtDetails.Text = BuildDetailsText(_result);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "DELAM OVERLAY PREVIEW: Failed to render preview for {Position}", _result.Position);
            txtDetails.Text = "Preview failed:\r\n" + ex.Message;
            MessageBox.Show(this, "Could not render the overlay preview:\r\n" + ex.Message, "Preview error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Bitmap RenderOverlayPreview(DelamAnalysisResult result)
    {
        using Bitmap raw = LoadBitmapUnlocked(result.RawImagePath);

        if (result.Method == DelamAnalysisMethod.ColorRange)
            return RenderColorRangePreview(raw, result);

        return RenderMaskPreview(raw, result);
    }

    private Bitmap RenderMaskPreview(Bitmap raw, DelamAnalysisResult result)
    {
        Bitmap preview = new Bitmap(raw.Width, raw.Height, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(preview);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawImage(raw, 0, 0, raw.Width, raw.Height);

        if (!string.IsNullOrWhiteSpace(result.MaskImagePath) && File.Exists(result.MaskImagePath))
        {
            using Bitmap mask = LoadBitmapUnlocked(result.MaskImagePath);
            if (mask.Width == raw.Width && mask.Height == raw.Height)
                DrawMaskOverlay(g, mask, 20);
            else
                LoggerHelper.Warning("DELAM OVERLAY PREVIEW: Mask size mismatch for {Position}. Raw={RawW}x{RawH}, Mask={MaskW}x{MaskH}",
                    result.Position, raw.Width, raw.Height, mask.Width, mask.Height);
        }
        else
        {
            LoggerHelper.Warning("DELAM OVERLAY PREVIEW: No mask image available for mask preview. Position={Position}", result.Position);
        }

        DrawRoiOutlines(g, result);
        DrawStatsBox(g, result, raw.Width);
        return preview;
    }

    private Bitmap RenderColorRangePreview(Bitmap raw, DelamAnalysisResult result)
    {
        var settings = ProjectColorSettingsStore.Load(_projectRoot);
        if (settings is null || !settings.HasPickedColor)
        {
            Bitmap fallback = new Bitmap(raw.Width, raw.Height, PixelFormat.Format24bppRgb);
            using Graphics g = Graphics.FromImage(fallback);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
            DrawRoiOutlines(g, result);
            DrawStatsBox(g, result, raw.Width, "Saved project color range is missing; showing ROI only.");
            return fallback;
        }

        settings.RoiMode = ColorQuantificationRoiMode.DetectedSample;
        SamDetectionResult detection = BuildDetectionFromStoredResult(result, raw.Width, raw.Height);
        var colorResult = ColorDelamQuantifier.Analyze(raw, settings, detection, result.Position);
        if (!colorResult.Success)
        {
            Bitmap fallback = new Bitmap(raw.Width, raw.Height, PixelFormat.Format24bppRgb);
            using Graphics g = Graphics.FromImage(fallback);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
            DrawRoiOutlines(g, result);
            DrawStatsBox(g, result, raw.Width, "Color preview calculation failed: " + colorResult.FailureReason);
            return fallback;
        }

        return ColorDelamQuantifier.CreateAnnotatedPreview(raw, settings, detection, colorResult);
    }

    private static void DrawMaskOverlay(Graphics g, Bitmap mask, byte threshold)
    {
        using Bitmap overlay = new Bitmap(mask.Width, mask.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < mask.Height; y++)
        {
            for (int x = 0; x < mask.Width; x++)
            {
                Color c = mask.GetPixel(x, y);
                if (IsMaskPixelDelamination(c, threshold))
                    overlay.SetPixel(x, y, Color.FromArgb(130, 255, 0, 0));
            }
        }

        g.DrawImage(overlay, 0, 0);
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

    private static void DrawRoiOutlines(Graphics g, DelamAnalysisResult result)
    {
        using Pen samplePen = new(result.RoiSource.Contains("Manual", StringComparison.OrdinalIgnoreCase)
            ? Color.DeepSkyBlue
            : Color.Lime, 2.5f);
        using Pen tsvPen = new(Color.Magenta, 2f) { DashStyle = DashStyle.Dot };

        if (result.SampleRect.Width > 1 && result.SampleRect.Height > 1)
            g.DrawRectangle(samplePen, result.SampleRect);

        if (result.TsvRect.Width > 1 && result.TsvRect.Height > 1)
            g.DrawRectangle(tsvPen, result.TsvRect);
    }

    private static void DrawStatsBox(Graphics g, DelamAnalysisResult result, int imageWidth, string? extraLine = null)
    {
        string text =
            $"{result.Position}\n" +
            $"Method: {result.MethodLabel}\n" +
            $"ROI: {result.RoiSource}\n" +
            $"Whole delam: {result.WholeDelamPercent:F2}%\n" +
            $"TSV delam: {result.TsvDelamPercent:F2}%\n" +
            $"Auto: {result.AutoDecisionText}\n" +
            $"Final: {result.FinalDecisionText}{(result.HasManualDecision ? " — Manual Selection" : string.Empty)}" +
            (string.IsNullOrWhiteSpace(extraLine) ? string.Empty : "\n" + extraLine);

        using Font font = new("Segoe UI", 10f, FontStyle.Bold);
        SizeF textSize = g.MeasureString(text, font, 360);
        int boxW = Math.Min(imageWidth - 20, Math.Max(290, (int)Math.Ceiling(textSize.Width) + 22));
        int boxH = (int)Math.Ceiling(textSize.Height) + 22;
        Rectangle box = new(10, 10, boxW, boxH);

        using Brush bg = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
        using Pen border = new(result.FinalFailed ? Color.Red : Color.Lime, 2f);
        using Brush fg = new SolidBrush(Color.White);
        g.FillRectangle(bg, box);
        g.DrawRectangle(border, box);
        g.DrawString(text, font, fg, new RectangleF(box.Left + 10, box.Top + 10, box.Width - 20, box.Height - 20));
    }

    private static SamDetectionResult BuildDetectionFromStoredResult(DelamAnalysisResult result, int imageWidth, int imageHeight)
    {
        Rectangle sample = ClampRect(result.SampleRect, imageWidth, imageHeight);
        Rectangle tsv = ClampRect(result.TsvRect, imageWidth, imageHeight);
        CvPoint[] polygon = sample.Width > 1 && sample.Height > 1
            ? new[]
            {
                new CvPoint(sample.Left, sample.Top),
                new CvPoint(sample.Right, sample.Top),
                new CvPoint(sample.Right, sample.Bottom),
                new CvPoint(sample.Left, sample.Bottom)
            }
            : Array.Empty<CvPoint>();

        return new SamDetectionResult
        {
            Success = sample.Width > 1 && sample.Height > 1,
            SampleRect = new CvRect(sample.X, sample.Y, sample.Width, sample.Height),
            TsvRect = tsv.Width > 1 && tsv.Height > 1 ? new CvRect(tsv.X, tsv.Y, tsv.Width, tsv.Height) : null,
            SamplePolygon = polygon,
            SampleMaskAreaPixels = sample.Width * sample.Height,
            Confidence = 0,
            ConfidenceLevel = result.RoiSource,
            Warnings = result.Warnings?.ToList() ?? new System.Collections.Generic.List<string>()
        };
    }

    private static Rectangle ClampRect(Rectangle rect, int width, int height)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || width <= 0 || height <= 0)
            return Rectangle.Empty;

        int x1 = Math.Clamp(Math.Min(rect.Left, rect.Right), 0, Math.Max(0, width - 1));
        int y1 = Math.Clamp(Math.Min(rect.Top, rect.Bottom), 0, Math.Max(0, height - 1));
        int x2 = Math.Clamp(Math.Max(rect.Left, rect.Right), x1 + 1, width);
        int y2 = Math.Clamp(Math.Max(rect.Top, rect.Bottom), y1 + 1, height);
        return Rectangle.FromLTRB(x1, y1, x2, y2);
    }

    private static Bitmap LoadBitmapUnlocked(string path)
    {
        using FileStream fs = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using Image loaded = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
        Bitmap clone = new(loaded.Width, loaded.Height, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(clone);
        g.DrawImage(loaded, 0, 0, loaded.Width, loaded.Height);
        return clone;
    }

    private string BuildDetailsText(DelamAnalysisResult result)
    {
        return
            $"Sample: {result.Position}\r\n" +
            $"Method: {result.MethodLabel}\r\n" +
            $"ROI source: {result.RoiSource}\r\n" +
            $"Raw image: {Path.GetFileName(result.RawImagePath)}\r\n" +
            $"Mask image: {(string.IsNullOrWhiteSpace(result.MaskImagePath) ? "N/A" : Path.GetFileName(result.MaskImagePath))}\r\n\r\n" +
            $"Whole delam: {result.WholeDelamPercent:0.##}%\r\n" +
            $"TSV delam: {result.TsvDelamPercent:0.##}%\r\n" +
            $"Whole pixels: {result.WholeDelamPixels:N0} / {result.SampleAreaPixels:N0}\r\n" +
            $"TSV pixels: {result.TsvDelamPixels:N0} / {result.TsvAreaPixels:N0}\r\n\r\n" +
            $"Auto result: {result.AutoDecisionText}\r\n" +
            $"Auto reason: {result.AutoDecisionReason}\r\n" +
            $"Final result: {result.FinalDecisionText}{(result.HasManualDecision ? " — Manual Selection" : string.Empty)}\r\n\r\n" +
            $"Color rule: {(string.IsNullOrWhiteSpace(result.ColorRuleDescription) ? "N/A" : result.ColorRuleDescription)}\r\n\r\n" +
            $"Warnings:\r\n- " + string.Join("\r\n- ", result.Warnings.DefaultIfEmpty("None"));
    }

    private void DisposePreviewBitmap()
    {
        picturePreview.Image = null;
        _previewBitmap?.Dispose();
        _previewBitmap = null;
    }
}
