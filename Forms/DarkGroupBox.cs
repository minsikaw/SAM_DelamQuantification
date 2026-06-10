using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RFGAN.SampleMapper.Forms;

/// <summary>
/// A designer-friendly replacement for the default WinForms GroupBox.
/// The standard GroupBox draws a bright Windows-themed border that looks out
/// of place in the dark scientific UI. This class keeps the same container
/// behavior, but paints a flat dark card with a subtle border and title.
/// </summary>
public sealed class DarkGroupBox : GroupBox
{
    public Color BorderColor { get; set; } = Color.FromArgb(55, 65, 81);
    public Color TitleColor { get; set; } = Color.FromArgb(229, 231, 235);
    public Color AccentColor { get; set; } = Color.FromArgb(34, 211, 238);
    public Color CardColor { get; set; } = Color.FromArgb(31, 41, 55);
    public bool ShowAccentLine { get; set; } = true;

    public DarkGroupBox()
    {
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.SupportsTransparentBackColor,
            true);

        BackColor = CardColor;
        ForeColor = TitleColor;
        Padding = new Padding(10, 26, 10, 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Color.FromArgb(15, 23, 42));

        Rectangle rect = ClientRectangle;
        rect.Width -= 1;
        rect.Height -= 1;

        using (var cardBrush = new SolidBrush(BackColor == Color.Transparent ? CardColor : BackColor))
        using (var borderPen = new Pen(BorderColor, 1f))
        {
            e.Graphics.FillRectangle(cardBrush, rect);
            e.Graphics.DrawRectangle(borderPen, rect);
        }

        if (ShowAccentLine && Width > 24)
        {
            using var accentPen = new Pen(AccentColor, 2f);
            e.Graphics.DrawLine(accentPen, 12, 25, Math.Min(Width - 12, 120), 25);
        }

        Rectangle titleRect = new Rectangle(12, 4, Math.Max(0, Width - 24), 20);
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            titleRect,
            ForeColor == Color.Empty ? TitleColor : ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnBackColorChanged(EventArgs e)
    {
        base.OnBackColorChanged(e);
        Invalidate();
    }

    protected override void OnForeColorChanged(EventArgs e)
    {
        base.OnForeColorChanged(e);
        Invalidate();
    }
}
