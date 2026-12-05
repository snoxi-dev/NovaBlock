using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.UI
{
    public sealed class HomeView : Control
    {
        private sealed class RecentList : AnimControl
        {
            private readonly List<RecentProject> _items = new List<RecentProject>();
            private int _hover = -1;

            public event Action<string> Open;

            public RecentList()
            {
                Height = 220;
                Cursor = Cursors.Default;
            }

            public void SetItems(List<RecentProject> items)
            {
                _items.Clear();
                foreach (RecentProject item in items)
                {
                    if (File.Exists(item.Path))
                    {
                        _items.Add(item);
                    }
                    if (_items.Count >= 5)
                    {
                        break;
                    }
                }
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Setup(g);
                if (_items.Count == 0)
                {
                    Theme.FillRound(g, new RectangleF(0, 0, Width, 76), 12, Theme.Alpha(Theme.P.Card, 220));
                    Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1, 75), 12, Theme.P.BorderSoft, 1f);
                    using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
                    {
                        g.DrawString(Lang.T("home.norecent"), Theme.Ui(9f), brush, 18, 28);
                    }
                    return;
                }
                int rowHeight = 62;
                for (int i = 0; i < _items.Count; i++)
                {
                    RecentProject item = _items[i];
                    RectangleF r = new RectangleF(0, i * (rowHeight + 6), Width, rowHeight);
                    bool hover = i == _hover;
                    Theme.FillRound(g, r, 12, hover ? Theme.P.CardHover : Theme.P.Card);
                    Theme.StrokeRound(g, r, 12, hover ? Theme.Alpha(Theme.P.Accent, 120) : Theme.P.BorderSoft, 1f);
                    Color tint = Theme.P.Accent;
                    Theme.FillRound(g, new RectangleF(r.X + 12, r.Y + 12, 38, 38), 10, Theme.Alpha(tint, 26));
                    IconSvg.Draw(g, "cube", new RectangleF(r.X + 22, r.Y + 22, 18, 18), tint, 1.7f, Anim.Time, hover ? "float" : null);
                    using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                    using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                    using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                    {
                        g.DrawString(item.Name, Theme.Ui(10f, true), brush, new RectangleF(r.X + 62, r.Y + 11, r.Width - 200, 18), sf);
                        g.DrawString(ShortenPath(item.Path), Theme.Ui(8.5f), muted, new RectangleF(r.X + 62, r.Y + 32, r.Width - 200, 16), sf);
                    }
                    using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(item.Updated, Theme.Ui(8.5f), muted, new RectangleF(r.Right - 170, r.Y, 120, rowHeight), sf);
                    }
                    IconSvg.Draw(g, "arrowRight", new RectangleF(r.Right - 38, r.Y + rowHeight / 2f - 8, 16, 16), hover ? Theme.P.Accent : Theme.P.Muted, 1.8f);
                }
            }

            private static string ShortenPath(string path)
            {
                if (string.IsNullOrEmpty(path))
                {
                    return "";
                }
                return path.Length <= 62 ? path : "…" + path.Substring(path.Length - 61);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int index = RowAt(e.Y);
                if (index != _hover)
                {
                    _hover = index;
                    Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _hover = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                int index = RowAt(e.Y);
                if (index >= 0 && Open != null)
                {
                    Open(_items[index].Path);
                }
            }

            private int RowAt(int y)
            {
                int index = y / 68;
                return index >= 0 && index < _items.Count ? index : -1;
            }
        }

        private readonly NovaButton _new;
        private readonly NovaButton _open;
        private readonly RecentList _recent;
        private readonly Label _recentLabel;
        private readonly IconButton _settings;

        public event Action NewProjectRequested;
        public event Action OpenRequested;
        public event Action SettingsRequested;
        public event Action<string> OpenPathRequested;

        public HomeView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Bg;

            _new = new NovaButton { Text = Lang.T("home.new"), Icon = "plus", Variant = ButtonVariant.Primary, Width = 178, Height = 42 };
            _open = new NovaButton { Text = Lang.T("btn.open"), Icon = "folder", Variant = ButtonVariant.Secondary, Width = 140, Height = 42 };
            _recent = new RecentList();
            _recentLabel = UiKit.MakeLabel(Lang.T("home.recent"), true, 10f);
            _settings = new IconButton { Icon = "gear", Width = 38, Height = 38 };
            _settings.SetTip(Lang.T("btn.settings"));

            _new.Click += (s, e) => { if (NewProjectRequested != null) NewProjectRequested(); };
            _open.Click += (s, e) => { if (OpenRequested != null) OpenRequested(); };
            _settings.Click += (s, e) => { if (SettingsRequested != null) SettingsRequested(); };
            _recent.Open += path =>
            {
                if (OpenPathRequested != null)
                {
                    OpenPathRequested(path);
                }
            };

            Controls.Add(_new);
            Controls.Add(_open);
            Controls.Add(_recent);
            Controls.Add(_recentLabel);
            Controls.Add(_settings);
        }

        public void SetRecent(List<RecentProject> items)
        {
            _recent.SetItems(items);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Width <= 0)
            {
                return;
            }
            int left = 62;
            int top = 96;
            _new.SetBounds(left, top + 214, 178, 42);
            _open.SetBounds(left + 190, top + 214, 140, 42);
            _settings.SetBounds(Width - 62, 26, 38, 38);

            int recentTop = top + 330;
            int available = Math.Max(76, Height - recentTop - 100);
            _recentLabel.SetBounds(left, recentTop, 400, 24);
            _recent.SetBounds(left, recentTop + 32, Math.Max(200, Math.Min(Width - left * 2, 940)), Math.Min(220, available));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.Bg))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            DrawBackdrop(g);
            DrawHero(g);
            DrawFeatures(g);

            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far })
            {
                g.DrawString(Lang.T("app.made"), Theme.Ui(8.5f), brush, new RectangleF(0, Height - 34, Width - 62, 20), sf);
            }
        }

        private void DrawBackdrop(Graphics g)
        {
            Color accent = Theme.P.Accent;
            Color accent2 = Theme.P.Accent2;
            int alpha = Theme.Mode == ThemeMode.Dark ? 46 : 30;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(Width - 520, -180, 640, 520);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Theme.Alpha(accent, alpha);
                    brush.SurroundColors = new[] { Theme.Alpha(accent, 0) };
                    g.FillEllipse(brush, Width - 520, -180, 640, 520);
                }
            }
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(-260, Height - 460, 560, 480);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Theme.Alpha(accent2, alpha / 2);
                    brush.SurroundColors = new[] { Theme.Alpha(accent2, 0) };
                    g.FillEllipse(brush, -260, Height - 460, 560, 480);
                }
            }
            Color dot = Theme.Mode == ThemeMode.Dark ? Color.FromArgb(22, 255, 255, 255) : Color.FromArgb(70, 150, 165, 200);
            using (SolidBrush brush = new SolidBrush(dot))
            {
                for (int x = 40; x < Width - 40; x += 30)
                {
                    for (int y = 40; y < Height - 40; y += 30)
                    {
                        g.FillEllipse(brush, x, y, 1.6f, 1.6f);
                    }
                }
            }
        }

        private void DrawHero(Graphics g)
        {
            float left = 62;
            float top = 96;
            Color accent = Theme.P.Accent;

            RectangleF badge = new RectangleF(left, top - 42, 196, 26);
            Theme.FillRound(g, badge, 13, Theme.Alpha(accent, 26));
            using (SolidBrush brush = new SolidBrush(accent))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Lang.T("app.made"), Theme.Ui(8.5f, true), brush, badge, sf);
            }

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (SolidBrush accentBrush = new SolidBrush(accent))
            {
                g.DrawString(Lang.T("home.title1"), Theme.Ui(30f, true), brush, left, top);
                float w = g.MeasureString(Lang.T("home.title1") + " ", Theme.Ui(30f, true)).Width;
                GraphicsState state = g.Save();
                g.TranslateTransform(left + w, top);
                using (LinearGradientBrush gradient = new LinearGradientBrush(new RectangleF(0, 0, 320, 50), accent, Theme.P.Accent2, LinearGradientMode.Horizontal))
                {
                    g.DrawString(Lang.T("home.title2"), Theme.Ui(30f, true), gradient, 0, 0);
                }
                g.Restore(state);
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            {
                g.DrawString(Lang.T("home.subtitle"), Theme.Ui(10.5f), brush, new RectangleF(left, top + 118, 560, 76));
            }

            DrawVisual(g);
        }

        private void DrawVisual(Graphics g)
        {
            float baseX = Width - 470;
            float baseY = 120;
            if (baseX < 700)
            {
                return;
            }
            float t = (float)Anim.Time;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(baseX + 20, baseY + 30, 380, 300);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Theme.Alpha(Theme.P.Accent, Theme.Mode == ThemeMode.Dark ? 40 : 26);
                    brush.SurroundColors = new[] { Theme.Alpha(Theme.P.Accent, 0) };
                    g.FillEllipse(brush, baseX + 20, baseY + 30, 380, 300);
                }
            }

            string[] icons = { "bolt", "chat", "wallet" };
            string[] titles = { "OnPlayerSpawnCharacter", "Envoyer un message", "Donner de l'argent" };
            Color[] tints = { Color.FromArgb(52, 211, 153), Color.FromArgb(124, 92, 255), Color.FromArgb(245, 183, 89) };
            for (int i = 0; i < 3; i++)
            {
                float delay = i * 1.1f;
                float bob = (float)Math.Sin((t + delay) * 1.3) * 4.5f;
                float x = baseX + 34 + i * 16;
                float y = baseY + 58 + i * 74 + bob;
                RectangleF card = new RectangleF(x, y, 330 - i * 22, 62);
                Theme.Shadow(g, card, 14, 6, Theme.Alpha(Theme.P.Shadow, 90));
                Theme.FillRound(g, card, 14, Theme.Mode == ThemeMode.Dark ? Theme.Mix(Theme.P.Card, tints[i], 0.08) : Color.White);
                Theme.StrokeRound(g, card, 14, Theme.Alpha(tints[i], 90), 1.2f);
                Theme.FillRound(g, new RectangleF(card.X + 14, card.Y + 14, 34, 34), 10, Theme.Alpha(tints[i], 40));
                IconSvg.Draw(g, icons[i], new RectangleF(card.X + 23, card.Y + 23, 16, 16), tints[i], 1.8f);
                using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                {
                    g.DrawString(i == 0 ? "Événement" : (i == 1 ? "Bloc" : "Bloc"), Theme.Ui(7.5f, true), muted, card.X + 60, card.Y + 12);
                    g.DrawString(titles[i], Theme.Ui(9f, true), brush, new RectangleF(card.X + 60, card.Y + 27, 250, 20));
                }
                if (i < 2)
                {
                    using (Pen pen = new Pen(Theme.Alpha(tints[i], 120), 1.6f))
                    {
                        pen.DashStyle = DashStyle.Dot;
                        g.DrawLine(pen, card.X + 18, card.Bottom, card.X + 26, card.Bottom + 74);
                    }
                }
            }

            float cubeSize = 46;
            float cx = baseX + 316;
            float cy = baseY + 300 + (float)Math.Sin(t * 1.6) * 3;
            Theme.FillRound(g, new RectangleF(cx - 14, cy - 14, cubeSize + 28, cubeSize + 28), 18, Theme.Alpha(Theme.P.Accent2, 28));
            IconSvg.Draw(g, "logo", new RectangleF(cx, cy, cubeSize, cubeSize), Theme.P.Accent2, 1.6f, Anim.Time, "float");
        }

        private void DrawFeatures(Graphics g)
        {
            if (Height < 700)
            {
                return;
            }
            string[] icons = { "layers", "code", "bolt", "sun" };
            string[] labels = { Lang.T("home.feature1"), Lang.T("home.feature2"), Lang.T("home.feature3"), Lang.T("home.feature4") };
            float x = 62;
            float y = Height - 96;
            for (int i = 0; i < labels.Length; i++)
            {
                float w = g.MeasureString(labels[i], Theme.Ui(8.5f, true)).Width + 52;
                RectangleF pill = new RectangleF(x, y, w, 30);
                Theme.FillRound(g, pill, 15, Theme.Alpha(Theme.P.Text, Theme.Mode == ThemeMode.Dark ? 14 : 10));
                IconSvg.Draw(g, icons[i], new RectangleF(pill.X + 12, pill.Y + 9, 12, 12), Theme.P.Muted, 1.6f);
                using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(labels[i], Theme.Ui(8.5f, true), brush, new RectangleF(pill.X + 31, pill.Y, pill.Width - 36, pill.Height), sf);
                }
                x += w + 10;
            }
        }
    }
}
