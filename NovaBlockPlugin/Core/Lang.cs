using System;
using System.Collections.Generic;

namespace NovaBlockPlugin.Core
{
    public static class Lang
    {
        public static string Code = "fr";

        public static event Action Changed;

        private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            { "app.name", new[] { "NovaBlockPlugin", "NovaBlockPlugin" } },
            { "app.tagline", new[] { "Studio de plugins Nova-Life", "Nova-Life plugin studio" } },
            { "app.made", new[] { "made by @snoxi_dev", "made by @snoxi_dev" } },
            { "nav.home", new[] { "Accueil", "Home" } },
            { "nav.project", new[] { "Projet", "Project" } },
            { "nav.blocks", new[] { "Blocs", "Blocks" } },
            { "btn.new", new[] { "Nouveau projet", "New project" } },
            { "btn.open", new[] { "Ouvrir", "Open" } },
            { "btn.save", new[] { "Enregistrer", "Save" } },
            { "btn.compile", new[] { "Compiler", "Build" } },
            { "btn.code", new[] { "Code", "Code" } },
            { "btn.settings", new[] { "Paramètres", "Settings" } },
            { "btn.back", new[] { "Retour", "Back" } },
            { "btn.add", new[] { "Ajouter", "Add" } },
            { "btn.delete", new[] { "Supprimer", "Delete" } },
            { "btn.duplicate", new[] { "Dupliquer", "Duplicate" } },
            { "btn.close", new[] { "Fermer", "Close" } },
            { "btn.cancel", new[] { "Annuler", "Cancel" } },
            { "btn.confirm", new[] { "Confirmer", "Confirm" } },
            { "btn.create", new[] { "Créer le projet", "Create project" } },
            { "btn.browse", new[] { "Parcourir", "Browse" } },
            { "btn.openfolder", new[] { "Ouvrir le dossier", "Open folder" } },
            { "btn.copy", new[] { "Copier", "Copy" } },
            { "btn.export", new[] { "Exporter", "Export" } },
            { "btn.apply", new[] { "Appliquer", "Apply" } },
            { "btn.ok", new[] { "Compris", "Got it" } },
            { "btn.all", new[] { "Tout", "All" } },

            { "home.title1", new[] { "Assemblez votre plugin", "Assemble your plugin" } },
            { "home.title2", new[] { "bloc par bloc.", "block by block." } },
            { "home.subtitle", new[] { "Un studio visuel pour créer des plugins Nova-Life, sans écrire une ligne de C#. Assemblez, compilez, déposez le .dll.", "A visual studio to build Nova-Life plugins without writing a line of C#. Assemble, build, drop the .dll." } },
            { "home.new", new[] { "Nouveau projet", "New project" } },
            { "home.recent", new[] { "Projets récents", "Recent projects" } },
            { "home.norecent", new[] { "Aucun projet pour le moment. Créez votre premier plugin.", "No project yet. Create your first plugin." } },
            { "home.tip", new[] { "Astuce : glissez un bloc depuis la palette vers le script.", "Tip: drag a block from the palette into the script." } },
            { "home.stat.blocks", new[] { "blocs", "blocks" } },
            { "home.stat.elements", new[] { "éléments", "elements" } },
            { "home.updated", new[] { "modifié", "updated" } },
            { "home.start", new[] { "Commencer", "Start" } },
            { "home.feature1", new[] { "Blocs par catégories", "Blocks by category" } },
            { "home.feature2", new[] { "Aperçu du code en direct", "Live code preview" } },
            { "home.feature3", new[] { "Compilation .dll en un clic", "One-click .dll build" } },
            { "home.feature4", new[] { "Thème sombre et clair", "Dark and light theme" } },

            { "new.title", new[] { "Créer un projet", "Create a project" } },
            { "new.subtitle", new[] { "Décrivez votre plugin. Tout est modifiable plus tard.", "Describe your plugin. Everything can be changed later." } },
            { "new.name", new[] { "Nom du plugin", "Plugin name" } },
            { "new.namehint", new[] { "Ex : SafeZone", "e.g. SafeZone" } },
            { "new.description", new[] { "Description", "Description" } },
            { "new.descriptionhint", new[] { "À quoi sert votre plugin ?", "What does your plugin do?" } },
            { "new.author", new[] { "Auteur", "Author" } },
            { "new.version", new[] { "Version", "Version" } },
            { "new.namespace", new[] { "Namespace", "Namespace" } },
            { "new.template", new[] { "Modèle de départ", "Starter template" } },
            { "new.tpl.empty", new[] { "Vide", "Empty" } },
            { "new.tpl.empty.desc", new[] { "Un projet propre, sans bloc.", "A clean project with no blocks." } },
            { "new.tpl.welcome", new[] { "Accueil joueur", "Player welcome" } },
            { "new.tpl.welcome.desc", new[] { "Message et récompense à la connexion.", "Message and reward on connection." } },
            { "new.tpl.command", new[] { "Commande /info", "Command /info" } },
            { "new.tpl.command.desc", new[] { "Une commande chat avec réponse.", "A chat command with a reply." } },
            { "new.output", new[] { "Dossier du projet", "Project folder" } },
            { "new.errname", new[] { "Le nom du plugin est requis.", "Plugin name is required." } },

