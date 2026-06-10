using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class ResultsCardReviewForm : Form
{
    private readonly List<CompositeRenderResult> _results;
    private static readonly Color UiBg = Color.FromArgb(15, 23, 42);
    private static readonly Color UiPanel = Color.FromArgb(17, 24, 39);
    private static readonly Color UiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiDanger = Color.FromArgb(239, 68, 68);
    private static readonly Color UiSuccess = Color.FromArgb(34, 197, 94);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);
    private static readonly Color UiAccent = Color.FromArgb(34, 211, 238);

    public ResultsCardReviewForm(IEnumerable<CompositeRenderResult> results)
    {
        _results = results?.ToList() ?? new List<CompositeRenderResult>();
        InitializeUi();
        PopulateCards();
    }

    private void InitializeUi()
    {
        InitializeComponent();
    }

    private void PopulateCards()
    {
        int delam = _results.Count(r => r.Success && HasDelamination(r));
        int clean = _results.Count(r => r.Success && !HasDelamination(r));
        int failed = _results.Count(r => !r.Success || r.DetectionFailed);
        _summary.Text = $"Total: {_results.Count}   Delam: {delam}   Clean: {clean}   Review/failed: {failed}";

        _flow.SuspendLayout();
        try
        {
            _flow.Controls.Clear();
            foreach (CompositeRenderResult result in _results)
                _flow.Controls.Add(CreateCard(result));
        }
        finally
        {
            _flow.ResumeLayout(true);
        }
    }

    private Control CreateCard(CompositeRenderResult result)
    {
        Color border = GetBorderColor(result);
        var outer = new Panel
        {
            Width = 248,
            Height = 372,
            Margin = new Padding(10),
            BackColor = border,
            Padding = new Padding(3),
            Cursor = File.Exists(result.OutputPath) ? Cursors.Hand : Cursors.Default
        };

        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiCard,
            Padding = new Padding(10)
        };

        var title = new Label
        {
            Text = result.SampleName,
            ForeColor = UiText,
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            Location = new Point(10, 8),
            Size = new Size(220, 24)
        };

        var thumbnail = new PictureBox
        {
            Location = new Point(10, 38),
            Size = new Size(220, 190),
            BackColor = Color.FromArgb(10, 15, 25),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.None
        };
        thumbnail.Image = TryLoadThumbnail(result.OutputPath, thumbnail.Size);

        string status = GetStatusText(result);
        var statusLabel = new Label
        {
            Text = status,
            ForeColor = border,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
            Location = new Point(10, 238),
            Size = new Size(220, 22)
        };

        string method = string.IsNullOrWhiteSpace(result.AnalysisMethod) ? "Mask/ZGT pipeline" : result.AnalysisMethod;
        string detail =
            $"Method: {Trim(method, 30)}\n" +
            $"Delam: {result.WholeDelamPercent:F2}%\n" +
            $"TSV: {result.TsvDelamPercent:F2}%\n" +
            $"Detection: {DisplayConfidence(result)}";

        if (!string.IsNullOrWhiteSpace(result.FailureReason))
            detail += $"\nReason: {Trim(result.FailureReason, 52)}";
        else if (result.DetectionWarnings is { Count: > 0 })
            detail += $"\nWarning: {Trim(result.DetectionWarnings.First(), 52)}";

        if (!string.IsNullOrWhiteSpace(result.RoiDescription))
            detail += $"\nROI: {Trim(result.RoiDescription, 44)}";
        if (!string.IsNullOrWhiteSpace(result.ColorRuleDescription))
            detail += $"\nColor: {Trim(result.ColorRuleDescription, 44)}";

        var detailLabel = new Label
        {
            Text = detail,
            ForeColor = UiMuted,
            Location = new Point(10, 262),
            Size = new Size(220, 82)
        };

        inner.Controls.Add(title);
        inner.Controls.Add(thumbnail);
        inner.Controls.Add(statusLabel);
        inner.Controls.Add(detailLabel);
        outer.Controls.Add(inner);

        if (File.Exists(result.OutputPath))
        {
            void Open(object? _, EventArgs __) => OpenFile(result.OutputPath);
            outer.DoubleClick += Open;
            inner.DoubleClick += Open;
            thumbnail.DoubleClick += Open;
            title.DoubleClick += Open;
        }

        return outer;
    }

    private static string GetStatusText(CompositeRenderResult result)
    {
        if (!result.Success || result.DetectionFailed)
            return "Review needed / detection failed";

        if (!string.IsNullOrWhiteSpace(result.AnalysisMethod) && result.AnalysisMethod.Contains("Manual color", StringComparison.OrdinalIgnoreCase))
            return HasDelamination(result)
                ? "Manual color delam estimate"
                : "Manual color / no match";

        return HasDelamination(result)
            ? "Delamination detected"
            : "Detected / no delamination";
    }

    private static Color GetBorderColor(CompositeRenderResult result)
    {
        if (!result.Success || result.DetectionFailed)
            return UiWarning;

        return HasDelamination(result) ? UiDanger : UiSuccess;
    }

    private static bool HasDelamination(CompositeRenderResult result)
    {
        return result.WholeDelamPixels > 0 || result.TsvDelamPixels > 0 || result.WholeDelamPercent > 0.01 || result.TsvDelamPercent > 0.01;
    }

    private static string DisplayConfidence(CompositeRenderResult result)
    {
        if (string.IsNullOrWhiteSpace(result.DetectionConfidenceLevel))
            return "-";

        return $"{result.DetectionConfidenceLevel} ({result.DetectionConfidence:P0})";
    }

    private static Image? TryLoadThumbnail(string path, Size target)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return null;

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var src = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);

            double scale = Math.Min(target.Width / (double)src.Width, target.Height / (double)src.Height);
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            var bmp = new Bitmap(target.Width, target.Height);
            using Graphics g = Graphics.FromImage(bmp);
            g.Clear(Color.FromArgb(10, 15, 25));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            int x = (target.Width - w) / 2;
            int y = (target.Height - h) / 2;
            g.DrawImage(src, x, y, w, h);
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static string Trim(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= max)
            return value;

        return value[..Math.Max(0, max - 1)] + "…";
    }

    private static void OpenFile(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch
        {
            // Review form is read-only; failing to open an external viewer should not crash it.
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (PictureBox pb in _flow.Controls
                     .OfType<Panel>()
                     .SelectMany(p => p.Controls.OfType<Panel>())
                     .SelectMany(p => p.Controls.OfType<PictureBox>()))
        {
            Image? old = pb.Image;
            pb.Image = null;
            old?.Dispose();
        }

        base.OnFormClosed(e);
    }
}
