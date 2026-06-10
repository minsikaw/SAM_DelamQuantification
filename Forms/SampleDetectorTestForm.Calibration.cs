using OpenCvSharp;
using System.Drawing;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.Json;
using CvPoint = OpenCvSharp.Point;
using DrawingPoint = System.Drawing.Point;
using DrawingSize = System.Drawing.Size;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectorTestForm
{
    private readonly ParameterizedSampleDetectionRunner _calRunner = new();
    private readonly System.Windows.Forms.Timer _calLiveUpdateTimer = new() { Interval = 420 };
    private readonly List<UnifiedSampleDetectionPreset> _calPresets = new();
    private UnifiedSampleDetectionPreset? _activeUnifiedPreset;
    private bool _calPresetDirty;
    private DetectionCalibrationResult? _calLastResult;
    private Bitmap? _calLoadedBitmap;
    private Bitmap? _calPreviewBitmap;
    private string _calImagePath = string.Empty;
    private Rect? _calReferenceRect;
    private bool _calDrawingReference;
    private bool _calDrawingSpecialRoi;
    private bool _calReferenceDrag;
    private DrawingPoint _calReferenceMouseDown;
    private DrawingPoint _calReferenceMouseCurrent;
    private bool _calSuppressParameterEvents;
    private int _calRunVersion;

    private void InitializeCalibrationStudio(SampleType defaultSampleType, string? initialFolderOrImage)
    {
        _cboCalSampleType.DataSource = Enum.GetValues(typeof(SampleType));
        _cboCalSampleType.SelectedItem = defaultSampleType;
        _cboCalSampleType.SelectedIndexChanged += (_, _) =>
        {
            LoadCalibrationPresets();
            ScheduleCalibrationRun();
        };

        _cboNormMode.DataSource = Enum.GetValues(typeof(SampleDetectionNormalizeMode));
        _cboBlurType.DataSource = Enum.GetValues(typeof(SampleDetectionBlurType));
        _cboThresholdMode.DataSource = Enum.GetValues(typeof(SampleDetectionThresholdMode));
        _cboKernelShape.DataSource = Enum.GetValues(typeof(SampleDetectionKernelShape));
        _cboGradientMethod.DataSource = Enum.GetValues(typeof(SampleDetectionGradientMethod));
        _cboMaskType.DataSource = Enum.GetValues(typeof(SampleDetectionMaskType));

        _calLiveUpdateTimer.Tick += async (_, _) =>
        {
            _calLiveUpdateTimer.Stop();
            if (_chkCalLiveUpdate.Checked)
                await RunCalibrationAsync();
        };

        AttachParameterChangeHandlers(_calParamPanel);
        LoadCalibrationPresets();
        if (_activeUnifiedPreset is null)
            ApplyParametersToUi(SampleDetectionParameters.CreateDefault());

        if (!string.IsNullOrWhiteSpace(initialFolderOrImage) && File.Exists(initialFolderOrImage) && IsImageFile(initialFolderOrImage))
            LoadCalibrationImage(initialFolderOrImage);

        _txtCalLog.Text = "Calibration mode is isolated from MainForm scan/map and production result-card calculations." + Environment.NewLine;
    }

    private void DisposeCalibrationResources()
    {
        _calLiveUpdateTimer.Stop();
        _calLastResult?.Dispose();
        _calLastResult = null;
        _calPreviewBitmap?.Dispose();
        _calPreviewBitmap = null;
        _calLoadedBitmap?.Dispose();
        _calLoadedBitmap = null;
        foreach (Control c in _calStageStrip.Controls)
            DisposeControlImages(c);
        _calStageStrip.Controls.Clear();
    }

    private void AttachParameterChangeHandlers(Control root)
    {
        foreach (Control control in root.Controls)
        {
            switch (control)
            {
                case NumericUpDown n:
                    n.ValueChanged += (_, _) => OnCalibrationParameterControlChanged();
                    break;
                case ComboBox c:
                    c.SelectedIndexChanged += (_, _) => OnCalibrationParameterControlChanged();
                    break;
                case CheckBox ch:
                    ch.CheckedChanged += (_, _) => OnCalibrationParameterControlChanged();
                    break;
            }

            if (control.HasChildren)
                AttachParameterChangeHandlers(control);
        }
    }

    private void LoadCalibrationPresets()
    {
        _calSuppressParameterEvents = true;
        try
        {
            SampleType selectedType = _cboCalSampleType.SelectedItem is SampleType st ? st : SampleType.RfGanWithTsv;
            string? activeId = _activeUnifiedPreset?.Id;

            _calPresets.Clear();
            _calPresets.AddRange(UnifiedSampleDetectionPresetStore.LoadAll()
                .Where(p => p.ParsedSampleType == selectedType || p.IsBuiltIn)
                .ToList());

            _cboCalPreset.DataSource = null;
            _cboCalPreset.DataSource = _calPresets;
            _cboCalPreset.DisplayMember = nameof(UnifiedSampleDetectionPreset.PresetName);

            int index = -1;
            if (!string.IsNullOrWhiteSpace(activeId))
                index = _calPresets.FindIndex(p => p.Id == activeId);
            if (index < 0)
                index = _calPresets.FindIndex(p => p.Id.Equals("builtin_balanced", StringComparison.OrdinalIgnoreCase));
            if (index < 0 && _calPresets.Count > 0)
                index = 0;

            if (index >= 0)
            {
                _cboCalPreset.SelectedIndex = index;
                SetActiveUnifiedPreset(_calPresets[index], updateUi: true, runIfLive: false);
            }
            else
            {
                _activeUnifiedPreset = null;
                _lblCalStatus.Text = "No preset selected — using default detection parameters.";
            }
        }
        finally
        {
            _calSuppressParameterEvents = false;
        }
    }

    private void SetActiveUnifiedPreset(UnifiedSampleDetectionPreset preset, bool updateUi, bool runIfLive)
    {
        _activeUnifiedPreset = preset.Clone();
        _calPresetDirty = false;

        if (updateUi)
        {
            ApplyParametersToUi(_activeUnifiedPreset.DetectionParameters);
            ApplyGeometryToUi(_activeUnifiedPreset.Geometry);
        }

        _lblCalStatus.Text = $"Active preset: {_activeUnifiedPreset.PresetName}";
        AppendCalLog("Active preset selected: " + _activeUnifiedPreset.PresetName);
        if (_activeUnifiedPreset.Geometry.ExpectedWidth > 0 || _activeUnifiedPreset.Geometry.ExpectedHeight > 0)
            AppendCalLog($"Effective expected geometry: {_activeUnifiedPreset.Geometry.ExpectedWidth}x{_activeUnifiedPreset.Geometry.ExpectedHeight} +/- {_activeUnifiedPreset.Geometry.WidthTolerance}x{_activeUnifiedPreset.Geometry.HeightTolerance} px");

        if (runIfLive)
            ScheduleCalibrationRun();
    }

    private void OnCalibrationParameterControlChanged()
    {
        if (_calSuppressParameterEvents)
            return;

        SynchronizeActivePresetFromUi();
        ScheduleCalibrationRun();
    }

    private SampleDetectionParameters GetEffectiveDetectionParameters()
    {
        if (_activeUnifiedPreset?.DetectionParameters is not null)
            return UnifiedPresetGeometryHelper.BuildEffectiveDetectionParameters(_activeUnifiedPreset);

        return SampleDetectionParameters.CreateDefault();
    }

    private UnifiedSampleDetectionPreset? GetActivePresetRuntimeCopy()
    {
        if (_activeUnifiedPreset is null)
            return null;

        UnifiedSampleDetectionPreset copy = _activeUnifiedPreset.Clone();
        copy.DetectionParameters = GetEffectiveDetectionParameters();
        return copy;
    }

    private void SynchronizeActivePresetFromUi()
    {
        if (_calSuppressParameterEvents)
            return;

        _activeUnifiedPreset ??= CreateUnifiedPresetFromCurrentUi("Runtime balanced preset");
        _activeUnifiedPreset.DetectionParameters = ReadParametersFromUi();

        _activeUnifiedPreset.Geometry.ExpectedWidth = _activeUnifiedPreset.DetectionParameters.ExpectedWidth;
        _activeUnifiedPreset.Geometry.ExpectedHeight = _activeUnifiedPreset.DetectionParameters.ExpectedHeight;
        _activeUnifiedPreset.Geometry.WidthTolerance = _activeUnifiedPreset.Geometry.ExpectedWidth > 0
            ? Math.Max(1, (int)Math.Round(_activeUnifiedPreset.Geometry.ExpectedWidth * _activeUnifiedPreset.DetectionParameters.WidthTolerance))
            : 0;
        _activeUnifiedPreset.Geometry.HeightTolerance = _activeUnifiedPreset.Geometry.ExpectedHeight > 0
            ? Math.Max(1, (int)Math.Round(_activeUnifiedPreset.Geometry.ExpectedHeight * _activeUnifiedPreset.DetectionParameters.HeightTolerance))
            : 0;
        _activeUnifiedPreset.Geometry.ExpectedAspectRatio = _activeUnifiedPreset.Geometry.ExpectedHeight > 0
            ? _activeUnifiedPreset.Geometry.ExpectedWidth / (double)_activeUnifiedPreset.Geometry.ExpectedHeight
            : _activeUnifiedPreset.Geometry.ExpectedAspectRatio;

        if (_calReferenceRect.HasValue)
        {
            Rect r = _calReferenceRect.Value;
            _activeUnifiedPreset.Geometry.OuterRoiPixels = new Rectangle(r.X, r.Y, r.Width, r.Height);
        }

        _calPresetDirty = true;
    }

    private UnifiedSampleDetectionPreset CreateUnifiedPresetFromCurrentUi(string presetName)
    {
        SampleType sampleType = _cboCalSampleType.SelectedItem is SampleType st ? st : SampleType.RfGanWithTsv;
        var parameters = ReadParametersFromUi();
        var geometry = new SampleGeometrySettings
        {
            ExpectedWidth = parameters.ExpectedWidth,
            ExpectedHeight = parameters.ExpectedHeight,
            ExpectedWidthNorm = _calLoadedBitmap?.Width > 0 && parameters.ExpectedWidth > 0 ? parameters.ExpectedWidth / (double)_calLoadedBitmap.Width : 0,
            ExpectedHeightNorm = _calLoadedBitmap?.Height > 0 && parameters.ExpectedHeight > 0 ? parameters.ExpectedHeight / (double)_calLoadedBitmap.Height : 0,
            WidthTolerance = parameters.ExpectedWidth > 0 ? Math.Max(1, (int)Math.Round(parameters.ExpectedWidth * parameters.WidthTolerance)) : 0,
            HeightTolerance = parameters.ExpectedHeight > 0 ? Math.Max(1, (int)Math.Round(parameters.ExpectedHeight * parameters.HeightTolerance)) : 0,
            ExpectedAspectRatio = parameters.ExpectedHeight > 0 ? parameters.ExpectedWidth / (double)parameters.ExpectedHeight : 0,
            Orientation = parameters.ExpectedWidth >= parameters.ExpectedHeight ? "Horizontal" : "Vertical"
        };

        if (_calReferenceRect.HasValue)
        {
            Rect r = _calReferenceRect.Value;
            geometry.OuterRoiPixels = new Rectangle(r.X, r.Y, r.Width, r.Height);
            geometry.ReferenceImageWidth = _calLoadedBitmap?.Width ?? 0;
            geometry.ReferenceImageHeight = _calLoadedBitmap?.Height ?? 0;
            geometry.ReferenceImagePath = _calImagePath;
        }

        return new UnifiedSampleDetectionPreset
        {
            PresetName = presetName,
            SampleType = sampleType.ToString(),
            Description = "Unified preset created inside CV Model Designer.",
            Geometry = geometry,
            DetectionParameters = parameters,
            Visualization = new PresetVisualizationSettings
            {
                ShowOuterRoiOverlay = _chkOverlayFinal.Checked,
                ShowSpecialRoiOverlay = _chkOverlayTsv.Checked,
                ShowMaskOverlay = _chkOverlayMask.Checked
            }
        };
    }

    private void ApplyGeometryToUi(SampleGeometrySettings geometry)
    {
        bool oldSuppress = _calSuppressParameterEvents;
        _calSuppressParameterEvents = true;
        try
        {
            if (geometry.ExpectedWidth > 0)
                SetNumeric(_numExpectedWidth, geometry.ExpectedWidth);
            if (geometry.ExpectedHeight > 0)
                SetNumeric(_numExpectedHeight, geometry.ExpectedHeight);
            if (geometry.WidthTolerance > 0 && geometry.ExpectedWidth > 0)
                SetNumeric(_numWidthTolerance, geometry.WidthTolerance / (double)Math.Max(1, geometry.ExpectedWidth));
            if (geometry.HeightTolerance > 0 && geometry.ExpectedHeight > 0)
                SetNumeric(_numHeightTolerance, geometry.HeightTolerance / (double)Math.Max(1, geometry.ExpectedHeight));

            if (geometry.OuterRoiPixels is { Width: > 1, Height: > 1 } outer)
                _calReferenceRect = new Rect(outer.X, outer.Y, outer.Width, outer.Height);

            SpecialRelativeRoi? firstSpecial = geometry.SpecialRois.FirstOrDefault(r => r.Enabled);
            if (firstSpecial is not null)
            {
                int idx = _cboCalSpecialRoiType.Items.IndexOf(firstSpecial.Type);
                if (idx >= 0)
                    _cboCalSpecialRoiType.SelectedIndex = idx;
                _txtCalSpecialRoiName.Text = firstSpecial.Name;
            }
        }
        finally
        {
            _calSuppressParameterEvents = oldSuppress;
        }

        _picCalPreview.Invalidate();
    }

    private void _btnCalLoadImage_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Load one SAM image for calibration",
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|All files (*.*)|*.*"
        };

        if (!string.IsNullOrWhiteSpace(_txtCalImagePath.Text) && File.Exists(_txtCalImagePath.Text))
            dialog.InitialDirectory = Path.GetDirectoryName(_txtCalImagePath.Text);

        if (dialog.ShowDialog(this) == DialogResult.OK)
            LoadCalibrationImage(dialog.FileName);
    }

    private void LoadCalibrationImage(string path)
    {
        try
        {
            _calLoadedBitmap?.Dispose();
            _calLoadedBitmap = new Bitmap(path);
            _calImagePath = path;
            _txtCalImagePath.Text = path;
            _picCalPreview.Image = _calLoadedBitmap;
            _calLastResult?.Dispose();
            _calLastResult = null;
            _calReferenceRect = null;
            _calStageStrip.Controls.Clear();
            _txtCalMetrics.Clear();
            AppendCalLog($"Loaded {Path.GetFileName(path)} ({_calLoadedBitmap.Width} × {_calLoadedBitmap.Height}).");
            _lblCalStatus.Text = "Image loaded. Press Run / Apply or keep Live update enabled while tuning.";
            ScheduleCalibrationRun();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load image:\n" + ex.Message, "Calibration image", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void _btnCalApply_Click(object? sender, EventArgs e) => await RunCalibrationAsync();

    private void ScheduleCalibrationRun()
    {
        if (_calSuppressParameterEvents)
            return;

        if (!_chkCalLiveUpdate.Checked)
            return;

        _calLiveUpdateTimer.Stop();
        _calLiveUpdateTimer.Start();
    }

    private async Task RunCalibrationAsync()
    {
        if (string.IsNullOrWhiteSpace(_calImagePath) || !File.Exists(_calImagePath))
        {
            _lblCalStatus.Text = "Load one SAM image first.";
            return;
        }

        int runId = ++_calRunVersion;
        SynchronizeActivePresetFromUi();
        UnifiedSampleDetectionPreset? preset = GetActivePresetRuntimeCopy();
        SampleDetectionParameters p = GetEffectiveDetectionParameters();
        SampleType sampleType = _cboCalSampleType.SelectedItem is SampleType st ? st : SampleType.RfGanWithTsv;
        Rect? reference = _calReferenceRect;

        _btnCalApply.Enabled = false;
        _lblCalStatus.Text = "Running calibration pipeline...";
        AppendCalLog($"Detection started using preset: {(preset?.PresetName ?? "<default>")}");
        AppendCalLog($"Effective threshold mode: {p.ThresholdMode}; CLAHE enabled: {p.EnableClahe}; expected geometry: {p.ExpectedWidth}x{p.ExpectedHeight} +/- {p.WidthTolerance:P1}x{p.HeightTolerance:P1}");

        DetectionCalibrationResult result = await Task.Run(() => _calRunner.Run(_calImagePath, preset, sampleType, reference));
        if (runId != _calRunVersion)
        {
            result.Dispose();
            return;
        }

        _calLastResult?.Dispose();
        _calLastResult = result;
        _btnCalApply.Enabled = true;
        UpdateCalibrationPreviewImage();
        UpdateCalibrationMetrics();
        PopulateStageStrip(result);

        _lblCalStatus.Text = result.Success
            ? $"Done. Structural confidence {result.StructuralConfidence:P0}; candidates {result.CandidateCount}; ROI {RectText(result.FinalRect)}."
            : "Detection failed: " + result.FailureReason;
        AppendCalLog(result.Success ? _lblCalStatus.Text : result.FailureReason);
    }

    private void _cboCalPreset_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_calSuppressParameterEvents || _cboCalPreset.SelectedItem is not UnifiedSampleDetectionPreset preset)
            return;

        SetActiveUnifiedPreset(preset, updateUi: true, runIfLive: true);
    }

    private void _btnCalSavePreset_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export CV model JSON",
            Filter = "CV model package (*.json)|*.json",
            FileName = "rfgan_sam_cv_model_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json",
            AddExtension = true,
            DefaultExt = "json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            CvModelManifest model = BuildCvModelManifestFromDesigner(dialog.FileName);
            CvModelValidationResult validation = new CvModelValidator().Validate(model);
            if (!validation.IsValid)
            {
                MessageBox.Show(this,
                    "The model JSON was not exported because the current designer state is invalid:\n\n" + validation.ToDisplayText(),
                    "Export CV model JSON",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                AppendCalLog("Model export blocked by validation: " + string.Join(" | ", validation.Errors));
                return;
            }

            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(model, CvModelRegistry.CreateJsonOptions()));
            AppendCalLog("Exported full CV model JSON for CV Model Manager: " + dialog.FileName);
            AppendCalLog("Model validation: " + validation.ToDisplayText().Replace(Environment.NewLine, " | "));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export CV model JSON:\n" + ex.Message, "Export CV model JSON", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppendCalLog("CV model export failed: " + ex.Message);
        }
    }

    private CvModelManifest BuildCvModelManifestFromDesigner(string targetPath)
    {
        SynchronizeActivePresetFromUi();
        string name = Path.GetFileNameWithoutExtension(targetPath).Replace('_', ' ').Trim();
        if (string.IsNullOrWhiteSpace(name))
            name = "RF GaN SAM CV model";

        UnifiedSampleDetectionPreset preset = GetActivePresetRuntimeCopy() ?? CreateUnifiedPresetFromCurrentUi(name);
        preset = preset.Clone();
        preset.Id = Guid.NewGuid().ToString("N");
        preset.PresetName = name;
        preset.Description = "Full CV model package exported from CV Model Designer.";
        preset.IsBuiltIn = false;
        preset.IsLegacyWrapped = false;
        preset.UpdatedAt = DateTime.Now;
        preset.DetectionParameters = GetEffectiveDetectionParameters().Clone();
        PrepareDesignerGeometryForModelExport(preset);

        var manifest = new CvModelManifest
        {
            SchemaVersion = 1,
            ModelId = MakeDesignerModelId(name),
            ModelVersion = "designer-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
            DisplayName = name,
            Description = "Full CV model package exported from CV Model Designer. Includes processing parameters, sample geometry, TSV/special ROIs, and confidence policy.",
            BackendType = CvBackendTypes.ClassicalOpenCv,
            SampleType = preset.SampleType,
            MinimumAppVersion = "1.0.0",
            Author = Environment.UserName,
            CreatedAt = DateTime.Now,
            ImportedAt = DateTime.Now,
            SourceFile = targetPath,
            Status = "Draft",
            Parameters = preset.DetectionParameters.Clone(),
            UnifiedPreset = preset,
            AcceptancePolicy = CvModelAcceptancePolicy.CreateGeometryDominantDefault(),
            DiagnosticsPolicy = new CvModelDiagnosticsPolicy
            {
                SaveMetadataSidecar = true,
                SaveStagesByDefault = false,
                LockModelPerBatch = true
            },
            Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["exportedBy"] = "CV Model Designer",
                ["geometryConfidence"] = "Width and height are scored separately against resolution-normalized preset geometry.",
                ["sourceImage"] = _calImagePath ?? string.Empty
            }
        };
        manifest.ConfigHash = CvModelRegistry.ComputeManifestHash(manifest);
        return manifest;
    }

    private void PrepareDesignerGeometryForModelExport(UnifiedSampleDetectionPreset preset)
    {
        SampleGeometrySettings g = preset.Geometry;
        if (_calReferenceRect.HasValue)
        {
            Rect r = _calReferenceRect.Value;
            g.OuterRoiPixels = new Rectangle(r.X, r.Y, r.Width, r.Height);
            g.ExpectedWidth = r.Width;
            g.ExpectedHeight = r.Height;
        }
        else if (_calLastResult is { Success: true, FinalRect.Width: > 0, FinalRect.Height: > 0 })
        {
            Rect r = _calLastResult.FinalRect;
            g.ExpectedWidth = g.ExpectedWidth > 0 ? g.ExpectedWidth : r.Width;
            g.ExpectedHeight = g.ExpectedHeight > 0 ? g.ExpectedHeight : r.Height;
        }

        int refW = _calLoadedBitmap?.Width ?? g.ReferenceImageWidth;
        int refH = _calLoadedBitmap?.Height ?? g.ReferenceImageHeight;
        g.ReferenceImageWidth = Math.Max(1, refW);
        g.ReferenceImageHeight = Math.Max(1, refH);
        g.ReferenceImagePath = _calImagePath ?? g.ReferenceImagePath;

        if (g.ExpectedWidth <= 0)
            g.ExpectedWidth = preset.DetectionParameters.ExpectedWidth;
        if (g.ExpectedHeight <= 0)
            g.ExpectedHeight = preset.DetectionParameters.ExpectedHeight;

        g.ExpectedWidthNorm = g.ExpectedWidth > 0 ? g.ExpectedWidth / (double)Math.Max(1, g.ReferenceImageWidth) : 0;
        g.ExpectedHeightNorm = g.ExpectedHeight > 0 ? g.ExpectedHeight / (double)Math.Max(1, g.ReferenceImageHeight) : 0;
        g.WidthTolerance = g.ExpectedWidth > 0 ? Math.Max(1, (int)Math.Round(g.ExpectedWidth * Math.Clamp(preset.DetectionParameters.WidthTolerance, 0.02, 2.0))) : 0;
        g.HeightTolerance = g.ExpectedHeight > 0 ? Math.Max(1, (int)Math.Round(g.ExpectedHeight * Math.Clamp(preset.DetectionParameters.HeightTolerance, 0.02, 2.0))) : 0;
        g.ExpectedAspectRatio = g.ExpectedHeight > 0 ? g.ExpectedWidth / (double)g.ExpectedHeight : 0;
        g.Orientation = g.ExpectedWidth >= g.ExpectedHeight ? "Horizontal" : "Vertical";

        preset.DetectionParameters.ExpectedWidth = g.ExpectedWidth;
        preset.DetectionParameters.ExpectedHeight = g.ExpectedHeight;
        preset.DetectionParameters.WidthTolerance = g.ExpectedWidth > 0 ? g.WidthTolerance / (double)Math.Max(1, g.ExpectedWidth) : preset.DetectionParameters.WidthTolerance;
        preset.DetectionParameters.HeightTolerance = g.ExpectedHeight > 0 ? g.HeightTolerance / (double)Math.Max(1, g.ExpectedHeight) : preset.DetectionParameters.HeightTolerance;
    }

    private static string MakeDesignerModelId(string displayName)
    {
        string raw = displayName.Trim().ToLowerInvariant();
        var sb = new StringBuilder("designer-");
        foreach (char c in raw)
        {
            if (char.IsLetterOrDigit(c)) sb.Append(c);
            else if (c is '-' or '_' or ' ') sb.Append('-');
        }
        string id = sb.ToString().Trim('-');
        while (id.Contains("--", StringComparison.Ordinal)) id = id.Replace("--", "-");
        return id.Length <= "designer-".Length ? "designer-rfgan-sam-model" : id;
    }

    private void _btnCalLoadPreset_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Load unified detection preset JSON",
            Filter = "Detection preset (*.json)|*.json|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        UnifiedSampleDetectionPreset? preset = UnifiedSampleDetectionPresetStore.ImportJson(dialog.FileName);
        if (preset is null)
        {
            MessageBox.Show(this, "Could not load preset JSON.", "Load preset", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        PresetManager.InvalidateCache();
        _activeUnifiedPreset = preset.Clone();
        LoadCalibrationPresets();
        int index = _calPresets.FindIndex(p => p.Id == preset.Id);
        if (index >= 0)
            _cboCalPreset.SelectedIndex = index;
        SetActiveUnifiedPreset(preset, updateUi: true, runIfLive: true);
        AppendCalLog("Imported unified preset: " + preset.PresetName);
    }

    private void _btnCalResetDefaults_Click(object? sender, EventArgs e)
    {
        _activeUnifiedPreset = CreateUnifiedPresetFromCurrentUi("Balanced runtime default");
        _activeUnifiedPreset.DetectionParameters = SampleDetectionParameters.CreateDefault();
        ApplyParametersToUi(_activeUnifiedPreset.DetectionParameters);
        _calPresetDirty = true;
        AppendCalLog("Reset parameters to Balanced defaults in the active runtime preset.");
        ScheduleCalibrationRun();
    }

    private void _btnCalExportAll_Click(object? sender, EventArgs e)
    {
        if (_calLastResult is null)
        {
            MessageBox.Show(this, "Run the calibration pipeline first.", "Export all steps", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new FolderBrowserDialog
        {
            Description = "Choose an output folder for all calibration stages"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        string root = Path.Combine(dialog.SelectedPath, "SampleDetectionCalibration_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        try
        {
            UnifiedSampleDetectionPreset? preset = _calLastResult.ActivePresetSnapshot?.Clone() ?? GetActivePresetRuntimeCopy();
            SampleDetectionParameters effective = _calLastResult.EffectiveDetectionParameters?.Clone() ?? GetEffectiveDetectionParameters();
            if (preset is not null)
                preset.DetectionParameters = effective.Clone();
            ParameterizedSampleDetectionRunner.ExportAll(root, _calLastResult, effective, preset);
            AppendCalLog("Exported calibration package with active unified preset: " + root);
            OpenFile(root);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export calibration stages:\n" + ex.Message, "Export all steps", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void _btnCalDrawReference_Click(object? sender, EventArgs e)
    {
        if (_calLoadedBitmap is null)
        {
            MessageBox.Show(this, "Load an image first.", "Reference ROI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _calDrawingReference = true;
        _calDrawingSpecialRoi = false;
        _calReferenceDrag = false;
        _lblCalStatus.Text = "Reference drawing enabled: drag a rectangle on the preview image.";
    }

    private void _btnCalClearReference_Click(object? sender, EventArgs e)
    {
        _calReferenceRect = null;
        _calDrawingReference = false;
        _calDrawingSpecialRoi = false;
        if (_activeUnifiedPreset is not null)
        {
            _activeUnifiedPreset.Geometry.OuterRoiPixels = null;
            _calPresetDirty = true;
        }
        _picCalPreview.Invalidate();
        ScheduleCalibrationRun();
    }

    private void _btnCalDrawSpecialRoi_Click(object? sender, EventArgs e)
    {
        if (_calLoadedBitmap is null)
        {
            MessageBox.Show(this, "Load an image first.", "Special ROI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _calDrawingSpecialRoi = true;
        _calDrawingReference = false;
        _calReferenceDrag = false;
        _lblCalStatus.Text = "Special ROI drawing enabled: drag the TSV/ActiveDie/Exclusion region on the preview image.";
    }

    private void _btnCalClearSpecialRois_Click(object? sender, EventArgs e)
    {
        _activeUnifiedPreset ??= CreateUnifiedPresetFromCurrentUi("Runtime balanced preset");
        _activeUnifiedPreset.Geometry.SpecialRois.Clear();
        _calPresetDirty = true;
        AppendCalLog("Cleared special ROI list in active runtime preset.");
        _picCalPreview.Invalidate();
        ScheduleCalibrationRun();
    }

    private void _calOverlayChanged(object? sender, EventArgs e) => _picCalPreview.Invalidate();

    private void _picCalPreview_Paint(object? sender, PaintEventArgs e)
    {
        if (_calLoadedBitmap is null)
            return;

        RectangleF imageRect = GetZoomedImageBounds(_picCalPreview, _calLoadedBitmap);
        if (imageRect.Width <= 1 || imageRect.Height <= 1)
            return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        if (_calLastResult is not null && _calLastResult.Success)
        {
            if (_chkOverlayMask.Checked && _calLastResult.FinalRect.Width > 0)
            {
                using var brush = new SolidBrush(Color.FromArgb(45, Color.Lime));
                e.Graphics.FillRectangle(brush, ImageRectToScreen(_calLastResult.FinalRect, imageRect, _calLoadedBitmap));
            }

            DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calLastResult.InitialCandidateRect, Color.Orange, _chkOverlayInitial.Checked, "initial");
            DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calLastResult.ProjectionRect, Color.DeepSkyBlue, _chkOverlayProjection.Checked, "projection");
            DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calLastResult.EdgeSnappedRect, Color.Magenta, _chkOverlayEdge.Checked, "edge");
            DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calLastResult.FinalRect, Color.Lime, _chkOverlayFinal.Checked, "final");
            if (_calLastResult.SpecialRois.Count > 0)
            {
                foreach (SpecialAbsoluteRoiResult special in _calLastResult.SpecialRois)
                    DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, special.Rect, Color.Red, _chkOverlayTsv.Checked, special.Name);
            }
            else if (_calLastResult.TsvRect.HasValue)
            {
                DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calLastResult.TsvRect.Value, Color.Red, _chkOverlayTsv.Checked, "TSV");
            }
        }

        if (_calReferenceRect.HasValue)
            DrawRoi(e.Graphics, imageRect, _calLoadedBitmap, _calReferenceRect.Value, Color.White, _chkOverlayReference.Checked, "reference");

        if (_calReferenceDrag)
        {
            Color dragColor = _calDrawingSpecialRoi ? Color.Red : Color.White;
            using var pen = new Pen(dragColor, 2) { DashStyle = DashStyle.Dash };
            Rectangle drag = MakeDrawingRect(_calReferenceMouseDown, _calReferenceMouseCurrent);
            e.Graphics.DrawRectangle(pen, drag);
        }
    }

    private void DrawRoi(Graphics g, RectangleF imageRect, Bitmap bitmap, Rect rect, Color color, bool visible, string label)
    {
        if (!visible || rect.Width <= 0 || rect.Height <= 0)
            return;
        RectangleF r = ImageRectToScreen(rect, imageRect, bitmap);
        using var pen = new Pen(color, 2);
        g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        using var brush = new SolidBrush(color);
        g.DrawString(label, Font, brush, r.X + 3, Math.Max(imageRect.Top + 2, r.Y - 18));
    }

    private void _picCalPreview_MouseDown(object? sender, MouseEventArgs e)
    {
        if ((!_calDrawingReference && !_calDrawingSpecialRoi) || _calLoadedBitmap is null || e.Button != MouseButtons.Left)
            return;
        _calReferenceDrag = true;
        _calReferenceMouseDown = e.Location;
        _calReferenceMouseCurrent = e.Location;
        _picCalPreview.Invalidate();
    }

    private void _picCalPreview_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!_calReferenceDrag)
            return;
        _calReferenceMouseCurrent = e.Location;
        _picCalPreview.Invalidate();
    }

    private void _picCalPreview_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_calReferenceDrag || _calLoadedBitmap is null)
            return;
        _calReferenceDrag = false;
        _calReferenceMouseCurrent = e.Location;

        Rectangle screenRect = MakeDrawingRect(_calReferenceMouseDown, _calReferenceMouseCurrent);
        RectangleF imageBounds = GetZoomedImageBounds(_picCalPreview, _calLoadedBitmap);
        Rect? imgRect = ScreenRectToImageRect(screenRect, imageBounds, _calLoadedBitmap);
        if (imgRect.HasValue && imgRect.Value.Width > 3 && imgRect.Value.Height > 3)
        {
            if (_calDrawingSpecialRoi)
            {
                SaveDrawnSpecialRoiToActivePreset(imgRect.Value);
                _calDrawingSpecialRoi = false;
            }
            else
            {
                _calReferenceRect = imgRect.Value;
                _calDrawingReference = false;
                AppendCalLog("Outer/reference ROI: " + RectText(_calReferenceRect.Value));
                SynchronizeActivePresetFromUi();
            }
            ScheduleCalibrationRun();
        }
        _picCalPreview.Invalidate();
    }

    private void SaveDrawnSpecialRoiToActivePreset(Rect specialRect)
    {
        _activeUnifiedPreset ??= CreateUnifiedPresetFromCurrentUi("Runtime balanced preset");

        Rect? outer = _calReferenceRect;
        if ((!outer.HasValue || outer.Value.Width <= 0 || outer.Value.Height <= 0) && _calLastResult is { Success: true, FinalRect.Width: > 0, FinalRect.Height: > 0 })
            outer = _calLastResult.FinalRect;
        if ((!outer.HasValue || outer.Value.Width <= 0 || outer.Value.Height <= 0) && _activeUnifiedPreset.Geometry.OuterRoiPixels is { Width: > 0, Height: > 0 } storedOuter)
            outer = new Rect(storedOuter.X, storedOuter.Y, storedOuter.Width, storedOuter.Height);

        if (!outer.HasValue || outer.Value.Width <= 0 || outer.Value.Height <= 0)
        {
            MessageBox.Show(this, "Draw or detect the outer sample ROI before saving a special ROI.", "Special ROI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string type = _cboCalSpecialRoiType.SelectedItem?.ToString() ?? "TSV";
        string name = string.IsNullOrWhiteSpace(_txtCalSpecialRoiName.Text) ? type : _txtCalSpecialRoiName.Text.Trim();
        SpecialRelativeRoi relative = UnifiedPresetGeometryHelper.ConvertAbsoluteSpecialRoiToRelative(outer.Value, specialRect, name, type);

        int existingIndex = _activeUnifiedPreset.Geometry.SpecialRois.FindIndex(r =>
            r.Name.Equals(relative.Name, StringComparison.OrdinalIgnoreCase) &&
            r.Type.Equals(relative.Type, StringComparison.OrdinalIgnoreCase));
        if (existingIndex >= 0)
            _activeUnifiedPreset.Geometry.SpecialRois[existingIndex] = relative;
        else
            _activeUnifiedPreset.Geometry.SpecialRois.Add(relative);

        _calPresetDirty = true;
        AppendCalLog($"Special ROI [{relative.Type}] {relative.Name} saved relative to outer ROI. Absolute draw: {RectText(specialRect)}");
    }

    private void UpdateCalibrationPreviewImage()
    {
        _calPreviewBitmap?.Dispose();
        _calPreviewBitmap = null;
        _picCalPreview.Image = _calLoadedBitmap;
        _picCalPreview.Invalidate();
    }

    private void PopulateStageStrip(DetectionCalibrationResult result)
    {
        foreach (Control c in _calStageStrip.Controls)
            DisposeControlImages(c);
        _calStageStrip.Controls.Clear();

        foreach (DetectionStageImage stage in result.Stages.OrderBy(s => s.Order))
        {
            var card = new Panel
            {
                Width = 170,
                Height = 170,
                BackColor = Color.FromArgb(31, 41, 55),
                Margin = new Padding(6),
                Padding = new Padding(6)
            };
            card.Paint += PaintCardBorder;

            var title = new Label
            {
                Text = $"{stage.Order:00}. {stage.Title}",
                ForeColor = TextMain,
                Location = new DrawingPoint(6, 6),
                Size = new DrawingSize(158, 30),
                Font = new Font("Segoe UI Semibold", 8F, FontStyle.Bold)
            };
            var pic = new PictureBox
            {
                Location = new DrawingPoint(6, 40),
                Size = new DrawingSize(158, 92),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black,
                Image = MatToBitmap(stage.Image, 158, 92)
            };
            var caption = new Label
            {
                Text = stage.Caption,
                ForeColor = TextMuted,
                Location = new DrawingPoint(6, 136),
                Size = new DrawingSize(158, 30)
            };
            pic.DoubleClick += (_, _) => ShowStageImage(stage);
            card.Controls.AddRange(new Control[] { title, pic, caption });
            _calStageStrip.Controls.Add(card);
        }
    }

    private void ShowStageImage(DetectionStageImage stage)
    {
        _calPreviewBitmap?.Dispose();
        _calPreviewBitmap = MatToBitmap(stage.Image, Math.Max(300, stage.Image.Cols), Math.Max(300, stage.Image.Rows));
        _picCalPreview.Image = _calPreviewBitmap;
        _lblCalStatus.Text = $"Previewing stage {stage.Order:00}: {stage.Title}. Click Run / Apply or a thumbnail to continue reviewing.";
    }

    private void UpdateCalibrationMetrics()
    {
        DetectionCalibrationResult? r = _calLastResult;
        if (r is null)
        {
            _txtCalMetrics.Clear();
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("Structural confidence, not statistical probability.");
        sb.AppendLine();
        sb.AppendLine($"Success: {r.Success}");
        if (!r.Success)
            sb.AppendLine($"Failure: {r.FailureReason}");
        sb.AppendLine($"Active preset: {(string.IsNullOrWhiteSpace(r.ActivePresetName) ? "<default>" : r.ActivePresetName)}");
        sb.AppendLine($"Confidence: {r.StructuralConfidence:P1}");
        sb.AppendLine($"Candidates: {r.CandidateCount}");
        sb.AppendLine($"Selected score: {r.SelectedCandidateScore:F3}");
        sb.AppendLine($"ROI x/y/w/h: {RectText(r.FinalRect)}");
        sb.AppendLine($"ROI area: {r.RoiArea:F0} px²");
        sb.AppendLine($"Aspect ratio: {r.AspectRatio:F3}");
        sb.AppendLine($"Rectangularity: {r.Rectangularity:F3}");
        sb.AppendLine($"Solidity: {r.Solidity:F3}");
        sb.AppendLine($"Edge strength: {r.EdgeStrength:F3}");
        sb.AppendLine($"Mask pixels: {r.MaskPixelCount}");
        sb.AppendLine($"TSV ROI available: {(r.TsvAvailable ? "yes" : "no")}");
        if (r.TsvRect.HasValue)
            sb.AppendLine($"TSV x/y/w/h: {RectText(r.TsvRect.Value)}");
        if (r.SpecialRois.Count > 0)
        {
            foreach (SpecialAbsoluteRoiResult special in r.SpecialRois)
                sb.AppendLine($"Special ROI [{special.Type}] {special.Name}: {RectText(special.Rect)}");
        }
        sb.AppendLine($"Processing time: {r.ProcessingTimeMs} ms");
        sb.AppendLine();

        if (r.Comparison is { HasReference: true } m)
        {
            sb.AppendLine("Reference ROI comparison");
            sb.AppendLine($"IoU: {m.IoU:P1}");
            sb.AppendLine($"Center error: {m.CenterErrorPixels:F1} px");
            sb.AppendLine($"Width error: {m.WidthErrorPixels:F1} px");
            sb.AppendLine($"Height error: {m.HeightErrorPixels:F1} px");
            sb.AppendLine($"Boundary error: {m.BoundaryErrorPixels:F1} px");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("Reference ROI comparison: none");
            sb.AppendLine();
        }

        if (r.ConfidenceEvolution.Count > 0)
        {
            sb.AppendLine("Confidence evolution");
            foreach (DetectionConfidencePoint p in r.ConfidenceEvolution)
                sb.AppendLine($"S{p.Stage}: {p.Name} = {p.Confidence:P1}, ROI {RectText(p.Roi)}");
            sb.AppendLine();
        }

        foreach (string warning in r.Warnings)
            sb.AppendLine("Warning: " + warning);

        _txtCalMetrics.Text = sb.ToString();
    }

    private SampleDetectionParameters ReadParametersFromUi()
    {
        return new SampleDetectionParameters
        {
            NormalizeMode = GetCombo(_cboNormMode, SampleDetectionNormalizeMode.MinMax),
            LowerPercentile = (double)_numNormLow.Value,
            UpperPercentile = (double)_numNormHigh.Value,
            InvertImage = _chkNormInvert.Checked,
            EnableClahe = _chkClahe.Checked,
            ClaheClipLimit = (double)_numClaheClip.Value,
            ClaheTileGridSize = (int)_numClaheTile.Value,
            BlurType = GetCombo(_cboBlurType, SampleDetectionBlurType.Gaussian),
            BlurKernelSize = (int)_numBlurKernel.Value,
            BlurSigma = (double)_numBlurSigma.Value,
            ThresholdMode = GetCombo(_cboThresholdMode, SampleDetectionThresholdMode.Otsu),
            ThresholdOffset = (double)_numThresholdOffset.Value,
            ManualThresholdValue = (int)_numManualThreshold.Value,
            AdaptiveBlockSize = (int)_numAdaptiveBlock.Value,
            AdaptiveC = (double)_numAdaptiveC.Value,
            InvertThreshold = _chkThresholdInvert.Checked,
            AutoInvertThreshold = _chkAutoInvert.Checked,
            OpenKernelSize = (int)_numOpenKernel.Value,
            CloseKernelSize = (int)_numCloseKernel.Value,
            OpenIterations = (int)_numOpenIter.Value,
            CloseIterations = (int)_numCloseIter.Value,
            KernelShape = GetCombo(_cboKernelShape, SampleDetectionKernelShape.Rect),
            FillHoles = _chkFillHoles.Checked,
            MinAreaFraction = (double)_numMinAreaFrac.Value,
            MaxAreaFraction = (double)_numMaxAreaFrac.Value,
            MinWidth = (int)_numMinWidth.Value,
            MinHeight = (int)_numMinHeight.Value,
            MinSolidity = (double)_numMinSolidity.Value,
            MinRectangularity = (double)_numMinRectangularity.Value,
            AspectRatioMin = (double)_numAspectMin.Value,
            AspectRatioMax = (double)_numAspectMax.Value,
            RejectBorderTouching = _chkRejectBorder.Checked,
            BorderMargin = (int)_numBorderMargin.Value,
            AreaWeight = (double)_numAreaWeight.Value,
            AspectRatioWeight = (double)_numAspectWeight.Value,
            RectangularityWeight = (double)_numRectWeight.Value,
            SolidityWeight = (double)_numSolidityWeight.Value,
            CenterWeight = (double)_numCenterWeight.Value,
            EdgeStrengthWeight = (double)_numEdgeWeight.Value,
            PresetFitWeight = (double)_numPresetFitWeight.Value,
            TsvStructureWeight = (double)_numTsvWeight.Value,
            OversizePenalty = (double)_numOversizePenalty.Value,
            BorderPenalty = (double)_numBorderPenalty.Value,
            TopBandPenalty = (double)_numTopBandPenalty.Value,
            EnableProjectionRefinement = _chkProjection.Checked,
            OccupancyThreshold = (double)_numOccThreshold.Value,
            ProfileSmoothingWindow = (int)_numProfileSmooth.Value,
            MinimumRunLength = (int)_numMinRun.Value,
            MaxShrinkFractionPerSide = (double)_numMaxShrink.Value,
            PaddingAfterProjection = (int)_numProjectionPadding.Value,
            EnablePresetSnap = _chkPresetSnap.Checked,
            ExpectedWidth = (int)_numExpectedWidth.Value,
            ExpectedHeight = (int)_numExpectedHeight.Value,
            WidthTolerance = (double)_numWidthTolerance.Value,
            HeightTolerance = (double)_numHeightTolerance.Value,
            SearchRadius = (int)_numSearchRadius.Value,
            SnapStrength = (double)_numSnapStrength.Value,
            EnableEdgeSnap = _chkEdgeSnap.Checked,
            GradientMethod = GetCombo(_cboGradientMethod, SampleDetectionGradientMethod.Sobel),
            SearchBandWidth = (int)_numSearchBand.Value,
            MaxSnapDistance = (int)_numMaxSnapDist.Value,
            EdgeThreshold = (double)_numEdgeThreshold.Value,
            EdgeProfileSmoothing = (int)_numEdgeSmooth.Value,
            PaddingAfterSnap = (int)_numEdgePadding.Value,
            InwardOnly = _chkInwardOnly.Checked,
            FinalPadding = (int)_numFinalPadding.Value,
            ClipToImageBounds = _chkClipBounds.Checked,
            MaskType = GetCombo(_cboMaskType, SampleDetectionMaskType.AxisAlignedRectangle)
        };
    }

    private void ApplyParametersToUi(SampleDetectionParameters p)
    {
        bool oldSuppress = _calSuppressParameterEvents;
        _calSuppressParameterEvents = true;
        try
        {
            _cboNormMode.SelectedItem = p.NormalizeMode;
            SetNumeric(_numNormLow, p.LowerPercentile); SetNumeric(_numNormHigh, p.UpperPercentile); _chkNormInvert.Checked = p.InvertImage;
            _chkClahe.Checked = p.EnableClahe; SetNumeric(_numClaheClip, p.ClaheClipLimit); SetNumeric(_numClaheTile, p.ClaheTileGridSize);
            _cboBlurType.SelectedItem = p.BlurType; SetNumeric(_numBlurKernel, p.BlurKernelSize); SetNumeric(_numBlurSigma, p.BlurSigma);
            _cboThresholdMode.SelectedItem = p.ThresholdMode; SetNumeric(_numThresholdOffset, p.ThresholdOffset); SetNumeric(_numManualThreshold, p.ManualThresholdValue); SetNumeric(_numAdaptiveBlock, p.AdaptiveBlockSize); SetNumeric(_numAdaptiveC, p.AdaptiveC); _chkThresholdInvert.Checked = p.InvertThreshold; _chkAutoInvert.Checked = p.AutoInvertThreshold;
            SetNumeric(_numOpenKernel, p.OpenKernelSize); SetNumeric(_numCloseKernel, p.CloseKernelSize); SetNumeric(_numOpenIter, p.OpenIterations); SetNumeric(_numCloseIter, p.CloseIterations); _cboKernelShape.SelectedItem = p.KernelShape; _chkFillHoles.Checked = p.FillHoles;
            SetNumeric(_numMinAreaFrac, p.MinAreaFraction); SetNumeric(_numMaxAreaFrac, p.MaxAreaFraction); SetNumeric(_numMinWidth, p.MinWidth); SetNumeric(_numMinHeight, p.MinHeight); SetNumeric(_numMinSolidity, p.MinSolidity); SetNumeric(_numMinRectangularity, p.MinRectangularity); SetNumeric(_numAspectMin, p.AspectRatioMin); SetNumeric(_numAspectMax, p.AspectRatioMax); _chkRejectBorder.Checked = p.RejectBorderTouching; SetNumeric(_numBorderMargin, p.BorderMargin);
            SetNumeric(_numAreaWeight, p.AreaWeight); SetNumeric(_numAspectWeight, p.AspectRatioWeight); SetNumeric(_numRectWeight, p.RectangularityWeight); SetNumeric(_numSolidityWeight, p.SolidityWeight); SetNumeric(_numCenterWeight, p.CenterWeight); SetNumeric(_numEdgeWeight, p.EdgeStrengthWeight); SetNumeric(_numPresetFitWeight, p.PresetFitWeight); SetNumeric(_numTsvWeight, p.TsvStructureWeight); SetNumeric(_numOversizePenalty, p.OversizePenalty); SetNumeric(_numBorderPenalty, p.BorderPenalty); SetNumeric(_numTopBandPenalty, p.TopBandPenalty);
            _chkProjection.Checked = p.EnableProjectionRefinement; SetNumeric(_numOccThreshold, p.OccupancyThreshold); SetNumeric(_numProfileSmooth, p.ProfileSmoothingWindow); SetNumeric(_numMinRun, p.MinimumRunLength); SetNumeric(_numMaxShrink, p.MaxShrinkFractionPerSide); SetNumeric(_numProjectionPadding, p.PaddingAfterProjection);
            _chkPresetSnap.Checked = p.EnablePresetSnap; SetNumeric(_numExpectedWidth, p.ExpectedWidth); SetNumeric(_numExpectedHeight, p.ExpectedHeight); SetNumeric(_numWidthTolerance, p.WidthTolerance); SetNumeric(_numHeightTolerance, p.HeightTolerance); SetNumeric(_numSearchRadius, p.SearchRadius); SetNumeric(_numSnapStrength, p.SnapStrength);
            _chkEdgeSnap.Checked = p.EnableEdgeSnap; _cboGradientMethod.SelectedItem = p.GradientMethod; SetNumeric(_numSearchBand, p.SearchBandWidth); SetNumeric(_numMaxSnapDist, p.MaxSnapDistance); SetNumeric(_numEdgeThreshold, p.EdgeThreshold); SetNumeric(_numEdgeSmooth, p.EdgeProfileSmoothing); SetNumeric(_numEdgePadding, p.PaddingAfterSnap); _chkInwardOnly.Checked = p.InwardOnly;
            SetNumeric(_numFinalPadding, p.FinalPadding); _chkClipBounds.Checked = p.ClipToImageBounds; _cboMaskType.SelectedItem = p.MaskType;
        }
        finally
        {
            _calSuppressParameterEvents = oldSuppress;
        }
    }

    private static T GetCombo<T>(ComboBox combo, T fallback) where T : struct
        => combo.SelectedItem is T value ? value : fallback;

    private static void SetNumeric(NumericUpDown n, double value)
    {
        decimal d = (decimal)value;
        if (d < n.Minimum) d = n.Minimum;
        if (d > n.Maximum) d = n.Maximum;
        n.Value = d;
    }

    private static string RectText(Rect r) => $"{r.X},{r.Y},{r.Width},{r.Height}";

    private void AppendCalLog(string message)
    {
        _txtCalLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private static Bitmap MatToBitmap(Mat mat, int maxW, int maxH)
    {
        using Mat bgr = mat.Channels() == 1 ? mat.CvtColor(ColorConversionCodes.GRAY2BGR) : mat.Clone();
        Cv2.ImEncode(".png", bgr, out byte[] encoded);
        using var ms = new MemoryStream(encoded);
        using var original = new Bitmap(ms);
        double scale = Math.Min(maxW / (double)original.Width, maxH / (double)original.Height);
        scale = Math.Min(1.0, Math.Max(0.02, scale));
        int w = Math.Max(1, (int)Math.Round(original.Width * scale));
        int h = Math.Max(1, (int)Math.Round(original.Height * scale));
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Black);
        g.DrawImage(original, 0, 0, w, h);
        return bmp;
    }

    private static RectangleF GetZoomedImageBounds(PictureBox box, Image image)
    {
        if (image.Width <= 0 || image.Height <= 0 || box.Width <= 0 || box.Height <= 0)
            return RectangleF.Empty;
        float imageRatio = image.Width / (float)image.Height;
        float boxRatio = box.Width / (float)box.Height;
        if (boxRatio > imageRatio)
        {
            float h = box.Height;
            float w = h * imageRatio;
            return new RectangleF((box.Width - w) / 2f, 0, w, h);
        }
        else
        {
            float w = box.Width;
            float h = w / imageRatio;
            return new RectangleF(0, (box.Height - h) / 2f, w, h);
        }
    }

    private static RectangleF ImageRectToScreen(Rect rect, RectangleF imageBounds, Image image)
    {
        float sx = imageBounds.Width / image.Width;
        float sy = imageBounds.Height / image.Height;
        return new RectangleF(
            imageBounds.Left + rect.X * sx,
            imageBounds.Top + rect.Y * sy,
            rect.Width * sx,
            rect.Height * sy);
    }

    private static Rect? ScreenRectToImageRect(Rectangle screen, RectangleF imageBounds, Image image)
    {
        RectangleF clipped = RectangleF.Intersect(new RectangleF(screen.X, screen.Y, screen.Width, screen.Height), imageBounds);
        if (clipped.Width < 2 || clipped.Height < 2)
            return null;
        double sx = image.Width / (double)imageBounds.Width;
        double sy = image.Height / (double)imageBounds.Height;
        int x = (int)Math.Round((clipped.Left - imageBounds.Left) * sx);
        int y = (int)Math.Round((clipped.Top - imageBounds.Top) * sy);
        int w = (int)Math.Round(clipped.Width * sx);
        int h = (int)Math.Round(clipped.Height * sy);
        return new Rect(Math.Clamp(x, 0, image.Width - 1), Math.Clamp(y, 0, image.Height - 1), Math.Max(1, Math.Min(w, image.Width - x)), Math.Max(1, Math.Min(h, image.Height - y)));
    }

    private static Rectangle MakeDrawingRect(DrawingPoint a, DrawingPoint b)
    {
        int x = Math.Min(a.X, b.X);
        int y = Math.Min(a.Y, b.Y);
        int w = Math.Abs(a.X - b.X);
        int h = Math.Abs(a.Y - b.Y);
        return new Rectangle(x, y, w, h);
    }
}
