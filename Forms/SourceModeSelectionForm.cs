using System;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

public sealed partial class SourceModeSelectionForm : Form
{
    public bool UseZgtWorkflow => rbZgtWorkflow.Checked;

    public SourceModeSelectionForm(bool zgtFilesDetected)
    {
        InitializeComponent();
        lblRecommendation.Text = zgtFilesDetected
            ? "ZGT files were detected inside the selected project. ZGT workflow is recommended."
            : "No ZGT files were detected immediately; choose existing images unless you plan to browse to ZGTs inside this project.";
        rbZgtWorkflow.Checked = zgtFilesDetected;
        rbExistingImages.Checked = !zgtFilesDetected;
        StyleButton(btnContinue, primary: true);
        StyleButton(btnCancel, primary: false);
        btnContinue.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
    }

    private static void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = primary ? Color.FromArgb(34, 211, 238) : Color.FromArgb(55, 65, 81);
        button.BackColor = primary ? Color.FromArgb(8, 145, 178) : Color.FromArgb(31, 41, 55);
        button.ForeColor = Color.FromArgb(229, 231, 235);
        button.UseVisualStyleBackColor = false;
    }
}
