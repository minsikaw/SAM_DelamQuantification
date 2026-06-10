using System;
using System.Collections.Generic;
using System.Drawing;

namespace RFGAN.SampleMapper.Models;

public enum SampleRoiCorrectionKind
{
    None = 0,

    // Current terminology: the ROI came from the automatic detector.
    // The old name is kept as an alias so old JSON files and older call sites remain compatible.
    AutoDetected = 1,
    AutoAcceptedHighConfidence = 1,

    // User-edited sample boundary. This is the only state that should be called manually overridden.
    ManualRectangle = 2
}

public sealed class SampleRoiCorrection
{
    public string Project { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string ImageFileName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public SampleRoiCorrectionKind Kind { get; set; } = SampleRoiCorrectionKind.None;
    // Legacy/backward-compatibility field. Do not use this as the UI status.
    // Current UI status is derived from ManualAdjusted + detection confidence.
    public bool Reviewed { get; set; }
    public bool ManualAdjusted { get; set; }
    public Rectangle AutoRect { get; set; }
    public Rectangle ActiveRect { get; set; }
    public Rectangle RecalculatedTsvRect { get; set; }
    public double DetectionConfidence { get; set; }
    public string DetectionConfidenceLevel { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public bool HasActiveRect => ActiveRect.Width > 1 && ActiveRect.Height > 1;

    public static string MakeKey(string project, string position)
        => $"{Normalize(project)}::{Normalize(position)}";

    public string Key => MakeKey(Project, Position);

    private static string Normalize(string value)
        => (value ?? string.Empty).Trim().ToUpperInvariant();
}

public sealed class SampleRoiCorrectionFile
{
    public int Version { get; set; } = 1;
    public DateTime SavedAt { get; set; } = DateTime.Now;
    public List<SampleRoiCorrection> Corrections { get; set; } = new();
}
