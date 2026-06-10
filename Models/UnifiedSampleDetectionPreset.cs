using System.Drawing;
using System.Text.Json.Serialization;
using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper.Models;

public sealed class UnifiedSampleDetectionPreset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string PresetName { get; set; } = "Balanced";
    public string SampleType { get; set; } = RFGAN.SampleMapper.Services.SampleType.RfGanWithTsv.ToString();
    public string Description { get; set; } = string.Empty;
    public int Version { get; set; } = 2;
    public bool IsBuiltIn { get; set; }
    public bool IsLegacyWrapped { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public SampleGeometrySettings Geometry { get; set; } = new();
    public SampleDetectionParameters DetectionParameters { get; set; } = SampleDetectionParameters.CreateDefault();
    public PresetVisualizationSettings Visualization { get; set; } = new();

    [JsonIgnore]
    public RFGAN.SampleMapper.Services.SampleType ParsedSampleType
        => Enum.TryParse(SampleType, ignoreCase: true, out RFGAN.SampleMapper.Services.SampleType type)
            ? type
            : RFGAN.SampleMapper.Services.SampleType.RfGanWithTsv;

    public override string ToString() => PresetName;

    public UnifiedSampleDetectionPreset Clone() => new()
    {
        Id = Id,
        PresetName = PresetName,
        SampleType = SampleType,
        Description = Description,
        Version = Version,
        IsBuiltIn = IsBuiltIn,
        IsLegacyWrapped = IsLegacyWrapped,
        CreatedAt = CreatedAt,
        UpdatedAt = UpdatedAt,
        Geometry = Geometry.Clone(),
        DetectionParameters = DetectionParameters.Clone(),
        Visualization = Visualization.Clone()
    };

    public SamplePreset ToLegacySamplePresetBridge()
    {
        Rectangle? outer = Geometry.OuterRoiPixels;
        int imageW = Math.Max(1, Geometry.ReferenceImageWidth > 0 ? Geometry.ReferenceImageWidth : (outer?.Right ?? Geometry.ExpectedWidth));
        int imageH = Math.Max(1, Geometry.ReferenceImageHeight > 0 ? Geometry.ReferenceImageHeight : (outer?.Bottom ?? Geometry.ExpectedHeight));
        int expectedW = Math.Max(1, Geometry.ExpectedWidth > 0 ? Geometry.ExpectedWidth : (outer?.Width ?? 1));
        int expectedH = Math.Max(1, Geometry.ExpectedHeight > 0 ? Geometry.ExpectedHeight : (outer?.Height ?? 1));

        double normLeft = outer.HasValue ? outer.Value.X / (double)imageW : 0.0;
        double normTop = outer.HasValue ? outer.Value.Y / (double)imageH : 0.0;
        double normWidth = outer.HasValue ? outer.Value.Width / (double)imageW : expectedW / (double)imageW;
        double normHeight = outer.HasValue ? outer.Value.Height / (double)imageH : expectedH / (double)imageH;

        double tolW = Geometry.WidthTolerance > 0 && expectedW > 0 ? Geometry.WidthTolerance / (double)expectedW : DetectionParameters.WidthTolerance;
        double tolH = Geometry.HeightTolerance > 0 && expectedH > 0 ? Geometry.HeightTolerance / (double)expectedH : DetectionParameters.HeightTolerance;

        return new SamplePreset
        {
            Id = Id,
            Name = PresetName,
            SampleType = ParsedSampleType,
            ReferenceImagePath = Geometry.ReferenceImagePath,
            ReferenceImageWidth = imageW,
            ReferenceImageHeight = imageH,
            ReferenceRectWidth = expectedW,
            ReferenceRectHeight = expectedH,
            ToleranceFraction = Math.Clamp(Math.Max(tolW, tolH), 0.02, 0.50),
            NormLeft = Math.Clamp(normLeft, 0, 1),
            NormTop = Math.Clamp(normTop, 0, 1),
            NormWidth = Math.Clamp(normWidth, 0.001, 1),
            NormHeight = Math.Clamp(normHeight, 0.001, 1),
            UnifiedPresetId = Id
        };
    }
}

public sealed class SampleGeometrySettings
{
    public Rectangle? OuterRoiPixels { get; set; }

    public int ExpectedWidth { get; set; }
    public int ExpectedHeight { get; set; }
    public double ExpectedWidthNorm { get; set; }
    public double ExpectedHeightNorm { get; set; }
    public int WidthTolerance { get; set; }
    public int HeightTolerance { get; set; }
    public double ExpectedAspectRatio { get; set; }
    public string Orientation { get; set; } = "Unknown";

    public int ReferenceImageWidth { get; set; }
    public int ReferenceImageHeight { get; set; }
    public string ReferenceImagePath { get; set; } = string.Empty;

    public List<SpecialRelativeRoi> SpecialRois { get; set; } = new();

    public SampleGeometrySettings Clone() => new()
    {
        OuterRoiPixels = OuterRoiPixels,
        ExpectedWidth = ExpectedWidth,
        ExpectedHeight = ExpectedHeight,
        ExpectedWidthNorm = ExpectedWidthNorm,
        ExpectedHeightNorm = ExpectedHeightNorm,
        WidthTolerance = WidthTolerance,
        HeightTolerance = HeightTolerance,
        ExpectedAspectRatio = ExpectedAspectRatio,
        Orientation = Orientation,
        ReferenceImageWidth = ReferenceImageWidth,
        ReferenceImageHeight = ReferenceImageHeight,
        ReferenceImagePath = ReferenceImagePath,
        SpecialRois = SpecialRois.Select(r => r.Clone()).ToList()
    };
}

public sealed class SpecialRelativeRoi
{
    public string Name { get; set; } = "TSV";
    public string Type { get; set; } = "TSV";

    public double RelativeX { get; set; }
    public double RelativeY { get; set; }
    public double RelativeWidth { get; set; }
    public double RelativeHeight { get; set; }

    public bool Enabled { get; set; } = true;

    public SpecialRelativeRoi Clone() => new()
    {
        Name = Name,
        Type = Type,
        RelativeX = RelativeX,
        RelativeY = RelativeY,
        RelativeWidth = RelativeWidth,
        RelativeHeight = RelativeHeight,
        Enabled = Enabled
    };
}

public sealed class PresetVisualizationSettings
{
    public bool ShowOuterRoiOverlay { get; set; } = true;
    public bool ShowSpecialRoiOverlay { get; set; } = true;
    public bool ShowMaskOverlay { get; set; } = true;
    public string PreferredColorMap { get; set; } = "Default";
    public double OverlayOpacity { get; set; } = 0.35;

    public PresetVisualizationSettings Clone() => new()
    {
        ShowOuterRoiOverlay = ShowOuterRoiOverlay,
        ShowSpecialRoiOverlay = ShowSpecialRoiOverlay,
        ShowMaskOverlay = ShowMaskOverlay,
        PreferredColorMap = PreferredColorMap,
        OverlayOpacity = OverlayOpacity
    };
}

public sealed class SpecialAbsoluteRoiResult
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public OpenCvSharp.Rect Rect { get; set; }
}
