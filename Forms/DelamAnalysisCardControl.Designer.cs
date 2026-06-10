using System.Drawing;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

partial class DelamAnalysisCardControl
{
    private Label lblPosition;
    private Label lblStatus;
    private Label lblMethod;
    private Label lblWhole;
    private Label lblTsv;
    private Label lblDecision;
    private Button btnManualPass;
    private Button btnManualFail;
    private Button btnClearManual;

    private void InitializeComponent()
    {
        lblPosition = new Label();
        lblStatus = new Label();
        lblMethod = new Label();
        lblWhole = new Label();
        lblTsv = new Label();
        lblDecision = new Label();
        btnManualPass = new Button();
        btnManualFail = new Button();
        btnClearManual = new Button();
        SuspendLayout();

        BackColor = Color.FromArgb(31, 41, 55);
        BorderStyle = BorderStyle.FixedSingle;
        Margin = new Padding(8);
        Size = new Size(245, 200);

        lblPosition.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
        lblPosition.ForeColor = Color.White;
        lblPosition.Location = new Point(12, 10);
        lblPosition.Size = new Size(220, 24);

        lblStatus.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        lblStatus.ForeColor = Color.White;
        lblStatus.Location = new Point(12, 38);
        lblStatus.Size = new Size(220, 22);

        lblMethod.ForeColor = Color.FromArgb(203, 213, 225);
        lblMethod.Location = new Point(12, 64);
        lblMethod.Size = new Size(220, 20);

        lblWhole.ForeColor = Color.FromArgb(229, 231, 235);
        lblWhole.Location = new Point(12, 88);
        lblWhole.Size = new Size(220, 20);

        lblTsv.ForeColor = Color.FromArgb(229, 231, 235);
        lblTsv.Location = new Point(12, 112);
        lblTsv.Size = new Size(220, 20);

        lblDecision.ForeColor = Color.FromArgb(229, 231, 235);
        lblDecision.Location = new Point(12, 136);
        lblDecision.Size = new Size(220, 20);

        btnManualPass.Location = new Point(12, 164);
        btnManualPass.Size = new Size(64, 26);
        btnManualPass.Text = "Pass";
        btnManualPass.UseVisualStyleBackColor = true;

        btnManualFail.Location = new Point(84, 164);
        btnManualFail.Size = new Size(64, 26);
        btnManualFail.Text = "Fail";
        btnManualFail.UseVisualStyleBackColor = true;

        btnClearManual.Location = new Point(156, 164);
        btnClearManual.Size = new Size(76, 26);
        btnClearManual.Text = "Clear";
        btnClearManual.UseVisualStyleBackColor = true;

        Controls.Add(lblPosition);
        Controls.Add(lblStatus);
        Controls.Add(lblMethod);
        Controls.Add(lblWhole);
        Controls.Add(lblTsv);
        Controls.Add(lblDecision);
        Controls.Add(btnManualPass);
        Controls.Add(btnManualFail);
        Controls.Add(btnClearManual);

        ResumeLayout(false);
    }
}
