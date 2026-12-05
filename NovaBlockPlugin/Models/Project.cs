using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.Models
{
    public sealed class VarDef
    {
        public string Name = "";
        public string Type = "int";
        public string Value = "0";

        public VarDef Clone()
        {
            return new VarDef { Name = Name, Type = Type, Value = Value };
        }
    }

    public sealed class BlockNode
    {
        public string Id = ProjectData.NewId();
        public string Type = "";
        public Dictionary<string, string> Params = new Dictionary<string, string>();
        public List<BlockNode> Children = new List<BlockNode>();
        public List<BlockNode> Alt = new List<BlockNode>();

        public string Get(string key)
        {
            string v;
            return Params.TryGetValue(key, out v) ? v : "";
        }

        public string Get(string key, string fallback)
        {
            string v;
            if (Params.TryGetValue(key, out v) && !string.IsNullOrEmpty(v))
            {
                return v;
            }
            return fallback;
        }

        public BlockNode Clone(bool newIds)
        {
            BlockNode copy = new BlockNode();
            copy.Id = newIds ? ProjectData.NewId() : Id;
            copy.Type = Type;
            copy.Params = new Dictionary<string, string>(Params);
            foreach (BlockNode child in Children)
            {
                copy.Children.Add(child.Clone(newIds));
            }
            foreach (BlockNode child in Alt)
            {
                copy.Alt.Add(child.Clone(newIds));
            }
            return copy;
        }

        public int Count()
        {
            int total = 1;
            foreach (BlockNode child in Children)
            {
                total += child.Count();
            }
            foreach (BlockNode child in Alt)
            {
                total += child.Count();
            }
            return total;
        }
    }

    public sealed class ScriptElement
    {
        public string Id = ProjectData.NewId();
        public string Kind = "event";
        public string Key = "spawn";
        public string Name = "";
        public string Description = "";
        public string Usage = "";
        public string Aliases = "";
        public string ClassName = "";
        public List<BlockNode> Blocks = new List<BlockNode>();

        public bool HasPlayer
        {
            get
            {
                if (Kind == "command")
                {
                    return true;
                }
                EventDef def = Catalog.Event(Key);
                return def != null && def.HasPlayer;
            }
        }

        public bool HasArgs
        {
            get { return Kind == "command" || Kind == "console"; }
        }

        public bool IsCommand
        {
            get { return Kind == "command" || Kind == "console"; }
        }

        public string CommandText
        {
            get
            {
                string value = (Name ?? "").Trim();
                if (string.IsNullOrEmpty(value))
                {
                    value = "ma-commande";
                }
                if (value.StartsWith("/"))
                {
                    value = value.Substring(1);
                }
                return value.Replace(" ", "-");
            }
        }
    }

    public sealed class NovaProject
    {
        public string Name = "MonPlugin";
        public string Description = "";
        public string Author = "@snoxi_dev";
        public string Version = "1.0.0";
        public string Namespace = "MonPlugin";
        public string OutputDirectory = "";
        public string FilePath = "";
        public string Template = "empty";
        public List<VarDef> Fields = new List<VarDef>();
        public List<ScriptElement> Elements = new List<ScriptElement>();

        public string ClassName
        {
            get
            {
                string n = ProjectData.SafeIdent(Name);
                return string.IsNullOrEmpty(n) ? "MonPlugin" : n;
            }
        }

        public string RootNamespace
        {
            get
            {
                string n = ProjectData.SafeNamespace(Namespace);
                return string.IsNullOrEmpty(n) ? ClassName : n;
            }
        }

        public int BlockCount
        {
            get
            {
                int total = 0;
                foreach (ScriptElement e in Elements)
                {
                    foreach (BlockNode b in e.Blocks)
                    {
                        total += b.Count();
                    }
                }
                return total;
            }
        }

        public IEnumerable<ScriptElement> OfKind(string kind)
        {
            foreach (ScriptElement e in Elements)
            {
                if (e.Kind == kind)
                {
                    yield return e;
                }
            }
        }

        public List<ScriptElement> Functions
        {
            get { return new List<ScriptElement>(OfKind("function")); }
        }

        public List<string> ClassNames
        {
            get
            {
                List<string> names = new List<string>();
                foreach (ScriptElement e in Elements)
                {
                    if (e.Kind == "class")
                    {
                        names.Add(ProjectData.SafeIdent(e.Name));
                    }
                }
                return names;
            }
        }

        public string EffectiveOutput
        {
            get
            {
                if (!string.IsNullOrEmpty(OutputDirectory))
                {
                    return OutputDirectory;
                }
                if (!string.IsNullOrEmpty(FilePath))
                {
                    return Path.Combine(Path.GetDirectoryName(FilePath) ?? ".", "Build");
                }
                return Path.Combine(Storage.ProjectsDir, ClassName, "Build");
            }
        }

        public static NovaProject Create(string name, string description, string author, string version, string ns, string template)
        {
            NovaProject p = new NovaProject();
            p.Name = string.IsNullOrEmpty(name) ? "MonPlugin" : name.Trim();
            p.Description = description ?? "";
            p.Author = string.IsNullOrEmpty(author) ? "@snoxi_dev" : author.Trim();
            p.Version = string.IsNullOrEmpty(version) ? "1.0.0" : version.Trim();
            p.Namespace = string.IsNullOrEmpty(ns) ? ProjectData.SafeIdent(p.Name) : ns.Trim();
            p.Template = template ?? "empty";
            p.Fields.Add(new VarDef { Name = "rewardAmount", Type = "double", Value = "500" });

            if (p.Template == "welcome")
            {
                ScriptElement ev = new ScriptElement { Kind = "event", Key = "spawn" };
                BlockNode notify = Catalog.MakeBlock("notify");
                notify.Params["title"] = p.Name;
                notify.Params["message"] = Lang.Pick("Bienvenue sur le serveur !", "Welcome to the server!");
                BlockNode log = Catalog.MakeBlock("log");
                log.Params["message"] = Lang.Pick("Nouveau joueur connecte.", "A new player connected.");
                ev.Blocks.Add(notify);
                ev.Blocks.Add(log);
                p.Elements.Add(ev);
            }
            else if (p.Template == "command")
            {
                ScriptElement cmd = new ScriptElement
                {
                    Kind = "command",
                    Name = "info",
                    Description = Lang.Pick("Affiche les informations du serveur", "Shows server information"),
                    Usage = "/info"
                };
                BlockNode notify = Catalog.MakeBlock("notify");
                notify.Params["title"] = "Serveur";
                notify.Params["message"] = "Bienvenue sur notre serveur Nova-Life.";
                cmd.Blocks.Add(notify);
                p.Elements.Add(cmd);
            }
            return p;
        }

        public string ToJson()
        {
            JsonWriter w = new JsonWriter();
            w.BeginObject();
            w.Key("format").Value(1);
            w.Key("name").Value(Name);
            w.Key("description").Value(Description);
            w.Key("author").Value(Author);
            w.Key("version").Value(Version);
            w.Key("namespace").Value(Namespace);
            w.Key("output").Value(OutputDirectory);
            w.Key("template").Value(Template);
            w.Key("fields").BeginArray();
            foreach (VarDef f in Fields)
            {
                w.BeginObject();
                w.Key("name").Value(f.Name);
                w.Key("type").Value(f.Type);
                w.Key("value").Value(f.Value);
                w.EndObject();
            }
            w.EndArray();
            w.Key("elements").BeginArray();
            foreach (ScriptElement e in Elements)
            {
                w.BeginObject();
                w.Key("id").Value(e.Id);
                w.Key("kind").Value(e.Kind);
                w.Key("key").Value(e.Key);
                w.Key("name").Value(e.Name);
                w.Key("description").Value(e.Description);
                w.Key("usage").Value(e.Usage);
                w.Key("aliases").Value(e.Aliases);
                w.Key("class").Value(e.ClassName);
                w.Key("blocks").BeginArray();
                foreach (BlockNode b in e.Blocks)
                {
                    WriteBlock(w, b);
                }
                w.EndArray();
                w.EndObject();
            }
            w.EndArray();
            w.EndObject();
            return w.ToString();
        }

        private static void WriteBlock(JsonWriter w, BlockNode b)
        {
            w.BeginObject();
            w.Key("id").Value(b.Id);
            w.Key("type").Value(b.Type);
            w.Key("params").BeginObject();
            foreach (KeyValuePair<string, string> kv in b.Params)
            {
                w.Key(kv.Key).Value(kv.Value);
            }
            w.EndObject();
            w.Key("children").BeginArray();
            foreach (BlockNode child in b.Children)
            {
                WriteBlock(w, child);
            }
            w.EndArray();
            w.Key("alt").BeginArray();
            foreach (BlockNode child in b.Alt)
            {
                WriteBlock(w, child);
            }
            w.EndArray();
            w.EndObject();
        }

        public static NovaProject FromJson(string json)
        {
            NovaProject p = new NovaProject();
            Dictionary<string, object> root = Json.AsObject(Json.Parse(json));
            p.Name = Json.Str(root, "name", "MonPlugin");
            p.Description = Json.Str(root, "description");
            p.Author = Json.Str(root, "author", "@snoxi_dev");
            p.Version = Json.Str(root, "version", "1.0.0");
            p.Namespace = Json.Str(root, "namespace", ProjectData.SafeIdent(p.Name));
            p.OutputDirectory = Json.Str(root, "output");
            p.Template = Json.Str(root, "template", "empty");
            foreach (object item in Json.AsList(root.ContainsKey("fields") ? root["fields"] : null))
            {
                Dictionary<string, object> f = Json.AsObject(item);
                p.Fields.Add(new VarDef
                {
                    Name = Json.Str(f, "name"),
                    Type = Json.Str(f, "type", "int"),
                    Value = Json.Str(f, "value")
                });
            }
            foreach (object item in Json.AsList(root.ContainsKey("elements") ? root["elements"] : null))
            {
                Dictionary<string, object> e = Json.AsObject(item);
                ScriptElement el = new ScriptElement
                {
                    Id = Json.Str(e, "id", ProjectData.NewId()),
                    Kind = Json.Str(e, "kind", "event"),
                    Key = Json.Str(e, "key", "spawn"),
                    Name = Json.Str(e, "name"),
                    Description = Json.Str(e, "description"),
                    Usage = Json.Str(e, "usage"),
                    Aliases = Json.Str(e, "aliases"),
                    ClassName = Json.Str(e, "class")
                };
                foreach (object b in Json.AsList(e.ContainsKey("blocks") ? e["blocks"] : null))
                {
                    el.Blocks.Add(ReadBlock(Json.AsObject(b)));
                }
                p.Elements.Add(el);
            }
            return p;
        }

        private static BlockNode ReadBlock(Dictionary<string, object> obj)
        {
            BlockNode b = new BlockNode
            {
                Id = Json.Str(obj, "id", ProjectData.NewId()),
                Type = Json.Str(obj, "type")
            };
            Dictionary<string, object> ps = Json.AsObject(obj.ContainsKey("params") ? obj["params"] : null);
            foreach (KeyValuePair<string, object> kv in ps)
            {
                b.Params[kv.Key] = kv.Value == null ? "" : Convert.ToString(kv.Value, System.Globalization.CultureInfo.InvariantCulture);
            }
            foreach (object c in Json.AsList(obj.ContainsKey("children") ? obj["children"] : null))
            {
                b.Children.Add(ReadBlock(Json.AsObject(c)));
            }
            foreach (object c in Json.AsList(obj.ContainsKey("alt") ? obj["alt"] : null))
            {
                b.Alt.Add(ReadBlock(Json.AsObject(c)));
            }
            return b;
        }
    }

    public static class ProjectData
    {
        public static string NewId()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 10);
        }

        public static string SafeIdent(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            foreach (char c in value)
            {
                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    sb.Append(c);
                }
            }
            string result = sb.ToString();
            if (result.Length > 0 && char.IsDigit(result[0]))
            {
                result = "_" + result;
            }
            return result;
        }

        public static string SafeNamespace(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            string[] parts = value.Split(new[] { '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> clean = new List<string>();
            foreach (string part in parts)
            {
                string s = SafeIdent(part);
                if (s.Length > 0)
                {
                    clean.Add(s);
                }
            }
            return string.Join(".", clean.ToArray());
        }

        public static string SafeFile(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "Projet";
            }
            StringBuilder sb = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in value)
            {
                bool bad = false;
                foreach (char i in invalid)
                {
                    if (c == i)
                    {
                        bad = true;
                        break;
                    }
                }
                sb.Append(bad || c == ' ' ? '_' : c);
            }
            return sb.ToString();
        }
    }
}
