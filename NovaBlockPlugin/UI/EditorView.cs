using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public sealed class ElementTabs : AnimControl
    {
        private readonly List<ScriptElement> _items = new List<ScriptElement>();
        private readonly List<RectangleF> _rects = new List<RectangleF>();
        private int _hover = -1;
        private float _offset;
        private float _total;
        private RectangleF _addRect;

        public string ActiveId = "";

        public event Action<ScriptElement> ElementSelected;
        public event Action AddRequested;

        public ElementTabs()
        {
            Height = 38;
            Cursor = Cursors.Default;
            BackColor = Theme.P.Bg;
        }

        public void SetData(NovaProject project, string activeId)
        {
            _items.Clear();
            if (project != null)
            {
                _items.AddRange(project.Elements);
            }
            ActiveId = activeId ?? "";
            Invalidate();
        }

        private void LayoutTabs()
        {
            _rects.Clear();
            float x = 10 - _offset;
            Font font = Theme.Ui(8.6f, true);
            foreach (ScriptElement element in _items)
            {
                string title = TabTitle(element);
                int width = Math.Min(196, 38 + TextRenderer.MeasureText(title, font).Width);
                _rects.Add(new RectangleF(x, 5, width, 30));
                x += width + 4;
            }
            _total = x + _offset + 60;
            float max = Math.Max(0, _total - Width);
            if (_offset > max)
            {
                _offset = max;
                LayoutTabs();
                return;
            }
            _addRect = new RectangleF(Width - 40, 6, 28, 28);
        }

        public void ScrollToActive()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == ActiveId && i < _rects.Count)
                {
                    RectangleF rect = _rects[i];
                    if (rect.X < 10)
                    {
                        _offset += rect.X - 10;
                        _offset = Math.Max(0, _offset);
                    }
                    else if (rect.Right > Width - 52)
                    {
                        _offset += rect.Right - (Width - 52);
                    }
                    LayoutTabs();
                    Invalidate();
                    return;
                }
            }
        }

        private static string TabTitle(ScriptElement element)
        {
            string title;
            if (element.Kind == "command")
            {
                title = "/" + element.CommandText;
            }
            else if (element.Kind == "console")
            {
                title = element.CommandText;
            }
            else if (element.Kind == "function")
            {
                title = element.Name + "()";
            }
            else if (element.Kind == "class")
            {
                title = element.Name;
            }
            else
            {
                EventDef def = Catalog.Event(element.Key);
                title = def != null ? def.Label : element.Key;
            }
            if (title.Length > 26)
            {
                title = title.Substring(0, 25) + "…";
            }
            return title;
        }

        public static string TabIcon(ScriptElement element)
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

        public static Color TabTint(ScriptElement element)
        {
            switch (element.Kind)
            {
                case "command": return Color.FromArgb(42, 214, 236);
                case "console": return Color.FromArgb(42, 214, 236);
                case "function": return Color.FromArgb(245, 183, 89);
                case "class": return Color.FromArgb(52, 211, 153);
                default:
                    EventDef def = Catalog.Event(element.Key);
                    if (def == null)
                    {
                        return Color.FromArgb(124, 92, 255);
                    }
                    if (def.Key == "spawn") return Color.FromArgb(52, 211, 153);
                    if (def.Key == "death" || def.Key == "kill") return Color.FromArgb(240, 91, 108);
                    if (def.Key == "money") return Color.FromArgb(245, 183, 89);
                    return Color.FromArgb(124, 92, 255);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            LayoutTabs();
            using (SolidBrush brush = new SolidBrush(Theme.P.Bg))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }
            g.SetClip(new RectangleF(0, 0, Math.Max(0, Width - 48), Height));
            for (int i = 0; i < _items.Count && i < _rects.Count; i++)
            {
                RectangleF r = _rects[i];
                if (r.Right < 0 || r.X > Width)
                {
                    continue;
                }
                bool active = _items[i].Id == ActiveId;
                bool hover = i == _hover && !active;
                if (active)
                {
                    Theme.FillRound(g, new RectangleF(r.X, r.Y, r.Width, r.Height + 2), 8, Theme.P.Surface);
                    Theme.FillRound(g, new RectangleF(r.X + 10, r.Y, r.Width - 20, 2), 1, TabTint(_items[i]));
                }
                else if (hover)
                {
                    Theme.FillRound(g, r, 8, Theme.Alpha(Theme.P.Text, Theme.Mode == ThemeMode.Dark ? 14 : 8));
                }
                Color tint = active ? TabTint(_items[i]) : Theme.P.Muted;
                IconSvg.Draw(g, TabIcon(_items[i]), new RectangleF(r.X + 10, r.Y + 9, 12, 12), tint, 1.6f);
                using (SolidBrush brush = new SolidBrush(active ? Theme.P.Text : Theme.P.Muted))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                {
                    g.DrawString(TabTitle(_items[i]), Theme.Ui(8.6f, true), brush, new RectangleF(r.X + 27, r.Y, r.Width - 33, r.Height), sf);
                }
            }
            g.ResetClip();

            Theme.FillRound(g, _addRect, 8, Hovering ? Theme.Alpha(Theme.P.Accent, 40) : Theme.Alpha(Theme.P.Text, Theme.Mode == ThemeMode.Dark ? 12 : 8));
            IconSvg.Draw(g, "plus", new RectangleF(_addRect.X + 8, _addRect.Y + 8, 12, 12), Theme.P.Accent, 2f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hover = -1;
            if (!_addRect.Contains(e.Location))
            {
                for (int i = 0; i < _rects.Count; i++)
                {
                    if (_rects[i].Contains(e.Location))
                    {
                        hover = i;
                        break;
                    }
                }
            }
            if (hover != _hover)
            {
                _hover = hover;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_addRect.Contains(e.Location))
            {
                if (AddRequested != null)
                {
                    AddRequested();
                }
                return;
            }
            for (int i = 0; i < _rects.Count; i++)
            {
                if (_rects[i].Contains(e.Location) && i < _items.Count)
                {
                    if (ElementSelected != null)
                    {
                        ElementSelected(_items[i]);
                    }
                    return;
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float max = Math.Max(0, _total - Width);
            _offset = Math.Max(0, Math.Min(max, _offset - e.Delta / 2));
            Invalidate();
        }
    }

    public sealed class EditorView : Control
    {
        public NovaProject Project;
        public readonly PalettePanel Palette;
        public readonly BlockCanvas Canvas;
        public readonly InspectorPanel Inspector;
        public readonly CodePanel Code;
        public readonly ElementTabs Tabs;

        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly Chip _eventChip;
        private readonly Chip _commandChip;
        private readonly Chip _blockChip;
        private bool _codeVisible;

        public event Action ProjectChanged;
        public event Action<string> Status;

        public EditorView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Bg;

            Palette = new PalettePanel();
            Canvas = new BlockCanvas();
            Inspector = new InspectorPanel();
            Code = new CodePanel();
            Tabs = new ElementTabs();
            Controls.Add(Palette);
            Controls.Add(Inspector);
            Controls.Add(Canvas);
            Controls.Add(Code);
            Controls.Add(Tabs);

            _title = UiKit.MakeLabel("Script", true, 10.5f);
            _subtitle = UiKit.MakeLabel("", false, 8.4f, Theme.P.Muted);
            _eventChip = new Chip { Icon = "bolt", Text = "0", Tint = Color.FromArgb(52, 211, 153), Width = 58, Height = 24 };
            _commandChip = new Chip { Icon = "terminal", Text = "0", Tint = Color.FromArgb(42, 214, 236), Width = 58, Height = 24 };
            _blockChip = new Chip { Icon = "layers", Text = "0", Tint = Color.FromArgb(124, 92, 255), Width = 58, Height = 24 };

            Controls.Add(_title);
            Controls.Add(_subtitle);
            Controls.Add(_eventChip);
            Controls.Add(_commandChip);
            Controls.Add(_blockChip);

            Canvas.SelectionChanged += OnSelectionChanged;
            Canvas.ModelChanged += OnModelChanged;
            Canvas.AddElementRequested += () => ShowAddMenu(Canvas);
            Inspector.Changed += OnInspectorChanged;
            Inspector.DeleteRequested += OnDeleteSelected;
            Inspector.DuplicateRequested += OnDuplicateSelected;
            Palette.AddBlock += OnAddBlock;
            Tabs.ElementSelected += element =>
            {
                Canvas.Select(element, null);
                Canvas.ScrollTo(element);
            };
            Tabs.AddRequested += () => ShowAddMenu(Tabs);
            Code.Visible = false;
        }

        public bool CodeVisible
        {
            get { return _codeVisible; }
            set
            {
                _codeVisible = value;
                Code.Visible = value;
                PerformLayout();
                if (value)
                {
                    RefreshCode();
                }
            }
        }

        public void SetProject(NovaProject project)
        {
            Project = project;
            Palette.Context = null;
            Canvas.SetProject(project);
            Inspector.SetContext(project, null, null);
            RefreshCounters();
            RefreshCode();
            PerformLayout();
        }

        public void RefreshAll()
        {
            Canvas.Relayout();
            Inspector.SetContext(Project, Canvas.SelectedElement, Canvas.SelectedBlock);
            RefreshCounters();
            RefreshCode();
        }

        public void RefreshCode()
        {
            if (Project == null)
            {
                Code.Code = "";
                return;
            }
            bool usesDelay;
            Code.Code = Generator.Generate(Project, out usesDelay);
        }

        private void RefreshCounters()
        {
            if (Project == null)
            {
                return;
            }
            int events = 0;
            int commands = 0;
            foreach (ScriptElement e in Project.Elements)
            {
                if (e.Kind == "event")
                {
                    events++;
                }
                else if (e.Kind == "command" || e.Kind == "console")
                {
                    commands++;
                }
            }
            _eventChip.Text = events.ToString();
            _commandChip.Text = commands.ToString();
            _blockChip.Text = Project.BlockCount.ToString();
            _subtitle.Text = Project.ClassName + "  ·  " + Project.Elements.Count + " " + Lang.T("home.stat.elements") + "  ·  " + Project.BlockCount + " " + Lang.T("status.blocks");
            _title.Text = Lang.T("editor.script");
            Tabs.SetData(Project, Canvas.SelectedElement != null ? Canvas.SelectedElement.Id : null);
            Tabs.ScrollToActive();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int width = Width;
            int height = Height;
            if (width <= 0 || height <= 0)
            {
                return;
            }
            int paletteWidth = 268;
            int inspectorWidth = 316;
            int tabsHeight = 38;
            int barHeight = 44;
            int top = tabsHeight + barHeight;
            int codeHeight = _codeVisible ? Math.Min(280, Math.Max(160, (height - top) / 3)) : 0;

            Palette.SetBounds(0, 0, paletteWidth, height);
            Inspector.SetBounds(width - inspectorWidth, 0, inspectorWidth, height);

            int cx = paletteWidth;
            int cw = Math.Max(220, width - paletteWidth - inspectorWidth);
            Tabs.SetBounds(cx, 0, cw, tabsHeight);

            _title.SetBounds(cx + 16, tabsHeight + 10, 170, 20);
            _subtitle.SetBounds(cx + 16, tabsHeight + 27, Math.Max(80, cw - 300), 16);

            int chipRight = cx + cw - 14;
            _blockChip.SetBounds(chipRight - 58, tabsHeight + 9, 58, 24);
            _commandChip.SetBounds(chipRight - 122, tabsHeight + 9, 58, 24);
            _eventChip.SetBounds(chipRight - 186, tabsHeight + 9, 58, 24);

            Canvas.SetBounds(cx, top, cw, Math.Max(80, height - top - codeHeight));
            Code.SetBounds(cx + 14, height - codeHeight + 6, cw - 28, Math.Max(80, codeHeight - 14));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.Bg))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            int cx = Palette.Width;
            int cw = Math.Max(200, Width - Palette.Width - Inspector.Width);
            using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(brush, cx, 38, cw, 44);
            }
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                g.DrawLine(pen, cx, 82, cx + cw, 82);
                g.DrawLine(pen, Width - Inspector.Width - 1, 0, Width - Inspector.Width - 1, Height);
            }
            if (_codeVisible)
            {
                using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
                {
                    g.DrawLine(pen, cx, Height - Code.Height - 8, cx + cw, Height - Code.Height - 8);
                }
            }
        }

        private void OnSelectionChanged()
        {
            Palette.Context = Canvas.SelectedElement;
            Palette.RefreshContext();
            Inspector.SetContext(Project, Canvas.SelectedElement, Canvas.SelectedBlock);
            Tabs.SetData(Project, Canvas.SelectedElement != null ? Canvas.SelectedElement.Id : null);
            Tabs.ScrollToActive();
            Tabs.Invalidate();
        }

        private void OnModelChanged()
        {
            RefreshCounters();
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private void OnInspectorChanged()
        {
            Canvas.Relayout();
            RefreshCounters();
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private void OnDeleteSelected()
        {
            if (Canvas.SelectedBlock != null)
            {
                Canvas.DeleteSelected();
                Inspector.SetContext(Project, Canvas.SelectedElement, null);
                return;
            }
            if (Canvas.SelectedElement != null)
            {
                ScriptElement element = Canvas.SelectedElement;
                Project.Elements.Remove(element);
                Canvas.Select(null, null);
                Canvas.Relayout();
                RefreshCode();
                RefreshCounters();
                if (ProjectChanged != null)
                {
                    ProjectChanged();
                }
            }
        }

        private void OnDuplicateSelected()
        {
            Canvas.DuplicateSelected();
        }

        private void OnAddBlock(string type)
        {
            if (Project == null || Project.Elements.Count == 0)
            {
                if (Status != null)
                {
                    Status(Lang.T("editor.empty.body"));
                }
                return;
            }
            Canvas.AddBlock(type);
            Canvas.Focus();
        }

        private void ShowAddMenu(Control anchor)
        {
            if (Project == null)
            {
                return;
            }
            ContextMenuStrip menu = Menu.New();
            ToolStripMenuItem events = Menu.Sub(menu, Lang.T("editor.event"), "bolt");
            foreach (EventDef def in Catalog.Events)
            {
                EventDef captured = def;
                bool exists = false;
                foreach (ScriptElement element in Project.Elements)
                {
                    if (element.Kind == "event" && element.Key == captured.Key)
                    {
                        exists = true;
                        break;
                    }
                }
                ToolStripMenuItem item = Menu.Item(events, def.Label + (exists ? "  ·" : ""), def.Icon, () => AddEvent(captured.Key));
                item.Enabled = true;
            }
            ToolStripMenuItem command = Menu.Sub(menu, Lang.T("editor.command"), "terminal");
            Menu.Item(command, Lang.T("editor.command"), "terminal", () => AddCommand("command"));
            ToolStripMenuItem console = Menu.Sub(menu, Lang.T("editor.console"), "server");
            Menu.Item(console, Lang.T("editor.console"), "server", () => AddCommand("console"));
            ToolStripMenuItem function = Menu.Sub(menu, Lang.T("editor.function"), "function");
            Menu.Item(function, Lang.T("editor.function"), "function", AddFunction);
            ToolStripMenuItem cls = Menu.Sub(menu, Lang.T("editor.class"), "layers");
            Menu.Item(cls, Lang.T("editor.class"), "layers", AddClass);

            if (anchor == Tabs)
            {
                menu.Show(Tabs, new Point(Math.Max(0, Tabs.Width - 280), Tabs.Height + 2));
            }
            else if (anchor == Canvas)
            {
                menu.Show(Canvas, new Point(40, 90));
            }
            else
            {
                menu.Show(anchor, new Point(0, anchor.Height + 4));
            }
        }

        private void AddEvent(string key)
        {
            foreach (ScriptElement existing in Project.Elements)
            {
                if (existing.Kind == "event" && existing.Key == key)
                {
                    Canvas.Select(existing, null);
                    Canvas.ScrollTo(existing);
                    if (Status != null)
                    {
                        Status(Lang.T("editor.existsevent"));
                    }
                    return;
                }
            }
            ScriptElement element = new ScriptElement { Kind = "event", Key = key };
            Project.Elements.Add(element);
            Canvas.SetProject(Project);
            Canvas.Select(element, null);
            Canvas.ScrollTo(element);
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private void AddCommand(string kind)
        {
            string baseName = kind == "command" ? "ma-commande" : "ma-commande-console";
            string name = baseName;
            int n = 2;
            while (NameTaken(name))
            {
                name = baseName + "-" + n;
                n++;
            }
            ScriptElement element = new ScriptElement
            {
                Kind = kind,
                Name = name,
                Description = kind == "command" ? "Ma commande" : "Ma commande console",
                Usage = "/" + name
            };
            Project.Elements.Add(element);
            Canvas.SetProject(Project);
            Canvas.Select(element, null);
            Canvas.ScrollTo(element);
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private void AddFunction()
        {
            string name = "maFonction";
            int n = 2;
            while (FunctionTaken(name))
            {
                name = "maFonction" + n;
                n++;
            }
            ScriptElement element = new ScriptElement { Kind = "function", Name = name };
            Project.Elements.Add(element);
            Canvas.SetProject(Project);
            Canvas.Select(element, null);
            Canvas.ScrollTo(element);
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private void AddClass()
        {
            string name = "Utils";
            int n = 2;
            while (Project.ClassNames.Contains(name))
            {
                name = "Utils" + n;
                n++;
            }
            ScriptElement element = new ScriptElement { Kind = "class", Name = name };
            Project.Elements.Add(element);
            Canvas.SetProject(Project);
            Canvas.Select(element, null);
            Canvas.ScrollTo(element);
            RefreshCode();
            if (ProjectChanged != null)
            {
                ProjectChanged();
            }
        }

        private bool NameTaken(string name)
        {
            foreach (ScriptElement e in Project.Elements)
            {
                if (e.IsCommand && string.Equals(e.CommandText, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private bool FunctionTaken(string name)
        {
            foreach (ScriptElement e in Project.Elements)
            {
                if (e.Kind == "function" && string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
