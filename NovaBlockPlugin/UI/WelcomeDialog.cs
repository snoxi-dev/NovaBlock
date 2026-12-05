using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.UI
{
    public sealed class WelcomeDialog : NovaDialog
    {
        private TextField _game;
        private Label _status;
        private string _language;
        private string _theme;
        private string _path = "";

        public WelcomeDialog()
        {
            _language = Lang.Code;
            _theme = Storage.Settings.Theme;
            _path = Storage.Settings.GamePath;
            if (string.IsNullOrEmpty(_path))
            {
                _path = Storage.DetectGamePath();
            }
            ClientSize = new Size(640, 566);
            Text = Lang.T("welcome.title");
            Build();
        }

        private void Build()
        {
            BackColor = Theme.P.Bg;
            ForeColor = Theme.P.Text;

            Label title = UiKit.MakeLabel(Lang.T("welcome.title"), true, 20f);
            title.SetBounds(88, 22, 520, 34);
            Label subtitle = UiKit.MakeLabel(Lang.T("welcome.subtitle"), false, 9f, Theme.P.Muted);
            subtitle.SetBounds(88, 58, 520, 22);

            Label lang = UiKit.MakeLabel(Lang.T("welcome.language"), true, 8.5f, Theme.P.Muted);
            lang.SetBounds(30, 116, 260, 18);
            NovaButton fr = new NovaButton { Text = "Français", Icon = "globe", Variant = _language == "fr" ? ButtonVariant.Primary : ButtonVariant.Secondary };
            fr.SetBounds(30, 138, 160, 38);
            fr.Click += (s, e) => SelectLanguage("fr");
            NovaButton en = new NovaButton { Text = "English", Icon = "globe", Variant = _language == "en" ? ButtonVariant.Primary : ButtonVariant.Secondary };
            en.SetBounds(198, 138, 160, 38);
            en.Click += (s, e) => SelectLanguage("en");

            Label theme = UiKit.MakeLabel(Lang.T("welcome.theme"), true, 8.5f, Theme.P.Muted);
            theme.SetBounds(30, 192, 260, 18);
            NovaButton dark = new NovaButton { Text = Lang.T("settings.dark"), Icon = "moon", Variant = _theme == "dark" ? ButtonVariant.Primary : ButtonVariant.Secondary };
            dark.SetBounds(30, 214, 160, 38);
            dark.Click += (s, e) => SelectTheme(ThemeMode.Dark);
            NovaButton light = new NovaButton { Text = Lang.T("settings.light"), Icon = "sun", Variant = _theme == "light" ? ButtonVariant.Primary : ButtonVariant.Secondary };
            light.SetBounds(198, 214, 160, 38);
            light.Click += (s, e) => SelectTheme(ThemeMode.Light);

            Label managed = UiKit.MakeLabel(Lang.T("welcome.managed"), true, 8.5f, Theme.P.Muted);
            managed.SetBounds(30, 270, 500, 18);
            Label hint = UiKit.MakeLabel(Lang.T("welcome.managedhint"), false, 8.2f, Theme.P.Muted);
            hint.SetBounds(30, 290, 570, 20);

            _game = new TextField { Text = _path, Placeholder = @"C:\...\Nova-Life_Data\Managed" };
            _game.SetBounds(30, 314, 430, 40);
            _game.ValueChanged += (s, e) => UpdateStatus();
            NovaButton browse = new NovaButton { Text = Lang.T("btn.browse"), Icon = "folder", Variant = ButtonVariant.Secondary };
            browse.SetBounds(468, 314, 142, 40);
            browse.Click += (s, e) => Browse();

            NovaButton detect = new NovaButton { Text = Lang.T("settings.detect"), Icon = "search", Variant = ButtonVariant.Ghost };
            detect.SetBounds(30, 362, 136, 32);
            detect.Click += (s, e) =>
            {
                string found = Storage.DetectGamePath();
                if (!string.IsNullOrEmpty(found))
                {
                    _game.Text = found;
                    UpdateStatus();
                }
                else
                {
                    _status.Text = Lang.T("settings.notdetected");
                    _status.ForeColor = Theme.P.Warning;
                }
            };
            _status = UiKit.MakeLabel("", false, 8.2f, Theme.P.Muted);
            _status.SetBounds(174, 366, 436, 26);

            Label footer = UiKit.MakeLabel(Lang.T("welcome.footer"), false, 8.2f, Theme.P.Muted);
            footer.SetBounds(30, 448, 380, 40);
            Label by = UiKit.MakeLabel("made by @snoxi_dev", false, 8f, Theme.Alpha(Theme.P.Muted, 170));
            by.SetBounds(30, 522, 260, 18);

            NovaButton start = new NovaButton { Text = Lang.T("welcome.start"), Icon = "bolt", Variant = ButtonVariant.Primary };
            start.SetBounds(454, 470, 156, 44);
            start.Click += (s, e) => Start();

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(lang);
            Controls.Add(fr);
            Controls.Add(en);
            Controls.Add(theme);
            Controls.Add(dark);
            Controls.Add(light);
            Controls.Add(managed);
            Controls.Add(hint);
            Controls.Add(_game);
            Controls.Add(browse);
            Controls.Add(detect);
            Controls.Add(_status);
            Controls.Add(footer);
            Controls.Add(by);
            Controls.Add(start);

            UpdateStatus();
        }

        private void SelectLanguage(string code)
        {
            _language = code == "en" ? "en" : "fr";
            Lang.Set(_language);
            Rebuild();
        }

        private void SelectTheme(ThemeMode mode)
        {
            _theme = mode == ThemeMode.Light ? "light" : "dark";
            Theme.Set(mode, false);
            Theme.ApplyWindowChrome(this);
            Rebuild();
        }

        private void Rebuild()
        {
            if (_game != null)
            {
                _path = _game.Text.Trim();
            }
            SuspendLayout();
            while (Controls.Count > 0)
            {
                Control control = Controls[0];
                Controls.RemoveAt(0);
                control.Dispose();
            }
            Text = Lang.T("welcome.title");
            Build();
            ResumeLayout(true);
            Invalidate(true);
        }

        private void Browse()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Lang.T("welcome.managed");
                if (Directory.Exists(_game.Text.Trim()))
                {
                    dialog.SelectedPath = _game.Text.Trim();
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _game.Text = dialog.SelectedPath;
                    UpdateStatus();
                }
            }
        }

        private void UpdateStatus()
        {
            if (_status == null || _game == null)
            {
                return;
            }
            string path = _game.Text.Trim();
            if (path.Length == 0)
            {
                _status.Text = Lang.T("welcome.emptyok");
                _status.ForeColor = Theme.P.Muted;
                return;
            }
            if (!Directory.Exists(path))
            {
                _status.Text = Lang.T("welcome.missing");
                _status.ForeColor = Theme.P.Danger;
                return;
            }
            if (!File.Exists(Path.Combine(path, "Assembly-CSharp.dll")))
            {
                _status.Text = Lang.T("welcome.nodll");
                _status.ForeColor = Theme.P.Warning;
                return;
            }
            _status.Text = Lang.T("welcome.found");
            _status.ForeColor = Theme.P.Success;
        }

        private void Start()
        {
            string path = _game.Text.Trim();
            if (path.Length > 0 && !File.Exists(Path.Combine(path, "Assembly-CSharp.dll")))
            {
                _status.Text = Directory.Exists(path) ? Lang.T("welcome.nodll") : Lang.T("welcome.missing");
                _status.ForeColor = Theme.P.Danger;
                return;
            }
            Storage.Settings.Language = _language;
            Storage.Settings.Theme = _theme;
            Storage.Settings.GamePath = path;
            Storage.Settings.Onboarded = true;
            Storage.SaveSettings();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush bg = new SolidBrush(Theme.P.Bg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            RectangleF glow = new RectangleF(Width - 300, -190, 420, 420);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(glow);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Theme.Alpha(Theme.P.Accent, Theme.Mode == ThemeMode.Dark ? 55 : 30);
                    brush.SurroundColors = new[] { Theme.Alpha(Theme.P.Accent, 0) };
                    g.FillEllipse(brush, glow);
                }
            }
            Theme.FillRound(g, new RectangleF(30, 22, 44, 44), 13, Theme.Alpha(Theme.P.Accent, Theme.Mode == ThemeMode.Dark ? 34 : 24));
            IconSvg.Draw(g, "bolt", new RectangleF(41, 33, 22, 22), Theme.P.Accent, 2f);
            using (Pen pen = new Pen(Theme.P.Border, 1f))
            {
                g.DrawLine(pen, 30, 100, Width - 30, 100);
                g.DrawLine(pen, 30, 426, Width - 30, 426);
            }
        }
    }
}
