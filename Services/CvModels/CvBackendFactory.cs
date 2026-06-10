using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class CvBackendFactory : ICvBackendFactory
{
    public ICvDetectionBackend Create(CvModelManifest model)
    {
        string type = string.IsNullOrWhiteSpace(model.BackendType) ? CvBackendTypes.ClassicalOpenCv : model.BackendType.Trim();
        if (type.Equals(CvBackendTypes.ClassicalOpenCv, StringComparison.OrdinalIgnoreCase))
            return new ClassicalOpenCvDetectionBackend();

        throw new NotSupportedException($"CV backend '{type}' is not supported by this application build. Import a ClassicalOpenCv model or add a backend plugin first.");
    }
}
