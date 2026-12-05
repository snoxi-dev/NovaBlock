using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.CSharp;
using NovaBlockPlugin.Models;

namespace NovaBlockPlugin.Core
{
    public sealed class CompileResult
    {
        public bool Success;
        public bool MissingReferences;
        public string Source = "";
        public string SourcePath = "";
        public string DllPath = "";
        public string OutputDirectory = "";
        public int ReferenceCount;
        public List<string> Errors = new List<string>();
    }

    public static class PluginCompiler
    {
        public static CompileResult Build(NovaProject project)
        {
            CompileResult result = new CompileResult();
            bool usesDelay;
            result.Source = Generator.Generate(project, out usesDelay);

            string outputDir = project.EffectiveOutput;
            try
            {
                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                return result;
            }

            result.OutputDirectory = outputDir;
            string className = project.ClassName;
            result.SourcePath = Path.Combine(outputDir, className + ".cs");
            result.DllPath = Path.Combine(outputDir, className + ".dll");
            try
            {
                File.WriteAllText(result.SourcePath, result.Source);
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                return result;
            }

            List<string> references = CollectReferences(project, result);
            if (references.Count == 0)
            {
                result.MissingReferences = true;
                result.Errors.Add(Lang.T("compile.norefs"));
                return result;
            }

            try
            {
                using (CSharpCodeProvider provider = new CSharpCodeProvider())
                {
                    CompilerParameters options = new CompilerParameters();
                    options.GenerateExecutable = false;
                    options.GenerateInMemory = false;
                    options.IncludeDebugInformation = false;
                    options.TreatWarningsAsErrors = false;
                    options.WarningLevel = 0;
                    options.OutputAssembly = result.DllPath;
                    options.CompilerOptions = "/target:library /optimize+ /nologo";
                    foreach (string reference in references)
                    {
                        options.ReferencedAssemblies.Add(reference);
                    }
                    CompilerResults compilerResults = provider.CompileAssemblyFromFile(options, result.SourcePath);
                    foreach (CompilerError error in compilerResults.Errors)
                    {
                        if (error.IsWarning)
                        {
                            continue;
                        }
                        string file = string.IsNullOrEmpty(error.FileName) ? className + ".cs" : Path.GetFileName(error.FileName);
                        result.Errors.Add(file + " (" + error.Line + "): " + error.ErrorText);
                    }
                    result.Success = compilerResults.Errors.HasErrors == false && File.Exists(result.DllPath);
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(ex.Message);
                result.Success = false;
            }
            return result;
        }

        private static List<string> CollectReferences(NovaProject project, CompileResult result)
        {
            List<string> references = new List<string>();
            string runtimeDir = RuntimeEnvironment.GetRuntimeDirectory();
            AddIfExists(references, Path.Combine(runtimeDir, "mscorlib.dll"));
            AddIfExists(references, Path.Combine(runtimeDir, "System.dll"));
            AddIfExists(references, Path.Combine(runtimeDir, "System.Core.dll"));

            string gamePath = Storage.Settings.GamePath;
            bool foundGame = false;
            if (!string.IsNullOrEmpty(gamePath) && Directory.Exists(gamePath))
            {
                try
                {
                    foreach (string file in Directory.GetFiles(gamePath, "*.dll"))
                    {
                        string name = Path.GetFileName(file).ToLowerInvariant();
                        if (name == "mscorlib.dll" || name.StartsWith("system.") || name == "system.dll" || name == "netstandard.dll" ||
                            name.StartsWith("microsoft.") || name.StartsWith("mono.") || name.Contains("nunit"))
                        {
                            continue;
                        }
                        AddIfExists(references, file);
                        if (name == "assembly-csharp.dll")
                        {
                            foundGame = true;
                        }
                    }
                }
                catch
                {
                }
            }

            foreach (string extra in Storage.Settings.ExtraReferences)
            {
                if (File.Exists(extra))
                {
                    AddIfExists(references, extra);
                }
            }

            result.ReferenceCount = references.Count;
            if (!foundGame)
            {
                return new List<string>();
            }
            return references;
        }

        private static void AddIfExists(List<string> list, string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return;
            }
            foreach (string existing in list)
            {
                if (string.Equals(existing, path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            list.Add(path);
        }
    }
}
