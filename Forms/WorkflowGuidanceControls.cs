using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

public enum GuidedWorkflowStep
{
    DataCollection = 1,
    ImageSource = 2,
    SampleDetection = 3,
    VerifySampleRoi = 4,
    DefectQuantification = 5,
    ReviewResults = 6,
    Export = 7
}

public enum WorkflowStepVisualStatus
{
    NotStarted = 0,
    Current = 1,
    Complete = 2,
    Warning = 3,
    Error = 4
}

public enum WorkflowAttentionSeverity
{
    None = 0,
    Info = 1,
    Warning = 2,
    Error = 3
}

public sealed class WorkflowStepBar : Control
{
    private readonly Dictionary<GuidedWorkflowStep, WorkflowStepVisualStatus> _statuses = new();
    private GuidedWorkflowStep _currentStep = GuidedWorkflowStep.DataCollection;

    private static readonly (GuidedWorkflowStep Step, string Title)[] DefaultSteps =
    {
        (GuidedWorkflowStep.DataCollection, "Data collection"),
        (GuidedWorkflowStep.ImageSource, "Image source"),
        (GuidedWorkflowStep.SampleDetection, "Sample detection"),
        (GuidedWorkflowStep.VerifySampleRoi, "Verify ROI"),
        (GuidedWorkflowStep.DefectQuantification, "Quantification"),
        (GuidedWorkflowStep.ReviewResults, "Review"),
        (GuidedWorkflowStep.Export, "Export")
    };

    public WorkflowStepBar()
    {
        DoubleBuffered = true;
        Height = 52;
        BackColor = Color.FromArgb(15, 23, 42);
        ForeColor = Color.FromArgb(229, 231, 235);
        foreach (var item in DefaultSteps)
            _statuses[item.Step] = WorkflowStepVisualStatus.NotStarted;
    }

    public void SetWorkflow(GuidedWorkflowStep currentStep, IReadOnlyDictionary<GuidedWorkflowStep, WorkflowStepVisualStatus> statuses)
    {
        _currentStep = currentStep;
        _statuses.Clear();
        foreach (var item in DefaultSteps)
            _statuses[item.Step] = statuses.TryGetValue(item.Step, out var status) ? status : WorkflowStepVisualStatus.NotStarted;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(BackColor);

        int count = DefaultSteps.Length;
        int gap = 8;
        int cardW = Math.Max(62, (Width - gap * (count - 1) - 16) / count);
        int cardH = Math.Max(38, Height - 10);
        int y = 5;
        int x = 8;

        using var textFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
        using var smallFont = new Font("Segoe UI", 7.5f, FontStyle.Regular);

        for (int i = 0; i < count; i++)
        {
            var (step, title) = DefaultSteps[i];
            var status = _statuses.TryGetValue(step, out var s) ? s : WorkflowStepVisualStatus.NotStarted;
            bool current = step == _currentStep;

            Color fill = status switch
            {
                WorkflowStepVisualStatus.Complete => Color.FromArgb(22, 101, 52),
                WorkflowStepVisualStatus.Current => Color.FromArgb(8, 145, 178),
                WorkflowStepVisualStatus.Warning => Color.FromArgb(120, 53, 15),
                WorkflowStepVisualStatus.Error => Color.FromArgb(127, 29, 29),
                _ => Color.FromArgb(31, 41, 55)
            };
            Color border = current ? Color.FromArgb(34, 211, 238) : status switch
            {
                WorkflowStepVisualStatus.Complete => Color.FromArgb(34, 197, 94),
                WorkflowStepVisualStatus.Warning => Color.FromArgb(245, 158, 11),
                WorkflowStepVisualStatus.Error => Color.FromArgb(248, 113, 113),
                _ => Color.FromArgb(55, 65, 81)
            };

            var rect = new Rectangle(x, y, cardW, cardH);
            using (var path = RoundedRect(rect, 10))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(border, current ? 2.2f : 1.0f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }

            string icon = status switch
            {
                WorkflowStepVisualStatus.Complete => "✓",
                WorkflowStepVisualStatus.Current => "●",
                WorkflowStepVisualStatus.Warning => "!",
                WorkflowStepVisualStatus.Error => "×",
                _ => "○"
            };

            using var iconBrush = new SolidBrush(Color.White);
            using var mutedBrush = new SolidBrush(Color.FromArgb(203, 213, 225));
            e.Graphics.DrawString(icon + " " + ((int)step).ToString(), textFont, iconBrush, x + 10, y + 6);
            e.Graphics.DrawString(title, smallFont, mutedBrush, x + 42, y + 8);
            x += cardW + gap;
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public class GlowPanel : Panel
{
    public bool GlowActive { get; set; }
    public WorkflowAttentionSeverity GlowSeverity { get; set; } = WorkflowAttentionSeverity.Info;
    public int GlowThickness { get; set; } = 3;

    public GlowPanel()
    {
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!GlowActive || GlowSeverity == WorkflowAttentionSeverity.None)
            return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color glow = GlowSeverity switch
        {
            WorkflowAttentionSeverity.Error => Color.FromArgb(248, 113, 113),
            WorkflowAttentionSeverity.Warning => Color.FromArgb(250, 204, 21),
            _ => Color.FromArgb(34, 211, 238)
        };

        Rectangle rect = new Rectangle(GlowThickness, GlowThickness, Width - GlowThickness * 2 - 1, Height - GlowThickness * 2 - 1);
        using var softPen = new Pen(Color.FromArgb(95, glow), GlowThickness + 6);
        using var hardPen = new Pen(Color.FromArgb(235, glow), GlowThickness);
        e.Graphics.DrawRectangle(softPen, rect);
        e.Graphics.DrawRectangle(hardPen, rect);
    }
}
