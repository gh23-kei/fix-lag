using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RobloxTurboFix
{
    internal static class ThemeColors
    {
        public static readonly Color BgWindow = Color.FromArgb(11, 15, 23);
        public static readonly Color BgSidebar = Color.FromArgb(15, 21, 34);
        public static readonly Color BgCard = Color.FromArgb(19, 27, 43);
        public static readonly Color BgCardAlt = Color.FromArgb(24, 34, 54);
        public static readonly Color BorderSubtle = Color.FromArgb(35, 49, 75);

        public static readonly Color AccentCyan = Color.FromArgb(0, 212, 255);
        public static readonly Color AccentGreen = Color.FromArgb(0, 230, 118);
        public static readonly Color AccentAmber = Color.FromArgb(255, 184, 0);
        public static readonly Color AccentRed = Color.FromArgb(255, 82, 82);
        public static readonly Color AccentPurple = Color.FromArgb(139, 92, 246);

        public static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        public static readonly Color TextSecondary = Color.FromArgb(148, 163, 184);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
    }

    internal class DarkCardPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }

        public DarkCardPanel()
        {
            CornerRadius = 10;
            BorderColor = ThemeColors.BorderSubtle;
            BackColor = ThemeColors.BgCard;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CreateRoundRect(rect, CornerRadius))
            using (SolidBrush fill = new SolidBrush(BackColor))
            using (Pen pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        public static GraphicsPath CreateRoundRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class NeonButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public Color BaseColor { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderAccent { get; set; }
        public int CornerRadius { get; set; }

        public NeonButton()
        {
            BaseColor = ThemeColors.BgCardAlt;
            HoverColor = Color.FromArgb(33, 47, 74);
            BorderAccent = ThemeColors.AccentCyan;
            CornerRadius = 8;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            ForeColor = ThemeColors.TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override bool ShowFocusCues { get { return false; } }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            _pressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.Clear(Parent != null ? Parent.BackColor : ThemeColors.BgWindow);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = Enabled ? (_pressed ? ControlPaint.Dark(HoverColor, 0.08f) : (_hover ? HoverColor : BaseColor)) : Color.FromArgb(26, 32, 44);
            Color border = Enabled ? (_hover ? BorderAccent : Color.FromArgb(140, BorderAccent)) : ThemeColors.BorderSubtle;
            Color txtColor = Enabled ? ForeColor : ThemeColors.TextMuted;

            using (GraphicsPath path = DarkCardPanel.CreateRoundRect(rect, CornerRadius))
            using (SolidBrush br = new SolidBrush(fill))
            using (Pen pen = new Pen(border, _hover ? 1.5f : 1f))
            {
                pevent.Graphics.FillPath(br, path);
                pevent.Graphics.DrawPath(pen, path);
            }

            TextRenderer.DrawText(
                pevent.Graphics,
                Text,
                Font,
                rect,
                txtColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    internal class StatProgressBar : Control
    {
        private int _value;
        public int Maximum { get; set; }
        public Color BarColor { get; set; }
        public bool AutoThresholdColor { get; set; }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = Math.Max(0, Math.Min(Maximum, value));
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                }
            }
        }

        public StatProgressBar()
        {
            Maximum = 100;
            BarColor = ThemeColors.AccentCyan;
            AutoThresholdColor = true;
            Height = 10;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle full = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Math.Max(2, Math.Min(Height / 2, 6));

            using (GraphicsPath bgPath = DarkCardPanel.CreateRoundRect(full, radius))
            using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(28, 38, 58)))
            {
                e.Graphics.FillPath(bgBrush, bgPath);
            }

            float ratio = Maximum > 0 ? (float)_value / (float)Maximum : 0f;
            int fillW = (int)Math.Round((Width - 1) * ratio);
            if (fillW > 2)
            {
                Color c = BarColor;
                if (AutoThresholdColor)
                {
                    if (ratio >= 0.85f) c = ThemeColors.AccentRed;
                    else if (ratio >= 0.68f) c = ThemeColors.AccentAmber;
                    else c = ThemeColors.AccentGreen;
                }
                Rectangle fillRect = new Rectangle(0, 0, fillW, Height - 1);
                using (GraphicsPath fillPath = DarkCardPanel.CreateRoundRect(fillRect, Math.Min(radius, fillW / 2)))
                using (SolidBrush fillBrush = new SolidBrush(c))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }
        }
    }

    internal static class AppIconHelper
    {
        public static Icon CreateTurboIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = DarkCardPanel.CreateRoundRect(new Rectangle(1, 1, 29, 29), 7))
                using (LinearGradientBrush grad = new LinearGradientBrush(new Point(0, 0), new Point(32, 32), Color.FromArgb(0, 190, 255), Color.FromArgb(0, 230, 118)))
                {
                    g.FillPath(grad, bg);
                }

                // Lightning bolt
                Point[] bolt = new Point[]
                {
                    new Point(18, 5),
                    new Point(10, 17),
                    new Point(15, 17),
                    new Point(13, 27),
                    new Point(22, 14),
                    new Point(17, 14)
                };
                using (SolidBrush white = new SolidBrush(Color.FromArgb(11, 15, 23)))
                {
                    g.FillPolygon(white, bolt);
                }
                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }
    }
}
