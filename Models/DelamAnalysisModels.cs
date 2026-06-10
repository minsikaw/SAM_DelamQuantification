using System;
using System.Collections.Generic;
using System.Drawing;

namespace RFGAN.SampleMapper.Models;

public enum DelamAnalysisMethod
{
    Mask = 0,
    ColorRange = 1
}

public sealed class DelamAnalysisResult
{
    public string Project { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string RawImagePath { get; set; } = string.Empty;
    public string LabelImagePath { get; set; } = string.Empty;
    public string MaskImagePath { get; set; } = string.Empty;
    public string DetectionImagePath { get; set; } = string.Empty;

    public DelamAnalysisMethod Method { get; set; } = DelamAnalysisMethod.Mask;
    public string MethodLabel { get; set; } = "Mask";

    public bool Success { get; set; }
    public string FailureReason { get; set; } = string.Empty;

    public double WholeDelamPercent { get; set; }
    public double TsvDelamPercent { get; set; }
    public int SampleAreaPixels { get; set; }
    public int WholeDelamPixels { get; set; }
    public int TsvAreaPixels { get; set; }
    public int TsvDelamPixels { get; set; }

    public Rectangle SampleRect { get; set; }
    public Rectangle TsvRect { get; set; }
    public string RoiSource { get; set; } = "Auto Detected";

    public bool AutoFailed { get; set; }
    public string AutoDecisionReason { get; set; } = string.Empty;

    public bool HasManualDecision { get; set; }
    public bool ManualFailed { get; set; }
    public string ManualDecisionLabel { get; set; } = string.Empty;

    public bool FinalFailed => HasManualDecision ? ManualFailed : AutoFailed;
    public string FinalDecisionText => FinalFailed ? "FAIL" : "PASS";
    public string AutoDecisionText => AutoFailed ? "FAIL" : "PASS";

    public string ColorRuleDescription { get; set; } = string.Empty;
    public List<string> Warnings { get; set; } = new();
    public DateTime AnalysedAt { get; set; } = DateTime.Now;

    public static string MakeKey(string project, string position)
        => $"{Normalize(project)}::{Normalize(position)}";

    public string Key => MakeKey(Project, Position);

    private static string Normalize(string value)
        => (value ?? string.Empty).Trim().ToUpperInvariant();
}

public sealed class DelamAnalysisResultFile
{
    public int Version { get; set; } = 1;
    public DateTime SavedAt { get; set; } = DateTime.Now;
    public List<DelamAnalysisResult> Results { get; set; } = new();
}
