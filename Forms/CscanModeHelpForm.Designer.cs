namespace RFGAN.SampleMapper.Forms;

partial class CscanModeHelpForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.RichTextBox rtb;
    private System.Windows.Forms.Button btnClose;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        lblTitle = new System.Windows.Forms.Label();
        rtb = new System.Windows.Forms.RichTextBox();
        btnClose = new System.Windows.Forms.Button();
        SuspendLayout();
        // lblTitle
        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.DarkBlue;
        lblTitle.Location = new System.Drawing.Point(20, 15);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new System.Drawing.Size(280, 25);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "C-scan Mode Guide – SAM ZGT Parser";
        // rtb
        rtb.BackColor = System.Drawing.Color.White;
        rtb.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        rtb.Font = new System.Drawing.Font("Segoe UI", 10.25F);
        rtb.Location = new System.Drawing.Point(20, 55);
        rtb.Name = "rtb";
        rtb.ReadOnly = true;
        rtb.Size = new System.Drawing.Size(630, 430);
        rtb.TabIndex = 1;
        rtb.Rtf = @"{\rtf1\ansi\deff0
{\fonttbl{\f0\fnil\fcharset0 Segoe UI;}{\f1\fnil\fcharset0 Calibri;}}
\pard\sa180\slleading0\fs24\b\fs28 C-scan Mode Guide – SAM \par
\pard\sa120\fs22

\b Gate Modes (when Gate Start / Gate Length is applied)\par
These are the most commonly used modes in package failure analysis. They only evaluate the signal \b inside the defined gate.\par

\pard\sa60\b GateAbsPeak  \b0 (Most Recommended / Default)\par
\tab • Absolute peak amplitude inside the gate.\par
\tab • Best overall choice for detecting delaminations, voids, cracks, and die-attach defects.\par
\tab • Provides excellent contrast and is the standard mode for most FA investigations.\par

\pard\sa60\b GatePeakToPeak  \b0 \par
\tab • Peak-to-peak amplitude (max – min) within the gate.\par
\tab • Useful when both positive and negative reflections are present (multiple interfaces).\par

\pard\sa60\b GateRms  \b0 \par
\tab • Root-Mean-Square energy in the gate.\par
\tab • Good for detecting distributed/diffuse damage, attenuation, or material degradation.\par

\pard\sa60\b GateMeanAbs  \b0 \par
\tab • Average of absolute amplitudes in the gate.\par
\tab • Smoother than peak-based modes; useful for overall reflectivity assessment.\par

\pard\sa60\b GateSignedPeak  \b0 \par
\tab • Signed value of the strongest peak (preserves polarity).\par
\tab • Important when reflection polarity matters for defect classification.\par

\pard\sa60\b GatePeakIndex  \b0 \par
\tab • Sample index (time position) of the strongest peak inside the gate.\par
\tab • Advanced mode for time-of-flight analysis within a specific depth range.\par

\pard\sa180\b Full-Trace Modes (ignore gate settings)\par
These modes process the entire A-scan trace.\par

\pard\sa60\b AbsPeak, PeakToPeak, Rms, MeanAbs  \b0 \par
\tab • Same calculations as their Gate counterparts, but applied to the complete waveform.\par

\pard\sa180\b RuntimeMap  \b0 (Special Mode)\par
\tab • Time-of-flight / runtime map (first significant echo arrival time).\par
\tab • Excellent for thickness measurement, surface profiling, and detecting early/late reflections.\par
\tab • Independent of signal amplitude.\par

\pard\sa240\cf2\fs24 Tip for Failure Analysis Engineers:\par
\cf0 → For most delamination and defect investigations, \b start with GateAbsPeak\b0.\par
It usually provides the best contrast and is the most reliable mode for package FA at Infineon.
}";
        // btnClose
        btnClose.DialogResult = System.Windows.Forms.DialogResult.OK;
        btnClose.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
        btnClose.Location = new System.Drawing.Point(550, 500);
        btnClose.Name = "btnClose";
        btnClose.Size = new System.Drawing.Size(100, 35);
        btnClose.TabIndex = 2;
        btnClose.Text = "Close";
        // CscanModeHelpForm
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        BackColor = System.Drawing.Color.White;
        ClientSize = new System.Drawing.Size(680, 580);
        Controls.Add(lblTitle);
        Controls.Add(rtb);
        Controls.Add(btnClose);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "CscanModeHelpForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "C-scan Mode Guide – Ultrasonic Failure Analysis";
        ResumeLayout(false);
        PerformLayout();
    }
}
