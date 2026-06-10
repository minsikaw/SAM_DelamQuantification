using System.Collections.Generic;
using System.Drawing;

namespace RFGAN.SampleMapper.Models;

public enum ColorQuantificationRoiMode
{
    FullImage = 0,
    DetectedSample = 1,
    ManualRoi = 2,
    DetectedSampleAndManualRoi = 3,
    DetectedTsv = 4,
    DetectedTsvAndManualRoi = 5
}

public enum ManualRoiShape
{
    Rectangle = 0,
    Polygon = 1
}

public sealed class ManualRoiDefinition
{
    public ManualRoiShape Shape { get; set; } = ManualRoiShape.Rectangle;
    public Rectangle Rectangle { get; set; } = Rectangle.Empty;
    public List<Point> PolygonPoints { get; set; } = new();

    public bool HasValidRoi => Shape switch
    {
        ManualRoiShape.Rectangle => Rectangle.Width > 1 && Rectangle.Height > 1,
        ManualRoiShape.Polygon => PolygonPoints.Count >= 3,
        _ => false
    };

    public string Describe()
    {
        return Shape switch
        {
            ManualRoiShape.Rectangle when Rectangle.Width > 1 && Rectangle.Height > 1 =>
                $"Manual rectangle X={Rectangle.X}, Y={Rectangle.Y}, W={Rectangle.Width}, H={Rectangle.Height}",
            ManualRoiShape.Polygon when PolygonPoints.Count >= 3 =>
                $"Manual polygon ({PolygonPoints.Count} points)",
            _ => "Manual ROI not set"
        };
    }
}

public sealed class ColorDelamQuantificationSettings
{
    public Color PickedColor { get; set; } = Color.Yellow;
    public bool HasPickedColor { get; set; }

    public ColorQuantificationRoiMode RoiMode { get; set; } = ColorQuantificationRoiMode.FullImage;
    public ManualRoiDefinition ManualRoi { get; set; } = new();

    public int HueTolerance { get; set; } = 14;
    public int SaturationTolerance { get; set; } = 90;
    public int ValueTolerance { get; set; } = 115;
    public int MinimumValue { get; set; } = 120;
    public int MinimumBlobArea { get; set; } = 12;
    public bool RemoveSmallBlobs { get; set; } = true;

    public string DescribeColorRule()
    {
        return $"Picked RGB({PickedColor.R},{PickedColor.G},{PickedColor.B}); HSV tolerance H±{HueTolerance}, S±{SaturationTolerance}, V±{ValueTolerance}, min V={MinimumValue}, min blob={MinimumBlobArea}px";
    }
}

public sealed class ColorDelamQuantificationResult
{
    public bool Success { get; set; }
    public string FailureReason { get; set; } = string.Empty;
    public string InputPath { get; set; } = string.Empty;
    public string OutputPath { get; set; } = string.Empty;
    public string SampleName { get; set; } = string.Empty;

    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    public int RoiPixels { get; set; }
    public int MatchedPixels { get; set; }
    public double DelamPercent { get; set; }

    public int TsvRoiPixels { get; set; }
    public int TsvMatchedPixels { get; set; }
    public double TsvDelamPercent { get; set; }
    public bool UsedTsvRoi { get; set; }

    public Color PickedColor { get; set; } = Color.Empty;
    public string RoiDescription { get; set; } = string.Empty;
    public string ColorRuleDescription { get; set; } = string.Empty;

    public bool UsedDetectedSampleRoi { get; set; }
    public bool UsedManualRoi { get; set; }
    public double DetectionConfidence { get; set; }
    public string DetectionConfidenceLevel { get; set; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; set; } = new List<string>();
}
