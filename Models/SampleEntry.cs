namespace RFGAN.SampleMapper.Models;

public class SampleEntry
{
    public string Project { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;       // "X9 Y1"
    public string? RawPath { get; set; }
    public string? LabelPath { get; set; }
    public string? MaskPath { get; set; }

    // Optional detection-optimized C-scan image.
    // This is used only for sample boundary detection. The normal RawPath is still used
    // for mask overlay, delamination percentage calculation and final report images.
    public string? DetectionPath { get; set; }

    public bool HasDetectionImage => !string.IsNullOrWhiteSpace(DetectionPath);

    public bool IsComplete =>
           !string.IsNullOrWhiteSpace(RawPath) &&
           !string.IsNullOrWhiteSpace(LabelPath) &&
           !string.IsNullOrWhiteSpace(MaskPath);
}