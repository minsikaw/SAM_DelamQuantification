using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RFGAN.SampleMapper.Services;

public sealed class RoiCorrectionStore
{
    private readonly string _path;
    private readonly Dictionary<string, SampleRoiCorrection> _items = new(StringComparer.OrdinalIgnoreCase);

    public RoiCorrectionStore(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
            projectRoot = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        _path = Path.Combine(projectRoot, "Outputs", "_RoiCorrections", "sample_roi_corrections.json");
        Load();
    }

    public string StoragePath => _path;

    public IReadOnlyCollection<SampleRoiCorrection> Corrections => _items.Values;

    public SampleRoiCorrection? Get(string project, string position)
    {
        _items.TryGetValue(SampleRoiCorrection.MakeKey(project, position), out var correction);
        return correction;
    }

    public bool IsReviewed(string project, string position)
    {
        // Backward-compatible method name. In the current UI model, only a user-edited ROI
        // counts as manually overridden. Auto-detected metadata must not be treated as
        // a human/manual review state.
        return HasManualOverride(project, position);
    }

    public bool HasManualOverride(string project, string position)
    {
        return RoiReviewPolicy.HasManualOverride(Get(project, position));
    }

    public bool HasAutoDetectionMetadata(string project, string position)
    {
        return RoiReviewPolicy.HasAutoDetectionMetadata(Get(project, position));
    }

    public bool RequiresManualReview(string project, string position)
    {
        return RoiReviewPolicy.RequiresManualReview(Get(project, position));
    }

    public void Upsert(SampleRoiCorrection correction, bool saveImmediately = true)
    {
        if (correction is null)
            return;

        correction.UpdatedAt = DateTime.Now;
        if (correction.CreatedAt == default)
            correction.CreatedAt = DateTime.Now;

        _items[correction.Key] = correction;
        if (saveImmediately)
            Save();
    }

    public void Remove(string project, string position, bool saveImmediately = true)
    {
        _items.Remove(SampleRoiCorrection.MakeKey(project, position));
        if (saveImmediately)
            Save();
    }

    public void Clear(bool saveImmediately = true)
    {
        _items.Clear();
        if (saveImmediately)
            Save();
    }

    public void ClearProject(string project, bool saveImmediately = true)
    {
        if (string.IsNullOrWhiteSpace(project))
        {
            Clear(saveImmediately);
            return;
        }

        string prefix = SampleRoiCorrection.MakeKey(project, string.Empty).Split(new[] { "::" }, StringSplitOptions.None)[0] + "::";
        foreach (string key in _items.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
            _items.Remove(key);

        if (saveImmediately)
            Save();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var file = new SampleRoiCorrectionFile
        {
            SavedAt = DateTime.Now,
            Corrections = _items.Values
                .OrderBy(x => x.Project, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Position, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };

        File.WriteAllText(_path, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
                return;

            var file = JsonSerializer.Deserialize<SampleRoiCorrectionFile>(File.ReadAllText(_path));
            if (file?.Corrections is null)
                return;

            _items.Clear();
            foreach (var correction in file.Corrections)
            {
                if (string.IsNullOrWhiteSpace(correction.Position))
                    continue;
                _items[correction.Key] = correction;
            }
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("ROI STORE: Could not load correction store {Path}. Error={Error}", _path, ex.Message);
        }
    }
}
