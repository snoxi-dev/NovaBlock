# NovaBlockPlugin

![Plateforme](https://img.shields.io/badge/plateforme-Windows-0078D6)
![Framework](https://img.shields.io/badge/.NET%20Framework-4.7.2-512BD4)
![Langues](https://img.shields.io/badge/langues-fran%C3%A7ais%20%2F%20english-2AD6EC)

Studio visuel pour créer des plugins **Nova-Life** sans écrire une ligne de C#. On assemble des blocs par glisser-déposer, l'application génère le code source, puis compile directement le fichier `.dll` prêt à être chargé par le serveur.

Le projet est une application Windows Forms en .NET Framework 4.7.2, sans dépendance externe, livrée sous la forme d'un exécutable unique.

---

## Sommaire

- [Présentation](#présentation)
- [Fonctionnalités](#fonctionnalités)
- [Téléchargement](#téléchargement)
- [Démarrage rapide](#démarrage-rapide)
- [L'interface](#linterface)
- [Les blocs](#les-blocs)
- [Les événements Nova-Life](#les-événements-nova-life)
- [Les éléments de script](#les-éléments-de-script)
- [Comment ça marche](#comment-ça-marche)
- [Format de projet .nbp](#format-de-projet-nbp)
- [Configuration et chemins](#configuration-et-chemins)
- [Raccourcis clavier](#raccourcis-clavier)
- [Structure du dépôt](#structure-du-dépôt)
- [Compiler depuis les sources](#compiler-depuis-les-sources)
- [Dépannage](#dépannage)
- [Limites connues](#limites-connues)
- [Auteur et mentions](#auteur-et-mentions)

---

## Présentation

Créer un plugin Nova-Life demande habituellement de connaître l'API du jeu, les namespaces `Life.*`, la classe `Plugin` et les méthodes d'événements. NovaBlockPlugin remplace cette étape par une interface à blocs :

1. On choisit un modèle de projet (vide, message de bienvenue, commande).
2. On ajoute des éléments de script : événement, commande, commande console, fonction ou classe.
3. On glisse les blocs depuis la palette vers le script, on les imbrique, on renseigne leurs paramètres dans l'inspecteur.
4. L'aperçu C# se met à jour en direct.
5. La compilation produit le `.cs` et le `.dll` dans le dossier de sortie du projet.

L'objectif est de rester lisible et prévisible : le code généré peut être relu, copié et modifié à la main si besoin.

## Fonctionnalités

- Éditeur à blocs avec imbrication, blocs conteneurs (`Si`, `Répéter`, `Pour chaque joueur`) et branche `Sinon`.
- Glisser-déposer interne depuis la palette, réorganisation des blocs, duplication et suppression.
- Inspecteur contextuel : chaque bloc expose ses paramètres (texte, nombre, liste de choix, booléen, champ du personnage, fonction).
- Aperçu du code C# généré en direct, avec coloration et numérotation.
- Compilation en un clic vers une bibliothèque `.dll`, avec rapport d'erreurs ligne par ligne.
- Gestion des références : détection automatique du dossier `Managed` de Nova-Life et références supplémentaires personnalisées.
- Projets enregistrés au format JSON `.nbp`, avec liste des projets récents sur l'écran d'accueil.
- Interface entièrement bilingue français / anglais, commutable à chaud.
- Thème sombre par défaut et thème clair, dans un style sobre inspiré des éditeurs modernes.
- Assistant au premier lancement : langue, thème, dossier du jeu.
- Anti-doublons : un même événement, une même commande ou une même méthode ne peut pas être généré deux fois.
- Aucune dépendance externe, aucun runtime à installer : un seul exécutable.

## Téléchargement

Les fichiers prêts à l'emploi se trouvent dans le dossier `dist/` :

| Fichier | Description |
| --- | --- |
| `NovaBlockPlugin.exe` | Application complète, exécutable unique |
| `Guide-NovaBlockPlugin.pdf` | Guide utilisateur en français, 18 pages |
| `NovaBlock.zip` | Archive contenant l'exécutable et le guide |

Prérequis : Windows 10 ou 11, .NET Framework 4.7.2 (installé par défaut sur Windows 10 et 11 récents).

Pour compiler un plugin, Nova-Life doit être installé sur la machine, car le compilateur a besoin des assemblies du jeu (`Assembly-CSharp.dll` et les DLL `Life.*`).

## Démarrage rapide

1. Lancer `NovaBlockPlugin.exe`.
2. À l'assistant, choisir la langue, le thème, puis indiquer le dossier `Nova-Life_Data\Managed` du jeu. La détection automatique fonctionne pour une installation Steam classique.
3. Cliquer sur **Nouveau projet**, renseigner le nom, l'auteur, la version, puis choisir un modèle.
4. Dans l'éditeur, sélectionner l'onglet d'un événement ou d'une commande.
5. Glisser un bloc depuis la palette, puis le régler dans l'inspecteur à droite.
6. Vérifier l'aperçu C#, puis lancer la compilation avec `F5` ou le bouton dédié.
7. Récupérer le `.dll` produit dans le dossier de sortie du projet, et le placer dans le dossier de plugins du serveur.

## L'interface

**Accueil** : liste des projets récents, création et ouverture de projet, accès aux paramètres.

**Éditeur** : quatre zones de travail.

- `Palette` à gauche : blocs classés par catégorie, avec recherche et infobulles.
- `Canvas` au centre : le script sous forme de blocs empilés, avec indentation des blocs conteneurs.
- `Inspecteur` à droite : paramètres du bloc sélectionné et réglages de l'élément (nom, description, alias, usage).
- `Code` : panneau d'aperçu C#, affichable ou masquable.

**Compilation** : fenêtre de résultat indiquant le succès ou l'échec, le nombre de références utilisées, le chemin du `.dll` et du `.cs`, et la liste des erreurs avec leur ligne.

**Paramètres** : thème, langue, dossier du jeu, dossier de sortie, références supplémentaires, sauvegarde automatique, ouverture du dossier après compilation.

## Les blocs

39 blocs répartis en 5 catégories.

### Messages

| Bloc | Type |
| --- | --- |
| Envoyer un message | `say` |
| Afficher une notification | `notify` |
| Texte au centre | `center` |
| Ouvrir un panneau | `panel` |

### Joueur

| Bloc | Type |
| --- | --- |
| Donner de l'argent | `givecash` |
| Créditer la banque | `givebank` |
| Donner un objet | `additem` |
| Retirer un objet | `removeitem` |
| Téléporter | `teleport` |
| Téléporter vers un joueur | `teleporttoplayer` |
| Définir la vie | `health` |
| Infliger des dégâts | `damage` |
| Soigner | `heal` |
| Définir une statistique | `vitals` |
| Lire une donnée du joueur | `capture` |
| Modifier le personnage | `setfield` |
| Sauvegarder le joueur | `saveplayer` |
| Réservé aux admins | `requireadmin` |
| Renvoyer un argument | `sendarg` |

### Logique

| Bloc | Type |
| --- | --- |
| Si / Sinon | `if` |
| Pour chaque joueur | `foreachplayer` |
| Pour chaque joueur proche | `playersrange` |
| Pour chaque argument | `foreacharg` |
| Répéter | `repeat` |
| Tant que | `while` |
| Attendre | `wait` |
| Sortir de la boucle | `break` |
| Arrêter ici | `return` |
| Définir une variable | `setvar` |
| Ajouter à une variable | `addvar` |
| Nombre aléatoire | `setrandom` |
| Appeler une fonction | `callfunction` |
| Écrire dans la console | `log` |

### Serveur

| Bloc | Type |
| --- | --- |
| Annoncer à tous | `broadcast` |
| Sauvegarder tout le monde | `saveall` |
| Compter les joueurs | `players` |

### Avancé

| Bloc | Type |
| --- | --- |
| Code C# libre | `custom` |
| Note | `comment` |
| Avertissement console | `logwarning` |

## Les événements Nova-Life

10 événements sont disponibles, chacun généré avec la bonne signature et le bon `override` selon l'API du jeu.

| Événement | Méthode générée | Joueur disponible |
| --- | --- | --- |
| Connexion d'un personnage | `OnPlayerSpawnCharacter` | Oui |
| Message dans le chat | `OnPlayerText` | Oui |
| Entrée dans une zone | `OnPlayerEnterArea` | Oui |
| Mort d'un joueur | `OnPlayerDeath` | Oui |
| Meurtre d'un joueur | `OnPlayerKillPlayerEvent` | Oui |
| Argent modifié | `OnPlayerMoneyEvent` | Oui |
| Commande utilisée | `OnPlayerUseCommandEvent` | Oui |
| Chaque minute | `OnMinutePassedEvent` | Non |
| Chaque heure | `OnHourPassedEvent` | Non |
| Sauvegarde serveur | `OnServerSaveEvent` | Non |

Les blocs qui ont besoin d'un joueur sont automatiquement filtrés dans les événements qui n'en fournissent pas.

## Les éléments de script

| Élément | Rôle |
| --- | --- |
| Événement | Surcharge d'une méthode du plugin (`OnPlayerSpawnCharacter`, etc.) |
| Commande | Commande joueur enregistrée avec sa description et son usage |
| Commande console | Commande exécutable depuis la console serveur |
| Fonction | Méthode réutilisable, appelable depuis les blocs |
| Classe | Classe auxiliaire générée dans le même fichier |

Un même événement ne peut être ajouté qu'une seule fois. Les noms de commandes et de fonctions sont normalisés (identifiants C# valides, alias, préfixe `/` retiré) pour éviter les doublons et les erreurs de compilation.

## Comment ça marche

```
Blocs (interface)
    -> NovaProject (modèle en mémoire)
    -> fichier .nbp (JSON)
    -> Generator (code C#)
    -> PluginCompiler (CodeDom / csc)
    -> MonPlugin.cs + MonPlugin.dll
```

- `Generator` parcourt l'arbre de blocs et produit un fichier C# complet : `using` du jeu, classe héritant de `Plugin`, `OnPluginInit`, enregistrement des commandes, surcharges d'événements, fonctions et classes.
- `PluginCompiler` écrit le `.cs` dans le dossier de sortie, collecte les références (`mscorlib`, `System`, `System.Core`, puis toutes les DLL du dossier `Managed` du jeu et les références supplémentaires), puis compile avec `CSharpCodeProvider`.
- Les erreurs du compilateur sont remontées telles quelles, avec le fichier et le numéro de ligne.
- Le compilateur exclut les DLL système, `netstandard`, `Microsoft.*`, `Mono.*` et les assemblies de test du dossier `Managed`, pour ne garder que celles du jeu.
- Si `Assembly-CSharp.dll` n'est pas trouvée, la compilation est interrompue avec un message explicite : c'est le signe que le dossier du jeu est mal configuré.

## Format de projet .nbp

Un projet est un simple fichier JSON, lisible et versionnable.

```json
{
  "format": 1,
  "name": "MonPlugin",
  "description": "Mon premier plugin",
  "author": "@snoxi_dev",
  "version": "1.0.0",
  "namespace": "MonPlugin",
  "output": "",
  "template": "welcome",
  "fields": [
    { "name": "rewardAmount", "type": "double", "value": "500" }
  ],
  "elements": [
    {
      "id": "a1b2c3d4e5",
      "kind": "event",
      "key": "spawn",
      "name": "",
      "description": "",
      "usage": "",
      "aliases": "",
      "class": "",
      "blocks": [
        {
          "id": "f6g7h8i9j0",
          "type": "notify",
          "params": { "title": "MonPlugin", "message": "Bienvenue !" },
          "children": [],
          "alt": []
        }
      ]
    }
  ]
}
```

Champs notables :

- `kind` : `event`, `command`, `console`, `function` ou `class`.
- `key` : identifiant de l'événement pour les éléments de type `event`.
- `children` : blocs contenus dans un bloc conteneur.
- `alt` : branche `Sinon` d'un bloc `Si`.
- `fields` : variables globales du plugin.

## Configuration et chemins

Les préférences sont stockées dans :

```
%AppData%\NovaBlockPlugin\settings.json
```

Les projets créés sans emplacement explicite vont dans :

```
%AppData%\NovaBlockPlugin\Projects\
```

Le dossier de sortie de la compilation est, par ordre de priorité :

1. le dossier de sortie défini dans le projet, s'il est renseigné ;
2. un sous-dossier `Build` à côté du fichier `.nbp` ;
3. `%AppData%\NovaBlockPlugin\Projects\<NomDuPlugin>\Build`.

Clés de `settings.json` : `theme`, `language`, `gamePath`, `outputPath`, `lastProject`, `onboarded`, `autoSave`, `openFolderAfterBuild`, `extraReferences`, `recent`.

## Raccourcis clavier

| Raccourci | Action |
| --- | --- |
| `F5` | Compiler le plugin |
| `Ctrl+B` | Compiler le plugin |
| `Ctrl+S` | Enregistrer le projet |
| `Ctrl+N` | Nouveau projet |
| `Ctrl+O` | Ouvrir un projet |

## Structure du dépôt

```
NovaBlockPlugin/
  NovaBlockPlugin.sln
  README.md
  dist/
    NovaBlockPlugin.exe
    Guide-NovaBlockPlugin.pdf
    NovaBlock.zip
  NovaBlockPlugin/
    NovaBlockPlugin.csproj
    Program.cs
    Core/
      Anim.cs            animation de l'interface
      Generator.cs       génération du code C#
      IconSvg.cs         icônes vectorielles dessinées
      Json.cs            lecteur / écrivain JSON
      Lang.cs            traductions français / anglais
      PluginCompiler.cs  compilation vers .dll
      Storage.cs         paramètres, projets, chemins
      Theme.cs           thèmes sombre et clair
    Models/
      Catalog.cs         blocs, catégories, événements
      Project.cs         modèle de projet et format .nbp
    UI/
      BlockCanvas.cs     canvas de blocs
      CodePanel.cs       aperçu C#
      EditorView.cs      éditeur complet
      HomeView.cs        écran d'accueil
      InspectorPanel.cs  inspecteur de bloc
      MainForm.cs        fenêtre principale
      NewProjectDialog.cs
      PalettePanel.cs    palette de blocs
      SettingsDialog.cs
      UiKit.cs           contrôles et rendu maison
      WelcomeDialog.cs   assistant de premier lancement
    Properties/
      AssemblyInfo.cs
```

## Compiler depuis les sources

Prérequis : Visual Studio 2019 ou plus récent, ou le Build Tools de Visual Studio, avec la cible .NET Framework 4.7.2.

Avec MSBuild en ligne de commande :

```bat
cd NovaBlockPlugin
dotnet msbuild NovaBlockPlugin.csproj -t:Rebuild -p:Configuration=Release -v:minimal
```

Le binaire est produit dans `NovaBlockPlugin\bin\Release\NovaBlockPlugin.exe`.

L'application n'utilise que `System`, `System.Core`, `System.Drawing` et `System.Windows.Forms`. Aucun package NuGet n'est nécessaire.

## Dépannage

**« Références introuvables » à la compilation.**
Le dossier du jeu est vide ou incorrect. Indiquer le dossier `Nova-Life_Data\Managed` dans les paramètres, et vérifier la présence de `Assembly-CSharp.dll`.

**La DLL se compile mais le plugin ne se charge pas.**
Vérifier que la DLL est placée dans le dossier de plugins du serveur, que le nom de classe et le namespace correspondent à ce qu'attend le serveur, et que la version du jeu utilisée pour compiler est la même que celle du serveur.

**Une erreur de compilation pointe une ligne du fichier généré.**
Ouvrir le `.cs` produit dans le dossier de sortie, corriger le bloc concerné dans l'éditeur, puis recompiler. Les blocs `Code C# libre` permettent aussi d'écrire directement le fragment fautif.

**Les projets récents n'apparaissent plus.**
L'accueil n'affiche que les projets dont le fichier `.nbp` existe encore. Déplacer un projet casse le lien jusqu'à sa réouverture manuelle.

**Le thème ou la langue ne s'applique pas partout.**
Certains changements à chaud demandent un redémarrage de l'application. Voir la section suivante.

## Limites connues

- La compilation nécessite une installation locale de Nova-Life et le .NET Framework ; elle ne fonctionne pas sur une machine sans le jeu.
- Le changement de thème à chaud peut laisser quelques champs mal repeints ; redémarrer l'application rétablit un rendu correct.
- L'application cible Windows uniquement (Windows Forms, .NET Framework 4.7.2).
- Le code généré reste dépendant de l'API Nova-Life : une mise à jour du jeu peut demander d'adapter les blocs ou les signatures d'événements.

## Auteur et mentions

Projet réalisé par `@snoxi_dev`.

NovaBlockPlugin est un outil communautaire, non officiel et non affilié à Nova-Life ni à ses développeurs. Les noms et marques cités appartiennent à leurs propriétaires respectifs.

Aucune licence n'est fournie pour le moment. Contacter l'auteur avant toute réutilisation, redistribution ou publication d'une version modifiée.
