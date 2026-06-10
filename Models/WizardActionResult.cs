using System.Collections.Generic;

namespace RFGAN.SampleMapper.Models;

public sealed class WizardActionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    public string? ProjectFolder { get; set; }
    public string? SampleFolder { get; set; }
    public string? LabelFolder { get; set; }
    public string? MaskFolder { get; set; }
    public string? OutputFolder { get; set; }

    public int CandidateCount { get; set; }
    public int TotalSamples { get; set; }
    public int CompleteSamples { get; set; }
    public int SelectedSamples { get; set; }
    public int LinkedLabels { get; set; }
    public int LinkedMasks { get; set; }
    public int Processed { get; set; }
    public int SkippedIncomplete { get; set; }
    public int Failed { get; set; }

    public List<string> Items { get; set; } = new();

    public static WizardActionResult Ok(string message)
    {
        return new WizardActionResult
        {
            Success = true,
            Message = message
        };
    }

    public static WizardActionResult Fail(string message)
    {
        return new WizardActionResult
        {
            Success = false,
            Message = message
        };
    }
}
