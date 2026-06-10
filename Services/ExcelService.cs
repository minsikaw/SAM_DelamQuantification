using ClosedXML.Excel;
using RFGAN.SampleMapper.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Services
{
    public class ExcelService
    {
        private readonly ImageCombiner _combiner;

        public ExcelService(ImageCombiner combiner)
        {
            _combiner = combiner ?? throw new ArgumentNullException(nameof(combiner));
            LoggerHelper.Information("EXCELSERVICE: ExcelService initialized");
        }

        /// <summary>
        /// Exports delamination summary for all complete samples to an Excel file.
        /// Samples are sorted: by Y ascending, then by X ascending within each Y.
        /// Returns the full path of the saved file, or null if cancelled/error.
        /// </summary>
        public string? ExportDelaminationSummary(
            Dictionary<string, Dictionary<string, SampleEntry>> mapping,
            string defaultFolder = "",
            string suggestedFileName = "",
            string projectRoot = "")
        {
            LoggerHelper.Information("EXCELSERVICE: Starting export of delamination summary. Mapping has {ProjectCount} projects", mapping.Count);

            using var sfd = new SaveFileDialog
            {
                Filter = "Excel files (*.xlsx)|*.xlsx",
                FileName = string.IsNullOrWhiteSpace(suggestedFileName)
                    ? $"Delamination_Summary_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                    : suggestedFileName,
                InitialDirectory = defaultFolder,
                Title = "Save Delamination Summary"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
            {
                LoggerHelper.Information("EXCELSERVICE: Export cancelled by user");
                return null;
            }

            string targetPath = sfd.FileName;
            LoggerHelper.Information("EXCELSERVICE: Exporting to file: {FilePath}", targetPath);

            try
            {
                using var wb = new XLWorkbook();
                var ws = wb.Worksheets.Add("Delamination Summary");

                // Headers
                ws.Cell(1, 1).Value = "Project";
                ws.Cell(1, 2).Value = "Scan Name";
                ws.Cell(1, 3).Value = "Amount of voids (TSV)";
                ws.Cell(1, 4).Value = "TSV Delam [%]";
                ws.Cell(1, 5).Value = "Whole Sample Delam [%]";

                LoggerHelper.Debug("EXCELSERVICE: Headers written");

                int row = 2;
                int processedCount = 0;

                // Collect all valid samples first
                var allSamples = new List<(string Project, SampleEntry Sample)>();

                foreach (var proj in mapping)
                {
                    foreach (var sample in proj.Value.Values)
                    {
                        if (sample.IsComplete &&
                            !string.IsNullOrEmpty(sample.MaskPath) &&
                            !string.IsNullOrEmpty(sample.RawPath) &&
                            !string.IsNullOrEmpty(sample.Position))
                        {
                            allSamples.Add((proj.Key, sample));
                        }
                    }
                }

                LoggerHelper.Information("EXCELSERVICE: Found {SampleCount} complete samples to export", allSamples.Count);

                RoiCorrectionStore? roiStore = !string.IsNullOrWhiteSpace(projectRoot) && Directory.Exists(projectRoot)
                    ? new RoiCorrectionStore(projectRoot)
                    : null;

                // Sort: by Y ascending, then by X ascending
                var sortedSamples = allSamples
                    .Select(s => (s.Project, s.Sample, ParseXy(s.Sample.Position)))
                    .Where(t => t.Item3 != null) // skip invalid positions
                    .OrderBy(t => t.Item3!.Value.Y)   // primary: Y
                    .ThenBy(t => t.Item3!.Value.X)    // secondary: X
                    .ToList();

                foreach (var (projectName, sample, xy) in sortedSamples)
                {
                    try
                    {
                        var roiCorrection = roiStore?.Get(projectName, sample.Position);
                        var stats = _combiner.GetDelaminationStats(
                            sample.RawPath!,
                            sample.MaskPath,
                            detectionImagePath: sample.DetectionPath,
                            roiCorrection: roiCorrection);

                        ws.Cell(row, 1).Value = projectName;
                        ws.Cell(row, 2).Value = sample.Position;
                        ws.Cell(row, 3).Value = stats.TsvDelamPixels;
                        ws.Cell(row, 4).Value = stats.TsvDelamPercent;
                        ws.Cell(row, 5).Value = stats.WholeDelamPercent;

                        processedCount++;
                        row++;
                    }
                    catch (Exception innerEx)
                    {
                        LoggerHelper.Warning("EXCELSERVICE: Failed to process sample {Position} in project {Project}: {ErrorMessage}",
                            sample.Position, projectName, innerEx.Message);
                        // Continue with next sample
                    }
                }

                LoggerHelper.Information("EXCELSERVICE: Processed {ProcessedCount} samples into Excel", processedCount);

                // Formatting
                ws.Columns().AdjustToContents();
                ws.Row(1).Style.Font.Bold = true;
                ws.Row(1).Style.Fill.BackgroundColor = XLColor.LightGray;

                wb.SaveAs(targetPath);

                LoggerHelper.Information("EXCELSERVICE: Excel file successfully saved: {FilePath}", targetPath);

                return targetPath;
            }
            catch (Exception ex)
            {
                LoggerHelper.Error(ex, "EXCELSERVICE: Failed to create or save Excel file: {FilePath}", targetPath);
                MessageBox.Show($"Error creating Excel file:\n{ex.Message}",
                    "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }




        // Helper to parse "X12 Y5" or "X12Y5" → (X,Y)
        private static (int X, int Y)? ParseXy(string position)
        {
            var m = System.Text.RegularExpressions.Regex.Match(position, @"X\s*(\d+)\s*Y\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success)
                return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));

            m = System.Text.RegularExpressions.Regex.Match(position, @"X(\d+)[\s_]*Y(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (m.Success)
                return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));

            return null;
        }
    }
}