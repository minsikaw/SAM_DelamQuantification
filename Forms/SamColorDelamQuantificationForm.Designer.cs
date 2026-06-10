namespace RFGAN.SampleMapper.Forms;

partial class SamColorDelamQuantificationForm
{
    private System.ComponentModel.IContainer components = null;

    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Panel workflowPanel;
    private RFGAN.SampleMapper.Forms.WorkflowStepBar workflowStepBar;
    private System.Windows.Forms.Label lblWorkflowInstruction;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblSubtitle;
    private System.Windows.Forms.Panel _viewerScroll;
    private System.Windows.Forms.PictureBox _picture;
    private System.Windows.Forms.Panel _side;
    private System.Windows.Forms.Label lblSectionView;
    private System.Windows.Forms.Label lblZoom;
    private System.Windows.Forms.TrackBar _zoom;
    private System.Windows.Forms.Label lblSectionRoi;
    private System.Windows.Forms.RadioButton _rbFull;
    private System.Windows.Forms.RadioButton _rbDetected;
    private System.Windows.Forms.RadioButton _rbManual;
    private System.Windows.Forms.RadioButton _rbIntersect;
    private System.Windows.Forms.RadioButton _rbTsv;
    private System.Windows.Forms.RadioButton _rbTsvIntersect;
    private System.Windows.Forms.Label lblManualShape;
    private System.Windows.Forms.ComboBox _cboManualShape;
    private System.Windows.Forms.Button _btnClearRoi;
    private System.Windows.Forms.Button _btnFinishPolygon;
    private System.Windows.Forms.Label lblSectionColor;
    private System.Windows.Forms.Button _btnPickColor;
    private System.Windows.Forms.Panel _pickedColorPanel;
    private System.Windows.Forms.Label lblSectionTolerance;
    private System.Windows.Forms.Label _lblHue;
    private System.Windows.Forms.TrackBar _hue;
    private System.Windows.Forms.Label _lblSat;
    private System.Windows.Forms.TrackBar _sat;
    private System.Windows.Forms.Label _lblVal;
    private System.Windows.Forms.TrackBar _val;
    private System.Windows.Forms.Label _lblMinVal;
    private System.Windows.Forms.TrackBar _minVal;
    private System.Windows.Forms.Label _lblMinBlob;
    private System.Windows.Forms.TrackBar _minBlob;
    private System.Windows.Forms.CheckBox _chkRemoveSmall;
    private System.Windows.Forms.Label lblSectionRun;
    private System.Windows.Forms.Button _btnRun;
    private System.Windows.Forms.Button _btnSaveToCards;
    private System.Windows.Forms.Button _btnOpenOutput;
    private System.Windows.Forms.Label _lblResult;
    private System.Windows.Forms.Label _lblStatus;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new System.Windows.Forms.Panel();
        workflowPanel = new System.Windows.Forms.Panel();
        workflowStepBar = new RFGAN.SampleMapper.Forms.WorkflowStepBar();
        lblWorkflowInstruction = new System.Windows.Forms.Label();
        lblTitle = new System.Windows.Forms.Label();
        lblSubtitle = new System.Windows.Forms.Label();
        _viewerScroll = new System.Windows.Forms.Panel();
        _picture = new System.Windows.Forms.PictureBox();
        _side = new System.Windows.Forms.Panel();
        lblSectionView = new System.Windows.Forms.Label();
        lblZoom = new System.Windows.Forms.Label();
        _zoom = new System.Windows.Forms.TrackBar();
        lblSectionRoi = new System.Windows.Forms.Label();
        _rbFull = new System.Windows.Forms.RadioButton();
        _rbDetected = new System.Windows.Forms.RadioButton();
        _rbManual = new System.Windows.Forms.RadioButton();
        _rbIntersect = new System.Windows.Forms.RadioButton();
        _rbTsv = new System.Windows.Forms.RadioButton();
        _rbTsvIntersect = new System.Windows.Forms.RadioButton();
        lblManualShape = new System.Windows.Forms.Label();
        _cboManualShape = new System.Windows.Forms.ComboBox();
        _btnClearRoi = new System.Windows.Forms.Button();
        _btnFinishPolygon = new System.Windows.Forms.Button();
        lblSectionColor = new System.Windows.Forms.Label();
        _btnPickColor = new System.Windows.Forms.Button();
        _pickedColorPanel = new System.Windows.Forms.Panel();
        lblSectionTolerance = new System.Windows.Forms.Label();
        _lblHue = new System.Windows.Forms.Label();
        _hue = new System.Windows.Forms.TrackBar();
        _lblSat = new System.Windows.Forms.Label();
        _sat = new System.Windows.Forms.TrackBar();
        _lblVal = new System.Windows.Forms.Label();
        _val = new System.Windows.Forms.TrackBar();
        _lblMinVal = new System.Windows.Forms.Label();
        _minVal = new System.Windows.Forms.TrackBar();
        _lblMinBlob = new System.Windows.Forms.Label();
        _minBlob = new System.Windows.Forms.TrackBar();
        _chkRemoveSmall = new System.Windows.Forms.CheckBox();
        lblSectionRun = new System.Windows.Forms.Label();
        _btnRun = new System.Windows.Forms.Button();
        _btnSaveToCards = new System.Windows.Forms.Button();
        _btnOpenOutput = new System.Windows.Forms.Button();
        _lblResult = new System.Windows.Forms.Label();
        _lblStatus = new System.Windows.Forms.Label();
        headerPanel.SuspendLayout();
        workflowPanel.SuspendLayout();
        _viewerScroll.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_picture).BeginInit();
        _side.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_zoom).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_hue).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_sat).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_val).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_minVal).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_minBlob).BeginInit();
        SuspendLayout();
        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.FromArgb(11, 18, 32);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 74;
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new System.Windows.Forms.Padding(18, 8, 18, 8);
        // lblTitle
        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 17F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        lblTitle.Location = new System.Drawing.Point(18, 9);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "Manual color quantification";
        // lblSubtitle
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        lblSubtitle.Location = new System.Drawing.Point(21, 44);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Text = "Sample • image";
        // workflowPanel
        workflowPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        workflowPanel.Dock = System.Windows.Forms.DockStyle.Top;
        workflowPanel.Name = "workflowPanel";
        workflowPanel.Padding = new System.Windows.Forms.Padding(18, 6, 18, 6);
        workflowPanel.Size = new System.Drawing.Size(1400, 78);
        workflowPanel.Controls.Add(workflowStepBar);
        workflowPanel.Controls.Add(lblWorkflowInstruction);
        // workflowStepBar
        workflowStepBar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        workflowStepBar.Location = new System.Drawing.Point(18, 5);
        workflowStepBar.Name = "workflowStepBar";
        workflowStepBar.Size = new System.Drawing.Size(1364, 48);
        // lblWorkflowInstruction
        lblWorkflowInstruction.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right | System.Windows.Forms.AnchorStyles.Bottom;
        lblWorkflowInstruction.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        lblWorkflowInstruction.Location = new System.Drawing.Point(24, 56);
        lblWorkflowInstruction.Name = "lblWorkflowInstruction";
        lblWorkflowInstruction.Size = new System.Drawing.Size(1340, 18);
        lblWorkflowInstruction.Text = "Step 4: choose ROI, pick the defect color, then run quantification.";
        // _viewerScroll
        _viewerScroll.AutoScroll = true;
        _viewerScroll.BackColor = System.Drawing.Color.FromArgb(5, 9, 16);
        _viewerScroll.Controls.Add(_picture);
        _viewerScroll.Dock = System.Windows.Forms.DockStyle.Fill;
        _viewerScroll.Name = "_viewerScroll";
        _viewerScroll.Padding = new System.Windows.Forms.Padding(24);
        // _picture
        _picture.BackColor = System.Drawing.Color.Black;
        _picture.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _picture.Location = new System.Drawing.Point(24, 24);
        _picture.Name = "_picture";
        _picture.Size = new System.Drawing.Size(640, 480);
        _picture.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
        // _side
        _side.AutoScroll = true;
        _side.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
        _side.Controls.Add(lblSectionView);
        _side.Controls.Add(lblZoom);
        _side.Controls.Add(_zoom);
        _side.Controls.Add(lblSectionRoi);
        _side.Controls.Add(_rbFull);
        _side.Controls.Add(_rbDetected);
        _side.Controls.Add(_rbManual);
        _side.Controls.Add(_rbIntersect);
        _side.Controls.Add(_rbTsv);
        _side.Controls.Add(_rbTsvIntersect);
        _side.Controls.Add(lblManualShape);
        _side.Controls.Add(_cboManualShape);
        _side.Controls.Add(_btnClearRoi);
        _side.Controls.Add(_btnFinishPolygon);
        _side.Controls.Add(lblSectionColor);
        _side.Controls.Add(_btnPickColor);
        _side.Controls.Add(_pickedColorPanel);
        _side.Controls.Add(lblSectionTolerance);
        _side.Controls.Add(_lblHue);
        _side.Controls.Add(_hue);
        _side.Controls.Add(_lblSat);
        _side.Controls.Add(_sat);
        _side.Controls.Add(_lblVal);
        _side.Controls.Add(_val);
        _side.Controls.Add(_lblMinVal);
        _side.Controls.Add(_minVal);
        _side.Controls.Add(_lblMinBlob);
        _side.Controls.Add(_minBlob);
        _side.Controls.Add(_chkRemoveSmall);
        _side.Controls.Add(lblSectionRun);
        _side.Controls.Add(_btnRun);
        _side.Controls.Add(_btnSaveToCards);
        _side.Controls.Add(_btnOpenOutput);
        _side.Controls.Add(_lblResult);
        _side.Controls.Add(_lblStatus);
        _side.Dock = System.Windows.Forms.DockStyle.Right;
        _side.Name = "_side";
        _side.Padding = new System.Windows.Forms.Padding(14);
        _side.Width = 370;
        // repeated common styling/local bounds
        ConfigureDesignerLabel(lblSectionView, "1  View", 14, 8, true);
        ConfigureDesignerLabel(lblZoom, "Zoom", 14, 38, false);
        ConfigureDesignerTrack(_zoom, 14, 60);
        ConfigureDesignerLabel(lblSectionRoi, "2  ROI", 14, 112, true);
        ConfigureDesignerRadio(_rbFull, "Full image", 14, 142, true);
        ConfigureDesignerRadio(_rbDetected, "Detected sample area", 14, 176, false);
        ConfigureDesignerRadio(_rbTsv, "Detected TSV area", 14, 210, false);
        ConfigureDesignerRadio(_rbManual, "Manual ROI only", 14, 244, false);
        ConfigureDesignerRadio(_rbIntersect, "Sample ∩ manual ROI", 14, 278, false);
        ConfigureDesignerRadio(_rbTsvIntersect, "TSV ∩ manual ROI", 14, 312, false);
        ConfigureDesignerLabel(lblManualShape, "Manual ROI shape", 14, 350, false);
        ConfigureDesignerCombo(_cboManualShape, 14, 372);
        ConfigureDesignerButton(_btnClearRoi, "Clear manual ROI", 14, 414, false);
        ConfigureDesignerButton(_btnFinishPolygon, "Finish polygon", 14, 456, false);
        ConfigureDesignerLabel(lblSectionColor, "3  Defect color", 14, 506, true);
        ConfigureDesignerButton(_btnPickColor, "Pick defect color from image", 14, 536, false);
        _pickedColorPanel.BackColor = System.Drawing.Color.Transparent;
        _pickedColorPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _pickedColorPanel.Location = new System.Drawing.Point(14, 578);
        _pickedColorPanel.Name = "_pickedColorPanel";
        _pickedColorPanel.Size = new System.Drawing.Size(328, 32);
        ConfigureDesignerLabel(lblSectionTolerance, "4  Color tolerance", 14, 628, true);
        ConfigureDesignerLabel(_lblHue, "Hue tolerance", 14, 658, false);
        ConfigureDesignerTrack(_hue, 14, 680);
        ConfigureDesignerLabel(_lblSat, "Saturation tolerance", 14, 720, false);
        ConfigureDesignerTrack(_sat, 14, 742);
        ConfigureDesignerLabel(_lblVal, "Brightness tolerance", 14, 782, false);
        ConfigureDesignerTrack(_val, 14, 804);
        ConfigureDesignerLabel(_lblMinVal, "Minimum brightness", 14, 844, false);
        ConfigureDesignerTrack(_minVal, 14, 866);
        ConfigureDesignerLabel(_lblMinBlob, "Minimum blob area", 14, 906, false);
        ConfigureDesignerTrack(_minBlob, 14, 928);
        _chkRemoveSmall.BackColor = System.Drawing.Color.Transparent;
        _chkRemoveSmall.Checked = true;
        _chkRemoveSmall.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _chkRemoveSmall.Location = new System.Drawing.Point(14, 970);
        _chkRemoveSmall.Name = "_chkRemoveSmall";
        _chkRemoveSmall.Size = new System.Drawing.Size(328, 30);
        _chkRemoveSmall.Text = "Remove tiny noise blobs";
        ConfigureDesignerLabel(lblSectionRun, "5  Run / save", 14, 1018, true);
        ConfigureDesignerButton(_btnRun, "Run quantification", 14, 1048, true);
        ConfigureDesignerButton(_btnSaveToCards, "Save result + add to cards", 14, 1090, true);
        _btnSaveToCards.Enabled = false;
        ConfigureDesignerButton(_btnOpenOutput, "Open output image", 14, 1132, false);
        _btnOpenOutput.Enabled = false;
        _lblResult.BackColor = System.Drawing.Color.FromArgb(31, 41, 55);
        _lblResult.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _lblResult.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _lblResult.Location = new System.Drawing.Point(14, 1178);
        _lblResult.Name = "_lblResult";
        _lblResult.Padding = new System.Windows.Forms.Padding(8);
        _lblResult.Size = new System.Drawing.Size(328, 120);
        _lblResult.Text = "No quantification yet.";
        _lblStatus.AutoSize = true;
        _lblStatus.BackColor = System.Drawing.Color.Transparent;
        _lblStatus.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _lblStatus.Location = new System.Drawing.Point(14, 1308);
        _lblStatus.MaximumSize = new System.Drawing.Size(328, 0);
        _lblStatus.Name = "_lblStatus";
        _lblStatus.Size = new System.Drawing.Size(0, 15);
        // Form
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        ClientSize = new System.Drawing.Size(1400, 860);
        Controls.Add(_viewerScroll);
        Controls.Add(_side);
        Controls.Add(workflowPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        MinimumSize = new System.Drawing.Size(1180, 760);
        Name = "SamColorDelamQuantificationForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "SAM Color-Based Delamination Quantifier";
        workflowPanel.ResumeLayout(false);
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        _viewerScroll.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_picture).EndInit();
        _side.ResumeLayout(false);
        _side.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_zoom).EndInit();
        ((System.ComponentModel.ISupportInitialize)_hue).EndInit();
        ((System.ComponentModel.ISupportInitialize)_sat).EndInit();
        ((System.ComponentModel.ISupportInitialize)_val).EndInit();
        ((System.ComponentModel.ISupportInitialize)_minVal).EndInit();
        ((System.ComponentModel.ISupportInitialize)_minBlob).EndInit();
        ResumeLayout(false);
    }

    private static void ConfigureDesignerLabel(System.Windows.Forms.Label label, string text, int x, int y, bool section)
    {
        label.BackColor = System.Drawing.Color.Transparent;
        label.ForeColor = section ? System.Drawing.Color.FromArgb(34, 211, 238) : System.Drawing.Color.FromArgb(156, 163, 175);
        label.Font = section
            ? new System.Drawing.Font("Segoe UI Semibold", 10F, System.Drawing.FontStyle.Bold)
            : new System.Drawing.Font("Segoe UI", 9F);
        label.Location = new System.Drawing.Point(x, y);
        label.Name = label.Name.Length == 0 ? text.Replace(" ", "") : label.Name;
        label.Size = new System.Drawing.Size(328, section ? 24 : 20);
        label.Text = text;
    }

    private static void ConfigureDesignerTrack(System.Windows.Forms.TrackBar track, int x, int y)
    {
        track.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        track.BackColor = System.Drawing.Color.FromArgb(17, 24, 39);
        track.Location = new System.Drawing.Point(x, y);
        track.Name = track.Name.Length == 0 ? "trackBar" : track.Name;
        track.Size = new System.Drawing.Size(328, 32);
        track.TickStyle = System.Windows.Forms.TickStyle.None;
    }

    private static void ConfigureDesignerRadio(System.Windows.Forms.RadioButton radio, string text, int x, int y, bool checkedValue)
    {
        radio.BackColor = System.Drawing.Color.Transparent;
        radio.Checked = checkedValue;
        radio.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        radio.Location = new System.Drawing.Point(x, y);
        radio.Name = radio.Name.Length == 0 ? text.Replace(" ", "") : radio.Name;
        radio.Size = new System.Drawing.Size(328, 26);
        radio.Text = text;
        radio.UseVisualStyleBackColor = false;
    }

    private static void ConfigureDesignerCombo(System.Windows.Forms.ComboBox combo, int x, int y)
    {
        combo.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        combo.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        combo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        combo.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        combo.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        combo.Location = new System.Drawing.Point(x, y);
        combo.Name = "_cboManualShape";
        combo.Size = new System.Drawing.Size(328, 23);
    }

    private static void ConfigureDesignerButton(System.Windows.Forms.Button button, string text, int x, int y, bool primary)
    {
        button.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        button.BackColor = primary ? System.Drawing.Color.FromArgb(8, 145, 178) : System.Drawing.Color.FromArgb(39, 52, 71);
        button.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(55, 65, 81);
        button.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
        button.ForeColor = System.Drawing.Color.White;
        button.Location = new System.Drawing.Point(x, y);
        button.Name = text.Replace(" ", "").Replace("+", "").Replace("/", "");
        button.Size = new System.Drawing.Size(328, 34);
        button.Text = text;
        button.UseVisualStyleBackColor = false;
    }
}
