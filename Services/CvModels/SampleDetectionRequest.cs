using OpenCvSharp;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class SampleDetectionRequest
{
    public string ImagePath { get; set; } = string.Empty;
    public string? DetectionImagePath { get; set; }
    public SampleType SampleType { get; set; } = SampleType.RfGanWithTsv;
    public string? ProjectRoot { get; set; }
    public string? ActivePresetId { get; set; }
    public string? PipelineConfigPath { get; set; }
    public bool SaveDiagnostics { get; set; }
    public string? DiagnosticsOutputDir { get; set; }
    public string? DiagnosticsBaseName { get; set; }
    public Rect? ManualReferenceRect { get; set; }
    public CvModelManifest? LockedModel { get; set; }
    public bool AllowLegacyFallback { get; set; } = true;

    public string EffectiveImagePath => !string.IsNullOrWhiteSpace(DetectionImagePath) ? DetectionImagePath! : ImagePath;
}

public interface ISampleDetectionService
{
    SamDetectionResult Detect(SampleDetectionRequest request);
}

public interface ICvDetectionBackend
{
    string BackendType { get; }
    SamDetectionResult Detect(SampleDetectionRequest request, CvModelManifest model);
}

public interface ICvBackendFactory
{
    ICvDetectionBackend Create(CvModelManifest model);
}
