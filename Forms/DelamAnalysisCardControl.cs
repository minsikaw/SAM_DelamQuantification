using RFGAN.SampleMapper.Models;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class DelamAnalysisCardControl : UserControl
{
    private DelamAnalysisResult? _result;

    public event EventHandler<DelamAnalysisResult>? ManualPassRequested;
    public event EventHandler<DelamAnalysisResult>? ManualFailRequested;
    public event EventHandler<DelamAnalysisResult>? ClearManualRequested;
    public event EventHandler<DelamAnalysisResult>? SelectedResultChanged;
    public event EventHandler<DelamAnalysisResult>? PreviewRequested;

    public DelamAnalysisCardControl()
    {
        InitializeComponent();
        Click += (_, _) => RaiseSelected();
        DoubleClick += (_, _) => RaisePreviewRequested();
        foreach (Control child in Controls)
        {
            child.Click += (_, _) => RaiseSelected();
            if (child is not Button)
                child.DoubleClick += (_, _) => RaisePreviewRequested();
        }
        btnManualPass.Click += (_, _) => { if (_result is not null) ManualPassRequested?.Invoke(this, _result); };
        btnManualFail.Click += (_, _) => { if (_result is not null) ManualFailRequested?.Invoke(this, _result); };
        btnClearManual.Click += (_, _) => { if (_result is not null) ClearManualRequested?.Invoke(this, _result); };
    }

    public void SetResult(DelamAnalysisResult result)
    {
        _result = result;
        lblPosition.Text = result.Position;
        lblMethod.Text = $"Method: {result.MethodLabel}";
        lblWhole.Text = result.Success ? $"Whole delam: {result.WholeDelamPercent:0.##}%" : "Whole delam: pending";
        lblTsv.Text = result.Success ? $"TSV delam: {result.TsvDelamPercent:0.##}%" : "TSV delam: pending";

        if (!result.Success)
        {
            lblStatus.Text = "Analysis failed";
            lblDecision.Text = result.FailureReason;
            BackColor = Color.FromArgb(63, 29, 29);
            return;
        }

        if (result.HasManualDecision)
        {
            lblStatus.Text = result.FinalFailed ? "FAIL — Manual Selection" : "PASS — Manual Selection";
            lblDecision.Text = $"Auto: {result.AutoDecisionText}; Final: {result.FinalDecisionText}";
            BackColor = Color.FromArgb(30, 58, 138);
        }
        else if (result.AutoFailed)
        {
            lblStatus.Text = "FAIL";
            lblDecision.Text = result.AutoDecisionReason;
            BackColor = Color.FromArgb(127, 29, 29);
        }
        else
        {
            lblStatus.Text = "PASS";
            lblDecision.Text = result.AutoDecisionReason;
            BackColor = Color.FromArgb(20, 83, 45);
        }
    }

    private void RaiseSelected()
    {
        if (_result is not null)
            SelectedResultChanged?.Invoke(this, _result);
    }

    private void RaisePreviewRequested()
    {
        if (_result is not null)
        {
            SelectedResultChanged?.Invoke(this, _result);
            PreviewRequested?.Invoke(this, _result);
        }
    }
}
