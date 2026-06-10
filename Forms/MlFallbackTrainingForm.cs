using System.Drawing;
using System.Windows.Forms;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System.Diagnostics;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class MlFallbackTrainingForm : Form
{
    private readonly List<SampleEntry> _samples;
    private readonly SampleType _sampleType;
    private readonly string _projectRoot;


    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color Panel = Color.FromArgb(31, 41, 55);
    private static readonly Color Border = Color.FromArgb(55, 65, 81);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color Accent = Color.FromArgb(34, 211, 238);
    private static readonly Color AccentDark = Color.FromArgb(8, 145, 178);

    public MlFallbackTrainingForm(IEnumerable<SampleEntry> samples, SampleType sampleType, string? projectRoot)
    {
        _samples = samples.Where(s => !string.IsNullOrWhiteSpace(s.RawPath)).ToList();
        _sampleType = sampleType;
        _projectRoot = string.IsNullOrWhiteSpace(projectRoot) ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : projectRoot;

        InitializeUi();
    }

    private void InitializeUi()
    {
        InitializeComponent();
        _txtModelFolder.Text = Path.Combine(_projectRoot, "Models", "SampleFallbackPrototype");
        _status.Text = $"Available raw images: {_samples.Count}. Training uses only detections that succeed automatically.";
        StyleSecondary(_btnBrowse);
        StylePrimary(_btnTrain);
        StyleSecondary(_btnOpen);
    }

    private void trainingCard_Paint(object? sender, PaintEventArgs e)
    {
        using var pen = new Pen(Border, 1);
        e.Graphics.DrawRectangle(pen, 0, 0, trainingCard.Width - 1, trainingCard.Height - 1);
    }

    private void _btnBrowse_Click(object? sender, EventArgs e) => BrowseFolder();

    private async void _btnTrain_Click(object? sender, EventArgs e) => await TrainAsync();

    private void _btnOpen_Click(object? sender, EventArgs e) => OpenFolder(_txtModelFolder.Text);

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Select fallback model output folder",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(_txtModelFolder.Text) ? _txtModelFolder.Text : _projectRoot
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            _txtModelFolder.Text = dialog.SelectedPath;
    }

    private async Task TrainAsync()
    {
        if (_samples.Count == 0)
        {
            MessageBox.Show(this, "No raw images are available. Scan/map samples first.", "No training data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string modelFolder = _txtModelFolder.Text.Trim();
        if (string.IsNullOrWhiteSpace(modelFolder))
        {
            MessageBox.Show(this, "Choose a model folder first.", "Missing folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _btnTrain.Enabled = false;
        _progress.Style = ProgressBarStyle.Marquee;
        _log.Clear();
        AppendLog("Starting fallback model training...");

        try
        {
            SampleFallbackTrainingResult result = await Task.Run(() =>
                SampleFallbackPrototypeModel.Train(
                    _samples,
                    _sampleType,
                    modelFolder,
                    msg => BeginInvoke(new Action(() => AppendLog(msg)))));

            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = result.Success ? 100 : 0;
            _status.Text = result.Success
                ? $"Model active: trained from {result.TrainedCount}/{result.InputCount} samples."
                : "Training did not produce a usable model.";
            _status.ForeColor = result.Success ? Accent : Color.FromArgb(245, 158, 11);

            AppendLog(result.Message);
            AppendLog($"Input samples: {result.InputCount}");
            AppendLog($"Accepted samples: {result.TrainedCount}");
            AppendLog($"Model folder: {result.ModelDirectory}");
            if (result.Success)
                AppendLog("The fallback model is now active for this application session.");
        }
        catch (Exception ex)
        {
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = 0;
            AppendLog("Training failed: " + ex.Message);
        }
        finally
        {
            _btnTrain.Enabled = true;
        }
    }

    private void AppendLog(string text)
    {
        _log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine);
    }

    private static void OpenFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
        }
        catch { }
    }

    private static void StylePrimary(Button button)
    {
        button.BackColor = AccentDark;
        button.ForeColor = Color.White;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Accent;
        button.UseVisualStyleBackColor = false;
    }

    private static void StyleSecondary(Button button)
    {
        button.BackColor = Color.FromArgb(39, 52, 71);
        button.ForeColor = TextMain;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Border;
        button.UseVisualStyleBackColor = false;
    }
}
