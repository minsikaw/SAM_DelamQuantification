using RFGAN.SampleMapper.Models;
using System.Text.Json;

namespace RFGAN.SampleMapper.Services;

public static class SampleDetectionPresetStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string PresetDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper",
        "DetectionPresets");

    public static List<SampleDetectionPreset> LoadAll()
    {
        EnsureDefaults();

        var presets = BuiltInPresets();
        if (!Directory.Exists(PresetDirectory))
            return presets;

        foreach (string file in Directory.GetFiles(PresetDirectory, "*.json"))
        {
            try
            {
                var preset = JsonSerializer.Deserialize<SampleDetectionPreset>(File.ReadAllText(file), JsonOptions);
                if (preset is not null && !string.IsNullOrWhiteSpace(preset.Name))
                {
                    preset.IsBuiltIn = false;
                    presets.Add(preset);
                }
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("Could not load detection preset {PresetFile}. Error={Error}", file, ex.Message);
            }
        }

        return presets
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(p => p.IsBuiltIn)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static void SaveCustom(SampleDetectionPreset preset)
    {
        Directory.CreateDirectory(PresetDirectory);
        preset.IsBuiltIn = false;
        preset.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(preset.Id))
            preset.Id = Guid.NewGuid().ToString("N");

        string safeName = MakeSafeFileName(preset.Name);
        string path = Path.Combine(PresetDirectory, $"{safeName}_{preset.Id}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(preset, JsonOptions));
    }

    public static string ExportJson(SampleDetectionPreset preset)
        => JsonSerializer.Serialize(preset, JsonOptions);

    public static SampleDetectionPreset? ImportJson(string filePath)
    {
        try
        {
            var preset = JsonSerializer.Deserialize<SampleDetectionPreset>(File.ReadAllText(filePath), JsonOptions);
            if (preset is null)
                return null;
            preset.IsBuiltIn = false;
            if (string.IsNullOrWhiteSpace(preset.Id))
                preset.Id = Guid.NewGuid().ToString("N");
            SaveCustom(preset);
            return preset;
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("Could not import detection preset {PresetFile}. Error={Error}", filePath, ex.Message);
            return null;
        }
    }

    public static List<SampleDetectionPreset> BuiltInPresets()
    {
        SampleDetectionParameters Balanced() => SampleDetectionParameters.CreateBalanced();

        var conservative = Balanced();
        conservative.Name = "Conservative";
        conservative.MinAreaFraction = 0.015;
        conservative.MinSolidity = 0.55;
        conservative.MinRectangularity = 0.35;
        conservative.RejectBorderTouching = true;
        conservative.OversizePenalty = 2.8;
        conservative.FinalPadding = -1;

        var tight = Balanced();
        tight.Name = "Tight";
        tight.OccupancyThreshold = 0.42;
        tight.EnableEdgeSnap = true;
        tight.MaxSnapDistance = 24;
        tight.PaddingAfterSnap = -1;
        tight.FinalPadding = -2;

        var lowContrast = Balanced();
        lowContrast.Name = "Low contrast SAM";
        lowContrast.ClaheClipLimit = 3.0;
        lowContrast.ClaheTileGridSize = 6;
        lowContrast.BlurType = SampleDetectionBlurType.Gaussian;
        lowContrast.BlurKernelSize = 3;
        lowContrast.ThresholdMode = SampleDetectionThresholdMode.AdaptiveGaussian;
        lowContrast.AdaptiveBlockSize = 41;
        lowContrast.AdaptiveC = 3.0;
        lowContrast.MinRectangularity = 0.20;

        var noisy = Balanced();
        noisy.Name = "Noisy background";
        noisy.BlurType = SampleDetectionBlurType.Median;
        noisy.BlurKernelSize = 5;
        noisy.OpenKernelSize = 5;
        noisy.CloseKernelSize = 11;
        noisy.OpenIterations = 1;
        noisy.CloseIterations = 2;
        noisy.RejectBorderTouching = true;
        noisy.TopBandPenalty = 0.45;
        noisy.BorderPenalty = 0.45;

        return new List<SampleDetectionPreset>
        {
            BuiltIn("builtin_conservative", "Conservative", "Strict filtering; useful when artifacts are selected too often.", conservative),
            BuiltIn("builtin_balanced", "Balanced", "Default explainable CV calibration preset.", Balanced()),
            BuiltIn("builtin_tight", "Tight", "Pulls ROI inward; useful when acoustic halo inflates the die boundary.", tight),
            BuiltIn("builtin_low_contrast", "Low contrast SAM", "More local contrast and adaptive thresholding.", lowContrast),
            BuiltIn("builtin_noisy_background", "Noisy background", "Stronger denoising and morphology for mottled scans.", noisy)
        };
    }

    private static SampleDetectionPreset BuiltIn(string id, string name, string description, SampleDetectionParameters parameters)
    {
        parameters.Name = name;
        return new SampleDetectionPreset
        {
            Id = id,
            Name = name,
            Description = description,
            IsBuiltIn = true,
            Parameters = parameters,
            CreatedAt = new DateTime(2026, 1, 1),
            UpdatedAt = new DateTime(2026, 1, 1)
        };
    }

    private static void EnsureDefaults()
    {
        Directory.CreateDirectory(PresetDirectory);
    }

    private static string MakeSafeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "preset" : value.Trim().Replace(' ', '_');
    }
}
