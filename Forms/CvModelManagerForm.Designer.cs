using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class CvModelManagerForm
{
    private IContainer? components = null;
    private Panel headerPanel;
    private Label lblTitle;
    private Label lblSubtitle;
    private SplitContainer splitMain;
    private GroupBox grpInstalledModels;
    private ListBox lstModels;
    private Label lblActiveModel;
    private Button btnRefresh;
    private Button btnActivateSelected;
    private Button btnRollback;
    private GroupBox grpImport;
    private TextBox txtModelJsonPath;
    private Button btnBrowseModelJson;
    private Button btnValidateModel;
    private Button btnImportModel;
    private TextBox txtPreviewImagePath;
    private Button btnBrowsePreviewImage;
    private ComboBox cboSampleType;
    private Button btnQuickTest;
    private Button btnActivateImported;
    private PictureBox picPreview;
    private TextBox txtLog;
    private Label lblModelJson;
    private Label lblPreviewImage;
    private Label lblSampleType;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _previewBitmap?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new Container();
        headerPanel = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        splitMain = new SplitContainer();
        grpInstalledModels = new GroupBox();
        lstModels = new ListBox();
        lblActiveModel = new Label();
        btnRefresh = new Button();
        btnActivateSelected = new Button();
        btnRollback = new Button();
        grpImport = new GroupBox();
        lblModelJson = new Label();
        txtModelJsonPath = new TextBox();
        btnBrowseModelJson = new Button();
        btnValidateModel = new Button();
        btnImportModel = new Button();
        lblPreviewImage = new Label();
        txtPreviewImagePath = new TextBox();
        btnBrowsePreviewImage = new Button();
        lblSampleType = new Label();
        cboSampleType = new ComboBox();
        btnQuickTest = new Button();
        btnActivateImported = new Button();
        picPreview = new PictureBox();
        txtLog = new TextBox();
        headerPanel.SuspendLayout();
        ((ISupportInitialize)splitMain).BeginInit();
        splitMain.Panel1.SuspendLayout();
        splitMain.Panel2.SuspendLayout();
        splitMain.SuspendLayout();
        grpInstalledModels.SuspendLayout();
        grpImport.SuspendLayout();
        ((ISupportInitialize)picPreview).BeginInit();
        SuspendLayout();
        // 
        // headerPanel
        // 
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Location = new Point(0, 0);
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new Padding(18, 10, 18, 10);
        headerPanel.Size = new Size(1180, 72);
        headerPanel.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
        lblTitle.Location = new Point(18, 8);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(220, 32);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "CV Model Manager";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(21, 45);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(802, 15);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Import a versioned detector JSON, validate schema/parameters, preview on a sample image, then activate it as the project-wide sample detection model.";
        // 
        // splitMain
        // 
        splitMain.Dock = DockStyle.Fill;
        splitMain.Location = new Point(0, 72);
        splitMain.Name = "splitMain";
        // 
        // splitMain.Panel1
        // 
        splitMain.Panel1.Controls.Add(grpInstalledModels);
        // 
        // splitMain.Panel2
        // 
        splitMain.Panel2.Controls.Add(grpImport);
        splitMain.Size = new Size(1180, 668);
        splitMain.SplitterDistance = 370;
        splitMain.TabIndex = 1;
        // 
        // grpInstalledModels
        // 
        grpInstalledModels.Controls.Add(lstModels);
        grpInstalledModels.Controls.Add(lblActiveModel);
        grpInstalledModels.Controls.Add(btnRefresh);
        grpInstalledModels.Controls.Add(btnActivateSelected);
        grpInstalledModels.Controls.Add(btnRollback);
        grpInstalledModels.Dock = DockStyle.Fill;
        grpInstalledModels.Location = new Point(0, 0);
        grpInstalledModels.Name = "grpInstalledModels";
        grpInstalledModels.Padding = new Padding(12);
        grpInstalledModels.Size = new Size(370, 668);
        grpInstalledModels.TabIndex = 0;
        grpInstalledModels.TabStop = false;
        grpInstalledModels.Text = "Installed / active models";
        // 
        // lstModels
        // 
        lstModels.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lstModels.FormattingEnabled = true;
        lstModels.ItemHeight = 15;
        lstModels.Location = new Point(15, 80);
        lstModels.Name = "lstModels";
        lstModels.Size = new Size(340, 514);
        lstModels.TabIndex = 1;
        lstModels.SelectedIndexChanged += LstModels_SelectedIndexChanged;
        // 
        // lblActiveModel
        // 
        lblActiveModel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblActiveModel.AutoSize = false;
        lblActiveModel.Location = new Point(15, 24);
        lblActiveModel.Name = "lblActiveModel";
        lblActiveModel.Size = new Size(340, 44);
        lblActiveModel.TabIndex = 0;
        lblActiveModel.Text = "Active model: loading...";
        // 
        // btnRefresh
        // 
        btnRefresh.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnRefresh.Location = new Point(15, 613);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new Size(92, 32);
        btnRefresh.TabIndex = 2;
        btnRefresh.Text = "Refresh";
        btnRefresh.UseVisualStyleBackColor = true;
        btnRefresh.Click += BtnRefresh_Click;
        // 
        // btnActivateSelected
        // 
        btnActivateSelected.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnActivateSelected.Location = new Point(115, 613);
        btnActivateSelected.Name = "btnActivateSelected";
        btnActivateSelected.Size = new Size(126, 32);
        btnActivateSelected.TabIndex = 3;
        btnActivateSelected.Text = "Activate selected";
        btnActivateSelected.UseVisualStyleBackColor = true;
        btnActivateSelected.Click += BtnActivateSelected_Click;
        // 
        // btnRollback
        // 
        btnRollback.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        btnRollback.Location = new Point(249, 613);
        btnRollback.Name = "btnRollback";
        btnRollback.Size = new Size(106, 32);
        btnRollback.TabIndex = 4;
        btnRollback.Text = "Rollback";
        btnRollback.UseVisualStyleBackColor = true;
        btnRollback.Click += BtnRollback_Click;
        // 
        // grpImport
        // 
        grpImport.Controls.Add(lblModelJson);
        grpImport.Controls.Add(txtModelJsonPath);
        grpImport.Controls.Add(btnBrowseModelJson);
        grpImport.Controls.Add(btnValidateModel);
        grpImport.Controls.Add(btnImportModel);
        grpImport.Controls.Add(lblPreviewImage);
        grpImport.Controls.Add(txtPreviewImagePath);
        grpImport.Controls.Add(btnBrowsePreviewImage);
        grpImport.Controls.Add(lblSampleType);
        grpImport.Controls.Add(cboSampleType);
        grpImport.Controls.Add(btnQuickTest);
        grpImport.Controls.Add(btnActivateImported);
        grpImport.Controls.Add(picPreview);
        grpImport.Controls.Add(txtLog);
        grpImport.Dock = DockStyle.Fill;
        grpImport.Location = new Point(0, 0);
        grpImport.Name = "grpImport";
        grpImport.Padding = new Padding(12);
        grpImport.Size = new Size(806, 668);
        grpImport.TabIndex = 0;
        grpImport.TabStop = false;
        grpImport.Text = "Import, validate, preview, activate";
        // 
        // lblModelJson
        // 
        lblModelJson.AutoSize = true;
        lblModelJson.Location = new Point(15, 28);
        lblModelJson.Name = "lblModelJson";
        lblModelJson.Size = new Size(99, 15);
        lblModelJson.TabIndex = 0;
        lblModelJson.Text = "Model JSON file";
        // 
        // txtModelJsonPath
        // 
        txtModelJsonPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtModelJsonPath.Location = new Point(15, 48);
        txtModelJsonPath.Name = "txtModelJsonPath";
        txtModelJsonPath.Size = new Size(614, 23);
        txtModelJsonPath.TabIndex = 1;
        // 
        // btnBrowseModelJson
        // 
        btnBrowseModelJson.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBrowseModelJson.Location = new Point(640, 46);
        btnBrowseModelJson.Name = "btnBrowseModelJson";
        btnBrowseModelJson.Size = new Size(145, 27);
        btnBrowseModelJson.TabIndex = 2;
        btnBrowseModelJson.Text = "Browse model JSON";
        btnBrowseModelJson.UseVisualStyleBackColor = true;
        btnBrowseModelJson.Click += BtnBrowseModelJson_Click;
        // 
        // btnValidateModel
        // 
        btnValidateModel.Location = new Point(15, 82);
        btnValidateModel.Name = "btnValidateModel";
        btnValidateModel.Size = new Size(118, 30);
        btnValidateModel.TabIndex = 3;
        btnValidateModel.Text = "Validate";
        btnValidateModel.UseVisualStyleBackColor = true;
        btnValidateModel.Click += BtnValidateModel_Click;
        // 
        // btnImportModel
        // 
        btnImportModel.Location = new Point(143, 82);
        btnImportModel.Name = "btnImportModel";
        btnImportModel.Size = new Size(118, 30);
        btnImportModel.TabIndex = 4;
        btnImportModel.Text = "Import";
        btnImportModel.UseVisualStyleBackColor = true;
        btnImportModel.Click += BtnImportModel_Click;
        // 
        // lblPreviewImage
        // 
        lblPreviewImage.AutoSize = true;
        lblPreviewImage.Location = new Point(15, 126);
        lblPreviewImage.Name = "lblPreviewImage";
        lblPreviewImage.Size = new Size(122, 15);
        lblPreviewImage.TabIndex = 5;
        lblPreviewImage.Text = "Quick-test image";
        // 
        // txtPreviewImagePath
        // 
        txtPreviewImagePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtPreviewImagePath.Location = new Point(15, 146);
        txtPreviewImagePath.Name = "txtPreviewImagePath";
        txtPreviewImagePath.Size = new Size(614, 23);
        txtPreviewImagePath.TabIndex = 6;
        // 
        // btnBrowsePreviewImage
        // 
        btnBrowsePreviewImage.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBrowsePreviewImage.Location = new Point(640, 144);
        btnBrowsePreviewImage.Name = "btnBrowsePreviewImage";
        btnBrowsePreviewImage.Size = new Size(145, 27);
        btnBrowsePreviewImage.TabIndex = 7;
        btnBrowsePreviewImage.Text = "Browse image";
        btnBrowsePreviewImage.UseVisualStyleBackColor = true;
        btnBrowsePreviewImage.Click += BtnBrowsePreviewImage_Click;
        // 
        // lblSampleType
        // 
        lblSampleType.AutoSize = true;
        lblSampleType.Location = new Point(15, 184);
        lblSampleType.Name = "lblSampleType";
        lblSampleType.Size = new Size(75, 15);
        lblSampleType.TabIndex = 8;
        lblSampleType.Text = "Sample type";
        // 
        // cboSampleType
        // 
        cboSampleType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSampleType.FormattingEnabled = true;
        cboSampleType.Location = new Point(96, 181);
        cboSampleType.Name = "cboSampleType";
        cboSampleType.Size = new Size(180, 23);
        cboSampleType.TabIndex = 9;
        // 
        // btnQuickTest
        // 
        btnQuickTest.Location = new Point(290, 176);
        btnQuickTest.Name = "btnQuickTest";
        btnQuickTest.Size = new Size(118, 32);
        btnQuickTest.TabIndex = 10;
        btnQuickTest.Text = "Quick test";
        btnQuickTest.UseVisualStyleBackColor = true;
        btnQuickTest.Click += BtnQuickTest_Click;
        // 
        // btnActivateImported
        // 
        btnActivateImported.Location = new Point(418, 176);
        btnActivateImported.Name = "btnActivateImported";
        btnActivateImported.Size = new Size(148, 32);
        btnActivateImported.TabIndex = 11;
        btnActivateImported.Text = "Activate imported";
        btnActivateImported.UseVisualStyleBackColor = true;
        btnActivateImported.Click += BtnActivateImported_Click;
        // 
        // picPreview
        // 
        picPreview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        picPreview.BorderStyle = BorderStyle.FixedSingle;
        picPreview.Location = new Point(15, 224);
        picPreview.Name = "picPreview";
        picPreview.Size = new Size(474, 426);
        picPreview.SizeMode = PictureBoxSizeMode.Zoom;
        picPreview.TabIndex = 12;
        picPreview.TabStop = false;
        // 
        // txtLog
        // 
        txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
        txtLog.Location = new Point(501, 224);
        txtLog.Multiline = true;
        txtLog.Name = "txtLog";
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.Size = new Size(284, 426);
        txtLog.TabIndex = 13;
        // 
        // CvModelManagerForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1180, 740);
        Controls.Add(splitMain);
        Controls.Add(headerPanel);
        Font = new Font("Segoe UI", 9F);
        MinimumSize = new Size(1000, 640);
        Name = "CvModelManagerForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "CV Model Manager";
        Load += CvModelManagerForm_Load;
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        splitMain.Panel1.ResumeLayout(false);
        splitMain.Panel2.ResumeLayout(false);
        ((ISupportInitialize)splitMain).EndInit();
        splitMain.ResumeLayout(false);
        grpInstalledModels.ResumeLayout(false);
        grpImport.ResumeLayout(false);
        grpImport.PerformLayout();
        ((ISupportInitialize)picPreview).EndInit();
        ResumeLayout(false);
    }
}
