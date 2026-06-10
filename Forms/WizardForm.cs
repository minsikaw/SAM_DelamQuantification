using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using RFGAN.SampleMapper.Models;

namespace RFGAN.SampleMapper.Forms
{
    public partial class WizardForm : Form
    {
        private readonly MainForm _mainForm;
        private int _currentStep = 0;
        private bool _isBusy;
        private const int LastStep = 5;

        public WizardForm(MainForm mainForm)
        {
            _mainForm = mainForm ?? throw new ArgumentNullException(nameof(mainForm));
            InitializeComponent();
            RefreshFromMainForm();
            ShowStep(0);
        }

        private void btnNext_Click(object? sender, EventArgs e)
        {
            if (_isBusy)
                return;

            if (_currentStep < LastStep)
            {
                _currentStep++;
                RefreshFromMainForm();
                ShowStep(_currentStep);
            }
            else
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void btnBack_Click(object? sender, EventArgs e)
        {
            if (_isBusy)
                return;

            if (_currentStep > 0)
            {
                _currentStep--;
                RefreshFromMainForm();
                ShowStep(_currentStep);
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            if (_isBusy)
                return;

            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void lstSteps_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_isBusy)
                return;

            if (lstSteps.SelectedIndex >= 0 && lstSteps.SelectedIndex <= LastStep && lstSteps.SelectedIndex != _currentStep)
            {
                _currentStep = lstSteps.SelectedIndex;
                RefreshFromMainForm();
                ShowStep(_currentStep);
            }
        }

        private void ShowStep(int step)
        {
            pnlStep0.Visible = step == 0;
            pnlStep1.Visible = step == 1;
            pnlStep2.Visible = step == 2;
            pnlStep3.Visible = step == 3;
            pnlStep4.Visible = step == 4;
            pnlStep5.Visible = step == 5;

            btnBack.Enabled = !_isBusy && step > 0;
            btnNext.Enabled = !_isBusy;
            btnCancel.Enabled = !_isBusy;
            btnNext.Text = step == LastStep ? "Finish" : "Next >";

            if (lstSteps.SelectedIndex != step)
                lstSteps.SelectedIndex = step;

            UpdateFooterStatus($"Step {step + 1} of {LastStep + 1}");
        }

        private void RefreshFromMainForm()
        {
            txtStep1ProjectFolder.Text = _mainForm.Wizard_GetProjectFolderPath();

            RefreshSampleFolderComboFromMain();
            txtStep2SelectedFolder.Text = _mainForm.Wizard_GetSelectedSampleFolderPath();

            txtStep3LabelFolder.Text = _mainForm.Wizard_GetLabelFolderPath();
            txtStep3MaskFolder.Text = _mainForm.Wizard_GetMaskFolderPath();

            txtStep4InputSummary.Text = _mainForm.Wizard_GetScanInputSummary();
            txtStep5InputSummary.Text = _mainForm.Wizard_GetCombineInputSummary();
        }

        private void RefreshSampleFolderComboFromMain()
        {
            List<string> items = _mainForm.Wizard_GetSampleFolderDisplayItems();
            int selectedIndex = _mainForm.Wizard_GetSelectedSampleFolderIndex();

            cboStep2SampleFolders.BeginUpdate();
            try
            {
                cboStep2SampleFolders.Items.Clear();
                foreach (string item in items)
                    cboStep2SampleFolders.Items.Add(item);

                if (selectedIndex >= 0 && selectedIndex < cboStep2SampleFolders.Items.Count)
                    cboStep2SampleFolders.SelectedIndex = selectedIndex;
                else if (cboStep2SampleFolders.Items.Count > 0)
                    cboStep2SampleFolders.SelectedIndex = 0;
            }
            finally
            {
                cboStep2SampleFolders.EndUpdate();
            }
        }

        private void UpdateFooterStatus(string text)
        {
            lblFooterStatus.Text = text;
        }

        private void SetBusy(bool busy, string status)
        {
            _isBusy = busy;
            UseWaitCursor = busy;

            btnBack.Enabled = !busy && _currentStep > 0;
            btnNext.Enabled = !busy;
            btnCancel.Enabled = !busy;

            btnStep1BrowseProject.Enabled = !busy;
            btnStep2FindFolders.Enabled = !busy;
            btnStep2UseSelected.Enabled = !busy;
            btnStep3BrowseLabel.Enabled = !busy;
            btnStep3BrowseMask.Enabled = !busy;
            btnStep3AutoFill.Enabled = !busy;
            btnStep3Apply.Enabled = !busy;
            btnStep4RunScan.Enabled = !busy;
            btnStep5SelectComplete.Enabled = !busy;
            btnStep5Create.Enabled = !busy;

            UpdateFooterStatus(status);
        }

        private void ApplyResultToOutput(TextBox outputBox, WizardActionResult result)
        {
            outputBox.Text = result.Message;
            UpdateFooterStatus(result.Success ? "Action completed." : "Action stopped.");
        }

        private async Task RunWizardActionAsync(Func<Task<WizardActionResult>> action, TextBox outputBox, string runningText)
        {
            try
            {
                SetBusy(true, runningText);
                outputBox.Text = runningText;

                WizardActionResult result = await action();
                ApplyResultToOutput(outputBox, result);
                RefreshFromMainForm();
            }
            catch (Exception ex)
            {
                outputBox.Text = ex.Message;
                MessageBox.Show(this, ex.Message, "Wizard Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateFooterStatus("Error.");
            }
            finally
            {
                SetBusy(false, $"Step {_currentStep + 1} of {LastStep + 1}");
            }
        }

        private void btnStep1BrowseProject_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_SelectProjectFolder();
            ApplyResultToOutput(txtStep1Output, result);
            RefreshFromMainForm();
        }

        private void btnStep2FindFolders_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_PopulateSampleFolders();
            ApplyResultToOutput(txtStep2Output, result);
            RefreshFromMainForm();
        }

