# DESIGNER_AUDIT.md

Phase 0 audit for the RF GaN / SAM image analysis WinForms repository.

Date: 2026-05-28
Scope: baseline inspection, Designer ownership check, and logging foundation. No UI redesign was performed in this phase.

## Solution structure

- Solution: `GaN_DataVisualization.sln`
- Main project: `GaN_DataVisualization.csproj`
- Target framework: `net8.0-windows`
- UI framework: WinForms
- Main namespace observed: `RFGAN.SampleMapper`
- Main code areas:
  - `Forms/` - WinForms screens and visual review forms
  - `Services/` - mapping, detection, parsing, quantification, logging, export, ROI services
  - `Models/` - presets, sample entries, ROI/delam models, unified sample detection preset models

## Forms identified from the issue list

| Requested form | Actual file(s) found | Notes |
|---|---|---|
| MainForm | `MainForm.cs`, `MainForm.Designer.cs` | Main project scan/map/result-card workflow. |
| SampleDetectionReviewForm | `Forms/SampleDetectionReviewForm.cs`, `.Designer.cs` | Uses Designer-owned shell and dynamic repeated sample cards inside a Designer-owned flow panel. |
| CvModelTestModeForm / SampleDetectorTestForm | `Forms/CvModelTestModeForm.cs`, `.Designer.cs`; `Forms/SampleDetectorTestForm.cs`, `.Designer.cs`, `.Calibration.cs` | CV test/calibration workflow present. |
| ReviewAdjustSampleRoiForm | `Forms/SampleRoiReviewForm.cs`, `.Designer.cs` | This appears to be the actual ROI review/adjustment form. |
| DelaminationAnalysisReviewForm | `Forms/DelamAnalysisReviewForm.cs`, `.Designer.cs` | Actual name is `DelamAnalysisReviewForm`. |
| ZGT parser form | `Forms/ZgtBatchConvertForm.cs`, `.Designer.cs` | ZGT batch parser/converter form. |
| Manual Color Delam Quantification form | `Forms/SamColorDelamQuantificationForm.cs`, `.Designer.cs` | Manual/project color quantification workflow. |

## Forms with mostly Designer-owned layout

These forms have primary layout controls defined in `.Designer.cs` and are suitable for Visual Studio Designer editing in their current structure:

- `MainForm`
- `SampleDetectionReviewForm`
- `CvModelTestModeForm`
- `SampleRoiReviewForm`
- `DelamAnalysisReviewForm`
- `SamColorDelamQuantificationForm`
- `AddPresetForm`
- `WizardForm`
- `SourceModeSelectionForm`
- `DelamAnalysisOverlayPreviewForm`
- `CscanModeHelpForm`
- `MlFallbackTrainingForm`

Notes:

- Runtime styling, row/card population, image updates, grid rows, status labels, and repeated cards are acceptable in runtime code.
- Repeated sample/delam cards are dynamically created inside Designer-owned containers, which is acceptable under the stated project rule.

## Forms with runtime-created layout/control areas that should be reviewed later

The following files create non-trivial controls in runtime code. No redesign was performed in Phase 0; this is only an audit list for later phases.

| File | Runtime-created control pattern observed | Phase 0 recommendation |
|---|---|---|
| `MainForm.cs` | Runtime-created panels/labels/check box and grid columns in dashboard/layout helper code. | Later migrate primary dashboard/workflow host panels and fixed labels/buttons into `MainForm.Designer.cs`. Keep only dynamic row/card/grid population in runtime code. |
| `Forms/SampleDetectorTestForm.cs` | Runtime-created diagnostic preview cards/panels/labels and grid columns. | Repeated diagnostic cards can remain dynamic, but their parent containers and any fixed toolbar/status sections should remain Designer-owned. |
| `Forms/SampleDetectorTestForm.Calibration.cs` | Runtime-created calibration preview controls. | Keep repeated preview content dynamic only inside a Designer-owned host panel. |
| `Forms/ZgtBatchConvertForm.cs` | Runtime-created tray/preview/helper panels, labels, buttons, and check box. | Later move fixed tray/preview/action areas into `.Designer.cs`; runtime should only populate tray cells or preview images. |
| `Forms/ResultsCardReviewForm.cs` | Runtime-created image/card rows. | Acceptable if these are repeated result cards inside a Designer-owned container; otherwise migrate fixed frame controls to Designer. |
| `Forms/SampleDetectionDiagnosticsForm.cs` | Runtime-created diagnostics image/card controls. | Acceptable for repeated diagnostic snapshots; keep the main shell Designer-owned. |
| `Forms/CvModelTestModeForm.cs` | Runtime-created `DataGridViewCellStyle` objects. | This is styling, not primary UI layout. Safe. |

## Controls that should later be moved into Designer if they are primary UI sections

- MainForm workflow/dashboard helper panels and fixed labels currently assembled in runtime methods.
- ZGT batch converter tray/preview/action helper panels if they are intended as permanent UI regions.
- SampleDetectorTestForm fixed diagnostic sections if they are not purely repeated/generated content.
- Any fixed buttons or fixed group labels currently created with `new Button`, `new Label`, `new Panel`, or `new CheckBox` outside `.Designer.cs`.

## Safe recommendations for next phases

1. Keep the current runtime-created repeated cards, tray cells, image thumbnails, diagnostic stages, and grid rows dynamic.
2. Move only fixed layout regions to `.Designer.cs` during UI cleanup phases.
3. Avoid changing detection, scan/map, result-card, export, or delamination logic during a Designer migration.
4. Keep every new primary section as a Designer-owned `GroupBox`, `Panel`, `TabPage`, `SplitContainer`, or `FlowLayoutPanel`.
5. Keep logging calls in runtime code; logging does not affect Designer ownership.
6. Add Designer-owned placeholder containers first, then route existing runtime population into those containers.

## Phase 0 logging additions

A shared logging facade was added at:

- `Services/AppLogger.cs`

It writes through the existing Serilog-backed `LoggerHelper` and falls back to a safe file logger if normal logging fails. Logs are written beside the executable in:

- `Logs/app-YYYYMMDD.log`
- `Logs/app-fallback-YYYYMMDD.log` if fallback logging is needed

Lifecycle and obvious workflow logs were added to the main forms named in the phase request.
