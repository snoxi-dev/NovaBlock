using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NovaBlockPlugin.Core
{
    public enum ThemeMode
    {
        Dark,
        Light
    }

    public sealed class Palette
    {
        public Color Bg;
        public Color Surface;
        public Color Card;
        public Color CardHover;
        public Color Border;
        public Color BorderSoft;
        public Color Text;
        public Color Muted;
        public Color Accent;
        public Color AccentSoft;
        public Color Accent2;
        public Color Danger;
        public Color Success;
        public Color Warning;
        public Color Field;
        public Color Selection;
        public Color CodeBg;
        public Color CodeText;
        public Color Shadow;
    }

    public static class Theme
    {
        public static ThemeMode Mode { get; private set; }

        public static Palette P { get; private set; }

        public static event Action Changed;

        static Theme()
        {
            Mode = ThemeMode.Dark;
            P = CreatePalette(ThemeMode.Dark);
        }

        public static Palette CreatePalette(ThemeMode mode)
        {
            Palette p = new Palette();
            if (mode == ThemeMode.Dark)
            {
                p.Bg = Color.FromArgb(13, 16, 23);
                p.Surface = Color.FromArgb(19, 24, 34);
                p.Card = Color.FromArgb(25, 32, 45);
                p.CardHover = Color.FromArgb(33, 42, 59);
                p.Border = Color.FromArgb(42, 53, 74);
                p.BorderSoft = Color.FromArgb(31, 40, 56);
                p.Text = Color.FromArgb(233, 238, 248);
                p.Muted = Color.FromArgb(139, 151, 173);
                p.Accent = Color.FromArgb(124, 92, 255);
                p.AccentSoft = Color.FromArgb(46, 38, 84);
                p.Accent2 = Color.FromArgb(42, 214, 236);
                p.Danger = Color.FromArgb(240, 91, 108);
                p.Success = Color.FromArgb(52, 211, 153);
                p.Warning = Color.FromArgb(245, 183, 89);
                p.Field = Color.FromArgb(16, 21, 31);
                p.Selection = Color.FromArgb(38, 47, 68);
                p.CodeBg = Color.FromArgb(10, 14, 21);
                p.CodeText = Color.FromArgb(206, 218, 238);
                p.Shadow = Color.FromArgb(60, 0, 0, 0);
            }
            else
            {
                p.Bg = Color.FromArgb(243, 246, 252);
                p.Surface = Color.FromArgb(255, 255, 255);
                p.Card = Color.FromArgb(255, 255, 255);
                p.CardHover = Color.FromArgb(247, 250, 255);
                p.Border = Color.FromArgb(222, 229, 241);
                p.BorderSoft = Color.FromArgb(236, 241, 249);
                p.Text = Color.FromArgb(18, 24, 38);
                p.Muted = Color.FromArgb(107, 119, 137);
                p.Accent = Color.FromArgb(98, 68, 232);
                p.AccentSoft = Color.FromArgb(237, 233, 255);
                p.Accent2 = Color.FromArgb(14, 165, 183);
                p.Danger = Color.FromArgb(217, 59, 78);
                p.Success = Color.FromArgb(14, 159, 110);
                p.Warning = Color.FromArgb(190, 126, 20);
                p.Field = Color.FromArgb(242, 246, 252);
                p.Selection = Color.FromArgb(237, 233, 255);
                p.CodeBg = Color.FromArgb(248, 250, 255);
                p.CodeText = Color.FromArgb(34, 44, 62);
                p.Shadow = Color.FromArgb(26, 20, 40, 80);
            }
            return p;
        }

        public static void Set(ThemeMode mode, bool notify = true)
        {
            Mode = mode;
            P = CreatePalette(mode);
            if (notify && Changed != null)
            {
                Changed();
            }
        }

        public static void Toggle()
        {
            Set(Mode == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
        }

        public static Font Ui(float size, bool bold = false)
        {
            string family = bold ? "Segoe UI Semibold" : "Segoe UI";
            try
            {
                return new Font(family, size, bold ? FontStyle.Regular : FontStyle.Regular, GraphicsUnit.Point);
            }
            catch
            {
                return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        public static Font Mono(float size, bool bold = false)
        {
            try
            {
                return new Font("Cascadia Mono", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            }
            catch
            {
                return new Font("Consolas", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            }
        }

        public static Color Alpha(Color c, int a)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Max(0, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                path.CloseFigure();
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }
            using (GraphicsPath path = Round(r, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color color, float width = 1f)
        {
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }
            RectangleF rr = new RectangleF(r.X + width / 2f, r.Y + width / 2f, r.Width - width, r.Height - width);
            using (GraphicsPath path = Round(rr, Math.Max(0, radius - width / 2f)))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
        }

        public static void Shadow(Graphics g, RectangleF r, float radius, int spread, Color color)
        {
            for (int i = spread; i >= 1; i--)
            {
                Color c = Color.FromArgb(Math.Max(1, color.A / (i + 2)), color);
                RectangleF rr = new RectangleF(r.X - i, r.Y - i + 1, r.Width + i * 2, r.Height + i * 2);
                FillRound(g, rr, radius + i, c);
            }
        }

        public static void Text(Graphics g, string text, Font font, Color color, float x, float y, float width = 0, StringAlignment align = StringAlignment.Near, StringAlignment line = StringAlignment.Near)
        {
            if (text == null)
            {
                text = "";
            }
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = align;
                sf.LineAlignment = line;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (SolidBrush brush = new SolidBrush(color))
                {
                    if (width <= 0)
                    {
                        g.DrawString(text, font, brush, x, y);
                    }
                    else
                    {
                        g.DrawString(text, font, brush, new RectangleF(x, y, width, font.GetHeight(g) * 3), sf);
                    }
                }
            }
        }

        public static void TextWrapped(Graphics g, string text, Font font, Color color, RectangleF rect, StringAlignment align = StringAlignment.Near)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = align;
                sf.Trimming = StringTrimming.EllipsisWord;
                using (SolidBrush brush = new SolidBrush(color))
                {
                    g.DrawString(text ?? "", font, brush, rect, sf);
                }
            }
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void ApplyWindowChrome(Form form)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }
            try
            {
                int value = Mode == ThemeMode.Dark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, 20, ref value, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 19, ref value, sizeof(int));
            }
            catch
            {
            }
        }

        public static void CenterOn(Form child, Control parent)
        {
            if (child == null || parent == null)
            {
                return;
            }
            Form top = parent.FindForm();
            if (top == null)
            {
                return;
            }
            child.StartPosition = FormStartPosition.Manual;
            child.Location = new Point(
                top.Left + (top.Width - child.Width) / 2,
                top.Top + (top.Height - child.Height) / 2);
        }
    }
}
