using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectionCardControl : UserControl
{
    private static readonly Color UiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color UiCardSelected = Color.FromArgb(39, 52, 71);
    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiSuccess = Color.FromArgb(34, 197, 94);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);
    private static readonly Color UiDanger = Color.FromArgb(239, 68, 68);
    private static readonly Color UiInfo = Color.FromArgb(34, 211, 238);

    private SampleEntry? _sample;
    private CompositeRenderResult? _result;
    private bool _selected;

    public event EventHandler<SampleEntry>? SampleSelected;
    public event EventHandler<SampleEntry>? ReviewRequested;

    public SampleEntry? Sample => _sample;

    public bool IsSelectedCard
    {
        get => _selected;
        set
        {
            _selected = value;
            BackColor = value ? UiCardSelected : UiCard;
            Invalidate();
        }
    }

    public SampleDetectionCardControl()
    {
        InitializeComponent();
        btnReviewRoi.Click += (_, _) => RaiseReviewRequested();
        WireClickEvents(this);
        DoubleClick += (_, _) => RaiseReviewRequested();
    }

    public void SetData(SampleEntry sample, SampleRoiCorrection? correction, CompositeRenderResult? result, RoiConfidenceBreakdown? confidence = null, bool selectedForOutput = false)
    {
        _sample = sample;
        _result = result;
        lblPosition.Text = string.IsNullOrWhiteSpace(sample.Position) ? "Unknown" : sample.Position;

        bool hasRaw = !string.IsNullOrWhiteSpace(sample.RawPath) && File.Exists(sample.RawPath);
        bool manual = RoiReviewPolicy.HasManualOverride(correction);
        bool failed = result?.DetectionFailed == true || (!hasRaw && result is null) || RoiReviewPolicy.IsFailedAutoDetection(correction) || string.Equals(confidence?.Level, "Failed", StringComparison.OrdinalIgnoreCase);

        chkSelectedForOutput.Checked = selectedForOutput;
        chkSelectedForOutput.Visible = true;
        lblSelection.Text = string.Empty;
        lblSelection.Visible = false;

        string status = RoiReviewPolicy.GetCardStatus(correction, confidence, null, failed);
        if (status == RoiReviewPolicy.StatusFailed)
            SetStatus(status, UiDanger);
        else if (status == RoiReviewPolicy.StatusManuallyOverridden)
            SetStatus(status, UiInfo);
        else if (status == RoiReviewPolicy.StatusManualReviewRequired)
            SetStatus(status, UiWarning);
        else if (status == RoiReviewPolicy.StatusReviewRecommended)
            SetStatus(status, UiWarning);
        else if (status == RoiReviewPolicy.StatusAutoDetected)
            SetStatus(status, UiSuccess);
        else
            SetStatus(status, UiMuted);

        lblRoiSource.Text = manual
            ? "ROI: Manually overridden"
            : "ROI: Auto detected";
        lblRoiSource.ForeColor = manual ? UiInfo : status == RoiReviewPolicy.StatusAutoDetected ? UiMuted : UiWarning;

        if (confidence?.PresetMatchScore is double presetScore)
        {
            string areaText = confidence.AreaDeviationFromPresetPercent.HasValue
                ? $" | area {confidence.AreaDeviationFromPresetPercent.Value:+0.0;-0.0;0.0}%"
                : string.Empty;
            lblConfidence.Text = $"Preset similarity: {presetScore:P0}{areaText}";
            lblConfidence.ForeColor = presetScore >= RoiReviewPolicy.PresetSimilarityManualReviewThreshold ? UiSuccess : UiWarning;
        }
        else if (confidence?.AreaDeviationFromBatchPercent is double batchDeviation)
        {
            double abs = Math.Abs(batchDeviation);
            lblConfidence.Text = $"Batch area: {batchDeviation:+0.0;-0.0;0.0}% from median";
            lblConfidence.ForeColor = abs <= RoiReviewPolicy.BatchAutoDetectedMaxDeviationPercent ? UiSuccess : UiWarning;
        }
        else if (failed)
        {
            lblConfidence.Text = "Area check: detection failed";
            lblConfidence.ForeColor = UiDanger;
        }
        else
        {
            lblConfidence.Text = "Area check: pending";
            lblConfidence.ForeColor = UiMuted;
        }

        lblWholeDelam.Text = result?.Success == true ? $"Whole: {result.WholeDelamPercent:0.##}%" : "Whole: pending";
        lblTsvDelam.Text = result?.Success == true ? $"TSV: {result.TsvDelamPercent:0.##}%" : "TSV: pending";

        LoadThumbnail(sample.DetectionPath, sample.RawPath);
    }



    private static string GetConfidenceLevel(double score) => RoiReviewPolicy.GetConfidenceLevel(score);

    private void SetStatus(string text, Color color)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = color;
        pnlStatusStripe.BackColor = color;
    }

    private void LoadThumbnail(params string?[] paths)
    {
        Image? old = picThumbnail.Image;
        picThumbnail.Image = null;
        old?.Dispose();

        foreach (string? path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                continue;

            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var img = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
                picThumbnail.Image = CreateThumb(img, picThumbnail.Size);
                return;
            }
            catch
            {
                // Keep trying the next available path.
            }
        }
    }

    private static Bitmap CreateThumb(Image source, Size box)
    {
        int width = Math.Max(1, box.Width);
        int height = Math.Max(1, box.Height);
        var thumb = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(thumb);
        g.Clear(Color.FromArgb(8, 13, 24));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        double scale = Math.Min(width / (double)source.Width, height / (double)source.Height);
        int drawW = Math.Max(1, (int)Math.Round(source.Width * scale));
        int drawH = Math.Max(1, (int)Math.Round(source.Height * scale));
        int x = (width - drawW) / 2;
        int y = (height - drawH) / 2;
        g.DrawImage(source, x, y, drawW, drawH);
        return thumb;
    }

    private void WireClickEvents(Control root)
    {
        root.Click += (_, _) => RaiseSelected();
        root.DoubleClick += (_, _) => RaiseReviewRequested();
        foreach (Control child in root.Controls)
            WireClickEvents(child);
    }

    private void RaiseSelected()
    {
        if (_sample is not null)
            SampleSelected?.Invoke(this, _sample);
    }

    private void RaiseReviewRequested()
    {
        if (_sample is not null)
            ReviewRequested?.Invoke(this, _sample);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(IsSelectedCard ? UiInfo : Color.FromArgb(55, 65, 81), IsSelectedCard ? 2f : 1f);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
