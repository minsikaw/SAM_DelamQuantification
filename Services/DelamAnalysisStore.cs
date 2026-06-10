using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RFGAN.SampleMapper.Services;

public sealed class DelamAnalysisStore
{
    private readonly string _path;
    private readonly Dictionary<string, DelamAnalysisResult> _items = new(StringComparer.OrdinalIgnoreCase);

    public DelamAnalysisStore(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
            projectRoot = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        _path = Path.Combine(projectRoot, "Outputs", "_AnalysisResults", "delam_analysis_results.json");
        Load();
    }

    public string StoragePath => _path;
    public IReadOnlyCollection<DelamAnalysisResult> Results => _items.Values;

    public DelamAnalysisResult? Get(string project, string position)
    {
        _items.TryGetValue(DelamAnalysisResult.MakeKey(project, position), out var result);
        return result;
    }

    public void Upsert(DelamAnalysisResult result, bool saveImmediately = true)
    {
        if (result is null)
            return;

        if (result.AnalysedAt == default)
            result.AnalysedAt = DateTime.Now;

        _items[result.Key] = result;
        if (saveImmediately)
            Save();
    }

    public void Clear(bool saveImmediately = true)
    {
        _items.Clear();
        if (saveImmediately)
            Save();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var file = new DelamAnalysisResultFile
        {
            SavedAt = DateTime.Now,
            Results = _items.Values
                .OrderBy(x => x.Project, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Position, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };
        File.WriteAllText(_path, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
        LoggerHelper.Information("ANALYSIS STORE: Saved {Count} delamination analysis result(s) to {Path}", file.Results.Count, _path);
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
                return;

            var file = JsonSerializer.Deserialize<DelamAnalysisResultFile>(File.ReadAllText(_path));
            if (file?.Results is null)
                return;

            _items.Clear();
            foreach (var result in file.Results)
            {
                if (string.IsNullOrWhiteSpace(result.Position))
                    continue;
                _items[result.Key] = result;
            }
            LoggerHelper.Information("ANALYSIS STORE: Loaded {Count} delamination analysis result(s) from {Path}", _items.Count, _path);
        }
        catch (Exception ex)
        {
            LoggerHelper.Warning("ANALYSIS STORE: Could not load result store {Path}. Error={Error}", _path, ex.Message);
        }
    }
}
