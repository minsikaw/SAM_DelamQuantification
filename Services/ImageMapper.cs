using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RFGAN.SampleMapper.Services;

public sealed class RawImageConflict
{
    public string Position { get; set; } = string.Empty;
    public string ExistingPath { get; set; } = string.Empty;
    public string IncomingPath { get; set; } = string.Empty;
    public DateTime ExistingCreatedLocal { get; set; }
    public DateTime IncomingCreatedLocal { get; set; }
}

public sealed class SampleFolderCandidate
{
    public string FolderPath { get; set; } = string.Empty;
    public int RawCount { get; set; }
    public int LabelCount { get; set; }
    public int MaskCount { get; set; }
    public int PositionedImageCount { get; set; }

    public int TotalSignalCount => RawCount + LabelCount + MaskCount + PositionedImageCount;

    /// <summary>
    /// Shows only the last 2 subdirectories for a clean dropdown display
    /// </summary>
    public string DisplayName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(FolderPath))
                return "(Root)";

            var parts = FolderPath
                .Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                       StringSplitOptions.RemoveEmptyEntries);

            return parts.Length switch
            {
                0 => FolderPath,
                1 => parts[0],
                _ => string.Join(Path.DirectorySeparatorChar.ToString(), parts[^2..])  // last 2 folders
            };
        }
    }

    public override string ToString()
    {
        return $"{DisplayName}   [raw:{RawCount}, label:{LabelCount}, mask:{MaskCount}, positioned:{PositionedImageCount}]";
    }
}

