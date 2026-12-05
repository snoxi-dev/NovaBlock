using System;
using System.Collections.Generic;
using NovaBlockPlugin.Core;

namespace NovaBlockPlugin.Models
{
    public enum ParamKind
    {
        Text,
        Number,
        Multiline,
        Choice,
        Bool,
        Field,
        Function
    }

    public sealed class ParamDef
    {
        public string Key = "";
        public string Fr = "";
        public string En = "";
        public ParamKind Kind = ParamKind.Text;
        public string Default = "";
        public string[] Options = new string[0];
        public string HintFr = "";
        public string HintEn = "";

        public string Label
        {
            get { return Lang.Pick(Fr, En); }
        }

        public string Hint
        {
            get { return Lang.Pick(HintFr, HintEn); }
        }
    }

    public sealed class BlockDef
    {
        public string Type = "";
        public string Category = "";
        public string Fr = "";
        public string En = "";
        public string HintFr = "";
        public string HintEn = "";
        public string Icon = "cube";
        public ParamDef[] Params = new ParamDef[0];
        public bool Container;
        public bool HasAlt;
        public bool RequiresPlayer;
        public bool RequiresArgs;
        public string ContainerFr = "Faire";
        public string ContainerEn = "Do";
        public string AltFr = "Sinon";
        public string AltEn = "Otherwise";

        public string Label
        {
            get { return Lang.Pick(Fr, En); }
        }

        public string Hint
        {
            get { return Lang.Pick(HintFr, HintEn); }
        }

        public string ContainerLabel
        {
            get { return Lang.Pick(ContainerFr, ContainerEn); }
        }

        public string AltLabel
        {
            get { return Lang.Pick(AltFr, AltEn); }
        }

        public ParamDef Param(string key)
        {
            foreach (ParamDef p in Params)
            {
                if (p.Key == key)
                {
                    return p;
                }
            }
            return null;
        }

        public bool Usable(ScriptElement element)
        {
            if (element == null)
            {
                return false;
            }
            if (RequiresPlayer && !element.HasPlayer)
            {
                return false;
            }
            if (RequiresArgs && !element.HasArgs)
            {
                return false;
            }
            return true;
        }
    }

    public sealed class CategoryDef
    {
        public string Id = "";
        public string Fr = "";
        public string En = "";
        public string Icon = "cube";
        public string Color = "#7C5CFF";

        public string Label
        {
            get { return Lang.Pick(Fr, En); }
        }
    }

    public sealed class EventDef
    {
        public string Key = "";
        public string Fr = "";
        public string En = "";
        public string Icon = "bolt";
        public string Method = "";
        public bool HasPlayer = true;
        public bool IsOverride = true;

        public string Label
        {
            get { return Lang.Pick(Fr, En); }
        }
    }

    public static class Catalog
    {
        public static readonly List<CategoryDef> Categories = new List<CategoryDef>
        {
            new CategoryDef { Id = "messages", Fr = "Messages", En = "Messages", Icon = "chat", Color = "#7C5CFF" },
            new CategoryDef { Id = "player", Fr = "Joueur", En = "Player", Icon = "player", Color = "#34D399" },
            new CategoryDef { Id = "logic", Fr = "Logique", En = "Logic", Icon = "branch", Color = "#F5B759" },
            new CategoryDef { Id = "server", Fr = "Serveur", En = "Server", Icon = "server", Color = "#2AD6EC" },
            new CategoryDef { Id = "advanced", Fr = "Avancé", En = "Advanced", Icon = "code", Color = "#A78BFA" }
        };

