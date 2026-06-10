using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class SampleDetectionService : ISampleDetectionService
{
    private static readonly Lazy<SampleDetectionService> LazyDefault = new(() => new SampleDetectionService(CvModelRegistry.Default, new CvBackendFactory()));
    private readonly CvModelRegistry _modelRegistry;
    private readonly ICvBackendFactory _backendFactory;

    public static SampleDetectionService Default => LazyDefault.Value;

    public SampleDetectionService(CvModelRegistry modelRegistry, ICvBackendFactory backendFactory)
    {
        _modelRegistry = modelRegistry;
        _backendFactory = backendFactory;
    }

    public SamDetectionResult Detect(SampleDetectionRequest request)
    {
        if (request is null)
            throw new ArgumentNullException(nameof(request));

        CvModelManifest model = request.LockedModel?.Clone() ?? ResolveModel(request);
        if (string.IsNullOrWhiteSpace(model.ConfigHash))
            model.ConfigHash = CvModelRegistry.ComputeManifestHash(model);

        try
        {
            ICvDetectionBackend backend = _backendFactory.Create(model);
            AppLogger.Info("SampleDetectionService", "Detect. Image={Image}, SampleType={SampleType}, Model={ModelId} {ModelVersion}, Backend={Backend}",
                request.EffectiveImagePath, request.SampleType, model.ModelId, model.ModelVersion, backend.BackendType);
            SamDetectionResult result = backend.Detect(request, model);
            result.ModelId = string.IsNullOrWhiteSpace(result.ModelId) ? model.ModelId : result.ModelId;
            result.ModelVersion = string.IsNullOrWhiteSpace(result.ModelVersion) ? model.ModelVersion : result.ModelVersion;
            result.ModelConfigHash = string.IsNullOrWhiteSpace(result.ModelConfigHash) ? model.ConfigHash : result.ModelConfigHash;
            result.ModelBackendType = string.IsNullOrWhiteSpace(result.ModelBackendType) ? model.BackendType : result.ModelBackendType;
            return result;
        }
        catch (Exception ex)
        {
            AppLogger.Error("SampleDetectionService", ex, "Detection failed. Image={Image}, Model={ModelId} {ModelVersion}", request.EffectiveImagePath, model.ModelId, model.ModelVersion);
            return new SamDetectionResult
            {
                Success = false,
                FailureReason = ex.Message,
                SampleType = request.SampleType,
                ConfidenceLevel = "Failed",
                ModelId = model.ModelId,
                ModelVersion = model.ModelVersion,
                ModelConfigHash = model.ConfigHash,
                ModelBackendType = model.BackendType,
                ModelConfigPath = model.SourceFile,
                ManualReviewRecommended = true
            };
        }
    }

    private CvModelManifest ResolveModel(SampleDetectionRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.PipelineConfigPath) && File.Exists(request.PipelineConfigPath))
            return _modelRegistry.LoadManifestFromFile(request.PipelineConfigPath);

        return _modelRegistry.GetActiveModel(request.SampleType);
    }
}