            { "editor.palette", new[] { "Palette de blocs", "Block palette" } },
            { "editor.script", new[] { "Script", "Script" } },
            { "editor.inspector", new[] { "Propriétés", "Properties" } },
            { "editor.code", new[] { "Code généré", "Generated code" } },
            { "editor.structure", new[] { "Structure", "Structure" } },
            { "editor.add", new[] { "Ajouter", "Add" } },
            { "editor.event", new[] { "Événement", "Event" } },
            { "editor.command", new[] { "Commande chat", "Chat command" } },
            { "editor.console", new[] { "Commande console", "Console command" } },
            { "editor.function", new[] { "Fonction", "Function" } },
            { "editor.class", new[] { "Classe", "Class" } },
            { "editor.events", new[] { "Événements", "Events" } },
            { "editor.commands", new[] { "Commandes", "Commands" } },
            { "editor.functions", new[] { "Fonctions", "Functions" } },
            { "editor.classes", new[] { "Classes", "Classes" } },
            { "editor.empty.title", new[] { "Votre script est vide", "Your script is empty" } },
            { "editor.empty.body", new[] { "Ajoutez un événement ou une commande, puis glissez des blocs dedans.", "Add an event or a command, then drag blocks into it." } },
            { "editor.noselect", new[] { "Sélectionnez un bloc pour modifier ses propriétés.", "Select a block to edit its properties." } },
            { "editor.selectelement", new[] { "Sélectionnez un élément du script.", "Select an element in the script." } },
            { "editor.emptystack", new[] { "Déposez un bloc ici", "Drop a block here" } },
            { "editor.dragdrop", new[] { "Glisser pour attacher", "Drag to attach" } },
            { "editor.drophere", new[] { "Relâchez pour insérer", "Release to insert" } },
            { "editor.addblock", new[] { "Ajouter un bloc", "Add block" } },
            { "editor.addelement", new[] { "Ajouter un élément", "Add an element" } },
            { "editor.addfirst", new[] { "Ajouter mon premier élément", "Add my first element" } },
            { "editor.existsevent", new[] { "Cet événement est déjà dans le script.", "This event is already in the script." } },
            { "editor.filter", new[] { "Toutes les catégories", "All categories" } },
            { "editor.overview", new[] { "Vue d'ensemble", "Overview" } },
            { "editor.tabclose", new[] { "Retirer du script", "Remove from script" } },
            { "editor.structurehint", new[] { "Onglets et blocs du script", "Script tabs and blocks" } },
            { "editor.fields", new[] { "Variables du plugin", "Plugin variables" } },
            { "editor.addfield", new[] { "Ajouter une variable", "Add variable" } },
            { "editor.fieldname", new[] { "Nom", "Name" } },
            { "editor.fieldtype", new[] { "Type", "Type" } },
            { "editor.fieldvalue", new[] { "Valeur", "Value" } },
            { "editor.nofields", new[] { "Aucune variable. Les variables sont partagées par tous les blocs.", "No variables. Variables are shared by every block." } },
            { "editor.unused", new[] { "non utilisé", "unused" } },
            { "editor.used", new[] { "utilisé", "used" } },
            { "editor.search", new[] { "Rechercher un bloc…", "Search blocks…" } },
            { "editor.zoom", new[] { "Taille", "Size" } },

