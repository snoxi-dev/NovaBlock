using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public sealed class MainForm : Form
    {
        private NovaProject _project;
        private HomeView _home;
        private EditorView _editor;
        private Panel _content;
        private HeaderBar _header;
        private StatusBar _status;

        private IconButton _homeBtn;
        private IconButton _codeBtn;
        private IconButton _saveBtn;
        private IconButton _settingsBtn;
        private IconButton _themeBtn;
        private IconButton _langBtn;
        private NovaButton _buildBtn;

        private bool _homeVisible = true;
        private bool _dirty;
        private bool _rebuilding;
        private readonly Timer _autoSaveTimer;

        public MainForm()
        {
            Text = "NovaBlockPlugin";
            ClientSize = new Size(1400, 880);
            MinimumSize = new Size(1140, 780);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.P.Bg;
            ForeColor = Theme.P.Text;
            Font = Theme.Ui(9.5f);
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            _autoSaveTimer = new Timer();
            _autoSaveTimer.Interval = 900;
            _autoSaveTimer.Tick += (s, e) =>
            {
                _autoSaveTimer.Stop();
                SaveQuiet();
            };

            BuildChrome();
            ShowHome();

            Theme.Changed += OnAppearanceChanged;
            Lang.Changed += OnAppearanceChanged;
            KeyDown += OnMainKeyDown;
            FormClosing += OnClosing;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Theme.ApplyWindowChrome(this);
            try
            {
                using (Bitmap bmp = new Bitmap(32, 32))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.Transparent);
                        Theme.FillRound(g, new RectangleF(0, 0, 32, 32), 8, Theme.P.Accent);
                        IconSvg.Draw(g, "logo", new RectangleF(6, 6, 20, 20), Color.White, 2f);
                    }
                    Icon = Icon.FromHandle(bmp.GetHicon());
                }
            }
            catch
            {
            }
        }

        private void BuildChrome()
        {
            SuspendLayout();
            _header = new HeaderBar();
            _status = new StatusBar();
            _content = new Panel { BackColor = Theme.P.Bg };
            Controls.Add(_content);
            Controls.Add(_header);
            Controls.Add(_status);

            _homeBtn = new IconButton { Icon = "home", Width = 34, Height = 34 };
            _homeBtn.SetTip(Lang.T("nav.home"));
            _homeBtn.Click += (s, e) => ShowHome();

            _codeBtn = new IconButton { Icon = "code", Width = 34, Height = 34 };
            _codeBtn.SetTip(Lang.T("btn.code"));
            _codeBtn.Click += (s, e) => ToggleCode();

            _saveBtn = new IconButton { Icon = "save", Width = 34, Height = 34 };
            _saveBtn.SetTip(Lang.T("btn.save"));
            _saveBtn.Click += (s, e) => SaveProject();

            _settingsBtn = new IconButton { Icon = "gear", Width = 34, Height = 34 };
            _settingsBtn.SetTip(Lang.T("btn.settings"));
            _settingsBtn.Click += (s, e) => OpenSettings();

            _themeBtn = new IconButton { Icon = Theme.Mode == ThemeMode.Dark ? "sun" : "moon", Width = 34, Height = 34 };
            _themeBtn.SetTip(Lang.T(Theme.Mode == ThemeMode.Dark ? "theme.dark" : "theme.light"));
            _themeBtn.Click += (s, e) => ToggleTheme();

            _langBtn = new IconButton { Icon = "globe", Width = 34, Height = 34 };
            _langBtn.SetTip(Lang.Code == "fr" ? "English" : "Français");
            _langBtn.Click += (s, e) => ToggleLanguage();

            _buildBtn = new NovaButton { Text = Lang.T("btn.compile"), Icon = "bolt", Variant = ButtonVariant.Primary, Height = 36 };
            _buildBtn.Click += (s, e) => BuildPlugin();

            _header.Controls.Add(_homeBtn);
            _header.Controls.Add(_codeBtn);
            _header.Controls.Add(_saveBtn);
            _header.Controls.Add(_settingsBtn);
            _header.Controls.Add(_themeBtn);
            _header.Controls.Add(_langBtn);
            _header.Controls.Add(_buildBtn);

            ResumeLayout(true);
            LayoutChrome();
            UpdateHeader();
            SetStatus(Lang.T("status.ready"), Theme.P.Muted);
        }

        private void LayoutChrome()
        {
            if (_header == null)
            {
                return;
            }
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            _header.SetBounds(0, 0, w, 62);
            _status.SetBounds(0, h - 28, w, 28);
            _content.SetBounds(0, 62, w, Math.Max(10, h - 90));

            int x = w - 16;
            PlaceIcon(_settingsBtn, ref x);
            PlaceIcon(_themeBtn, ref x);
            PlaceIcon(_langBtn, ref x);
            bool editing = _project != null && !_homeVisible;
            if (editing)
            {
                x -= 4;
                _buildBtn.SetBounds(x - 118, 13, 118, 36);
                x -= 126;
                PlaceIcon(_saveBtn, ref x);
                PlaceIcon(_codeBtn, ref x);
                PlaceIcon(_homeBtn, ref x);
            }
            else if (_project != null)
            {
                PlaceIcon(_homeBtn, ref x);
            }
            SetVisible(_buildBtn, editing);
            SetVisible(_saveBtn, editing);
            SetVisible(_codeBtn, editing);
            SetVisible(_homeBtn, editing);

            if (_editor != null)
            {
                _editor.SetBounds(0, 0, _content.Width, _content.Height);
            }
            if (_home != null)
            {
                _home.SetBounds(0, 0, _content.Width, _content.Height);
            }
        }

        private static void PlaceIcon(IconButton button, ref int x)
        {
            if (button == null)
            {
                return;
            }
            button.SetBounds(x - 34, 14, 34, 34);
            x -= 40;
        }

        private static void SetVisible(Control control, bool visible)
        {
            if (control != null)
            {
                control.Visible = visible;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChrome();
        }

        private void UpdateHeader()
        {
            if (_header == null)
            {
                return;
            }
            _header.ProjectName = _project != null ? _project.Name : "";
            _header.Version = _project != null ? _project.Version : "";
            _header.Editing = _project != null && !_homeVisible;
            _header.Invalidate();
        }

        private void ClearContent()
        {
            _content.SuspendLayout();
            Control[] old = new Control[_content.Controls.Count];
            _content.Controls.CopyTo(old, 0);
            _content.Controls.Clear();
            foreach (Control control in old)
            {
                control.Dispose();
            }
            _content.ResumeLayout();
            _home = null;
            _editor = null;
        }

        private void ShowHome()
        {
            ClearContent();
            _homeVisible = true;
            _home = new HomeView();
            _home.NewProjectRequested += NewProject;
            _home.OpenRequested += OpenProjectDialog;
            _home.SettingsRequested += OpenSettings;
            _home.OpenPathRequested += LoadProject;
            _home.SetRecent(Storage.Settings.Recent);
            _content.Controls.Add(_home);
            _home.Dock = DockStyle.Fill;
            _homeVisible = true;
            UpdateHeader();
            LayoutChrome();
            SetStatus(Lang.T("status.ready"), Theme.P.Muted);
        }

        private void ShowEditor(NovaProject project)
        {
            ClearContent();
            _project = project;
            _homeVisible = false;
            _editor = new EditorView();
            _editor.ProjectChanged += OnProjectChanged;
            _editor.Status += message => SetStatus(message, Theme.P.Muted);
            _content.Controls.Add(_editor);
            _editor.Dock = DockStyle.Fill;
            _editor.SetProject(project);
            UpdateHeader();
            LayoutChrome();
            _dirty = false;
            SetStatus(Lang.T("status.ready") + "  ·  " + project.BlockCount + " " + Lang.T("status.blocks"), Theme.P.Muted);
        }

        private void RebuildUi()
        {
            if (_rebuilding)
            {
                return;
            }
            _rebuilding = true;
            SuspendLayout();
            Control[] old = new Control[Controls.Count];
            Controls.CopyTo(old, 0);
            Controls.Clear();
            foreach (Control control in old)
            {
                control.Dispose();
            }
            _home = null;
            _editor = null;
            _content = null;
            _header = null;
            _status = null;
            BuildChrome();
            if (_homeVisible || _project == null)
            {
                ShowHome();
            }
            else
            {
                ShowEditor(_project);
            }
            ResumeLayout(true);
            Theme.ApplyWindowChrome(this);
            Invalidate(true);
            _rebuilding = false;
        }

        private void OnAppearanceChanged()
        {
            if (!IsHandleCreated || IsDisposed)
            {
                return;
            }
            BeginInvoke(new Action(() =>
            {
                if (!IsDisposed)
                {
                    RebuildUi();
                }
            }));
        }

        private void ToggleTheme()
        {
            Storage.Settings.Theme = Theme.Mode == ThemeMode.Dark ? "light" : "dark";
            Storage.SaveSettings();
            Theme.Set(Theme.Mode == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
        }

        private void ToggleLanguage()
        {
            Storage.Settings.Language = Lang.Code == "fr" ? "en" : "fr";
            Storage.SaveSettings();
            Lang.Set(Storage.Settings.Language);
        }

        private void ToggleCode()
        {
            if (_editor == null)
            {
                return;
            }
            _editor.CodeVisible = !_editor.CodeVisible;
            _codeBtn.Active = _editor.CodeVisible;
            _codeBtn.Invalidate();
        }

        private void OpenSettings()
        {
            using (SettingsDialog dialog = new SettingsDialog())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    SetStatus(Lang.T("settings.saved"), Theme.P.Success);
                }
            }
        }

        private void NewProject()
        {
            using (NewProjectDialog dialog = new NewProjectDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Project == null)
                {
                    return;
                }
                _project = dialog.Project;
                string error;
                Storage.SaveProject(_project, out error);
                ShowEditor(_project);
                SetStatus(Lang.T("status.saved"), Theme.P.Success);
            }
        }

        private void OpenProjectDialog()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "NovaBlockPlugin (*.nbp)|*.nbp|Tous les fichiers (*.*)|*.*";
                dialog.Title = Lang.T("btn.open");
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadProject(dialog.FileName);
                }
            }
        }

        private void LoadProject(string path)
        {
            string error;
            NovaProject project = Storage.LoadProject(path, out error);
            if (project == null)
            {
                MessageBox.Show(this, error, Lang.T("dialog.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            ShowEditor(project);
            SetStatus(Lang.T("status.saved"), Theme.P.Success);
        }

        private void OnProjectChanged()
        {
            _dirty = true;
            if (_header != null)
            {
                _header.Invalidate();
            }
            if (Storage.Settings.AutoSave)
            {
                _autoSaveTimer.Stop();
                _autoSaveTimer.Start();
            }
            else
            {
                SetStatus(Lang.T("status.unsaved"), Theme.P.Warning);
            }
            if (_project != null)
            {
                _status.SetRight(_project.BlockCount + " " + Lang.T("status.blocks") + "  ·  v" + _project.Version);
            }
        }

        private bool SaveQuiet()
        {
            if (_project == null)
            {
                return false;
            }
            string error;
            if (Storage.SaveProject(_project, out error))
            {
                _dirty = false;
                SetStatus(Lang.T("status.saved"), Theme.P.Success);
                return true;
            }
            SetStatus(error, Theme.P.Danger);
            return false;
        }

        private void SaveProject()
        {
            if (_project == null)
            {
                return;
            }
            SaveQuiet();
        }

        private void BuildPlugin()
        {
            if (_project == null)
            {
                return;
            }
            SaveQuiet();
            if (string.IsNullOrEmpty(Storage.Settings.GamePath))
            {
                Storage.Settings.GamePath = Storage.DetectGamePath();
                Storage.SaveSettings();
            }
            _buildBtn.Enabled = false;
            SetStatus(Lang.T("status.compiling"), Theme.P.Accent, true);
            Application.DoEvents();
            CompileResult result = PluginCompiler.Build(_project);
            _buildBtn.Enabled = true;
            SetStatus(result.Success ? Lang.T("status.success") : Lang.T("status.failed"), result.Success ? Theme.P.Success : Theme.P.Danger);
            using (BuildDialog dialog = new BuildDialog(result))
            {
                dialog.ShowDialog(this);
            }
            if (result.Success && Storage.Settings.OpenFolderAfterBuild)
            {
                OpenFolder(result.OutputDirectory);
            }
            if (_editor != null)
            {
                _editor.RefreshCode();
            }
        }

        public static void OpenFolder(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    Process.Start("explorer.exe", "\"" + path + "\"");
                }
            }
            catch
            {
            }
        }

        private void SetStatus(string text, Color color, bool working = false)
        {
            if (_status == null)
            {
                return;
            }
            _status.SetLeft(text, color, working);
            if (_project != null)
            {
                _status.SetRight(_project.BlockCount + " " + Lang.T("status.blocks") + "  ·  v" + _project.Version);
            }
            else
            {
                _status.SetRight(Lang.T("app.made"));
            }
        }

        private void OnMainKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control)
            {
                if (e.KeyCode == Keys.F5)
                {
                    BuildPlugin();
                    e.Handled = true;
                }
                return;
            }
            if (e.KeyCode == Keys.S)
            {
                SaveProject();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.N)
            {
                NewProject();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.O)
            {
                OpenProjectDialog();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.B)
            {
                BuildPlugin();
                e.Handled = true;
            }
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (!_dirty || _project == null)
            {
                return;
            }
            DialogResult result = MessageBox.Show(this, Lang.T("dialog.unsaved"), "NovaBlockPlugin", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (result == DialogResult.Cancel)
            {
                e.Cancel = true;
            }
            else if (result == DialogResult.Yes)
            {
                SaveQuiet();
            }
        }
    }

    public sealed class HeaderBar : AnimControl
    {
        public string ProjectName = "";
        public string Version = "";
        public bool Editing;

        public HeaderBar()
        {
            Height = 62;
            Cursor = Cursors.Default;
            BackColor = Theme.P.Surface;
        }

        protected override bool Continuous
        {
            get { return true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(brush, ClientRectangle);
            }

            RectangleF logo = new RectangleF(18, 13, 36, 36);
            Theme.FillRound(g, logo, 11, Theme.Alpha(Theme.P.Accent, 30));
            IconSvg.Draw(g, "logo", new RectangleF(25, 20, 22, 22), Theme.P.Accent, 1.8f, Anim.Time, "float");

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
            {
                g.DrawString("NovaBlockPlugin", Theme.Ui(12f, true), brush, 64, 12);
                g.DrawString(Lang.T("app.tagline"), Theme.Ui(8.2f), muted, 64, 33);
            }

            if (Editing && !string.IsNullOrEmpty(ProjectName))
            {
                float x = 260;
                SizeF size = g.MeasureString(ProjectName, Theme.Ui(9f, true));
                RectangleF chip = new RectangleF(x, 18, 34 + size.Width + 58, 26);
                Theme.FillRound(g, chip, 13, Theme.Alpha(Theme.P.Accent, Theme.Mode == ThemeMode.Dark ? 26 : 20));
                Theme.StrokeRound(g, chip, 13, Theme.Alpha(Theme.P.Accent, 70), 1f);
                IconSvg.Draw(g, "cube", new RectangleF(chip.X + 10, chip.Y + 7, 12, 12), Theme.P.Accent, 1.6f);
                using (SolidBrush brush = new SolidBrush(Theme.P.Accent))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(ProjectName, Theme.Ui(9f, true), brush, new RectangleF(chip.X + 28, chip.Y, chip.Width - 32, chip.Height), sf);
                }
            }

            using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(0, Height - 3, Width, 3), Theme.P.Accent, Theme.P.Accent2, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(brush, 0, Height - 2, Width, 2);
            }
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                g.DrawLine(pen, 0, Height - 3, Width, Height - 3);
            }
        }
    }

    public sealed class StatusBar : AnimControl
    {
        private string _left = "";
        private string _right = "";
        private Color _color = Theme.P.Muted;
        private bool _working;

        public StatusBar()
        {
            Height = 28;
            Cursor = Cursors.Default;
            BackColor = Theme.P.Surface;
        }

        public void SetLeft(string text, Color color, bool working = false)
        {
            _left = text ?? "";
            _color = color;
            _working = working;
            Invalidate();
        }

        public void SetRight(string text)
        {
            _right = text ?? "";
            Invalidate();
        }

        protected override bool Continuous
        {
            get { return _working; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                g.DrawLine(pen, 0, 0, Width, 0);
            }
            float size = 7f;
            float alpha = _working ? (float)(0.45 + 0.55 * Anim.Pulse(3.2)) : 1f;
            using (SolidBrush brush = new SolidBrush(Theme.Alpha(_color, (int)(255 * alpha))))
            {
                g.FillEllipse(brush, 18, (Height - size) / 2f, size, size);
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            using (SolidBrush right = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
            using (StringFormat rf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(_left, Theme.Ui(8.2f), brush, new RectangleF(32, 0, Width - 300, Height), sf);
                g.DrawString(_right, Theme.Ui(8.2f), right, new RectangleF(Width - 330, 0, 312, Height), rf);
            }
        }
    }

    public sealed class BuildDialog : NovaDialog
    {
        public BuildDialog(CompileResult result)
        {
            Text = Lang.T("compile.title");
            ClientSize = new Size(700, 540);

            Panel header = new Panel { BackColor = Theme.P.Surface };
            header.SetBounds(0, 0, 700, 118);
            header.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                Theme.Setup(g);
                Color tint = result.Success ? Theme.P.Success : Theme.P.Danger;
                Theme.FillRound(g, new RectangleF(24, 28, 54, 54), 16, Theme.Alpha(tint, 34));
                IconSvg.Draw(g, result.Success ? "check" : "warning", new RectangleF(38, 42, 26, 26), tint, 2f, Anim.Time, result.Success ? "pulse" : null);
                using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                {
                    g.DrawString(result.Success ? Lang.T("compile.success") : Lang.T("compile.fail"), Theme.Ui(14f, true), brush, 94, 30);
                    string sub;
                    if (result.Success)
                    {
                        sub = Lang.T("compile.copyhint");
                    }
                    else if (result.MissingReferences)
                    {
                        sub = Lang.T("compile.norefs");
                    }
                    else
                    {
                        sub = result.Errors.Count + " " + Lang.T("compile.errors");
                    }
                    g.DrawString(sub, Theme.Ui(9f), muted, new RectangleF(94, 58, 580, 22));
                    g.DrawString(Path.GetFileName(result.Success ? result.DllPath : result.SourcePath), Theme.Ui(8f), muted, new RectangleF(94, 80, 580, 18));
                }
            };
            Controls.Add(header);

            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Both;
            box.WordWrap = false;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.P.Field;
            box.ForeColor = Theme.P.Text;
            box.Font = Theme.Mono(8.7f);
            box.SetBounds(26, 138, 648, 306);
            if (result.Success)
            {
                box.Text = result.DllPath + "\r\n\r\n" + result.SourcePath + "\r\n\r\n" + result.ReferenceCount + " " + Lang.T("compile.references");
            }
            else
            {
                box.Text = Lang.T("compile.norefsbody");
                if (result.Errors.Count > 0)
                {
                    box.Text = string.Join("\r\n", result.Errors.ToArray());
                }
            }
            Controls.Add(box);
            Panel boxPanel = new Panel { BackColor = Theme.P.Field };
            boxPanel.SetBounds(20, 132, 660, 318);
            Controls.Add(boxPanel);
            boxPanel.Controls.Add(box);
            box.SetBounds(10, 8, 638, 300);

            NovaButton folder = new NovaButton { Text = Lang.T("btn.openfolder"), Icon = "folder", Variant = ButtonVariant.Secondary };
            folder.SetBounds(26, 472, 172, 42);
            folder.Click += (s, e) => MainForm.OpenFolder(result.OutputDirectory);
            NovaButton close = new NovaButton { Text = Lang.T("btn.close"), Variant = ButtonVariant.Primary };
            close.SetBounds(562, 472, 112, 42);
            close.Click += (s, e) => Close();
            Controls.Add(folder);
            Controls.Add(close);
        }
    }
}
