using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.UI
{
    public sealed class SettingsDialog : NovaDialog
    {
        private readonly AppSettings _settings;
        private readonly NovaButton _dark;
        private readonly NovaButton _light;
        private readonly NovaButton _fr;
        private readonly NovaButton _en;
        private readonly TextField _gamePath;
        private readonly TextField _outputPath;
        private readonly TextField _extraRefs;
        private readonly NovaToggle _autosave;
        private readonly NovaToggle _openFolder;
        private readonly Label _gameHint;

        public SettingsDialog()
        {
            _settings = Storage.Settings;
            Text = Lang.T("settings.title");
            ClientSize = new Size(580, 748);

            Label title = UiKit.MakeLabel(Lang.T("settings.title"), true, 18f);
            title.SetBounds(28, 22, 520, 34);

            AddSection(Lang.T("settings.appearance"), "sun", 66);
            AddLabel(Lang.T("settings.theme"), 28, 92);
            _dark = new NovaButton { Text = Lang.T("settings.dark"), Icon = "moon", Height = 36 };
            _dark.SetBounds(28, 112, 150, 36);
            _light = new NovaButton { Text = Lang.T("settings.light"), Icon = "sun", Height = 36 };
            _light.SetBounds(186, 112, 150, 36);
            _dark.Click += (s, e) => SelectTheme(ThemeMode.Dark);
            _light.Click += (s, e) => SelectTheme(ThemeMode.Light);

            AddLabel(Lang.T("settings.language"), 28, 160);
            _fr = new NovaButton { Text = "Français", Icon = "globe", Height = 36 };
            _fr.SetBounds(28, 180, 150, 36);
            _en = new NovaButton { Text = "English", Icon = "globe", Height = 36 };
            _en.SetBounds(186, 180, 150, 36);
            _fr.Click += (s, e) => SelectLanguage("fr");
            _en.Click += (s, e) => SelectLanguage("en");

            AddSection(Lang.T("settings.build"), "bolt", 234);
            AddLabel(Lang.T("settings.gamepath"), 28, 260);
            _gamePath = new TextField { Text = _settings.GamePath, Placeholder = @"C:\...\Nova-Life_Data\Managed" };
            _gamePath.SetBounds(28, 280, 410, 38);
            NovaButton browse = new NovaButton { Text = Lang.T("btn.browse"), Variant = ButtonVariant.Secondary };
            browse.SetBounds(446, 280, 106, 38);
            browse.Click += (s, e) => BrowseGame();
            NovaButton detect = new NovaButton { Text = Lang.T("settings.detect"), Icon = "search", Variant = ButtonVariant.Ghost };
            detect.SetBounds(28, 326, 136, 32);
            detect.Click += (s, e) =>
            {
                string path = Storage.DetectGamePath();
                if (!string.IsNullOrEmpty(path))
                {
                    _gamePath.Text = path;
                    _gameHint.Text = Lang.T("settings.detected");
                    _gameHint.ForeColor = Theme.P.Success;
                }
                else
                {
                    _gameHint.Text = Lang.T("settings.notdetected");
                    _gameHint.ForeColor = Theme.P.Warning;
                }
            };
            _gameHint = UiKit.MakeLabel(Lang.T("settings.gamepathhint"), false, 8f, Theme.P.Muted);
            _gameHint.SetBounds(172, 328, 380, 34);

            AddLabel(Lang.T("settings.outputpath"), 28, 372);
            _outputPath = new TextField { Text = _settings.OutputPath, Placeholder = Storage.ProjectsDir };
            _outputPath.SetBounds(28, 392, 410, 38);
            NovaButton browseOut = new NovaButton { Text = Lang.T("btn.browse"), Variant = ButtonVariant.Secondary };
            browseOut.SetBounds(446, 392, 106, 38);
            browseOut.Click += (s, e) =>
            {
                using (FolderBrowserDialog dialog = new FolderBrowserDialog())
                {
                    dialog.SelectedPath = _outputPath.Text;
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _outputPath.Text = dialog.SelectedPath;
                    }
                }
            };

            AddLabel(Lang.T("settings.extrarefs"), 28, 440);
            _extraRefs = new TextField { Multiline = true, Text = string.Join("\r\n", _settings.ExtraReferences.ToArray()) };
            _extraRefs.SetBounds(28, 460, 524, 82);

            AddSection(Lang.T("settings.editor"), "edit", 558);
            _autosave = new NovaToggle { Text = Lang.T("settings.autosave"), Width = 420, Checked = _settings.AutoSave };
            _autosave.SetBounds(28, 582, 420, 28);
            _openFolder = new NovaToggle { Text = Lang.T("settings.openonbuild"), Width = 420, Checked = _settings.OpenFolderAfterBuild };
            _openFolder.SetBounds(28, 616, 420, 28);
            Label autoHint = UiKit.MakeLabel(Lang.T("settings.autosavehint"), false, 8f, Theme.P.Muted);
            autoHint.SetBounds(28, 646, 480, 18);

            AddSection(Lang.T("settings.about"), "sparkle", 672);
            Label about = UiKit.MakeLabel(Lang.T("settings.aboutbody"), false, 8.2f, Theme.P.Muted);
            about.SetBounds(28, 694, 380, 40);

            NovaButton cancel = new NovaButton { Text = Lang.T("btn.cancel"), Variant = ButtonVariant.Ghost };
            cancel.SetBounds(304, 694, 110, 38);
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            NovaButton save = new NovaButton { Text = Lang.T("btn.apply"), Icon = "check", Variant = ButtonVariant.Primary };
            save.SetBounds(422, 694, 130, 38);
            save.Click += (s, e) => Save();

            Controls.Add(title);
            Controls.Add(_dark);
            Controls.Add(_light);
            Controls.Add(_fr);
            Controls.Add(_en);
            Controls.Add(_gamePath);
            Controls.Add(browse);
            Controls.Add(detect);
            Controls.Add(_gameHint);
            Controls.Add(_outputPath);
            Controls.Add(browseOut);
            Controls.Add(_extraRefs);
            Controls.Add(_autosave);
            Controls.Add(_openFolder);
            Controls.Add(autoHint);
            Controls.Add(about);
            Controls.Add(cancel);
            Controls.Add(save);

            SelectTheme(Theme.Mode);
            SelectLanguage(Lang.Code);
        }

        private void AddSection(string text, string icon, int y)
        {
            SectionLabel label = new SectionLabel { Text = text, Icon = icon };
            label.SetBounds(28, y, 500, 20);
            Controls.Add(label);
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = UiKit.MakeLabel(text, true, 8.5f, Theme.P.Muted);
            label.SetBounds(x, y, 400, 18);
            Controls.Add(label);
        }

        private void SelectTheme(ThemeMode mode)
        {
            bool dark = mode == ThemeMode.Dark;
            _dark.Variant = dark ? ButtonVariant.Primary : ButtonVariant.Secondary;
            _light.Variant = dark ? ButtonVariant.Secondary : ButtonVariant.Primary;
            _dark.Invalidate();
            _light.Invalidate();
            _settings.Theme = dark ? "dark" : "light";
        }

        private void SelectLanguage(string code)
        {
            _fr.Variant = code == "fr" ? ButtonVariant.Primary : ButtonVariant.Secondary;
            _en.Variant = code == "en" ? ButtonVariant.Primary : ButtonVariant.Secondary;
            _fr.Invalidate();
            _en.Invalidate();
            _settings.Language = code;
        }

        private void BrowseGame()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = Lang.T("settings.gamepath");
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _gamePath.Text = dialog.SelectedPath;
                    _gameHint.Text = File.Exists(Path.Combine(dialog.SelectedPath, "Assembly-CSharp.dll")) ? Lang.T("settings.detected") : Lang.T("settings.gamepathhint");
                    _gameHint.ForeColor = Theme.P.Muted;
                }
            }
        }

        private void Save()
        {
            _settings.GamePath = _gamePath.Text.Trim();
            _settings.OutputPath = _outputPath.Text.Trim();
            _settings.ExtraReferences.Clear();
            foreach (string line in _extraRefs.Text.Split('\n'))
            {
                string value = line.Trim();
                if (value.Length > 0 && File.Exists(value))
                {
                    _settings.ExtraReferences.Add(value);
                }
            }
            _settings.AutoSave = _autosave.Checked;
            _settings.OpenFolderAfterBuild = _openFolder.Checked;
            Storage.SaveSettings();

            bool themeChanged = (_settings.Theme == "light") != (Theme.Mode == ThemeMode.Light);
            bool langChanged = _settings.Language != Lang.Code;
            if (themeChanged)
            {
                Theme.Set(_settings.Theme == "light" ? ThemeMode.Light : ThemeMode.Dark);
            }
            if (langChanged)
            {
                Lang.Set(_settings.Language);
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
