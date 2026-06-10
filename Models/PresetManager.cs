using System.Text.Json;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public static class PresetManager
{
    public const string ActivePresetAuto = "__AUTO__";
    public const string ActivePresetNone = "__NONE__";

    private static readonly Dictionary<SampleType, string> _activeSelections = new();
    private static bool _activeSelectionsLoaded;

    // Store presets in LocalApplicationData so user-created presets survive app restarts,
    // Visual Studio rebuilds, and switching project folders. Older builds stored presets next
    // to the executable, so LoadPresets migrates that legacy file on first run.
    private static readonly string PresetsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper",
        "Presets");

    private static readonly string LegacyPresetsDir = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "Presets");

    private static readonly string JsonPath = Path.Combine(PresetsDir, "SamplePresets.json");
    private static readonly string ActiveSelectionsPath = Path.Combine(PresetsDir, "ActivePresetSelections.json");
    private static readonly string LegacyJsonPath = Path.Combine(LegacyPresetsDir, "SamplePresets.json");
    private static readonly string LegacyActiveSelectionsPath = Path.Combine(LegacyPresetsDir, "ActivePresetSelections.json");

    private static List<SamplePreset>? _cache;

    public static List<SamplePreset> LoadPresets()
    {
        if (_cache != null) return _cache;

        try
        {
            Directory.CreateDirectory(PresetsDir);

            if (!File.Exists(JsonPath) && File.Exists(LegacyJsonPath))
            {
                Directory.CreateDirectory(PresetsDir);
                File.Copy(LegacyJsonPath, JsonPath, overwrite: false);
                LoggerHelper.Information("PresetManager: Migrated legacy presets from {LegacyPath} to {Path}", LegacyJsonPath, JsonPath);
            }

            var presets = new List<SamplePreset>();
            if (File.Exists(JsonPath))
            {
                string json = File.ReadAllText(JsonPath);
                presets = JsonSerializer.Deserialize<List<SamplePreset>>(json) ?? new List<SamplePreset>();
            }
            else
            {
                SavePresets(presets);
            }

            NormalizeLoadedPresets(presets);

            var unifiedGeometryBridges = UnifiedSampleDetectionPresetStore
                .LoadAll(includeBuiltIns: false, includeLegacyWrapped: false)
                .Where(p => p.Geometry is { ExpectedWidth: > 0, ExpectedHeight: > 0 } ||
                            p.Geometry.OuterRoiPixels is { Width: > 0, Height: > 0 })
                .Select(p => p.ToLegacySamplePresetBridge())
                .ToList();

            foreach (SamplePreset bridge in unifiedGeometryBridges)
            {
                int existingIndex = presets.FindIndex(p => p.Id.Equals(bridge.Id, StringComparison.OrdinalIgnoreCase));
                if (existingIndex >= 0)
                    presets[existingIndex] = bridge;
                else
                    presets.Add(bridge);
            }

            _cache = presets;
            LoggerHelper.Information("PresetManager: Loaded {Count} presets from {Path} including unified preset bridges", _cache.Count, JsonPath);
            return _cache;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "PresetManager: Failed to load presets");
            _cache = new List<SamplePreset>();
            return _cache;
        }
    }

    private static void NormalizeLoadedPresets(List<SamplePreset> presets)
    {
        foreach (SamplePreset preset in presets)
        {
            if (string.IsNullOrWhiteSpace(preset.Id))
                preset.Id = Guid.NewGuid().ToString();

            preset.NormWidth = Math.Clamp(preset.NormWidth, 0.001, 1.0);
            preset.NormHeight = Math.Clamp(preset.NormHeight, 0.001, 1.0);
            preset.NormLeft = Math.Clamp(preset.NormLeft, 0.0, 1.0);
            preset.NormTop = Math.Clamp(preset.NormTop, 0.0, 1.0);
            preset.ToleranceFraction = Math.Clamp(preset.ToleranceFraction <= 0 ? 0.10 : preset.ToleranceFraction, 0.02, 0.50);

            if (preset.ReferenceRectWidth <= 0 && preset.ReferenceImageWidth > 0)
                preset.ReferenceRectWidth = Math.Max(1, (int)Math.Round(preset.NormWidth * preset.ReferenceImageWidth));
            if (preset.ReferenceRectHeight <= 0 && preset.ReferenceImageHeight > 0)
                preset.ReferenceRectHeight = Math.Max(1, (int)Math.Round(preset.NormHeight * preset.ReferenceImageHeight));
        }
    }

    public static void SavePresets(List<SamplePreset> presets)
    {
        try
        {
            Directory.CreateDirectory(PresetsDir);
            List<SamplePreset> legacyPresets = presets
                .Where(p => !p.IsUnifiedPresetBridge)
                .ToList();
            NormalizeLoadedPresets(legacyPresets);
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(legacyPresets, options);
            File.WriteAllText(JsonPath, json);
            _cache = null;
            LoggerHelper.Information("PresetManager: Saved {Count} legacy presets to {Path}; unified bridges are stored separately", legacyPresets.Count, JsonPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "PresetManager: Failed to save presets");
        }
    }

    public static List<SamplePreset> GetPresetsForType(SampleType type)
    {
        return LoadPresets()
            .Where(p => p.SampleType == type)
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string GetActivePresetSelection(SampleType type)
    {
        LoadActiveSelections();
        return _activeSelections.TryGetValue(type, out string? selection) && !string.IsNullOrWhiteSpace(selection)
            ? selection
            : ActivePresetAuto;
    }

    public static void SetActivePresetSelection(SampleType type, string? selection)
    {
        LoadActiveSelections();
        if (string.IsNullOrWhiteSpace(selection))
            selection = ActivePresetAuto;

        _activeSelections[type] = selection;
        SaveActiveSelections();

        LoggerHelper.Information(
            "PresetManager: Active preset selection for {SampleType} set to {Selection}",
            type, selection);
    }

    public static List<SamplePreset> GetActivePresetsForType(SampleType type)
    {
        List<SamplePreset> presets = GetPresetsForType(type);
        string selection = GetActivePresetSelection(type);

        if (selection == ActivePresetNone)
            return new List<SamplePreset>();

        if (selection == ActivePresetAuto)
            return presets;

        SamplePreset? selected = presets.FirstOrDefault(p => p.Id == selection);
        if (selected is null)
        {
            LoggerHelper.Warning(
                "PresetManager: Active preset id {PresetId} for {SampleType} was not found. Falling back to auto mode.",
                selection, type);

            _activeSelections[type] = ActivePresetAuto;
            SaveActiveSelections();
            return presets;
        }

        return new List<SamplePreset> { selected };
    }

    public static SamplePreset? GetPresetById(string? presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId))
            return null;

        return LoadPresets().FirstOrDefault(p => p.Id == presetId);
    }

    public static void AddPreset(SamplePreset preset)
    {
        if (preset.IsUnifiedPresetBridge)
        {
            _cache = null;
            return;
        }

        var all = LoadPresets().Where(p => !p.IsUnifiedPresetBridge).ToList();
        all.Add(preset);
        SavePresets(all);
    }

    public static void InvalidateCache() => _cache = null;

    public static bool DeletePreset(string presetId)
    {
        if (string.IsNullOrWhiteSpace(presetId))
            return false;

        var all = LoadPresets();
        SamplePreset? target = all.FirstOrDefault(p => p.Id == presetId);
        bool removedUnified = target?.IsUnifiedPresetBridge == true && UnifiedSampleDetectionPresetStore.DeleteCustom(target.UnifiedPresetId);
        int removed = all.RemoveAll(p => p.Id == presetId);
        if (removed <= 0 && !removedUnified)
            return false;

        LoadActiveSelections();
        foreach (SampleType type in Enum.GetValues(typeof(SampleType)))
        {
            if (_activeSelections.TryGetValue(type, out string? activeId) && activeId == presetId)
                _activeSelections[type] = ActivePresetAuto;
        }

        SavePresets(all);
        SaveActiveSelections();

        LoggerHelper.Information("PresetManager: Deleted preset {PresetId}", presetId);
        return true;
    }

    public static string GetPresetStoragePath() => JsonPath;

    public static string GetActivePresetStoragePath() => ActiveSelectionsPath;

    private static void LoadActiveSelections()
    {
        if (_activeSelectionsLoaded)
            return;

        _activeSelectionsLoaded = true;
        try
        {
            Directory.CreateDirectory(PresetsDir);
            if (!File.Exists(ActiveSelectionsPath) && File.Exists(LegacyActiveSelectionsPath))
            {
                File.Copy(LegacyActiveSelectionsPath, ActiveSelectionsPath, overwrite: false);
                LoggerHelper.Information("PresetManager: Migrated legacy active preset selections from {LegacyPath} to {Path}", LegacyActiveSelectionsPath, ActiveSelectionsPath);
            }

            if (!File.Exists(ActiveSelectionsPath))
                return;

            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(ActiveSelectionsPath));
            if (raw is null)
                return;

            _activeSelections.Clear();
            foreach (var pair in raw)
            {
                if (Enum.TryParse(pair.Key, out SampleType type) && !string.IsNullOrWhiteSpace(pair.Value))
                    _activeSelections[type] = pair.Value;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("PresetManager: Could not load active preset selections. Error={Error}", ex.Message);
        }
    }

    private static void SaveActiveSelections()
    {
        try
        {
            Directory.CreateDirectory(PresetsDir);
            var raw = _activeSelections.ToDictionary(k => k.Key.ToString(), v => v.Value);
            File.WriteAllText(ActiveSelectionsPath, JsonSerializer.Serialize(raw, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("PresetManager: Could not save active preset selections. Error={Error}", ex.Message);
        }
    }
}
