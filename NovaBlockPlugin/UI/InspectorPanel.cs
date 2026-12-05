using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public sealed class InspectorPanel : Panel
    {
        private NovaProject _project;
        private ScriptElement _element;
        private BlockNode _block;
        private int _y;
        private readonly List<Control> _owned = new List<Control>();

        public event Action Changed;
        public event Action DeleteRequested;
        public event Action DuplicateRequested;

        public InspectorPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Surface;
            AutoScroll = true;
            Font = Theme.Ui(9f);
        }

        public void SetContext(NovaProject project, ScriptElement element, BlockNode block)
        {
            _project = project;
            _element = element;
            _block = block;
            Rebuild();
        }

        public void Rebuild()
        {
            SuspendLayout();
            foreach (Control c in _owned)
            {
                Controls.Remove(c);
                c.Dispose();
            }
            _owned.Clear();
            _y = 16;
            Build();
            AutoScrollMinSize = new Size(0, _y + 24);
            ResumeLayout(true);
            Invalidate();
        }

        private void Build()
        {
            if (_project == null)
            {
                AddText(Lang.T("editor.selectelement"), 18, Theme.P.Muted, 9f);
                return;
            }
            if (_block != null)
            {
                BuildBlock();
            }
            else if (_element != null)
            {
                BuildElement();
            }
            else
            {
                BuildProject();
            }
        }

        private void BuildBlock()
        {
            BlockDef def = Catalog.Block(_block.Type);
            if (def == null)
            {
                return;
            }
            AddSection(Lang.T("insp.block"), def.Icon);
            AddTitle(def.Label);
            if (!string.IsNullOrEmpty(def.Hint))
            {
                AddText(def.Hint, 32, Theme.P.Muted, 8.5f);
            }
            _y += 4;

            if (def.Params.Length > 0)
            {
                AddSection(Lang.T("insp.params"), "edit");
                foreach (ParamDef param in def.Params)
                {
                    AddParamField(param);
                }
            }
            if (def.Container)
            {
                AddNote(Lang.T("insp.children") + " : " + _block.Children.Count + (def.HasAlt ? "  ·  " + Lang.T("insp.alt") + " : " + _block.Alt.Count : ""));
            }
            if (def.RequiresPlayer && _element != null && !_element.HasPlayer)
            {
                AddNote(Lang.T("insp.requiresplayer"), Theme.P.Warning);
            }
            if (def.RequiresArgs && _element != null && !_element.HasArgs)
            {
                AddNote(Lang.T("insp.requiresargs"), Theme.P.Warning);
            }

            _y += 10;
            AddButton(Lang.T("btn.duplicate"), "copy", false, () =>
            {
                if (DuplicateRequested != null)
                {
                    DuplicateRequested();
                }
            });
            AddButton(Lang.T("insp.deleteblock"), "trash", true, () =>
            {
                if (DeleteRequested != null)
                {
                    DeleteRequested();
                }
            });
        }

        private void AddParamField(ParamDef param)
        {
            AddLabel(param.Label);
            string value = _block.Get(param.Key);
            switch (param.Kind)
            {
                case ParamKind.Multiline:
                    AddMultiline(value, param.Hint, v => SetParam(param.Key, v));
                    break;
                case ParamKind.Choice:
                {
                    NovaSelect select = new NovaSelect();
                    select.Items = param.Options;
                    int index = Array.IndexOf(param.Options, value);
                    select.SetIndexSilent(index < 0 ? 0 : index);
                    select.SelectedIndexChanged += (s, e) => SetParam(param.Key, select.SelectedItem);
                    AddControl(select, 38, 10);
                    break;
                }
                case ParamKind.Field:
                {
                    List<string> names = new List<string>();
                    foreach (VarDef f in _project.Fields)
                    {
                        names.Add(f.Name);
                    }
                    if (names.Count == 0)
                    {
                        AddNote(Lang.T("editor.nofields"), Theme.P.Warning);
                        break;
                    }
                    NovaSelect select = new NovaSelect();
                    select.Items = names.ToArray();
                    int index = names.IndexOf(value);
                    select.SetIndexSilent(index < 0 ? 0 : index);
                    select.SelectedIndexChanged += (s, e) => SetParam(param.Key, select.SelectedItem);
                    AddControl(select, 38, 10);
                    break;
                }
                case ParamKind.Function:
                {
                    List<string> names = new List<string>();
                    foreach (ScriptElement f in _project.Functions)
                    {
                        names.Add(f.Name);
                    }
                    if (names.Count == 0)
                    {
                        AddNote(Lang.T("insp.none"), Theme.P.Warning);
                        break;
                    }
                    NovaSelect select = new NovaSelect();
                    select.Items = names.ToArray();
                    int index = names.IndexOf(value);
                    select.SetIndexSilent(index < 0 ? 0 : index);
                    select.SelectedIndexChanged += (s, e) => SetParam(param.Key, select.SelectedItem);
                    AddControl(select, 38, 10);
                    break;
                }
                case ParamKind.Number:
                {
                    TextField field = NewField(value, param.Hint);
                    field.Numeric = true;
                    field.ValueChanged += (s, e) => SetParam(param.Key, field.Text);
                    AddControl(field, 38, 10);
                    break;
                }
                default:
                {
                    TextField field = NewField(value, param.Hint);
                    field.ValueChanged += (s, e) => SetParam(param.Key, field.Text);
                    AddControl(field, 38, 10);
                    break;
                }
            }
        }

        private void BuildElement()
        {
            AddSection(Lang.T("insp.element"), ElementIcon(_element));
            AddTitle(ElementTitle(_element));
            _y += 4;

            if (_element.Kind == "event")
            {
                AddLabel(Lang.T("insp.key"));
                NovaSelect select = new NovaSelect();
                List<string> labels = new List<string>();
                int selected = 0;
                for (int i = 0; i < Catalog.Events.Count; i++)
                {
                    labels.Add(Catalog.Events[i].Label);
                    if (Catalog.Events[i].Key == _element.Key)
                    {
                        selected = i;
                    }
                }
                select.Items = labels.ToArray();
                select.SetIndexSilent(selected);
                select.SelectedIndexChanged += (s, e) =>
                {
                    _element.Key = Catalog.Events[select.SelectedIndex].Key;
                    Raise();
                    Rebuild();
                };
                AddControl(select, 38, 12);
            }
            else if (_element.Kind == "command" || _element.Kind == "console")
            {
                AddLabel(Lang.T("insp.name"));
                TextField name = NewField(_element.Kind == "command" ? "/" + _element.CommandText : _element.CommandText, "");
                name.ValueChanged += (s, e) =>
                {
                    string text = name.Text.Trim();
                    if (text.StartsWith("/"))
                    {
                        text = text.Substring(1);
                    }
                    _element.Name = text;
                    Raise();
                };
                AddControl(name, 38, 10);

                AddLabel(Lang.T("insp.description"));
                TextField desc = NewField(_element.Description, Lang.T("insp.description"));
                desc.ValueChanged += (s, e) =>
                {
                    _element.Description = desc.Text;
                    Raise();
                };
                AddControl(desc, 38, 10);

                AddLabel(Lang.T("insp.usage"));
                TextField usage = NewField(_element.Usage, "/" + _element.CommandText);
                usage.ValueChanged += (s, e) =>
                {
                    _element.Usage = usage.Text;
                    Raise();
                };
                AddControl(usage, 38, 10);

                AddLabel(Lang.T("insp.aliases"));
                TextField aliases = NewField(_element.Aliases, "/alias, /a");
                aliases.ValueChanged += (s, e) =>
                {
                    _element.Aliases = aliases.Text;
                    Raise();
                };
                AddControl(aliases, 38, 10);
            }
            else if (_element.Kind == "function")
            {
                AddLabel(Lang.T("insp.name"));
                TextField name = NewField(_element.Name, "GiveReward");
                name.ValueChanged += (s, e) =>
                {
                    _element.Name = name.Text;
                    Raise();
                };
                AddControl(name, 38, 10);

                AddLabel(Lang.T("insp.class"));
                List<string> classes = new List<string>();
                classes.Add(Lang.T("insp.none"));
                classes.AddRange(_project.ClassNames);
                NovaSelect select = new NovaSelect();
                select.Items = classes.ToArray();
                int index = classes.IndexOf(_element.ClassName);
                select.SetIndexSilent(index < 0 ? 0 : index);
                select.SelectedIndexChanged += (s, e) =>
                {
                    _element.ClassName = select.SelectedIndex <= 0 ? "" : select.SelectedItem;
                    Raise();
                };
                AddControl(select, 38, 10);
            }
            else if (_element.Kind == "class")
            {
                AddLabel(Lang.T("insp.name"));
                TextField name = NewField(_element.Name, "Utils");
                name.ValueChanged += (s, e) =>
                {
                    _element.Name = name.Text;
                    Raise();
                };
                AddControl(name, 38, 10);
                AddNote(Lang.Pick("Les fonctions assignées à cette classe deviennent des méthodes de la classe.", "Functions assigned to this class become methods of the class."));
            }

            _y += 12;
            AddButton(Lang.T("insp.deleteelement"), "trash", true, () =>
            {
                if (DeleteRequested != null)
                {
                    DeleteRequested();
                }
            });
        }

        private void BuildProject()
        {
            AddSection(Lang.T("nav.project"), "folder");
            AddStats();
            AddLabel(Lang.T("new.name"));
            TextField name = NewField(_project.Name, "MonPlugin");
            name.ValueChanged += (s, e) =>
            {
                _project.Name = name.Text;
                _project.Namespace = ProjectData.SafeIdent(name.Text);
                Raise();
            };
            AddControl(name, 38, 10);

            AddLabel(Lang.T("new.description"));
            TextField desc = NewField(_project.Description, Lang.T("new.descriptionhint"));
            desc.ValueChanged += (s, e) =>
            {
                _project.Description = desc.Text;
                Raise();
            };
            AddControl(desc, 38, 10);

            AddLabel(Lang.T("new.author"));
            TextField author = NewField(_project.Author, "@snoxi_dev");
            author.ValueChanged += (s, e) =>
            {
                _project.Author = author.Text;
                Raise();
            };
            AddControl(author, 38, 10);

            AddLabel(Lang.T("new.version"));
            TextField version = NewField(_project.Version, "1.0.0");
            version.ValueChanged += (s, e) =>
            {
                _project.Version = version.Text;
                Raise();
            };
            AddControl(version, 38, 10);

            AddLabel(Lang.T("new.namespace"));
            TextField ns = NewField(_project.Namespace, "MonPlugin");
            ns.ValueChanged += (s, e) =>
            {
                _project.Namespace = ns.Text;
                Raise();
            };
            AddControl(ns, 38, 14);

            AddSection(Lang.T("editor.fields"), "variable");
            AddNote(Lang.T("editor.nofields"));
            for (int i = 0; i < _project.Fields.Count; i++)
            {
                VarDef field = _project.Fields[i];
                int index = i;
                Panel row = new Panel();
                row.Height = 76;
                row.BackColor = Theme.P.Surface;
                TextField nameField = new TextField();
                nameField.Text = field.Name;
                nameField.Placeholder = Lang.T("editor.fieldname");
                nameField.SetBounds(0, 0, 150, 34);
                nameField.ValueChanged += (s, e) => { field.Name = nameField.Text; Raise(); };
                NovaSelect type = new NovaSelect();
                type.Items = new[] { "int", "double", "string", "bool" };
                type.SetIndexSilent(Math.Max(0, Array.IndexOf(type.Items, field.Type)));
                type.SetBounds(156, 0, 90, 34);
                type.SelectedIndexChanged += (s, e) => { field.Type = type.SelectedItem; field.Value = DefaultFor(field.Type); Raise(); };
                IconButton remove = new IconButton();
                remove.Icon = "trash";
                remove.Danger = true;
                remove.Width = 32;
                remove.Height = 32;
                remove.SetBounds(252, 1, 32, 32);
                remove.Click += (s, e) =>
                {
                    _project.Fields.RemoveAt(index);
                    Raise();
                    Rebuild();
                };
                TextField value = new TextField();
                value.Text = field.Value;
                value.Placeholder = Lang.T("editor.fieldvalue");
                value.SetBounds(0, 40, 246, 32);
                value.ValueChanged += (s, e) => { field.Value = value.Text; Raise(); };
                row.Controls.Add(nameField);
                row.Controls.Add(type);
                row.Controls.Add(remove);
                row.Controls.Add(value);
                AddControl(row, 76, 4);
            }

            NovaButton add = new NovaButton();
            add.Text = Lang.T("editor.addfield");
            add.Icon = "plus";
            add.Variant = ButtonVariant.Secondary;
            add.Height = 34;
            add.Click += (s, e) =>
            {
                _project.Fields.Add(new VarDef { Name = "nouvelleValeur", Type = "int", Value = "0" });
                Raise();
                Rebuild();
            };
            AddControl(add, 34, 20);
        }

        private void AddStats()
        {
            int events = 0;
            int commands = 0;
            foreach (ScriptElement element in _project.Elements)
            {
                if (element.Kind == "event")
                {
                    events++;
                }
                else if (element.Kind == "command" || element.Kind == "console")
                {
                    commands++;
                }
            }
            Panel row = new Panel();
            row.BackColor = Theme.P.Surface;
            int width = Math.Max(60, (ContentWidth - 12) / 3);
            Chip eventChip = new Chip { Text = events.ToString(), Icon = "bolt", Tint = Color.FromArgb(52, 211, 153), Width = width, Height = 26, Font = Theme.Ui(8.2f, true) };
            Chip commandChip = new Chip { Text = commands.ToString(), Icon = "terminal", Tint = Color.FromArgb(42, 214, 236), Width = width, Height = 26, Font = Theme.Ui(8.2f, true) };
            Chip blockChip = new Chip { Text = _project.BlockCount.ToString(), Icon = "layers", Tint = Color.FromArgb(124, 92, 255), Width = width, Height = 26, Font = Theme.Ui(8.2f, true) };
            eventChip.SetBounds(0, 0, width, 26);
            commandChip.SetBounds(width + 6, 0, width, 26);
            blockChip.SetBounds((width + 6) * 2, 0, width, 26);
            row.Controls.Add(eventChip);
            row.Controls.Add(commandChip);
            row.Controls.Add(blockChip);
            AddControl(row, 26, 14);
        }

        private static string DefaultFor(string type)
        {
            if (type == "string")
            {
                return "";
            }
            if (type == "bool")
            {
                return "false";
            }
            return "0";
        }

        private void SetParam(string key, string value)
        {
            if (_block == null)
            {
                return;
            }
            _block.Params[key] = value;
            Raise();
        }

        private void Raise()
        {
            if (Changed != null)
            {
                Changed();
            }
        }

        private int ContentWidth
        {
            get { return Math.Max(120, Width - 32 - (AutoScrollMinSize.Height > Height ? 18 : 0)); }
        }

        private void AddSection(string text, string icon)
        {
            SectionLabel label = new SectionLabel();
            label.Text = text;
            label.Icon = icon;
            label.SetBounds(16, _y, ContentWidth, 20);
            _owned.Add(label);
            Controls.Add(label);
            _y += 26;
        }

        private void AddTitle(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.Ui(12f, true);
            label.ForeColor = Theme.P.Text;
            label.BackColor = Theme.P.Surface;
            label.SetBounds(16, _y, ContentWidth, 26);
            _owned.Add(label);
            Controls.Add(label);
            _y += 28;
        }

        private void AddLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.Ui(8.5f, true);
            label.ForeColor = Theme.P.Muted;
            label.BackColor = Theme.P.Surface;
            label.SetBounds(16, _y, ContentWidth, 18);
            _owned.Add(label);
            Controls.Add(label);
            _y += 20;
        }

        private void AddText(string text, int height, Color color, float size)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.Ui(size);
            label.ForeColor = color;
            label.BackColor = Theme.P.Surface;
            label.SetBounds(16, _y, ContentWidth, height);
            _owned.Add(label);
            Controls.Add(label);
            _y += height + 6;
        }

        private void AddNote(string text, Color? color = null)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.Ui(8.5f);
            label.ForeColor = color ?? Theme.P.Muted;
            label.BackColor = Theme.P.Surface;
            label.SetBounds(16, _y, ContentWidth, 34);
            _owned.Add(label);
            Controls.Add(label);
            _y += 38;
        }

        private TextField NewField(string value, string placeholder)
        {
            TextField field = new TextField();
            field.Text = value ?? "";
            field.Placeholder = placeholder ?? "";
            return field;
        }

        private void AddMultiline(string value, string placeholder, Action<string> onChange)
        {
            TextField field = new TextField();
            field.Multiline = true;
            field.Text = value ?? "";
            field.Placeholder = placeholder ?? "";
            field.ValueChanged += (s, e) => onChange(field.Text);
            AddControl(field, 92, 10);
        }

        private void AddControl(Control control, int height, int gap)
        {
            control.SetBounds(16, _y, ContentWidth, height);
            control.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            _owned.Add(control);
            Controls.Add(control);
            _y += height + gap;
        }

        private void AddButton(string text, string icon, bool danger, Action action)
        {
            NovaButton button = new NovaButton();
            button.Text = text;
            button.Icon = icon;
            button.Variant = danger ? ButtonVariant.Danger : ButtonVariant.Secondary;
            button.Height = 36;
            button.Click += (s, e) => action();
            AddControl(button, 36, 8);
        }

        private static string ElementIcon(ScriptElement element)
        {
            if (element.Kind == "command" || element.Kind == "console")
            {
                return "terminal";
            }
            if (element.Kind == "function")
            {
                return "function";
            }
            if (element.Kind == "class")
            {
                return "layers";
            }
            EventDef def = Catalog.Event(element.Key);
            return def != null ? def.Icon : "bolt";
        }

        private static string ElementTitle(ScriptElement element)
        {
            if (element.Kind == "command")
            {
                return "/" + element.CommandText;
            }
            if (element.Kind == "console")
            {
                return element.CommandText;
            }
            if (element.Kind == "function")
            {
                return element.Name + "()";
            }
            if (element.Kind == "class")
            {
                return element.Name;
            }
            EventDef def = Catalog.Event(element.Key);
            return def != null ? def.Label : element.Key;
        }
    }
}
