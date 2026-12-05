using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace NovaBlockPlugin.Core
{
    public static class IconSvg
    {
        private static readonly Dictionary<string, string[]> Paths = new Dictionary<string, string[]>
        {
            { "logo", new[] { "M12 2.6 L20.5 7.4 L20.5 16.6 L12 21.4 L3.5 16.6 L3.5 7.4 Z", "M3.5 7.4 L12 12.2 L20.5 7.4", "M12 12.2 L12 21.4" } },
            { "cube", new[] { "M12 3.5 L19.5 7.8 L19.5 16.2 L12 20.5 L4.5 16.2 L4.5 7.8 Z", "M4.5 7.8 L12 12 L19.5 7.8", "M12 12 L12 20.5" } },
            { "home", new[] { "M3.5 10.5 L12 3.5 L20.5 10.5 L20.5 20.5 L3.5 20.5 Z", "M9.5 20.5 L9.5 14 L14.5 14 L14.5 20.5" } },
            { "plus", new[] { "M12 5 L12 19", "M5 12 L19 12" } },
            { "minus", new[] { "M5 12 L19 12" } },
            { "close", new[] { "M6.5 6.5 L17.5 17.5", "M17.5 6.5 L6.5 17.5" } },
            { "check", new[] { "M5 12.5 L10 17.5 L19 6.5" } },
            { "chevronDown", new[] { "M6 9.5 L12 15.5 L18 9.5" } },
            { "chevronLeft", new[] { "M14.5 6 L8.5 12 L14.5 18" } },
            { "chevronRight", new[] { "M9.5 6 L15.5 12 L9.5 18" } },
            { "arrowRight", new[] { "M4 12 L19 12", "M13 6 L19 12 L13 18" } },
            { "return", new[] { "M20 6 L20 13 L6 13", "M10 8.5 L5.5 13 L10 17.5" } },
            { "folder", new[] { "M3.5 7.5 C3.5 6.9 4 6.5 4.5 6.5 L9.5 6.5 L11.5 8.5 L19.5 8.5 C20 8.5 20.5 8.9 20.5 9.5 L20.5 18 C20.5 18.6 20 19 19.5 19 L4.5 19 C4 19 3.5 18.6 3.5 18 Z" } },
            { "save", new[] { "M5 4.5 L16.5 4.5 L19.5 7.5 L19.5 19.5 L4.5 19.5 L4.5 5 Z", "M8 4.5 L8 10 L16 10 L16 4.5", "M8 14 L16 14 L16 19.5 L8 19.5 Z" } },
            { "code", new[] { "M9 7 L4 12 L9 17", "M15 7 L20 12 L15 17" } },
            { "bolt", new[] { "M13 2.8 L5 13.5 L11 13.5 L10 21.2 L19 10 L12.5 10 Z" } },
            { "gear", new[] { "M12 2.5 L12 5.2", "M12 18.8 L12 21.5", "M2.5 12 L5.2 12", "M18.8 12 L21.5 12", "M5.3 5.3 L7.2 7.2", "M16.8 16.8 L18.7 18.7", "M18.7 5.3 L16.8 7.2", "M7.2 16.8 L5.3 18.7", "M12 7.4 C14.5 7.4 16.6 9.5 16.6 12 C16.6 14.5 14.5 16.6 12 16.6 C9.5 16.6 7.4 14.5 7.4 12 C7.4 9.5 9.5 7.4 12 7.4 Z", "M12 10.4 C12.9 10.4 13.6 11.1 13.6 12 C13.6 12.9 12.9 13.6 12 13.6 C11.1 13.6 10.4 12.9 10.4 12 C10.4 11.1 11.1 10.4 12 10.4 Z" } },
            { "sun", new[] { "M12 8.5 C13.9 8.5 15.5 10.1 15.5 12 C15.5 13.9 13.9 15.5 12 15.5 C10.1 15.5 8.5 13.9 8.5 12 C8.5 10.1 10.1 8.5 12 8.5 Z", "M12 2.5 L12 5", "M12 19 L12 21.5", "M2.5 12 L5 12", "M19 12 L21.5 12", "M5.2 5.2 L7 7", "M17 17 L18.8 18.8", "M18.8 5.2 L17 7", "M7 17 L5.2 18.8" } },
            { "moon", new[] { "M20 14.5 C18.5 16.5 15.8 17.5 13.2 16.9 C9.1 15.9 6.4 11.8 7.3 7.7 C7.8 5.5 9.3 3.7 11.2 2.7 C7.4 3 4.4 6 4.1 9.9 C3.7 14.5 7.3 18.5 11.9 18.9 C15.1 19.2 18 17.5 19.6 14.8 Z" } },
            { "globe", new[] { "M12 3.5 C16.7 3.5 20.5 7.3 20.5 12 C20.5 16.7 16.7 20.5 12 20.5 C7.3 20.5 3.5 16.7 3.5 12 C3.5 7.3 7.3 3.5 12 3.5 Z", "M3.8 12 L20.2 12", "M12 3.6 C8.8 6.1 8.8 17.9 12 20.4 C15.2 17.9 15.2 6.1 12 3.6 Z", "M5 7.5 C7.5 8.7 16.5 8.7 19 7.5", "M5 16.5 C7.5 15.3 16.5 15.3 19 16.5" } },
            { "search", new[] { "M10.5 4 C14.1 4 17 6.9 17 10.5 C17 14.1 14.1 17 10.5 17 C6.9 17 4 14.1 4 10.5 C4 6.9 6.9 4 10.5 4 Z", "M15.2 15.2 L20 20" } },
            { "player", new[] { "M12 11.5 C14.5 11.5 16.4 9.5 16.4 7 C16.4 4.5 14.4 2.5 12 2.5 C9.6 2.5 7.6 4.5 7.6 7 C7.6 9.5 9.5 11.5 12 11.5 Z", "M4 21 C4 16.6 7.6 13.5 12 13.5 C16.4 13.5 20 16.6 20 21" } },
            { "users", new[] { "M9 11 C11 11 12.6 9.3 12.6 7.2 C12.6 5.1 11 3.5 9 3.5 C7 3.5 5.4 5.1 5.4 7.2 C5.4 9.3 7 11 9 11 Z", "M2.8 20 C2.8 16.5 5.6 14 9 14 C12.4 14 15.2 16.5 15.2 20", "M16 4.2 C17.6 4.6 18.8 6 18.8 7.8 C18.8 9.4 17.9 10.7 16.6 11.3", "M17.5 14.3 C19.8 15.2 21.2 17.3 21.2 20" } },
            { "chat", new[] { "M4 5.5 L20 5.5 L20 16 L12.5 16 L8 20 L8 16 L4 16 Z", "M8 9.5 L16 9.5", "M8 12.5 L13 12.5" } },
            { "bell", new[] { "M12 3 C15.3 3 18 5.7 18 9 L18 14 L20 16.5 L4 16.5 L6 14 L6 9 C6 5.7 8.7 3 12 3 Z", "M10 19 C10.4 20.2 11.1 20.8 12 20.8 C12.9 20.8 13.6 20.2 14 19" } },
            { "megaphone", new[] { "M4 10 L4 14 L8 14 L15 19 L15 5 L8 10 Z", "M17.5 9 C18.7 10 18.7 14 17.5 15" } },
            { "monitor", new[] { "M3.5 4.5 L20.5 4.5 L20.5 17 L3.5 17 Z", "M12 17 L12 20.5", "M8 20.5 L16 20.5" } },
            { "panel", new[] { "M3.5 4.5 L20.5 4.5 L20.5 19.5 L3.5 19.5 Z", "M3.5 8.5 L20.5 8.5", "M8 8.5 L8 19.5" } },
            { "wallet", new[] { "M3.5 7.5 C3.5 6.4 4.4 5.5 5.5 5.5 L18 5.5 L18 8", "M3.5 7.5 L3.5 17.5 C3.5 18.6 4.4 19.5 5.5 19.5 L19 19.5 L19 9.5 L5.5 9.5", "M15.5 13.5 L16.5 13.5" } },
            { "bank", new[] { "M3.5 9.5 L12 4 L20.5 9.5", "M6 10.5 L6 17.5", "M10 10.5 L10 17.5", "M14 10.5 L14 17.5", "M18 10.5 L18 17.5", "M3.5 19.5 L20.5 19.5" } },
            { "box", new[] { "M4 8 L12 4 L20 8 L20 16 L12 20 L4 16 Z", "M4 8 L12 12 L20 8", "M12 12 L12 20" } },
            { "target", new[] { "M12 3.5 C16.7 3.5 20.5 7.3 20.5 12 C20.5 16.7 16.7 20.5 12 20.5 C7.3 20.5 3.5 16.7 3.5 12 C3.5 7.3 7.3 3.5 12 3.5 Z", "M12 7.5 C14.5 7.5 16.5 9.5 16.5 12 C16.5 14.5 14.5 16.5 12 16.5 C9.5 16.5 7.5 14.5 7.5 12 C7.5 9.5 9.5 7.5 12 7.5 Z", "M12 11 C12.6 11 13 11.4 13 12 C13 12.6 12.6 13 12 13 C11.4 13 11 12.6 11 12 C11 11.4 11.4 11 12 11 Z" } },
            { "heart", new[] { "M12 20.5 C7 16.5 3.5 13.6 3.5 9.8 C3.5 6.9 5.7 4.8 8.5 4.8 C10.2 4.8 11.5 5.7 12 6.8 C12.5 5.7 13.8 4.8 15.5 4.8 C18.3 4.8 20.5 6.9 20.5 9.8 C20.5 13.6 17 16.5 12 20.5 Z" } },
            { "edit", new[] { "M4 20 L4.8 16.2 L16.2 4.8 C17 4 18.3 4 19.1 4.8 L19.2 4.9 C20 5.7 20 7 19.2 7.8 L7.8 19.2 Z", "M14.5 6.5 L17.5 9.5" } },
            { "shield", new[] { "M12 3 L20 6 L20 12 C20 17 16.3 20 12 21 C7.7 20 4 17 4 12 L4 6 Z", "M9 12 L11.3 14.3 L15.5 9.8" } },
            { "branch", new[] { "M6 4 L6 20", "M6 9 C10 9 12 7 16 7", "M6 15 C10 15 12 17 16 17", "M16 5 C17.1 5 18 5.9 18 7 C18 8.1 17.1 9 16 9 C14.9 9 14 8.1 14 7 C14 5.9 14.9 5 16 5 Z", "M16 15 C17.1 15 18 15.9 18 17 C18 18.1 17.1 19 16 19 C14.9 19 14 18.1 14 17 C14 15.9 14.9 15 16 15 Z" } },
            { "clock", new[] { "M12 3.5 C16.7 3.5 20.5 7.3 20.5 12 C20.5 16.7 16.7 20.5 12 20.5 C7.3 20.5 3.5 16.7 3.5 12 C3.5 7.3 7.3 3.5 12 3.5 Z", "M12 7 L12 12.5 L16 14.5" } },
            { "terminal", new[] { "M3.5 5 L20.5 5 L20.5 19 L3.5 19 Z", "M7 9 L10.5 12.5 L7 16", "M12.5 16.5 L17 16.5" } },
            { "variable", new[] { "M8.5 4 C6.5 4 6.5 8 6.5 9 C6.5 11 5 12 4 12 C5 12 6.5 13 6.5 15 C6.5 16 6.5 20 8.5 20", "M15.5 4 C17.5 4 17.5 8 17.5 9 C17.5 11 19 12 20 12 C19 12 17.5 13 17.5 15 C17.5 16 17.5 20 15.5 20" } },
            { "function", new[] { "M9 4 C7.5 4 7 4.8 7 6.2 L7 17.8 C7 19.2 6.5 20 5 20", "M4.5 10 L12 10", "M14.5 9 L14.5 20", "M20 9 L14.5 9", "M16 15 L20 20", "M20 15 L16 20" } },
            { "layers", new[] { "M12 3.5 L20.5 8 L12 12.5 L3.5 8 Z", "M3.5 12 L12 16.5 L20.5 12", "M3.5 16 L12 20.5 L20.5 16" } },
            { "sparkle", new[] { "M12 3 L13.8 9.5 L20.5 11.5 L13.8 13.5 L12 20 L10.2 13.5 L3.5 11.5 L10.2 9.5 Z" } },
            { "trash", new[] { "M4.5 7 L19.5 7", "M9 7 L9 4.5 L15 4.5 L15 7", "M6 7 L7 20 L17 20 L18 7", "M10 10.5 L10 16.5", "M14 10.5 L14 16.5" } },
            { "copy", new[] { "M8.5 8.5 L20 8.5 L20 20 L8.5 20 Z", "M4 15.5 L4 4 L15.5 4 L15.5 8.5" } },
            { "database", new[] { "M12 4 C16.4 4 20 5.3 20 7 C20 8.7 16.4 10 12 10 C7.6 10 4 8.7 4 7 C4 5.3 7.6 4 12 4 Z", "M4 7 L4 17 C4 18.7 7.6 20 12 20 C16.4 20 20 18.7 20 17 L20 7", "M4 12 C4 13.7 7.6 15 12 15 C16.4 15 20 13.7 20 12" } },
            { "server", new[] { "M3.5 4.5 L20.5 4.5 L20.5 10 L3.5 10 Z", "M3.5 14 L20.5 14 L20.5 19.5 L3.5 19.5 Z", "M7 7.2 L7.5 7.2", "M7 16.7 L7.5 16.7", "M17 7.2 L17.5 7.2", "M17 16.7 L17.5 16.7" } },
            { "lock", new[] { "M6.5 10.5 L17.5 10.5 L17.5 20 L6.5 20 Z", "M8.5 10.5 L8.5 7.5 C8.5 5.6 10 4 12 4 C14 4 15.5 5.6 15.5 7.5 L15.5 10.5" } },
            { "dots", new[] { "M6 12 L6.5 12", "M12 12 L12.5 12", "M18 12 L18.5 12" } },
            { "external", new[] { "M14 4 L20 4 L20 10", "M20 4 L11 13", "M17 14 L17 20 L4 20 L4 7 L10 7" } }
        };

        private static readonly Dictionary<string, List<GraphicsPath>> Cache = new Dictionary<string, List<GraphicsPath>>();

        public static void Draw(Graphics g, string icon, RectangleF box, Color color, float thickness = 1.7f, double time = 0, string anim = null)
        {
            List<GraphicsPath> paths = GetPaths(icon);
            if (paths == null || paths.Count == 0)
            {
                paths = GetPaths("cube");
            }
            if (paths == null)
            {
                return;
            }
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Min(box.Width, box.Height) / 24f;
            if (scale <= 0)
            {
                g.Restore(state);
                return;
            }
            g.TranslateTransform(box.X + box.Width / 2f, box.Y + box.Height / 2f);
            if (anim == "rotate")
            {
                g.RotateTransform((float)((time * 26.0) % 360.0));
            }
            else if (anim == "spin")
            {
                g.RotateTransform((float)((time * 120.0) % 360.0));
            }
            else if (anim == "pulse")
            {
                float s = 0.9f + 0.1f * (float)((Math.Sin(time * 2.6) + 1.0) / 2.0);
                g.ScaleTransform(s, s);
            }
            else if (anim == "float")
            {
                g.TranslateTransform(0, (float)(Math.Sin(time * 1.7) * 0.9));
            }
            g.TranslateTransform(-12f * scale, -12f * scale);
            g.ScaleTransform(scale, scale);
            using (Pen pen = new Pen(color, Math.Max(0.6f, thickness)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                foreach (GraphicsPath path in paths)
                {
                    g.DrawPath(pen, path);
                }
            }
            g.Restore(state);
        }

        private static List<GraphicsPath> GetPaths(string icon)
        {
            if (icon == null)
            {
                icon = "cube";
            }
            List<GraphicsPath> cached;
            if (Cache.TryGetValue(icon, out cached))
            {
                return cached;
            }
            string[] data;
            if (!Paths.TryGetValue(icon, out data))
            {
                return null;
            }
            List<GraphicsPath> list = new List<GraphicsPath>();
            foreach (string d in data)
            {
                try
                {
                    list.Add(Parse(d));
                }
                catch
                {
                }
            }
            Cache[icon] = list;
            return list;
        }

        private static GraphicsPath Parse(string d)
        {
            GraphicsPath path = new GraphicsPath();
            int i = 0;
            char cmd = 'M';
            PointF cur = new PointF(0, 0);
            PointF start = new PointF(0, 0);
            bool figure = false;

            while (true)
            {
                Skip(d, ref i);
                if (i >= d.Length)
                {
                    break;
                }
                if (char.IsLetter(d[i]))
                {
                    cmd = d[i];
                    i++;
                }
                char upper = char.ToUpperInvariant(cmd);
                if (upper == 'Z')
                {
                    if (figure)
                    {
                        path.CloseFigure();
                        figure = false;
                    }
                    cur = start;
                    continue;
                }
                if (i >= d.Length)
                {
                    break;
                }
                if (upper == 'M')
                {
                    float x = Next(d, ref i);
                    float y = Next(d, ref i);
                    if (cmd == 'm')
                    {
                        x += cur.X;
                        y += cur.Y;
                    }
                    if (figure)
                    {
                        path.StartFigure();
                    }
                    else
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddLine(x, y, x, y);
                    cur = new PointF(x, y);
                    start = cur;
                    cmd = cmd == 'm' ? 'l' : 'L';
                }
                else if (upper == 'L')
                {
                    float x = Next(d, ref i);
                    float y = Next(d, ref i);
                    if (cmd == 'l')
                    {
                        x += cur.X;
                        y += cur.Y;
                    }
                    if (!figure)
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddLine(cur, new PointF(x, y));
                    cur = new PointF(x, y);
                }
                else if (upper == 'H')
                {
                    float x = Next(d, ref i);
                    if (cmd == 'h')
                    {
                        x += cur.X;
                    }
                    if (!figure)
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddLine(cur, new PointF(x, cur.Y));
                    cur = new PointF(x, cur.Y);
                }
                else if (upper == 'V')
                {
                    float y = Next(d, ref i);
                    if (cmd == 'v')
                    {
                        y += cur.Y;
                    }
                    if (!figure)
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddLine(cur, new PointF(cur.X, y));
                    cur = new PointF(cur.X, y);
                }
                else if (upper == 'C')
                {
                    float x1 = Next(d, ref i);
                    float y1 = Next(d, ref i);
                    float x2 = Next(d, ref i);
                    float y2 = Next(d, ref i);
                    float x = Next(d, ref i);
                    float y = Next(d, ref i);
                    if (cmd == 'c')
                    {
                        x1 += cur.X; y1 += cur.Y;
                        x2 += cur.X; y2 += cur.Y;
                        x += cur.X; y += cur.Y;
                    }
                    if (!figure)
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddBezier(cur, new PointF(x1, y1), new PointF(x2, y2), new PointF(x, y));
                    cur = new PointF(x, y);
                }
                else if (upper == 'Q')
                {
                    float x1 = Next(d, ref i);
                    float y1 = Next(d, ref i);
                    float x = Next(d, ref i);
                    float y = Next(d, ref i);
                    if (cmd == 'q')
                    {
                        x1 += cur.X; y1 += cur.Y;
                        x += cur.X; y += cur.Y;
                    }
                    if (!figure)
                    {
                        path.StartFigure();
                        figure = true;
                    }
                    path.AddBezier(cur, new PointF(x1, y1), new PointF(x1, y1), new PointF(x, y));
                    cur = new PointF(x, y);
                }
                else
                {
                    break;
                }
            }
            return path;
        }

        private static void Skip(string d, ref int i)
        {
            while (i < d.Length && (char.IsWhiteSpace(d[i]) || d[i] == ','))
            {
                i++;
            }
        }

        private static float Next(string d, ref int i)
        {
            Skip(d, ref i);
            int start = i;
            if (i < d.Length && (d[i] == '-' || d[i] == '+'))
            {
                i++;
            }
            while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.'))
            {
                i++;
            }
            if (i < d.Length && (d[i] == 'e' || d[i] == 'E'))
            {
                i++;
                if (i < d.Length && (d[i] == '-' || d[i] == '+'))
                {
                    i++;
                }
                while (i < d.Length && char.IsDigit(d[i]))
                {
                    i++;
                }
            }
            string raw = d.Substring(start, i - start);
            float value;
            if (float.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return 0f;
        }
    }
}
