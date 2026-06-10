using RFGAN.SampleMapper.Models;
using System;
using System.Drawing;
using System.IO;
using System.Text.Json;

namespace RFGAN.SampleMapper.Services;

public static class ProjectColorSettingsStore
{
    private sealed class ColorSettingsDto
    {
        public int PickedArgb { get; set; }
        public bool HasPickedColor { get; set; }
        public int HueTolerance { get; set; }
        public int SaturationTolerance { get; set; }
        public int ValueTolerance { get; set; }
        public int MinimumValue { get; set; }
        public int MinimumBlobArea { get; set; }
        public bool RemoveSmallBlobs { get; set; }
    }

    public static string GetPath(string projectRoot)
        => Path.Combine(projectRoot, "Outputs", "_AnalysisSettings", "color_range_settings.json");

    public static bool Exists(string? projectRoot)
        => !string.IsNullOrWhiteSpace(projectRoot) && File.Exists(GetPath(projectRoot));

    public static void Save(string? projectRoot, ColorDelamQuantificationSettings settings)
    {
        if (string.IsNullOrWhiteSpace(projectRoot) || settings is null)
            return;

        try
        {
            string path = GetPath(projectRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var dto = new ColorSettingsDto
            {
                PickedArgb = settings.PickedColor.ToArgb(),
                HasPickedColor = settings.HasPickedColor,
                HueTolerance = settings.HueTolerance,
                SaturationTolerance = settings.SaturationTolerance,
                ValueTolerance = settings.ValueTolerance,
                MinimumValue = settings.MinimumValue,
                MinimumBlobArea = settings.MinimumBlobArea,
                RemoveSmallBlobs = settings.RemoveSmallBlobs
            };
            File.WriteAllText(path, JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true }));
            LoggerHelper.Information("PROJECT COLOR SETTINGS: Saved global color range to {Path}", path);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("PROJECT COLOR SETTINGS: Could not save settings. Error={Error}", ex.Message);
        }
    }

    public static ColorDelamQuantificationSettings? Load(string? projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
            return null;

        try
        {
            string path = GetPath(projectRoot);
            if (!File.Exists(path))
                return null;

            var dto = JsonSerializer.Deserialize<ColorSettingsDto>(File.ReadAllText(path));
            if (dto is null || !dto.HasPickedColor)
                return null;

            return new ColorDelamQuantificationSettings
            {
                PickedColor = Color.FromArgb(dto.PickedArgb),
                HasPickedColor = dto.HasPickedColor,
                RoiMode = ColorQuantificationRoiMode.DetectedSample,
                HueTolerance = dto.HueTolerance,
                SaturationTolerance = dto.SaturationTolerance,
                ValueTolerance = dto.ValueTolerance,
                MinimumValue = dto.MinimumValue,
                MinimumBlobArea = dto.MinimumBlobArea,
                RemoveSmallBlobs = dto.RemoveSmallBlobs
            };
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("PROJECT COLOR SETTINGS: Could not load settings. Error={Error}", ex.Message);
            return null;
        }
    }
}
