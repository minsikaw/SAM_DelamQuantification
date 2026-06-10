using System.Drawing.Drawing2D;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using CvPoint = OpenCvSharp.Point;
using CvRect = OpenCvSharp.Rect;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class CvModelTestModeForm : Form
{
    private sealed class ImageChoice
    {
        public string Path { get; init; } = string.Empty;
        public override string ToString() => System.IO.Path.GetFileName(Path);
    }

    private readonly List<ImageChoice> _images = new();
    private Bitmap? _bitmap;
    private string _imagePath = string.Empty;
    private SamDetectionResult? _lastResult;

    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color Header = Color.FromArgb(11, 18, 32);
    private static readonly Color Panel = Color.FromArgb(31, 41, 55);
    private static readonly Color PanelAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color Border = Color.FromArgb(55, 65, 81);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color Accent = Color.FromArgb(34, 211, 238);
    private static readonly Color AccentDark = Color.FromArgb(8, 145, 178);
    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"];

    public CvModelTestModeForm(string? initialPath = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeComponent();
        ApplyTheme();
        AddFieldLabels();
        cboSampleType.DataSource = Enum.GetValues(typeof(SampleType));
        cboSampleType.SelectedItem = defaultSampleType;
        LoadActiveModelIntoFields(defaultSampleType);
        LoadImages(initialPath);
    }

    private void ApplyTheme()
    {
        BackColor = Bg;
        ForeColor = TextMain;
        headerPanel.BackColor = Header;
        leftPanel.BackColor = Panel;
        picImage.BackColor = Color.FromArgb(10, 15, 25);
        lblTitle.ForeColor = TextMain;
        lblSubtitle.ForeColor = TextMuted;
        lblStatus.ForeColor = TextMuted;
        txtLog.BackColor = Color.FromArgb(10, 15, 25);
        txtLog.ForeColor = TextMain;
        txtModelName.BackColor = Color.FromArgb(10, 15, 25);
        txtModelName.ForeColor = TextMain;
        foreach (ComboBox combo in new[] { cboImages, cboSampleType })
        {
            combo.BackColor = Color.FromArgb(10, 15, 25);
            combo.ForeColor = TextMain;
            combo.FlatStyle = FlatStyle.Flat;
        }
        foreach (NumericUpDown n in new[] { numExpectedWidth, numExpectedHeight, numWidthTolerance, numHeightTolerance, numMinArea, numMaxArea, numOpenKernel, numCloseKernel })
        {
            n.BackColor = Color.FromArgb(10, 15, 25);
            n.ForeColor = TextMain;
        }
        foreach (CheckBox c in new[] { chkProjection, chkPresetSnap, chkEdgeSnap })
        {
            c.BackColor = Color.Transparent;
            c.ForeColor = TextMuted;
        }
        btnBrowseImage.BackColor = PanelAlt;
        btnBrowseImage.ForeColor = TextMain;
        btnBrowseImage.FlatStyle = FlatStyle.Flat;
        btnBrowseImage.FlatAppearance.BorderColor = Border;
        btnRunDetection.BackColor = AccentDark;
        btnRunDetection.ForeColor = Color.White;
        btnRunDetection.FlatStyle = FlatStyle.Flat;
        btnRunDetection.FlatAppearance.BorderColor = Accent;
    }

    private void AddFieldLabels()
    {
        AddLabel("Loaded image", 16, 10);
        AddLabel("Sample type", 16, 68);
        AddLabel("Model / preset name", 16, 126);
        AddLabel("Expected width", 16, 185);
        AddLabel("Expected height", 194, 185);
        AddLabel("Width tolerance", 16, 244);
        AddLabel("Height tolerance", 194, 244);
        AddLabel("Min area fraction", 16, 303);
        AddLabel("Max area fraction", 194, 303);
        AddLabel("Open kernel", 16, 362);
        AddLabel("Close kernel", 194, 362);
    }

    private void AddLabel(string text, int x, int y)
    {
        leftPanel.Controls.Add(new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextMuted,
            BackColor = Color.Transparent
        });
    }

    private void LoadImages(string? initialPath)
    {
        _images.Clear();
        if (!string.IsNullOrWhiteSpace(initialPath))
        {
            if (File.Exists(initialPath) && IsSupportedImage(initialPath))
                _images.Add(new ImageChoice { Path = initialPath });
            else if (Directory.Exists(initialPath))
            {
                _images.AddRange(Directory.EnumerateFiles(initialPath, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(IsSupportedImage)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .Select(p => new ImageChoice { Path = p }));
            }
        }

        cboImages.DataSource = null;
        cboImages.DataSource = _images;
        if (_images.Count > 0)
            cboImages.SelectedIndex = 0;
        else
            lblStatus.Text = "No images loaded. Use Add image to choose a SAM scan.";
    }

    private void CboImages_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cboImages.SelectedItem is ImageChoice choice)
            LoadImage(choice.Path);
    }

    private void BtnBrowseImage_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Add SAM image to CV Model Designer",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        if (_images.All(i => !i.Path.Equals(dialog.FileName, StringComparison.OrdinalIgnoreCase)))
            _images.Add(new ImageChoice { Path = dialog.FileName });
        cboImages.DataSource = null;
        cboImages.DataSource = _images;
        cboImages.SelectedItem = _images.First(i => i.Path.Equals(dialog.FileName, StringComparison.OrdinalIgnoreCase));
    }

    private void CboSampleType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cboSampleType.SelectedItem is SampleType sampleType)
            LoadActiveModelIntoFields(sampleType);
    }

    private void LoadActiveModelIntoFields(SampleType sampleType)
    {
        CvModelManifest model = CvModelRegistry.Default.GetActiveModel(sampleType);
        SampleDetectionParameters p = model.GetEffectiveParameters();
        txtModelName.Text = model.DisplayName;
        numExpectedWidth.Value = ClampDecimal(p.ExpectedWidth, numExpectedWidth.Minimum, numExpectedWidth.Maximum);
        numExpectedHeight.Value = ClampDecimal(p.ExpectedHeight, numExpectedHeight.Minimum, numExpectedHeight.Maximum);
        numWidthTolerance.Value = ClampDecimal((int)Math.Round(Math.Max(0, p.WidthTolerance) * Math.Max(1, p.ExpectedWidth)), numWidthTolerance.Minimum, numWidthTolerance.Maximum);
        numHeightTolerance.Value = ClampDecimal((int)Math.Round(Math.Max(0, p.HeightTolerance) * Math.Max(1, p.ExpectedHeight)), numHeightTolerance.Minimum, numHeightTolerance.Maximum);
        numMinArea.Value = ClampDecimal((decimal)p.MinAreaFraction, numMinArea.Minimum, numMinArea.Maximum);
        numMaxArea.Value = ClampDecimal((decimal)p.MaxAreaFraction, numMaxArea.Minimum, numMaxArea.Maximum);
        numOpenKernel.Value = ClampDecimal(MakeOdd(p.OpenKernelSize), numOpenKernel.Minimum, numOpenKernel.Maximum);
        numCloseKernel.Value = ClampDecimal(MakeOdd(p.CloseKernelSize), numCloseKernel.Minimum, numCloseKernel.Maximum);
        chkProjection.Checked = p.EnableProjectionRefinement;
        chkPresetSnap.Checked = p.EnablePresetSnap;
        chkEdgeSnap.Checked = p.EnableEdgeSnap;
    }

    private void LoadImage(string path)
    {
        try
        {
            using var source = new Bitmap(path);
            _bitmap?.Dispose();
            _bitmap = new Bitmap(source);
            picImage.Image = _bitmap;
            _imagePath = path;
            _lastResult = null;
            lblStatus.Text = $"Loaded {Path.GetFileName(path)} ({_bitmap.Width} × {_bitmap.Height}).";
            AppendLog("Loaded image: " + path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load image:\n" + ex.Message, "CV Model Designer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void BtnRunDetection_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_imagePath) || !File.Exists(_imagePath))
        {
            MessageBox.Show(this, "Select an image before running detection.", "CV Model Designer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SampleType sampleType = cboSampleType.SelectedItem is SampleType st ? st : SampleType.RfGanWithTsv;
        CvModelManifest model = BuildModelFromFields(sampleType);
        string debugRoot = Path.Combine(Path.GetDirectoryName(_imagePath) ?? Path.GetTempPath(), "_CvDesigner", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(debugRoot);

        btnRunDetection.Enabled = false;
        lblStatus.Text = "Running detection...";
        AppendLog($"Running model '{model.DisplayName}' on {Path.GetFileName(_imagePath)}");
        try
        {
            var request = new SampleDetectionRequest
            {
                ImagePath = _imagePath,
                SampleType = sampleType,
                LockedModel = model,
                SaveDiagnostics = true,
                DiagnosticsOutputDir = debugRoot,
                DiagnosticsBaseName = Path.GetFileNameWithoutExtension(_imagePath),
                AllowLegacyFallback = false
            };
            _lastResult = await Task.Run(() => SampleDetectionService.Default.Detect(request));
            lblStatus.Text = _lastResult.Success
                ? $"Detected {DescribeRect(_lastResult.SampleRect)} with confidence {_lastResult.Confidence:0.000} ({_lastResult.ConfidenceLevel})."
                : "Detection failed: " + _lastResult.FailureReason;
            AppendLog(lblStatus.Text);
            AppendLog("Diagnostics: " + debugRoot);
            foreach (string warning in _lastResult.Warnings)
                AppendLog("Warning: " + warning);
            picImage.Invalidate();
        }
        catch (Exception ex)
        {
            _lastResult = null;
            lblStatus.Text = "Detection failed.";
            AppendLog(ex.ToString());
            MessageBox.Show(this, "Detection failed:\n" + ex.Message, "CV Model Designer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnRunDetection.Enabled = true;
        }
    }

    private CvModelManifest BuildModelFromFields(SampleType sampleType)
    {
        CvModelManifest model = CvModelRegistry.Default.GetActiveModel(sampleType).Clone();
        model.DisplayName = string.IsNullOrWhiteSpace(txtModelName.Text) ? model.DisplayName : txtModelName.Text.Trim();
        model.SampleType = sampleType.ToString();
        model.Status = "DesignerPreview";
        SampleDetectionParameters p = model.GetEffectiveParameters();
        p.Name = model.DisplayName;
        p.ExpectedWidth = (int)numExpectedWidth.Value;
        p.ExpectedHeight = (int)numExpectedHeight.Value;
        p.WidthTolerance = p.ExpectedWidth > 0 ? (double)numWidthTolerance.Value / p.ExpectedWidth : 0.22;
        p.HeightTolerance = p.ExpectedHeight > 0 ? (double)numHeightTolerance.Value / p.ExpectedHeight : 0.22;
        p.MinAreaFraction = (double)numMinArea.Value;
        p.MaxAreaFraction = Math.Max(p.MinAreaFraction + 0.001, (double)numMaxArea.Value);
        p.OpenKernelSize = MakeOdd((int)numOpenKernel.Value);
        p.CloseKernelSize = MakeOdd((int)numCloseKernel.Value);
        p.EnableProjectionRefinement = chkProjection.Checked;
        p.EnablePresetSnap = chkPresetSnap.Checked;
        p.EnableEdgeSnap = chkEdgeSnap.Checked;
        model.Parameters = p;

        UnifiedSampleDetectionPreset preset = model.UnifiedPreset?.Clone() ?? new UnifiedSampleDetectionPreset
        {
            Id = $"designer_{Guid.NewGuid():N}",
            PresetName = model.DisplayName,
            SampleType = sampleType.ToString(),
            DetectionParameters = p.Clone()
        };
        preset.PresetName = model.DisplayName;
        preset.SampleType = sampleType.ToString();
        preset.DetectionParameters = p.Clone();
        preset.Geometry.ExpectedWidth = p.ExpectedWidth;
        preset.Geometry.ExpectedHeight = p.ExpectedHeight;
        preset.Geometry.WidthTolerance = (int)numWidthTolerance.Value;
        preset.Geometry.HeightTolerance = (int)numHeightTolerance.Value;
        if (_bitmap is not null)
        {
            preset.Geometry.ReferenceImageWidth = _bitmap.Width;
            preset.Geometry.ReferenceImageHeight = _bitmap.Height;
            preset.Geometry.ReferenceImagePath = _imagePath;
            preset.Geometry.ExpectedWidthNorm = p.ExpectedWidth > 0 ? p.ExpectedWidth / (double)Math.Max(1, _bitmap.Width) : 0;
            preset.Geometry.ExpectedHeightNorm = p.ExpectedHeight > 0 ? p.ExpectedHeight / (double)Math.Max(1, _bitmap.Height) : 0;
        }
        preset.Geometry.ExpectedAspectRatio = p.ExpectedHeight > 0 ? p.ExpectedWidth / (double)p.ExpectedHeight : 0;
        model.UnifiedPreset = preset;
        model.ConfigHash = CvModelRegistry.ComputeManifestHash(model);
        return model;
    }

    private void PicImage_Paint(object? sender, PaintEventArgs e)
    {
        if (_bitmap is null || _lastResult is null || !_lastResult.Success)
            return;

        RectangleF imageRect = GetImageDisplayRectangle();
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(255, 34, 211, 238), 3);
        using var fill = new SolidBrush(Color.FromArgb(50, 34, 211, 238));
        RectangleF r = MapRect(_lastResult.SampleRect, imageRect);
        e.Graphics.FillRectangle(fill, r);
        e.Graphics.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

        if (_lastResult.SamplePolygon.Length >= 3)
        {
            PointF[] pts = _lastResult.SamplePolygon.Select(p => ImageToPictureBoxPoint(p, imageRect)).ToArray();
            using var polyPen = new Pen(Color.FromArgb(255, 250, 204, 21), 2);
            e.Graphics.DrawPolygon(polyPen, pts);
        }
    }

    private RectangleF GetImageDisplayRectangle()
    {
        if (_bitmap is null)
            return RectangleF.Empty;
        float imageAspect = _bitmap.Width / (float)_bitmap.Height;
        float boxAspect = picImage.ClientSize.Width / (float)Math.Max(1, picImage.ClientSize.Height);
        if (imageAspect > boxAspect)
        {
            float width = picImage.ClientSize.Width;
            float height = width / imageAspect;
            return new RectangleF(0, (picImage.ClientSize.Height - height) / 2f, width, height);
        }
        else
        {
            float height = picImage.ClientSize.Height;
            float width = height * imageAspect;
            return new RectangleF((picImage.ClientSize.Width - width) / 2f, 0, width, height);
        }
    }

    private RectangleF MapRect(CvRect rect, RectangleF imageRect)
    {
        if (_bitmap is null)
            return RectangleF.Empty;
        float sx = imageRect.Width / Math.Max(1, _bitmap.Width);
        float sy = imageRect.Height / Math.Max(1, _bitmap.Height);
        return new RectangleF(imageRect.Left + rect.X * sx, imageRect.Top + rect.Y * sy, rect.Width * sx, rect.Height * sy);
    }

    private PointF ImageToPictureBoxPoint(CvPoint p, RectangleF imageRect)
    {
        if (_bitmap is null)
            return PointF.Empty;
        return new PointF(imageRect.Left + p.X * imageRect.Width / Math.Max(1, _bitmap.Width), imageRect.Top + p.Y * imageRect.Height / Math.Max(1, _bitmap.Height));
    }

    private void AppendLog(string message)
    {
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        AppLogger.Info("CvModelDesigner", message);
    }

    private void DisposeImages()
    {
        picImage.Image = null;
        _bitmap?.Dispose();
        _bitmap = null;
    }

    private static bool IsSupportedImage(string path) => ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    private static int MakeOdd(int value) => value <= 1 ? 1 : value % 2 == 1 ? value : value + 1;
    private static decimal ClampDecimal(int value, decimal min, decimal max) => Math.Clamp((decimal)value, min, max);
    private static decimal ClampDecimal(decimal value, decimal min, decimal max) => Math.Clamp(value, min, max);
    private static string DescribeRect(CvRect rect) => $"x={rect.X}, y={rect.Y}, w={rect.Width}, h={rect.Height}";
}
