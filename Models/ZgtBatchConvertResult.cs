using System;
using System.Collections.Generic;
using System.Linq;

namespace RFGAN.SampleMapper.Models;

public sealed class ZgtBatchConvertItem
{
    public string SourceZgtPath { get; set; } = string.Empty;
    public string GeneratedPngPath { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public DateTime SourceCreatedLocal { get; set; }
    public DateTime GeneratedAtLocal { get; set; }
}

public sealed class ZgtBatchConvertResult
{
    public string InputFolder { get; set; } = string.Empty;
    public string OutputFolder { get; set; } = string.Empty;
    public DateTime ExportedAtLocal { get; set; }

    // "Measurement" = regular C-scan export used for overlay/reporting.
    // "Detection" = detection-optimized C-scan export used only to find sample boundaries.
    public string ExportPurpose { get; set; } = "Measurement";

    public bool IsDetectionExport => string.Equals(ExportPurpose, "Detection", StringComparison.OrdinalIgnoreCase);

    public List<ZgtBatchConvertItem> Items { get; } = new();

    public IReadOnlyList<string> SourceZgtPaths => Items.Select(i => i.SourceZgtPath).ToList();
    public IReadOnlyList<string> GeneratedPngPaths => Items.Select(i => i.GeneratedPngPath).ToList();
}