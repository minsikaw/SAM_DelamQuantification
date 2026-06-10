using System.Drawing.Drawing2D;
using System.Text.Json;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class CvModelManagerForm : Form
{
    private sealed class ModelChoice
    {
        public CvModelInfo Info { get; init; } = new();
        public override string ToString() => Info.ToString();
    }

    private sealed class DetectionPoint
    {
        public string Name { get; init; } = string.Empty;
        public int Width { get; init; }
        public int Height { get; init; }
        public double Confidence { get; init; }
        public bool Success { get; init; }
    }

    private readonly CvModelRegistry _registry = CvModelRegistry.Default;
    private readonly List<DetectionPoint> _points = new();
    private CvModelManifest? _currentModel;
    private string _currentPath = string.Empty;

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

    public CvModelManagerForm(string? previewPath = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeComponent();
        ApplyTheme();
        txtTestPath.Text = previewPath ?? string.Empty;
    }

    private void CvModelManagerForm_Load(object? sender, EventArgs e)
    {
        RefreshModelList();
        AppendDetails("CV Model Manager ready. Select a model to inspect/edit parameters, run tests, and save a JSON preset.");
    }

    private void ApplyTheme()
    {
        BackColor = Bg;
        ForeColor = TextMain;
        headerPanel.BackColor = Header;
        leftPanel.BackColor = Panel;
        graphPanel.BackColor = Color.FromArgb(10, 15, 25);
        lblTitle.ForeColor = TextMain;
        lblSubtitle.ForeColor = TextMuted;
        lstModels.BackColor = Color.FromArgb(10, 15, 25);
        lstModels.ForeColor = TextMain;
        txtTestPath.BackColor = Color.FromArgb(10, 15, 25);
        txtTestPath.ForeColor = TextMain;
        txtDetails.BackColor = Color.FromArgb(10, 15, 25);
        txtDetails.ForeColor = TextMain;
        foreach (Button b in new[] { btnRefresh, btnLoadJson, btnActivate, btnSaveJson, btnBrowseTestPath })
        {
            b.BackColor = PanelAlt;
            b.ForeColor = TextMain;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Border;
        }
        btnRunTest.BackColor = AccentDark;
        btnRunTest.ForeColor = Color.White;
        btnRunTest.FlatStyle = FlatStyle.Flat;
        btnRunTest.FlatAppearance.BorderColor = Accent;
    }

    private void RefreshModelList()
    {
        IReadOnlyList<CvModelInfo> models = _registry.ListModels();
        lstModels.DataSource = null;
        lstModels.DataSource = models.Select(m => new ModelChoice { Info = m }).ToList();
        if (lstModels.Items.Count > 0)
            lstModels.SelectedIndex = 0;
    }

    private void BtnRefresh_Click(object? sender, EventArgs e) => RefreshModelList();

    private void LstModels_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstModels.SelectedItem is not ModelChoice choice)
            return;
        LoadModel(choice.Info);
    }

    private void LoadModel(CvModelInfo info)
    {
        try
        {
            _currentPath = info.ManifestPath;
            _currentModel = info.ManifestPath == "<built-in>"
                ? CvModelManifest.CreateBuiltIn()
                : _registry.LoadManifestFromFile(info.ManifestPath);
            propertyGrid.SelectedObject = _currentModel.Parameters;
            _points.Clear();
            AppendModelDetails();
            graphPanel.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load model:\n" + ex.Message, "CV Model Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnLoadJson_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Load CV model JSON",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            CvModelManifest model = _registry.LoadManifestFromFile(dialog.FileName);
            CvModelValidationResult validation = new CvModelValidator().Validate(model);
            _currentModel = model;
            _currentPath = dialog.FileName;
            propertyGrid.SelectedObject = model.Parameters;
            AppendDetails($"Loaded JSON: {dialog.FileName}{Environment.NewLine}{validation.ToDisplayText()}");
            AppendModelDetails();
            graphPanel.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load JSON:\n" + ex.Message, "CV Model Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnActivate_Click(object? sender, EventArgs e)
    {
        if (_currentModel is null)
            return;
        try
        {
            if (_currentPath == "<built-in>")
            {
                _registry.ClearActiveModel();
                AppendDetails("Active model cleared. Built-in detector is active.");
            }
            else
            {
                EnsureModelGeometry(_currentModel);
                _registry.ActivateModel(_currentModel, _currentPath);
                AppendDetails("Activated model: " + _currentModel.DisplayName);
            }
            RefreshModelList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not activate model:\n" + ex.Message, "CV Model Manager", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnSaveJson_Click(object? sender, EventArgs e)
    {
        if (_currentModel is null)
            return;
        EnsureModelGeometry(_currentModel);
        using var dialog = new SaveFileDialog
        {
            Title = "Save CV model JSON preset",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = MakeSafeFileName(_currentModel.DisplayName) + ".json"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        _currentModel.ConfigHash = CvModelRegistry.ComputeManifestHash(_currentModel);
        File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(_currentModel, CvModelRegistry.CreateJsonOptions()));
        AppendDetails("Saved JSON preset: " + dialog.FileName);
    }

    private void BtnBrowseTestPath_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select a test image (or cancel and paste a folder path)",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            txtTestPath.Text = dialog.FileName;
    }

    private async void BtnRunTest_Click(object? sender, EventArgs e)
    {
        if (_currentModel is null)
        {
            MessageBox.Show(this, "Load or select a model first.", "CV Model Manager", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        List<string> images = ResolveTestImages(txtTestPath.Text.Trim()).Take(250).ToList();
        if (images.Count == 0)
        {
            MessageBox.Show(this, "Choose an image or enter a folder containing images.", "CV Model Manager", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        EnsureModelGeometry(_currentModel);
        _points.Clear();
        btnRunTest.Enabled = false;
        AppendDetails($"Running {_currentModel.DisplayName} on {images.Count} image(s)...");
        try
        {
            foreach (string image in images)
            {
                SamDetectionResult result = await Task.Run(() => SampleDetectionService.Default.Detect(new SampleDetectionRequest
                {
                    ImagePath = image,
                    SampleType = _currentModel.ParsedSampleType,
                    LockedModel = _currentModel.Clone(),
                    SaveDiagnostics = false,
                    AllowLegacyFallback = false
                }));
                _points.Add(new DetectionPoint
                {
                    Name = Path.GetFileName(image),
                    Width = result.Success ? result.SampleRect.Width : 0,
                    Height = result.Success ? result.SampleRect.Height : 0,
                    Confidence = result.Confidence,
                    Success = result.Success
                });
                AppendDetails($"{Path.GetFileName(image)}: {(result.Success ? "OK" : "FAIL")}, w={result.SampleRect.Width}, h={result.SampleRect.Height}, conf={result.Confidence:0.000}");
                graphPanel.Invalidate();
            }
        }
        finally
        {
            btnRunTest.Enabled = true;
        }
    }

    private void PropertyGrid_PropertyValueChanged(object? s, PropertyValueChangedEventArgs e)
    {
        if (_currentModel is null)
            return;
        EnsureModelGeometry(_currentModel);
        AppendModelDetails();
        graphPanel.Invalidate();
    }

    private void EnsureModelGeometry(CvModelManifest model)
    {
        model.Parameters ??= SampleDetectionParameters.CreateDefault();
        UnifiedSampleDetectionPreset preset = model.UnifiedPreset ?? new UnifiedSampleDetectionPreset
        {
            Id = $"model_{model.ModelId}_{model.ModelVersion}".Replace(' ', '_'),
            PresetName = model.DisplayName,
            SampleType = model.SampleType,
            DetectionParameters = model.Parameters.Clone()
        };
        preset.PresetName = model.DisplayName;
        preset.SampleType = model.SampleType;
        preset.DetectionParameters = model.Parameters.Clone();
        preset.Geometry.ExpectedWidth = model.Parameters.ExpectedWidth;
        preset.Geometry.ExpectedHeight = model.Parameters.ExpectedHeight;
        preset.Geometry.WidthTolerance = model.Parameters.ExpectedWidth > 0 ? (int)Math.Round(model.Parameters.WidthTolerance * model.Parameters.ExpectedWidth) : preset.Geometry.WidthTolerance;
        preset.Geometry.HeightTolerance = model.Parameters.ExpectedHeight > 0 ? (int)Math.Round(model.Parameters.HeightTolerance * model.Parameters.ExpectedHeight) : preset.Geometry.HeightTolerance;
        preset.Geometry.ExpectedAspectRatio = model.Parameters.ExpectedHeight > 0 ? model.Parameters.ExpectedWidth / (double)model.Parameters.ExpectedHeight : 0;
        model.UnifiedPreset = preset;
    }

    private void AppendModelDetails()
    {
        if (_currentModel is null)
            return;
        EnsureModelGeometry(_currentModel);
        SampleDetectionParameters p = _currentModel.Parameters;
        SampleGeometrySettings g = _currentModel.UnifiedPreset!.Geometry;
        AppendDetails($"Model: {_currentModel.DisplayName}{Environment.NewLine}" +
                      $"ID/version: {_currentModel.ModelId} / {_currentModel.ModelVersion}{Environment.NewLine}" +
                      $"Backend: {_currentModel.BackendType}{Environment.NewLine}" +
                      $"Path: {_currentPath}{Environment.NewLine}" +
                      $"Geometry stored: expected W×H={g.ExpectedWidth}×{g.ExpectedHeight}, tolerance={g.WidthTolerance}×{g.HeightTolerance}{Environment.NewLine}" +
                      $"Detector params: area={p.MinAreaFraction:0.###}-{p.MaxAreaFraction:0.###}, snap={p.EnablePresetSnap}, projection={p.EnableProjectionRefinement}, edge={p.EnableEdgeSnap}");
    }

    private void GraphPanel_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Color.FromArgb(10, 15, 25));
        Rectangle plot = new(70, 40, Math.Max(10, graphPanel.Width - 110), Math.Max(10, graphPanel.Height - 90));
        using var axisPen = new Pen(Border, 1);
        using var gridPen = new Pen(Color.FromArgb(35, 55, 65, 81), 1);
        using var textBrush = new SolidBrush(TextMuted);
        using var titleBrush = new SolidBrush(TextMain);
        e.Graphics.DrawString("Geometry performance: X = detected height, Y = detected width", Font, titleBrush, 20, 12);
        e.Graphics.DrawRectangle(axisPen, plot);

        int expectedW = _currentModel?.UnifiedPreset?.Geometry.ExpectedWidth ?? _currentModel?.Parameters.ExpectedWidth ?? 0;
        int expectedH = _currentModel?.UnifiedPreset?.Geometry.ExpectedHeight ?? _currentModel?.Parameters.ExpectedHeight ?? 0;
        int maxH = Math.Max(expectedH, _points.Count == 0 ? 1 : _points.Max(p => p.Height));
        int maxW = Math.Max(expectedW, _points.Count == 0 ? 1 : _points.Max(p => p.Width));
        maxH = Math.Max(10, (int)(maxH * 1.25));
        maxW = Math.Max(10, (int)(maxW * 1.25));

        for (int i = 1; i <= 4; i++)
        {
            float x = plot.Left + plot.Width * i / 4f;
            float y = plot.Bottom - plot.Height * i / 4f;
            e.Graphics.DrawLine(gridPen, x, plot.Top, x, plot.Bottom);
            e.Graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);
        }

        PointF Map(int height, int width) => new(plot.Left + height / (float)maxH * plot.Width, plot.Bottom - width / (float)maxW * plot.Height);

        if (expectedH > 0 && expectedW > 0)
        {
            PointF preset = Map(expectedH, expectedW);
            using var presetPen = new Pen(Color.FromArgb(250, 204, 21), 2) { DashStyle = DashStyle.Dash };
            e.Graphics.DrawLine(presetPen, preset.X, plot.Top, preset.X, plot.Bottom);
            e.Graphics.DrawLine(presetPen, plot.Left, preset.Y, plot.Right, preset.Y);
            e.Graphics.FillEllipse(Brushes.Gold, preset.X - 6, preset.Y - 6, 12, 12);
            e.Graphics.DrawString($"Preset H={expectedH}, W={expectedW}", Font, Brushes.Gold, preset.X + 8, preset.Y - 18);
        }

        foreach (DetectionPoint point in _points.Where(p => p.Success))
        {
            PointF pt = Map(point.Height, point.Width);
            using var brush = new SolidBrush(Color.FromArgb(180, 34, 211, 238));
            e.Graphics.FillEllipse(brush, pt.X - 5, pt.Y - 5, 10, 10);
        }

        e.Graphics.DrawString("Height (px)", Font, textBrush, plot.Left + plot.Width / 2 - 35, plot.Bottom + 28);
        e.Graphics.TranslateTransform(16, plot.Top + plot.Height / 2 + 35);
        e.Graphics.RotateTransform(-90);
        e.Graphics.DrawString("Width (px)", Font, textBrush, 0, 0);
        e.Graphics.ResetTransform();
        e.Graphics.DrawString($"0", Font, textBrush, plot.Left - 18, plot.Bottom - 8);
        e.Graphics.DrawString(maxH.ToString(), Font, textBrush, plot.Right - 20, plot.Bottom + 5);
        e.Graphics.DrawString(maxW.ToString(), Font, textBrush, plot.Left - 48, plot.Top - 8);
    }

    private void AppendDetails(string message)
    {
        txtDetails.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}{Environment.NewLine}");
        AppLogger.Info("CvModelManager", message.Replace(Environment.NewLine, " | "));
    }

    private static List<string> ResolveTestImages(string path)
    {
        if (File.Exists(path) && IsSupportedImage(path))
            return [path];
        if (Directory.Exists(path))
            return Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                .Where(IsSupportedImage)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();
        return [];
    }

    private static bool IsSupportedImage(string path) => ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private static string MakeSafeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "cv_model" : value.Replace(' ', '_');
    }
}
