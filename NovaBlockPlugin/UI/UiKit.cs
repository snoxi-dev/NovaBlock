using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.UI
{
    public abstract class AnimControl : Control
    {
        protected float Hover;
        protected bool Hovering;
        protected bool Pressed;

        protected AnimControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.Ui(9.5f);
            Cursor = Cursors.Hand;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Anim.Tick += HandleTick;
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Anim.Tick -= HandleTick;
            base.OnHandleDestroyed(e);
        }

        private void HandleTick()
        {
            if (!IsHandleCreated || IsDisposed)
            {
                return;
            }
            float target = Hovering && Enabled ? 1f : 0f;
            bool changed = false;
            if (Math.Abs(Hover - target) > 0.005f)
            {
                Hover += (target - Hover) * 0.22f;
                changed = true;
            }
            else
            {
                Hover = target;
            }
            bool repaint = OnAnimTick();
            if (changed || repaint || Continuous)
            {
                Invalidate();
            }
        }

        protected virtual bool Continuous
        {
            get { return false; }
        }

        protected virtual bool OnAnimTick()
        {
            return false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            Hovering = true;
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Hovering = false;
            Pressed = false;
            base.OnMouseLeave(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected Color HoverMix(Color from, Color to)
        {
            return Theme.Mix(from, to, Hover * 0.55);
        }
    }

    public enum ButtonVariant
    {
        Primary,
        Secondary,
        Ghost,
        Danger,
        Success
    }

    public sealed class NovaButton : AnimControl
    {
        public string Icon = "";
        public ButtonVariant Variant = ButtonVariant.Secondary;
        public int Radius = 10;
        public bool Accent = true;
        public string AnimIcon = "";

        public NovaButton()
        {
            Height = 36;
            Width = 120;
            Font = Theme.Ui(9.5f, true);
        }

        protected override bool Continuous
        {
            get { return !string.IsNullOrEmpty(AnimIcon); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color bg;
            Color fg;
            Color border = Color.Empty;
            switch (Variant)
            {
                case ButtonVariant.Primary:
                    bg = HoverMix(Theme.P.Accent, Color.White);
                    if (Pressed)
                    {
                        bg = Theme.Mix(Theme.P.Accent, Color.Black, 0.12);
                    }
                    fg = Color.White;
                    break;
                case ButtonVariant.Danger:
                    bg = Theme.Mix(Theme.P.Card, Theme.P.Danger, 0.14 + Hover * 0.1);
                    fg = Theme.P.Danger;
                    border = Theme.Alpha(Theme.P.Danger, 90);
                    break;
                case ButtonVariant.Success:
                    bg = Theme.Mix(Theme.P.Card, Theme.P.Success, 0.16 + Hover * 0.1);
                    fg = Theme.P.Success;
                    border = Theme.Alpha(Theme.P.Success, 90);
                    break;
                case ButtonVariant.Ghost:
                    bg = Theme.Alpha(Theme.P.Card, (int)(Hover * 210));
                    fg = Theme.P.Text;
                    break;
                default:
                    bg = Theme.Mix(Theme.P.Card, Theme.P.CardHover, 0.4 + Hover * 0.6);
                    fg = Theme.P.Text;
                    border = Theme.P.Border;
                    break;
            }
            if (!Enabled)
            {
                bg = Theme.Alpha(Theme.P.Card, 90);
                fg = Theme.P.Muted;
            }
            FillCard(g, r, bg, border);
            float iconSize = Math.Min(18f, Height - 14f);
            float totalWidth = 0;
            SizeF textSize = string.IsNullOrEmpty(Text) ? SizeF.Empty : g.MeasureString(Text, Font);
            if (!string.IsNullOrEmpty(Icon))
            {
                totalWidth += iconSize;
                if (!string.IsNullOrEmpty(Text))
                {
                    totalWidth += 8;
                }
            }
            totalWidth += textSize.Width;
            float startX = (Width - totalWidth) / 2f;
            if (!string.IsNullOrEmpty(Icon))
            {
                RectangleF box = new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize);
                IconSvg.Draw(g, Icon, box, fg, 1.7f, Anim.Time, AnimIcon);
                startX += iconSize + 8;
            }
            if (!string.IsNullOrEmpty(Text))
            {
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (SolidBrush brush = new SolidBrush(fg))
                {
                    g.DrawString(Text, Font, brush, new RectangleF(startX, 0, Width - startX + 2, Height), sf);
                }
            }
        }

        private void FillCard(Graphics g, RectangleF r, Color bg, Color border)
        {
            if (Variant == ButtonVariant.Primary)
            {
                Color glow = Theme.Alpha(Theme.P.Accent, 34);
                for (int i = 4; i >= 1; i--)
                {
                    Theme.FillRound(g, new RectangleF(r.X - i, r.Y - i + 1, r.Width + i * 2, r.Height + i * 2), Radius + i, glow);
                }
            }
            Theme.FillRound(g, r, Radius, bg);
            if (border != Color.Empty)
            {
                Theme.StrokeRound(g, r, Radius, border, 1f);
            }
        }
    }

    public sealed class IconButton : AnimControl
    {
        public string Icon = "";
        public bool Active;
        public bool Danger;
        public int Radius = 9;
        public float IconSize = 18f;
        public string AnimIcon = "";
        private readonly ToolTip _tip = new ToolTip();

        public IconButton()
        {
            Width = 34;
            Height = 34;
        }

        public void SetTip(string text)
        {
            _tip.SetToolTip(this, text);
        }

        protected override bool Continuous
        {
            get { return !string.IsNullOrEmpty(AnimIcon); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fg = Danger ? Theme.P.Danger : (Active ? Theme.P.Accent : Theme.P.Muted);
            if (Hovering)
            {
                fg = Danger ? Theme.P.Danger : (Active ? Theme.P.Accent : Theme.P.Text);
            }
            Color bg = Color.Transparent;
            if (Active)
            {
                bg = Theme.Alpha(Theme.P.Accent, 28 + (int)(Hover * 22));
            }
            else if (Hover > 0.01f)
            {
                bg = Theme.Alpha(Danger ? Theme.P.Danger : Theme.P.Text, (int)(18 * Hover));
            }
            if (bg != Color.Transparent)
            {
                Theme.FillRound(g, r, Radius, bg);
            }
            if (Active)
            {
                Theme.StrokeRound(g, r, Radius, Theme.Alpha(Theme.P.Accent, 80), 1f);
            }
            float size = Math.Min(IconSize, Math.Min(Width, Height) - 8);
            RectangleF box = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
            IconSvg.Draw(g, Icon, box, Enabled ? fg : Theme.P.Muted, 1.8f, Anim.Time, AnimIcon);
        }
    }

    public sealed class NovaToggle : AnimControl
    {
        private bool _checked;
        public bool ShowLabel = true;

        public NovaToggle()
        {
            Height = 28;
            Width = 120;
            Font = Theme.Ui(9.5f);
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                {
                    return;
                }
                _checked = value;
                Invalidate();
                if (CheckedChanged != null)
                {
                    CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public event EventHandler CheckedChanged;

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            float h = 22f;
            float w = 40f;
            float y = (Height - h) / 2f;
            Color track = _checked ? HoverMix(Theme.P.Accent, Color.White) : Theme.Mix(Theme.P.Field, Theme.P.Border, 0.7);
            Theme.FillRound(g, new RectangleF(1, y, w, h), h / 2f, track);
            if (!_checked)
            {
                Theme.StrokeRound(g, new RectangleF(1, y, w, h), h / 2f, Theme.P.Border, 1f);
            }
            float knob = h - 6f;
            float kx = _checked ? 1 + w - knob - 3 : 4;
            Theme.FillRound(g, new RectangleF(kx, y + 3, knob, knob), knob / 2f, Color.White);
            if (ShowLabel)
            {
                using (SolidBrush brush = new SolidBrush(Theme.P.Text))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(Text, Font, brush, new RectangleF(w + 12, 0, Width - w - 14, Height), sf);
                }
            }
        }
    }

    public sealed class TextField : Control
    {
        private readonly TextBox _box = new TextBox();
        public string LeadingIcon = "";
        public string Placeholder = "";
        public bool Multiline;
        public bool Numeric;
        private bool _focused;

        public TextField()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 38;
            Cursor = Cursors.IBeam;
            _box.BorderStyle = BorderStyle.None;
            _box.Font = Theme.Ui(10f);
            _box.BackColor = Theme.P.Field;
            _box.ForeColor = Theme.P.Text;
            _box.TextChanged += (s, e) =>
            {
                Invalidate();
                if (ValueChanged != null)
                {
                    ValueChanged(this, EventArgs.Empty);
                }
            };
            _box.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            _box.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            _box.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && !Multiline)
                {
                    e.SuppressKeyPress = true;
                }
            };
            Controls.Add(_box);
        }

        public event EventHandler ValueChanged;

        public TextBox Inner
        {
            get { return _box; }
        }

        public override string Text
        {
            get { return _box.Text; }
            set { _box.Text = value ?? ""; }
        }

        public void FocusInput()
        {
            _box.Focus();
        }

        public void ApplyTheme()
        {
            _box.BackColor = Theme.P.Field;
            _box.ForeColor = Theme.P.Text;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _box.Focus();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _box.Focus();
        }

        private void LayoutBox()
        {
            int left = string.IsNullOrEmpty(LeadingIcon) ? 12 : 36;
            int top = Multiline ? 10 : (Height - _box.PreferredHeight) / 2;
            if (_box.Bounds.X != left || _box.Bounds.Y != top)
            {
                _box.SetBounds(left, top, Math.Max(10, Width - left - 12), Multiline ? Math.Max(20, Height - 20) : _box.PreferredHeight);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, r, 9f, Theme.P.Field);
            Theme.StrokeRound(g, r, 9f, _focused ? Theme.Alpha(Theme.P.Accent, 190) : Theme.P.Border, _focused ? 1.5f : 1f);
            if (!string.IsNullOrEmpty(LeadingIcon))
            {
                IconSvg.Draw(g, LeadingIcon, new RectangleF(11, (Height - 16) / 2f, 16, 16), _focused ? Theme.P.Accent : Theme.P.Muted, 1.7f);
            }
            if (string.IsNullOrEmpty(_box.Text) && !string.IsNullOrEmpty(Placeholder))
            {
                int left = string.IsNullOrEmpty(LeadingIcon) ? 13 : 37;
                using (SolidBrush brush = new SolidBrush(Theme.Alpha(Theme.P.Muted, 200)))
                {
                    if (Multiline)
                    {
                        g.DrawString(Placeholder, Theme.Ui(9.5f), brush, new RectangleF(left, 10, Width - left - 12, Height - 18));
                    }
                    else
                    {
                        using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                        {
                            g.DrawString(Placeholder, Theme.Ui(9.5f), brush, new RectangleF(left, 0, Width - left - 12, Height), sf);
                        }
                    }
                }
            }
            LayoutBox();
        }
    }

    public sealed class SectionLabel : Control
    {
        public string Icon = "";

        public SectionLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 22;
            Font = Theme.Ui(8f, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            float x = 0;
            if (!string.IsNullOrEmpty(Icon))
            {
                IconSvg.Draw(g, Icon, new RectangleF(0, (Height - 13) / 2f, 13, 13), Theme.P.Muted, 1.6f);
                x = 19;
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.DrawString((Text ?? "").ToUpperInvariant(), Font, brush, new RectangleF(x, 0, Width - x, Height), sf);
            }
        }
    }

    public sealed class Divider : Control
    {
        public Divider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 1;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                e.Graphics.DrawLine(pen, 0, 0, Width, 0);
            }
        }
    }

    public sealed class Chip : Control
    {
        public string Icon = "";
        public Color Tint = Color.Empty;

        public Chip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 26;
            Font = Theme.Ui(8.5f, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            Color tint = Tint == Color.Empty ? Theme.P.Accent : Tint;
            Theme.FillRound(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Height / 2f, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 26 : 22));
            float x = 10;
            if (!string.IsNullOrEmpty(Icon))
            {
                IconSvg.Draw(g, Icon, new RectangleF(x, (Height - 12) / 2f, 12, 12), tint, 1.6f);
                x += 17;
            }
            using (SolidBrush brush = new SolidBrush(tint))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(Text, Font, brush, new RectangleF(x, 0, Width - x - 8, Height), sf);
            }
        }
    }

    public sealed class NovaSelect : AnimControl
    {
        private string[] _items = new string[0];
        private int _index;
        private SelectPopup _popup;

        public NovaSelect()
        {
            Height = 38;
            Font = Theme.Ui(9.5f);
        }

        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return _items; }
            set
            {
                _items = value ?? new string[0];
                if (_index >= _items.Length)
                {
                    _index = Math.Max(0, _items.Length - 1);
                }
                Invalidate();
            }
        }

        public int SelectedIndex
        {
            get { return _index; }
            set
            {
                int i = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (i == _index)
                {
                    return;
                }
                _index = i;
                Invalidate();
                if (SelectedIndexChanged != null)
                {
                    SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedItem
        {
            get
            {
                if (_index >= 0 && _index < _items.Length)
                {
                    return _items[_index];
                }
                return "";
            }
        }

        public void SetIndexSilent(int index)
        {
            _index = Math.Max(0, Math.Min(_items.Length - 1, index));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, r, 9f, Theme.P.Field);
            Theme.StrokeRound(g, r, 9f, Hovering ? Theme.Alpha(Theme.P.Accent, 140) : Theme.P.Border, 1f);
            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(SelectedItem, Font, brush, new RectangleF(12, 0, Width - 40, Height), sf);
            }
            IconSvg.Draw(g, "chevronDown", new RectangleF(Width - 26, (Height - 14) / 2f, 14, 14), Theme.P.Muted, 1.7f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Open();
        }

        private void Open()
        {
            if (_popup != null && !_popup.IsDisposed && _popup.Visible)
            {
                _popup.Close();
                return;
            }
            Form host = FindForm();
            if (host == null || _items.Length == 0)
            {
                return;
            }
            _popup = new SelectPopup(this, _items, _index);
            Point location = PointToScreen(new Point(0, Height + 4));
            Rectangle screen = Screen.FromControl(this).WorkingArea;
            int height = Math.Min(284, _items.Length * 34 + 10);
            if (location.Y + height > screen.Bottom)
            {
                location.Y = PointToScreen(new Point(0, -height - 4)).Y;
            }
            _popup.Bounds = new Rectangle(location.X, location.Y, Width, height);
            _popup.Show(host);
            _popup.Focus();
        }

        public void ClosePopup()
        {
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.Close();
            }
        }
    }

    internal sealed class SelectPopup : Form
    {
        private readonly NovaSelect _owner;
        private readonly string[] _items;
        private int _hover;
        private readonly Font _font = Theme.Ui(9.5f);

        public SelectPopup(NovaSelect owner, string[] items, int selected)
        {
            _owner = owner;
            _items = items;
            _hover = selected;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Theme.P.Surface;
            KeyPreview = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            using (GraphicsPath path = Theme.Round(new RectangleF(0, 0, Width, Height), 10))
            {
                Region = new Region(path);
            }
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 10, Theme.P.Border, 1f);
            for (int i = 0; i < _items.Length; i++)
            {
                RectangleF row = new RectangleF(5, 5 + i * 34, Width - 10, 32);
                bool selected = i == _owner.SelectedIndex;
                if (i == _hover)
                {
                    Theme.FillRound(g, row, 7, Theme.Alpha(Theme.P.Accent, 30));
                }
                else if (selected)
                {
                    Theme.FillRound(g, row, 7, Theme.Alpha(Theme.P.Accent, 16));
                }
                using (SolidBrush brush = new SolidBrush(selected ? Theme.P.Accent : Theme.P.Text))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString(_items[i], _font, brush, new RectangleF(row.X + 10, row.Y, row.Width - 34, row.Height), sf);
                }
                if (selected)
                {
                    IconSvg.Draw(g, "check", new RectangleF(row.Right - 24, row.Y + 9, 14, 14), Theme.P.Accent, 1.9f);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = (e.Y - 5) / 34;
            if (index < 0 || index >= _items.Length)
            {
                index = -1;
            }
            if (index != _hover)
            {
                _hover = index;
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
            int index = (e.Y - 5) / 34;
            if (index >= 0 && index < _items.Length)
            {
                _owner.SelectedIndex = index;
            }
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
            else if (e.KeyCode == Keys.Down)
            {
                _hover = Math.Min(_items.Length - 1, _hover + 1);
                Invalidate();
            }
            else if (e.KeyCode == Keys.Up)
            {
                _hover = Math.Max(0, _hover - 1);
                Invalidate();
            }
            else if (e.KeyCode == Keys.Enter && _hover >= 0 && _hover < _items.Length)
            {
                _owner.SelectedIndex = _hover;
                Close();
            }
        }
    }

    public static class Menu
    {
        public static ContextMenuStrip New()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ThemedRenderer();
            menu.BackColor = Theme.P.Surface;
            menu.ForeColor = Theme.P.Text;
            menu.Font = Theme.Ui(9.5f);
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.Padding = new Padding(6);
            menu.DropShadowEnabled = true;
            return menu;
        }

        public static ToolStripMenuItem Add(ContextMenuStrip menu, string text, string icon, Action action, bool danger = false, bool enabled = true)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = danger ? Theme.P.Danger : Theme.P.Text;
            item.Enabled = enabled;
            item.Padding = new Padding(4, 5, 8, 5);
            item.Image = new IconBitmap(icon, danger ? Theme.P.Danger : Theme.P.Muted).Bitmap;
            item.ImageScaling = ToolStripItemImageScaling.None;
            if (action != null)
            {
                item.Click += (s, e) => action();
            }
            menu.Items.Add(item);
            return item;
        }

        public static ToolStripMenuItem Sub(ContextMenuStrip menu, string text, string icon)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = Theme.P.Text;
            item.Padding = new Padding(4, 5, 8, 5);
            item.Image = new IconBitmap(icon, Theme.P.Muted).Bitmap;
            item.ImageScaling = ToolStripItemImageScaling.None;
            item.DropDown.Renderer = menu.Renderer;
            item.DropDown.BackColor = Theme.P.Surface;
            item.DropDown.ForeColor = Theme.P.Text;
            item.DropDown.Font = menu.Font;
            item.DropDown.Padding = new Padding(6);
            menu.Items.Add(item);
            return item;
        }

        public static ToolStripMenuItem Item(ToolStripMenuItem parent, string text, string icon, Action action)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.ForeColor = Theme.P.Text;
            item.Padding = new Padding(4, 5, 8, 5);
            if (!string.IsNullOrEmpty(icon))
            {
                item.Image = new IconBitmap(icon, Theme.P.Muted).Bitmap;
                item.ImageScaling = ToolStripItemImageScaling.None;
            }
            item.Click += (s, e) => action();
            parent.DropDownItems.Add(item);
            return item;
        }

        public static void Separator(ContextMenuStrip menu)
        {
            ToolStripSeparator sep = new ToolStripSeparator();
            menu.Items.Add(sep);
        }

        private sealed class ThemedRenderer : ToolStripProfessionalRenderer
        {
            public ThemedRenderer() : base(new ThemedColors())
            {
                RoundedEdges = true;
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                Rectangle r = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
                Color bg = e.Item.Selected && e.Item.Enabled ? Theme.Alpha(Theme.P.Accent, 34) : Color.Transparent;
                if (bg != Color.Transparent)
                {
                    Theme.FillRound(e.Graphics, r, 7, bg);
                }
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
                {
                    e.Graphics.DrawLine(pen, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? e.Item.ForeColor : Theme.P.Muted;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
                {
                    e.Graphics.FillRectangle(brush, e.AffectedBounds);
                }
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                Theme.StrokeRound(e.Graphics, new RectangleF(0.5f, 0.5f, e.ToolStrip.Width - 1f, e.ToolStrip.Height - 1f), 10, Theme.P.Border, 1f);
            }
        }

        private sealed class ThemedColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.P.Surface; } }
            public override Color ImageMarginGradientBegin { get { return Theme.P.Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.P.Surface; } }
            public override Color ImageMarginGradientEnd { get { return Theme.P.Surface; } }
            public override Color MenuBorder { get { return Theme.P.Border; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuItemSelected { get { return Theme.P.CardHover; } }
            public override Color SeparatorDark { get { return Theme.P.BorderSoft; } }
            public override Color SeparatorLight { get { return Theme.P.BorderSoft; } }
        }
    }

    public sealed class IconBitmap
    {
        public Bitmap Bitmap { get; private set; }

        public IconBitmap(string icon, Color color, int size = 18)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                IconSvg.Draw(g, icon, new RectangleF(0, 0, size, size), color, 1.7f);
            }
            Bitmap = bmp;
        }
    }

    public static class UiKit
    {
        public static void StyleControl(Control root)
        {
            foreach (Control c in root.Controls)
            {
                TextField field = c as TextField;
                if (field != null)
                {
                    field.ApplyTheme();
                }
                if (c.HasChildren)
                {
                    StyleControl(c);
                }
            }
        }

        public static string Short(string text, int max)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            return text.Length <= max ? text : text.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        public static void EmptyState(Graphics g, RectangleF area, string icon, string title, string body, float iconSize = 46)
        {
            Theme.Setup(g);
            float cx = area.X + area.Width / 2f;
            RectangleF box = new RectangleF(cx - iconSize / 2f, area.Y + 6, iconSize, iconSize);
            Theme.FillRound(g, new RectangleF(box.X - 18, box.Y - 18, box.Width + 36, box.Height + 36), 22, Theme.Alpha(Theme.P.Accent, 22));
            IconSvg.Draw(g, icon, box, Theme.P.Accent, 1.6f, Anim.Time, "float");
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
            {
                float y = box.Bottom + 20;
                g.DrawString(title, Theme.Ui(11f, true), brush, new RectangleF(area.X, y, area.Width, 26), sf);
                g.DrawString(body, Theme.Ui(9f), muted, new RectangleF(area.X + 12, y + 28, area.Width - 24, 48), sf);
            }
        }

        public static Label MakeLabel(string text, bool bold = false, float size = 9f, Color? color = null)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = false;
            label.Font = Theme.Ui(size, bold);
            label.ForeColor = color ?? Theme.P.Text;
            label.BackColor = Color.Transparent;
            return label;
        }
    }
}
