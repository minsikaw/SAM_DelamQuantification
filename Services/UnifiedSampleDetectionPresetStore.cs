using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public static class UnifiedSampleDetectionPresetStore
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new DrawingRectangleJsonConverter());
        return options;
    }

    public static string PresetDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper",
        "UnifiedDetectionPresets");

    private static string LegacyGeometryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper",
        "Presets",
        "SamplePresets.json");

    private static string LegacyExeGeometryPath => Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "Presets",
        "SamplePresets.json");

    private static string LegacyDetectionDirectory => SampleDetectionPresetStore.PresetDirectory;

    public static List<UnifiedSampleDetectionPreset> LoadAll(bool includeBuiltIns = true, bool includeLegacyWrapped = true)
    {
        Directory.CreateDirectory(PresetDirectory);
        var presets = includeBuiltIns ? BuiltInPresets() : new List<UnifiedSampleDetectionPreset>();

        foreach (string file in Directory.Exists(PresetDirectory) ? Directory.GetFiles(PresetDirectory, "*.json") : Array.Empty<string>())
        {
            try
            {
                UnifiedSampleDetectionPreset? preset = JsonSerializer.Deserialize<UnifiedSampleDetectionPreset>(File.ReadAllText(file), JsonOptions);
                if (preset is not null && !string.IsNullOrWhiteSpace(preset.PresetName))
                {
                    Normalize(preset);
                    preset.IsBuiltIn = false;
                    presets.Add(preset);
                }
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("Unified preset store: could not load {PresetFile}. Error={Error}", file, ex.Message);
            }
        }

        if (includeLegacyWrapped)
        {
            presets.AddRange(LoadLegacyGeometryPresets());
            presets.AddRange(LoadLegacyDetectionPresets());
        }

        return presets
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(p => p.IsBuiltIn)
            .ThenBy(p => p.PresetName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static UnifiedSampleDetectionPreset? GetById(string? presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId))
            return null;
        return LoadAll().FirstOrDefault(p => p.Id.Equals(presetId, StringComparison.OrdinalIgnoreCase));
    }

    public static List<UnifiedSampleDetectionPreset> GetPresetsForType(SampleType type)
        => LoadAll().Where(p => p.ParsedSampleType == type).ToList();

    public static void SaveCustom(UnifiedSampleDetectionPreset preset)
    {
        Directory.CreateDirectory(PresetDirectory);
        Normalize(preset);
        preset.IsBuiltIn = false;
        preset.IsLegacyWrapped = false;
        preset.UpdatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(preset.Id))
            preset.Id = Guid.NewGuid().ToString("N");

        foreach (string existing in Directory.GetFiles(PresetDirectory, "*.json"))
        {
            try
            {
                UnifiedSampleDetectionPreset? loaded = JsonSerializer.Deserialize<UnifiedSampleDetectionPreset>(File.ReadAllText(existing), JsonOptions);
                if (loaded?.Id.Equals(preset.Id, StringComparison.OrdinalIgnoreCase) == true)
                    File.Delete(existing);
            }
            catch
            {
                // Ignore invalid preset files while saving a valid one.
            }
        }

        string safeName = MakeSafeFileName(preset.PresetName);
        string path = Path.Combine(PresetDirectory, $"{safeName}_{preset.Id}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(preset, JsonOptions));
        LoggerHelper.Information("Unified preset store: saved {PresetName} to {Path}", preset.PresetName, path);
    }

    public static bool DeleteCustom(string? presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId) || !Directory.Exists(PresetDirectory))
            return false;

        bool deleted = false;
        foreach (string file in Directory.GetFiles(PresetDirectory, "*.json"))
        {
            try
            {
                UnifiedSampleDetectionPreset? preset = JsonSerializer.Deserialize<UnifiedSampleDetectionPreset>(File.ReadAllText(file), JsonOptions);
                if (preset?.Id.Equals(presetId, StringComparison.OrdinalIgnoreCase) == true)
                {
                    File.Delete(file);
                    deleted = true;
                    LoggerHelper.Information("Unified preset store: deleted custom preset {PresetId} from {Path}", presetId, file);
                }
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("Unified preset store: could not inspect {PresetFile} while deleting. Error={Error}", file, ex.Message);
            }
        }

        return deleted;
    }

    public static string ExportJson(UnifiedSampleDetectionPreset preset)
        => JsonSerializer.Serialize(preset, JsonOptions);

    public static UnifiedSampleDetectionPreset? ImportJson(string filePath)
    {
        try
        {
            string json = File.ReadAllText(filePath);
            using JsonDocument doc = JsonDocument.Parse(json);
            bool looksUnified = doc.RootElement.TryGetProperty("PresetName", out _) ||
                                doc.RootElement.TryGetProperty("Geometry", out _) ||
                                doc.RootElement.TryGetProperty("DetectionParameters", out _);

            UnifiedSampleDetectionPreset? unified = null;
            if (looksUnified)
            {
                unified = JsonSerializer.Deserialize<UnifiedSampleDetectionPreset>(json, JsonOptions);
                if (unified is not null && !string.IsNullOrWhiteSpace(unified.PresetName))
                {
                    Normalize(unified);
                    if (string.IsNullOrWhiteSpace(unified.Id) || unified.Id.StartsWith("builtin_", StringComparison.OrdinalIgnoreCase) || unified.IsBuiltIn)
                        unified.Id = Guid.NewGuid().ToString("N");
                    unified.IsBuiltIn = false;
                    unified.IsLegacyWrapped = false;
                    SaveCustom(unified);
                    return unified;
                }
            }

            SampleDetectionPreset? legacyDetection = JsonSerializer.Deserialize<SampleDetectionPreset>(json, JsonOptions);
            if (legacyDetection is not null && !string.IsNullOrWhiteSpace(legacyDetection.Name))
            {
                unified = FromLegacyDetectionPreset(legacyDetection);
                unified.Id = Guid.NewGuid().ToString("N");
                unified.IsBuiltIn = false;
                unified.IsLegacyWrapped = false;
                SaveCustom(unified);
                return unified;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("Unified preset store: could not import {PresetFile}. Error={Error}", filePath, ex.Message);
        }

        return null;
    }

    public static List<UnifiedSampleDetectionPreset> BuiltInPresets()
        => SampleDetectionPresetStore.BuiltInPresets().Select(p => FromLegacyDetectionPreset(p, isBuiltIn: true)).ToList();

    public static UnifiedSampleDetectionPreset FromLegacyGeometryPreset(SamplePreset preset)
    {
        int imgW = Math.Max(1, preset.ReferenceImageWidth);
        int imgH = Math.Max(1, preset.ReferenceImageHeight);
        var outer = new Rectangle(
            (int)Math.Round(preset.NormLeft * imgW),
            (int)Math.Round(preset.NormTop * imgH),
            Math.Max(1, preset.ReferenceRectWidth > 0 ? preset.ReferenceRectWidth : (int)Math.Round(preset.NormWidth * imgW)),
            Math.Max(1, preset.ReferenceRectHeight > 0 ? preset.ReferenceRectHeight : (int)Math.Round(preset.NormHeight * imgH)));

        int tolW = Math.Max(1, (int)Math.Round(outer.Width * Math.Clamp(preset.ToleranceFraction, 0.02, 0.50)));
        int tolH = Math.Max(1, (int)Math.Round(outer.Height * Math.Clamp(preset.ToleranceFraction, 0.02, 0.50)));

        var parameters = SampleDetectionParameters.CreateDefault();
        parameters.ExpectedWidth = outer.Width;
        parameters.ExpectedHeight = outer.Height;
        parameters.WidthTolerance = Math.Clamp(tolW / (double)Math.Max(1, outer.Width), 0.001, 2.0);
        parameters.HeightTolerance = Math.Clamp(tolH / (double)Math.Max(1, outer.Height), 0.001, 2.0);

        return new UnifiedSampleDetectionPreset
        {
            Id = string.IsNullOrWhiteSpace(preset.UnifiedPresetId) ? preset.Id : preset.UnifiedPresetId,
            PresetName = preset.Name,
            SampleType = preset.SampleType.ToString(),
            Description = "Compatibility wrapper converted from old geometry/sample-size preset.",
            IsLegacyWrapped = true,
            Geometry = new SampleGeometrySettings
            {
                OuterRoiPixels = outer,
                ExpectedWidth = outer.Width,
                ExpectedHeight = outer.Height,
                ExpectedWidthNorm = outer.Width / (double)Math.Max(1, imgW),
                ExpectedHeightNorm = outer.Height / (double)Math.Max(1, imgH),
                WidthTolerance = tolW,
                HeightTolerance = tolH,
                ExpectedAspectRatio = outer.Height > 0 ? outer.Width / (double)outer.Height : 0,
                Orientation = outer.Width >= outer.Height ? "Horizontal" : "Vertical",
                ReferenceImageWidth = imgW,
                ReferenceImageHeight = imgH,
                ReferenceImagePath = preset.ReferenceImagePath
            },
            DetectionParameters = parameters,
            Visualization = new PresetVisualizationSettings()
        };
    }

    public static UnifiedSampleDetectionPreset FromLegacyDetectionPreset(SampleDetectionPreset preset, bool isBuiltIn = false)
        => new()
        {
            Id = preset.Id,
            PresetName = preset.Name,
            SampleType = SampleType.RfGanWithTsv.ToString(),
            Description = string.IsNullOrWhiteSpace(preset.Description) ? "Compatibility wrapper converted from old CV calibration preset." : preset.Description,
            IsBuiltIn = isBuiltIn || preset.IsBuiltIn,
            IsLegacyWrapped = !isBuiltIn,
            CreatedAt = preset.CreatedAt,
            UpdatedAt = preset.UpdatedAt,
            DetectionParameters = (preset.Parameters ?? SampleDetectionParameters.CreateDefault()).Clone(),
            Geometry = new SampleGeometrySettings(),
            Visualization = new PresetVisualizationSettings()
        };

    private static IEnumerable<UnifiedSampleDetectionPreset> LoadLegacyGeometryPresets()
    {
        foreach (string path in new[] { LegacyGeometryPath, LegacyExeGeometryPath }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path))
                continue;

            List<SamplePreset>? legacy;
            try
            {
                legacy = JsonSerializer.Deserialize<List<SamplePreset>>(File.ReadAllText(path), JsonOptions);
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("Unified preset store: could not wrap legacy geometry presets from {Path}. Error={Error}", path, ex.Message);
                continue;
            }

            if (legacy is null)
                continue;

            foreach (SamplePreset preset in legacy)
            {
                UnifiedSampleDetectionPreset wrapped = FromLegacyGeometryPreset(preset);
                wrapped.IsLegacyWrapped = true;
                yield return wrapped;
            }
        }
    }

    private static IEnumerable<UnifiedSampleDetectionPreset> LoadLegacyDetectionPresets()
    {
        if (!Directory.Exists(LegacyDetectionDirectory))
            yield break;

        foreach (string file in Directory.GetFiles(LegacyDetectionDirectory, "*.json"))
        {
            SampleDetectionPreset? legacy = null;
            try
            {
                legacy = JsonSerializer.Deserialize<SampleDetectionPreset>(File.ReadAllText(file), JsonOptions);
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("Unified preset store: could not wrap legacy detection preset {Path}. Error={Error}", file, ex.Message);
            }

            if (legacy is null || string.IsNullOrWhiteSpace(legacy.Name))
                continue;

            UnifiedSampleDetectionPreset wrapped = FromLegacyDetectionPreset(legacy);
            wrapped.IsLegacyWrapped = true;
            yield return wrapped;
        }
    }

    private static void Normalize(UnifiedSampleDetectionPreset preset)
    {
        if (string.IsNullOrWhiteSpace(preset.Id)) preset.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(preset.PresetName)) preset.PresetName = "Unified preset";
        if (string.IsNullOrWhiteSpace(preset.SampleType)) preset.SampleType = SampleType.RfGanWithTsv.ToString();
        preset.Version = Math.Max(2, preset.Version);
        preset.Geometry ??= new SampleGeometrySettings();
        preset.DetectionParameters ??= SampleDetectionParameters.CreateDefault();
        preset.Visualization ??= new PresetVisualizationSettings();
        preset.Geometry.SpecialRois ??= new List<SpecialRelativeRoi>();

        if (preset.Geometry.OuterRoiPixels is { Width: > 0, Height: > 0 } outer)
        {
            if (preset.Geometry.ExpectedWidth <= 0) preset.Geometry.ExpectedWidth = outer.Width;
            if (preset.Geometry.ExpectedHeight <= 0) preset.Geometry.ExpectedHeight = outer.Height;
            if (preset.Geometry.ExpectedAspectRatio <= 0) preset.Geometry.ExpectedAspectRatio = outer.Width / (double)Math.Max(1, outer.Height);
        }

        if (preset.Geometry.ReferenceImageWidth > 0 && preset.Geometry.ExpectedWidth > 0 && preset.Geometry.ExpectedWidthNorm <= 0)
            preset.Geometry.ExpectedWidthNorm = preset.Geometry.ExpectedWidth / (double)Math.Max(1, preset.Geometry.ReferenceImageWidth);
        if (preset.Geometry.ReferenceImageHeight > 0 && preset.Geometry.ExpectedHeight > 0 && preset.Geometry.ExpectedHeightNorm <= 0)
            preset.Geometry.ExpectedHeightNorm = preset.Geometry.ExpectedHeight / (double)Math.Max(1, preset.Geometry.ReferenceImageHeight);

        if (preset.Geometry.ExpectedWidth > 0 && preset.Geometry.WidthTolerance <= 0)
            preset.Geometry.WidthTolerance = Math.Max(1, (int)Math.Round(preset.Geometry.ExpectedWidth * Math.Clamp(preset.DetectionParameters.WidthTolerance, 0.02, 0.50)));
        if (preset.Geometry.ExpectedHeight > 0 && preset.Geometry.HeightTolerance <= 0)
            preset.Geometry.HeightTolerance = Math.Max(1, (int)Math.Round(preset.Geometry.ExpectedHeight * Math.Clamp(preset.DetectionParameters.HeightTolerance, 0.02, 0.50)));
    }

    private static string MakeSafeFileName(string value)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "unified_preset" : value.Trim().Replace(' ', '_');
    }
}
