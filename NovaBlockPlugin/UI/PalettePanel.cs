using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public sealed class PalettePanel : Control
    {
        private sealed class Row
        {
            public bool IsCategory;
            public CategoryDef Category;
            public BlockDef Block;
            public RectangleF Rect;
        }

        private const int ListTop = 124;

        private readonly List<Row> _rows = new List<Row>();
        private readonly TextField _search = new TextField();
        private readonly NovaSelect _filter = new NovaSelect();
        private int _scroll;
        private int _contentHeight;
        private int _hoverIndex = -1;
        private Point _downPoint;
        private bool _down;
        private BlockDef _dragCandidate;
        private string _category = "";

        public ScriptElement Context;
        public event Action<string> AddBlock;

        public PalettePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.P.Surface;
            Font = Theme.Ui(9f);

            _search.Placeholder = Lang.T("editor.search");
            _search.LeadingIcon = "search";
            _search.Height = 34;
            _search.ValueChanged += (s, e) =>
            {
                BuildRows();
                Invalidate();
            };
            Controls.Add(_search);

            List<string> filters = new List<string>();
            filters.Add(Lang.T("editor.filter"));
            foreach (CategoryDef category in Catalog.Categories)
            {
                filters.Add(category.Label);
            }
            _filter.Items = filters.ToArray();
            _filter.Height = 32;
            _filter.SelectedIndexChanged += (s, e) =>
            {
                int index = _filter.SelectedIndex - 1;
                _category = index >= 0 && index < Catalog.Categories.Count ? Catalog.Categories[index].Id : "";
                _scroll = 0;
                BuildRows();
                Invalidate();
            };
            Controls.Add(_filter);
        }

        public void RefreshContext()
        {
            BuildRows();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int width = Math.Max(60, Width - 28);
            _search.SetBounds(14, 36, width, 34);
            _filter.SetBounds(14, 78, width, 32);
            BuildRows();
        }

        private void BuildRows()
        {
            if (Width <= 0)
            {
                return;
            }
            _rows.Clear();
            string query = (_search.Text ?? "").Trim().ToLowerInvariant();
            float y = ListTop - _scroll;
            foreach (CategoryDef category in Catalog.Categories)
            {
                if (_category.Length > 0 && category.Id != _category)
                {
                    continue;
                }
                List<BlockDef> blocks = new List<BlockDef>();
                foreach (BlockDef def in Catalog.InCategory(category.Id))
                {
                    if (query.Length == 0 || def.Label.ToLowerInvariant().Contains(query) || def.Hint.ToLowerInvariant().Contains(query) || def.Type.Contains(query))
                    {
                        blocks.Add(def);
                    }
                }
                if (blocks.Count == 0)
                {
                    continue;
                }
                Row header = new Row { IsCategory = true, Category = category, Rect = new RectangleF(14, y, Width - 28, 26) };
                _rows.Add(header);
                y += 28;
                foreach (BlockDef def in blocks)
                {
                    Row row = new Row { Block = def, Rect = new RectangleF(10, y, Width - 20, 44) };
                    _rows.Add(row);
                    y += 45;
                }
                y += 6;
            }
            _contentHeight = (int)(y + _scroll + 14);
            int max = Math.Max(0, _contentHeight - Height);
            if (_scroll > max)
            {
                _scroll = max;
                BuildRows();
            }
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
                g.DrawLine(pen, Width - 1, 0, Width - 1, Height);
            }

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            {
                g.DrawString(Lang.T("editor.palette"), Theme.Ui(10.5f, true), brush, 14, 10);
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far })
            {
                g.DrawString(Catalog.AllBlocks.Count + " " + Lang.T("status.blocks"), Theme.Ui(8f), brush, new RectangleF(Width - 96, 12, 82, 16), sf);
            }

            g.SetClip(new RectangleF(0, ListTop, Width, Math.Max(0, Height - ListTop)));
            int count = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                if (row.Rect.Bottom < ListTop || row.Rect.Y > Height)
                {
                    continue;
                }
                if (row.IsCategory)
                {
                    DrawCategory(g, row);
                }
                else
                {
                    DrawBlock(g, row, i);
                    count++;
                }
            }
            if (count == 0)
            {
                using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString("—", Theme.Ui(11f), brush, new RectangleF(0, ListTop + 30, Width, 20), sf);
                }
            }
            g.ResetClip();
            DrawScrollbar(g);
        }

        private void DrawCategory(Graphics g, Row row)
        {
            CategoryDef category = row.Category;
            Color tint = Hex(category.Color);
            RectangleF r = row.Rect;
            IconSvg.Draw(g, category.Icon, new RectangleF(r.X + 2, r.Y + 7, 12, 12), tint, 1.7f);
            string label = category.Label.ToUpperInvariant();
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
            {
                g.DrawString(label, Theme.Ui(7.8f, true), brush, new RectangleF(r.X + 20, r.Y, r.Width - 20, 26), sf);
            }
            float lineX = r.X + 26 + g.MeasureString(label, Theme.Ui(7.8f, true)).Width;
            using (Pen pen = new Pen(Theme.P.BorderSoft, 1f))
            {
                g.DrawLine(pen, lineX + 6, r.Y + 13, r.Right, r.Y + 13);
            }
        }

        private void DrawBlock(Graphics g, Row row, int index)
        {
            BlockDef def = row.Block;
            CategoryDef category = Catalog.Category(def.Category);
            Color tint = Hex(category.Color);
            bool usable = Context == null || def.Usable(Context);
            bool hover = index == _hoverIndex && usable;
            RectangleF r = row.Rect;

            if (hover)
            {
                Theme.FillRound(g, r, 9, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 24 : 18));
                Theme.StrokeRound(g, r, 9, Theme.Alpha(tint, 90), 1f);
            }
            float alpha = usable ? 1f : 0.45f;
            RectangleF iconRect = new RectangleF(r.X + 9, r.Y + 9, 24, 24);
            Theme.FillRound(g, iconRect, 7, Theme.Alpha(tint, (int)(26 * alpha)));
            IconSvg.Draw(g, def.Icon, new RectangleF(iconRect.X + 4.5f, iconRect.Y + 4.5f, 15, 15), Theme.Alpha(tint, (int)(255 * alpha)), 1.7f);

            using (SolidBrush brush = new SolidBrush(Theme.Alpha(Theme.P.Text, (int)(255 * alpha))))
            using (SolidBrush muted = new SolidBrush(Theme.Alpha(Theme.P.Muted, (int)(225 * alpha))))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(def.Label, Theme.Ui(9.3f, true), brush, new RectangleF(r.X + 41, r.Y + 6, r.Width - 76, 16), sf);
                g.DrawString(Clip(def.Hint, 44), Theme.Ui(7.8f), muted, new RectangleF(r.X + 41, r.Y + 23, r.Width - 76, 14), sf);
            }
            if (hover)
            {
                Theme.FillRound(g, new RectangleF(r.Right - 31, r.Y + 11, 21, 21), 7, Theme.P.Accent);
                IconSvg.Draw(g, "plus", new RectangleF(r.Right - 26, r.Y + 16, 11, 11), Color.White, 2f);
            }
            else if (!usable)
            {
                IconSvg.Draw(g, "lock", new RectangleF(r.Right - 28, r.Y + 16, 11, 11), Theme.Alpha(Theme.P.Muted, 110), 1.6f);
            }
        }

        private static string Clip(string text, int max)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            return text.Length <= max ? text : text.Substring(0, max - 1) + "…";
        }

        private void DrawScrollbar(Graphics g)
        {
            int max = _contentHeight - Height;
            if (max <= 0)
            {
                return;
            }
            float track = Height - ListTop - 8;
            float thumb = Math.Max(36, track * (Height / (float)_contentHeight));
            float t = _scroll / (float)max;
            float y = ListTop + (track - thumb) * t;
            Theme.FillRound(g, new RectangleF(Width - 7, y, 3, thumb), 1.5f, Theme.Alpha(Theme.P.Muted, 90));
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 3 * 2;
            _scroll = Math.Max(0, Math.Min(Math.Max(0, _contentHeight - Height), _scroll));
            BuildRows();
            Invalidate();
        }

        private Row RowAt(Point p)
        {
            if (p.Y < ListTop)
            {
                return null;
            }
            foreach (Row row in _rows)
            {
                if (!row.IsCategory && row.Rect.Contains(p.X, p.Y))
                {
                    return row;
                }
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Row row = RowAt(e.Location);
            int index = row == null ? -1 : _rows.IndexOf(row);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                Cursor = row != null && (Context == null || row.Block.Usable(Context)) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            if (_down && _dragCandidate != null)
            {
                Point delta = new Point(e.X - _downPoint.X, e.Y - _downPoint.Y);
                if (Math.Abs(delta.X) > 6 || Math.Abs(delta.Y) > 6)
                {
                    BlockDef def = _dragCandidate;
                    _down = false;
                    _dragCandidate = null;
                    DoDragDrop(new DataObject("NbpBlock", def.Type), DragDropEffects.Copy);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Row row = RowAt(e.Location);
            if (row == null || (Context != null && !row.Block.Usable(Context)))
            {
                return;
            }
            _down = true;
            _downPoint = e.Location;
            _dragCandidate = row.Block;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Row row = RowAt(e.Location);
            if (_down && row != null && _dragCandidate != null && (Context == null || row.Block.Usable(Context)))
            {
                if (AddBlock != null)
                {
                    AddBlock(row.Block.Type);
                }
            }
            _down = false;
            _dragCandidate = null;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIndex = -1;
            _down = false;
            _dragCandidate = null;
            Invalidate();
        }

        private static Color Hex(string hex)
        {
            try
            {
                return ColorTranslator.FromHtml(hex);
            }
            catch
            {
                return Theme.P.Accent;
            }
        }
    }
}