            { "insp.block", new[] { "Bloc", "Block" } },
            { "insp.params", new[] { "Réglages", "Settings" } },
            { "insp.element", new[] { "Élément", "Element" } },
            { "insp.name", new[] { "Nom", "Name" } },
            { "insp.key", new[] { "Événement", "Event" } },
            { "insp.description", new[] { "Description", "Description" } },
            { "insp.usage", new[] { "Utilisation", "Usage" } },
            { "insp.aliases", new[] { "Alias (séparés par une virgule)", "Aliases (comma separated)" } },
            { "insp.class", new[] { "Classe", "Class" } },
            { "insp.none", new[] { "Aucune", "None" } },
            { "insp.nochildren", new[] { "Ce bloc ne contient pas d'autres blocs.", "This block does not hold other blocks." } },
            { "insp.children", new[] { "Blocs enfants", "Child blocks" } },
            { "insp.alt", new[] { "Sinon", "Otherwise" } },
            { "insp.deleteblock", new[] { "Supprimer le bloc", "Delete block" } },
            { "insp.deleteelement", new[] { "Supprimer l'élément", "Delete element" } },
            { "insp.moveup", new[] { "Monter", "Move up" } },
            { "insp.movedown", new[] { "Descendre", "Move down" } },
            { "insp.hint", new[] { "Le code est généré à partir de ces blocs.", "Code is generated from these blocks." } },
            { "insp.enabled", new[] { "Activé", "Enabled" } },
            { "insp.disabled", new[] { "Désactivé", "Disabled" } },
            { "insp.requiresplayer", new[] { "Ce bloc a besoin d'un joueur : utilisez-le dans un événement joueur ou une commande.", "This block needs a player: use it inside a player event or a command." } },
            { "insp.requiresargs", new[] { "Ce bloc a besoin des arguments : utilisez-le dans une commande.", "This block needs command arguments: use it inside a command." } },
            { "insp.addtostack", new[] { "Ajouter au script", "Add to script" } },
            { "insp.rawexpr", new[] { "Expression C#", "C# expression" } },
            { "insp.seconds", new[] { "secondes", "seconds" } },

            { "welcome.title", new[] { "Bienvenue dans NovaBlock", "Welcome to NovaBlock" } },
            { "welcome.subtitle", new[] { "Choisissez votre langue, votre thème et le dossier de Nova-Life. Tout est modifiable plus tard.", "Choose your language, theme and Nova-Life folder. Everything can be changed later." } },
            { "welcome.language", new[] { "LANGUE DE L'INTERFACE", "INTERFACE LANGUAGE" } },
            { "welcome.theme", new[] { "THÈME", "THEME" } },
            { "welcome.managed", new[] { "Dossier Managed de Nova-Life", "Nova-Life Managed folder" } },
            { "welcome.managedhint", new[] { "Nova-Life_Data\\Managed — il contient Assembly-CSharp.dll.", "Nova-Life_Data\\Managed — it contains Assembly-CSharp.dll." } },
            { "welcome.found", new[] { "Dossier valide, compilation prête.", "Valid folder, ready to build." } },
            { "welcome.nodll", new[] { "Assembly-CSharp.dll est introuvable dans ce dossier.", "Assembly-CSharp.dll was not found in this folder." } },
            { "welcome.missing", new[] { "Ce dossier n'existe pas.", "This folder does not exist." } },
            { "welcome.emptyok", new[] { "Facultatif : vous pourrez le définir plus tard dans Paramètres.", "Optional: you can set it later in Settings." } },
            { "welcome.footer", new[] { "NovaBlock compile le .dll de votre plugin directement pour Nova-Life. Sans dossier Managed, le code C# est généré mais la compilation est désactivée.", "NovaBlock builds your plugin .dll directly for Nova-Life. Without the Managed folder, C# is still generated but building is disabled." } },
            { "welcome.start", new[] { "Commencer", "Get started" } },
            { "settings.title", new[] { "Paramètres", "Settings" } },
            { "settings.appearance", new[] { "Apparence", "Appearance" } },
            { "settings.theme", new[] { "Thème", "Theme" } },
            { "settings.dark", new[] { "Sombre", "Dark" } },
            { "settings.light", new[] { "Clair", "Light" } },
            { "settings.language", new[] { "Langue", "Language" } },
            { "settings.french", new[] { "Français", "French" } },
            { "settings.english", new[] { "Anglais", "English" } },
            { "settings.build", new[] { "Compilation", "Build" } },
            { "settings.gamepath", new[] { "Dossier Managed de Nova-Life", "Nova-Life Managed folder" } },
            { "settings.gamepathhint", new[] { "Contient Assembly-CSharp.dll et UnityEngine.dll. Requis pour compiler le .dll.", "Contains Assembly-CSharp.dll and UnityEngine.dll. Required to build the .dll." } },
            { "settings.outputpath", new[] { "Dossier de sortie par défaut", "Default output folder" } },
            { "settings.extrarefs", new[] { "Références supplémentaires (une par ligne)", "Extra references (one per line)" } },
            { "settings.editor", new[] { "Éditeur", "Editor" } },
            { "settings.autosave", new[] { "Enregistrement automatique", "Auto save" } },
            { "settings.autosavehint", new[] { "Enregistre le projet à chaque modification.", "Saves the project on every change." } },
            { "settings.openonbuild", new[] { "Ouvrir le dossier après compilation", "Open folder after build" } },
            { "settings.saved", new[] { "Paramètres enregistrés", "Settings saved" } },
            { "settings.detect", new[] { "Détecter", "Detect" } },
            { "settings.detected", new[] { "Dossier de jeu détecté", "Game folder detected" } },
            { "settings.notdetected", new[] { "Aucun dossier de jeu trouvé. Sélectionnez-le manuellement.", "No game folder found. Select it manually." } },
            { "settings.about", new[] { "À propos", "About" } },
            { "settings.aboutbody", new[] { "NovaBlockPlugin v1.0 — studio visuel de plugins pour Nova-Life.\nInterface, blocs et générateur C# made by @snoxi_dev.", "NovaBlockPlugin v1.0 — visual plugin studio for Nova-Life.\nInterface, blocks and C# generator made by @snoxi_dev." } },