        private void btnStep2UseSelected_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_SetSelectedSampleFolderByIndex(cboStep2SampleFolders.SelectedIndex);
            ApplyResultToOutput(txtStep2Output, result);
            RefreshFromMainForm();
        }

        private void btnStep3BrowseLabel_Click(object? sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = "Select folder containing label images",
                UseDescriptionForTitle = true
            };

            string current = txtStep3LabelFolder.Text.Trim();
            if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
                fbd.SelectedPath = current;

            if (fbd.ShowDialog(this) == DialogResult.OK)
                txtStep3LabelFolder.Text = fbd.SelectedPath;
        }

        private void btnStep3BrowseMask_Click(object? sender, EventArgs e)
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = "Select folder containing mask images",
                UseDescriptionForTitle = true
            };

            string current = txtStep3MaskFolder.Text.Trim();
            if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
                fbd.SelectedPath = current;

            if (fbd.ShowDialog(this) == DialogResult.OK)
                txtStep3MaskFolder.Text = fbd.SelectedPath;
        }

        private void btnStep3AutoFill_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_AutoFillLabelAndMaskFolders();
            ApplyResultToOutput(txtStep3Output, result);
            RefreshFromMainForm();
        }

        private void btnStep3Apply_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_ApplyLabelAndMaskFolders(
                txtStep3LabelFolder.Text.Trim(),
                txtStep3MaskFolder.Text.Trim());

            ApplyResultToOutput(txtStep3Output, result);
            RefreshFromMainForm();
        }

        private async void btnStep4RunScan_Click(object? sender, EventArgs e)
        {
            await RunWizardActionAsync(
                () => _mainForm.Wizard_PerformScanAsync(),
                txtStep4Output,
                "Running scan and mapping samples...");
        }

        private void btnStep5SelectComplete_Click(object? sender, EventArgs e)
        {
            WizardActionResult result = _mainForm.Wizard_SelectAllCompleteSamples();
            ApplyResultToOutput(txtStep5Output, result);
            RefreshFromMainForm();
        }

        private async void btnStep5Create_Click(object? sender, EventArgs e)
        {
            await RunWizardActionAsync(
                () => _mainForm.Wizard_PerformCombineAsync(),
                txtStep5Output,
                "Creating annotated output images...");
        }
    }
}