        public static readonly List<EventDef> Events = new List<EventDef>
        {
            new EventDef { Key = "spawn", Fr = "Connexion d'un personnage", En = "Character spawned", Icon = "player", Method = "OnPlayerSpawnCharacter", HasPlayer = true, IsOverride = true },
            new EventDef { Key = "text", Fr = "Message dans le chat", En = "Chat message", Icon = "chat", Method = "OnPlayerText", HasPlayer = true, IsOverride = true },
            new EventDef { Key = "area", Fr = "Entrée dans une zone", En = "Entered an area", Icon = "target", Method = "OnPlayerEnterArea", HasPlayer = true, IsOverride = true },
            new EventDef { Key = "death", Fr = "Mort d'un joueur", En = "Player died", Icon = "heart", Method = "OnPlayerDeath", HasPlayer = true, IsOverride = true },
            new EventDef { Key = "kill", Fr = "Meurtre d'un joueur", En = "Player killed a player", Icon = "shield", Method = "OnPlayerKillPlayerEvent", HasPlayer = true, IsOverride = false },
            new EventDef { Key = "money", Fr = "Argent modifié", En = "Money changed", Icon = "wallet", Method = "OnPlayerMoneyEvent", HasPlayer = true, IsOverride = false },
            new EventDef { Key = "usecommand", Fr = "Commande utilisée", En = "Command used", Icon = "terminal", Method = "OnPlayerUseCommandEvent", HasPlayer = true, IsOverride = false },
            new EventDef { Key = "minute", Fr = "Chaque minute", En = "Every minute", Icon = "clock", Method = "OnMinutePassedEvent", HasPlayer = false, IsOverride = false },
            new EventDef { Key = "hour", Fr = "Chaque heure", En = "Every hour", Icon = "clock", Method = "OnHourPassedEvent", HasPlayer = false, IsOverride = false },
            new EventDef { Key = "save", Fr = "Sauvegarde serveur", En = "Server save", Icon = "save", Method = "OnServerSaveEvent", HasPlayer = false, IsOverride = false }
        };

