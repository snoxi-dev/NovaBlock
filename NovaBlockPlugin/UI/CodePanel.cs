using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.UI
{
    public sealed class CodePanel : Control
    {
        private enum TokKind
        {
            Plain,
            Keyword,
            Str,
            Type,
            Number,
            Punct
        }

        private sealed class Token
        {
            public string Text;
            public TokKind Kind;
        }

        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "using", "namespace", "public", "private", "protected", "internal", "class", "void", "override", "new",
            "if", "else", "foreach", "in", "return", "for", "int", "string", "double", "bool", "float", "delegate",
            "base", "true", "false", "null", "var", "yield", "static", "readonly", "const", "virtual", "get", "set",
            "this", "break", "continue", "while", "as", "is", "out", "ref", "params", "sealed", "abstract", "enum"
        };

        private string _code = "";
        private string[] _lines = new string[0];
        private int _scroll;
        private int _hscroll;
        private float _lineHeight = 18f;
        private Rectangle _copyRect;

        public CodePanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.P.CodeBg;
            Font = Theme.Mono(9f);
        }

        public string Code
        {
            get { return _code; }
            set
            {
                _code = value ?? "";
                _lines = _code.Replace("\r", "").Split('\n');
                _scroll = 0;
                Invalidate();
            }
        }

        public int LineCount
        {
            get { return _lines.Length; }
        }

        public void ScrollToBottom()
        {
            _scroll = Math.Max(0, _lines.Length * (int)_lineHeight - (Height - 60));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Setup(g);
            using (SolidBrush brush = new SolidBrush(Theme.P.CodeBg))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            Theme.FillRound(g, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 10, Theme.P.CodeBg);
            Theme.StrokeRound(g, new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 10, Theme.P.Border, 1f);

            using (SolidBrush brush = new SolidBrush(Theme.P.Surface))
            {
                g.FillRectangle(brush, new RectangleF(1, 1, Width - 2, 42));
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Text))
            {
                g.DrawString(Lang.T("editor.code"), Theme.Ui(9.5f, true), brush, 14, 12);
            }
            using (SolidBrush brush = new SolidBrush(Theme.P.Muted))
            {
                string stats = _lines.Length + " " + Lang.T("status.lines") + "  ·  " + _code.Length + " chars";
                g.DrawString(stats, Theme.Ui(8f), brush, 108, 14);
            }

            _copyRect = new Rectangle(Width - 96, 8, 82, 26);
            Color copyBg = Theme.Alpha(Theme.P.Accent, 24);
            Theme.FillRound(g, _copyRect, 7, copyBg);
            IconSvg.Draw(g, "copy", new RectangleF(_copyRect.X + 9, _copyRect.Y + 7, 12, 12), Theme.P.Accent, 1.7f);
            using (SolidBrush brush = new SolidBrush(Theme.P.Accent))
            {
                g.DrawString(Lang.T("btn.copy"), Theme.Ui(8.5f, true), brush, _copyRect.X + 26, _copyRect.Y + 6);
            }

            Font mono = Theme.Mono(9f);
            _lineHeight = mono.GetHeight(g) + 3.5f;
            RectangleF area = new RectangleF(1, 43, Width - 2, Height - 44);
            g.SetClip(area);
            float gutter = 44;
            float startY = 51 - _scroll;
            int visible = (int)(area.Height / _lineHeight) + 2;
            int first = Math.Max(0, _scroll / (int)_lineHeight);
            for (int i = first; i < Math.Min(_lines.Length, first + visible); i++)
            {
                float y = startY + i * _lineHeight;
                if (y + _lineHeight < area.Y || y > area.Bottom)
                {
                    continue;
                }
                using (SolidBrush brush = new SolidBrush(Theme.Alpha(Theme.P.Muted, 130)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far })
                {
                    g.DrawString((i + 1).ToString(), Theme.Mono(8f), brush, new RectangleF(8, y, gutter - 14, _lineHeight), sf);
                }
                float x = gutter - _hscroll;
                foreach (Token token in Tokenize(_lines[i]))
                {
                    if (string.IsNullOrEmpty(token.Text))
                    {
                        continue;
                    }
                    using (SolidBrush brush = new SolidBrush(ColorFor(token.Kind)))
                    {
                        g.DrawString(token.Text, mono, brush, x, y);
                    }
                    x += g.MeasureString(token.Text, mono).Width;
                }
            }
            g.ResetClip();
            DrawScrollbar(g);
        }

        private void DrawScrollbar(Graphics g)
        {
            int total = _lines.Length * (int)_lineHeight;
            int view = Height - 52;
            if (total <= view)
            {
                return;
            }
            float thumb = Math.Max(34, view * (view / (float)total));
            float t = _scroll / (float)Math.Max(1, total - view);
            float y = 48 + (view - thumb) * t;
            Theme.FillRound(g, new RectangleF(Width - 7, y, 3.5f, thumb), 2, Theme.Alpha(Theme.P.Muted, 120));
        }

        private Color ColorFor(TokKind kind)
        {
            bool dark = Theme.Mode == ThemeMode.Dark;
            switch (kind)
            {
                case TokKind.Keyword: return dark ? Color.FromArgb(199, 146, 234) : Color.FromArgb(124, 58, 237);
                case TokKind.Str: return dark ? Color.FromArgb(165, 224, 117) : Color.FromArgb(14, 124, 72);
                case TokKind.Type: return dark ? Color.FromArgb(130, 210, 232) : Color.FromArgb(11, 114, 133);
                case TokKind.Number: return dark ? Color.FromArgb(245, 183, 89) : Color.FromArgb(180, 83, 9);
                case TokKind.Punct: return dark ? Color.FromArgb(126, 140, 166) : Color.FromArgb(148, 163, 184);
                default: return Theme.P.CodeText;
            }
        }

        private static List<Token> Tokenize(string line)
        {
            List<Token> tokens = new List<Token>();
            if (line == null)
            {
                return tokens;
            }
            int i = 0;
            while (i < line.Length)
            {
                char c = line[i];
                if (c == '"')
                {
                    int start = i;
                    i++;
                    while (i < line.Length)
                    {
                        if (line[i] == '\\')
                        {
                            i += 2;
                            continue;
                        }
                        if (line[i] == '"')
                        {
                            i++;
                            break;
                        }
                        i++;
                    }
                    tokens.Add(new Token { Text = line.Substring(start, Math.Min(line.Length, i) - start), Kind = TokKind.Str });
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int start = i;
                    while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '_'))
                    {
                        i++;
                    }
                    string word = line.Substring(start, i - start);
                    TokKind kind = Keywords.Contains(word) ? TokKind.Keyword : (char.IsUpper(word[0]) ? TokKind.Type : TokKind.Plain);
                    tokens.Add(new Token { Text = word, Kind = kind });
                    continue;
                }
                if (char.IsDigit(c))
                {
                    int start = i;
                    while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '.'))
                    {
                        i++;
                    }
                    tokens.Add(new Token { Text = line.Substring(start, i - start), Kind = TokKind.Number });
                    continue;
                }
                if (char.IsWhiteSpace(c))
                {
                    int start = i;
                    while (i < line.Length && char.IsWhiteSpace(line[i]))
                    {
                        i++;
                    }
                    tokens.Add(new Token { Text = line.Substring(start, i - start), Kind = TokKind.Plain });
                    continue;
                }
                tokens.Add(new Token { Text = c.ToString(), Kind = TokKind.Punct });
                i++;
            }
            return tokens;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if ((ModifierKeys & Keys.Shift) == Keys.Shift)
            {
                _hscroll = Math.Max(0, _hscroll - e.Delta / 2);
                Invalidate();
                return;
            }
            int total = _lines.Length * (int)_lineHeight;
            int max = Math.Max(0, total - (Height - 60));
            _scroll = Math.Max(0, Math.Min(max, _scroll - e.Delta / 2));
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (_copyRect.Contains(e.Location))
            {
                try
                {
                    Clipboard.SetText(_code);
                }
                catch
                {
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int total = _lines.Length * (int)_lineHeight;
            int max = Math.Max(0, total - (Height - 60));
            if (_scroll > max)
            {
                _scroll = max;
            }
        }
    }
}
