using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public abstract class NovaDialog : Form
    {
        protected NovaDialog()
        {
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.P.Bg;
            ForeColor = Theme.P.Text;
            Font = Theme.Ui(9.5f);
            DoubleBuffered = true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Theme.ApplyWindowChrome(this);
        }
    }

    public sealed class NewProjectDialog : NovaDialog
    {
        private sealed class TemplateCard : AnimControl
        {
            public string Template = "empty";
            public string Title = "";
            public string Desc = "";
            public string Icon = "cube";
            public bool Selected;

            public TemplateCard()
            {
                Height = 96;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.Setup(g);
                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
                Color tint = Selected ? Theme.P.Accent : Theme.P.Border;
                Color bg = Selected ? Theme.Alpha(Theme.P.Accent, Theme.Mode == ThemeMode.Dark ? 26 : 18) : (Hovering ? Theme.P.CardHover : Theme.P.Card);
                Theme.FillRound(g, r, 12, bg);
                Theme.StrokeRound(g, r, 12, tint, Selected ? 1.6f : 1f);
                Theme.FillRound(g, new RectangleF(14, 14, 30, 30), 9, Theme.Alpha(Selected ? Theme.P.Accent : Theme.P.Muted, 30));
                IconSvg.Draw(g, Icon, new RectangleF(21, 21, 16, 16), Selected ? Theme.P.Accent : Theme.P.Muted, 1.7f);
                using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                {
                    g.DrawString(Title, Theme.Ui(9.5f, true), brush, 14, 50);
                    g.DrawString(Desc, Theme.Ui(7.8f), muted, new RectangleF(14, 68, Width - 24, 24));
                }
                if (Selected)
                {
                    using (SolidBrush brush = new SolidBrush(Theme.P.Accent))
                    {
                        g.FillEllipse(brush, Width - 22, 12, 8, 8);
                    }
                }
            }
        }

        private readonly TextField _name;
        private readonly TextField _description;
        private readonly TextField _author;
        private readonly TextField _version;
        private readonly TextField _namespace;
        private readonly TextField _output;
        private readonly Label _error;
        private readonly TemplateCard[] _templates;
        private string _selectedTemplate = "empty";
        private string _lastDerived = "";

        public NovaProject Project { get; private set; }

        public NewProjectDialog()
        {
            Text = Lang.T("new.title");
            ClientSize = new Size(620, 706);

            Label title = UiKit.MakeLabel(Lang.T("new.title"), true, 18f);
            title.SetBounds(30, 22, 540, 34);
            Label subtitle = UiKit.MakeLabel(Lang.T("new.subtitle"), false, 9f, Theme.P.Muted);
            subtitle.SetBounds(30, 58, 560, 20);

            AddLabel(Lang.T("new.name"), 30, 92);
            _name = new TextField { Placeholder = Lang.T("new.namehint") };
            _name.SetBounds(30, 112, 560, 38);
            _name.ValueChanged += (s, e) =>
            {
                string ident = ProjectData.SafeIdent(_name.Text);
                if (_namespace.Text == _lastDerived || string.IsNullOrEmpty(_namespace.Text))
                {
                    _lastDerived = ident;
                    _namespace.Text = ident;
                }
            };

            AddLabel(Lang.T("new.description"), 30, 162);
            _description = new TextField { Placeholder = Lang.T("new.descriptionhint"), Multiline = true };
            _description.SetBounds(30, 182, 560, 72);

            AddLabel(Lang.T("new.author"), 30, 266);
            _author = new TextField { Text = "@snoxi_dev" };
            _author.SetBounds(30, 286, 246, 38);
            AddLabel(Lang.T("new.version"), 292, 266);
            _version = new TextField { Text = "1.0.0" };
            _version.SetBounds(292, 286, 108, 38);

            AddLabel(Lang.T("new.namespace"), 30, 336);
            _namespace = new TextField { Placeholder = "MonPlugin" };
            _namespace.SetBounds(30, 356, 560, 38);

            Label tpl = UiKit.MakeLabel(Lang.T("new.template"), true, 8.5f, Theme.P.Muted);
            tpl.SetBounds(30, 408, 300, 18);

            _templates = new TemplateCard[3];
            string[] ids = { "empty", "welcome", "command" };
            string[] icons = { "cube", "player", "terminal" };
            for (int i = 0; i < 3; i++)
            {
                TemplateCard card = new TemplateCard
                {
                    Template = ids[i],
                    Icon = icons[i],
                    Title = Lang.T("new.tpl." + ids[i]),
                    Desc = Lang.T("new.tpl." + ids[i] + ".desc"),
                    Selected = i == 0
                };
                TemplateCard captured = card;
                card.Click += (s, e) =>
                {
                    _selectedTemplate = captured.Template;
                    foreach (TemplateCard other in _templates)
                    {
                        other.Selected = other == captured;
                        other.Invalidate();
                    }
                };
                card.SetBounds(30 + i * 188, 430, 180, 96);
                _templates[i] = card;
                Controls.Add(card);
            }

            AddLabel(Lang.T("new.output"), 30, 542);
            _output = new TextField { Text = Storage.ProjectsDir };
            _output.SetBounds(30, 562, 470, 38);
            NovaButton browse = new NovaButton { Text = Lang.T("btn.browse"), Icon = "folder", Variant = ButtonVariant.Secondary };
            browse.SetBounds(508, 562, 82, 38);
            browse.Click += (s, e) =>
            {
                using (FolderBrowserDialog dialog = new FolderBrowserDialog())
                {
                    dialog.SelectedPath = _output.Text;
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        _output.Text = dialog.SelectedPath;
                    }
                }
            };

            _error = UiKit.MakeLabel("", false, 8.5f, Theme.P.Danger);
            _error.SetBounds(30, 610, 560, 20);

            NovaButton cancel = new NovaButton { Text = Lang.T("btn.cancel"), Variant = ButtonVariant.Ghost };
            cancel.SetBounds(320, 644, 120, 40);
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            NovaButton create = new NovaButton { Text = Lang.T("btn.create"), Icon = "bolt", Variant = ButtonVariant.Primary };
            create.SetBounds(450, 644, 140, 40);
            create.Click += (s, e) => CreateProject();

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(_name);
            Controls.Add(_description);
            Controls.Add(_author);
            Controls.Add(_version);
            Controls.Add(_namespace);
            Controls.Add(tpl);
            Controls.Add(_output);
            Controls.Add(browse);
            Controls.Add(_error);
            Controls.Add(cancel);
            Controls.Add(create);

            AcceptButton = null;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _name.FocusInput();
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = UiKit.MakeLabel(text, true, 8.5f, Theme.P.Muted);
            label.SetBounds(x, y, 300, 18);
            Controls.Add(label);
        }

        private void CreateProject()
        {
            string name = _name.Text.Trim();
            if (name.Length < 2)
            {
                _error.Text = Lang.T("new.errname");
                return;
            }
            NovaProject project = NovaProject.Create(name, _description.Text, _author.Text, _version.Text, _namespace.Text, _selectedTemplate);
            string dir = _output.Text.Trim();
            if (string.IsNullOrEmpty(dir))
            {
                dir = Storage.ProjectsDir;
            }
            project.OutputDirectory = Path.Combine(dir, ProjectData.SafeFile(name), "Build");
            project.FilePath = Path.Combine(dir, ProjectData.SafeFile(name) + ".nbp");
            Project = project;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
