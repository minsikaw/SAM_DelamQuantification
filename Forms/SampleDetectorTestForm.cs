using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SampleDetectorTestForm : Form
{
    private CvModelTestModeForm? _designerForm;
    private CvModelManagerForm? _managerForm;

    private static readonly Color Bg = Color.FromArgb(15, 23, 42);
    private static readonly Color Header = Color.FromArgb(11, 18, 32);
    private static readonly Color TextMain = Color.FromArgb(229, 231, 235);
    private static readonly Color TextMuted = Color.FromArgb(156, 163, 175);

    public SampleDetectorTestForm(string? initialFolder = null, SampleType defaultSampleType = SampleType.RfGanWithTsv)
    {
        InitializeComponent();
        BuildCvStudioShell(initialFolder, defaultSampleType);
    }

    private void BuildCvStudioShell(string? initialFolderOrImage, SampleType defaultSampleType)
    {
        Text = "CV Studio";
        BackColor = Bg;
        ForeColor = TextMain;
        Width = Math.Max(Width, 1320);
        Height = Math.Max(Height, 860);

        headerPanel.BackColor = Header;
        lblTitle.Text = "CV Studio";
        lblTitle.ForeColor = TextMain;
        lblSubtitle.Text = "Design a sample detector model, manage stored CV model JSON presets, and compare detected geometry against model geometry.";
        lblSubtitle.ForeColor = TextMuted;

        _tabMain.SuspendLayout();
        _tabMain.Controls.Clear();
        _tabMain.BackColor = Bg;
        _tabMain.ForeColor = TextMain;

        var designerTab = CreateStudioTab("CV Model Designer");
        var managerTab = CreateStudioTab("CV Model Manager");
        _tabMain.Controls.Add(designerTab);
        _tabMain.Controls.Add(managerTab);
        _tabMain.SelectedTab = designerTab;
        _tabMain.ResumeLayout();

        string? initialImage = ResolveInitialImage(initialFolderOrImage);
        _designerForm = new CvModelTestModeForm(initialFolderOrImage, defaultSampleType);
        _managerForm = new CvModelManagerForm(initialFolderOrImage ?? initialImage, defaultSampleType);
        EmbedFormInTab(designerTab, _designerForm);
        EmbedFormInTab(managerTab, _managerForm);

        AppLogger.Info("CvStudio", "Fresh CV Studio initialized. InitialPath={InitialPath}, InitialImage={InitialImage}, SampleType={SampleType}",
            initialFolderOrImage ?? "(none)", initialImage ?? "(none)", defaultSampleType);
    }

    private static TabPage CreateStudioTab(string text) => new()
    {
        Text = text,
        BackColor = Bg,
        ForeColor = TextMain,
        Padding = new Padding(0)
    };

    private static void EmbedFormInTab(TabPage tab, Form form)
    {
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Dock = DockStyle.Fill;
        tab.Controls.Add(form);
        form.Show();
    }

    private static string? ResolveInitialImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (File.Exists(path) && IsSupportedImage(path))
            return path;

        if (!Directory.Exists(path))
            return null;

        return Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
            .Where(IsSupportedImage)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static bool IsSupportedImage(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff";
    }

    private static bool IsImageFile(string path) => IsSupportedImage(path);

    private static void DisposeControlImages(Control control)
    {
        switch (control)
        {
            case PictureBox picture:
                Image? image = picture.Image;
                picture.Image = null;
                image?.Dispose();
                break;
            case Button button when button.Image is not null:
                Image buttonImage = button.Image;
                button.Image = null;
                buttonImage.Dispose();
                break;
        }

        foreach (Control child in control.Controls)
            DisposeControlImages(child);
    }

    private static void OpenFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not open path:\n" + ex.Message, "Open path", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PaintCardBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control control)
            return;
        using var pen = new Pen(Color.FromArgb(55, 65, 81));
        e.Graphics.DrawRectangle(pen, 0, 0, control.Width - 1, control.Height - 1);
    }

    private void _btnBrowse_Click(object? sender, EventArgs e) { }
    private async void _btnRun_Click(object? sender, EventArgs e) => await Task.CompletedTask;
    private void _btnViewDiagnostics_Click(object? sender, EventArgs e) { }
    private void _btnExportSelected_Click(object? sender, EventArgs e) { }
    private void _btnExportFailed_Click(object? sender, EventArgs e) { }
    private void _btnOpenDebugRoot_Click(object? sender, EventArgs e) { }
    private void _btnCvModelTestMode_Click(object? sender, EventArgs e) { }
    private void _chkIncludeSubfolders_CheckedChanged(object? sender, EventArgs e) { }
    private void _grid_SelectionChanged(object? sender, EventArgs e) { }
    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e) { }
}
