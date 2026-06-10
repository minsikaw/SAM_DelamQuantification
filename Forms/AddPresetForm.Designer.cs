namespace RFGAN.SampleMapper.Forms
{
    partial class AddPresetForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            btnBrowse = new Button();
            lblPath = new Label();
            pictureBox = new PictureBox();
            lblPresetName = new Label();
            txtPresetName = new TextBox();
            lblSampleType = new Label();
            cboSampleType = new ComboBox();
            btnSave = new Button();
            btnClearRectangles = new Button();
            lblInstructions = new Label();
            lblTolerance = new Label();
            nudTolerance = new NumericUpDown();
            lblSpecialRoiType = new Label();
            cboSpecialRoiType = new ComboBox();
            lblSpecialRoiName = new Label();
            txtSpecialRoiName = new TextBox();
            ((System.ComponentModel.ISupportInitialize)pictureBox).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudTolerance).BeginInit();
            SuspendLayout();
            // 
            // btnBrowse
            // 
            btnBrowse.Location = new Point(12, 12);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(120, 30);
            btnBrowse.TabIndex = 1;
            btnBrowse.Text = "Browse Image...";
            btnBrowse.Click += BtnBrowse_Click;
            // 
            // lblPath
            // 
            lblPath.AutoSize = true;
            lblPath.Location = new Point(140, 19);
            lblPath.Name = "lblPath";
            lblPath.Size = new Size(105, 15);
            lblPath.TabIndex = 2;
            lblPath.Text = "No image selected";
            // 
            // pictureBox
            // 
            pictureBox.BackColor = Color.Black;
            pictureBox.BorderStyle = BorderStyle.FixedSingle;
            pictureBox.Location = new Point(12, 84);
            pictureBox.Name = "pictureBox";
            pictureBox.Size = new Size(860, 480);
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox.TabIndex = 3;
            pictureBox.TabStop = false;
            pictureBox.Paint += PictureBox_Paint;
            pictureBox.MouseDown += PictureBox_MouseDown;
            pictureBox.MouseMove += PictureBox_MouseMove;
            pictureBox.MouseUp += PictureBox_MouseUp;
            // 
            // lblPresetName
            // 
            lblPresetName.AutoSize = true;
            lblPresetName.Location = new Point(12, 584);
            lblPresetName.Name = "lblPresetName";
            lblPresetName.Size = new Size(77, 15);
            lblPresetName.TabIndex = 4;
            lblPresetName.Text = "Preset Name:";
            // 
            // txtPresetName
            // 
            txtPresetName.Location = new Point(110, 581);
            txtPresetName.Name = "txtPresetName";
            txtPresetName.Size = new Size(300, 23);
            txtPresetName.TabIndex = 5;
            // 
            // lblSampleType
            // 
            lblSampleType.AutoSize = true;
            lblSampleType.Location = new Point(430, 584);
            lblSampleType.Name = "lblSampleType";
            lblSampleType.Size = new Size(77, 15);
            lblSampleType.TabIndex = 6;
            lblSampleType.Text = "Sample Type:";
            // 
            // cboSampleType
            // 
            cboSampleType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSampleType.Items.AddRange(new object[] { "Generic SAM", "RFGaN (with TSV)" });
            cboSampleType.Location = new Point(520, 581);
            cboSampleType.Name = "cboSampleType";
            cboSampleType.Size = new Size(180, 23);
            cboSampleType.TabIndex = 7;
            // 
            // lblTolerance
            // 
            lblTolerance.AutoSize = true;
            lblTolerance.Location = new Point(12, 625);
            lblTolerance.Name = "lblTolerance";
            lblTolerance.Size = new Size(133, 15);
            lblTolerance.TabIndex = 10;
            lblTolerance.Text = "Geometry tolerance (%):";
            // 
            // nudTolerance
            // 
            nudTolerance.DecimalPlaces = 1;
            nudTolerance.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            nudTolerance.Location = new Point(160, 622);
            nudTolerance.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
            nudTolerance.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
            nudTolerance.Name = "nudTolerance";
            nudTolerance.Size = new Size(90, 23);
            nudTolerance.TabIndex = 11;
            nudTolerance.Value = new decimal(new int[] { 10, 0, 0, 0 });
            // 
            // lblSpecialRoiType
            // 
            lblSpecialRoiType.AutoSize = true;
            lblSpecialRoiType.Location = new Point(270, 625);
            lblSpecialRoiType.Name = "lblSpecialRoiType";
            lblSpecialRoiType.Size = new Size(96, 15);
            lblSpecialRoiType.TabIndex = 12;
            lblSpecialRoiType.Text = "Special ROI type:";
            // 
            // cboSpecialRoiType
            // 
            cboSpecialRoiType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSpecialRoiType.Location = new Point(372, 622);
            cboSpecialRoiType.Name = "cboSpecialRoiType";
            cboSpecialRoiType.Size = new Size(120, 23);
            cboSpecialRoiType.TabIndex = 13;
            // 
            // lblSpecialRoiName
            // 
            lblSpecialRoiName.AutoSize = true;
            lblSpecialRoiName.Location = new Point(510, 625);
            lblSpecialRoiName.Name = "lblSpecialRoiName";
            lblSpecialRoiName.Size = new Size(98, 15);
            lblSpecialRoiName.TabIndex = 14;
            lblSpecialRoiName.Text = "Special ROI name:";
            // 
            // txtSpecialRoiName
            // 
            txtSpecialRoiName.Location = new Point(615, 622);
            txtSpecialRoiName.Name = "txtSpecialRoiName";
            txtSpecialRoiName.Size = new Size(255, 23);
            txtSpecialRoiName.TabIndex = 15;
            // 
            // btnSave
            // 
            btnSave.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSave.Location = new Point(730, 662);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(140, 35);
            btnSave.TabIndex = 8;
            btnSave.Text = "Save Unified Preset";
            btnSave.Click += BtnSave_Click;
            // 
            // btnClearRectangles
            // 
            btnClearRectangles.Location = new Point(730, 14);
            btnClearRectangles.Name = "btnClearRectangles";
            btnClearRectangles.Size = new Size(140, 35);
            btnClearRectangles.TabIndex = 9;
            btnClearRectangles.Text = "Clear Rectangles";
            btnClearRectangles.Click += BtnClearRectangles_Click;
            // 
            // lblInstructions
            // 
            lblInstructions.AutoSize = true;
            lblInstructions.Location = new Point(12, 54);
            lblInstructions.Name = "lblInstructions";
            lblInstructions.Size = new Size(738, 15);
            lblInstructions.TabIndex = 0;
            lblInstructions.Text = "Draw first rectangle as OUTER sample ROI. Draw second/later rectangles as named special ROI(s), e.g. TSV.";
            // 
            // AddPresetForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(921, 744);
            Controls.Add(lblTolerance);
            Controls.Add(nudTolerance);
            Controls.Add(lblSpecialRoiType);
            Controls.Add(cboSpecialRoiType);
            Controls.Add(lblSpecialRoiName);
            Controls.Add(txtSpecialRoiName);
            Controls.Add(lblInstructions);
            Controls.Add(btnBrowse);
            Controls.Add(lblPath);
            Controls.Add(pictureBox);
            Controls.Add(lblPresetName);
            Controls.Add(txtPresetName);
            Controls.Add(lblSampleType);
            Controls.Add(cboSampleType);
            Controls.Add(btnSave);
            Controls.Add(btnClearRectangles);
            MinimumSize = new Size(900, 650);
            Name = "AddPresetForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Add Unified Sample Detection Preset";
            ((System.ComponentModel.ISupportInitialize)pictureBox).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudTolerance).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblPath;
        private System.Windows.Forms.PictureBox pictureBox;
        private System.Windows.Forms.Label lblPresetName;
        private System.Windows.Forms.TextBox txtPresetName;
        private System.Windows.Forms.Label lblSampleType;
        private System.Windows.Forms.ComboBox cboSampleType;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnClearRectangles;   // ← NEW
        private System.Windows.Forms.Label lblInstructions;
        private System.Windows.Forms.Label lblTolerance;
        private System.Windows.Forms.NumericUpDown nudTolerance;
        private System.Windows.Forms.Label lblSpecialRoiType;
        private System.Windows.Forms.ComboBox cboSpecialRoiType;
        private System.Windows.Forms.Label lblSpecialRoiName;
        private System.Windows.Forms.TextBox txtSpecialRoiName;
    }
}