            { "status.ready", new[] { "Prêt", "Ready" } },
            { "status.saved", new[] { "Projet enregistré", "Project saved" } },
            { "status.saving", new[] { "Enregistrement…", "Saving…" } },
            { "status.compiling", new[] { "Compilation en cours…", "Building…" } },
            { "status.success", new[] { "Plugin compilé", "Plugin built" } },
            { "status.failed", new[] { "Compilation échouée", "Build failed" } },
            { "status.unsaved", new[] { "Modifications non enregistrées", "Unsaved changes" } },
            { "status.blocks", new[] { "blocs", "blocks" } },
            { "status.lines", new[] { "lignes", "lines" } },
            { "status.nodesign", new[] { "Non enregistré", "Not saved" } },

            { "compile.title", new[] { "Compilation", "Build" } },
            { "compile.success", new[] { "Votre plugin est prêt.", "Your plugin is ready." } },
            { "compile.copyhint", new[] { "Déposez le fichier .dll dans le dossier Plugins/ du serveur.", "Drop the .dll into the server Plugins/ folder." } },
            { "compile.norefs", new[] { "Les DLL du jeu sont introuvables.", "Game DLLs could not be found." } },
            { "compile.norefsbody", new[] { "Choisissez le dossier Managed de Nova-Life dans les paramètres, puis recompilez. Le code source a tout de même été généré.", "Select the Nova-Life Managed folder in Settings, then build again. The source code was still generated." } },
            { "compile.fail", new[] { "La compilation a échoué.", "The build failed." } },
            { "compile.errors", new[] { "erreur(s)", "error(s)" } },
            { "compile.output", new[] { "Fichier", "File" } },
            { "compile.source", new[] { "Source C#", "C# source" } },
            { "compile.details", new[] { "Détails", "Details" } },
            { "compile.generating", new[] { "Génération du code…", "Generating code…" } },
            { "compile.references", new[] { "références", "references" } },

            { "confirm.deleteblock", new[] { "Supprimer ce bloc et ses enfants ?", "Delete this block and its children?" } },
            { "confirm.deleteelement", new[] { "Supprimer cet élément et tous ses blocs ?", "Delete this element and all its blocks?" } },
            { "dialog.error", new[] { "Erreur", "Error" } },
            { "dialog.name", new[] { "Nom", "Name" } },
            { "dialog.info", new[] { "Information", "Information" } },
            { "dialog.unsaved", new[] { "Ce projet a des modifications non enregistrées.", "This project has unsaved changes." } },
            { "toast.blockadded", new[] { "Bloc ajouté", "Block added" } },
            { "toast.copied", new[] { "Copié", "Copied" } },
            { "theme.dark", new[] { "Passer en clair", "Switch to light" } },
            { "theme.light", new[] { "Passer en sombre", "Switch to dark" } },
            { "lang.label", new[] { "English", "Français" } }
        };

        public static void Set(string code)
        {
            Code = code == "en" ? "en" : "fr";
            if (Changed != null)
            {
                Changed();
            }
        }

        public static string T(string key)
        {
            string[] entry;
            if (!Strings.TryGetValue(key, out entry))
            {
                return key;
            }
            return Code == "en" ? entry[1] : entry[0];
        }

        public static string T(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static string Pick(string fr, string en)
        {
            return Code == "en" ? en : fr;
        }
    }
}
