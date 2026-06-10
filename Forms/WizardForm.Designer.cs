using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms
{
    partial class WizardForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            pnlSidebar = new Panel();
            lblWizardTitle = new Label();
            lstSteps = new ListBox();
            lblWizardHint = new Label();
            pnlContentHost = new Panel();
            pnlStep0 = new Panel();
            lblStep0Title = new Label();
            grpStep0Input = new GroupBox();
            lblStep0Input = new Label();
            grpStep0Output = new GroupBox();
            lblStep0Output = new Label();
            pnlStep1 = new Panel();
            lblStep1Title = new Label();
            grpStep1Input = new GroupBox();
            txtStep1ProjectFolder = new TextBox();
            btnStep1BrowseProject = new Button();
            lblStep1ProjectFolder = new Label();
            grpStep1Output = new GroupBox();
            txtStep1Output = new TextBox();
            pnlStep2 = new Panel();
            lblStep2Title = new Label();
            grpStep2Input = new GroupBox();
            btnStep2FindFolders = new Button();
            cboStep2SampleFolders = new ComboBox();
            btnStep2UseSelected = new Button();
            lblStep2Candidates = new Label();
            txtStep2SelectedFolder = new TextBox();
            lblStep2Selected = new Label();
            grpStep2Output = new GroupBox();
            txtStep2Output = new TextBox();
            pnlStep3 = new Panel();
            lblStep3Title = new Label();
            grpStep3Input = new GroupBox();
            lblStep3LabelFolder = new Label();
            txtStep3LabelFolder = new TextBox();
            btnStep3BrowseLabel = new Button();
            lblStep3MaskFolder = new Label();
            txtStep3MaskFolder = new TextBox();
            btnStep3BrowseMask = new Button();
            btnStep3AutoFill = new Button();
            btnStep3Apply = new Button();
            grpStep3Output = new GroupBox();
            txtStep3Output = new TextBox();
            pnlStep4 = new Panel();
            lblStep4Title = new Label();
            grpStep4Input = new GroupBox();
            txtStep4InputSummary = new TextBox();
            btnStep4RunScan = new Button();
            grpStep4Output = new GroupBox();
            txtStep4Output = new TextBox();
            pnlStep5 = new Panel();
            lblStep5Title = new Label();
            grpStep5Input = new GroupBox();
            txtStep5InputSummary = new TextBox();
            btnStep5SelectComplete = new Button();
            btnStep5Create = new Button();
            grpStep5Output = new GroupBox();
            txtStep5Output = new TextBox();
            pnlFooter = new Panel();
            lblFooterStatus = new Label();
            btnBack = new Button();
            btnNext = new Button();
            btnCancel = new Button();
            pnlSidebar.SuspendLayout();
            pnlContentHost.SuspendLayout();
            pnlStep0.SuspendLayout();
            grpStep0Input.SuspendLayout();
            grpStep0Output.SuspendLayout();
            pnlStep1.SuspendLayout();
            grpStep1Input.SuspendLayout();
            grpStep1Output.SuspendLayout();
            pnlStep2.SuspendLayout();
            grpStep2Input.SuspendLayout();
            grpStep2Output.SuspendLayout();
            pnlStep3.SuspendLayout();
            grpStep3Input.SuspendLayout();
            grpStep3Output.SuspendLayout();
            pnlStep4.SuspendLayout();
            grpStep4Input.SuspendLayout();
            grpStep4Output.SuspendLayout();
            pnlStep5.SuspendLayout();
            grpStep5Input.SuspendLayout();
            grpStep5Output.SuspendLayout();
            pnlFooter.SuspendLayout();
            SuspendLayout();
            // 
            // WizardForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(1060, 700);
            Controls.Add(pnlContentHost);
            Controls.Add(pnlSidebar);
            Controls.Add(pnlFooter);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "WizardForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "RFGAN Sample Mapper - Guided Wizard";
            // 
            // pnlSidebar
            // 
            pnlSidebar.BackColor = Color.FromArgb(245, 247, 250);
            pnlSidebar.BorderStyle = BorderStyle.FixedSingle;
            pnlSidebar.Controls.Add(lblWizardHint);
            pnlSidebar.Controls.Add(lstSteps);
            pnlSidebar.Controls.Add(lblWizardTitle);
            pnlSidebar.Location = new Point(12, 12);
            pnlSidebar.Name = "pnlSidebar";
            pnlSidebar.Size = new Size(250, 620);
            pnlSidebar.TabIndex = 0;
            // 
            // lblWizardTitle
            // 
            lblWizardTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblWizardTitle.ForeColor = Color.FromArgb(30, 30, 30);
            lblWizardTitle.Location = new Point(16, 16);
            lblWizardTitle.Name = "lblWizardTitle";
            lblWizardTitle.Size = new Size(215, 56);
            lblWizardTitle.TabIndex = 0;
            lblWizardTitle.Text = "Guided workflow";
            // 
            // lstSteps
            // 
            lstSteps.BorderStyle = BorderStyle.FixedSingle;
            lstSteps.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            lstSteps.FormattingEnabled = true;
            lstSteps.ItemHeight = 17;
            lstSteps.Items.AddRange(new object[] {
                "0. Overview",
                "1. Project folder",
                "2. Sample folder",
                "3. Labels and masks",
                "4. Scan and map",
                "5. Create output"
            });
            lstSteps.Location = new Point(16, 88);
            lstSteps.Name = "lstSteps";
            lstSteps.Size = new Size(215, 172);
            lstSteps.TabIndex = 1;
            lstSteps.SelectedIndexChanged += lstSteps_SelectedIndexChanged;
            // 
            // lblWizardHint
            // 
            lblWizardHint.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblWizardHint.ForeColor = Color.DimGray;
            lblWizardHint.Location = new Point(16, 285);
            lblWizardHint.Name = "lblWizardHint";
            lblWizardHint.Size = new Size(215, 145);
            lblWizardHint.TabIndex = 2;
            lblWizardHint.Text = "Each page has an Input section and an Output section. The values are written back into the normal mode fields so you can continue manually after closing the wizard.";
            // 
            // pnlContentHost
            // 
            pnlContentHost.BorderStyle = BorderStyle.FixedSingle;
            pnlContentHost.Controls.Add(pnlStep0);
            pnlContentHost.Controls.Add(pnlStep1);
            pnlContentHost.Controls.Add(pnlStep2);
            pnlContentHost.Controls.Add(pnlStep3);
            pnlContentHost.Controls.Add(pnlStep4);
            pnlContentHost.Controls.Add(pnlStep5);
            pnlContentHost.Location = new Point(274, 12);
            pnlContentHost.Name = "pnlContentHost";
            pnlContentHost.Size = new Size(774, 620);
            pnlContentHost.TabIndex = 1;
            // 
            // pnlStep0
            // 
            pnlStep0.Controls.Add(grpStep0Output);
            pnlStep0.Controls.Add(grpStep0Input);
            pnlStep0.Controls.Add(lblStep0Title);
            pnlStep0.Location = new Point(0, 0);
            pnlStep0.Name = "pnlStep0";
            pnlStep0.Size = new Size(772, 618);
            pnlStep0.TabIndex = 0;
            // 
            // lblStep0Title
            // 
            lblStep0Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep0Title.Location = new Point(24, 22);
            lblStep0Title.Name = "lblStep0Title";
            lblStep0Title.Size = new Size(710, 40);
            lblStep0Title.TabIndex = 0;
            lblStep0Title.Text = "Overview";
            // 
            // grpStep0Input
            // 
            grpStep0Input.Controls.Add(lblStep0Input);
            grpStep0Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep0Input.Location = new Point(24, 86);
            grpStep0Input.Name = "grpStep0Input";
            grpStep0Input.Size = new Size(720, 210);
            grpStep0Input.TabIndex = 1;
            grpStep0Input.TabStop = false;
            grpStep0Input.Text = "Input";
            // 
            // lblStep0Input
            // 
            lblStep0Input.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            lblStep0Input.ForeColor = Color.FromArgb(55, 55, 55);
            lblStep0Input.Location = new Point(18, 32);
            lblStep0Input.Name = "lblStep0Input";
            lblStep0Input.Size = new Size(680, 150);
            lblStep0Input.TabIndex = 0;
            lblStep0Input.Text = "This wizard asks for the same information as normal mode, but in a fixed order. You can still edit the normal mode fields after closing it.\r\n\r\nThe expected inputs are: project folder, sample image folder, label folder, and mask folder.";
            // 
            // grpStep0Output
            // 
            grpStep0Output.Controls.Add(lblStep0Output);
            grpStep0Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep0Output.Location = new Point(24, 320);
            grpStep0Output.Name = "grpStep0Output";
            grpStep0Output.Size = new Size(720, 210);
            grpStep0Output.TabIndex = 2;
            grpStep0Output.TabStop = false;
            grpStep0Output.Text = "Output";
            // 
            // lblStep0Output
            // 
            lblStep0Output.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            lblStep0Output.ForeColor = Color.FromArgb(55, 55, 55);
            lblStep0Output.Location = new Point(18, 32);
            lblStep0Output.Name = "lblStep0Output";
            lblStep0Output.Size = new Size(680, 150);
            lblStep0Output.TabIndex = 0;
            lblStep0Output.Text = "The wizard will output a mapped sample table and annotated combined images. Scan/combine steps are now awaited, so the wizard reports completion only after the action really finishes.";
            // 
            // pnlStep1
            // 
            pnlStep1.Controls.Add(grpStep1Output);
            pnlStep1.Controls.Add(grpStep1Input);
            pnlStep1.Controls.Add(lblStep1Title);
            pnlStep1.Location = new Point(0, 0);
            pnlStep1.Name = "pnlStep1";
            pnlStep1.Size = new Size(772, 618);
            pnlStep1.TabIndex = 1;
            // 
            // lblStep1Title
            // 
            lblStep1Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep1Title.Location = new Point(24, 22);
            lblStep1Title.Name = "lblStep1Title";
            lblStep1Title.Size = new Size(710, 40);
            lblStep1Title.TabIndex = 0;
            lblStep1Title.Text = "Step 1 - Project folder";
            // 
            // grpStep1Input
            // 
            grpStep1Input.Controls.Add(lblStep1ProjectFolder);
            grpStep1Input.Controls.Add(txtStep1ProjectFolder);
            grpStep1Input.Controls.Add(btnStep1BrowseProject);
            grpStep1Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep1Input.Location = new Point(24, 86);
            grpStep1Input.Name = "grpStep1Input";
            grpStep1Input.Size = new Size(720, 210);
            grpStep1Input.TabIndex = 1;
            grpStep1Input.TabStop = false;
            grpStep1Input.Text = "Input";
            // 
            // lblStep1ProjectFolder
            // 
            lblStep1ProjectFolder.AutoSize = true;
            lblStep1ProjectFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblStep1ProjectFolder.Location = new Point(18, 36);
            lblStep1ProjectFolder.Name = "lblStep1ProjectFolder";
            lblStep1ProjectFolder.Size = new Size(81, 15);
            lblStep1ProjectFolder.TabIndex = 0;
            lblStep1ProjectFolder.Text = "Project folder:";
            // 
            // txtStep1ProjectFolder
            // 
            txtStep1ProjectFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            txtStep1ProjectFolder.Location = new Point(18, 60);
            txtStep1ProjectFolder.Name = "txtStep1ProjectFolder";
            txtStep1ProjectFolder.ReadOnly = true;
            txtStep1ProjectFolder.Size = new Size(560, 23);
            txtStep1ProjectFolder.TabIndex = 1;
            // 
            // btnStep1BrowseProject
            // 
            btnStep1BrowseProject.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep1BrowseProject.Location = new Point(590, 58);
            btnStep1BrowseProject.Name = "btnStep1BrowseProject";
            btnStep1BrowseProject.Size = new Size(110, 28);
            btnStep1BrowseProject.TabIndex = 2;
            btnStep1BrowseProject.Text = "Browse...";
            btnStep1BrowseProject.UseVisualStyleBackColor = true;
            btnStep1BrowseProject.Click += btnStep1BrowseProject_Click;
            // 
            // grpStep1Output
            // 
            grpStep1Output.Controls.Add(txtStep1Output);
            grpStep1Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep1Output.Location = new Point(24, 320);
            grpStep1Output.Name = "grpStep1Output";
            grpStep1Output.Size = new Size(720, 230);
            grpStep1Output.TabIndex = 2;
            grpStep1Output.TabStop = false;
            grpStep1Output.Text = "Output";
            // 
            // txtStep1Output
            // 
            txtStep1Output.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep1Output.Location = new Point(18, 28);
            txtStep1Output.Multiline = true;
            txtStep1Output.Name = "txtStep1Output";
            txtStep1Output.ReadOnly = true;
            txtStep1Output.ScrollBars = ScrollBars.Vertical;
            txtStep1Output.Size = new Size(682, 180);
            txtStep1Output.TabIndex = 0;
            txtStep1Output.Text = "No project folder selected yet.";
            // 
            // pnlStep2
            // 
            pnlStep2.Controls.Add(grpStep2Output);
            pnlStep2.Controls.Add(grpStep2Input);
            pnlStep2.Controls.Add(lblStep2Title);
            pnlStep2.Location = new Point(0, 0);
            pnlStep2.Name = "pnlStep2";
            pnlStep2.Size = new Size(772, 618);
            pnlStep2.TabIndex = 2;
            // 
            // lblStep2Title
            // 
            lblStep2Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep2Title.Location = new Point(24, 22);
            lblStep2Title.Name = "lblStep2Title";
            lblStep2Title.Size = new Size(710, 40);
            lblStep2Title.TabIndex = 0;
            lblStep2Title.Text = "Step 2 - Sample folder";
            // 
            // grpStep2Input
            // 
            grpStep2Input.Controls.Add(lblStep2Candidates);
            grpStep2Input.Controls.Add(btnStep2FindFolders);
            grpStep2Input.Controls.Add(cboStep2SampleFolders);
            grpStep2Input.Controls.Add(btnStep2UseSelected);
            grpStep2Input.Controls.Add(lblStep2Selected);
            grpStep2Input.Controls.Add(txtStep2SelectedFolder);
            grpStep2Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep2Input.Location = new Point(24, 86);
            grpStep2Input.Name = "grpStep2Input";
            grpStep2Input.Size = new Size(720, 230);
            grpStep2Input.TabIndex = 1;
            grpStep2Input.TabStop = false;
            grpStep2Input.Text = "Input";
            // 
            // lblStep2Candidates
            // 
            lblStep2Candidates.AutoSize = true;
            lblStep2Candidates.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblStep2Candidates.Location = new Point(18, 34);
            lblStep2Candidates.Name = "lblStep2Candidates";
            lblStep2Candidates.Size = new Size(143, 15);
            lblStep2Candidates.TabIndex = 0;
            lblStep2Candidates.Text = "Sample folder candidates:";
            // 
            // btnStep2FindFolders
            // 
            btnStep2FindFolders.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep2FindFolders.Location = new Point(18, 58);
            btnStep2FindFolders.Name = "btnStep2FindFolders";
            btnStep2FindFolders.Size = new Size(145, 30);
            btnStep2FindFolders.TabIndex = 1;
            btnStep2FindFolders.Text = "Find folders";
            btnStep2FindFolders.UseVisualStyleBackColor = true;
            btnStep2FindFolders.Click += btnStep2FindFolders_Click;
            // 
            // cboStep2SampleFolders
            // 
            cboStep2SampleFolders.DropDownStyle = ComboBoxStyle.DropDownList;
            cboStep2SampleFolders.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            cboStep2SampleFolders.FormattingEnabled = true;
            cboStep2SampleFolders.Location = new Point(178, 61);
            cboStep2SampleFolders.Name = "cboStep2SampleFolders";
            cboStep2SampleFolders.Size = new Size(400, 23);
            cboStep2SampleFolders.TabIndex = 2;
            // 
            // btnStep2UseSelected
            // 
            btnStep2UseSelected.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep2UseSelected.Location = new Point(590, 58);
            btnStep2UseSelected.Name = "btnStep2UseSelected";
            btnStep2UseSelected.Size = new Size(110, 30);
            btnStep2UseSelected.TabIndex = 3;
            btnStep2UseSelected.Text = "Use selected";
            btnStep2UseSelected.UseVisualStyleBackColor = true;
            btnStep2UseSelected.Click += btnStep2UseSelected_Click;
            // 
            // lblStep2Selected
            // 
            lblStep2Selected.AutoSize = true;
            lblStep2Selected.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblStep2Selected.Location = new Point(18, 115);
            lblStep2Selected.Name = "lblStep2Selected";
            lblStep2Selected.Size = new Size(134, 15);
            lblStep2Selected.TabIndex = 4;
            lblStep2Selected.Text = "Currently selected folder:";
            // 
            // txtStep2SelectedFolder
            // 
            txtStep2SelectedFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            txtStep2SelectedFolder.Location = new Point(18, 140);
            txtStep2SelectedFolder.Multiline = true;
            txtStep2SelectedFolder.Name = "txtStep2SelectedFolder";
            txtStep2SelectedFolder.ReadOnly = true;
            txtStep2SelectedFolder.ScrollBars = ScrollBars.Vertical;
            txtStep2SelectedFolder.Size = new Size(682, 62);
            txtStep2SelectedFolder.TabIndex = 5;
            // 
            // grpStep2Output
            // 
            grpStep2Output.Controls.Add(txtStep2Output);
            grpStep2Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep2Output.Location = new Point(24, 340);
            grpStep2Output.Name = "grpStep2Output";
            grpStep2Output.Size = new Size(720, 210);
            grpStep2Output.TabIndex = 2;
            grpStep2Output.TabStop = false;
            grpStep2Output.Text = "Output";
            // 
            // txtStep2Output
            // 
            txtStep2Output.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep2Output.Location = new Point(18, 28);
            txtStep2Output.Multiline = true;
            txtStep2Output.Name = "txtStep2Output";
            txtStep2Output.ReadOnly = true;
            txtStep2Output.ScrollBars = ScrollBars.Vertical;
            txtStep2Output.Size = new Size(682, 160);
            txtStep2Output.TabIndex = 0;
            txtStep2Output.Text = "Sample folder not selected yet.";
            // 
            // pnlStep3
            // 
            pnlStep3.Controls.Add(grpStep3Output);
            pnlStep3.Controls.Add(grpStep3Input);
            pnlStep3.Controls.Add(lblStep3Title);
            pnlStep3.Location = new Point(0, 0);
            pnlStep3.Name = "pnlStep3";
            pnlStep3.Size = new Size(772, 618);
            pnlStep3.TabIndex = 3;
            // 
            // lblStep3Title
            // 
            lblStep3Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep3Title.Location = new Point(24, 22);
            lblStep3Title.Name = "lblStep3Title";
            lblStep3Title.Size = new Size(710, 40);
            lblStep3Title.TabIndex = 0;
            lblStep3Title.Text = "Step 3 - Labels and masks";
            // 
            // grpStep3Input
            // 
            grpStep3Input.Controls.Add(lblStep3LabelFolder);
            grpStep3Input.Controls.Add(txtStep3LabelFolder);
            grpStep3Input.Controls.Add(btnStep3BrowseLabel);
            grpStep3Input.Controls.Add(lblStep3MaskFolder);
            grpStep3Input.Controls.Add(txtStep3MaskFolder);
            grpStep3Input.Controls.Add(btnStep3BrowseMask);
            grpStep3Input.Controls.Add(btnStep3AutoFill);
            grpStep3Input.Controls.Add(btnStep3Apply);
            grpStep3Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep3Input.Location = new Point(24, 86);
            grpStep3Input.Name = "grpStep3Input";
            grpStep3Input.Size = new Size(720, 250);
            grpStep3Input.TabIndex = 1;
            grpStep3Input.TabStop = false;
            grpStep3Input.Text = "Input";
            // 
            // lblStep3LabelFolder
            // 
            lblStep3LabelFolder.AutoSize = true;
            lblStep3LabelFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblStep3LabelFolder.Location = new Point(18, 34);
            lblStep3LabelFolder.Name = "lblStep3LabelFolder";
            lblStep3LabelFolder.Size = new Size(72, 15);
            lblStep3LabelFolder.TabIndex = 0;
            lblStep3LabelFolder.Text = "Label folder:";
            // 
            // txtStep3LabelFolder
            // 
            txtStep3LabelFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            txtStep3LabelFolder.Location = new Point(18, 58);
            txtStep3LabelFolder.Name = "txtStep3LabelFolder";
            txtStep3LabelFolder.Size = new Size(560, 23);
            txtStep3LabelFolder.TabIndex = 1;
            // 
            // btnStep3BrowseLabel
            // 
            btnStep3BrowseLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep3BrowseLabel.Location = new Point(590, 56);
            btnStep3BrowseLabel.Name = "btnStep3BrowseLabel";
            btnStep3BrowseLabel.Size = new Size(110, 28);
            btnStep3BrowseLabel.TabIndex = 2;
            btnStep3BrowseLabel.Text = "Browse...";
            btnStep3BrowseLabel.UseVisualStyleBackColor = true;
            btnStep3BrowseLabel.Click += btnStep3BrowseLabel_Click;
            // 
            // lblStep3MaskFolder
            // 
            lblStep3MaskFolder.AutoSize = true;
            lblStep3MaskFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblStep3MaskFolder.Location = new Point(18, 98);
            lblStep3MaskFolder.Name = "lblStep3MaskFolder";
            lblStep3MaskFolder.Size = new Size(72, 15);
            lblStep3MaskFolder.TabIndex = 3;
            lblStep3MaskFolder.Text = "Mask folder:";
            // 
            // txtStep3MaskFolder
            // 
            txtStep3MaskFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            txtStep3MaskFolder.Location = new Point(18, 122);
            txtStep3MaskFolder.Name = "txtStep3MaskFolder";
            txtStep3MaskFolder.Size = new Size(560, 23);
            txtStep3MaskFolder.TabIndex = 4;
            // 
            // btnStep3BrowseMask
            // 
            btnStep3BrowseMask.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep3BrowseMask.Location = new Point(590, 120);
            btnStep3BrowseMask.Name = "btnStep3BrowseMask";
            btnStep3BrowseMask.Size = new Size(110, 28);
            btnStep3BrowseMask.TabIndex = 5;
            btnStep3BrowseMask.Text = "Browse...";
            btnStep3BrowseMask.UseVisualStyleBackColor = true;
            btnStep3BrowseMask.Click += btnStep3BrowseMask_Click;
            // 
            // btnStep3AutoFill
            // 
            btnStep3AutoFill.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep3AutoFill.Location = new Point(18, 178);
            btnStep3AutoFill.Name = "btnStep3AutoFill";
            btnStep3AutoFill.Size = new Size(160, 32);
            btnStep3AutoFill.TabIndex = 6;
            btnStep3AutoFill.Text = "Auto-fill folders";
            btnStep3AutoFill.UseVisualStyleBackColor = true;
            btnStep3AutoFill.Click += btnStep3AutoFill_Click;
            // 
            // btnStep3Apply
            // 
            btnStep3Apply.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep3Apply.Location = new Point(194, 178);
            btnStep3Apply.Name = "btnStep3Apply";
            btnStep3Apply.Size = new Size(160, 32);
            btnStep3Apply.TabIndex = 7;
            btnStep3Apply.Text = "Apply to normal mode";
            btnStep3Apply.UseVisualStyleBackColor = true;
            btnStep3Apply.Click += btnStep3Apply_Click;
            // 
            // grpStep3Output
            // 
            grpStep3Output.Controls.Add(txtStep3Output);
            grpStep3Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep3Output.Location = new Point(24, 360);
            grpStep3Output.Name = "grpStep3Output";
            grpStep3Output.Size = new Size(720, 190);
            grpStep3Output.TabIndex = 2;
            grpStep3Output.TabStop = false;
            grpStep3Output.Text = "Output";
            // 
            // txtStep3Output
            // 
            txtStep3Output.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep3Output.Location = new Point(18, 28);
            txtStep3Output.Multiline = true;
            txtStep3Output.Name = "txtStep3Output";
            txtStep3Output.ReadOnly = true;
            txtStep3Output.ScrollBars = ScrollBars.Vertical;
            txtStep3Output.Size = new Size(682, 140);
            txtStep3Output.TabIndex = 0;
            txtStep3Output.Text = "Label and mask folders not applied yet.";
            // 
            // pnlStep4
            // 
            pnlStep4.Controls.Add(grpStep4Output);
            pnlStep4.Controls.Add(grpStep4Input);
            pnlStep4.Controls.Add(lblStep4Title);
            pnlStep4.Location = new Point(0, 0);
            pnlStep4.Name = "pnlStep4";
            pnlStep4.Size = new Size(772, 618);
            pnlStep4.TabIndex = 4;
            // 
            // lblStep4Title
            // 
            lblStep4Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep4Title.Location = new Point(24, 22);
            lblStep4Title.Name = "lblStep4Title";
            lblStep4Title.Size = new Size(710, 40);
            lblStep4Title.TabIndex = 0;
            lblStep4Title.Text = "Step 4 - Scan and map";
            // 
            // grpStep4Input
            // 
            grpStep4Input.Controls.Add(txtStep4InputSummary);
            grpStep4Input.Controls.Add(btnStep4RunScan);
            grpStep4Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep4Input.Location = new Point(24, 86);
            grpStep4Input.Name = "grpStep4Input";
            grpStep4Input.Size = new Size(720, 250);
            grpStep4Input.TabIndex = 1;
            grpStep4Input.TabStop = false;
            grpStep4Input.Text = "Input";
            // 
            // txtStep4InputSummary
            // 
            txtStep4InputSummary.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep4InputSummary.Location = new Point(18, 28);
            txtStep4InputSummary.Multiline = true;
            txtStep4InputSummary.Name = "txtStep4InputSummary";
            txtStep4InputSummary.ReadOnly = true;
            txtStep4InputSummary.ScrollBars = ScrollBars.Vertical;
            txtStep4InputSummary.Size = new Size(682, 160);
            txtStep4InputSummary.TabIndex = 0;
            // 
            // btnStep4RunScan
            // 
            btnStep4RunScan.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep4RunScan.Location = new Point(18, 202);
            btnStep4RunScan.Name = "btnStep4RunScan";
            btnStep4RunScan.Size = new Size(170, 32);
            btnStep4RunScan.TabIndex = 1;
            btnStep4RunScan.Text = "Run scan and map";
            btnStep4RunScan.UseVisualStyleBackColor = true;
            btnStep4RunScan.Click += btnStep4RunScan_Click;
            // 
            // grpStep4Output
            // 
            grpStep4Output.Controls.Add(txtStep4Output);
            grpStep4Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep4Output.Location = new Point(24, 360);
            grpStep4Output.Name = "grpStep4Output";
            grpStep4Output.Size = new Size(720, 190);
            grpStep4Output.TabIndex = 2;
            grpStep4Output.TabStop = false;
            grpStep4Output.Text = "Output";
            // 
            // txtStep4Output
            // 
            txtStep4Output.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep4Output.Location = new Point(18, 28);
            txtStep4Output.Multiline = true;
            txtStep4Output.Name = "txtStep4Output";
            txtStep4Output.ReadOnly = true;
            txtStep4Output.ScrollBars = ScrollBars.Vertical;
            txtStep4Output.Size = new Size(682, 140);
            txtStep4Output.TabIndex = 0;
            txtStep4Output.Text = "Scan not started yet.";
            // 
            // pnlStep5
            // 
            pnlStep5.Controls.Add(grpStep5Output);
            pnlStep5.Controls.Add(grpStep5Input);
            pnlStep5.Controls.Add(lblStep5Title);
            pnlStep5.Location = new Point(0, 0);
            pnlStep5.Name = "pnlStep5";
            pnlStep5.Size = new Size(772, 618);
            pnlStep5.TabIndex = 5;
            // 
            // lblStep5Title
            // 
            lblStep5Title.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStep5Title.Location = new Point(24, 22);
            lblStep5Title.Name = "lblStep5Title";
            lblStep5Title.Size = new Size(710, 40);
            lblStep5Title.TabIndex = 0;
            lblStep5Title.Text = "Step 5 - Create annotated output";
            // 
            // grpStep5Input
            // 
            grpStep5Input.Controls.Add(txtStep5InputSummary);
            grpStep5Input.Controls.Add(btnStep5SelectComplete);
            grpStep5Input.Controls.Add(btnStep5Create);
            grpStep5Input.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep5Input.Location = new Point(24, 86);
            grpStep5Input.Name = "grpStep5Input";
            grpStep5Input.Size = new Size(720, 250);
            grpStep5Input.TabIndex = 1;
            grpStep5Input.TabStop = false;
            grpStep5Input.Text = "Input";
            // 
            // txtStep5InputSummary
            // 
            txtStep5InputSummary.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep5InputSummary.Location = new Point(18, 28);
            txtStep5InputSummary.Multiline = true;
            txtStep5InputSummary.Name = "txtStep5InputSummary";
            txtStep5InputSummary.ReadOnly = true;
            txtStep5InputSummary.ScrollBars = ScrollBars.Vertical;
            txtStep5InputSummary.Size = new Size(682, 145);
            txtStep5InputSummary.TabIndex = 0;
            // 
            // btnStep5SelectComplete
            // 
            btnStep5SelectComplete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep5SelectComplete.Location = new Point(18, 192);
            btnStep5SelectComplete.Name = "btnStep5SelectComplete";
            btnStep5SelectComplete.Size = new Size(170, 32);
            btnStep5SelectComplete.TabIndex = 1;
            btnStep5SelectComplete.Text = "Select complete samples";
            btnStep5SelectComplete.UseVisualStyleBackColor = true;
            btnStep5SelectComplete.Click += btnStep5SelectComplete_Click;
            // 
            // btnStep5Create
            // 
            btnStep5Create.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnStep5Create.Location = new Point(205, 192);
            btnStep5Create.Name = "btnStep5Create";
            btnStep5Create.Size = new Size(190, 32);
            btnStep5Create.TabIndex = 2;
            btnStep5Create.Text = "Create annotated images";
            btnStep5Create.UseVisualStyleBackColor = true;
            btnStep5Create.Click += btnStep5Create_Click;
            // 
            // grpStep5Output
            // 
            grpStep5Output.Controls.Add(txtStep5Output);
            grpStep5Output.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grpStep5Output.Location = new Point(24, 360);
            grpStep5Output.Name = "grpStep5Output";
            grpStep5Output.Size = new Size(720, 190);
            grpStep5Output.TabIndex = 2;
            grpStep5Output.TabStop = false;
            grpStep5Output.Text = "Output";
            // 
            // txtStep5Output
            // 
            txtStep5Output.Font = new Font("Consolas", 9F, FontStyle.Regular);
            txtStep5Output.Location = new Point(18, 28);
            txtStep5Output.Multiline = true;
            txtStep5Output.Name = "txtStep5Output";
            txtStep5Output.ReadOnly = true;
            txtStep5Output.ScrollBars = ScrollBars.Vertical;
            txtStep5Output.Size = new Size(682, 140);
            txtStep5Output.TabIndex = 0;
            txtStep5Output.Text = "No annotated output created yet.";
            // 
            // pnlFooter
            // 
            pnlFooter.BackColor = Color.White;
            pnlFooter.Controls.Add(lblFooterStatus);
            pnlFooter.Controls.Add(btnBack);
            pnlFooter.Controls.Add(btnNext);
            pnlFooter.Controls.Add(btnCancel);
            pnlFooter.Location = new Point(12, 638);
            pnlFooter.Name = "pnlFooter";
            pnlFooter.Size = new Size(1036, 50);
            pnlFooter.TabIndex = 2;
            // 
            // lblFooterStatus
            // 
            lblFooterStatus.AutoSize = true;
            lblFooterStatus.ForeColor = Color.DimGray;
            lblFooterStatus.Location = new Point(6, 17);
            lblFooterStatus.Name = "lblFooterStatus";
            lblFooterStatus.Size = new Size(69, 15);
            lblFooterStatus.TabIndex = 0;
            lblFooterStatus.Text = "Step 1 of 6";
            // 
            // btnBack
            // 
            btnBack.Location = new Point(730, 10);
            btnBack.Name = "btnBack";
            btnBack.Size = new Size(90, 30);
            btnBack.TabIndex = 1;
            btnBack.Text = "< Back";
            btnBack.UseVisualStyleBackColor = true;
            btnBack.Click += btnBack_Click;
            // 
            // btnNext
            // 
            btnNext.Location = new Point(924, 10);
            btnNext.Name = "btnNext";
            btnNext.Size = new Size(90, 30);
            btnNext.TabIndex = 3;
            btnNext.Text = "Next >";
            btnNext.UseVisualStyleBackColor = true;
            btnNext.Click += btnNext_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(827, 10);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(90, 30);
            btnCancel.TabIndex = 2;
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += btnCancel_Click;
            pnlSidebar.ResumeLayout(false);
            pnlContentHost.ResumeLayout(false);
            pnlStep0.ResumeLayout(false);
            grpStep0Input.ResumeLayout(false);
            grpStep0Output.ResumeLayout(false);
            pnlStep1.ResumeLayout(false);
            grpStep1Input.ResumeLayout(false);
            grpStep1Input.PerformLayout();
            grpStep1Output.ResumeLayout(false);
            grpStep1Output.PerformLayout();
            pnlStep2.ResumeLayout(false);
            grpStep2Input.ResumeLayout(false);
            grpStep2Input.PerformLayout();
            grpStep2Output.ResumeLayout(false);
            grpStep2Output.PerformLayout();
            pnlStep3.ResumeLayout(false);
            grpStep3Input.ResumeLayout(false);
            grpStep3Input.PerformLayout();
            grpStep3Output.ResumeLayout(false);
            grpStep3Output.PerformLayout();
            pnlStep4.ResumeLayout(false);
            grpStep4Input.ResumeLayout(false);
            grpStep4Input.PerformLayout();
            grpStep4Output.ResumeLayout(false);
            grpStep4Output.PerformLayout();
            pnlStep5.ResumeLayout(false);
            grpStep5Input.ResumeLayout(false);
            grpStep5Input.PerformLayout();
            grpStep5Output.ResumeLayout(false);
            grpStep5Output.PerformLayout();
            pnlFooter.ResumeLayout(false);
            pnlFooter.PerformLayout();
            ResumeLayout(false);
        }

        private Panel pnlSidebar;
        private Label lblWizardTitle;
        private ListBox lstSteps;
        private Label lblWizardHint;
        private Panel pnlContentHost;
        private Panel pnlStep0;
        private Label lblStep0Title;
        private GroupBox grpStep0Input;
        private Label lblStep0Input;
        private GroupBox grpStep0Output;
        private Label lblStep0Output;
        private Panel pnlStep1;
        private Label lblStep1Title;
        private GroupBox grpStep1Input;
        private Label lblStep1ProjectFolder;
        private TextBox txtStep1ProjectFolder;
        private Button btnStep1BrowseProject;
        private GroupBox grpStep1Output;
        private TextBox txtStep1Output;
        private Panel pnlStep2;
        private Label lblStep2Title;
        private GroupBox grpStep2Input;
        private Label lblStep2Candidates;
        private Button btnStep2FindFolders;
        private ComboBox cboStep2SampleFolders;
        private Button btnStep2UseSelected;
        private Label lblStep2Selected;
        private TextBox txtStep2SelectedFolder;
        private GroupBox grpStep2Output;
        private TextBox txtStep2Output;
        private Panel pnlStep3;
        private Label lblStep3Title;
        private GroupBox grpStep3Input;
        private Label lblStep3LabelFolder;
        private TextBox txtStep3LabelFolder;
        private Button btnStep3BrowseLabel;
        private Label lblStep3MaskFolder;
        private TextBox txtStep3MaskFolder;
        private Button btnStep3BrowseMask;
        private Button btnStep3AutoFill;
        private Button btnStep3Apply;
        private GroupBox grpStep3Output;
        private TextBox txtStep3Output;
        private Panel pnlStep4;
        private Label lblStep4Title;
        private GroupBox grpStep4Input;
        private TextBox txtStep4InputSummary;
        private Button btnStep4RunScan;
        private GroupBox grpStep4Output;
        private TextBox txtStep4Output;
        private Panel pnlStep5;
        private Label lblStep5Title;
        private GroupBox grpStep5Input;
        private TextBox txtStep5InputSummary;
        private Button btnStep5SelectComplete;
        private Button btnStep5Create;
        private GroupBox grpStep5Output;
        private TextBox txtStep5Output;
        private Panel pnlFooter;
        private Label lblFooterStatus;
        private Button btnBack;
        private Button btnNext;
        private Button btnCancel;
    }
}
