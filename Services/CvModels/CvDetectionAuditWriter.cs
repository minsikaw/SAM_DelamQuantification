using System.Text.Json;
using System.Text.Json.Serialization;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public static class CvDetectionAuditWriter
{
    public static void WriteResultSidecar(string outputFolder, SamDetectionResult result, SampleDetectionRequest request, CvModelManifest model)
    {
        try
        {
            Directory.CreateDirectory(outputFolder);
            var options = CvModelRegistry.CreateJsonOptions();
            var payload = new
            {
                result.Success,
                result.FailureReason,
                ImagePath = request.EffectiveImagePath,
                request.SampleType,
                result.SampleRect,
                result.TsvRect,
                result.SampleMaskAreaPixels,
                result.Confidence,
                result.ConfidenceLevel,
                result.ManualReviewRecommended,
                result.Warnings,
                Detector = new
                {
                    result.ModelId,
                    result.ModelVersion,
                    result.ModelConfigHash,
                    result.ModelBackendType,
                    result.ModelConfigPath,
                    result.ActivePresetId,
                    result.ActivePresetName,
                    result.DetectionTimestamp
                },
                ActiveModel = model
            };

            File.WriteAllText(Path.Combine(outputFolder, "detection_audit.json"), JsonSerializer.Serialize(payload, options));
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("CV audit writer: could not write result sidecar to {OutputFolder}. Error={Error}", outputFolder, ex.Message);
        }
    }
}
