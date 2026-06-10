namespace RFGAN.SampleMapper.Forms;

partial class MlFallbackTrainingForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblSubtitle;
    private System.Windows.Forms.Panel trainingCard;
    private System.Windows.Forms.Label lblInfo;
    private System.Windows.Forms.Label lblFolder;
    private System.Windows.Forms.TextBox _txtModelFolder;
    private System.Windows.Forms.Button _btnBrowse;
    private System.Windows.Forms.Button _btnTrain;
    private System.Windows.Forms.Button _btnOpen;
    private System.Windows.Forms.Label _status;
    private System.Windows.Forms.ProgressBar _progress;
    private System.Windows.Forms.TextBox _log;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new System.Windows.Forms.Panel();
        lblTitle = new System.Windows.Forms.Label();
        lblSubtitle = new System.Windows.Forms.Label();
        trainingCard = new System.Windows.Forms.Panel();
        lblInfo = new System.Windows.Forms.Label();
        lblFolder = new System.Windows.Forms.Label();
        _txtModelFolder = new System.Windows.Forms.TextBox();
        _btnBrowse = new System.Windows.Forms.Button();
        _btnTrain = new System.Windows.Forms.Button();
        _btnOpen = new System.Windows.Forms.Button();
        _status = new System.Windows.Forms.Label();
        _progress = new System.Windows.Forms.ProgressBar();
        _log = new System.Windows.Forms.TextBox();
        headerPanel.SuspendLayout();
        trainingCard.SuspendLayout();
        SuspendLayout();
        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.FromArgb(11, 18, 32);
        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 78;
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new System.Windows.Forms.Padding(20, 10, 20, 10);
        // lblTitle
        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 18F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        lblTitle.Location = new System.Drawing.Point(20, 10);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "Fallback model training";
        // lblSubtitle
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        lblSubtitle.Location = new System.Drawing.Point(22, 46);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Text = "Experimental: trains a lightweight template/prototype fallback from successful detections and exports training masks.";
        // trainingCard
        trainingCard.BackColor = System.Drawing.Color.FromArgb(31, 41, 55);
        trainingCard.Controls.Add(lblInfo);
        trainingCard.Controls.Add(lblFolder);
        trainingCard.Controls.Add(_txtModelFolder);
        trainingCard.Controls.Add(_btnBrowse);
        trainingCard.Controls.Add(_btnTrain);
        trainingCard.Controls.Add(_btnOpen);
        trainingCard.Controls.Add(_status);
        trainingCard.Dock = System.Windows.Forms.DockStyle.Top;
        trainingCard.Height = 170;
        trainingCard.Name = "trainingCard";
        trainingCard.Padding = new System.Windows.Forms.Padding(18);
        trainingCard.Paint += trainingCard_Paint;
        // lblInfo
        lblInfo.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        lblInfo.Location = new System.Drawing.Point(18, 16);
        lblInfo.Name = "lblInfo";
        lblInfo.Size = new System.Drawing.Size(900, 44);
        lblInfo.Text = "This is a safe bridge toward ML: it exports images/masks and trains a template fallback. For production ML, use manually approved masks and train a U-Net/DeepLab model externally, then import as ONNX later.";
        // lblFolder
        lblFolder.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        lblFolder.Location = new System.Drawing.Point(18, 76);
        lblFolder.Name = "lblFolder";
        lblFolder.Size = new System.Drawing.Size(100, 22);
        lblFolder.Text = "Model folder";
        // _txtModelFolder
        _txtModelFolder.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        _txtModelFolder.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _txtModelFolder.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _txtModelFolder.Location = new System.Drawing.Point(120, 72);
        _txtModelFolder.Name = "_txtModelFolder";
        _txtModelFolder.Size = new System.Drawing.Size(610, 23);
        // _btnBrowse
        _btnBrowse.Location = new System.Drawing.Point(744, 70);
        _btnBrowse.Name = "_btnBrowse";
        _btnBrowse.Size = new System.Drawing.Size(90, 30);
        _btnBrowse.Text = "Browse";
        _btnBrowse.Click += _btnBrowse_Click;
        // _btnTrain
        _btnTrain.Location = new System.Drawing.Point(120, 112);
        _btnTrain.Name = "_btnTrain";
        _btnTrain.Size = new System.Drawing.Size(180, 34);
        _btnTrain.Text = "Train / export dataset";
        _btnTrain.Click += _btnTrain_Click;
        // _btnOpen
        _btnOpen.Location = new System.Drawing.Point(314, 112);
        _btnOpen.Name = "_btnOpen";
        _btnOpen.Size = new System.Drawing.Size(150, 34);
        _btnOpen.Text = "Open model folder";
        _btnOpen.Click += _btnOpen_Click;
        // _status
        _status.ForeColor = System.Drawing.Color.FromArgb(156, 163, 175);
        _status.Location = new System.Drawing.Point(480, 118);
        _status.Name = "_status";
        _status.Size = new System.Drawing.Size(420, 28);
        // _progress
        _progress.Dock = System.Windows.Forms.DockStyle.Top;
        _progress.Height = 10;
        _progress.Name = "_progress";
        _progress.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
        // _log
        _log.BackColor = System.Drawing.Color.FromArgb(10, 15, 25);
        _log.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        _log.Dock = System.Windows.Forms.DockStyle.Fill;
        _log.ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        _log.Multiline = true;
        _log.Name = "_log";
        _log.ReadOnly = true;
        _log.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        // MlFallbackTrainingForm
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        ClientSize = new System.Drawing.Size(980, 700);
        Controls.Add(_log);
        Controls.Add(_progress);
        Controls.Add(trainingCard);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        ForeColor = System.Drawing.Color.FromArgb(229, 231, 235);
        MinimumSize = new System.Drawing.Size(900, 640);
        Name = "MlFallbackTrainingForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "ML Fallback Training";
        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        trainingCard.ResumeLayout(false);
        trainingCard.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }
}