public class ImageMapper
{
    private readonly Regex _positionRegex = new(
        @"X\s*(\d+)\s*Y\s*(\d+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public ImageMapper()
    {
        LoggerHelper.EnsureInitialized();
        LoggerHelper.Debug("ImageMapper: Instance created");
    }

    public List<SampleFolderCandidate> FindSampleImageFolders(string rootPath)
    {
        LoggerHelper.Information("ImageMapper: FindSampleImageFolders started. RootPath={RootPath}", rootPath);

        var candidates = new List<SampleFolderCandidate>();

        if (string.IsNullOrWhiteSpace(rootPath))
        {
            LoggerHelper.Warning("ImageMapper: FindSampleImageFolders aborted because root path is empty");
            return candidates;
        }

        if (!Directory.Exists(rootPath))
        {
            LoggerHelper.Warning("ImageMapper: FindSampleImageFolders aborted because root folder does not exist: {RootPath}", rootPath);
            return candidates;
        }

        try
        {
            IEnumerable<string> folders = Directory
                .EnumerateDirectories(rootPath, "*", SearchOption.AllDirectories)
                .Prepend(rootPath);

            foreach (string folder in folders)
            {
                int raw = 0;
                int label = 0;
                int mask = 0;
                int positioned = 0;
                int supported = 0;
                int noPosition = 0;

                LoggerHelper.Debug("ImageMapper: Inspecting folder candidate: {Folder}", folder);

                foreach (string filePath in SafeEnumerateFiles(folder))
                {
                    try
                    {
                        if (!IsSupportedImageFile(filePath))
                            continue;

                        supported++;

                        string fileName = Path.GetFileName(filePath);
                        bool hasPosition = _positionRegex.IsMatch(fileName);
                        if (!hasPosition)
                        {
                            noPosition++;
                            LoggerHelper.Debug("ImageMapper: Supported image skipped because no X/Y position found. File={FilePath}", filePath);
                            continue;
                        }

                        positioned++;

                        string lower = fileName.ToLowerInvariant();
                        if (IsRawName(lower))
                        {
                            raw++;
                        }
                        else if (IsLabelName(lower))
                        {
                            label++;
                        }
                        else if (IsMaskName(lower))
                        {
                            mask++;
                        }
                        else
                        {
                            LoggerHelper.Debug("ImageMapper: Positioned image found but did not classify as raw/label/mask. File={FilePath}", filePath);
                        }
                    }
                    catch (Exception exFile)
                    {
                        LoggerHelper.Error(exFile, "ImageMapper: Error while evaluating file during FindSampleImageFolders. File={FilePath}", filePath);
                    }
                }

                bool looksUseful = raw > 0 || label > 0 || mask > 0 || positioned >= 2;
                if (!looksUseful)
                {
                    LoggerHelper.Debug(
                        "ImageMapper: Folder rejected as sample candidate. Folder={Folder}, Supported={Supported}, Positioned={Positioned}, Raw={Raw}, Label={Label}, Mask={Mask}, NoPosition={NoPosition}",
                        folder, supported, positioned, raw, label, mask, noPosition);
                    continue;
                }

                candidates.Add(new SampleFolderCandidate
                {
                    FolderPath = folder,
                    RawCount = raw,
                    LabelCount = label,
                    MaskCount = mask,
                    PositionedImageCount = positioned
                });

                LoggerHelper.Information(
                    "ImageMapper: Candidate folder accepted. Folder={Folder}, Raw={Raw}, Label={Label}, Mask={Mask}, Positioned={Positioned}",
                    folder, raw, label, mask, positioned);
            }

            var ordered = candidates
                .OrderByDescending(c => c.RawCount + c.LabelCount + c.MaskCount)
                .ThenByDescending(c => c.PositionedImageCount)
                .ThenBy(c => c.FolderPath.Count(ch => ch == Path.DirectorySeparatorChar || ch == Path.AltDirectorySeparatorChar))
                .ThenBy(c => c.FolderPath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            LoggerHelper.Information("ImageMapper: FindSampleImageFolders completed. RootPath={RootPath}, CandidateCount={CandidateCount}",
                rootPath, ordered.Count);

            return ordered;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in FindSampleImageFolders. RootPath={RootPath}", rootPath);
            throw;
        }
    }

    public Dictionary<string, Dictionary<string, SampleEntry>> ScanArchive(string scanFolderPath, string? projectNameOverride = null)
    {
        LoggerHelper.Information("ImageMapper: ScanArchive started. ScanFolder={ScanFolder}, ProjectNameOverride={ProjectNameOverride}",
            scanFolderPath, projectNameOverride);

        if (string.IsNullOrWhiteSpace(scanFolderPath))
        {
            LoggerHelper.Error("ImageMapper: ScanArchive failed because scan folder path is empty");
            throw new DirectoryNotFoundException("Scan folder path is empty.");
        }

        if (!Directory.Exists(scanFolderPath))
        {
            LoggerHelper.Error("ImageMapper: ScanArchive failed because scan folder does not exist: {ScanFolder}", scanFolderPath);
            throw new DirectoryNotFoundException($"Scan folder does not exist: {scanFolderPath}");
        }

        try
        {
            var projects = new Dictionary<string, Dictionary<string, SampleEntry>>(StringComparer.OrdinalIgnoreCase);

            string normalizedFolder = Path.GetFullPath(scanFolderPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            string projectName = string.IsNullOrWhiteSpace(projectNameOverride)
                ? Path.GetFileName(normalizedFolder)
                : projectNameOverride!;

            if (string.IsNullOrWhiteSpace(projectName))
            {
                LoggerHelper.Warning("ImageMapper: Derived project name was empty. Falling back to 'Project'");
                projectName = "Project";
            }

            var samples = new Dictionary<string, SampleEntry>(StringComparer.OrdinalIgnoreCase);
            projects[projectName] = samples;

            int scannedFiles = 0;
            int supportedFiles = 0;
            int positionMatched = 0;
            int classifiedRaw = 0;
            int classifiedLabel = 0;
            int classifiedMask = 0;
            int unclassifiedPositioned = 0;

            foreach (string filePath in Directory.EnumerateFiles(scanFolderPath, "*.*", SearchOption.AllDirectories))
            {
                try
                {
                    scannedFiles++;

                    if (!IsSupportedImageFile(filePath))
                        continue;

                    supportedFiles++;

                    string fileName = Path.GetFileName(filePath);
                    Match match = _positionRegex.Match(fileName);

                    if (!match.Success)
                    {
                        LoggerHelper.Debug("ImageMapper: Supported image skipped during ScanArchive because no X/Y position found. File={FilePath}", filePath);
                        continue;
                    }

                    positionMatched++;
                    string posKey = $"X{match.Groups[1].Value} Y{match.Groups[2].Value}";

                    if (!samples.TryGetValue(posKey, out var entry))
                    {
                        entry = new SampleEntry
                        {
                            Project = projectName,
                            Position = posKey
                        };
                        samples[posKey] = entry;

                        LoggerHelper.Debug("ImageMapper: Created new sample entry for position {Position}", posKey);
                    }

                    string lower = fileName.ToLowerInvariant();

                    if (IsLabelName(lower))
                    {
                        if (entry.LabelPath != null)
                        {
                            LoggerHelper.Warning("ImageMapper: Overwriting existing label path for {Position}: {Old} -> {New}",
                                posKey, entry.LabelPath, filePath);
                        }

                        entry.LabelPath = filePath;
                        classifiedLabel++;
                        LoggerHelper.Debug("ImageMapper: Label mapped for {Position}. File={FilePath}", posKey, filePath);
                    }
                    else if (IsRawName(lower))
                    {
                        if (entry.RawPath != null)
                        {
                            LoggerHelper.Warning("ImageMapper: Overwriting existing raw path for {Position}: {Old} -> {New}",
                                posKey, entry.RawPath, filePath);
                        }

                        entry.RawPath = filePath;
                        classifiedRaw++;
                        LoggerHelper.Debug("ImageMapper: Raw mapped for {Position}. File={FilePath}", posKey, filePath);
                    }
                    else if (IsMaskName(lower))
                    {
                        if (entry.MaskPath != null)
                        {
                            LoggerHelper.Warning("ImageMapper: Overwriting existing mask path for {Position}: {Old} -> {New}",
                                posKey, entry.MaskPath, filePath);
                        }

                        entry.MaskPath = filePath;
                        classifiedMask++;
                        LoggerHelper.Debug("ImageMapper: Mask mapped for {Position}. File={FilePath}", posKey, filePath);
                    }
                    else
                    {
                        unclassifiedPositioned++;
                        LoggerHelper.Warning("ImageMapper: Positioned image could not be classified as Raw/Label/Mask. Position={Position}, File={FilePath}",
                            posKey, filePath);
                    }
                }
                catch (Exception exFile)
                {
                    LoggerHelper.Error(exFile, "ImageMapper: Error while scanning file in ScanArchive. File={FilePath}", filePath);
                }
            }

            LoggerHelper.Information(
                "ImageMapper: ScanArchive completed. Project={ProjectName}, ScannedFiles={ScannedFiles}, SupportedFiles={SupportedFiles}, PositionMatched={PositionMatched}, RawMapped={RawMapped}, LabelMapped={LabelMapped}, MaskMapped={MaskMapped}, UnclassifiedPositioned={UnclassifiedPositioned}, SampleCount={SampleCount}",
                projectName,
                scannedFiles,
                supportedFiles,
                positionMatched,
                classifiedRaw,
                classifiedLabel,
                classifiedMask,
                unclassifiedPositioned,
                samples.Count);

            LogAllSampleStatuses(samples, "ScanArchive");

            return projects;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in ScanArchive. ScanFolder={ScanFolder}", scanFolderPath);
            throw;
        }
    }

    public int AttachLabelsFromFolder(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string labelRootFolder)
    {
        LoggerHelper.Information("ImageMapper: AttachLabelsFromFolder started. LabelRootFolder={LabelRootFolder}", labelRootFolder);

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: AttachLabelsFromFolder failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(labelRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachLabelsFromFolder aborted because label root folder is empty");
            return 0;
        }

        if (!Directory.Exists(labelRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachLabelsFromFolder aborted because label root folder does not exist: {LabelRootFolder}", labelRootFolder);
            return 0;
        }

        int linked = 0;
        int supportedFiles = 0;
        int labelCandidates = 0;
        int missingPosition = 0;
        int unmatchedPosition = 0;

        try
        {
            var files = Directory.EnumerateFiles(labelRootFolder, "*.*", SearchOption.AllDirectories)
                .Where(f => IsSupportedImageFile(f));

            foreach (var filePath in files)
            {
                try
                {
                    supportedFiles++;

                    string fileName = Path.GetFileName(filePath);
                    string lower = fileName.ToLowerInvariant();

                    if (!IsLabelName(lower))
                    {
                        LoggerHelper.Debug("ImageMapper: Supported file skipped in AttachLabelsFromFolder because it is not classified as label. File={FilePath}", filePath);
                        continue;
                    }

                    labelCandidates++;
                    string posKey = ExtractPositionKeyFromFilename(fileName);
                    if (string.IsNullOrWhiteSpace(posKey))
                    {
                        missingPosition++;
                        LoggerHelper.Warning("ImageMapper: Label candidate skipped because no X/Y position could be extracted. File={FilePath}", filePath);
                        continue;
                    }

                    bool matchedAny = false;

                    foreach (var proj in mapping.Values)
                    {
                        if (!proj.TryGetValue(posKey, out var entry))
                            continue;

                        matchedAny = true;

                        if (!string.IsNullOrWhiteSpace(entry.LabelPath) && !PathsEqual(entry.LabelPath, filePath))
                        {
                            LoggerHelper.Warning("ImageMapper: Overwriting existing label path for {Position}: {Old} -> {New}",
                                posKey, entry.LabelPath, filePath);
                        }

                        if (string.IsNullOrWhiteSpace(entry.LabelPath) || !PathsEqual(entry.LabelPath, filePath))
                            linked++;

                        entry.LabelPath = filePath;

                        LoggerHelper.Debug("ImageMapper: Label attached for {Position}. File={FilePath}", posKey, filePath);
                        LogSampleStatus(entry, "AttachLabelsFromFolder");
                    }

                    if (!matchedAny)
                    {
                        unmatchedPosition++;
                        SampleEntry entry = EnsureSampleEntryForPosition(mapping, posKey);
                        if (string.IsNullOrWhiteSpace(entry.LabelPath) || !PathsEqual(entry.LabelPath, filePath))
                            linked++;

                        entry.LabelPath = filePath;

                        LoggerHelper.Warning(
                            "ImageMapper: Label file position did not match an existing raw sample, so a partial/missing sample row was created. Position={Position}, File={FilePath}",
                            posKey, filePath);
                        LogSampleStatus(entry, "AttachLabelsFromFolder:created-partial");
                    }
                }
                catch (Exception exFile)
                {
                    LoggerHelper.Error(exFile, "ImageMapper: Error while processing label file. File={FilePath}", filePath);
                }
            }

            LoggerHelper.Information(
                "ImageMapper: AttachLabelsFromFolder completed. LabelRootFolder={LabelRootFolder}, SupportedFiles={SupportedFiles}, LabelCandidates={LabelCandidates}, Linked={Linked}, MissingPosition={MissingPosition}, UnmatchedPosition={UnmatchedPosition}",
                labelRootFolder, supportedFiles, labelCandidates, linked, missingPosition, unmatchedPosition);

            LogAllSampleStatuses(mapping, "AttachLabelsFromFolder");

            return linked;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in AttachLabelsFromFolder. LabelRootFolder={LabelRootFolder}", labelRootFolder);
            throw;
        }
    }

    public int AttachMasksFromFolder(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string maskRootFolder)
    {
        LoggerHelper.Information("ImageMapper: AttachMasksFromFolder started. MaskRootFolder={MaskRootFolder}", maskRootFolder);

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: AttachMasksFromFolder failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(maskRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachMasksFromFolder aborted because mask root folder is empty");
            return 0;
        }

        if (!Directory.Exists(maskRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachMasksFromFolder aborted because mask root folder does not exist: {MaskRootFolder}", maskRootFolder);
            return 0;
        }

        int linked = 0;
        int maskCandidates = 0;
        int missingPosition = 0;
        int unmatchedPosition = 0;

        try
        {
            var files = Directory.EnumerateFiles(maskRootFolder, "*.*", SearchOption.AllDirectories)
                .Where(f => IsSupportedImageFile(f) && IsMaskName(Path.GetFileName(f).ToLowerInvariant()));

            foreach (var filePath in files)
            {
                try
                {
                    maskCandidates++;

                    string posKey = ExtractPositionKeyFromFilename(Path.GetFileName(filePath));
                    if (string.IsNullOrWhiteSpace(posKey))
                    {
                        missingPosition++;
                        LoggerHelper.Warning("ImageMapper: Mask candidate skipped because no X/Y position could be extracted. File={FilePath}", filePath);
                        continue;
                    }

                    bool matchedAny = false;

                    foreach (var proj in mapping.Values)
                    {
                        if (!proj.TryGetValue(posKey, out var entry))
                            continue;

                        matchedAny = true;

                        if (!string.IsNullOrWhiteSpace(entry.MaskPath) && !PathsEqual(entry.MaskPath, filePath))
                        {
                            LoggerHelper.Warning("ImageMapper: Overwriting existing mask path for {Position}: {Old} -> {New}",
                                posKey, entry.MaskPath, filePath);
                        }

                        if (string.IsNullOrWhiteSpace(entry.MaskPath) || !PathsEqual(entry.MaskPath, filePath))
                            linked++;

                        entry.MaskPath = filePath;

                        LoggerHelper.Debug("ImageMapper: Mask attached for {Position}. File={FilePath}", posKey, filePath);
                        LogSampleStatus(entry, "AttachMasksFromFolder");
                    }

                    if (!matchedAny)
                    {
                        unmatchedPosition++;
                        SampleEntry entry = EnsureSampleEntryForPosition(mapping, posKey);
                        if (string.IsNullOrWhiteSpace(entry.MaskPath) || !PathsEqual(entry.MaskPath, filePath))
                            linked++;

                        entry.MaskPath = filePath;

                        LoggerHelper.Warning(
                            "ImageMapper: Mask file position did not match an existing raw sample, so a partial/missing sample row was created. Position={Position}, File={FilePath}",
                            posKey, filePath);
                        LogSampleStatus(entry, "AttachMasksFromFolder:created-partial");
                    }
                }
                catch (Exception exFile)
                {
                    LoggerHelper.Error(exFile, "ImageMapper: Error while processing mask file. File={FilePath}", filePath);
                }
            }

            LoggerHelper.Information(
                "ImageMapper: AttachMasksFromFolder completed. MaskRootFolder={MaskRootFolder}, MaskCandidates={MaskCandidates}, Linked={Linked}, MissingPosition={MissingPosition}, UnmatchedPosition={UnmatchedPosition}",
                maskRootFolder, maskCandidates, linked, missingPosition, unmatchedPosition);

            LogAllSampleStatuses(mapping, "AttachMasksFromFolder");

            return linked;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in AttachMasksFromFolder. MaskRootFolder={MaskRootFolder}", maskRootFolder);
            throw;
        }
    }


    public int AttachDetectionImagesFromFolder(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string detectionRootFolder)
    {
        LoggerHelper.Information("ImageMapper: AttachDetectionImagesFromFolder started. DetectionRootFolder={DetectionRootFolder}", detectionRootFolder);

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: AttachDetectionImagesFromFolder failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(detectionRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachDetectionImagesFromFolder aborted because detection root folder is empty");
            return 0;
        }

        if (!Directory.Exists(detectionRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachDetectionImagesFromFolder aborted because detection root folder does not exist: {DetectionRootFolder}", detectionRootFolder);
            return 0;
        }

        int linked = 0;
        int candidates = 0;
        int missingPosition = 0;
        int unmatchedPosition = 0;

        try
        {
            // Group by X/Y so folders containing contact sheets, previews, or repeated exports
            // do not overwrite the mapping repeatedly. Prefer filenames that explicitly mention
            // detection/detect/boundary; otherwise choose the newest positioned image.
            var grouped = Directory
                .EnumerateFiles(detectionRootFolder, "*.*", SearchOption.AllDirectories)
                .Where(IsSupportedImageFile)
                .Select(filePath =>
                {
                    string relative = Path.GetRelativePath(detectionRootFolder, filePath);
                    string name = Path.GetFileName(filePath).ToLowerInvariant();
                    bool inRoot = !relative.Contains(Path.DirectorySeparatorChar) && !relative.Contains(Path.AltDirectorySeparatorChar);
                    bool looksLikeFullFrame = name.Contains("rawimageall") || name.Contains("_full_") || name.Contains("fullgate");

                    return new
                    {
                        FilePath = filePath,
                        Position = ExtractPositionKeyFromFilename(Path.GetFileName(filePath)),
                        Name = name,
                        Created = SafeGetCreationTime(filePath),
                        InRoot = inRoot,
                        LooksLikeFullFrame = looksLikeFullFrame
                    };
                })
                .ToList();

            foreach (var item in grouped)
            {
                if (string.IsNullOrWhiteSpace(item.Position))
                    missingPosition++;
            }

            foreach (var group in grouped.Where(g => !string.IsNullOrWhiteSpace(g.Position)).GroupBy(g => g.Position, StringComparer.OrdinalIgnoreCase))
            {
                candidates++;
                var selected = group
                    .OrderByDescending(g => g.InRoot)
                    .ThenByDescending(g => g.LooksLikeFullFrame)
                    .ThenByDescending(g => IsDetectionName(g.Name))
                    .ThenByDescending(g => g.Created)
                    .First();

                bool matchedAny = false;

                foreach (var proj in mapping.Values)
                {
                    if (!proj.TryGetValue(group.Key, out var entry))
                        continue;

                    matchedAny = true;

                    if (!string.IsNullOrWhiteSpace(entry.DetectionPath) && !PathsEqual(entry.DetectionPath, selected.FilePath))
                    {
                        LoggerHelper.Warning("ImageMapper: Overwriting existing detection image path for {Position}: {Old} -> {New}",
                            group.Key, entry.DetectionPath, selected.FilePath);
                    }

                    if (string.IsNullOrWhiteSpace(entry.DetectionPath) || !PathsEqual(entry.DetectionPath, selected.FilePath))
                        linked++;

                    entry.DetectionPath = selected.FilePath;

                    LoggerHelper.Debug("ImageMapper: Detection image attached for {Position}. File={FilePath}", group.Key, selected.FilePath);
                    LogSampleStatus(entry, "AttachDetectionImagesFromFolder");
                }

                if (!matchedAny)
                {
                    unmatchedPosition++;
                    SampleEntry entry = EnsureSampleEntryForPosition(mapping, group.Key);
                    if (string.IsNullOrWhiteSpace(entry.DetectionPath) || !PathsEqual(entry.DetectionPath, selected.FilePath))
                        linked++;

                    entry.DetectionPath = selected.FilePath;

                    LoggerHelper.Warning(
                        "ImageMapper: Detection image position did not match an existing raw sample, so a partial row was created. Position={Position}, File={FilePath}",
                        group.Key, selected.FilePath);
                    LogSampleStatus(entry, "AttachDetectionImagesFromFolder:created-partial");
                }
            }

            LoggerHelper.Information(
                "ImageMapper: AttachDetectionImagesFromFolder completed. DetectionRootFolder={DetectionRootFolder}, PositionGroups={Candidates}, Linked={Linked}, MissingPosition={MissingPosition}, UnmatchedPosition={UnmatchedPosition}",
                detectionRootFolder, candidates, linked, missingPosition, unmatchedPosition);

            LogAllSampleStatuses(mapping, "AttachDetectionImagesFromFolder");
            return linked;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in AttachDetectionImagesFromFolder. DetectionRootFolder={DetectionRootFolder}", detectionRootFolder);
            throw;
        }
    }

    public List<RawImageConflict> FindRawImageConflicts(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string rawRootFolder)
    {
        LoggerHelper.Information("ImageMapper: FindRawImageConflicts started. RawRootFolder={RawRootFolder}", rawRootFolder);

        var conflicts = new List<RawImageConflict>();

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: FindRawImageConflicts failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(rawRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: FindRawImageConflicts aborted because raw root folder is empty");
            return conflicts;
        }

        if (!Directory.Exists(rawRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: FindRawImageConflicts aborted because raw root folder does not exist: {RawRootFolder}", rawRootFolder);
            return conflicts;
        }

        try
        {
            foreach (string filePath in EnumerateRawImageFiles(rawRootFolder))
            {
                try
                {
                    string posKey = ExtractPositionKeyFromFilename(Path.GetFileName(filePath));
                    if (string.IsNullOrWhiteSpace(posKey))
                    {
                        LoggerHelper.Warning("ImageMapper: Raw conflict check skipped file because no X/Y position could be extracted. File={FilePath}", filePath);
                        continue;
                    }

                    foreach (var proj in mapping.Values)
                    {
                        if (!proj.TryGetValue(posKey, out var entry))
                            continue;

                        if (string.IsNullOrWhiteSpace(entry.RawPath))
                            continue;

                        if (PathsEqual(entry.RawPath, filePath))
                            continue;

                        conflicts.Add(new RawImageConflict
                        {
                            Position = posKey,
                            ExistingPath = entry.RawPath!,
                            IncomingPath = filePath,
                            ExistingCreatedLocal = SafeGetCreationTime(entry.RawPath!),
                            IncomingCreatedLocal = SafeGetCreationTime(filePath)
                        });

                        LoggerHelper.Warning("ImageMapper: Raw image conflict detected at {Position}. Existing={ExistingPath}, Incoming={IncomingPath}",
                            posKey, entry.RawPath, filePath);
                    }
                }
                catch (Exception exFile)
                {
                    LoggerHelper.Error(exFile, "ImageMapper: Error while evaluating raw conflict file. File={FilePath}", filePath);
                }
            }

            var ordered = conflicts
                .OrderBy(c => c.Position, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.IncomingPath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            LoggerHelper.Information("ImageMapper: FindRawImageConflicts completed. RawRootFolder={RawRootFolder}, ConflictCount={ConflictCount}",
                rawRootFolder, ordered.Count);

            return ordered;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in FindRawImageConflicts. RawRootFolder={RawRootFolder}", rawRootFolder);
            throw;
        }
    }

    public int AttachRawImagesFromFolder(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string rawRootFolder,
        bool overwriteExisting)
    {
        LoggerHelper.Information("ImageMapper: AttachRawImagesFromFolder started. RawRootFolder={RawRootFolder}, OverwriteExisting={OverwriteExisting}",
            rawRootFolder, overwriteExisting);

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: AttachRawImagesFromFolder failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(rawRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachRawImagesFromFolder aborted because raw root folder is empty");
            return 0;
        }

        if (!Directory.Exists(rawRootFolder))
        {
            LoggerHelper.Warning("ImageMapper: AttachRawImagesFromFolder aborted because raw root folder does not exist: {RawRootFolder}", rawRootFolder);
            return 0;
        }

        int linked = 0;
        int rawCandidates = 0;
        int missingPosition = 0;
        int unmatchedPosition = 0;
        int skippedBecauseOverwriteDisabled = 0;

        try
        {
            foreach (string filePath in EnumerateRawImageFiles(rawRootFolder))
            {
                try
                {
                    rawCandidates++;

                    string posKey = ExtractPositionKeyFromFilename(Path.GetFileName(filePath));
                    if (string.IsNullOrWhiteSpace(posKey))
                    {
                        missingPosition++;
                        LoggerHelper.Warning("ImageMapper: Raw candidate skipped because no X/Y position could be extracted. File={FilePath}", filePath);
                        continue;
                    }

                    bool matchedAny = false;

                    foreach (var proj in mapping.Values)
                    {
                        if (!proj.TryGetValue(posKey, out var entry))
                            continue;

                        matchedAny = true;

                        if (!string.IsNullOrWhiteSpace(entry.RawPath) && !PathsEqual(entry.RawPath, filePath))
                        {
                            if (!overwriteExisting)
                            {
                                skippedBecauseOverwriteDisabled++;
                                LoggerHelper.Warning("ImageMapper: Raw path conflict not overwritten because overwriteExisting=false. Position={Position}, Existing={ExistingPath}, Incoming={IncomingPath}",
                                    posKey, entry.RawPath, filePath);
                                continue;
                            }

                            LoggerHelper.Warning("ImageMapper: Overwriting existing raw path for {Position}: {Old} -> {New}",
                                posKey, entry.RawPath, filePath);
                        }

                        if (string.IsNullOrWhiteSpace(entry.RawPath) || !PathsEqual(entry.RawPath, filePath))
                            linked++;

                        entry.RawPath = filePath;

                        LoggerHelper.Debug("ImageMapper: Raw attached for {Position}. File={FilePath}", posKey, filePath);
                        LogSampleStatus(entry, "AttachRawImagesFromFolder");
                    }

                    if (!matchedAny)
                    {
                        unmatchedPosition++;
                        SampleEntry entry = EnsureSampleEntryForPosition(mapping, posKey);
                        if (string.IsNullOrWhiteSpace(entry.RawPath) || !PathsEqual(entry.RawPath, filePath))
                            linked++;

                        entry.RawPath = filePath;

                        LoggerHelper.Warning(
                            "ImageMapper: Raw file position did not match an existing sample row, so a partial row was created. Position={Position}, File={FilePath}",
                            posKey, filePath);
                        LogSampleStatus(entry, "AttachRawImagesFromFolder:created-partial");
                    }
                }
                catch (Exception exFile)
                {
                    LoggerHelper.Error(exFile, "ImageMapper: Error while processing raw file. File={FilePath}", filePath);
                }
            }

            LoggerHelper.Information(
                "ImageMapper: AttachRawImagesFromFolder completed. RawRootFolder={RawRootFolder}, RawCandidates={RawCandidates}, Linked={Linked}, MissingPosition={MissingPosition}, UnmatchedPosition={UnmatchedPosition}, SkippedOverwriteDisabled={SkippedOverwriteDisabled}",
                rawRootFolder, rawCandidates, linked, missingPosition, unmatchedPosition, skippedBecauseOverwriteDisabled);

            LogAllSampleStatuses(mapping, "AttachRawImagesFromFolder");

            return linked;
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: Fatal error in AttachRawImagesFromFolder. RawRootFolder={RawRootFolder}", rawRootFolder);
            throw;
        }
    }

    private static SampleEntry EnsureSampleEntryForPosition(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string posKey)
    {
        if (mapping.Count == 0)
        {
            mapping["Project"] = new Dictionary<string, SampleEntry>(StringComparer.OrdinalIgnoreCase);
        }

        var project = mapping.First();
        if (!project.Value.TryGetValue(posKey, out SampleEntry? entry))
        {
            entry = new SampleEntry
            {
                Project = project.Key,
                Position = posKey
            };
            project.Value[posKey] = entry;
        }

        return entry;
    }

    private IEnumerable<string> EnumerateRawImageFiles(string rawRootFolder)
    {
        LoggerHelper.Debug("ImageMapper: EnumerateRawImageFiles called. RawRootFolder={RawRootFolder}", rawRootFolder);

        return Directory.EnumerateFiles(rawRootFolder, "*.*", SearchOption.AllDirectories)
            .Where(f => IsSupportedImageFile(f) && IsRawName(Path.GetFileName(f).ToLowerInvariant()));
    }

    private IEnumerable<string> SafeEnumerateFiles(string folder)
    {
        try
        {
            return Directory.EnumerateFiles(folder, "*.*", SearchOption.TopDirectoryOnly);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: SafeEnumerateFiles failed for folder {Folder}", folder);
            return Enumerable.Empty<string>();
        }
    }

    private static bool IsSupportedImageFile(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff";
    }

    private static bool IsRawName(string lowerFileName)
    {
        return lowerFileName.Contains("raw");
    }

    private static bool IsDetectionName(string lowerFileName)
    {
        return lowerFileName.Contains("detection")
            || lowerFileName.Contains("detect")
            || lowerFileName.Contains("boundary")
            || lowerFileName.Contains("sampleedge")
            || lowerFileName.Contains("edgegate");
    }

    private static bool IsLabelName(string lowerFileName)
    {
        return lowerFileName.Contains("label");
    }

    private static bool IsMaskName(string lowerFileName)
    {
        return lowerFileName.Contains("mask")
            || lowerFileName.Contains("binaryimageall")
            || lowerFileName.Contains("maskedimageall");
    }

    private string ExtractPositionKeyFromFilename(string fileName)
    {
        Match match = _positionRegex.Match(fileName);
        if (!match.Success)
            return string.Empty;

        return $"X{match.Groups[1].Value} Y{match.Groups[2].Value}";
    }

    private static bool PathsEqual(string a, string b)
    {
        return string.Equals(
            Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    private static DateTime SafeGetCreationTime(string path)
    {
        try
        {
            return File.GetCreationTime(path);
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    private void LogAllSampleStatuses(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string source)
    {
        if (mapping is null)
        {
            LoggerHelper.Warning("ImageMapper: LogAllSampleStatuses skipped because mapping is null. Source={Source}", source);
            return;
        }

        foreach (var project in mapping)
        {
            foreach (var entry in project.Value.Values.OrderBy(v => v.Position, StringComparer.OrdinalIgnoreCase))
            {
                LogSampleStatus(entry, source);
            }
        }
    }

    private void LogAllSampleStatuses(
        Dictionary<string, SampleEntry> samples,
        string source)
    {
        if (samples is null)
        {
            LoggerHelper.Warning("ImageMapper: LogAllSampleStatuses skipped because sample dictionary is null. Source={Source}", source);
            return;
        }

        foreach (var entry in samples.Values.OrderBy(v => v.Position, StringComparer.OrdinalIgnoreCase))
        {
            LogSampleStatus(entry, source);
        }
    }

    private void LogSampleStatus(SampleEntry entry, string source)
    {
        if (entry is null)
        {
            LoggerHelper.Warning("ImageMapper: LogSampleStatus skipped because SampleEntry is null. Source={Source}", source);
            return;
        }

        bool hasRaw = !string.IsNullOrWhiteSpace(entry.RawPath);
        bool hasLabel = !string.IsNullOrWhiteSpace(entry.LabelPath);
        bool hasMask = !string.IsNullOrWhiteSpace(entry.MaskPath);
        bool hasDetection = !string.IsNullOrWhiteSpace(entry.DetectionPath);

        var present = new List<string>();
        var missing = new List<string>();

        if (hasRaw) present.Add("Raw"); else missing.Add("Raw");
        if (hasLabel) present.Add("Label"); else missing.Add("Label");
        if (hasMask) present.Add("Mask"); else missing.Add("Mask");
        if (hasDetection) present.Add("Detection");

        string presentText = present.Count > 0 ? string.Join(" + ", present) : "None";
        string missingText = missing.Count > 0 ? string.Join(", ", missing) : "None";
        bool overlayReady = hasRaw && hasLabel && hasMask;

        if (overlayReady)
        {
            LoggerHelper.Information(
                "ImageMapper: Mapped {Position} -> {PresentText} : Successful | OverlayReady=True | Source={Source}",
                entry.Position,
                presentText,
                source);
        }
        else if (present.Count > 0)
        {
            LoggerHelper.Warning(
                "ImageMapper: Mapped {Position} -> {PresentText} : Partial | Missing={MissingText} | OverlayReady=False | Source={Source}",
                entry.Position,
                presentText,
                missingText,
                source);
        }
        else
        {
            LoggerHelper.Error(
                "ImageMapper: Mapped {Position} -> Failed | Missing={MissingText} | OverlayReady=False | Source={Source}",
                entry.Position,
                missingText,
                source);
        }
    }

    public void SaveMappingToJson(
        Dictionary<string, Dictionary<string, SampleEntry>> mapping,
        string outputPath)
    {
        LoggerHelper.Information("ImageMapper: SaveMappingToJson started. OutputPath={OutputPath}", outputPath);

        if (mapping is null)
        {
            LoggerHelper.Error("ImageMapper: SaveMappingToJson failed because mapping is null");
            throw new ArgumentNullException(nameof(mapping));
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            LoggerHelper.Error("ImageMapper: SaveMappingToJson failed because output path is empty");
            throw new ArgumentException("Output path is empty.", nameof(outputPath));
        }

        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(mapping, options);
            File.WriteAllText(outputPath, json);

            LoggerHelper.Information("ImageMapper: SaveMappingToJson completed successfully. OutputPath={OutputPath}", outputPath);
        }
        catch (Exception ex)
        {
            LoggerHelper.Error(ex, "ImageMapper: SaveMappingToJson failed. OutputPath={OutputPath}", outputPath);
            throw;
        }
    }
}