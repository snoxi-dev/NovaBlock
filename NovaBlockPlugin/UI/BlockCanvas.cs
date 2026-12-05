using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NovaBlockPlugin.Core;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.UI
{
    public sealed class BlockCanvas : Control
    {
        private sealed class ElementLayout
        {
            public ScriptElement Element;
            public RectangleF Header;
            public RectangleF Body;
            public StackLayout Stack;
        }

        private sealed class BlockLayout
        {
            public BlockNode Node;
            public RectangleF Rect;
            public RectangleF Header;
            public int Depth;
        }

        private sealed class StackLayout
        {
            public ScriptElement Element;
            public List<BlockNode> Nodes;
            public RectangleF Rect;
            public bool Alt;
            public int Depth;
            public BlockNode Parent;
        }

        private const int Pad = 22;
        private const int HeaderHeight = 58;
        private const int BlockHeader = 52;
        private const int EmptyStack = 44;
        private const int Indent = 20;

        private readonly List<ElementLayout> _elements = new List<ElementLayout>();
        private readonly List<BlockLayout> _blocks = new List<BlockLayout>();
        private readonly List<StackLayout> _stacks = new List<StackLayout>();

        private int _scroll;
        private int _contentHeight;
        private BlockNode _hoverBlock;
        private ScriptElement _hoverElement;
        private Point _dragPoint;
        private bool _dragging;
        private StackLayout _dropStack;
        private int _dropIndex;
        private RectangleF _ghostRect;
        private bool _ghostHover;

        private BlockNode _pendingDrag;
        private Point _pendingPoint;
        private BlockNode _dragNode;
        private List<BlockNode> _dragFrom;
        private int _dragFromIndex;
        private bool _internalDrag;
        private Point _dragMouse;

        public NovaProject Project;
        public ScriptElement SelectedElement;
        public BlockNode SelectedBlock;

        public event Action SelectionChanged;
        public event Action ModelChanged;
        public event Action AddElementRequested;

        public BlockCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.P.Surface;
            AllowDrop = true;
            Font = Theme.Ui(9.5f);
            TabStop = true;
        }

        public int ContentHeight
        {
            get { return _contentHeight; }
        }

        public void Relayout()
        {
            BuildLayout();
            Invalidate();
        }

        public void SetProject(NovaProject project)
        {
            Project = project;
            SelectedElement = null;
            SelectedBlock = null;
            _scroll = 0;
            BuildLayout();
            Invalidate();
        }

        public void Select(ScriptElement element, BlockNode block, bool notify = true)
        {
            SelectedElement = element;
            SelectedBlock = block;
            if (notify && SelectionChanged != null)
            {
                SelectionChanged();
            }
            Invalidate();
        }

        private void BuildLayout()
        {
            _elements.Clear();
            _blocks.Clear();
            _stacks.Clear();
            if (Project == null)
            {
                _contentHeight = 0;
                return;
            }
            float y = Pad;
            int width = Math.Max(320, Width);
            foreach (ScriptElement element in Project.Elements)
            {
                ElementLayout layout = new ElementLayout();
                layout.Element = element;
                layout.Header = new RectangleF(Pad, y, width - Pad * 2, HeaderHeight);
                y += HeaderHeight + 8;
                float start = y;
                StackLayout stack = new StackLayout
                {
                    Element = element,
                    Nodes = element.Blocks,
                    Depth = 0
                };
                _stacks.Add(stack);
                float childrenTop = y;
                foreach (BlockNode node in element.Blocks)
                {
                    y = MeasureBlock(node, Pad, width - Pad * 2, 0, element, y);
                }
                if (element.Blocks.Count == 0)
                {
                    stack.Rect = new RectangleF(Pad, childrenTop, width - Pad * 2, EmptyStack);
                    y += EmptyStack;
                }
                else
                {
                    stack.Rect = new RectangleF(Pad, childrenTop - 4, width - Pad * 2, Math.Max(EmptyStack, y - childrenTop + 4));
                }
                layout.Stack = stack;
                layout.Body = new RectangleF(Pad, start, width - Pad * 2, Math.Max(EmptyStack, y - start));
                y += 18;
                _elements.Add(layout);
            }
            if (_elements.Count == 0)
            {
                y = Math.Max(y, 250);
            }
            _ghostRect = new RectangleF(Pad, y, width - Pad * 2, 56);
            y += 68;
            _contentHeight = (int)Math.Ceiling(y + 10);
            ClampScroll();
        }

        public void ScrollTo(ScriptElement element)
        {
            if (element == null)
            {
                return;
            }
            foreach (ElementLayout layout in _elements)
            {
                if (layout.Element == element)
                {
                    _scroll = (int)Math.Max(0, layout.Header.Y - 14);
                    ClampScroll();
                    Invalidate();
                    return;
                }
            }
        }

        private float MeasureBlock(BlockNode node, float x, float width, int depth, ScriptElement element, float y)
        {
            BlockDef def = Catalog.Block(node.Type);
            BlockLayout layout = new BlockLayout
            {
                Node = node,
                Depth = depth,
                Rect = new RectangleF(x, y, width, BlockHeader)
            };
            layout.Header = new RectangleF(x, y, width, BlockHeader);
            _blocks.Add(layout);
            y += BlockHeader;

            if (def != null && def.Container)
            {
                y += 2;
                StackLayout stack = new StackLayout
                {
                    Element = element,
                    Nodes = node.Children,
                    Depth = depth + 1,
                    Parent = node
                };
                _stacks.Add(stack);
                float top = y;
                foreach (BlockNode child in node.Children)
                {
                    y = MeasureBlock(child, x + Indent, width - Indent * 2, depth + 1, element, y);
                }
                if (node.Children.Count == 0)
                {
                    stack.Rect = new RectangleF(x + Indent, top, width - Indent * 2, EmptyStack - 6);
                    y += EmptyStack - 6;
                }
                else
                {
                    stack.Rect = new RectangleF(x + Indent, top - 4, width - Indent * 2, Math.Max(EmptyStack - 6, y - top + 4));
                }
                y += 8;

                if (def.HasAlt)
                {
                    StackLayout alt = new StackLayout
                    {
                        Element = element,
                        Nodes = node.Alt,
                        Depth = depth + 1,
                        Alt = true,
                        Parent = node
                    };
                    _stacks.Add(alt);
                    y += 22;
                    float altTop = y;
                    foreach (BlockNode child in node.Alt)
                    {
                        y = MeasureBlock(child, x + Indent, width - Indent * 2, depth + 1, element, y);
                    }
                    if (node.Alt.Count == 0)
                    {
                        alt.Rect = new RectangleF(x + Indent, altTop, width - Indent * 2, EmptyStack - 6);
                        y += EmptyStack - 6;
                    }
                    else
                    {
                        alt.Rect = new RectangleF(x + Indent, altTop - 4, width - Indent * 2, Math.Max(EmptyStack - 6, y - altTop + 4));
                    }
                    y += 8;
                }
            }

            y += 8;
            layout.Rect = new RectangleF(x, layout.Rect.Y, width, y - layout.Rect.Y);
            return y;
        }

        private void ClampScroll()
        {
            int max = Math.Max(0, _contentHeight - Height + 8);
            _scroll = Math.Max(0, Math.Min(max, _scroll));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BuildLayout();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush bg = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
            DrawDots(g);
            if (Project == null || Project.Elements.Count == 0)
            {
                UiKit.EmptyState(g, new RectangleF(0, 34, Width, 190), "layers", Lang.T("editor.empty.title"), Lang.T("editor.empty.body"));
                GraphicsState emptyState = g.Save();
                g.TranslateTransform(0, -_scroll);
                DrawGhost(g);
                g.Restore(emptyState);
                DrawScrollbar(g);
                return;
            }

            GraphicsState state = g.Save();
            g.TranslateTransform(0, -_scroll);
            float width = Math.Max(320, Width);
            foreach (ElementLayout layout in _elements)
            {
                DrawElement(g, layout, width);
            }
            foreach (BlockLayout layout in _blocks)
            {
                DrawBlock(g, layout);
            }
            DrawContainerSections(g);
            DrawGhost(g);
            g.Restore(state);

            if ((_dragging || _internalDrag) && _dropStack != null)
            {
                DrawDropIndicator(g);
            }
            if (_internalDrag)
            {
                DrawStackHighlight(g);
                DrawDragGhost(g);
            }
            DrawScrollbar(g);
        }

        private void DrawDots(Graphics g)
        {
            Color dot = Theme.Mode == ThemeMode.Dark ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(120, 210, 220, 236);
            using (SolidBrush brush = new SolidBrush(dot))
            {
                for (int x = 18; x < Width; x += 26)
                {
                    for (int y = 18 - (_scroll % 26); y < Height; y += 26)
                    {
                        g.FillEllipse(brush, x, y, 1.6f, 1.6f);
                    }
                }
            }
        }

        private void DrawElement(Graphics g, ElementLayout layout, float width)
        {
            RectangleF r = layout.Header;
            bool selected = SelectedElement == layout.Element && SelectedBlock == null;
            bool hover = _hoverElement == layout.Element;
            Color card = Theme.P.Card;
            if (hover)
            {
                card = Theme.P.CardHover;
            }
            Theme.Shadow(g, r, 12, selected ? 3 : 2, Theme.P.Shadow);
            Theme.FillRound(g, r, 12, card);
            Theme.StrokeRound(g, r, 12, selected ? Theme.P.Accent : Theme.P.Border, selected ? 1.6f : 1f);

            Color tint = ElementTint(layout.Element);
            Theme.FillRound(g, new RectangleF(r.X + 14, r.Y + 13, 32, 32), 10, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 34 : 28));
            IconSvg.Draw(g, ElementIcon(layout.Element), new RectangleF(r.X + 22, r.Y + 21, 16, 16), tint, 1.8f);

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(ElementTitle(layout.Element), Theme.Ui(10.5f, true), brush, new RectangleF(r.X + 58, r.Y + 12, r.Width - 110, 20), sf);
                g.DrawString(ElementSubtitle(layout.Element), Theme.Ui(8.5f), muted, new RectangleF(r.X + 58, r.Y + 32, r.Width - 110, 16), sf);
            }

            Color badge = Theme.Alpha(tint, 30);
            string count = layout.Element.Blocks.Count + " " + Lang.T("status.blocks");
            float badgeWidth = g.MeasureString(count, Theme.Ui(8f, true)).Width + 18;
            RectangleF badgeRect = new RectangleF(r.Right - badgeWidth - 42, r.Y + 19, badgeWidth, 22);
            Theme.FillRound(g, badgeRect, 11, badge);
            using (SolidBrush brush = new SolidBrush(tint))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(count, Theme.Ui(8f, true), brush, badgeRect, sf);
            }
            IconSvg.Draw(g, "dots", new RectangleF(r.Right - 30, r.Y + 22, 16, 16), Theme.P.Muted, 2.2f);

            if (layout.Stack != null && layout.Element.Blocks.Count == 0)
            {
                DrawEmptyStack(g, layout.Stack.Rect, null);
            }
        }

        private void DrawBlock(Graphics g, BlockLayout layout)
        {
            BlockDef def = Catalog.Block(layout.Node.Type);
            if (def == null)
            {
                return;
            }
            CategoryDef category = Catalog.Category(def.Category);
            Color tint = Hex(category.Color);
            bool selected = SelectedBlock != null && SelectedBlock.Id == layout.Node.Id;
            bool hover = _hoverBlock != null && _hoverBlock.Id == layout.Node.Id;
            RectangleF r = layout.Rect;

            Color bg = Theme.Mode == ThemeMode.Dark
                ? Theme.Mix(Theme.P.Card, tint, 0.07)
                : Theme.Mix(Color.White, tint, 0.045);
            if (hover)
            {
                bg = Theme.Mix(bg, tint, 0.06);
            }
            if (selected)
            {
                bg = Theme.Mix(bg, tint, 0.12);
            }
            Theme.Shadow(g, r, 10, selected ? 3 : 2, Theme.P.Shadow);
            Theme.FillRound(g, r, 10, bg);
            Theme.StrokeRound(g, r, 10, selected ? tint : Theme.Alpha(Theme.P.Border, Theme.Mode == ThemeMode.Dark ? 255 : 210), selected ? 1.6f : 1f);

            Theme.FillRound(g, new RectangleF(r.X + 1, r.Y + 13, 3.2f, 26), 1.6f, selected ? tint : Theme.Alpha(tint, 150));

            RectangleF iconRect = new RectangleF(r.X + 14, r.Y + 12, 24, 24);
            Theme.FillRound(g, iconRect, 7, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 30 : 24));
            IconSvg.Draw(g, def.Icon, new RectangleF(iconRect.X + 5, iconRect.Y + 5, 14, 14), tint, 1.7f);

            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(def.Label, Theme.Ui(9.5f, true), brush, new RectangleF(r.X + 46, r.Y + 7, r.Width - 92, 18), sf);
            }
            DrawPills(g, layout, def, tint);
            if (def.Container)
            {
                IconSvg.Draw(g, "chevronDown", new RectangleF(r.Right - 26, r.Y + 19, 14, 14), Theme.Alpha(tint, 190), 1.8f);
            }

            if (def.Container)
            {
                using (Pen pen = new Pen(Theme.Alpha(tint, 60), 1f))
                {
                    g.DrawLine(pen, r.X + 12, layout.Header.Bottom, r.Right - 12, layout.Header.Bottom);
                }
            }
        }

        private void DrawPills(Graphics g, BlockLayout layout, BlockDef def, Color tint)
        {
            RectangleF r = layout.Rect;
            float x = r.X + 46;
            float right = r.Right - 34;
            float y = r.Y + 29;
            using (Font font = Theme.Ui(7.8f))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            using (SolidBrush brush = new SolidBrush(Theme.Alpha(Theme.P.Text, 215)))
            {
                foreach (ParamDef param in def.Params)
                {
                    string value = layout.Node.Get(param.Key);
                    if (string.IsNullOrEmpty(value))
                    {
                        continue;
                    }
                    if (param.Kind == ParamKind.Choice && value == "Aucune")
                    {
                        continue;
                    }
                    string text = param.Kind == ParamKind.Field || param.Kind == ParamKind.Function ? param.Label + " " + value : value;
                    text = text.Replace("\n", " ");
                    float w = Math.Min(g.MeasureString(text, font).Width + 12, 172);
                    if (x + w > right)
                    {
                        break;
                    }
                    Theme.FillRound(g, new RectangleF(x, y, w, 16), 8, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 34 : 26));
                    g.DrawString(text, font, brush, new RectangleF(x + 6, y, w - 12, 16), sf);
                    x += w + 5;
                }
                if (def.Container && def.Params.Length == 0)
                {
                    string count = layout.Node.Children.Count + " " + Lang.T("status.blocks");
                    float w = g.MeasureString(count, font).Width + 12;
                    if (x + w <= right)
                    {
                        Theme.FillRound(g, new RectangleF(x, y, w, 16), 8, Theme.Alpha(tint, Theme.Mode == ThemeMode.Dark ? 30 : 22));
                        using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
                        {
                            g.DrawString(count, font, muted, new RectangleF(x + 6, y, w - 12, 16), sf);
                        }
                    }
                }
            }
        }

        private void DrawStackHighlight(Graphics g)
        {
            if (_dropStack == null)
            {
                return;
            }
            RectangleF r = _dropStack.Rect;
            r = new RectangleF(r.X - 2, r.Y - _scroll - 2, r.Width + 4, r.Height + 4);
            using (Pen pen = new Pen(Theme.Alpha(Theme.P.Accent, 150), 1.2f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new[] { 4f, 4f };
                using (GraphicsPath path = Theme.Round(r, 10))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        private void DrawDragGhost(Graphics g)
        {
            if (_dragNode == null)
            {
                return;
            }
            BlockDef def = Catalog.Block(_dragNode.Type);
            if (def == null)
            {
                return;
            }
            CategoryDef category = Catalog.Category(def.Category);
            Color tint = Hex(category.Color);
            RectangleF r = new RectangleF(_dragMouse.X + 16, _dragMouse.Y + 12, 250, 50);
            if (r.Right > Width - 10)
            {
                r.X = Width - r.Width - 10;
            }
            Theme.Shadow(g, r, 14, 5, Theme.P.Shadow);
            Theme.FillRound(g, r, 10, Theme.Mode == ThemeMode.Dark ? Theme.Mix(Theme.P.Card, tint, 0.1) : Theme.Mix(Color.White, tint, 0.07));
            Theme.StrokeRound(g, r, 10, Theme.Alpha(tint, 220), 1.4f);
            Theme.FillRound(g, new RectangleF(r.X + 12, r.Y + 13, 24, 24), 7, Theme.Alpha(tint, 40));
            IconSvg.Draw(g, def.Icon, new RectangleF(r.X + 17, r.Y + 18, 14, 14), tint, 1.7f);
            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(def.Label, Theme.Ui(9.3f, true), brush, new RectangleF(r.X + 44, r.Y + 9, r.Width - 58, 18), sf);
            }
            string info = _dragNode.Children.Count > 0 ? _dragNode.Children.Count + " " + Lang.T("status.blocks") : Lang.T("editor.dragdrop");
            using (SolidBrush muted = new SolidBrush(Theme.P.Muted))
            using (StringFormat sf = new StringFormat { FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                g.DrawString(info, Theme.Ui(8f), muted, new RectangleF(r.X + 44, r.Y + 28, r.Width - 58, 15), sf);
            }
        }

        private void DrawContainerSections(Graphics g)
        {
            foreach (BlockLayout layout in _blocks)
            {
                BlockDef def = Catalog.Block(layout.Node.Type);
                if (def == null || !def.Container)
                {
                    continue;
                }
                CategoryDef category = Catalog.Category(def.Category);
                Color tint = Hex(category.Color);
                float labelY = layout.Header.Bottom + 4;
                using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
                using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(def.ContainerLabel.ToUpperInvariant(), Theme.Ui(7.5f, true), brush, new RectangleF(layout.Rect.X + 20, labelY, layout.Rect.Width - 40, 16), sf);
                }
                if (layout.Node.Children.Count == 0)
                {
                    StackLayout stack = FindStack(layout.Node, false);
                    if (stack != null)
                    {
                        DrawEmptyStack(g, stack.Rect, tint);
                    }
                }
                if (def.HasAlt)
                {
                    StackLayout alt = FindStack(layout.Node, true);
                    if (alt != null)
                    {
                        float altLabelY = alt.Rect.Y - 22;
                        using (Pen pen = new Pen(Theme.Alpha(tint, 70), 1f))
                        {
                            g.DrawLine(pen, layout.Rect.X + 12, altLabelY + 8, layout.Rect.Right - 12, altLabelY + 8);
                        }
                        using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
                        using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center })
                        {
                            g.DrawString(def.AltLabel.ToUpperInvariant(), Theme.Ui(7.5f, true), brush, new RectangleF(layout.Rect.X + 20, altLabelY, layout.Rect.Width - 40, 16), sf);
                        }
                        if (layout.Node.Alt.Count == 0)
                        {
                            DrawEmptyStack(g, alt.Rect, tint);
                        }
                    }
                }
            }
        }

        private StackLayout FindStack(BlockNode parent, bool alt)
        {
            foreach (StackLayout stack in _stacks)
            {
                if (stack.Parent == parent && stack.Alt == alt)
                {
                    return stack;
                }
            }
            return null;
        }

        private void DrawEmptyStack(Graphics g, RectangleF r, Color? tint)
        {
            Color color = tint ?? Theme.P.Accent;
            using (Pen pen = new Pen(Theme.Alpha(color, 70), 1f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new[] { 3f, 3f };
                RectangleF rr = new RectangleF(r.X + 8, r.Y + 2, r.Width - 16, r.Height - 4);
                using (GraphicsPath path = Theme.Round(rr, 8))
                {
                    g.DrawPath(pen, path);
                }
            }
            using (SolidBrush brush = new SolidBrush(Theme.Alpha(Theme.P.Muted, 210)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Lang.T("editor.emptystack"), Theme.Ui(8.5f), brush, r, sf);
            }
            IconSvg.Draw(g, "plus", new RectangleF(r.X + r.Width / 2f - 44, r.Y + r.Height / 2f - 7, 13, 13), Theme.Alpha(color, 180), 1.8f);
        }

        private void DrawDropIndicator(Graphics g)
        {
            StackLayout stack = _dropStack;
            if (stack == null)
            {
                return;
            }
            float y;
            if (stack.Nodes.Count == 0 || _dropIndex >= stack.Nodes.Count)
            {
                y = stack.Rect.Bottom - 8;
                if (stack.Nodes.Count > 0)
                {
                    BlockLayout last = FindBlock(stack.Nodes[stack.Nodes.Count - 1]);
                    if (last != null)
                    {
                        y = last.Rect.Bottom - 4 - _scroll;
                    }
                }
                if (stack.Nodes.Count == 0)
                {
                    y = stack.Rect.Y + 4 - _scroll;
                }
            }
            else
            {
                BlockLayout target = FindBlock(stack.Nodes[_dropIndex]);
                y = (target != null ? target.Rect.Y : stack.Rect.Y) - 3 - _scroll;
            }
            using (Pen pen = new Pen(Theme.P.Accent, 2.2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, stack.Rect.X + 6, y, stack.Rect.Right - 6, y);
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Accent))
            {
                g.FillEllipse(brush, stack.Rect.X + 2, y - 3.5f, 7, 7);
            }
        }

        private BlockLayout FindBlock(BlockNode node)
        {
            foreach (BlockLayout layout in _blocks)
            {
                if (layout.Node.Id == node.Id)
                {
                    return layout;
                }
            }
            return null;
        }

        private void DrawScrollbar(Graphics g)
        {
            int max = _contentHeight - Height;
            if (max <= 0)
            {
                return;
            }
            float trackHeight = Height - 16;
            float thumbHeight = Math.Max(40, trackHeight * (Height / (float)_contentHeight));
            float t = _scroll / (float)max;
            float y = 8 + (trackHeight - thumbHeight) * t;
            Theme.FillRound(g, new RectangleF(Width - 8, y, 4, thumbHeight), 2, Theme.Alpha(Theme.P.Muted, 110));
        }

        private void DrawGhost(Graphics g)
        {
            RectangleF r = _ghostRect;
            Color accent = Theme.P.Accent;
            Color border = _ghostHover ? accent : Theme.Alpha(Theme.P.Muted, 110);
            if (_ghostHover)
            {
                Theme.FillRound(g, r, 12, Theme.Alpha(accent, Theme.Mode == ThemeMode.Dark ? 20 : 14));
            }
            using (Pen pen = new Pen(border, 1.2f))
            {
                pen.DashStyle = DashStyle.Dash;
                pen.DashPattern = new[] { 4f, 4f };
                using (GraphicsPath path = Theme.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), 12))
                {
                    g.DrawPath(pen, path);
                }
            }
            float cx = r.X + 18;
            float cy = r.Y + r.Height / 2f;
            Theme.FillRound(g, new RectangleF(cx, cy - 13, 26, 26), 8, Theme.Alpha(accent, _ghostHover ? 60 : 32));
            IconSvg.Draw(g, "plus", new RectangleF(cx + 7, cy - 6, 12, 12), accent, 2f);
            using (SolidBrush brush = new SolidBrush(_ghostHover ? accent : Theme.P.Muted))
            {
                g.DrawString(Lang.T("editor.addelement"), Theme.Ui(9.2f, true), brush, cx + 38, cy - 9);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 3 * 2;
            ClampScroll();
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_internalDrag)
            {
                _dragMouse = e.Location;
                AutoScrollDrag(e.Location);
                UpdateDrop(e.Location);
                Invalidate();
                return;
            }
            if (_pendingDrag != null && (Math.Abs(e.X - _pendingPoint.X) > 5 || Math.Abs(e.Y - _pendingPoint.Y) > 5))
            {
                StartInternalDrag(e.Location);
                return;
            }
            BlockNode block = HitBlock(e.Location);
            ScriptElement element = block == null ? HitElement(e.Location) : null;
            bool ghost = block == null && element == null && _ghostRect.Contains(e.X, e.Y + _scroll);
            if (block != _hoverBlock || element != _hoverElement || ghost != _ghostHover)
            {
                _hoverBlock = block;
                _hoverElement = element;
                _ghostHover = ghost;
                Cursor = block != null || ghost ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            if (_dragging)
            {
                UpdateDrop(e.Location);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverBlock = null;
            _hoverElement = null;
            _ghostHover = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                if (_ghostRect.Contains(e.X, e.Y + _scroll) && HitBlock(e.Location) == null && HitElement(e.Location) == null)
                {
                    if (AddElementRequested != null)
                    {
                        AddElementRequested();
                    }
                    return;
                }
                _dragPoint = e.Location;
                _dragging = false;
                ScriptElement element = HitElement(e.Location);
                BlockNode block = HitBlock(e.Location);
                if (block != null)
                {
                    Select(FindElement(block) ?? element, block);
                    _pendingDrag = block;
                    _pendingPoint = e.Location;
                }
                else if (element != null)
                {
                    Select(element, null);
                }
                else
                {
                    Select(null, null);
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                BlockNode block = HitBlock(e.Location);
                ScriptElement element = block != null ? FindElement(block) : HitElement(e.Location);
                if (block != null)
                {
                    Select(element, block, false);
                    ShowBlockMenu(e.Location);
                }
                else if (element != null)
                {
                    Select(element, null, false);
                    ShowElementMenu(e.Location);
                }
                else
                {
                    ShowCanvasMenu(e.Location);
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_internalDrag)
            {
                FinishInternalDrag();
                return;
            }
            _pendingDrag = null;
            _dragging = false;
            _dropStack = null;
            Invalidate();
        }

        private void StartInternalDrag(Point p)
        {
            BlockNode node = _pendingDrag;
            _pendingDrag = null;
            List<BlockNode> stack;
            int index;
            ScriptElement element;
            if (node == null || !LocateInProject(node, out stack, out index, out element))
            {
                return;
            }
            _dragNode = node;
            _dragFrom = stack;
            _dragFromIndex = index;
            stack.RemoveAt(index);
            _internalDrag = true;
            _dragMouse = p;
            Capture = true;
            _hoverBlock = null;
            _hoverElement = null;
            _ghostHover = false;
            Cursor = Cursors.Hand;
            BuildLayout();
            UpdateDrop(p);
            Invalidate();
        }

        private void FinishInternalDrag()
        {
            BlockNode node = _dragNode;
            if (node != null && _dropStack != null)
            {
                int index = Math.Max(0, Math.Min(_dropIndex, _dropStack.Nodes.Count));
                _dropStack.Nodes.Insert(index, node);
                SelectedElement = _dropStack.Element;
                SelectedBlock = node;
            }
            else if (node != null && _dragFrom != null)
            {
                int index = Math.Max(0, Math.Min(_dragFromIndex, _dragFrom.Count));
                _dragFrom.Insert(index, node);
                SelectedBlock = node;
            }
            _dragNode = null;
            _dragFrom = null;
            _internalDrag = false;
            _pendingDrag = null;
            _dropStack = null;
            Capture = false;
            Cursor = Cursors.Default;
            BuildLayout();
            RaiseChanged();
        }

        private void CancelInternalDrag()
        {
            if (!_internalDrag)
            {
                return;
            }
            if (_dragNode != null && _dragFrom != null)
            {
                int index = Math.Max(0, Math.Min(_dragFromIndex, _dragFrom.Count));
                _dragFrom.Insert(index, _dragNode);
            }
            _dragNode = null;
            _dragFrom = null;
            _internalDrag = false;
            _pendingDrag = null;
            _dropStack = null;
            Capture = false;
            Cursor = Cursors.Default;
            BuildLayout();
            Invalidate();
        }

        private void AutoScrollDrag(Point p)
        {
            int before = _scroll;
            if (p.Y < 46)
            {
                _scroll -= 12;
            }
            else if (p.Y > Height - 46)
            {
                _scroll += 12;
            }
            ClampScroll();
            if (_scroll != before)
            {
                UpdateDrop(p);
            }
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            Point p = PointToClient(Cursor.Position);
            StackLayout stack = StackAt(p);
            if (stack != null)
            {
                ShowAddMenu(p, stack);
            }
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (drgevent.Data.GetDataPresent("NbpBlock"))
            {
                drgevent.Effect = DragDropEffects.Copy;
                _dragging = true;
            }
        }

        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            if (!drgevent.Data.GetDataPresent("NbpBlock"))
            {
                drgevent.Effect = DragDropEffects.None;
                return;
            }
            Point p = PointToClient(new Point(drgevent.X, drgevent.Y));
            UpdateDrop(p);
            int edge = 42;
            if (p.Y < edge)
            {
                _scroll -= 12;
            }
            else if (p.Y > Height - edge)
            {
                _scroll += 12;
            }
            ClampScroll();
            Invalidate();
            drgevent.Effect = DragDropEffects.Copy;
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            _dragging = false;
            _dropStack = null;
            Invalidate();
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            string type = drgevent.Data.GetData("NbpBlock") as string;
            Point p = PointToClient(new Point(drgevent.X, drgevent.Y));
            _dragging = false;
            UpdateDrop(p);
            if (!string.IsNullOrEmpty(type) && _dropStack != null)
            {
                BlockNode node = Catalog.MakeBlock(type);
                FillDefaults(node);
                _dropStack.Nodes.Insert(Math.Min(_dropIndex, _dropStack.Nodes.Count), node);
                SelectedElement = _dropStack.Element;
                SelectedBlock = node;
                _dropStack = null;
                _scroll = Math.Max(0, _scroll);
                BuildLayout();
                RaiseChanged();
            }
            else
            {
                AddBlock(type);
            }
        }

        private void UpdateDrop(Point p)
        {
            if (!_dragging && !_internalDrag)
            {
                return;
            }
            StackLayout stack = StackAt(p);
            if (stack == null)
            {
                _dropStack = null;
                return;
            }
            _dropStack = stack;
            int index = stack.Nodes.Count;
            for (int i = 0; i < stack.Nodes.Count; i++)
            {
                BlockLayout layout = FindBlock(stack.Nodes[i]);
                if (layout != null && p.Y + _scroll < layout.Rect.Y + layout.Rect.Height * 0.55f)
                {
                    index = i;
                    break;
                }
            }
            _dropIndex = index;
        }

        private StackLayout StackAt(Point p)
        {
            int y = p.Y + _scroll;
            StackLayout best = null;
            float bestArea = float.MaxValue;
            foreach (StackLayout stack in _stacks)
            {
                if (stack.Rect.Contains(p.X, y))
                {
                    float area = stack.Rect.Width * stack.Rect.Height;
                    if (area < bestArea)
                    {
                        bestArea = area;
                        best = stack;
                    }
                }
            }
            if (best != null)
            {
                return best;
            }
            ElementLayout element = ElementAt(p);
            if (element != null)
            {
                return element.Stack;
            }
            return null;
        }

        private ElementLayout ElementAt(Point p)
        {
            int y = p.Y + _scroll;
            foreach (ElementLayout layout in _elements)
            {
                if (layout.Header.Contains(p.X, y) || layout.Body.Contains(p.X, y))
                {
                    return layout;
                }
            }
            return null;
        }

        private ScriptElement HitElement(Point p)
        {
            ElementLayout layout = ElementAt(p);
            return layout != null ? layout.Element : null;
        }

        private BlockNode HitBlock(Point p)
        {
            int y = p.Y + _scroll;
            for (int i = _blocks.Count - 1; i >= 0; i--)
            {
                if (_blocks[i].Rect.Contains(p.X, y))
                {
                    return _blocks[i].Node;
                }
            }
            return null;
        }

        private ScriptElement FindElement(BlockNode node)
        {
            foreach (ScriptElement element in Project.Elements)
            {
                if (Contains(element.Blocks, node))
                {
                    return element;
                }
            }
            return null;
        }

        private static bool Contains(List<BlockNode> list, BlockNode node)
        {
            foreach (BlockNode item in list)
            {
                if (item.Id == node.Id)
                {
                    return true;
                }
                if (Contains(item.Children, node) || Contains(item.Alt, node))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Locate(List<BlockNode> list, BlockNode target, out List<BlockNode> stack, out int index, out BlockNode parent, out bool alt)
        {
            stack = null;
            index = -1;
            parent = null;
            alt = false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == target.Id)
                {
                    stack = list;
                    index = i;
                    return true;
                }
                BlockNode foundParent;
                bool foundAlt;
                if (Locate(list[i].Children, target, out stack, out index, out foundParent, out foundAlt))
                {
                    parent = list[i];
                    alt = false;
                    return true;
                }
                if (Locate(list[i].Alt, target, out stack, out index, out foundParent, out foundAlt))
                {
                    parent = list[i];
                    alt = true;
                    return true;
                }
            }
            return false;
        }

        private bool LocateInProject(BlockNode target, out List<BlockNode> stack, out int index, out ScriptElement element)
        {
            stack = null;
            index = -1;
            element = null;
            if (Project == null)
            {
                return false;
            }
            foreach (ScriptElement e in Project.Elements)
            {
                BlockNode parent;
                bool alt;
                if (Locate(e.Blocks, target, out stack, out index, out parent, out alt))
                {
                    element = e;
                    return true;
                }
            }
            return false;
        }

        public void AddBlock(string type)
        {
            if (string.IsNullOrEmpty(type) || Project == null)
            {
                return;
            }
            BlockNode node = Catalog.MakeBlock(type);
            FillDefaults(node);
            AddNode(node);
        }

        private void FillDefaults(BlockNode node)
        {
            BlockDef def = Catalog.Block(node.Type);
            if (def == null)
            {
                return;
            }
            foreach (ParamDef param in def.Params)
            {
                if (param.Kind == ParamKind.Field && string.IsNullOrEmpty(node.Get(param.Key)) && Project.Fields.Count > 0)
                {
                    node.Params[param.Key] = Project.Fields[0].Name;
                }
                if (param.Kind == ParamKind.Function && string.IsNullOrEmpty(node.Get(param.Key)))
                {
                    List<ScriptElement> functions = Project.Functions;
                    if (functions.Count > 0)
                    {
                        node.Params[param.Key] = functions[0].Name;
                    }
                }
            }
        }

        public void AddNode(BlockNode node)
        {
            if (Project == null)
            {
                return;
            }
            if (SelectedElement == null && Project.Elements.Count > 0)
            {
                SelectedElement = Project.Elements[0];
            }
            if (SelectedBlock != null)
            {
                List<BlockNode> stack;
                int index;
                ScriptElement element;
                BlockDef def = Catalog.Block(SelectedBlock.Type);
                if (def != null && def.Container)
                {
                    SelectedBlock.Children.Add(node);
                    BuildLayout();
                    SelectedElement = FindElement(SelectedBlock) ?? SelectedElement;
                    SelectedBlock = node;
                    RaiseChanged();
                    return;
                }
                if (LocateInProject(SelectedBlock, out stack, out index, out element))
                {
                    stack.Insert(index + 1, node);
                    SelectedElement = element;
                    SelectedBlock = node;
                    BuildLayout();
                    RaiseChanged();
                    return;
                }
            }
            if (SelectedElement != null)
            {
                SelectedElement.Blocks.Add(node);
                SelectedBlock = node;
                BuildLayout();
                RaiseChanged();
                return;
            }
            if (Project.Elements.Count > 0)
            {
                Project.Elements[0].Blocks.Add(node);
                SelectedElement = Project.Elements[0];
                SelectedBlock = node;
                BuildLayout();
                RaiseChanged();
            }
        }

        public void DeleteSelected()
        {
            if (Project == null)
            {
                return;
            }
            if (SelectedBlock != null)
            {
                List<BlockNode> stack;
                int index;
                ScriptElement element;
                if (LocateInProject(SelectedBlock, out stack, out index, out element))
                {
                    stack.RemoveAt(index);
                    SelectedBlock = null;
                    BuildLayout();
                    RaiseChanged();
                }
                return;
            }
            if (SelectedElement != null)
            {
                Project.Elements.Remove(SelectedElement);
                SelectedElement = null;
                BuildLayout();
                RaiseChanged();
            }
        }

        public void DuplicateSelected()
        {
            if (SelectedBlock == null)
            {
                return;
            }
            BlockNode copy = SelectedBlock.Clone(true);
            List<BlockNode> stack;
            int index;
            ScriptElement element;
            if (LocateInProject(SelectedBlock, out stack, out index, out element))
            {
                stack.Insert(index + 1, copy);
                SelectedBlock = copy;
                BuildLayout();
                RaiseChanged();
            }
        }

        public void MoveSelected(int delta)
        {
            if (SelectedBlock == null)
            {
                return;
            }
            List<BlockNode> stack;
            int index;
            ScriptElement element;
            if (!LocateInProject(SelectedBlock, out stack, out index, out element))
            {
                return;
            }
            int target = index + delta;
            if (target < 0 || target >= stack.Count)
            {
                return;
            }
            BlockNode item = stack[index];
            stack.RemoveAt(index);
            stack.Insert(target, item);
            BuildLayout();
            RaiseChanged();
        }

        public void SelectLast()
        {
            if (Project != null && Project.Elements.Count > 0)
            {
                ScriptElement element = Project.Elements[Project.Elements.Count - 1];
                Select(element, element.Blocks.Count > 0 ? element.Blocks[element.Blocks.Count - 1] : null);
            }
        }

        private void RaiseChanged()
        {
            if (ModelChanged != null)
            {
                ModelChanged();
            }
            if (SelectionChanged != null)
            {
                SelectionChanged();
            }
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Delete || keyData == Keys.Up || keyData == Keys.Down)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Delete)
            {
                DeleteSelected();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.D)
            {
                DuplicateSelected();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Up)
            {
                MoveSelected(-1);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.Down)
            {
                MoveSelected(1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape && _internalDrag)
            {
                CancelInternalDrag();
                e.Handled = true;
            }
        }

        private void ShowAddMenu(Point location, StackLayout stack)
        {
            ContextMenuStrip menu = Menu.New();
            foreach (CategoryDef category in Catalog.Categories)
            {
                ToolStripMenuItem root = Menu.Sub(menu, category.Label, category.Icon);
                foreach (BlockDef def in Catalog.InCategory(category.Id))
                {
                    if (!def.Usable(stack.Element))
                    {
                        continue;
                    }
                    BlockDef captured = def;
                    StackLayout target = stack;
                    ToolStripMenuItem item = new ToolStripMenuItem(def.Label);
                    item.ForeColor = Theme.P.Text;
                    item.Padding = new Padding(4, 5, 8, 5);
                    item.Click += (s, e2) =>
                    {
                        BlockNode node = Catalog.MakeBlock(captured.Type);
                        FillDefaults(node);
                        int index = Math.Min(target.Nodes.Count, target.Nodes.Count);
                        target.Nodes.Add(node);
                        SelectedElement = target.Element;
                        SelectedBlock = node;
                        BuildLayout();
                        RaiseChanged();
                    };
                    root.DropDownItems.Add(item);
                }
            }
            menu.Show(this, location);
        }

        private void ShowBlockMenu(Point location)
        {
            ContextMenuStrip menu = Menu.New();
            Menu.Add(menu, Lang.T("btn.duplicate"), "copy", DuplicateSelected);
            Menu.Add(menu, Lang.T("insp.moveup"), "chevronLeft", () => MoveSelected(-1));
            Menu.Add(menu, Lang.T("insp.movedown"), "chevronRight", () => MoveSelected(1));
            Menu.Separator(menu);
            Menu.Add(menu, Lang.T("editor.addblock"), "plus", () =>
            {
                StackLayout stack = SelectedBlock != null ? FindStack(SelectedBlock, false) : null;
                if (stack == null)
                {
                    ShowAddMenu(PointToClient(Cursor.Position), new StackLayout { Element = SelectedElement, Nodes = SelectedElement.Blocks });
                    return;
                }
                ShowAddMenu(PointToClient(Cursor.Position), stack);
            });
            Menu.Separator(menu);
            Menu.Add(menu, Lang.T("insp.deleteblock"), "trash", DeleteSelected, true);
            menu.Show(this, location);
        }

        private void ShowElementMenu(Point location)
        {
            ContextMenuStrip menu = Menu.New();
            Menu.Add(menu, Lang.T("editor.addblock"), "plus", () =>
            {
                ShowAddMenu(PointToClient(Cursor.Position), new StackLayout { Element = SelectedElement, Nodes = SelectedElement.Blocks });
            });
            Menu.Separator(menu);
            Menu.Add(menu, Lang.T("insp.deleteelement"), "trash", DeleteSelected, true);
            menu.Show(this, location);
        }

        private void ShowCanvasMenu(Point location)
        {
            ContextMenuStrip menu = Menu.New();
            Menu.Add(menu, Lang.T("editor.addblock"), "plus", () =>
            {
                if (Project == null || Project.Elements.Count == 0)
                {
                    return;
                }
                ShowAddMenu(PointToClient(Cursor.Position), new StackLayout { Element = Project.Elements[0], Nodes = Project.Elements[0].Blocks });
            }, true, Project != null && Project.Elements.Count > 0);
            menu.Show(this, location);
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

        private static Color ElementTint(ScriptElement element)
        {
            if (element.Kind == "command" || element.Kind == "console")
            {
                return Hex("#2AD6EC");
            }
            if (element.Kind == "function")
            {
                return Hex("#F5B759");
            }
            if (element.Kind == "class")
            {
                return Hex("#34D399");
            }
            EventDef def = Catalog.Event(element.Key);
            if (def == null)
            {
                return Theme.P.Accent;
            }
            switch (def.Key)
            {
                case "spawn": return Hex("#34D399");
                case "text": return Hex("#7C5CFF");
                case "area": return Hex("#2AD6EC");
                case "death": return Hex("#F05B6C");
                case "kill": return Hex("#F05B6C");
                case "money": return Hex("#F5B759");
                case "minute":
                case "hour": return Hex("#2AD6EC");
                default: return Theme.P.Accent;
            }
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

        private static string ElementSubtitle(ScriptElement element)
        {
            if (element.Kind == "command")
            {
                return string.IsNullOrEmpty(element.Description) ? "Commande chat" : element.Description;
            }
            if (element.Kind == "console")
            {
                return "Commande console";
            }
            if (element.Kind == "function")
            {
                return string.IsNullOrEmpty(element.ClassName) ? "Fonction du plugin" : "Classe " + element.ClassName;
            }
            if (element.Kind == "class")
            {
                return "Classe de fonctions";
            }
            EventDef def = Catalog.Event(element.Key);
            return def != null ? "Plugin." + def.Method : "";
        }

        private string Summary(BlockNode node)
        {
            BlockDef def = Catalog.Block(node.Type);
            if (def == null)
            {
                return "";
            }
            List<string> parts = new List<string>();
            foreach (ParamDef param in def.Params)
            {
                if (param.Kind == ParamKind.Choice)
                {
                    string choice = node.Get(param.Key);
                    if (!string.IsNullOrEmpty(choice))
                    {
                        parts.Add(choice);
                    }
                    continue;
                }
                string value = node.Get(param.Key);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value.Replace("\n", " "));
                }
            }
            if (def.HasAlt && node.Alt.Count > 0)
            {
                parts.Add("+ " + Lang.T("insp.alt"));
            }
            string text = string.Join(" · ", parts.ToArray());
            return UiKit.Short(text, 74);
        }
    }
}
