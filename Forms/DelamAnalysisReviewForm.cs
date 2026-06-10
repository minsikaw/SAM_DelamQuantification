using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class DelamAnalysisReviewForm : Form
{
    private readonly DelamAnalysisStore _store;
    private readonly List<DelamAnalysisResult> _results;
    private readonly string _projectRoot;
    private DelamAnalysisResult? _selectedResult;

    public DelamAnalysisReviewForm(string projectRoot, IEnumerable<DelamAnalysisResult>? results = null)
    {
        _projectRoot = projectRoot ?? string.Empty;
        _store = new DelamAnalysisStore(_projectRoot);
        _results = (results ?? _store.Results).OrderBy(r => r.Position, StringComparer.OrdinalIgnoreCase).ToList();
        InitializeComponent();
        AppLogger.Info("DelamAnalysisReviewForm", "Constructed. ProjectRoot={ProjectRoot}, ResultCount={ResultCount}", _projectRoot, _results.Count);
        BuildCards();
    }


    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        AppLogger.Info("DelamAnalysisReviewForm", "Form loaded. ProjectRoot={ProjectRoot}, ResultCount={ResultCount}", _projectRoot, _results.Count);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        AppLogger.Info("DelamAnalysisReviewForm", "Form closed. CloseReason={CloseReason}, ProjectRoot={ProjectRoot}, SelectedPosition={SelectedPosition}",
            e.CloseReason, _projectRoot, _selectedResult?.Position ?? "(none)");
        base.OnFormClosed(e);
    }

    private void BuildCards()
    {
        flowCards.Controls.Clear();
        int pass = _results.Count(r => r.Success && !r.FinalFailed);
        int fail = _results.Count(r => r.Success && r.FinalFailed);
        int manual = _results.Count(r => r.HasManualDecision);
        int failedAnalysis = _results.Count(r => !r.Success);
        lblSummary.Text = $"Analysed: {_results.Count}   PASS: {pass}   FAIL: {fail}   Manual Selection: {manual}   Analysis failed: {failedAnalysis}";
        AppLogger.Info("DelamAnalysisReviewForm", "Cards rebuilt. Total={Total}, Pass={Pass}, Fail={Fail}, Manual={Manual}, AnalysisFailed={AnalysisFailed}",
            _results.Count, pass, fail, manual, failedAnalysis);

        foreach (var result in _results)
        {
            var card = new DelamAnalysisCardControl();
            card.SetResult(result);
            card.SelectedResultChanged += (_, r) => ShowDetails(r);
            card.PreviewRequested += (_, r) => OpenOverlayPreview(r);
            card.ManualPassRequested += (_, r) => ApplyManualDecision(r, failed: false);
            card.ManualFailRequested += (_, r) => ApplyManualDecision(r, failed: true);
            card.ClearManualRequested += (_, r) => ClearManualDecision(r);
            flowCards.Controls.Add(card);
        }

        if (_results.Count > 0)
            ShowDetails(_results[0]);
        else
            btnOpenOverlay.Enabled = false;
    }

    private void ApplyManualDecision(DelamAnalysisResult result, bool failed)
    {
        LoggerHelper.Information("DELAM REVIEW: Manual final decision set for {Position}. Final={Final}",
            result.Position, failed ? "FAIL" : "PASS");
        AppLogger.Info("DelamAnalysisReviewForm", "Manual final decision set. Position={Position}, Final={Final}", result.Position, failed ? "FAIL" : "PASS");

        result.HasManualDecision = true;
        result.ManualFailed = failed;
        result.ManualDecisionLabel = "Manual Selection";
        result.Warnings.RemoveAll(w => w.Contains("Manual Selection", StringComparison.OrdinalIgnoreCase));
        result.Warnings.Insert(0, $"Final result was set to {(failed ? "FAIL" : "PASS")} by Manual Selection.");
        _store.Upsert(result);
        BuildCards();
        ShowDetails(result);
    }

    private void ClearManualDecision(DelamAnalysisResult result)
    {
        LoggerHelper.Information("DELAM REVIEW: Manual final decision cleared for {Position}", result.Position);
        AppLogger.Info("DelamAnalysisReviewForm", "Manual final decision cleared. Position={Position}", result.Position);

        result.HasManualDecision = false;
        result.ManualFailed = false;
        result.ManualDecisionLabel = string.Empty;
        result.Warnings.RemoveAll(w => w.Contains("Manual Selection", StringComparison.OrdinalIgnoreCase));
        _store.Upsert(result);
        BuildCards();
        ShowDetails(result);
    }

    private void ShowDetails(DelamAnalysisResult r)
    {
        AppLogger.Info("DelamAnalysisReviewForm", "Card/details selected. Position={Position}, Success={Success}, Method={Method}, Whole={Whole:0.##}, Tsv={Tsv:0.##}, FinalFailed={FinalFailed}",
            r.Position, r.Success, r.MethodLabel, r.WholeDelamPercent, r.TsvDelamPercent, r.FinalFailed);
        _selectedResult = r;
        btnOpenOverlay.Enabled = r.Success;
        txtDetails.Text =
            $"Sample: {r.Position}\r\n" +
            $"Method: {r.MethodLabel}\r\n" +
            $"ROI source: {r.RoiSource}\r\n" +
            $"Whole delam: {r.WholeDelamPercent:0.##}%\r\n" +
            $"TSV delam: {r.TsvDelamPercent:0.##}%\r\n" +
            $"Sample pixels: {r.SampleAreaPixels:N0}\r\n" +
            $"Delam pixels: {r.WholeDelamPixels:N0}\r\n" +
            $"TSV pixels: {r.TsvAreaPixels:N0}\r\n" +
            $"TSV delam pixels: {r.TsvDelamPixels:N0}\r\n\r\n" +
            $"Auto result: {r.AutoDecisionText}\r\n" +
            $"Auto reason: {r.AutoDecisionReason}\r\n" +
            $"Final result: {r.FinalDecisionText}{(r.HasManualDecision ? " — Manual Selection" : string.Empty)}\r\n\r\n" +
            $"Analysed at: {r.AnalysedAt}\r\n\r\n" +
            $"Warnings:\r\n- " + string.Join("\r\n- ", r.Warnings.DefaultIfEmpty("None"));
    }

    private void btnOpenOverlay_Click(object? sender, EventArgs e)
    {
        AppLogger.Info("DelamAnalysisReviewForm", "Open overlay clicked. SelectedPosition={SelectedPosition}", _selectedResult?.Position ?? "(none)");
        if (_selectedResult is null)
        {
            MessageBox.Show(this, "Select a sample first.", "No sample selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        OpenOverlayPreview(_selectedResult);
    }

    private void OpenOverlayPreview(DelamAnalysisResult result)
    {
        try
        {
            if (!result.Success)
            {
                MessageBox.Show(this, "This sample does not have a successful analysis result to preview.", "Preview unavailable", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            LoggerHelper.Information("DELAM REVIEW: Opening overlay preview for {Position}. Method={Method}, Raw={RawPath}, Mask={MaskPath}",
                result.Position, result.MethodLabel, result.RawImagePath, result.MaskImagePath);
            AppLogger.Info("DelamAnalysisReviewForm", "Opening overlay preview. Position={Position}, Method={Method}, Raw={RawPath}, Mask={MaskPath}",
                result.Position, result.MethodLabel, result.RawImagePath, result.MaskImagePath);

            using var preview = new DelamAnalysisOverlayPreviewForm(_projectRoot, result);
            preview.ShowDialog(this);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "DELAM REVIEW: Failed to open overlay preview for {Position}", result.Position);
            AppLogger.Error("DelamAnalysisReviewForm", ex, "Failed to open overlay preview. Position={Position}", result.Position);
            MessageBox.Show(this, "Could not open the overlay preview:\r\n" + ex.Message, "Preview error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
