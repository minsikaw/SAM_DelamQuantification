using System.Drawing;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using CvRect = OpenCvSharp.Rect;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class CvModelManagerForm : Form
{
    private readonly CvModelRegistry _registry = CvModelRegistry.Default;
    private CvModelManifest? _pendingImportedModel;
    private string? _pendingInstalledPath;
    private SamDetectionResult? _lastQuickTestResult;
    private string _lastQuickTestKey = string.Empty;
    private Bitmap? _previewBitmap;

    public CvModelManagerForm(string? previewImagePath = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeComponent();
        txtPreviewImagePath.Text = previewImagePath ?? string.Empty;
        cboSampleType.DataSource = Enum.GetValues(typeof(SampleType));
        cboSampleType.SelectedItem = defaultSampleType;
    }

    private void CvModelManagerForm_Load(object? sender, EventArgs e)
    {
        RefreshModelList();
        Log("CV Model Manager ready.");
        Log("Workflow: browse JSON → validate → import → quick test → activate.");
    }

    private void BtnRefresh_Click(object? sender, EventArgs e) => RefreshModelList();

    private void BtnBrowseModelJson_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select CV model JSON",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            txtModelJsonPath.Text = dialog.FileName;
            _pendingImportedModel = null;
            _pendingInstalledPath = null;
            _lastQuickTestResult = null;
            _lastQuickTestKey = string.Empty;
            Log($"Selected model JSON: {dialog.FileName}");
        }
    }

    private void BtnBrowsePreviewImage_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select quick-test SAM image",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            txtPreviewImagePath.Text = dialog.FileName;
            Log($"Selected quick-test image: {dialog.FileName}");
        }
    }

    private void BtnValidateModel_Click(object? sender, EventArgs e)
    {
        try
        {
            string path = txtModelJsonPath.Text.Trim();
            CvModelValidationResult validation = _registry.ValidateFile(path);
            Log(validation.ToDisplayText());
            if (validation.IsValid)
                Log("Validation passed. You can import this model.");
        }
        catch (Exception ex)
        {
            Log("Validation failed: " + ex.Message);
        }
    }

    private void BtnImportModel_Click(object? sender, EventArgs e)
    {
        string path = txtModelJsonPath.Text.Trim();
        CvModelImportResult import = _registry.ImportModel(path);
        Log(import.Message);
        Log(import.Validation.ToDisplayText());

        if (import.Success && import.Manifest is not null)
        {
            _pendingImportedModel = import.Manifest;
            _pendingInstalledPath = import.InstalledManifestPath;
            _lastQuickTestResult = null;
            _lastQuickTestKey = string.Empty;
            RefreshModelList();
            Log($"Imported but not active yet: {import.Manifest.ModelId} {import.Manifest.ModelVersion}");
        }
    }

    private void BtnQuickTest_Click(object? sender, EventArgs e)
    {
        CvModelManifest? model = _pendingImportedModel;
        string manifestPath = _pendingInstalledPath ?? string.Empty;

        if (model is null && lstModels.SelectedItem is CvModelInfo info && info.ManifestPath != "<built-in>")
        {
            model = _registry.LoadManifestFromFile(info.ManifestPath);
            manifestPath = info.ManifestPath;
        }

        if (model is null)
        {
            Log("Import a valid model or select an installed non-built-in model before running Quick test.");
            return;
        }

        string imagePath = txtPreviewImagePath.Text.Trim();
        if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
        {
            Log("Select a real quick-test image before running the preview.");
            return;
        }

        _lastQuickTestResult = RunQuickTest(model, imagePath);
        _lastQuickTestKey = MakeQuickTestKey(model, manifestPath);
    }

    private SamDetectionResult RunQuickTest(CvModelManifest model, string imagePath)
    {
        SampleType sampleType = cboSampleType.SelectedItem is SampleType st ? st : SampleType.RfGanWithTsv;
        string debugRoot = Path.Combine(Path.GetDirectoryName(imagePath) ?? CvModelRegistry.AppDataRoot, "_CvModelManagerPreview", DateTime.Now.ToString("yyyyMMdd_HHmmss"));

        var request = new SampleDetectionRequest
        {
            ImagePath = imagePath,
            SampleType = sampleType,
            LockedModel = model.Clone(),
            SaveDiagnostics = true,
            DiagnosticsOutputDir = debugRoot,
            DiagnosticsBaseName = Path.GetFileNameWithoutExtension(imagePath),
            AllowLegacyFallback = false
        };

        SamDetectionResult result = SampleDetectionService.Default.Detect(request);
        Log($"Quick test result: Success={result.Success}, Confidence={result.Confidence:0.000}, Level={result.ConfidenceLevel}");
        if (!result.Success)
            Log("Failure: " + result.FailureReason);
        foreach (string warning in result.Warnings)
            Log("Warning: " + warning);
        Log("Diagnostics folder: " + debugRoot);

        ShowPreviewOverlay(imagePath, result);
        return result;
    }

    private void BtnActivateImported_Click(object? sender, EventArgs e)
    {
        if (_pendingImportedModel is null || string.IsNullOrWhiteSpace(_pendingInstalledPath))
        {
            Log("No imported model is pending activation.");
            return;
        }

        string expectedQuickTestKey = MakeQuickTestKey(_pendingImportedModel, _pendingInstalledPath);
        if (_lastQuickTestResult is null || !_lastQuickTestKey.Equals(expectedQuickTestKey, StringComparison.OrdinalIgnoreCase))
        {
            Log("Run Quick test for this exact pending model before activation.");
            return;
        }

        if (!_lastQuickTestResult.Success || _lastQuickTestResult.Confidence < _pendingImportedModel.AcceptancePolicy.FailBelow)
        {
            Log("Activation blocked because the quick test did not pass the model acceptance policy. Fix the model JSON or test image first.");
            return;
        }

        _registry.ActivateModel(_pendingImportedModel, _pendingInstalledPath);
        RefreshModelList();
        Log($"Activated pending model: {_pendingImportedModel.ModelId} {_pendingImportedModel.ModelVersion}");
    }

    private void BtnActivateSelected_Click(object? sender, EventArgs e)
    {
        if (lstModels.SelectedItem is not CvModelInfo info)
        {
            Log("Select an installed model first.");
            return;
        }
        if (info.ManifestPath == "<built-in>")
        {
            _registry.ClearActiveModel();
            RefreshModelList();
            Log("Activated built-in fallback model by clearing the imported active-model pointer.");
            return;
        }

        CvModelManifest model = _registry.LoadManifestFromFile(info.ManifestPath);
        string expectedQuickTestKey = MakeQuickTestKey(model, info.ManifestPath);
        if (_lastQuickTestResult is null || !_lastQuickTestKey.Equals(expectedQuickTestKey, StringComparison.OrdinalIgnoreCase))
        {
            Log("Run Quick test for this exact selected model before activation.");
            return;
        }
        if (!_lastQuickTestResult.Success || _lastQuickTestResult.Confidence < model.AcceptancePolicy.FailBelow)
        {
            Log("Activation blocked because the quick test did not pass the model acceptance policy.");
            return;
        }

        _registry.ActivateModel(model, info.ManifestPath);
        RefreshModelList();
        Log($"Activated selected model: {model.ModelId} {model.ModelVersion}");
    }

    private void BtnRollback_Click(object? sender, EventArgs e)
    {
        bool ok = _registry.RollbackToPreviousModel();
        RefreshModelList();
        Log(ok ? "Rolled back to previous CV model." : "No previous valid model was available for rollback.");
    }

    private void LstModels_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstModels.SelectedItem is CvModelInfo info)
        {
            Log($"Selected installed model: {info.ModelId} {info.ModelVersion}, Backend={info.BackendType}, Status={info.Status}, Hash={info.ConfigHash}");
        }
    }

    private void RefreshModelList()
    {
        IReadOnlyList<CvModelInfo> models = _registry.ListModels();
        lstModels.DataSource = null;
        lstModels.DataSource = models.ToList();

        CvModelInfo? active = models.FirstOrDefault(m => m.IsActive);
        lblActiveModel.Text = active is null
            ? "Active model: built-in fallback"
            : $"Active model: {active.DisplayName}\n{active.ModelId} {active.ModelVersion}";
    }

    private void ShowPreviewOverlay(string imagePath, SamDetectionResult result)
    {
        try
        {
            _previewBitmap?.Dispose();
            using Image original = Image.FromFile(imagePath);
            var bitmap = new Bitmap(original);
            using Graphics g = Graphics.FromImage(bitmap);
            using var penSample = new Pen(Color.Lime, 3);
            using var penTsv = new Pen(Color.Red, 2);
            using var brush = new SolidBrush(Color.FromArgb(120, Color.Lime));
            if (result.Success && result.SampleRect.Width > 0 && result.SampleRect.Height > 0)
            {
                Rectangle sample = ToDrawingRect(result.SampleRect);
                g.FillRectangle(brush, sample);
                g.DrawRectangle(penSample, sample);
            }
            if (result.TsvRect is { } tsv && tsv.Width > 0 && tsv.Height > 0)
                g.DrawRectangle(penTsv, ToDrawingRect(tsv));

            using var font = new Font("Segoe UI", 12, FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.White);
            using var backBrush = new SolidBrush(Color.FromArgb(170, Color.Black));
            string text = $"{result.ConfidenceLevel} | {result.Confidence:P0} | {result.ModelId} {result.ModelVersion}";
            SizeF size = g.MeasureString(text, font);
            g.FillRectangle(backBrush, 5, 5, size.Width + 10, size.Height + 8);
            g.DrawString(text, font, textBrush, 10, 9);

            _previewBitmap = bitmap;
            picPreview.Image = _previewBitmap;
        }
        catch (Exception ex)
        {
            Log("Could not render preview overlay: " + ex.Message);
        }
    }

    private static Rectangle ToDrawingRect(CvRect r) => new(r.X, r.Y, r.Width, r.Height);

    private static string MakeQuickTestKey(CvModelManifest model, string? manifestPath)
        => $"{model.ModelId}|{model.ModelVersion}|{manifestPath ?? model.SourceFile}|{model.ConfigHash}";

    private void Log(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        txtLog.AppendText(line + Environment.NewLine);
        AppLogger.Info("CvModelManagerForm", message);
    }
}
