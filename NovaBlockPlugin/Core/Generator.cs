using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.Core
{
    public static class Generator
    {
        private sealed class Ctx
        {
            public NovaProject Project;
            public StringBuilder Sb;
            public int Indent;
            public bool InClass;
            public string PluginRef = "";
            public string ClassName = "";
            public bool HasPlayer;
            public bool HasArgs;
            public int Panels;
            public readonly Dictionary<string, string> MethodNames = new Dictionary<string, string>();
            public readonly Dictionary<string, string> ClassIdents = new Dictionary<string, string>();

            public void Line(string text)
            {
                if (text.Length == 0)
                {
                    Sb.AppendLine();
                    return;
                }
                Sb.Append(' ', Indent * 4);
                Sb.AppendLine(text);
            }

            public void Open(string text)
            {
                Line(text);
                Line("{");
                Indent++;
            }

            public void Close()
            {
                Indent--;
                Line("}");
            }

            public string FieldRef(string name)
            {
                return InClass ? PluginRef + "." + name : name;
            }
        }

        public static string Generate(NovaProject project, out bool usesDelay)
        {
            Ctx ctx = new Ctx
            {
                Project = project,
                Sb = new StringBuilder()
            };

            HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ScriptElement element in project.Elements)
            {
                if (element.Kind == "command")
                {
                    ctx.MethodNames[element.Id] = Unique(usedNames, "Cmd_" + Prefix(element.CommandText));
                }
                else if (element.Kind == "console")
                {
                    ctx.MethodNames[element.Id] = Unique(usedNames, "Con_" + Prefix(element.CommandText));
                }
                else if (element.Kind == "function")
                {
                    ctx.MethodNames[element.Id] = Unique(usedNames, "Fn_" + Prefix(element.Name));
                }
                else if (element.Kind == "class")
                {
                    string raw = element.Name ?? "";
                    if (!ctx.ClassIdents.ContainsKey(raw))
                    {
                        string ident = ClassClean(project, raw);
                        ctx.ClassIdents[raw] = ident.Length == 0 ? "" : Unique(usedNames, ident);
                    }
                }
            }

            ctx.Sb.AppendLine("using System;");
            ctx.Sb.AppendLine("using System.Collections;");
            ctx.Sb.AppendLine("using System.Collections.Generic;");
            ctx.Sb.AppendLine("using Life;");
            ctx.Sb.AppendLine("using Life.Network;");
            ctx.Sb.AppendLine("using Life.UI;");
            ctx.Sb.AppendLine("using Life.DB;");
            ctx.Sb.AppendLine("using Life.AreaSystem;");
            ctx.Sb.AppendLine("using Life.InventorySystem;");
            ctx.Sb.AppendLine("using UnityEngine;");
            ctx.Sb.AppendLine();
            ctx.Sb.AppendLine("#pragma warning disable 4014");
            ctx.Sb.AppendLine();

            ctx.Open("namespace " + project.RootNamespace);
            ctx.Open("public class " + project.ClassName + " : Plugin");

            HashSet<string> fieldNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (VarDef field in project.Fields)
            {
                string ident = ProjectData.SafeIdent(field.Name);
                if (ident.Length == 0 || !fieldNames.Add(ident))
                {
                    continue;
                }
                string type = FieldType(field.Type);
                ctx.Line("private " + type + " " + ident + " = " + FieldValue(field) + ";");
            }

            List<string> classes = new List<string>();
            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "class")
                {
                    string name;
                    if (!ctx.ClassIdents.TryGetValue(e.Name ?? "", out name))
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(name) && !classes.Contains(name))
                    {
                        classes.Add(name);
                        ctx.Line("private " + name + " _" + Prefix(name) + ";");
                    }
                }
            }

            if (project.Fields.Count > 0 || classes.Count > 0)
            {
                ctx.Line("");
            }

            ctx.Open("public " + project.ClassName + "(IGameAPI api) : base(api)");
            ctx.Close();
            ctx.Line("");

            EmitInit(ctx, project, classes);
            ctx.Line("");

            HashSet<string> emittedEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "event")
                {
                    if (!emittedEvents.Add(e.Key))
                    {
                        continue;
                    }
                    EmitEvent(ctx, e);
                }
                else if (e.Kind == "command")
                {
                    EmitCommand(ctx, e, false);
                }
                else if (e.Kind == "console")
                {
                    EmitCommand(ctx, e, true);
                }
            }

            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "function" && string.IsNullOrEmpty(e.ClassName))
                {
                    EmitFunction(ctx, e, null);
                }
            }

            bool delay = false;
            foreach (ScriptElement e in project.Elements)
            {
                if (ContainsDelay(e.Blocks))
                {
                    delay = true;
                    break;
                }
            }
            usesDelay = delay;
            if (delay)
            {
                ctx.Line("private IEnumerator NbpDelay(float seconds, Action action)");
                ctx.Line("{");
                ctx.Indent++;
                ctx.Line("yield return new WaitForSeconds(seconds);");
                ctx.Line("action();");
                ctx.Indent--;
                ctx.Line("}");
                ctx.Line("");
            }

            foreach (string className in classes)
            {
                EmitClass(ctx, project, className);
            }

            ctx.Close();
            ctx.Close();

            return ctx.Sb.ToString();
        }

        private static void EmitInit(Ctx ctx, NovaProject project, List<string> classes)
        {
            ctx.Open("public override void OnPluginInit()");
            ctx.Line("base.OnPluginInit();");

            foreach (string className in classes)
            {
                ctx.Line("_" + Prefix(className) + " = new " + className + "(this);");
            }

            bool any = classes.Count > 0;
            HashSet<string> wiredEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "command")
                {
                    string name = "/" + e.CommandText;
                    string usage = string.IsNullOrEmpty(e.Usage) ? name : e.Usage;
                    List<string> aliases = ParseAliases(e.Aliases);
                    string cmd = "new SChatCommand(" + Q(name) + ", ";
                    if (aliases.Count > 0)
                    {
                        cmd += "new string[] { " + JoinQuoted(aliases) + " }, ";
                    }
                    string method;
                    if (!ctx.MethodNames.TryGetValue(e.Id, out method))
                    {
                        continue;
                    }
                    cmd += Q(string.IsNullOrEmpty(e.Description) ? project.Name : e.Description) + ", " + Q(usage) + ", " + method + ").Register();";
                    ctx.Line(cmd);
                    any = true;
                }
                else if (e.Kind == "console")
                {
                    string name = e.CommandText;
                    string usage = string.IsNullOrEmpty(e.Usage) ? name : e.Usage;
                    string cmd = "new SConsoleCommand(" + Q(name) + ", ";
                    List<string> aliases = ParseAliases(e.Aliases);
                    if (aliases.Count > 0)
                    {
                        cmd += "new string[] { " + JoinQuoted(aliases) + " }, ";
                    }
                    string method;
                    if (!ctx.MethodNames.TryGetValue(e.Id, out method))
                    {
                        continue;
                    }
                    cmd += Q(string.IsNullOrEmpty(e.Description) ? project.Name : e.Description) + ", " + Q(usage) + ", " + method + ").Register();";
                    ctx.Line(cmd);
                    any = true;
                }
                else if (e.Kind == "event")
                {
                    EventDef def = Catalog.Event(e.Key);
                    if (def != null && !def.IsOverride && wiredEvents.Add(e.Key))
                    {
                        ctx.Line("Nova.server." + def.Method + " += Evt_" + e.Id + ";");
                        any = true;
                    }
                }
            }

            if (any)
            {
                ctx.Line("");
            }
            ctx.Line("Debug.Log(\"[" + project.ClassName + "] v" + Escape(project.Version) + " initialise.\");");
            ctx.Close();
        }

        private static void EmitEvent(Ctx ctx, ScriptElement e)
        {
            EventDef def = Catalog.Event(e.Key);
            if (def == null)
            {
                return;
            }
            ctx.HasPlayer = def.HasPlayer;
            ctx.HasArgs = false;
            ctx.InClass = false;

            if (def.IsOverride)
            {
                string signature;
                switch (e.Key)
                {
                    case "spawn":
                        signature = "public override void OnPlayerSpawnCharacter(Player player, NetworkConnection conn, Characters character)";
                        break;
                    case "text":
                        signature = "public override void OnPlayerText(Player player, string message)";
                        break;
                    case "area":
                        signature = "public override void OnPlayerEnterArea(Player player, AreaBox area)";
                        break;
                    case "death":
                        signature = "public override void OnPlayerDeath(Player player)";
                        break;
                    default:
                        signature = "public override void OnPlayerText(Player player, string message)";
                        break;
                }
                ctx.Open(signature);
                ctx.Line("base." + def.Method + "(" + OverrideArgs(e.Key) + ");");
                EmitNodes(ctx, e.Blocks);
                ctx.Close();
            }
            else
            {
                string handler = "private void Evt_" + e.Id + "(" + HandlerArgs(e.Key) + ")";
                ctx.Open(handler);
                if (e.Key == "kill")
                {
                    ctx.Line("Player player = killer;");
                }
                EmitNodes(ctx, e.Blocks);
                ctx.Close();
            }
            ctx.Line("");
        }

        private static string OverrideArgs(string key)
        {
            switch (key)
            {
                case "spawn": return "player, conn, character";
                case "text": return "player, message";
                case "area": return "player, area";
                case "death": return "player";
                default: return "player";
            }
        }

        private static string HandlerArgs(string key)
        {
            switch (key)
            {
                case "kill": return "Player killer, Player victim";
                case "money": return "Player player, double amount, string reason";
                case "usecommand": return "Player player, SChatCommand command";
                default: return "";
            }
        }

        private static void EmitCommand(Ctx ctx, ScriptElement e, bool console)
        {
            ctx.HasPlayer = !console;
            ctx.HasArgs = true;
            ctx.InClass = false;
            string method;
            if (!ctx.MethodNames.TryGetValue(e.Id, out method) || method.Length == 0)
            {
                return;
            }
            string args = console ? "string[] args" : "Player player, string[] args";
            ctx.Open("private void " + method + "(" + args + ")");
            EmitNodes(ctx, e.Blocks);
            ctx.Close();
            ctx.Line("");
        }

        private static void EmitFunction(Ctx ctx, ScriptElement e, string className)
        {
            ctx.HasPlayer = true;
            ctx.HasArgs = true;
            ctx.InClass = className != null;
            ctx.ClassName = className ?? "";
            ctx.PluginRef = "_plugin";
            string method;
            if (!ctx.MethodNames.TryGetValue(e.Id, out method) || method.Length == 0)
            {
                ctx.InClass = false;
                return;
            }
            if (ctx.InClass)
            {
                ctx.Open("public void " + method + "(Player player)");
            }
            else
            {
                ctx.Open("private void " + method + "(Player player)");
            }
            EmitNodes(ctx, e.Blocks);
            ctx.Close();
            ctx.Line("");
        }

        private static void EmitClass(Ctx ctx, NovaProject project, string className)
        {
            ctx.InClass = false;
            ctx.Open("public class " + className);
            ctx.Line("private readonly " + project.ClassName + " _plugin;");
            ctx.Line("");
            ctx.Open("public " + className + "(" + project.ClassName + " plugin)");
            ctx.Line("_plugin = plugin;");
            ctx.Close();
            ctx.Line("");

            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "function" && ClassIdent(ctx, e.ClassName) == className)
                {
                    EmitFunction(ctx, e, className);
                }
            }
            ctx.Close();
            ctx.Line("");
        }

        private static void EmitNodes(Ctx ctx, List<BlockNode> nodes)
        {
            if (nodes == null)
            {
                return;
            }
            foreach (BlockNode node in nodes)
            {
                EmitNode(ctx, node);
            }
        }

        private static void EmitNode(Ctx ctx, BlockNode node)
        {
            BlockDef def = Catalog.Block(node.Type);
            if (def == null)
            {
                return;
            }
            switch (node.Type)
            {
                case "say":
                    ctx.Line("player.SendText(" + SayText(node.Get("message"), node.Get("color", "Aucune")) + ");");
                    break;
                case "notify":
                    ctx.Line("player.Notify(" + Q(node.Get("title", "NovaBlock")) + ", " + Q(node.Get("message")) + ", NotificationManager.Type." + Choice(node.Get("type", "Info"), "Info") + ", " + F(node.Get("duration", "5")) + ");");
                    break;
                case "center":
                    ctx.Line("player.setup.TargetShowCenterText(" + Q(node.Get("title")) + ", " + Q(node.Get("subtitle")) + ", " + F(node.Get("seconds", "4")) + ");");
                    break;
                case "panel":
                {
                    ctx.Panels++;
                    string name = "uiPanel" + ctx.Panels;
                    ctx.Line("UIPanel " + name + " = new UIPanel(" + Q(node.Get("title", "Panel")) + ", UIPanel.PanelType.Text);");
                    ctx.Line(name + ".SetText(" + Q(node.Get("text")) + ");");
                    ctx.Line(name + ".AddButton(" + Q(node.Get("button", "Fermer")) + ", delegate (UIPanel ui)");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.ClosePanel(ui);");
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("});");
                    ctx.Line("player.ShowPanelUI(" + name + ");");
                    break;
                }
                case "givecash":
                    ctx.Line("if (player.CanAddMoney(" + N(node.Get("amount", "500")) + "))");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.AddMoney(" + N(node.Get("amount", "500")) + ", " + Q(node.Get("reason", "recompense")) + ");");
                    ctx.Indent--;
                    ctx.Line("}");
                    ctx.Line("else");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.Notify(\"Erreur\", \"Portefeuille plein ou absent\", NotificationManager.Type.Error, 5f);");
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                case "givebank":
                    ctx.Line("player.AddBankMoney(" + N(node.Get("amount", "500")) + ", " + Q(node.Get("reason", "recompense")) + ");");
                    break;
                case "additem":
                {
                    string data = Q(node.Get("data"));
                    ctx.Line("if (player.setup.inventory.CanAddItem(" + I(node.Get("item", "1")) + ", " + I(node.Get("count", "1")) + ", " + data + ", false))");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.setup.inventory.AddItem(" + I(node.Get("item", "1")) + ", " + I(node.Get("count", "1")) + ", " + data + ", false);");
                    ctx.Indent--;
                    ctx.Line("}");
                    ctx.Line("else");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.Notify(\"Inventaire\", \"Plus de place disponible\", NotificationManager.Type.Warning, 4f);");
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "removeitem":
                    ctx.Line("player.setup.inventory.RemoveItem(" + I(node.Get("item", "1")) + ", " + I(node.Get("count", "1")) + ", false);");
                    break;
                case "teleport":
                    ctx.Line("player.setup.TargetSetPosition(new Vector3(" + F(node.Get("x", "0")) + ", " + F(node.Get("y", "0")) + ", " + F(node.Get("z", "0")) + "));");
                    break;
                case "health":
                    ctx.Line("player.Health = " + I(node.Get("value", "100")) + ";");
                    break;
                case "saveplayer":
                    ctx.Line("player.Save();");
                    break;
                case "setfield":
                {
                    string field = ProjectData.SafeIdent(node.Get("field", "PermisB"));
                    if (!string.IsNullOrEmpty(field))
                    {
                        ctx.Line("player.character." + field + " = " + Raw(node.Get("value", "true")) + ";");
                        ctx.Line("player.Save();");
                    }
                    break;
                }
                case "requireadmin":
                    ctx.Line("if (!player.IsAdmin)");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.SendText(\"<color=red>Acces refuse.</color>\");");
                    ctx.Line("return;");
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                case "sendarg":
                    ctx.Line("if (args.Length > " + I(node.Get("index", "1")) + ")");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("player.SendText(args[" + I(node.Get("index", "1")) + "]);");
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                case "if":
                    ctx.Line("if (" + Raw(node.Get("condition", "true")) + ")");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    if (node.Alt.Count > 0)
                    {
                        ctx.Line("else");
                        ctx.Line("{");
                        ctx.Indent++;
                        EmitNodes(ctx, node.Alt);
                        ctx.Indent--;
                        ctx.Line("}");
                    }
                    break;
                case "foreachplayer":
                {
                    string var = ProjectData.SafeIdent(node.Get("var", "cible"));
                    if (string.IsNullOrEmpty(var))
                    {
                        var = "cible";
                    }
                    ctx.Line("foreach (Player " + var + " in Nova.server.GetAllInGamePlayers())");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "repeat":
                {
                    string var = ProjectData.SafeIdent(node.Get("var", "i"));
                    if (string.IsNullOrEmpty(var))
                    {
                        var = "i";
                    }
                    ctx.Line("for (int " + var + " = 0; " + var + " < " + I(node.Get("count", "3")) + "; " + var + "++)");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "wait":
                    ctx.Line("Nova.man.StartCoroutine(NbpDelay(" + F(node.Get("seconds", "3")) + ", delegate");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}));");
                    break;
                case "log":
                    ctx.Line("Debug.Log(\"[" + ctx.Project.ClassName + "] " + Escape(node.Get("message")) + "\");");
                    break;
                case "setvar":
                {
                    VarDef field = FindField(ctx.Project, node.Get("var"));
                    if (field != null)
                    {
                        ctx.Line(ctx.FieldRef(ProjectData.SafeIdent(field.Name)) + " = " + TypedValue(field, node.Get("value")) + ";");
                    }
                    break;
                }
                case "addvar":
                {
                    VarDef field = FindField(ctx.Project, node.Get("var"));
                    if (field != null && (field.Type == "int" || field.Type == "double"))
                    {
                        ctx.Line(ctx.FieldRef(ProjectData.SafeIdent(field.Name)) + " += " + N(node.Get("value", "1")) + ";");
                    }
                    break;
                }
                case "callfunction":
                {
                    ScriptElement fn = FindFunction(ctx.Project, node.Get("function"));
                    string method;
                    if (fn != null && ctx.MethodNames.TryGetValue(fn.Id, out method) && method.Length > 0)
                    {
                        string arg = ctx.HasPlayer ? "player" : "null";
                        string call = method + "(" + arg + ")";
                        string fnClass = ClassIdent(ctx, fn.ClassName);
                        if (!string.IsNullOrEmpty(fnClass))
                        {
                            if (ctx.InClass && fnClass == ctx.ClassName)
                            {
                                call = method + "(" + arg + ")";
                            }
                            else if (ctx.InClass)
                            {
                                call = ctx.PluginRef + "._" + Prefix(fnClass) + "." + method + "(" + arg + ")";
                            }
                            else
                            {
                                call = "_" + Prefix(fnClass) + "." + method + "(" + arg + ")";
                            }
                        }
                        else if (ctx.InClass)
                        {
                            call = ctx.PluginRef + "." + method + "(" + arg + ")";
                        }
                        ctx.Line(call + ";");
                    }
                    break;
                }
                case "return":
                    ctx.Line("return;");
                    break;
                case "broadcast":
                {
                    string mode = node.Get("mode", "Notification");
                    string type = Choice(node.Get("type", "Info"), "Info");
                    ctx.Line("foreach (Player destinataire in Nova.server.GetAllInGamePlayers())");
                    ctx.Line("{");
                    ctx.Indent++;
                    if (mode == "Chat")
                    {
                        ctx.Line("destinataire.SendText(" + Q(node.Get("message")) + ");");
                    }
                    else
                    {
                        ctx.Line("destinataire.Notify(" + Q(node.Get("title", "Serveur")) + ", " + Q(node.Get("message")) + ", NotificationManager.Type." + type + ", " + F(node.Get("duration", "6")) + ");");
                    }
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "saveall":
                    ctx.Line("foreach (Player destinataire in Nova.server.GetAllInGamePlayers())");
                    ctx.Line("{");
                    ctx.Indent++;
                    ctx.Line("destinataire.Save();");
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                case "players":
                    ctx.Line("Debug.Log(\"[" + ctx.Project.ClassName + "] " + Escape(node.Get("label", "Joueurs")) + " : \" + Nova.server.GetAllInGamePlayers().Count);");
                    break;
                case "damage":
                    ctx.Line("player.Health = Math.Max(0, player.Health - " + I(node.Get("amount", "10")) + ");");
                    break;
                case "heal":
                    ctx.Line("player.Health = Math.Min(100, player.Health + " + I(node.Get("amount", "25")) + ");");
                    break;
                case "vitals":
                {
                    string vital = node.Get("vital", "Faim");
                    string prop = vital == "Vie" ? "Health" : (vital == "Soif" ? "Thirst" : "Hunger");
                    ctx.Line("player." + prop + " = " + I(node.Get("value", "50")) + ";");
                    break;
                }
                case "teleporttoplayer":
                    ctx.Line("player.setup.TargetSetPosition(" + Identifier(node.Get("target", "cible")) + ".setup.transform.position);");
                    break;
                case "capture":
                {
                    VarDef field = FindField(ctx.Project, node.Get("var"));
                    if (field != null)
                    {
                        string source = node.Get("source", "Nom du joueur");
                        string expr;
                        string kind;
                        if (source == "Argent liquide")
                        {
                            expr = "player.Money";
                            kind = "double";
                        }
                        else if (source == "Banque")
                        {
                            expr = "player.Bank";
                            kind = "double";
                        }
                        else if (source == "Vie")
                        {
                            expr = "player.Health";
                            kind = "int";
                        }
                        else
                        {
                            expr = "player.FullName";
                            kind = "string";
                        }
                        ctx.Line(ctx.FieldRef(ProjectData.SafeIdent(field.Name)) + " = " + CastTo(expr, kind, FieldType(field.Type)) + ";");
                    }
                    break;
                }
                case "setrandom":
                {
                    VarDef field = FindField(ctx.Project, node.Get("var"));
                    if (field != null)
                    {
                        string range = "UnityEngine.Random.Range(" + I(node.Get("min", "0")) + ", " + I(node.Get("max", "100")) + ")";
                        ctx.Line(ctx.FieldRef(ProjectData.SafeIdent(field.Name)) + " = " + CastTo(range, "int", FieldType(field.Type)) + ";");
                    }
                    break;
                }
                case "while":
                    ctx.Line("while (" + Raw(node.Get("condition", "true")) + ")");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                case "foreacharg":
                {
                    string var = ProjectData.SafeIdent(node.Get("var", "argument"));
                    if (string.IsNullOrEmpty(var))
                    {
                        var = "argument";
                    }
                    ctx.Line("foreach (string " + var + " in args)");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "playersrange":
                {
                    string var = ProjectData.SafeIdent(node.Get("var", "cible"));
                    if (string.IsNullOrEmpty(var))
                    {
                        var = "cible";
                    }
                    ctx.Line("foreach (Player " + var + " in Nova.server.GetPlayersInRange(" + F(node.Get("range", "20")) + ", new Vector3(" + F(node.Get("x", "0")) + ", " + F(node.Get("y", "0")) + ", " + F(node.Get("z", "0")) + ")))");
                    ctx.Line("{");
                    ctx.Indent++;
                    EmitNodes(ctx, node.Children);
                    ctx.Indent--;
                    ctx.Line("}");
                    break;
                }
                case "break":
                    ctx.Line("break;");
                    break;
                case "custom":
                {
                    string code = (node.Get("code") ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
                    foreach (string line in code.Split('\n'))
                    {
                        if (line.Trim().Length > 0)
                        {
                            ctx.Line(line.TrimEnd());
                        }
                    }
                    break;
                }
                case "comment":
                    break;
                case "logwarning":
                    ctx.Line("Debug.LogWarning(\"[" + ctx.Project.ClassName + "] " + Escape(node.Get("message")) + "\");");
                    break;
                default:
                    break;
            }
        }

        private static bool ContainsDelay(List<BlockNode> nodes)
        {
            foreach (BlockNode n in nodes)
            {
                if (n.Type == "wait")
                {
                    return true;
                }
                if (ContainsDelay(n.Children) || ContainsDelay(n.Alt))
                {
                    return true;
                }
            }
            return false;
        }

        private static VarDef FindField(NovaProject project, string name)
        {
            foreach (VarDef f in project.Fields)
            {
                if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase) || ProjectData.SafeIdent(f.Name) == name)
                {
                    return f;
                }
            }
            return null;
        }

        private static ScriptElement FindFunction(NovaProject project, string name)
        {
            foreach (ScriptElement e in project.Elements)
            {
                if (e.Kind == "function" && string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return e;
                }
            }
            return null;
        }

        private static string ClassClean(NovaProject project, string name)
        {
            string ident = ProjectData.SafeIdent(name);
            if (string.IsNullOrEmpty(ident))
            {
                return "";
            }
            if (ident == project.ClassName)
            {
                ident = ident + "Group";
            }
            return ident;
        }

        private static string Unique(HashSet<string> used, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "";
            }
            string candidate = name;
            int index = 2;
            while (!used.Add(candidate))
            {
                candidate = name + "_" + index;
                index++;
            }
            return candidate;
        }

        private static string ClassIdent(Ctx ctx, string raw)
        {
            string value;
            if (ctx.ClassIdents.TryGetValue(raw ?? "", out value))
            {
                return value ?? "";
            }
            return "";
        }

        private static string Prefix(string name)
        {
            string ident = ProjectData.SafeIdent(name);
            return string.IsNullOrEmpty(ident) ? "Action" : ident;
        }

        private static string FieldType(string type)
        {
            switch ((type ?? "").ToLowerInvariant())
            {
                case "double": return "double";
                case "string": return "string";
                case "bool": return "bool";
                case "float": return "float";
                default: return "int";
            }
        }

        private static string FieldValue(VarDef field)
        {
            string type = FieldType(field.Type);
            string value = field.Value ?? "";
            if (type == "string")
            {
                return Q(value);
            }
            if (type == "bool")
            {
                return value.ToLowerInvariant() == "true" ? "true" : "false";
            }
            return N(value);
        }

        private static string TypedValue(VarDef field, string value)
        {
            string type = FieldType(field.Type);
            if (type == "string")
            {
                return Q(value);
            }
            if (type == "bool")
            {
                return (value ?? "").Trim().ToLowerInvariant() == "true" ? "true" : "false";
            }
            return N(value);
        }

        private static string Choice(string value, string def)
        {
            string[] allowed = { "Info", "Success", "Warning", "Error" };
            if (Array.IndexOf(allowed, value) >= 0)
            {
                return value;
            }
            return def;
        }

        private static List<string> ParseAliases(string text)
        {
            List<string> list = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return list;
            }
            foreach (string raw in text.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string a = raw.Trim();
                if (a.Length == 0)
                {
                    continue;
                }
                if (!a.StartsWith("/"))
                {
                    a = "/" + a;
                }
                list.Add(a);
            }
            return list;
        }

        private static string JoinQuoted(List<string> values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(Q(values[i]));
            }
            return sb.ToString();
        }

        public static string Q(string value)
        {
            return "\"" + Escape(value) + "\"";
        }

        public static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32)
                        {
                            sb.Append(" ");
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        private static string SayText(string message, string color)
        {
            string text = message ?? "";
            string hex = "";
            switch (color)
            {
                case "Vert": hex = "#2ecc71"; break;
                case "Rouge": hex = "#e74c3c"; break;
                case "Or": hex = "#f1c40f"; break;
                case "Bleu": hex = "#3498db"; break;
                case "Violet": hex = "#9b59b6"; break;
                case "Blanc": hex = "#ffffff"; break;
            }
            if (hex.Length == 0)
            {
                return Q(text);
            }
            return Q("<color=" + hex + ">" + text + "</color>");
        }

        private static string Identifier(string value)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in value ?? "")
            {
                if (char.IsLetterOrDigit(c) || c == '_' || c == '.')
                {
                    sb.Append(c);
                }
            }
            string result = sb.ToString();
            if (result.Length == 0)
            {
                return "cible";
            }
            if (char.IsDigit(result[0]))
            {
                return "_" + result;
            }
            return result;
        }

        private static string CastTo(string expr, string kind, string type)
        {
            if (type == "string")
            {
                return kind == "string" ? expr : expr + ".ToString()";
            }
            if (type == "bool")
            {
                return kind == "bool" ? expr : "false";
            }
            if (type == kind)
            {
                return expr;
            }
            return "(" + type + ")" + expr;
        }

        private static string Raw(string value)
        {
            string v = (value ?? "").Trim();
            return v.Length == 0 ? "true" : v;
        }

        private static string N(string value)
        {
            string v = (value ?? "").Trim().Replace(',', '.');
            if (v.Length == 0)
            {
                return "0";
            }
            double d;
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            {
                return d.ToString("0.###", CultureInfo.InvariantCulture);
            }
            return "0";
        }

        private static string I(string value)
        {
            string v = (value ?? "").Trim();
            int n;
            if (int.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out n))
            {
                return n.ToString(CultureInfo.InvariantCulture);
            }
            double d;
            if (double.TryParse(v.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            {
                return ((int)d).ToString(CultureInfo.InvariantCulture);
            }
            return "0";
        }

        private static string F(string value)
        {
            string v = (value ?? "").Trim().Replace(',', '.');
            double d;
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out d))
            {
                return d.ToString("0.###", CultureInfo.InvariantCulture) + "f";
            }
            return "0f";
        }
    }
}
