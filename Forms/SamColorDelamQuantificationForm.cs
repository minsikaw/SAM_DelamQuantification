using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DrawingPoint = System.Drawing.Point;
using DrawingRectangle = System.Drawing.Rectangle;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SamColorDelamQuantificationForm : Form
{
    private readonly SampleEntry _sample;
    private readonly SampleType _sampleType;
    private readonly string? _projectRoot;
    private readonly string _imagePath;

    private Bitmap _source;
    private Bitmap? _display;
    private SamDetectionResult? _detection;
    private ColorDelamQuantificationSettings _settings = new();
    private ColorDelamQuantificationResult? _lastResult;

    private bool _pickMode;
    private bool _drawingRect;
    private DrawingPoint _rectStart;
    private DrawingRectangle _manualRect = DrawingRectangle.Empty;
    private readonly List<DrawingPoint> _polygon = new();
    private double _zoomFactor = 1.0;

    private static readonly Color UiBg = Color.FromArgb(15, 23, 42);
    private static readonly Color UiPanel = Color.FromArgb(17, 24, 39);
    private static readonly Color UiCard = Color.FromArgb(31, 41, 55);
    private static readonly Color UiCardAlt = Color.FromArgb(39, 52, 71);
    private static readonly Color UiBorder = Color.FromArgb(55, 65, 81);
    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiAccent = Color.FromArgb(34, 211, 238);
    private static readonly Color UiAccentDark = Color.FromArgb(8, 145, 178);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);

    public CompositeRenderResult? SavedCompositeResult { get; private set; }

    public SamColorDelamQuantificationForm(SampleEntry sample, SampleType sampleType, string? projectRoot)
    {
        _sample = sample ?? throw new ArgumentNullException(nameof(sample));
        _sampleType = sampleType;
        _projectRoot = projectRoot;
        _imagePath = sample.RawPath ?? throw new ArgumentException("Selected sample has no raw image path.", nameof(sample));

        _source = LoadBitmapUnlocked(_imagePath);

        InitializeComponent();
        AppLogger.Info("SamColorDelamQuantificationForm", "Constructed. Project={Project}, Position={Position}, SampleType={SampleType}, ImagePath={ImagePath}, ProjectRoot={ProjectRoot}",
            _sample.Project, _sample.Position, _sampleType, _imagePath, _projectRoot ?? "(none)");
        ConfigureUiAfterDesigner();
        DetectSampleRoi();
        RefreshSettingsFromUi();
        UpdateDisplayImage(recalculate: false);
        UpdateStatus("Pick a bright defect/void color, then choose an ROI and run quantification.");
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("SamColorDelamQuantificationForm", "Form loaded. Position={Position}, ImagePath={ImagePath}, DetectionSuccess={DetectionSuccess}",
            _sample.Position, _imagePath, _detection?.Success);
    }

    private void ConfigureUiAfterDesigner()
    {
        Text = "SAM Color-Based Delamination Quantifier";
        lblSubtitle.Text = $"{_sample.Position}  •  {Path.GetFileName(_imagePath)}";
        SetColorFormWorkflow(GuidedWorkflowStep.DefectQuantification, false);

        _picture.MouseClick += Picture_MouseClick;
        _picture.MouseDown += Picture_MouseDown;
        _picture.MouseMove += Picture_MouseMove;
        _picture.MouseUp += Picture_MouseUp;
        _picture.Paint += Picture_Paint;

        ConfigureTrack(_zoom, 25, 400, 100);
        _zoom.TickFrequency = 25;
        _zoom.Scroll += (_, _) =>
        {
            _zoomFactor = _zoom.Value / 100.0;
            ResizePictureToZoom();
        };

        _rbFull.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _rbDetected.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _rbManual.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _rbIntersect.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _rbTsv.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _rbTsvIntersect.CheckedChanged += (_, _) => RecalculatePreviewSafe();

        _cboManualShape.Items.Clear();
        _cboManualShape.Items.AddRange(new object[] { "Rectangle", "Polygon" });
        _cboManualShape.SelectedIndex = 0;
        _cboManualShape.SelectedIndexChanged += (_, _) =>
        {
            _manualRect = DrawingRectangle.Empty;
            _polygon.Clear();
            UpdateManualRoiButtons();
            RecalculatePreviewSafe();
        };

        _btnClearRoi.Click += (_, _) =>
        {
            AppLogger.Info("SamColorDelamQuantificationForm", "Manual ROI cleared. Position={Position}", _sample.Position);
            _manualRect = DrawingRectangle.Empty;
            _polygon.Clear();
            UpdateManualRoiButtons();
            RecalculatePreviewSafe();
        };

        _btnFinishPolygon.Click += (_, _) =>
        {
            AppLogger.Info("SamColorDelamQuantificationForm", "Finish polygon clicked. Position={Position}, PointCount={PointCount}", _sample.Position, _polygon.Count);
            UpdateStatus(_polygon.Count >= 3 ? "Polygon ROI finished. Run quantification or adjust color tolerance." : "Add at least three polygon points.");
            RecalculatePreviewSafe();
        };

        _btnPickColor.Click += (_, _) =>
        {
            AppLogger.Info("SamColorDelamQuantificationForm", "Pick color clicked. Position={Position}", _sample.Position);
            _pickMode = true;
            _picture.Cursor = Cursors.Cross;
            UpdateStatus("Click a bright defect/void pixel in the image.");
        };

        ConfigureTrack(_hue, 0, 60, 14);
        ConfigureTrack(_sat, 0, 255, 90);
        ConfigureTrack(_val, 0, 255, 115);
        ConfigureTrack(_minVal, 0, 255, 120);
        ConfigureTrack(_minBlob, 1, 500, 12);

        _hue.Scroll += (_, _) => RecalculatePreviewSafe();
        _sat.Scroll += (_, _) => RecalculatePreviewSafe();
        _val.Scroll += (_, _) => RecalculatePreviewSafe();
        _minVal.Scroll += (_, _) => RecalculatePreviewSafe();
        _minBlob.Scroll += (_, _) => RecalculatePreviewSafe();

        _chkRemoveSmall.CheckedChanged += (_, _) => RecalculatePreviewSafe();
        _btnRun.Click += (_, _) =>
        {
            AppLogger.Info("SamColorDelamQuantificationForm", "Run quantification clicked. Position={Position}, RoiMode={RoiMode}, HasPickedColor={HasPickedColor}",
                _sample.Position, GetSelectedRoiModeLabel(), _settings.HasPickedColor);
            RecalculatePreviewSafe(forceMessage: true);
        };
        _btnSaveToCards.Click += (_, _) => SaveResultAndAddToCards();
        _btnOpenOutput.Click += (_, _) =>
        {
            AppLogger.Info("SamColorDelamQuantificationForm", "Open output clicked. Path={Path}", _btnOpenOutput.Tag?.ToString() ?? "(none)");
            OpenLastOutput();
        };

        UpdateManualRoiButtons();
        UpdateToleranceLabels();
    }

    private void DetectSampleRoi()
    {
        AppLogger.Info("SamColorDelamQuantificationForm", "Sample detection started. Position={Position}, ImagePath={ImagePath}, SampleType={SampleType}",
            _sample.Position, _imagePath, _sampleType);
        try
        {
            string? debugDir = null;
            if (!string.IsNullOrWhiteSpace(_projectRoot))
                debugDir = Path.Combine(_projectRoot, "Outputs", "_ColorQuantifier_Detection_Debug");

            _detection = ColorDelamQuantifier.DetectSampleForImage(_imagePath, _sampleType, debugDir);

            if (_detection.Success && !string.IsNullOrWhiteSpace(_projectRoot) && Directory.Exists(_projectRoot))
            {
                var correction = new RoiCorrectionStore(_projectRoot).Get(_sample.Project, _sample.Position);
                if (correction?.ManualAdjusted == true && correction.HasActiveRect)
                {
                    _detection = SampleRoiUtility.ApplyCorrection(
                        _detection,
                        correction,
                        _sampleType,
                        new Size(_source.Width, _source.Height));
                }
            }

            if (_detection.Success)
            {
                _rbDetected.Enabled = true;
                _rbIntersect.Enabled = true;
                bool hasTsv = _detection.TsvRect is not null && _detection.TsvRect.Value.Width > 1 && _detection.TsvRect.Value.Height > 1;
                _rbTsv.Enabled = hasTsv;
                _rbTsvIntersect.Enabled = hasTsv;
                UpdateStatus(hasTsv
                    ? $"Detected sample + TSV ROI available: {_detection.ConfidenceLevel} ({_detection.Confidence:P0})."
                    : $"Detected sample ROI available, but TSV ROI was not available: {_detection.ConfidenceLevel} ({_detection.Confidence:P0}).");
                AppLogger.Info("SamColorDelamQuantificationForm", "Sample detection completed. Position={Position}, Success=True, Confidence={Confidence:0.000}, TsvAvailable={TsvAvailable}",
                    _sample.Position, _detection.Confidence, hasTsv);
                SetColorFormWorkflow(GuidedWorkflowStep.DefectQuantification, hasTsv);
            }
            else
            {
                _rbDetected.Enabled = false;
                _rbIntersect.Enabled = false;
                _rbTsv.Enabled = false;
                _rbTsvIntersect.Enabled = false;
                AppLogger.Warning("SamColorDelamQuantificationForm", "Sample detection completed but unavailable. Position={Position}, FailureReason={FailureReason}",
                    _sample.Position, _detection.FailureReason);
                UpdateStatus("Sample detection was not available for this image. Use full image or a manual ROI.");
                SetColorFormWorkflow(GuidedWorkflowStep.DefectQuantification, false);
            }
        }
        catch (Exception ex)
        {
            _detection = null;
            _rbDetected.Enabled = false;
            _rbIntersect.Enabled = false;
            _rbTsv.Enabled = false;
            _rbTsvIntersect.Enabled = false;
            LoggerHelper.Error(ex, "COLOR FORM: Sample detection failed for {ImagePath}", _imagePath);
            AppLogger.Error("SamColorDelamQuantificationForm", ex, "Sample detection failed. Position={Position}, ImagePath={ImagePath}", _sample.Position, _imagePath);
            UpdateStatus("Sample detection failed. Use full image or a manual ROI.");
        }
    }

    private void Picture_MouseClick(object? sender, MouseEventArgs e)
    {
        if (_source is null || e.Button != MouseButtons.Left)
            return;

        DrawingPoint p = ToImagePoint(e.Location);
        if (!IsInsideSource(p))
            return;

        if (_pickMode)
        {
            Color c = _source.GetPixel(p.X, p.Y);
            _settings.PickedColor = c;
            _settings.HasPickedColor = true;
            _pickedColorPanel.BackColor = c;
            _pickMode = false;
            _picture.Cursor = Cursors.Default;
            UpdateStatus($"Picked RGB({c.R},{c.G},{c.B}) at X={p.X}, Y={p.Y}.");
            RecalculatePreviewSafe();
            return;
        }

        if (CurrentManualShape == ManualRoiShape.Polygon && (_rbManual.Checked || _rbIntersect.Checked || _rbTsvIntersect.Checked))
        {
            _polygon.Add(p);
            UpdateStatus($"Polygon point added: {_polygon.Count}. Double-check the boundary, then click Finish polygon.");
            RecalculatePreviewSafe();
        }
    }

    private void Picture_MouseDown(object? sender, MouseEventArgs e)
    {
        if (_pickMode || e.Button != MouseButtons.Left)
            return;

        if (CurrentManualShape != ManualRoiShape.Rectangle || (!_rbManual.Checked && !_rbIntersect.Checked && !_rbTsvIntersect.Checked))
            return;

        _drawingRect = true;
        _rectStart = ToImagePoint(e.Location);
        _manualRect = new DrawingRectangle(_rectStart, Size.Empty);
        _picture.Invalidate();
    }

    private void Picture_MouseMove(object? sender, MouseEventArgs e)
    {
        DrawingPoint p = ToImagePoint(e.Location);
        if (IsInsideSource(p))
            _lblStatus.Text = $"X={p.X}, Y={p.Y}" + (_settings.HasPickedColor ? $"   Picked RGB({_settings.PickedColor.R},{_settings.PickedColor.G},{_settings.PickedColor.B})" : string.Empty);

        if (!_drawingRect)
            return;

        _manualRect = NormalizeRect(_rectStart, p);
        _picture.Invalidate();
    }

    private void Picture_MouseUp(object? sender, MouseEventArgs e)
    {
        if (!_drawingRect)
            return;

        _drawingRect = false;
        DrawingPoint p = ToImagePoint(e.Location);
        _manualRect = NormalizeRect(_rectStart, p);
        UpdateStatus(_manualRect.Width > 1 && _manualRect.Height > 1
            ? $"Manual rectangle ROI set: {_manualRect.Width} × {_manualRect.Height} px."
            : "Manual rectangle is too small.");
        RecalculatePreviewSafe();
    }

    private void Picture_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var samplePen = new Pen(Color.FromArgb(230, 34, 211, 238), 2f);
        using var manualPen = new Pen(Color.FromArgb(230, 245, 158, 11), 2f) { DashStyle = DashStyle.Dash };
        using var pointBrush = new SolidBrush(Color.FromArgb(230, 245, 158, 11));

        if ((_rbDetected.Checked || _rbIntersect.Checked) && _detection is { Success: true })
        {
            if (_detection.SamplePolygon.Length >= 3)
            {
                var pts = _detection.SamplePolygon.Select(p => ToDisplayPoint(new DrawingPoint(p.X, p.Y))).ToArray();
                e.Graphics.DrawPolygon(samplePen, pts);
            }
            else if (_detection.SampleRect.Width > 1 && _detection.SampleRect.Height > 1)
            {
                e.Graphics.DrawRectangle(samplePen, ToDisplayRect(new DrawingRectangle(_detection.SampleRect.X, _detection.SampleRect.Y, _detection.SampleRect.Width, _detection.SampleRect.Height)));
            }
        }


        if ((_rbTsv.Checked || _rbTsvIntersect.Checked) && _detection?.TsvRect is OpenCvSharp.Rect tsvRect)
        {
            using var tsvPen = new Pen(Color.FromArgb(235, 217, 70, 239), 2f) { DashStyle = DashStyle.Dot };
            e.Graphics.DrawRectangle(tsvPen, ToDisplayRect(new DrawingRectangle(tsvRect.X, tsvRect.Y, tsvRect.Width, tsvRect.Height)));
        }

        if ((_rbManual.Checked || _rbIntersect.Checked || _rbTsvIntersect.Checked) && CurrentManualShape == ManualRoiShape.Rectangle && _manualRect.Width > 1 && _manualRect.Height > 1)
            e.Graphics.DrawRectangle(manualPen, ToDisplayRect(_manualRect));

        if ((_rbManual.Checked || _rbIntersect.Checked || _rbTsvIntersect.Checked) && CurrentManualShape == ManualRoiShape.Polygon && _polygon.Count > 0)
        {
            var pts = _polygon.Select(ToDisplayPoint).ToArray();
            if (pts.Length >= 2)
                e.Graphics.DrawLines(manualPen, pts);
            foreach (var pt in pts)
                e.Graphics.FillEllipse(pointBrush, pt.X - 4, pt.Y - 4, 8, 8);
            if (pts.Length >= 3)
                e.Graphics.DrawPolygon(manualPen, pts);
        }
    }

    private void RecalculatePreviewSafe(bool forceMessage = false)
    {
        try
        {
            RefreshSettingsFromUi();
            if (!_settings.HasPickedColor)
            {
                UpdateDisplayImage(recalculate: false);
                if (forceMessage)
                    UpdateStatus("Pick a defect color first.");
                return;
            }

            AppLogger.Info("SamColorDelamQuantificationForm", "Quantification started. Position={Position}, RoiMode={RoiMode}, Rule={Rule}",
                _sample.Position, GetSelectedRoiModeLabel(), _settings.ToString());
            _lastResult = ColorDelamQuantifier.Analyze(_source, _settings, _detection, _sample.Position);
            if (!_lastResult.Success)
            {
                AppLogger.Warning("SamColorDelamQuantificationForm", "Quantification failed. Position={Position}, FailureReason={FailureReason}", _sample.Position, _lastResult.FailureReason);
                _btnSaveToCards.Enabled = false;
                _lblResult.Text = "Quantification failed:\r\n" + _lastResult.FailureReason;
                UpdateDisplayImage(recalculate: false);
                return;
            }

            UpdateDisplayImage(recalculate: true);
            _lblResult.Text =
                $"Delam estimate: {_lastResult.DelamPercent:F2}%\r\n" +
                $"Matched pixels: {_lastResult.MatchedPixels:N0}\r\n" +
                $"ROI pixels: {_lastResult.RoiPixels:N0}\r\n" +
                $"ROI: {_lastResult.RoiDescription}\r\n" +
                $"Rule: {_lastResult.ColorRuleDescription}";
            _btnSaveToCards.Enabled = true;
            AppLogger.Info("SamColorDelamQuantificationForm", "Quantification completed. Position={Position}, DelamPercent={DelamPercent:0.00}, MatchedPixels={MatchedPixels}, RoiPixels={RoiPixels}, RoiDescription={RoiDescription}",
                _sample.Position, _lastResult.DelamPercent, _lastResult.MatchedPixels, _lastResult.RoiPixels, _lastResult.RoiDescription);
            if (forceMessage)
                UpdateStatus("Quantification finished. Save it to add this analysis to the result cards.");
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "COLOR FORM: Recalculation failed for {ImagePath}", _imagePath);
            AppLogger.Error("SamColorDelamQuantificationForm", ex, "Recalculation failed. Position={Position}, ImagePath={ImagePath}", _sample.Position, _imagePath);
            UpdateStatus("Recalculation failed: " + ex.Message);
        }
    }

    private void SaveResultAndAddToCards()
    {
        AppLogger.Info("SamColorDelamQuantificationForm", "Save result requested. Position={Position}", _sample.Position);
        RefreshSettingsFromUi();
        if (!_settings.HasPickedColor)
        {
            MessageBox.Show(this, "Pick a defect color before saving.", "No color", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string outFolder = CreateManualColorOutputFolder();
        string safePos = string.Join("_", _sample.Position.Split(Path.GetInvalidFileNameChars().Concat(new[] { ' ' }).ToArray(), StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(safePos))
            safePos = Path.GetFileNameWithoutExtension(_imagePath);

        string outputPath = Path.Combine(outFolder, $"ColorQuant_{safePos}_{DateTime.Now:HHmmss}.png");
        var saved = ColorDelamQuantifier.AnalyzeAndSave(_imagePath, outputPath, _settings, _detection, _sample.Position);
        _lastResult = saved;

        if (!saved.Success)
        {
            AppLogger.Warning("SamColorDelamQuantificationForm", "Save quantification failed. Position={Position}, FailureReason={FailureReason}", _sample.Position, saved.FailureReason);
            MessageBox.Show(this, "Could not save quantification result:\n" + saved.FailureReason, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ProjectColorSettingsStore.Save(_projectRoot, _settings);

        SavedCompositeResult = new CompositeRenderResult(
            SampleName: _sample.Position + "  [manual color]",
            Success: true,
            DetectionFailed: false,
            FailureReason: string.Empty,
            OutputPath: outputPath,
            WholeDelamPercent: saved.DelamPercent,
            TsvDelamPercent: saved.TsvDelamPercent,
            WholeDelamPixels: saved.MatchedPixels,
            TsvDelamPixels: saved.TsvMatchedPixels,
            DetectionConfidence: saved.DetectionConfidence,
            DetectionConfidenceLevel: saved.DetectionConfidenceLevel,
            UsedFallbackDetector: false,
            DetectionWarnings: saved.Warnings,
            DetectionSourcePath: _imagePath,
            UsedDetectionOptimizedSource: false,
            AnalysisMethod: "Manual color ROI",
            RoiDescription: saved.RoiDescription,
            ColorRuleDescription: saved.ColorRuleDescription);

        _btnOpenOutput.Enabled = true;
        _btnOpenOutput.Tag = outputPath;
        _lblResult.Text =
            $"Saved result\r\nDelam estimate: {saved.DelamPercent:F2}%\r\n" +
            $"Matched pixels: {saved.MatchedPixels:N0}\r\n" +
            $"ROI pixels: {saved.RoiPixels:N0}\r\n" +
            $"Output: {outputPath}";

        AppLogger.Info("SamColorDelamQuantificationForm", "Saved quantification result. Position={Position}, OutputPath={OutputPath}, DelamPercent={DelamPercent:0.00}, TsvDelamPercent={TsvPercent:0.00}",
            _sample.Position, outputPath, saved.DelamPercent, saved.TsvDelamPercent);
        DialogResult = DialogResult.OK;
        UpdateStatus("Saved and ready to appear in Result Card Review.");
    }

    private string CreateManualColorOutputFolder()
    {
        string root = !string.IsNullOrWhiteSpace(_projectRoot) && Directory.Exists(_projectRoot)
            ? _projectRoot
            : Path.GetDirectoryName(_imagePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        string folder = Path.Combine(root, "Outputs", DateTime.Now.ToString("yyyyMMdd_HHmmss"), GetProjectPart(), "ManualColorQuantification");
        Directory.CreateDirectory(folder);
        return folder;
    }

    private string GetProjectPart()
    {
        if (!string.IsNullOrWhiteSpace(_sample.Project))
            return SanitizeFileName(_sample.Project);
        return "Project";
    }

    private static string SanitizeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return value.Replace(' ', '_');
    }

    private void OpenLastOutput()
    {
        string? path = _btnOpenOutput.Tag as string;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return;

        try
        {
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch
        {
            // Read-only helper action; do not crash the quantification form.
        }
    }

    private void RefreshSettingsFromUi()
    {
        UpdateToleranceLabels();
        _settings.RoiMode = _rbFull.Checked
            ? ColorQuantificationRoiMode.FullImage
            : _rbDetected.Checked
                ? ColorQuantificationRoiMode.DetectedSample
                : _rbTsv.Checked
                    ? ColorQuantificationRoiMode.DetectedTsv
                    : _rbManual.Checked
                        ? ColorQuantificationRoiMode.ManualRoi
                        : _rbTsvIntersect.Checked
                            ? ColorQuantificationRoiMode.DetectedTsvAndManualRoi
                            : ColorQuantificationRoiMode.DetectedSampleAndManualRoi;

        _settings.HueTolerance = _hue.Value;
        _settings.SaturationTolerance = _sat.Value;
        _settings.ValueTolerance = _val.Value;
        _settings.MinimumValue = _minVal.Value;
        _settings.MinimumBlobArea = _minBlob.Value;
        _settings.RemoveSmallBlobs = _chkRemoveSmall.Checked;
        _settings.ManualRoi = new ManualRoiDefinition
        {
            Shape = CurrentManualShape,
            Rectangle = _manualRect,
            PolygonPoints = _polygon.ToList()
        };
    }

    private void UpdateDisplayImage(bool recalculate)
    {
        Bitmap? newDisplay = null;
        if (recalculate && _lastResult is { Success: true })
            newDisplay = ColorDelamQuantifier.CreateAnnotatedPreview(_source, _settings, _detection, _lastResult);
        else
            newDisplay = (Bitmap)_source.Clone();

        Image? oldPictureImage = _picture.Image;
        _picture.Image = newDisplay;
        _display = newDisplay;
        oldPictureImage?.Dispose();
        ResizePictureToZoom();
        _picture.Invalidate();
    }

    private void ResizePictureToZoom()
    {
        if (_source is null)
            return;

        _picture.Width = Math.Max(1, (int)Math.Round(_source.Width * _zoomFactor));
        _picture.Height = Math.Max(1, (int)Math.Round(_source.Height * _zoomFactor));
    }

    private ManualRoiShape CurrentManualShape => _cboManualShape.SelectedIndex == 1 ? ManualRoiShape.Polygon : ManualRoiShape.Rectangle;

    private string GetSelectedRoiModeLabel()
    {
        if (_rbFull.Checked) return "Full image";
        if (_rbDetected.Checked) return "Detected sample";
        if (_rbTsv.Checked) return "Detected TSV";
        if (_rbManual.Checked) return $"Manual {CurrentManualShape}";
        if (_rbTsvIntersect.Checked) return $"TSV ∩ manual {CurrentManualShape}";
        if (_rbIntersect.Checked) return $"Sample ∩ manual {CurrentManualShape}";
        return "Unknown";
    }

    private DrawingPoint ToImagePoint(DrawingPoint p)
    {
        return new DrawingPoint(
            Math.Clamp((int)Math.Floor(p.X / _zoomFactor), 0, _source.Width - 1),
            Math.Clamp((int)Math.Floor(p.Y / _zoomFactor), 0, _source.Height - 1));
    }

    private DrawingPoint ToDisplayPoint(DrawingPoint p)
    {
        return new DrawingPoint((int)Math.Round(p.X * _zoomFactor), (int)Math.Round(p.Y * _zoomFactor));
    }

    private DrawingRectangle ToDisplayRect(DrawingRectangle r)
    {
        DrawingPoint p1 = ToDisplayPoint(new DrawingPoint(r.Left, r.Top));
        DrawingPoint p2 = ToDisplayPoint(new DrawingPoint(r.Right, r.Bottom));
        return DrawingRectangle.FromLTRB(p1.X, p1.Y, p2.X, p2.Y);
    }

    private bool IsInsideSource(DrawingPoint p) => p.X >= 0 && p.Y >= 0 && p.X < _source.Width && p.Y < _source.Height;

    private static DrawingRectangle NormalizeRect(DrawingPoint a, DrawingPoint b)
    {
        int x1 = Math.Min(a.X, b.X);
        int y1 = Math.Min(a.Y, b.Y);
        int x2 = Math.Max(a.X, b.X);
        int y2 = Math.Max(a.Y, b.Y);
        return DrawingRectangle.FromLTRB(x1, y1, x2, y2);
    }

    private void UpdateManualRoiButtons()
    {
        bool polygon = CurrentManualShape == ManualRoiShape.Polygon;
        _btnFinishPolygon.Enabled = polygon;
        _btnClearRoi.Enabled = true;
    }

    private void UpdateToleranceLabels()
    {
        _lblHue.Text = $"Hue tolerance: {_hue.Value}";
        _lblSat.Text = $"Saturation tolerance: {_sat.Value}";
        _lblVal.Text = $"Brightness tolerance: {_val.Value}";
        _lblMinVal.Text = $"Minimum brightness: {_minVal.Value}";
        _lblMinBlob.Text = $"Minimum blob area: {_minBlob.Value} px";
    }

    private void SetColorFormWorkflow(GuidedWorkflowStep current, bool hasTsv)
    {
        var statuses = new Dictionary<GuidedWorkflowStep, WorkflowStepVisualStatus>
        {
            [GuidedWorkflowStep.DataCollection] = WorkflowStepVisualStatus.Complete,
            [GuidedWorkflowStep.ImageSource] = WorkflowStepVisualStatus.Complete,
            [GuidedWorkflowStep.SampleDetection] = _detection is { Success: true } ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Warning,
            [GuidedWorkflowStep.VerifySampleRoi] = _detection is { Success: true } ? WorkflowStepVisualStatus.Complete : WorkflowStepVisualStatus.Warning,
            [GuidedWorkflowStep.DefectQuantification] = WorkflowStepVisualStatus.Current,
            [GuidedWorkflowStep.ReviewResults] = WorkflowStepVisualStatus.NotStarted,
            [GuidedWorkflowStep.Export] = WorkflowStepVisualStatus.NotStarted
        };
        workflowStepBar?.SetWorkflow(current, statuses);
        if (lblWorkflowInstruction is not null)
            lblWorkflowInstruction.Text = hasTsv
                ? "Step 4: choose sample/TSV/manual ROI, pick a defect color, then run quantification."
                : "Step 4: choose sample/manual ROI, pick a defect color, then run quantification. TSV ROI is unavailable for this image.";
    }

    private void UpdateStatus(string text)
    {
        _lblStatus.Text = text;
        AppLogger.Info("SamColorDelamQuantificationForm", "Status: {StatusText}", text);
    }

    private static Bitmap LoadBitmapUnlocked(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var loaded = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
        var clone = new Bitmap(loaded.Width, loaded.Height, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(clone);
        g.DrawImage(loaded, 0, 0, loaded.Width, loaded.Height);
        return clone;
    }

    private static void ConfigureTrack(TrackBar track, int min, int max, int value)
    {
        track.Minimum = min;
        track.Maximum = max;
        track.Value = Math.Clamp(value, min, max);
        track.TickStyle = TickStyle.None;
        track.BackColor = UiPanel;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("SamColorDelamQuantificationForm", "Form closed. CloseReason={CloseReason}, Position={Position}, Saved={Saved}, LastDelam={LastDelam:0.00}",
            e.CloseReason, _sample.Position, SavedCompositeResult is not null, _lastResult?.DelamPercent ?? 0);
        Image? oldImage = _picture.Image;
        _picture.Image = null;
        oldImage?.Dispose();
        if (!ReferenceEquals(_display, oldImage))
            _display?.Dispose();
        _source.Dispose();
        base.OnFormClosed(e);
    }
}
