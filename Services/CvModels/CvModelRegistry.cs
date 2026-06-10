using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Services;

public sealed class CvModelRegistry
{
    private static readonly Lazy<CvModelRegistry> LazyDefault = new(() => new CvModelRegistry());
    private readonly CvModelValidator _validator = new();

    public static CvModelRegistry Default => LazyDefault.Value;

    public static string AppDataRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RFGAN.SampleMapper");

    public static string ModelRoot => Path.Combine(AppDataRoot, "CvModels");
    public static string ProjectSettingsPath => Path.Combine(AppDataRoot, "ProjectSettings.json");

    public static JsonSerializerOptions CreateJsonOptions()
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

    public IReadOnlyList<CvModelInfo> ListModels()
    {
        EnsureDirectories();
        CvProjectSettings settings = LoadProjectSettings();
        var models = new List<CvModelInfo>();

        if (Directory.Exists(ModelRoot))
        {
            foreach (string manifestPath in Directory.GetFiles(ModelRoot, "model.json", SearchOption.AllDirectories))
            {
                try
                {
                    CvModelManifest manifest = LoadManifestFromFile(manifestPath);
                    models.Add(ToInfo(manifest, manifestPath, IsActive(settings, manifest, manifestPath)));
                }
                catch (Exception ex)
                {
                    LoggerHelper.Warning("CV model registry: could not list model {Path}. Error={Error}", manifestPath, ex.Message);
                }
            }
        }

        CvModelManifest builtIn = CvModelManifest.CreateBuiltIn();
        builtIn.ConfigHash = ComputeManifestHash(builtIn);
        models.Add(ToInfo(builtIn, "<built-in>", settings.ActiveSampleDetectionModel.IsEmpty));

        return models
            .GroupBy(m => $"{m.ModelId}|{m.ModelVersion}|{m.ManifestPath}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(m => m.IsActive)
            .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(m => m.ModelVersion, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public CvModelManifest GetActiveModel(SampleType sampleType = SampleType.RfGanWithTsv)
    {
        EnsureDirectories();
        CvProjectSettings settings = LoadProjectSettings();
        if (!settings.ActiveSampleDetectionModel.IsEmpty && File.Exists(settings.ActiveSampleDetectionModel.ConfigPath))
        {
            try
            {
                CvModelManifest active = LoadManifestFromFile(settings.ActiveSampleDetectionModel.ConfigPath);
                active.ConfigHash = ComputeManifestHash(active);
                active.SourceFile = settings.ActiveSampleDetectionModel.ConfigPath;
                return active;
            }
            catch (Exception ex)
            {
                LoggerHelper.Warning("CV model registry: active model could not be loaded; falling back to built-in. Path={Path}, Error={Error}", settings.ActiveSampleDetectionModel.ConfigPath, ex.Message);
            }
        }

        CvModelManifest builtIn = CvModelManifest.CreateBuiltIn(sampleType);
        builtIn.ConfigHash = ComputeManifestHash(builtIn);
        builtIn.SourceFile = "<built-in>";
        return builtIn;
    }

    public CvModelImportResult ImportModel(string sourceJsonPath)
    {
        var import = new CvModelImportResult();
        try
        {
            EnsureDirectories();
            if (string.IsNullOrWhiteSpace(sourceJsonPath) || !File.Exists(sourceJsonPath))
            {
                import.Message = $"Model JSON was not found: {sourceJsonPath}";
                import.Validation.Errors.Add(import.Message);
                return import;
            }

            CvModelManifest manifest = LoadManifestFromFile(sourceJsonPath);
            manifest.ImportedAt = DateTime.Now;
            manifest.SourceFile = sourceJsonPath;
            manifest.ConfigHash = ComputeManifestHash(manifest);
            if (string.IsNullOrWhiteSpace(manifest.DisplayName))
                manifest.DisplayName = manifest.ModelId;

            CvModelValidationResult validation = _validator.Validate(manifest);
            import.Validation = validation;
            import.Manifest = manifest;
            if (!validation.IsValid)
            {
                import.Message = "Model JSON is invalid and was not installed.";
                return import;
            }

            string modelDir = Path.Combine(ModelRoot, MakeSafeName(manifest.ModelId), MakeSafeName(manifest.ModelVersion));
            Directory.CreateDirectory(modelDir);
            string installedPath = Path.Combine(modelDir, "model.json");
            manifest.Status = "Validated";
            manifest.SourceFile = installedPath;
            manifest.ConfigHash = ComputeManifestHash(manifest);
            File.WriteAllText(installedPath, JsonSerializer.Serialize(manifest, CreateJsonOptions()));

            import.Success = true;
            import.InstalledManifestPath = installedPath;
            import.Message = $"Installed CV model {manifest.ModelId} {manifest.ModelVersion}.";
            AppLogger.Info("CvModelRegistry", "Imported CV model. ModelId={ModelId}, Version={Version}, Path={Path}, Hash={Hash}",
                manifest.ModelId, manifest.ModelVersion, installedPath, manifest.ConfigHash);
            return import;
        }
        catch (Exception ex)
        {
            import.Success = false;
            import.Message = ex.Message;
            import.Validation.Errors.Add(ex.Message);
            AppLogger.Error("CvModelRegistry", ex, "Model import failed. Source={Source}", sourceJsonPath);
            return import;
        }
    }

    public CvModelValidationResult ValidateFile(string path)
    {
        try
        {
            return _validator.Validate(LoadManifestFromFile(path));
        }
        catch (Exception ex)
        {
            return new CvModelValidationResult { Errors = { ex.Message } };
        }
    }

    public void ActivateModel(CvModelManifest manifest, string? manifestPath = null)
    {
        EnsureDirectories();
        string path = ResolveManifestPath(manifest, manifestPath);
        if (!File.Exists(path))
            throw new FileNotFoundException("Cannot activate CV model because the installed manifest was not found.", path);

        CvModelValidationResult validation = _validator.Validate(LoadManifestFromFile(path));
        if (!validation.IsValid)
            throw new InvalidOperationException("Cannot activate invalid CV model: " + string.Join("; ", validation.Errors));

        CvProjectSettings settings = LoadProjectSettings();
        if (!settings.ActiveSampleDetectionModel.IsEmpty)
        {
            settings.PreviousSampleDetectionModels.Insert(0, settings.ActiveSampleDetectionModel);
            settings.PreviousSampleDetectionModels = settings.PreviousSampleDetectionModels
                .Where(p => !string.IsNullOrWhiteSpace(p.ConfigPath))
                .GroupBy(p => p.ConfigPath, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .Take(10)
                .ToList();
        }

        settings.ActiveSampleDetectionModel = new CvActiveModelPointer
        {
            ModelId = manifest.ModelId,
            ModelVersion = manifest.ModelVersion,
            ConfigPath = path,
            ConfigHash = ComputeManifestHash(LoadManifestFromFile(path)),
            ActivatedAt = DateTime.Now
        };
        SaveProjectSettings(settings);
        AppLogger.Info("CvModelRegistry", "Activated CV model. ModelId={ModelId}, Version={Version}, Path={Path}", manifest.ModelId, manifest.ModelVersion, path);
    }

    public void ClearActiveModel()
    {
        CvProjectSettings settings = LoadProjectSettings();
        if (!settings.ActiveSampleDetectionModel.IsEmpty)
        {
            settings.PreviousSampleDetectionModels.Insert(0, settings.ActiveSampleDetectionModel);
            settings.PreviousSampleDetectionModels = settings.PreviousSampleDetectionModels.Take(10).ToList();
        }
        settings.ActiveSampleDetectionModel = new CvActiveModelPointer();
        SaveProjectSettings(settings);
        AppLogger.Info("CvModelRegistry", "Cleared active CV model. Built-in detector will be used.");
    }

    public bool RollbackToPreviousModel()
    {
        CvProjectSettings settings = LoadProjectSettings();
        CvActiveModelPointer? previous = settings.PreviousSampleDetectionModels.FirstOrDefault(p => File.Exists(p.ConfigPath));
        if (previous is null)
            return false;

        if (!settings.ActiveSampleDetectionModel.IsEmpty)
            settings.PreviousSampleDetectionModels.Add(settings.ActiveSampleDetectionModel);
        settings.ActiveSampleDetectionModel = previous;
        settings.PreviousSampleDetectionModels.Remove(previous);
        SaveProjectSettings(settings);
        return true;
    }

    public CvModelManifest LoadManifestFromFile(string path)
    {
        string json = File.ReadAllText(path);
        CvModelManifest manifest = LoadManifestFromJson(json);
        manifest.SourceFile = path;
        manifest.ConfigHash = ComputeManifestHash(manifest);
        return manifest;
    }

    public CvModelManifest LoadManifestFromJson(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;

        CvModelManifest? manifest = JsonSerializer.Deserialize<CvModelManifest>(json, CreateJsonOptions());
        manifest ??= new CvModelManifest();
        manifest.Parameters ??= SampleDetectionParameters.CreateDefault();
        manifest.AcceptancePolicy ??= new CvModelAcceptancePolicy();
        manifest.DiagnosticsPolicy ??= new CvModelDiagnosticsPolicy();
        manifest.Metadata ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (root.TryGetProperty("backend", out JsonElement backend) && backend.ValueKind == JsonValueKind.Object)
        {
            manifest.BackendType = GetString(backend, "type", manifest.BackendType);
        }

        // Accept older unified-preset files as valid CV models so the current preset ecosystem is not broken.
        if (root.TryGetProperty("PresetName", out _) || root.TryGetProperty("DetectionParameters", out _) || root.TryGetProperty("Geometry", out _))
        {
            UnifiedSampleDetectionPreset? preset = JsonSerializer.Deserialize<UnifiedSampleDetectionPreset>(json, CreateJsonOptions());
            if (preset is not null && !string.IsNullOrWhiteSpace(preset.PresetName))
            {
                manifest.ModelId = string.IsNullOrWhiteSpace(manifest.ModelId) || manifest.ModelId == "rfgan-sam-classical" ? MakeModelId(preset.PresetName) : manifest.ModelId;
                manifest.ModelVersion = manifest.ModelVersion == "1.0.0" ? $"preset-v{Math.Max(1, preset.Version)}" : manifest.ModelVersion;
                manifest.DisplayName = preset.PresetName;
                manifest.Description = string.IsNullOrWhiteSpace(preset.Description) ? "Imported unified sample detection preset." : preset.Description;
                manifest.SampleType = preset.SampleType;
                manifest.Parameters = preset.DetectionParameters?.Clone() ?? SampleDetectionParameters.CreateDefault();
                manifest.UnifiedPreset = preset;
            }
        }

        if (root.TryGetProperty("confidencePolicy", out JsonElement confidencePolicy) && confidencePolicy.ValueKind == JsonValueKind.Object)
            ApplyConfidencePolicyRecipe(manifest.AcceptancePolicy ??= CvModelAcceptancePolicy.CreateGeometryDominantDefault(), confidencePolicy);

        if (root.TryGetProperty("pipeline", out JsonElement pipeline) && pipeline.ValueKind == JsonValueKind.Array)
        {
            ApplyPipelineRecipe(manifest.Parameters ??= SampleDetectionParameters.CreateDefault(), pipeline);
        }

        if (root.TryGetProperty("geometry", out JsonElement geometry) && geometry.ValueKind == JsonValueKind.Object)
        {
            manifest.UnifiedPreset ??= new UnifiedSampleDetectionPreset
            {
                Id = Guid.NewGuid().ToString("N"),
                PresetName = manifest.DisplayName,
                Description = manifest.Description,
                SampleType = manifest.SampleType,
                DetectionParameters = manifest.Parameters.Clone()
            };
            ApplyGeometryRecipe(manifest.UnifiedPreset, geometry);
            UnifiedPresetGeometryHelper.ApplyGeometryToDetectionParameters(manifest.Parameters, manifest.UnifiedPreset.Geometry);
        }

        if (manifest.UnifiedPreset is not null)
            manifest.UnifiedPreset.DetectionParameters = manifest.Parameters.Clone();

        return manifest;
    }

    private static void ApplyConfidencePolicyRecipe(CvModelAcceptancePolicy p, JsonElement policy)
    {
        p.HighConfidence = GetDouble(policy, "highConfidence", p.HighConfidence);
        p.MediumConfidence = GetDouble(policy, "mediumConfidence", p.MediumConfidence);
        p.ManualReviewBelow = GetDouble(policy, "manualReviewBelow", p.ManualReviewBelow);
        p.FailBelow = GetDouble(policy, "failBelow", p.FailBelow);
        p.Weights ??= CvModelConfidenceWeights.CreateGeometryDominantDefault();
        if (policy.TryGetProperty("weights", out JsonElement weights) && weights.ValueKind == JsonValueKind.Object)
        {
            p.Weights.Geometry = GetDouble(weights, "geometry", p.Weights.Geometry);
            p.Weights.EdgeStrength = GetDouble(weights, "edgeStrength", p.Weights.EdgeStrength);
            p.Weights.Rectangularity = GetDouble(weights, "rectangularity", p.Weights.Rectangularity);
            p.Weights.Solidity = GetDouble(weights, "solidity", p.Weights.Solidity);
            p.Weights.BatchConsistency = GetDouble(weights, "batchConsistency", p.Weights.BatchConsistency);
        }
    }

    private static void ApplyPipelineRecipe(SampleDetectionParameters p, JsonElement pipeline)
    {
        foreach (JsonElement step in pipeline.EnumerateArray())
        {
            string name = GetString(step, "step", GetString(step, "name", string.Empty)).Replace(" ", string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name))
                continue;

            switch (name.ToLowerInvariant())
            {
                case "normalize":
                case "normalise":
                    if (Enum.TryParse(GetString(step, "mode", p.NormalizeMode.ToString()), true, out SampleDetectionNormalizeMode nmode)) p.NormalizeMode = nmode;
                    p.LowerPercentile = GetDouble(step, "lowerPercentile", p.LowerPercentile);
                    p.UpperPercentile = GetDouble(step, "upperPercentile", p.UpperPercentile);
                    p.InvertImage = GetBool(step, "invert", p.InvertImage);
                    break;
                case "clahe":
                    p.EnableClahe = GetBool(step, "enabled", p.EnableClahe);
                    p.ClaheClipLimit = GetDouble(step, "clipLimit", p.ClaheClipLimit);
                    p.ClaheTileGridSize = GetInt(step, "tileGridSize", p.ClaheTileGridSize);
                    break;
                case "blur":
                    if (Enum.TryParse(GetString(step, "type", p.BlurType.ToString()), true, out SampleDetectionBlurType btype)) p.BlurType = btype;
                    p.BlurKernelSize = GetInt(step, "kernelSize", p.BlurKernelSize);
                    p.BlurSigma = GetDouble(step, "sigma", p.BlurSigma);
                    break;
                case "threshold":
                case "otsuthreshold":
                case "adaptivethreshold":
                    string mode = name.Equals("AdaptiveThreshold", StringComparison.OrdinalIgnoreCase)
                        ? GetString(step, "mode", "AdaptiveGaussian")
                        : GetString(step, "mode", p.ThresholdMode.ToString());
                    if (Enum.TryParse(mode, true, out SampleDetectionThresholdMode tmode)) p.ThresholdMode = tmode;
                    p.ManualThresholdValue = GetInt(step, "manualThresholdValue", GetInt(step, "value", p.ManualThresholdValue));
                    p.AdaptiveBlockSize = GetInt(step, "adaptiveBlockSize", GetInt(step, "blockSize", p.AdaptiveBlockSize));
                    p.AdaptiveC = GetDouble(step, "adaptiveC", GetDouble(step, "c", p.AdaptiveC));
                    p.ThresholdOffset = GetDouble(step, "thresholdOffset", p.ThresholdOffset);
                    p.AutoInvertThreshold = GetBool(step, "autoInvert", p.AutoInvertThreshold);
                    p.InvertThreshold = GetBool(step, "invert", p.InvertThreshold);
                    break;
                case "morphology":
                    p.OpenKernelSize = GetInt(step, "openKernel", GetInt(step, "openKernelSize", p.OpenKernelSize));
                    p.CloseKernelSize = GetInt(step, "closeKernel", GetInt(step, "closeKernelSize", p.CloseKernelSize));
                    p.OpenIterations = GetInt(step, "openIterations", p.OpenIterations);
                    p.CloseIterations = GetInt(step, "closeIterations", p.CloseIterations);
                    p.FillHoles = GetBool(step, "fillHoles", p.FillHoles);
                    if (Enum.TryParse(GetString(step, "kernelShape", p.KernelShape.ToString()), true, out SampleDetectionKernelShape shape)) p.KernelShape = shape;
                    break;
                case "candidatescoring":
                case "scorecandidates":
                case "findcontours":
                    p.MinAreaFraction = GetDouble(step, "minAreaFraction", p.MinAreaFraction);
                    p.MaxAreaFraction = GetDouble(step, "maxAreaFraction", p.MaxAreaFraction);
                    p.MinSolidity = GetDouble(step, "minSolidity", p.MinSolidity);
                    p.MinRectangularity = GetDouble(step, "minRectangularity", p.MinRectangularity);
                    p.AspectRatioMin = GetDouble(step, "aspectRatioMin", p.AspectRatioMin);
                    p.AspectRatioMax = GetDouble(step, "aspectRatioMax", p.AspectRatioMax);
                    if (step.TryGetProperty("weights", out JsonElement weights) && weights.ValueKind == JsonValueKind.Object)
                    {
                        p.RectangularityWeight = GetDouble(weights, "rectangularity", p.RectangularityWeight);
                        p.SolidityWeight = GetDouble(weights, "solidity", p.SolidityWeight);
                        p.CenterWeight = GetDouble(weights, "center", p.CenterWeight);
                        p.EdgeStrengthWeight = GetDouble(weights, "edgeStrength", p.EdgeStrengthWeight);
                        p.PresetFitWeight = GetDouble(weights, "presetFit", p.PresetFitWeight);
                        p.TsvStructureWeight = GetDouble(weights, "tsvStructure", p.TsvStructureWeight);
                        p.AreaWeight = GetDouble(weights, "area", p.AreaWeight);
                    }
                    break;
                case "projectionrefinement":
                    p.EnableProjectionRefinement = GetBool(step, "enabled", p.EnableProjectionRefinement);
                    p.OccupancyThreshold = GetDouble(step, "occupancyThreshold", p.OccupancyThreshold);
                    p.MaxShrinkFractionPerSide = GetDouble(step, "maxShrinkFractionPerSide", p.MaxShrinkFractionPerSide);
                    p.MinimumRunLength = GetInt(step, "minimumRunLength", p.MinimumRunLength);
                    break;
                case "presetsnap":
                case "presetwindowsnap":
                    p.EnablePresetSnap = GetBool(step, "enabled", p.EnablePresetSnap);
                    p.SearchRadius = GetInt(step, "searchRadius", p.SearchRadius);
                    p.SnapStrength = GetDouble(step, "snapStrength", p.SnapStrength);
                    break;
                case "edgesnap":
                    p.EnableEdgeSnap = GetBool(step, "enabled", p.EnableEdgeSnap);
                    if (Enum.TryParse(GetString(step, "gradientMethod", p.GradientMethod.ToString()), true, out SampleDetectionGradientMethod gmode)) p.GradientMethod = gmode;
                    p.SearchBandWidth = GetInt(step, "searchBandWidth", p.SearchBandWidth);
                    p.MaxSnapDistance = GetInt(step, "maxSnapDistance", p.MaxSnapDistance);
                    p.EdgeThreshold = GetDouble(step, "edgeThreshold", p.EdgeThreshold);
                    p.InwardOnly = GetBool(step, "inwardOnly", p.InwardOnly);
                    break;
            }
        }
    }

    private static void ApplyGeometryRecipe(UnifiedSampleDetectionPreset preset, JsonElement geometry)
    {
        preset.Geometry.ReferenceImageWidth = GetInt(geometry, "referenceImageWidthPx", GetInt(geometry, "referenceImageWidth", preset.Geometry.ReferenceImageWidth));
        preset.Geometry.ReferenceImageHeight = GetInt(geometry, "referenceImageHeightPx", GetInt(geometry, "referenceImageHeight", preset.Geometry.ReferenceImageHeight));
        preset.Geometry.ExpectedWidth = GetInt(geometry, "expectedSampleWidthPx", GetInt(geometry, "expectedWidth", preset.Geometry.ExpectedWidth));
        preset.Geometry.ExpectedHeight = GetInt(geometry, "expectedSampleHeightPx", GetInt(geometry, "expectedHeight", preset.Geometry.ExpectedHeight));
        preset.Geometry.ExpectedWidthNorm = GetDouble(geometry, "expectedSampleWidthNorm", GetDouble(geometry, "expectedWidthNorm", preset.Geometry.ExpectedWidthNorm));
        preset.Geometry.ExpectedHeightNorm = GetDouble(geometry, "expectedSampleHeightNorm", GetDouble(geometry, "expectedHeightNorm", preset.Geometry.ExpectedHeightNorm));

        if (preset.Geometry.ExpectedWidth <= 0 && preset.Geometry.ExpectedWidthNorm > 0 && preset.Geometry.ReferenceImageWidth > 0)
            preset.Geometry.ExpectedWidth = Math.Max(1, (int)Math.Round(preset.Geometry.ExpectedWidthNorm * preset.Geometry.ReferenceImageWidth));
        if (preset.Geometry.ExpectedHeight <= 0 && preset.Geometry.ExpectedHeightNorm > 0 && preset.Geometry.ReferenceImageHeight > 0)
            preset.Geometry.ExpectedHeight = Math.Max(1, (int)Math.Round(preset.Geometry.ExpectedHeightNorm * preset.Geometry.ReferenceImageHeight));
        if (preset.Geometry.ExpectedWidthNorm <= 0 && preset.Geometry.ExpectedWidth > 0 && preset.Geometry.ReferenceImageWidth > 0)
            preset.Geometry.ExpectedWidthNorm = preset.Geometry.ExpectedWidth / (double)Math.Max(1, preset.Geometry.ReferenceImageWidth);
        if (preset.Geometry.ExpectedHeightNorm <= 0 && preset.Geometry.ExpectedHeight > 0 && preset.Geometry.ReferenceImageHeight > 0)
            preset.Geometry.ExpectedHeightNorm = preset.Geometry.ExpectedHeight / (double)Math.Max(1, preset.Geometry.ReferenceImageHeight);

        double widthTolFraction = GetDouble(geometry, "widthTolerance", preset.DetectionParameters.WidthTolerance);
        double heightTolFraction = GetDouble(geometry, "heightTolerance", preset.DetectionParameters.HeightTolerance);
        preset.Geometry.WidthTolerance = preset.Geometry.ExpectedWidth > 0 ? (int)Math.Round(preset.Geometry.ExpectedWidth * widthTolFraction) : preset.Geometry.WidthTolerance;
        preset.Geometry.HeightTolerance = preset.Geometry.ExpectedHeight > 0 ? (int)Math.Round(preset.Geometry.ExpectedHeight * heightTolFraction) : preset.Geometry.HeightTolerance;
        preset.Geometry.ExpectedAspectRatio = preset.Geometry.ExpectedHeight > 0 ? preset.Geometry.ExpectedWidth / (double)preset.Geometry.ExpectedHeight : preset.Geometry.ExpectedAspectRatio;

        if (geometry.TryGetProperty("specialRois", out JsonElement rois) && rois.ValueKind == JsonValueKind.Array)
        {
            preset.Geometry.SpecialRois.Clear();
            foreach (JsonElement roi in rois.EnumerateArray())
            {
                preset.Geometry.SpecialRois.Add(new SpecialRelativeRoi
                {
                    Name = GetString(roi, "name", "TSV"),
                    Type = GetString(roi, "type", "TSV"),
                    RelativeX = GetDouble(roi, "relativeX", 0),
                    RelativeY = GetDouble(roi, "relativeY", 0),
                    RelativeWidth = GetDouble(roi, "relativeWidth", 0),
                    RelativeHeight = GetDouble(roi, "relativeHeight", 0),
                    Enabled = GetBool(roi, "enabled", true)
                });
            }
        }
    }

    private static CvProjectSettings LoadProjectSettings()
    {
        try
        {
            if (!File.Exists(ProjectSettingsPath))
                return new CvProjectSettings();
            return JsonSerializer.Deserialize<CvProjectSettings>(File.ReadAllText(ProjectSettingsPath), CreateJsonOptions()) ?? new CvProjectSettings();
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("CV model registry: could not load project settings. Error={Error}", ex.Message);
            return new CvProjectSettings();
        }
    }

    private static void SaveProjectSettings(CvProjectSettings settings)
    {
        Directory.CreateDirectory(AppDataRoot);
        File.WriteAllText(ProjectSettingsPath, JsonSerializer.Serialize(settings, CreateJsonOptions()));
    }

    private static string ResolveManifestPath(CvModelManifest manifest, string? manifestPath)
    {
        if (!string.IsNullOrWhiteSpace(manifestPath) && File.Exists(manifestPath))
            return manifestPath;
        if (!string.IsNullOrWhiteSpace(manifest.SourceFile) && File.Exists(manifest.SourceFile))
            return manifest.SourceFile;

        string candidate = Path.Combine(ModelRoot, MakeSafeName(manifest.ModelId), MakeSafeName(manifest.ModelVersion), "model.json");
        return candidate;
    }

    private static bool IsActive(CvProjectSettings settings, CvModelManifest manifest, string manifestPath)
        => !settings.ActiveSampleDetectionModel.IsEmpty &&
           settings.ActiveSampleDetectionModel.ModelId.Equals(manifest.ModelId, StringComparison.OrdinalIgnoreCase) &&
           settings.ActiveSampleDetectionModel.ModelVersion.Equals(manifest.ModelVersion, StringComparison.OrdinalIgnoreCase) &&
           settings.ActiveSampleDetectionModel.ConfigPath.Equals(manifestPath, StringComparison.OrdinalIgnoreCase);

    private static CvModelInfo ToInfo(CvModelManifest manifest, string path, bool active) => new()
    {
        ModelId = manifest.ModelId,
        ModelVersion = manifest.ModelVersion,
        DisplayName = string.IsNullOrWhiteSpace(manifest.DisplayName) ? manifest.ModelId : manifest.DisplayName,
        BackendType = manifest.BackendType,
        Status = manifest.Status,
        ConfigHash = manifest.ConfigHash,
        ManifestPath = path,
        IsActive = active,
        ImportedAt = manifest.ImportedAt
    };

    private static void EnsureDirectories()
    {
        Directory.CreateDirectory(AppDataRoot);
        Directory.CreateDirectory(ModelRoot);
    }

    private static string GetString(JsonElement e, string name, string fallback)
        => e.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? fallback : fallback;

    private static int GetInt(JsonElement e, string name, int fallback)
    {
        if (!e.TryGetProperty(name, out JsonElement v)) return fallback;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out i)) return i;
        return fallback;
    }

    private static double GetDouble(JsonElement e, string name, double fallback)
    {
        if (!e.TryGetProperty(name, out JsonElement v)) return fallback;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out double d)) return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), out d)) return d;
        return fallback;
    }

    private static bool GetBool(JsonElement e, string name, bool fallback)
    {
        if (!e.TryGetProperty(name, out JsonElement v)) return fallback;
        if (v.ValueKind == JsonValueKind.True) return true;
        if (v.ValueKind == JsonValueKind.False) return false;
        if (v.ValueKind == JsonValueKind.String && bool.TryParse(v.GetString(), out bool b)) return b;
        return fallback;
    }

    public static string ComputeFileHash(string path)
    {
        using FileStream stream = File.OpenRead(path);
        byte[] hash = SHA256.HashData(stream);
        return "sha256:" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string ComputeManifestHash(CvModelManifest manifest)
    {
        CvModelManifest canonical = manifest.Clone();
        canonical.ConfigHash = string.Empty;
        canonical.SourceFile = string.Empty;
        string json = JsonSerializer.Serialize(canonical, CreateJsonOptions());
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        byte[] hash = SHA256.HashData(bytes);
        return "sha256:" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string MakeModelId(string value)
        => "cv-" + MakeSafeName(value).ToLowerInvariant();

    private static string MakeSafeName(string value)
    {
        string safe = string.Join("_", value.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Trim('_');
        safe = safe.Replace(' ', '_');
        return string.IsNullOrWhiteSpace(safe) ? Guid.NewGuid().ToString("N") : safe;
    }
}
