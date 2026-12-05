using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NovaBlockPlugin.Core
{
    public sealed class JsonWriter
    {
        private readonly StringBuilder _sb = new StringBuilder();
        private readonly List<bool> _first = new List<bool>();
        private bool _expectValue;

        private void NewLine()
        {
            if (_first.Count == 0)
            {
                return;
            }
            _sb.Append('\n');
            _sb.Append(' ', _first.Count * 2);
        }

        private void BeforeItem()
        {
            if (_expectValue)
            {
                _expectValue = false;
                return;
            }
            if (_first.Count == 0)
            {
                return;
            }
            if (!_first[_first.Count - 1])
            {
                _sb.Append(',');
            }
            _first[_first.Count - 1] = false;
            NewLine();
        }

        public JsonWriter Key(string key)
        {
            BeforeItem();
            _sb.Append(Quote(key));
            _sb.Append(": ");
            _expectValue = true;
            return this;
        }

        public JsonWriter BeginObject()
        {
            BeforeItem();
            _sb.Append('{');
            _first.Add(true);
            return this;
        }

        public JsonWriter EndObject()
        {
            bool any = false;
            if (_first.Count > 0)
            {
                any = !_first[_first.Count - 1];
                _first.RemoveAt(_first.Count - 1);
            }
            if (any)
            {
                NewLine();
            }
            _sb.Append('}');
            return this;
        }

        public JsonWriter BeginArray()
        {
            BeforeItem();
            _sb.Append('[');
            _first.Add(true);
            return this;
        }

        public JsonWriter EndArray()
        {
            bool any = false;
            if (_first.Count > 0)
            {
                any = !_first[_first.Count - 1];
                _first.RemoveAt(_first.Count - 1);
            }
            if (any)
            {
                NewLine();
            }
            _sb.Append(']');
            return this;
        }

        public JsonWriter Value(string value)
        {
            BeforeItem();
            _sb.Append(Quote(value));
            return this;
        }

        public JsonWriter Raw(string value)
        {
            BeforeItem();
            _sb.Append(value);
            return this;
        }

        public JsonWriter Value(double value)
        {
            BeforeItem();
            _sb.Append(value.ToString("0.####", CultureInfo.InvariantCulture));
            return this;
        }

        public JsonWriter Value(bool value)
        {
            BeforeItem();
            _sb.Append(value ? "true" : "false");
            return this;
        }

        public static string Quote(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }
            StringBuilder sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 32)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        public override string ToString()
        {
            return _sb.ToString();
        }
    }

    public static class Json
    {
        public static object Parse(string text)
        {
            int index = 0;
            object value = ParseValue(text, ref index);
            return value;
        }

        private static void SkipWhite(string text, ref int i)
        {
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
        }

        private static object ParseValue(string text, ref int i)
        {
            if (text == null)
            {
                return null;
            }
            SkipWhite(text, ref i);
            if (i >= text.Length)
            {
                return null;
            }
            char c = text[i];
            if (c == '{')
            {
                i++;
                Dictionary<string, object> obj = new Dictionary<string, object>();
                SkipWhite(text, ref i);
                if (i < text.Length && text[i] == '}')
                {
                    i++;
                    return obj;
                }
                while (i < text.Length)
                {
                    SkipWhite(text, ref i);
                    if (i >= text.Length || text[i] != '"')
                    {
                        break;
                    }
                    string key = ParseString(text, ref i);
                    SkipWhite(text, ref i);
                    if (i < text.Length && text[i] == ':')
                    {
                        i++;
                    }
                    obj[key] = ParseValue(text, ref i);
                    SkipWhite(text, ref i);
                    if (i < text.Length && text[i] == ',')
                    {
                        i++;
                        continue;
                    }
                    if (i < text.Length && text[i] == '}')
                    {
                        i++;
                    }
                    break;
                }
                return obj;
            }
            if (c == '[')
            {
                i++;
                List<object> list = new List<object>();
                SkipWhite(text, ref i);
                if (i < text.Length && text[i] == ']')
                {
                    i++;
                    return list;
                }
                while (i < text.Length)
                {
                    list.Add(ParseValue(text, ref i));
                    SkipWhite(text, ref i);
                    if (i < text.Length && text[i] == ',')
                    {
                        i++;
                        continue;
                    }
                    if (i < text.Length && text[i] == ']')
                    {
                        i++;
                    }
                    break;
                }
                return list;
            }
            if (c == '"')
            {
                return ParseString(text, ref i);
            }
            if (string.CompareOrdinal(text, i, "true", 0, 4) == 0)
            {
                i += 4;
                return true;
            }
            if (string.CompareOrdinal(text, i, "false", 0, 5) == 0)
            {
                i += 5;
                return false;
            }
            if (string.CompareOrdinal(text, i, "null", 0, 4) == 0)
            {
                i += 4;
                return null;
            }
            int start = i;
            while (i < text.Length && (char.IsDigit(text[i]) || text[i] == '-' || text[i] == '+' || text[i] == '.' || text[i] == 'e' || text[i] == 'E'))
            {
                i++;
            }
            double number;
            string raw = text.Substring(start, i - start);
            if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out number))
            {
                return number;
            }
            return null;
        }

        private static string ParseString(string text, ref int i)
        {
            StringBuilder sb = new StringBuilder();
            i++;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '"')
                {
                    i++;
                    break;
                }
                if (c == '\\' && i + 1 < text.Length)
                {
                    i++;
                    char e = text[i];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 < text.Length)
                            {
                                int code;
                                if (int.TryParse(text.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                {
                                    sb.Append((char)code);
                                    i += 4;
                                }
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                    i++;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        public static Dictionary<string, object> AsObject(object value)
        {
            return value as Dictionary<string, object> ?? new Dictionary<string, object>();
        }

        public static List<object> AsList(object value)
        {
            return value as List<object> ?? new List<object>();
        }

        public static string Str(Dictionary<string, object> obj, string key, string def = "")
        {
            object v;
            if (obj != null && obj.TryGetValue(key, out v) && v != null)
            {
                return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
            }
            return def;
        }

        public static int Int(Dictionary<string, object> obj, string key, int def = 0)
        {
            object v;
            if (obj != null && obj.TryGetValue(key, out v) && v != null)
            {
                if (v is double)
                {
                    return (int)(double)v;
                }
                int n;
                if (int.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), out n))
                {
                    return n;
                }
            }
            return def;
        }

        public static bool Bool(Dictionary<string, object> obj, string key, bool def = false)
        {
            object v;
            if (obj != null && obj.TryGetValue(key, out v) && v != null)
            {
                if (v is bool)
                {
                    return (bool)v;
                }
            }
            return def;
        }
    }
}
