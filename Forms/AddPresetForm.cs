using DocumentFormat.OpenXml;
using RFGAN.SampleMapper.Models;
using RFGAN.SampleMapper.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms   // ← FIXED NAMESPACE
{
    public partial class AddPresetForm : Form
    {
        private Bitmap? _originalImage;
        private string? _imagePath;
        private Point? _startPoint;
        private Rectangle? _currentRect;
        private readonly List<Rectangle> _drawnRects = new();
        private SampleType _selectedType;

        public string? CreatedPresetId { get; private set; }

        public AddPresetForm(SampleType initialType = SampleType.RfGanWithTsv)
        {
            InitializeComponent();
            _selectedType = initialType;
            cboSampleType.SelectedIndex = (int)initialType;
            cboSpecialRoiType.Items.Clear();
            cboSpecialRoiType.Items.AddRange(new object[] { "TSV", "ActiveDie", "Exclusion", "Custom" });
            cboSpecialRoiType.SelectedIndex = 0;
            txtSpecialRoiName.Text = "TSV Left Region";
            LoggerHelper.Information("AddPresetForm opened");
        }

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp)|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp",
                Title = "Select reference sample image"
            };

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                _imagePath = ofd.FileName;
                lblPath.Text = _imagePath;

                _originalImage?.Dispose();
                _originalImage = new Bitmap(_imagePath);
                pictureBox.Image = new Bitmap(_originalImage);

                _drawnRects.Clear();
                pictureBox.Invalidate();
            }
        }

        private void PictureBox_MouseDown(object? sender, MouseEventArgs e)
        {
            if (_originalImage == null) return;
            _startPoint = e.Location;
        }

        private void PictureBox_MouseMove(object? sender, MouseEventArgs e)
        {
            if (_startPoint == null || _originalImage == null) return;
            _currentRect = GetDisplayRect(_startPoint.Value, e.Location);
            pictureBox.Invalidate();
        }

        private void PictureBox_MouseUp(object? sender, MouseEventArgs e)
        {
            if (_startPoint == null || _originalImage == null) return;

            var rect = GetDisplayRect(_startPoint.Value, e.Location);
            if (rect.Width > 5 && rect.Height > 5)
                _drawnRects.Add(rect);

            _startPoint = null;
            _currentRect = null;
            pictureBox.Invalidate();
        }

        private void PictureBox_Paint(object? sender, PaintEventArgs e)
        {
            if (_originalImage == null) return;

            for (int i = 0; i < _drawnRects.Count; i++)
            {
                Color color = i == 0 ? Color.Lime : Color.Red;
                string label = i == 0 ? "Outer sample ROI" : $"Special ROI {i}";
                using var pen = new Pen(color, 3);
                e.Graphics.DrawRectangle(pen, _drawnRects[i]);
                using var brush = new SolidBrush(color);
                e.Graphics.DrawString(label, Font, brush, _drawnRects[i].X + 4, Math.Max(2, _drawnRects[i].Y - 18));
            }

            if (_currentRect.HasValue)
            {
                using var dashPen = new Pen(Color.Red, 3) { DashStyle = DashStyle.Dash };
                e.Graphics.DrawRectangle(dashPen, _currentRect.Value);
            }
        }

        private static Rectangle GetDisplayRect(Point start, Point end)
        {
            int x = Math.Min(start.X, end.X);
            int y = Math.Min(start.Y, end.Y);
            int w = Math.Abs(start.X - end.X);
            int h = Math.Abs(start.Y - end.Y);
            return new Rectangle(x, y, w, h);
        }

        private Rectangle DisplayRectToImageRect(Rectangle displayRect)
        {
            if (_originalImage == null)
                return Rectangle.Empty;

            Rectangle imageDisplay = GetZoomedImageDisplayRectangle();
            Rectangle clipped = Rectangle.Intersect(displayRect, imageDisplay);
            if (clipped.Width <= 1 || clipped.Height <= 1)
                return Rectangle.Empty;

            double scaleX = _originalImage.Width / (double)imageDisplay.Width;
            double scaleY = _originalImage.Height / (double)imageDisplay.Height;

            int x = (int)Math.Round((clipped.X - imageDisplay.X) * scaleX);
            int y = (int)Math.Round((clipped.Y - imageDisplay.Y) * scaleY);
            int w = (int)Math.Round(clipped.Width * scaleX);
            int h = (int)Math.Round(clipped.Height * scaleY);

            x = Math.Clamp(x, 0, Math.Max(0, _originalImage.Width - 1));
            y = Math.Clamp(y, 0, Math.Max(0, _originalImage.Height - 1));
            w = Math.Clamp(w, 1, _originalImage.Width - x);
            h = Math.Clamp(h, 1, _originalImage.Height - y);
            return new Rectangle(x, y, w, h);
        }

        private Rectangle GetZoomedImageDisplayRectangle()
        {
            if (_originalImage == null)
                return Rectangle.Empty;

            double scale = Math.Min(pictureBox.ClientSize.Width / (double)_originalImage.Width, pictureBox.ClientSize.Height / (double)_originalImage.Height);
            int drawW = Math.Max(1, (int)Math.Round(_originalImage.Width * scale));
            int drawH = Math.Max(1, (int)Math.Round(_originalImage.Height * scale));
            int x = (pictureBox.ClientSize.Width - drawW) / 2;
            int y = (pictureBox.ClientSize.Height - drawH) / 2;
            return new Rectangle(x, y, drawW, drawH);
        }

        private void BtnClearRectangles_Click(object? sender, EventArgs e)
        {
            if (_drawnRects.Count == 0)
            {
                MessageBox.Show(this, "No rectangles to clear.", "Nothing to do");
                return;
            }

            _drawnRects.Clear();
            _currentRect = null;
            pictureBox.Invalidate();

            LoggerHelper.Information("AddPresetForm: All drawn rectangles cleared");
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (_originalImage == null || string.IsNullOrWhiteSpace(txtPresetName.Text))
            {
                MessageBox.Show(this, "Please select an image and enter a preset name.", "Missing data");
                return;
            }

            if (_drawnRects.Count == 0)
            {
                MessageBox.Show(this, "Please draw at least one rectangle on the image.", "No rectangles");
                return;
            }

            var refRect = _drawnRects[0];
            Rectangle imageRect = DisplayRectToImageRect(refRect);
            if (imageRect.Width <= 1 || imageRect.Height <= 1)
            {
                MessageBox.Show(this, "The drawn rectangle does not overlap the image area. Please draw the preset rectangle on the displayed sample image.", "Invalid rectangle");
                return;
            }

            int referenceRectWidth = Math.Max(1, imageRect.Width);
            int referenceRectHeight = Math.Max(1, imageRect.Height);
            double toleranceFraction = Math.Clamp((double)nudTolerance.Value / 100.0, 0.02, 0.50);

            var geometry = new SampleGeometrySettings
            {
                OuterRoiPixels = imageRect,
                ExpectedWidth = referenceRectWidth,
                ExpectedHeight = referenceRectHeight,
                WidthTolerance = Math.Max(1, (int)Math.Round(referenceRectWidth * toleranceFraction)),
                HeightTolerance = Math.Max(1, (int)Math.Round(referenceRectHeight * toleranceFraction)),
                ExpectedAspectRatio = referenceRectWidth / (double)Math.Max(1, referenceRectHeight),
                Orientation = referenceRectWidth >= referenceRectHeight ? "Horizontal" : "Vertical",
                ReferenceImagePath = _imagePath ?? string.Empty,
                ReferenceImageWidth = _originalImage.Width,
                ReferenceImageHeight = _originalImage.Height
            };

            string specialType = cboSpecialRoiType.SelectedItem?.ToString() ?? "TSV";
            string specialName = string.IsNullOrWhiteSpace(txtSpecialRoiName.Text) ? specialType : txtSpecialRoiName.Text.Trim();
            foreach (Rectangle drawnSpecial in _drawnRects.Skip(1))
            {
                Rectangle specialImageRect = DisplayRectToImageRect(drawnSpecial);
                if (specialImageRect.Width <= 1 || specialImageRect.Height <= 1)
                    continue;

                geometry.SpecialRois.Add(UnifiedPresetGeometryHelper.ConvertAbsoluteSpecialRoiToRelative(
                    imageRect,
                    specialImageRect,
                    specialName,
                    specialType));
            }

            var parameters = SampleDetectionParameters.CreateDefault();
            parameters.ExpectedWidth = geometry.ExpectedWidth;
            parameters.ExpectedHeight = geometry.ExpectedHeight;
            parameters.WidthTolerance = toleranceFraction;
            parameters.HeightTolerance = toleranceFraction;

            var preset = new UnifiedSampleDetectionPreset
            {
                PresetName = txtPresetName.Text.Trim(),
                SampleType = ((SampleType)cboSampleType.SelectedIndex).ToString(),
                Description = "Unified preset with sample geometry, relative special ROI, and default CV calibration settings.",
                Geometry = geometry,
                DetectionParameters = parameters
            };

            UnifiedSampleDetectionPresetStore.SaveCustom(preset);
            PresetManager.InvalidateCache();
            CreatedPresetId = preset.Id;

            MessageBox.Show(this,
                $"Unified preset '{preset.PresetName}' saved successfully!\n" +
                $"Outer ROI: {imageRect.X},{imageRect.Y},{imageRect.Width},{imageRect.Height} px\n" +
                $"Reference size: {geometry.ExpectedWidth} × {geometry.ExpectedHeight} px\n" +
                $"Tolerance: ±{toleranceFraction:P0}\n" +
                $"Special ROIs: {geometry.SpecialRois.Count}\n\n" +
                "The first rectangle is the outer sample ROI. Later rectangles are stored relative to it.",
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _originalImage?.Dispose();
            base.OnFormClosing(e);
        }
    }
}