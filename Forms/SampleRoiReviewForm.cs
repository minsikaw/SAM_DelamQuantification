using OpenCvSharp;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CvSize = OpenCvSharp.Size;
using DrawingRect = System.Drawing.Rectangle;
using DrawingPoint = System.Drawing.Point;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleRoiReviewForm : Form
{
    private enum RoiDragHandle
    {
        None,
        Move,
        Left,
        Right,
        Top,
        Bottom,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight
    }

    private readonly SampleEntry _sample;
    private readonly SampleType _sampleType;
    private readonly string? _projectRoot;
    private readonly RoiCorrectionStore? _store;
    private readonly string _imagePath;
    private readonly Bitmap _source;
    private Bitmap? _edgeGuide;
    private SamDetectionResult? _autoDetection;
    private SampleRoiCorrection? _loadedCorrection;
    private DrawingRect _autoRect = DrawingRect.Empty;
    private DrawingRect _activeRect = DrawingRect.Empty;
    private DrawingRect _tsvRect = DrawingRect.Empty;
    private RoiConfidenceBreakdown? _roiConfidence;
    private bool _manualAdjustmentPending;
    private bool _resetToAutoPending;
    private bool _suppressNumericEvents;
    private double _zoom = 1.0;
    private RoiDragHandle _dragHandle = RoiDragHandle.None;
    private DrawingPoint _dragStartImagePoint = DrawingPoint.Empty;
    private DrawingRect _dragStartRect = DrawingRect.Empty;
    private const int MinRoiSizePx = 5;
    private const int HandleHitRadiusPx = 9;

    private static readonly Color UiText = Color.FromArgb(229, 231, 235);
    private static readonly Color UiMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color UiSuccess = Color.FromArgb(34, 197, 94);
    private static readonly Color UiWarning = Color.FromArgb(245, 158, 11);
    private static readonly Color UiDanger = Color.FromArgb(248, 113, 113);

    public SampleRoiCorrection? SavedCorrection { get; private set; }
    public bool CorrectionSaved => SavedCorrection is not null;

    public SampleRoiReviewForm(SampleEntry sample, SampleType sampleType, string? projectRoot)
    {
        _sample = sample ?? throw new ArgumentNullException(nameof(sample));
        _sampleType = sampleType;
        _projectRoot = projectRoot;
        _imagePath = sample.DetectionPath is { Length: > 0 } detectionPath && File.Exists(detectionPath)
            ? detectionPath
            : sample.RawPath ?? throw new ArgumentException("Selected sample has no raw or detection image path.", nameof(sample));

        _source = LoadBitmapUnlocked(_imagePath);
        if (!string.IsNullOrWhiteSpace(projectRoot) && Directory.Exists(projectRoot))
            _store = new RoiCorrectionStore(projectRoot);

        InitializeComponent();
        AppLogger.Info("SampleRoiReviewForm", "Constructed. Project={Project}, Position={Position}, SampleType={SampleType}, ImagePath={ImagePath}, ProjectRoot={ProjectRoot}",
            _sample.Project, _sample.Position, _sampleType, _imagePath, _projectRoot ?? "(none)");
        ConfigureAfterDesigner();
        DetectAndLoadRoi();
        RefreshOverlay();
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("SampleRoiReviewForm", "Form loaded. Position={Position}, AutoRect={AutoRect}, ActiveRect={ActiveRect}, TsvRect={TsvRect}, AutoSuccess={AutoSuccess}",
            _sample.Position, _autoRect, _activeRect, _tsvRect, _autoDetection?.Success);
    }

    private void ConfigureAfterDesigner()
    {
        lblSubtitle.Text = $"{_sample.Project} • {_sample.Position} • {Path.GetFileName(_imagePath)}";
        picImage.Paint += PicImage_Paint;
        picImage.MouseDown += PicImage_MouseDown;
        picImage.MouseMove += PicImage_MouseMove;
        picImage.MouseUp += PicImage_MouseUp;
        picImage.MouseLeave += (_, _) => { if (_dragHandle == RoiDragHandle.None) picImage.Cursor = Cursors.Default; };
        zoomTrack.Scroll += (_, _) =>
        {
            _zoom = zoomTrack.Value / 100.0;
            lblZoom.Text = $"Zoom: {zoomTrack.Value}%";
            ResizeImageCanvas();
            picImage.Invalidate();
        };
        btnFit.Click += (_, _) => FitToView();
        btnAcceptAuto.Click += (_, _) => SaveAutoAccepted();
        btnSaveManual.Click += (_, _) => SaveManualCorrection();
        btnResetAuto.Click += (_, _) => ResetToAuto();
        btnAskTsv.Click += (_, _) => AskAboutTsvAdjustment();
        btnCloseApply.Click += (_, _) =>
        {
            AppLogger.Info("SampleRoiReviewForm", "Close/apply clicked. Position={Position}, ManualPending={ManualPending}, ResetPending={ResetPending}, ActiveRect={ActiveRect}, TsvRect={TsvRect}",
                _sample.Position, _manualAdjustmentPending, _resetToAutoPending, _activeRect, _tsvRect);
            if (_manualAdjustmentPending)
                SaveCurrentState(manual: true);
            else if (_resetToAutoPending)
                SaveCurrentState(manual: false);
            else if (SavedCorrection is null && _loadedCorrection?.ManualAdjusted != true)
                SaveCurrentState(manual: false);
            DialogResult = DialogResult.OK;
            Close();
        };
        chkShowTsv.CheckedChanged += (_, _) => picImage.Invalidate();
        chkShowEdges.CheckedChanged += (_, _) => RefreshOverlay();
        nudLeft.ValueChanged += (_, _) => NumericBordersChanged();
        nudRight.ValueChanged += (_, _) => NumericBordersChanged();
        nudTop.ValueChanged += (_, _) => NumericBordersChanged();
        nudBottom.ValueChanged += (_, _) => NumericBordersChanged();

        var statuses = new Dictionary<GuidedWorkflowStep, WorkflowStepVisualStatus>
        {
            [GuidedWorkflowStep.DataCollection] = WorkflowStepVisualStatus.Complete,
            [GuidedWorkflowStep.ImageSource] = WorkflowStepVisualStatus.Complete,
            [GuidedWorkflowStep.SampleDetection] = WorkflowStepVisualStatus.Complete,
            [GuidedWorkflowStep.VerifySampleRoi] = WorkflowStepVisualStatus.Current,
            [GuidedWorkflowStep.DefectQuantification] = WorkflowStepVisualStatus.NotStarted,
            [GuidedWorkflowStep.ReviewResults] = WorkflowStepVisualStatus.NotStarted,
            [GuidedWorkflowStep.Export] = WorkflowStepVisualStatus.NotStarted
        };
        workflowStepBar.SetWorkflow(GuidedWorkflowStep.VerifySampleRoi, statuses);
    }

    private void DetectAndLoadRoi()
    {
        AppLogger.Info("SampleRoiReviewForm", "Detection started. Position={Position}, ImagePath={ImagePath}, SampleType={SampleType}", _sample.Position, _imagePath, _sampleType);
        string? debugDir = null;
        if (!string.IsNullOrWhiteSpace(_projectRoot))
            debugDir = Path.Combine(_projectRoot, "Outputs", "_RoiReview_Detection_Debug", Sanitize(_sample.Position));

        _autoDetection = SamFinalRoiDetector.Detect(
            _imagePath,
            _sampleType,
            debugDir,
            $"{Sanitize(_sample.Position)}_RoiReview",
            saveDebugOverlays: true,
            saveFinalReviewOverlay: true);

        if (_autoDetection.Success)
        {
            _autoRect = SampleRoiUtility.Clamp(
                SampleRoiUtility.ToDrawingRect(_autoDetection.SampleRect),
                _source.Width,
                _source.Height);
        }
        else
        {
            _autoRect = new DrawingRect(0, 0, _source.Width, _source.Height);
        }

        _loadedCorrection = _store?.Get(_sample.Project, _sample.Position);

        // Important ROI rule:
        // - The latest auto-detected ROI is the active ROI by default.
        // - Only a true manual override is allowed to replace it.
        // This prevents old auto-detected metadata from freezing the active ROI while the detector improves.
        if (_loadedCorrection?.ManualAdjusted == true && _loadedCorrection.HasActiveRect)
        {
            _activeRect = SampleRoiUtility.Clamp(_loadedCorrection.ActiveRect, _source.Width, _source.Height);
            _tsvRect = _loadedCorrection.RecalculatedTsvRect.Width > 1
                ? SampleRoiUtility.Clamp(_loadedCorrection.RecalculatedTsvRect, _source.Width, _source.Height)
                : SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        }
        else
        {
            _activeRect = _autoRect;
            _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        }

        _roiConfidence = BuildLocalConfidenceBreakdown();

        AppLogger.Info("SampleRoiReviewForm", "Detection loaded. Position={Position}, AutoSuccess={AutoSuccess}, AutoRect={AutoRect}, ActiveRect={ActiveRect}, TsvRect={TsvRect}, ManualLoaded={ManualLoaded}, Confidence={Confidence:0.000}",
            _sample.Position, _autoDetection.Success, _autoRect, _activeRect, _tsvRect, _loadedCorrection?.ManualAdjusted == true, _roiConfidence?.Score ?? _autoDetection.Confidence);

        SetNumericLimits();
        UpdateNumericFromRect();
        UpdateStatusText();
        FitToView();
    }

    private void SetNumericLimits()
    {
        nudLeft.Maximum = Math.Max(1, _source.Width - 1);
        nudRight.Maximum = Math.Max(1, _source.Width);
        nudTop.Maximum = Math.Max(1, _source.Height - 1);
        nudBottom.Maximum = Math.Max(1, _source.Height);
    }

    private void UpdateNumericFromRect()
    {
        _suppressNumericEvents = true;
        try
        {
            nudLeft.Value = Math.Clamp(_activeRect.Left, 0, (int)nudLeft.Maximum);
            nudRight.Value = Math.Clamp(_activeRect.Right, 1, (int)nudRight.Maximum);
            nudTop.Value = Math.Clamp(_activeRect.Top, 0, (int)nudTop.Maximum);
            nudBottom.Value = Math.Clamp(_activeRect.Bottom, 1, (int)nudBottom.Maximum);
            UpdateSizeLabel();
        }
        finally
        {
            _suppressNumericEvents = false;
        }
    }

    private void NumericBordersChanged()
    {
        if (_suppressNumericEvents)
            return;

        int left = (int)nudLeft.Value;
        int right = (int)nudRight.Value;
        int top = (int)nudTop.Value;
        int bottom = (int)nudBottom.Value;

        if (right <= left)
            right = Math.Min(_source.Width, left + 1);
        if (bottom <= top)
            bottom = Math.Min(_source.Height, top + 1);

        DrawingRect before = _activeRect;
        _activeRect = SampleRoiUtility.Clamp(DrawingRect.FromLTRB(left, top, right, bottom), _source.Width, _source.Height);
        _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        UpdateSizeLabel();
        _manualAdjustmentPending = true;
        _resetToAutoPending = false;
        AppLogger.Info("SampleRoiReviewForm", "Sample ROI manually edited. Position={Position}, Before={BeforeRect}, After={AfterRect}, TsvRect={TsvRect}",
            _sample.Position, before, _activeRect, _tsvRect);
        lblRoiSource.Text = "ROI source: Unsaved manual override";
        lblRoiSource.ForeColor = UiWarning;
        picImage.Invalidate();
    }

    private void UpdateSizeLabel()
    {
        lblSize.Text =
            $"ROI size: {_activeRect.Width} × {_activeRect.Height} px\r\n" +
            $"Area: {_activeRect.Width * _activeRect.Height:N0} px\r\n" +
            (_tsvRect.Width > 1 ? $"Recalculated TSV: {_tsvRect.Width} × {_tsvRect.Height} px" : "TSV ROI unavailable for this sample type");
    }

    private void UpdateStatusText()
    {
        if (_roiConfidence is null)
            _roiConfidence = BuildLocalConfidenceBreakdown();

        if (_autoDetection is { Success: true })
        {
            if (_roiConfidence?.PresetMatchScore is double presetScore)
            {
                lblDetectionStatus.Text = $"Preset similarity: {presetScore:P0}";
                lblDetectionStatus.ForeColor = presetScore >= RoiReviewPolicy.PresetSimilarityManualReviewThreshold ? UiSuccess : UiWarning;
            }
            else
            {
                lblDetectionStatus.Text = "Auto detected. Batch median deviation is shown in Sample Detection Review.";
                lblDetectionStatus.ForeColor = UiMuted;
            }
        }
        else
        {
            lblDetectionStatus.Text = "Auto detection failed. Adjust ROI manually from full image.";
            lblDetectionStatus.ForeColor = UiDanger;
        }

        if (_manualAdjustmentPending)
        {
            lblRoiSource.Text = "ROI source: Unsaved manual override";
            lblRoiSource.ForeColor = UiWarning;
        }
        else if (_loadedCorrection?.ManualAdjusted == true)
        {
            lblRoiSource.Text = "ROI source: Manually Overridden";
            lblRoiSource.ForeColor = UiSuccess;
        }
        else
        {
            bool presetRequiresReview = _roiConfidence?.PresetMatchScore is double presetScore
                && presetScore < RoiReviewPolicy.PresetSimilarityManualReviewThreshold;
            lblRoiSource.Text = presetRequiresReview
                ? "ROI source: Auto Detected — manual review required"
                : "ROI source: Auto Detected";
            lblRoiSource.ForeColor = presetRequiresReview ? UiWarning : UiMuted;
        }
    }

    private RoiConfidenceBreakdown? BuildLocalConfidenceBreakdown()
    {
        if (_autoDetection is null || _autoRect.Width <= 1 || _autoRect.Height <= 1)
            return null;

        var record = new RoiDetectionRecord
        {
            Project = _sample.Project,
            Position = _sample.Position,
            ImagePath = _imagePath,
            ImageSize = new System.Drawing.Size(_source.Width, _source.Height),
            AutoRect = _autoRect,
            Detection = _autoDetection,
            FailureReason = _autoDetection.FailureReason
        };

        return RoiConfidenceService.Evaluate(record, _sampleType, batchStats: null);
    }

    private void RefreshOverlay()
    {
        Image? old = picImage.Image;
        picImage.Image = chkShowEdges.Checked ? CreateBaseWithEdgeGuide() : (Bitmap)_source.Clone();
        old?.Dispose();
        ResizeImageCanvas();
        picImage.Invalidate();
    }

    private Bitmap CreateBaseWithEdgeGuide()
    {
        Bitmap baseImage = (Bitmap)_source.Clone();
        try
        {
            _edgeGuide ??= CreateEdgeGuideBitmap(_imagePath);
            using Graphics g = Graphics.FromImage(baseImage);
            using ImageAttributes attrs = new();
            var matrix = new ColorMatrix { Matrix33 = 0.22f };
            attrs.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(_edgeGuide, new DrawingRect(0, 0, baseImage.Width, baseImage.Height), 0, 0, _edgeGuide.Width, _edgeGuide.Height, GraphicsUnit.Pixel, attrs);
        }
        catch
        {
            // Edge guide is optional; keep the normal image if OpenCV fails.
        }
        return baseImage;
    }

    private static Bitmap CreateEdgeGuideBitmap(string imagePath)
    {
        using var src = Cv2.ImRead(imagePath, ImreadModes.Color);
        if (src.Empty())
            throw new InvalidOperationException("Image could not be loaded for edge guide.");

        using var gray = new Mat();
        Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);
        using var edges = new Mat();
        Cv2.Canny(gray, edges, 40, 120);
        using var color = new Mat();
        Cv2.CvtColor(edges, color, ColorConversionCodes.GRAY2BGR);

        string tempPath = Path.Combine(Path.GetTempPath(), $"rfgan_edge_{Guid.NewGuid():N}.png");
        try
        {
            color.SaveImage(tempPath);
            using var fs = new FileStream(tempPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var loaded = Image.FromStream(fs, useEmbeddedColorManagement: false, validateImageData: false);
            return new Bitmap(loaded);
        }
        finally
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
        }
    }

    private void PicImage_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _activeRect.Width <= 1 || _activeRect.Height <= 1)
            return;

        _dragHandle = HitTestRoiHandle(e.Location);
        if (_dragHandle == RoiDragHandle.None)
            return;

        _dragStartImagePoint = DisplayToImagePoint(e.Location);
        _dragStartRect = _activeRect;
        picImage.Capture = true;
        picImage.Cursor = CursorForHandle(_dragHandle);
    }

    private void PicImage_MouseMove(object? sender, MouseEventArgs e)
    {
        if (_dragHandle == RoiDragHandle.None)
        {
            picImage.Cursor = CursorForHandle(HitTestRoiHandle(e.Location));
            return;
        }

        var current = DisplayToImagePoint(e.Location);
        int dx = current.X - _dragStartImagePoint.X;
        int dy = current.Y - _dragStartImagePoint.Y;
        var updated = BuildDraggedRect(_dragStartRect, dx, dy, _dragHandle);
        ApplyEditedRect(updated);
    }

    private void PicImage_MouseUp(object? sender, MouseEventArgs e)
    {
        if (_dragHandle == RoiDragHandle.None)
            return;

        _dragHandle = RoiDragHandle.None;
        picImage.Capture = false;
        picImage.Cursor = CursorForHandle(HitTestRoiHandle(e.Location));
    }

    private RoiDragHandle HitTestRoiHandle(DrawingPoint displayPoint)
    {
        if (_activeRect.Width <= 1 || _activeRect.Height <= 1)
            return RoiDragHandle.None;

        var r = ToDisplayRect(_activeRect);
        int tol = HandleHitRadiusPx;
        bool nearLeft = Math.Abs(displayPoint.X - r.Left) <= tol;
        bool nearRight = Math.Abs(displayPoint.X - r.Right) <= tol;
        bool nearTop = Math.Abs(displayPoint.Y - r.Top) <= tol;
        bool nearBottom = Math.Abs(displayPoint.Y - r.Bottom) <= tol;
        bool withinX = displayPoint.X >= r.Left - tol && displayPoint.X <= r.Right + tol;
        bool withinY = displayPoint.Y >= r.Top - tol && displayPoint.Y <= r.Bottom + tol;

        if (nearLeft && nearTop) return RoiDragHandle.TopLeft;
        if (nearRight && nearTop) return RoiDragHandle.TopRight;
        if (nearLeft && nearBottom) return RoiDragHandle.BottomLeft;
        if (nearRight && nearBottom) return RoiDragHandle.BottomRight;
        if (nearLeft && withinY) return RoiDragHandle.Left;
        if (nearRight && withinY) return RoiDragHandle.Right;
        if (nearTop && withinX) return RoiDragHandle.Top;
        if (nearBottom && withinX) return RoiDragHandle.Bottom;
        if (r.Contains(displayPoint)) return RoiDragHandle.Move;
        return RoiDragHandle.None;
    }

    private static Cursor CursorForHandle(RoiDragHandle handle) => handle switch
    {
        RoiDragHandle.Left or RoiDragHandle.Right => Cursors.SizeWE,
        RoiDragHandle.Top or RoiDragHandle.Bottom => Cursors.SizeNS,
        RoiDragHandle.TopLeft or RoiDragHandle.BottomRight => Cursors.SizeNWSE,
        RoiDragHandle.TopRight or RoiDragHandle.BottomLeft => Cursors.SizeNESW,
        RoiDragHandle.Move => Cursors.SizeAll,
        _ => Cursors.Default
    };

    private DrawingPoint DisplayToImagePoint(DrawingPoint displayPoint)
    {
        int x = (int)Math.Round(displayPoint.X / Math.Max(0.001, _zoom));
        int y = (int)Math.Round(displayPoint.Y / Math.Max(0.001, _zoom));
        return new DrawingPoint(Math.Clamp(x, 0, _source.Width), Math.Clamp(y, 0, _source.Height));
    }

    private DrawingRect BuildDraggedRect(DrawingRect start, int dx, int dy, RoiDragHandle handle)
    {
        if (handle == RoiDragHandle.Move)
        {
            int newLeft = Math.Clamp(start.Left + dx, 0, Math.Max(0, _source.Width - start.Width));
            int newTop = Math.Clamp(start.Top + dy, 0, Math.Max(0, _source.Height - start.Height));
            return new DrawingRect(newLeft, newTop, start.Width, start.Height);
        }

        int left = start.Left;
        int right = start.Right;
        int top = start.Top;
        int bottom = start.Bottom;

        switch (handle)
        {
            case RoiDragHandle.Left:
            case RoiDragHandle.TopLeft:
            case RoiDragHandle.BottomLeft:
                left += dx;
                break;
            case RoiDragHandle.Right:
            case RoiDragHandle.TopRight:
            case RoiDragHandle.BottomRight:
                right += dx;
                break;
        }

        switch (handle)
        {
            case RoiDragHandle.Top:
            case RoiDragHandle.TopLeft:
            case RoiDragHandle.TopRight:
                top += dy;
                break;
            case RoiDragHandle.Bottom:
            case RoiDragHandle.BottomLeft:
            case RoiDragHandle.BottomRight:
                bottom += dy;
                break;
        }

        left = Math.Clamp(left, 0, _source.Width - 1);
        right = Math.Clamp(right, 1, _source.Width);
        top = Math.Clamp(top, 0, _source.Height - 1);
        bottom = Math.Clamp(bottom, 1, _source.Height);

        if (right - left < MinRoiSizePx)
        {
            if (handle is RoiDragHandle.Left or RoiDragHandle.TopLeft or RoiDragHandle.BottomLeft)
                left = Math.Max(0, right - MinRoiSizePx);
            else
                right = Math.Min(_source.Width, left + MinRoiSizePx);
        }

        if (bottom - top < MinRoiSizePx)
        {
            if (handle is RoiDragHandle.Top or RoiDragHandle.TopLeft or RoiDragHandle.TopRight)
                top = Math.Max(0, bottom - MinRoiSizePx);
            else
                bottom = Math.Min(_source.Height, top + MinRoiSizePx);
        }

        return SampleRoiUtility.Clamp(DrawingRect.FromLTRB(left, top, right, bottom), _source.Width, _source.Height);
    }

    private void ApplyEditedRect(DrawingRect rect)
    {
        DrawingRect before = _activeRect;
        _activeRect = SampleRoiUtility.Clamp(rect, _source.Width, _source.Height);
        _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        _manualAdjustmentPending = true;
        _resetToAutoPending = false;
        AppLogger.Info("SampleRoiReviewForm", "Sample ROI manually edited. Position={Position}, Before={BeforeRect}, After={AfterRect}, TsvRect={TsvRect}",
            _sample.Position, before, _activeRect, _tsvRect);
        UpdateNumericFromRect();
        lblRoiSource.Text = "ROI source: Unsaved manual override";
        lblRoiSource.ForeColor = UiWarning;
        UpdateSizeLabel();
        picImage.Invalidate();
    }

    private void PicImage_Paint(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var autoPen = new Pen(Color.FromArgb(230, 34, 211, 238), 2f) { DashStyle = DashStyle.Dash };
        using var activePen = new Pen(Color.FromArgb(245, 250, 204, 21), 3f);
        using var tsvPen = new Pen(Color.FromArgb(235, 217, 70, 239), 2f) { DashStyle = DashStyle.Dot };
        using var fill = new SolidBrush(Color.FromArgb(34, 250, 204, 21));

        bool activeIsAuto = RectsNearlyEqual(_autoRect, _activeRect);
        if (!activeIsAuto && _autoRect.Width > 1 && _autoRect.Height > 1)
            e.Graphics.DrawRectangle(autoPen, ToDisplayRect(_autoRect));

        if (_activeRect.Width > 1 && _activeRect.Height > 1)
        {
            var r = ToDisplayRect(_activeRect);
            e.Graphics.FillRectangle(fill, r);
            e.Graphics.DrawRectangle(activePen, r);
            DrawHandles(e.Graphics, r);
        }

        if (chkShowTsv.Checked && _tsvRect.Width > 1 && _tsvRect.Height > 1)
            e.Graphics.DrawRectangle(tsvPen, ToDisplayRect(_tsvRect));
    }

    private static bool RectsNearlyEqual(DrawingRect a, DrawingRect b)
    {
        return Math.Abs(a.Left - b.Left) <= 1
            && Math.Abs(a.Top - b.Top) <= 1
            && Math.Abs(a.Width - b.Width) <= 2
            && Math.Abs(a.Height - b.Height) <= 2;
    }

    private static void DrawHandles(Graphics g, DrawingRect r)
    {
        using var brush = new SolidBrush(Color.White);
        const int s = 8;
        var points = new[]
        {
            new System.Drawing.Point(r.Left, r.Top), new System.Drawing.Point(r.Right, r.Top), new System.Drawing.Point(r.Left, r.Bottom), new System.Drawing.Point(r.Right, r.Bottom),
            new System.Drawing.Point((r.Left+r.Right)/2, r.Top), new System.Drawing.Point((r.Left+r.Right)/2, r.Bottom), new System.Drawing.Point(r.Left, (r.Top+r.Bottom)/2), new System.Drawing.Point(r.Right, (r.Top+r.Bottom)/2)
        };
        foreach (var p in points)
            g.FillRectangle(brush, p.X - s / 2, p.Y - s / 2, s, s);
    }

    private DrawingRect ToDisplayRect(DrawingRect r) => new(
        (int)Math.Round(r.X * _zoom),
        (int)Math.Round(r.Y * _zoom),
        (int)Math.Round(r.Width * _zoom),
        (int)Math.Round(r.Height * _zoom));

    private void ResizeImageCanvas()
    {
        picImage.Width = Math.Max(1, (int)Math.Round(_source.Width * _zoom));
        picImage.Height = Math.Max(1, (int)Math.Round(_source.Height * _zoom));
    }

    private void FitToView()
    {
        int availableW = Math.Max(100, imageScrollPanel.ClientSize.Width - 45);
        int availableH = Math.Max(100, imageScrollPanel.ClientSize.Height - 45);
        double factor = Math.Min(availableW / (double)_source.Width, availableH / (double)_source.Height);
        factor = Math.Clamp(factor, 0.25, 4.0);
        zoomTrack.Value = Math.Clamp((int)Math.Round(factor * 100), zoomTrack.Minimum, zoomTrack.Maximum);
        _zoom = zoomTrack.Value / 100.0;
        lblZoom.Text = $"Zoom: {zoomTrack.Value}%";
        ResizeImageCanvas();
        picImage.Invalidate();
    }

    private void ResetToAuto()
    {
        AppLogger.Info("SampleRoiReviewForm", "Reset to auto clicked. Position={Position}, CurrentActiveRect={ActiveRect}, AutoRect={AutoRect}", _sample.Position, _activeRect, _autoRect);
        _activeRect = _autoRect;
        _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        _manualAdjustmentPending = false;
        _resetToAutoPending = true;
        SavedCorrection = null;
        UpdateNumericFromRect();
        lblRoiSource.Text = "ROI source: Auto Detected (not saved yet)";
        lblRoiSource.ForeColor = UiWarning;
        picImage.Invalidate();
    }

    private void SaveAutoAccepted(bool showMessage = true)
    {
        AppLogger.Info("SampleRoiReviewForm", "Accept auto ROI clicked. Position={Position}, AutoRect={AutoRect}", _sample.Position, _autoRect);
        _activeRect = _autoRect;
        _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        _manualAdjustmentPending = false;
        _resetToAutoPending = false;
        SaveCorrection(manual: false, notes: "Auto-detected ROI kept. Latest auto detection remains the active ROI unless a manual override is saved.");
        if (showMessage)
            MessageBox.Show(this, "Latest auto-detected ROI was kept for this tray position. Manual override remains optional.", "Auto Detection Kept", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void SaveManualCorrection()
    {
        AppLogger.Info("SampleRoiReviewForm", "Save manual correction clicked. Position={Position}, ActiveRect={ActiveRect}, TsvRect={TsvRect}", _sample.Position, _activeRect, _tsvRect);
        SaveCorrection(manual: true, notes: "Sample ROI manually overridden by user.");
        MessageBox.Show(this, "Manual override saved for this tray position. TSV ROI was recalculated from the corrected sample rectangle.", "Manual override saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        AskAboutTsvAdjustment();
    }

    private void SaveCurrentState(bool manual)
    {
        SaveCorrection(manual, manual ? "Manual ROI manually overridden." : "Auto-detected ROI kept.");
    }

    private void SaveCorrection(bool manual, string notes)
    {
        _activeRect = SampleRoiUtility.Clamp(_activeRect, _source.Width, _source.Height);
        _tsvRect = SampleRoiUtility.DeriveTsvRect(_activeRect, _sampleType, new System.Drawing.Size(_source.Width, _source.Height));
        _roiConfidence = BuildLocalConfidenceBreakdown();

        var correction = new SampleRoiCorrection
        {
            Project = _sample.Project,
            Position = _sample.Position,
            ImageFileName = Path.GetFileName(_imagePath),
            ImagePath = _imagePath,
            Kind = manual ? SampleRoiCorrectionKind.ManualRectangle : SampleRoiCorrectionKind.AutoDetected,
            Reviewed = manual,
            ManualAdjusted = manual,
            AutoRect = _autoRect,
            ActiveRect = _activeRect,
            RecalculatedTsvRect = _tsvRect,
            DetectionConfidence = _roiConfidence?.Score ?? _autoDetection?.Confidence ?? 0,
            DetectionConfidenceLevel = _roiConfidence?.Level ?? _autoDetection?.ConfidenceLevel ?? string.Empty,
            Notes = notes,
            CreatedAt = _loadedCorrection?.CreatedAt ?? DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        AppLogger.Info("SampleRoiReviewForm", "ROI correction saved. Position={Position}, Manual={Manual}, AutoRect={AutoRect}, ActiveRect={ActiveRect}, TsvRect={TsvRect}, Confidence={Confidence:0.000}",
            _sample.Position, manual, _autoRect, _activeRect, _tsvRect, correction.DetectionConfidence);
        _store?.Upsert(correction);
        _loadedCorrection = correction;
        SavedCorrection = correction;
        _manualAdjustmentPending = false;
        _resetToAutoPending = false;
        UpdateStatusText();
        UpdateSizeLabel();
        picImage.Invalidate();
    }

    private void AskAboutTsvAdjustment()
    {
        AppLogger.Info("SampleRoiReviewForm", "TSV ROI info requested. Position={Position}, SampleType={SampleType}, TsvRect={TsvRect}", _sample.Position, _sampleType, _tsvRect);
        if (_sampleType != SampleType.RfGanWithTsv || _tsvRect.Width <= 1 || _tsvRect.Height <= 1)
        {
            MessageBox.Show(this, "TSV ROI is not available for this sample type/image.", "TSV ROI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        MessageBox.Show(this,
            "The TSV ROI has been automatically recalculated from the corrected sample rectangle.\n\n" +
            "If the TSV ROI still looks inaccurate, the next recommended improvement is a dedicated TSV adjustment form. For now, use the displayed magenta TSV guide to decide whether the auto TSV estimate is acceptable.",
            "TSV ROI recalculated",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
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

    private static string Sanitize(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return value.Replace(' ', '_');
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("SampleRoiReviewForm", "Form closed. CloseReason={CloseReason}, Position={Position}, CorrectionSaved={CorrectionSaved}, ActiveRect={ActiveRect}, TsvRect={TsvRect}",
            e.CloseReason, _sample.Position, CorrectionSaved, _activeRect, _tsvRect);
        Image? image = picImage.Image;
        picImage.Image = null;
        image?.Dispose();
        _edgeGuide?.Dispose();
        _source.Dispose();
        base.OnFormClosed(e);
    }
}
