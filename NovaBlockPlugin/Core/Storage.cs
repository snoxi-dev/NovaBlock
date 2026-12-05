using System;
using System.Collections.Generic;
using System.IO;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.Core
{
    public sealed class RecentProject
    {
        public string Path = "";
        public string Name = "";
        public string Updated = "";
    }

    public sealed class AppSettings
    {
        public string Theme = "dark";
        public string Language = "fr";
        public string GamePath = "";
        public string OutputPath = "";
        public string LastProject = "";
        public bool Onboarded = false;
        public bool AutoSave = false;
        public bool OpenFolderAfterBuild = false;
        public List<string> ExtraReferences = new List<string>();
        public List<RecentProject> Recent = new List<RecentProject>();
    }

    public static class Storage
    {
        public static AppSettings Settings = new AppSettings();

        public static string RootDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NovaBlockPlugin");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        public static string ProjectsDir
        {
            get
            {
                string dir = Path.Combine(RootDir, "Projects");
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                return dir;
            }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(RootDir, "settings.json"); }
        }

        public static void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    Dictionary<string, object> root = Json.AsObject(Json.Parse(File.ReadAllText(SettingsFile)));
                    Settings.Theme = Json.Str(root, "theme", "dark");
                    Settings.Language = Json.Str(root, "language", "fr");
                    Settings.GamePath = Json.Str(root, "gamePath");
                    Settings.OutputPath = Json.Str(root, "outputPath");
                    Settings.LastProject = Json.Str(root, "lastProject");
                    Settings.Onboarded = Json.Bool(root, "onboarded");
                    Settings.AutoSave = Json.Bool(root, "autoSave");
                    Settings.OpenFolderAfterBuild = Json.Bool(root, "openFolderAfterBuild");
                    Settings.ExtraReferences.Clear();
                    foreach (object item in Json.AsList(root.ContainsKey("extraReferences") ? root["extraReferences"] : null))
                    {
                        if (item is string)
                        {
                            Settings.ExtraReferences.Add((string)item);
                        }
                    }
                    Settings.Recent.Clear();
                    foreach (object item in Json.AsList(root.ContainsKey("recent") ? root["recent"] : null))
                    {
                        Dictionary<string, object> r = Json.AsObject(item);
                        RecentProject rp = new RecentProject
                        {
                            Path = Json.Str(r, "path"),
                            Name = Json.Str(r, "name"),
                            Updated = Json.Str(r, "updated")
                        };
                        if (!string.IsNullOrEmpty(rp.Path))
                        {
                            Settings.Recent.Add(rp);
                        }
                    }
                }
            }
            catch
            {
                Settings = new AppSettings();
            }
        }

        public static void SaveSettings()
        {
            try
            {
                JsonWriter w = new JsonWriter();
                w.BeginObject();
                w.Key("theme").Value(Settings.Theme);
                w.Key("language").Value(Settings.Language);
                w.Key("gamePath").Value(Settings.GamePath);
                w.Key("outputPath").Value(Settings.OutputPath);
                w.Key("lastProject").Value(Settings.LastProject);
                w.Key("onboarded").Value(Settings.Onboarded);
                w.Key("autoSave").Value(Settings.AutoSave);
                w.Key("openFolderAfterBuild").Value(Settings.OpenFolderAfterBuild);
                w.Key("extraReferences").BeginArray();
                foreach (string r in Settings.ExtraReferences)
                {
                    w.Value(r);
                }
                w.EndArray();
                w.Key("recent").BeginArray();
                foreach (RecentProject rp in Settings.Recent)
                {
                    w.BeginObject();
                    w.Key("path").Value(rp.Path);
                    w.Key("name").Value(rp.Name);
                    w.Key("updated").Value(rp.Updated);
                    w.EndObject();
                }
                w.EndArray();
                w.EndObject();
                File.WriteAllText(SettingsFile, w.ToString());
            }
            catch
            {
            }
        }

        public static bool SaveProject(NovaProject project, out string error)
        {
            error = "";
            try
            {
                string path = project.FilePath;
                if (string.IsNullOrEmpty(path))
                {
                    string defaultPath = Path.Combine(ProjectsDir, ProjectData.SafeFile(project.Name) + ".nbp");
                    project.FilePath = defaultPath;
                    path = defaultPath;
                }
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, project.ToJson());
                project.FilePath = path;
                Settings.LastProject = path;
                TouchRecent(project);
                SaveSettings();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static void TouchRecent(NovaProject project)
        {
            Settings.Recent.RemoveAll(r => string.Equals(r.Path, project.FilePath, StringComparison.OrdinalIgnoreCase));
            Settings.Recent.Insert(0, new RecentProject
            {
                Path = project.FilePath,
                Name = project.Name,
                Updated = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            });
            while (Settings.Recent.Count > 12)
            {
                Settings.Recent.RemoveAt(Settings.Recent.Count - 1);
            }
        }

        public static NovaProject LoadProject(string path, out string error)
        {
            error = "";
            try
            {
                if (!File.Exists(path))
                {
                    error = "Fichier introuvable.";
                    return null;
                }
                NovaProject p = NovaProject.FromJson(File.ReadAllText(path));
                p.FilePath = path;
                TouchRecent(p);
                SaveSettings();
                return p;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        public static string DetectGamePath()
        {
            string[] candidates = new string[0];
            List<string> list = new List<string>();
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string programFiles64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string[] roots = { programFiles, programFiles64, @"D:\SteamLibrary", @"E:\SteamLibrary", @"D:\Steam", @"E:\Steam", @"D:\Games", @"C:\Games" };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root))
                {
                    continue;
                }
                list.Add(Path.Combine(root, @"Steam\steamapps\common\Nova-Life\Nova-Life_Data\Managed"));
                list.Add(Path.Combine(root, @"steamapps\common\Nova-Life\Nova-Life_Data\Managed"));
                list.Add(Path.Combine(root, @"Nova-Life\Nova-Life_Data\Managed"));
            }
            candidates = list.ToArray();
            foreach (string path in candidates)
            {
                try
                {
                    if (File.Exists(Path.Combine(path, "Assembly-CSharp.dll")))
                    {
                        return path;
                    }
                }
                catch
                {
                }
            }
            return "";
        }
    }
}