        private static readonly List<BlockDef> All = new List<BlockDef>
        {
            new BlockDef
            {
                Type = "say", Category = "messages", Icon = "chat",
                Fr = "Envoyer un message", En = "Send a message",
                HintFr = "Écrit un message dans le chat du joueur.", HintEn = "Writes a message in the player's chat.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "message", Fr = "Message", En = "Message", Kind = ParamKind.Multiline, Default = "Bonjour !" },
                    new ParamDef { Key = "color", Fr = "Couleur", En = "Color", Kind = ParamKind.Choice, Default = "Aucune", Options = new[] { "Aucune", "Vert", "Rouge", "Or", "Bleu", "Violet", "Blanc" } }
                }
            },
            new BlockDef
            {
                Type = "notify", Category = "messages", Icon = "bell",
                Fr = "Afficher une notification", En = "Show a notification",
                HintFr = "Affiche une notification en haut de l'écran.", HintEn = "Shows a notification at the top of the screen.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "title", Fr = "Titre", En = "Title", Default = "NovaBlock" },
                    new ParamDef { Key = "message", Fr = "Texte", En = "Text", Kind = ParamKind.Multiline, Default = "Bienvenue !" },
                    new ParamDef { Key = "type", Fr = "Type", En = "Type", Kind = ParamKind.Choice, Default = "Success", Options = new[] { "Info", "Success", "Warning", "Error" } },
                    new ParamDef { Key = "duration", Fr = "Durée (s)", En = "Duration (s)", Kind = ParamKind.Number, Default = "5" }
                }
            },
            new BlockDef
            {
                Type = "center", Category = "messages", Icon = "monitor",
                Fr = "Texte au centre", En = "Center text",
                HintFr = "Grand texte affiché au centre de l'écran.", HintEn = "Large text shown in the middle of the screen.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "title", Fr = "Titre", En = "Title", Default = "NovaBlock" },
                    new ParamDef { Key = "subtitle", Fr = "Sous-titre", En = "Subtitle", Default = "Bienvenue" },
                    new ParamDef { Key = "seconds", Fr = "Durée (s)", En = "Seconds", Kind = ParamKind.Number, Default = "4" }
                }
            },
            new BlockDef
            {
                Type = "panel", Category = "messages", Icon = "panel",
                Fr = "Ouvrir un panneau", En = "Open a panel",
                HintFr = "Panneau avec un bouton. Les blocs enfants s'exécutent au clic.", HintEn = "Panel with one button. Child blocks run on click.",
                RequiresPlayer = true, Container = true,
                ContainerFr = "Au clic sur le bouton", ContainerEn = "On button click",
                Params = new[]
                {
                    new ParamDef { Key = "title", Fr = "Titre", En = "Title", Default = "Mon panneau" },
                    new ParamDef { Key = "text", Fr = "Texte", En = "Text", Kind = ParamKind.Multiline, Default = "Contenu du panneau." },
                    new ParamDef { Key = "button", Fr = "Bouton", En = "Button", Default = "Fermer" }
                }
            },
            new BlockDef
            {
                Type = "givecash", Category = "player", Icon = "wallet",
                Fr = "Donner de l'argent", En = "Give cash",
                HintFr = "Ajoute de l'argent liquide, avec vérification du portefeuille.", HintEn = "Adds cash, checking the wallet capacity first.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "amount", Fr = "Montant", En = "Amount", Kind = ParamKind.Number, Default = "500" },
                    new ParamDef { Key = "reason", Fr = "Raison", En = "Reason", Default = "recompense" }
                }
            },
            new BlockDef
            {
                Type = "givebank", Category = "player", Icon = "bank",
                Fr = "Créditer la banque", En = "Credit the bank",
                HintFr = "Ajoute de l'argent sur le compte en banque.", HintEn = "Adds money to the bank account.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "amount", Fr = "Montant", En = "Amount", Kind = ParamKind.Number, Default = "500" },
                    new ParamDef { Key = "reason", Fr = "Raison", En = "Reason", Default = "recompense" }
                }
            },
            new BlockDef
            {
                Type = "additem", Category = "player", Icon = "box",
                Fr = "Donner un objet", En = "Give an item",
                HintFr = "Ajoute un objet à l'inventaire si la place le permet.", HintEn = "Adds an item to the inventory when there is room.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "item", Fr = "ID de l'objet", En = "Item ID", Kind = ParamKind.Number, Default = "1" },
                    new ParamDef { Key = "count", Fr = "Quantité", En = "Amount", Kind = ParamKind.Number, Default = "1" },
                    new ParamDef { Key = "data", Fr = "Données (JSON)", En = "Data (JSON)", Default = "", HintFr = "Avancé : données de l'objet (armes, etc.)", HintEn = "Advanced: item data (weapons, etc.)" }
                }
            },
            new BlockDef
            {
                Type = "removeitem", Category = "player", Icon = "trash",
                Fr = "Retirer un objet", En = "Remove an item",
                HintFr = "Retire un objet de l'inventaire.", HintEn = "Removes an item from the inventory.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "item", Fr = "ID de l'objet", En = "Item ID", Kind = ParamKind.Number, Default = "1" },
                    new ParamDef { Key = "count", Fr = "Quantité", En = "Amount", Kind = ParamKind.Number, Default = "1" }
                }
            },
            new BlockDef
            {
                Type = "teleport", Category = "player", Icon = "target",
                Fr = "Téléporter", En = "Teleport",
                HintFr = "Déplace le joueur vers une position du monde.", HintEn = "Moves the player to a world position.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "x", Fr = "X", En = "X", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "y", Fr = "Y", En = "Y", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "z", Fr = "Z", En = "Z", Kind = ParamKind.Number, Default = "0" }
                }
            },
            new BlockDef
            {
                Type = "health", Category = "player", Icon = "heart",
                Fr = "Définir la vie", En = "Set health",
                HintFr = "0 = mort, 100 = vie maximale.", HintEn = "0 = dead, 100 = full health.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "value", Fr = "Vie", En = "Health", Kind = ParamKind.Number, Default = "100" }
                }
            },
            new BlockDef
            {
                Type = "saveplayer", Category = "player", Icon = "save",
                Fr = "Sauvegarder le joueur", En = "Save the player",
                HintFr = "Enregistre les données du personnage en base.", HintEn = "Persists the character data to the database.",
                RequiresPlayer = true
            },
            new BlockDef
            {
                Type = "setfield", Category = "player", Icon = "edit",
                Fr = "Modifier le personnage", En = "Set character field",
                HintFr = "Écrit un champ de Character puis sauvegarde. Ex : PermisB = true", HintEn = "Writes a Character field then saves. e.g. PermisB = true",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "field", Fr = "Champ", En = "Field", Default = "PermisB" },
                    new ParamDef { Key = "value", Fr = "Valeur", En = "Value", Kind = ParamKind.Text, Default = "true", HintFr = "Expression C# : true, 150, \"texte\"", HintEn = "C# expression: true, 150, \"text\"" }
                }
            },
            new BlockDef
            {
                Type = "requireadmin", Category = "player", Icon = "shield",
                Fr = "Réservé aux admins", En = "Admins only",
                HintFr = "Coupe l'exécution si le joueur n'est pas administrateur.", HintEn = "Stops execution if the player is not an admin.",
                RequiresPlayer = true
            },
            new BlockDef
            {
                Type = "sendarg", Category = "player", Icon = "code",
                Fr = "Renvoyer un argument", En = "Reply with an argument",
                HintFr = "Renvoie l'argument de commande demandé.", HintEn = "Sends the requested command argument back.",
                RequiresPlayer = true, RequiresArgs = true,
                Params = new[]
                {
                    new ParamDef { Key = "index", Fr = "Index", En = "Index", Kind = ParamKind.Number, Default = "1" }
                }
            },
            new BlockDef
            {
                Type = "if", Category = "logic", Icon = "branch",
                Fr = "Si", En = "If",
                HintFr = "Condition C#. Ex : args.Length > 1", HintEn = "C# condition. e.g. args.Length > 1",
                Container = true, HasAlt = true,
                ContainerFr = "Alors", ContainerEn = "Then",
                Params = new[]
                {
                    new ParamDef { Key = "condition", Fr = "Condition", En = "Condition", Default = "player != null", HintFr = "Expression booléenne C#", HintEn = "C# boolean expression" }
                }
            },
            new BlockDef
            {
                Type = "foreachplayer", Category = "logic", Icon = "users",
                Fr = "Pour chaque joueur", En = "For each player",
                HintFr = "Répète les blocs pour tous les joueurs connectés.", HintEn = "Repeats the blocks for every connected player.",
                Container = true,
                ContainerFr = "Pour chaque joueur", ContainerEn = "For each player",
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Default = "cible" }
                }
            },
            new BlockDef
            {
                Type = "repeat", Category = "logic", Icon = "refresh",
                Fr = "Répéter", En = "Repeat",
                HintFr = "Répète les blocs un nombre de fois.", HintEn = "Repeats the blocks a number of times.",
                Container = true,
                ContainerFr = "Répéter", ContainerEn = "Repeat",
                Params = new[]
                {
                    new ParamDef { Key = "count", Fr = "Fois", En = "Times", Kind = ParamKind.Number, Default = "3" },
                    new ParamDef { Key = "var", Fr = "Compteur", En = "Counter", Default = "i" }
                }
            },
            new BlockDef
            {
                Type = "wait", Category = "logic", Icon = "clock",
                Fr = "Attendre", En = "Wait",
                HintFr = "Exécute les blocs après un délai, sans bloquer le serveur.", HintEn = "Runs the blocks after a delay without blocking the server.",
                Container = true,
                ContainerFr = "Puis faire", ContainerEn = "Then do",
                Params = new[]
                {
                    new ParamDef { Key = "seconds", Fr = "Secondes", En = "Seconds", Kind = ParamKind.Number, Default = "3" }
                }
            },
            new BlockDef
            {
                Type = "log", Category = "logic", Icon = "terminal",
                Fr = "Écrire dans la console", En = "Write to console",
                HintFr = "Trace une ligne dans Server.log.", HintEn = "Writes a line to Server.log.",
                Params = new[]
                {
                    new ParamDef { Key = "message", Fr = "Message", En = "Message", Kind = ParamKind.Multiline, Default = "Evenement declenche." }
                }
            },
            new BlockDef
            {
                Type = "setvar", Category = "logic", Icon = "variable",
                Fr = "Définir une variable", En = "Set a variable",
                HintFr = "Change la valeur d'une variable du plugin.", HintEn = "Changes a plugin variable value.",
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Kind = ParamKind.Field, Default = "" },
                    new ParamDef { Key = "value", Fr = "Valeur", En = "Value", Default = "0" }
                }
            },
            new BlockDef
            {
                Type = "addvar", Category = "logic", Icon = "plus",
                Fr = "Ajouter à une variable", En = "Add to a variable",
                HintFr = "Incrémente une variable numérique.", HintEn = "Increments a numeric variable.",
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Kind = ParamKind.Field, Default = "" },
                    new ParamDef { Key = "value", Fr = "Montant", En = "Amount", Kind = ParamKind.Number, Default = "1" }
                }
            },
            new BlockDef
            {
                Type = "callfunction", Category = "logic", Icon = "function",
                Fr = "Appeler une fonction", En = "Call a function",
                HintFr = "Exécute une fonction créée dans le projet.", HintEn = "Runs a function created in the project.",
                Params = new[]
                {
                    new ParamDef { Key = "function", Fr = "Fonction", En = "Function", Kind = ParamKind.Function, Default = "" }
                }
            },
            new BlockDef
            {
                Type = "return", Category = "logic", Icon = "return",
                Fr = "Arrêter ici", En = "Stop here",
                HintFr = "Sort de l'événement ou de la commande.", HintEn = "Exits the event or command.",
                Params = new ParamDef[0]
            },
            new BlockDef
            {
                Type = "broadcast", Category = "server", Icon = "megaphone",
                Fr = "Annoncer à tous", En = "Announce to everyone",
                HintFr = "Envoie un message à tous les joueurs connectés.", HintEn = "Sends a message to every connected player.",
                Params = new[]
                {
                    new ParamDef { Key = "mode", Fr = "Mode", En = "Mode", Kind = ParamKind.Choice, Default = "Notification", Options = new[] { "Notification", "Chat" } },
                    new ParamDef { Key = "title", Fr = "Titre", En = "Title", Default = "Serveur" },
                    new ParamDef { Key = "message", Fr = "Message", En = "Message", Kind = ParamKind.Multiline, Default = "Annonce du serveur." },
                    new ParamDef { Key = "type", Fr = "Type", En = "Type", Kind = ParamKind.Choice, Default = "Info", Options = new[] { "Info", "Success", "Warning", "Error" } },
                    new ParamDef { Key = "duration", Fr = "Durée (s)", En = "Duration (s)", Kind = ParamKind.Number, Default = "6" }
                }
            },
            new BlockDef
            {
                Type = "saveall", Category = "server", Icon = "database",
                Fr = "Sauvegarder tout le monde", En = "Save everyone",
                HintFr = "Sauvegarde chaque joueur en jeu.", HintEn = "Saves every in-game player."
            },
            new BlockDef
            {
                Type = "players", Category = "server", Icon = "server",
                Fr = "Compter les joueurs", En = "Count players",
                HintFr = "Écrit le nombre de joueurs connectés dans la console.", HintEn = "Logs the number of connected players.",
                Params = new[]
                {
                    new ParamDef { Key = "label", Fr = "Étiquette", En = "Label", Default = "Joueurs en ligne" }
                }
            },
            new BlockDef
            {
                Type = "damage", Category = "player", Icon = "heart",
                Fr = "Infliger des dégâts", En = "Deal damage",
                HintFr = "Retire de la vie sans descendre sous zéro.", HintEn = "Removes health without going below zero.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "amount", Fr = "Dégâts", En = "Damage", Kind = ParamKind.Number, Default = "10" }
                }
            },
            new BlockDef
            {
                Type = "heal", Category = "player", Icon = "plus",
                Fr = "Soigner", En = "Heal",
                HintFr = "Ajoute de la vie jusqu'à 100.", HintEn = "Adds health up to 100.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "amount", Fr = "Soin", En = "Heal", Kind = ParamKind.Number, Default = "25" }
                }
            },
            new BlockDef
            {
                Type = "vitals", Category = "player", Icon = "heart",
                Fr = "Définir une statistique", En = "Set a statistic",
                HintFr = "Vie, faim ou soif du personnage.", HintEn = "Character health, hunger or thirst.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "vital", Fr = "Statistique", En = "Statistic", Kind = ParamKind.Choice, Default = "Faim", Options = new[] { "Vie", "Faim", "Soif" } },
                    new ParamDef { Key = "value", Fr = "Valeur", En = "Value", Kind = ParamKind.Number, Default = "50" }
                }
            },
            new BlockDef
            {
                Type = "teleporttoplayer", Category = "player", Icon = "target",
                Fr = "Téléporter vers un joueur", En = "Teleport to a player",
                HintFr = "Utilise une variable de boucle, par exemple cible.", HintEn = "Uses a loop variable, for example target.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "target", Fr = "Joueur", En = "Player", Default = "cible", HintFr = "Nom de variable C#", HintEn = "C# variable name" }
                }
            },
            new BlockDef
            {
                Type = "capture", Category = "player", Icon = "variable",
                Fr = "Lire une donnée du joueur", En = "Read player data",
                HintFr = "Stocke une information dans une variable du plugin.", HintEn = "Stores information in a plugin variable.",
                RequiresPlayer = true,
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Kind = ParamKind.Field, Default = "" },
                    new ParamDef { Key = "source", Fr = "Donnée", En = "Data", Kind = ParamKind.Choice, Default = "Nom du joueur", Options = new[] { "Nom du joueur", "Argent liquide", "Banque", "Vie" } }
                }
            },
            new BlockDef
            {
                Type = "while", Category = "logic", Icon = "refresh",
                Fr = "Tant que", En = "While",
                HintFr = "Répète tant que la condition est vraie.", HintEn = "Repeats while the condition is true.",
                Container = true,
                ContainerFr = "Tant que", ContainerEn = "While",
                Params = new[]
                {
                    new ParamDef { Key = "condition", Fr = "Condition", En = "Condition", Default = "true", HintFr = "Expression booléenne C#", HintEn = "C# boolean expression" }
                }
            },
            new BlockDef
            {
                Type = "foreacharg", Category = "logic", Icon = "terminal",
                Fr = "Pour chaque argument", En = "For each argument",
                HintFr = "Parcourt les arguments de la commande.", HintEn = "Loops over the command arguments.",
                RequiresArgs = true, Container = true,
                ContainerFr = "Pour chaque argument", ContainerEn = "For each argument",
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Default = "argument" }
                }
            },
            new BlockDef
            {
                Type = "playersrange", Category = "logic", Icon = "users",
                Fr = "Pour chaque joueur proche", En = "For each nearby player",
                HintFr = "Joueurs dans un rayon autour d'une position.", HintEn = "Players within a radius around a position.",
                Container = true,
                ContainerFr = "Pour chaque joueur proche", ContainerEn = "For each nearby player",
                Params = new[]
                {
                    new ParamDef { Key = "range", Fr = "Rayon", En = "Radius", Kind = ParamKind.Number, Default = "20" },
                    new ParamDef { Key = "x", Fr = "X", En = "X", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "y", Fr = "Y", En = "Y", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "z", Fr = "Z", En = "Z", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Default = "cible" }
                }
            },
            new BlockDef
            {
                Type = "break", Category = "logic", Icon = "return",
                Fr = "Sortir de la boucle", En = "Break the loop",
                HintFr = "Coupe la boucle en cours.", HintEn = "Stops the current loop."
            },
            new BlockDef
            {
                Type = "setrandom", Category = "logic", Icon = "sparkle",
                Fr = "Nombre aléatoire", En = "Random number",
                HintFr = "Stocke un entier aléatoire dans une variable.", HintEn = "Stores a random integer in a variable.",
                Params = new[]
                {
                    new ParamDef { Key = "var", Fr = "Variable", En = "Variable", Kind = ParamKind.Field, Default = "" },
                    new ParamDef { Key = "min", Fr = "Minimum", En = "Minimum", Kind = ParamKind.Number, Default = "0" },
                    new ParamDef { Key = "max", Fr = "Maximum", En = "Maximum", Kind = ParamKind.Number, Default = "100" }
                }
            },
            new BlockDef
            {
                Type = "custom", Category = "advanced", Icon = "code",
                Fr = "Code C# libre", En = "Custom C# code",
                HintFr = "Inséré tel quel dans la méthode. Pour les cas avancés.", HintEn = "Inserted as-is in the method. For advanced cases.",
                Params = new[]
                {
                    new ParamDef { Key = "code", Fr = "Code", En = "Code", Kind = ParamKind.Multiline, Default = "Debug.Log(\"test\");" }
                }
            },
            new BlockDef
            {
                Type = "comment", Category = "advanced", Icon = "edit",
                Fr = "Note", En = "Note",
                HintFr = "Annotation visible dans l'éditeur, sans effet sur le code.", HintEn = "Annotation shown in the editor, no effect on the code.",
                Params = new[]
                {
                    new ParamDef { Key = "text", Fr = "Note", En = "Note", Kind = ParamKind.Multiline, Default = "À faire plus tard" }
                }
            },
            new BlockDef
            {
                Type = "logwarning", Category = "advanced", Icon = "warning",
                Fr = "Avertissement console", En = "Console warning",
                HintFr = "Écrit un avertissement dans Server.log.", HintEn = "Writes a warning to Server.log.",
                Params = new[]
                {
                    new ParamDef { Key = "message", Fr = "Message", En = "Message", Kind = ParamKind.Multiline, Default = "Attention" }
                }
            }
        };

        private static readonly Dictionary<string, BlockDef> Map = BuildMap();

        private static Dictionary<string, BlockDef> BuildMap()
        {
            Dictionary<string, BlockDef> map = new Dictionary<string, BlockDef>();
            foreach (BlockDef b in All)
            {
                map[b.Type] = b;
            }
            return map;
        }

        public static IList<BlockDef> AllBlocks
        {
            get { return All; }
        }

        public static BlockDef Block(string type)
        {
            BlockDef def;
            return Map.TryGetValue(type ?? "", out def) ? def : null;
        }

        public static EventDef Event(string key)
        {
            foreach (EventDef e in Events)
            {
                if (e.Key == key)
                {
                    return e;
                }
            }
            return null;
        }

        public static CategoryDef Category(string id)
        {
            foreach (CategoryDef c in Categories)
            {
                if (c.Id == id)
                {
                    return c;
                }
            }
            return Categories[0];
        }

        public static List<BlockDef> InCategory(string id)
        {
            List<BlockDef> list = new List<BlockDef>();
            foreach (BlockDef b in All)
            {
                if (b.Category == id)
                {
                    list.Add(b);
                }
            }
            return list;
        }

        public static BlockNode MakeBlock(string type)
        {
            BlockNode node = new BlockNode { Type = type };
            BlockDef def = Block(type);
            if (def != null)
            {
                foreach (ParamDef p in def.Params)
                {
                    node.Params[p.Key] = p.Default;
                }
            }
            return node;
        }
    }
}
