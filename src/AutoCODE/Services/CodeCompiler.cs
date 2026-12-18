using Autodesk.AutoCAD.ApplicationServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AutoCODE.Services
{
    /// <summary>
    /// Compiles a script with Roslyn into an in-memory assembly and runs its
    /// entry point against the active AutoCAD document.
    /// </summary>
    public class CodeCompiler
    {
        private static readonly string[] DefaultUsings =
        {
            "using Autodesk.AutoCAD.ApplicationServices;",
            "using Autodesk.AutoCAD.DatabaseServices;",
            "using Autodesk.AutoCAD.EditorInput;",
            "using Autodesk.AutoCAD.Geometry;",
            "using Autodesk.AutoCAD.Colors;",
            "using System;",
            "using System.Linq;",
            "using System.Collections.Generic;",
            "using System.Text;",
        };

        public string CompileAndExecute(string code, Document doc)
        {
            if (doc == null)
                throw new InvalidOperationException("No drawing is open. Open or create a drawing, then run the script again.");

            string fullCode = WrapCode(code);

            var syntaxTree = CSharpSyntaxTree.ParseText(fullCode,
                new CSharpParseOptions(LanguageVersion.Latest));

            var compilation = CSharpCompilation.Create(
                "AutoCODE_Dynamic_" + Guid.NewGuid().ToString("N"),
                new[] { syntaxTree },
                GetMetadataReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                    .WithOptimizationLevel(OptimizationLevel.Release)
                    .WithPlatform(Platform.AnyCpu)
                    .WithAllowUnsafe(true));

            byte[] image;
            using (var ms = new MemoryStream())
            {
                var emitResult = compilation.Emit(ms);
                if (!emitResult.Success)
                {
                    var errors = emitResult.Diagnostics
                        .Where(d => d.Severity == DiagnosticSeverity.Error)
                        .Select(d => d.ToString());
                    throw new InvalidOperationException(
                        "Compilation failed:\n" + string.Join("\n", errors));
                }
                image = ms.ToArray();
            }

            // .NET Framework cannot unload a single assembly, so each run's
            // (small) assembly stays loaded until AutoCAD closes.
            var assembly = Assembly.Load(image);
            var exported = assembly.GetExportedTypes();

            // Strategy 1: GeneratedCommand.Execute(Document) — static method
            var genType = assembly.GetType("GeneratedCommand");
            var method = genType?.GetMethod("Execute", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(Document) }, null);
            if (method != null)
                return InvokeMethod(method, doc);

            // Strategy 2: any public class with a public static Execute(Document) method
            foreach (var type in exported)
            {
                method = type.GetMethod("Execute", BindingFlags.Public | BindingFlags.Static, null,
                    new[] { typeof(Document) }, null);
                if (method != null)
                    return InvokeMethod(method, doc);
            }

            // Strategy 3: any public class with a public static Run(Document) method
            foreach (var type in exported)
            {
                method = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null,
                    new[] { typeof(Document) }, null);
                if (method != null)
                    return InvokeMethod(method, doc);
            }

            // A [CommandMethod] class can't be registered from a script: say how to rewrite it.
            var commandMethod = exported
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
                .FirstOrDefault(m => m.GetCustomAttributes(false)
                    .Any(a => a.GetType().FullName == "Autodesk.AutoCAD.Runtime.CommandMethodAttribute"));
            if (commandMethod != null)
            {
                throw new InvalidOperationException(
                    $"Found [CommandMethod] method '{commandMethod.DeclaringType?.Name}.{commandMethod.Name}', " +
                    "but AutoCODE cannot register AutoCAD commands from a script.\n\n" +
                    "Please refactor your code to use this pattern instead:\n\n" +
                    "public static class GeneratedCommand\n" +
                    "{\n" +
                    "    public static string Execute(Document doc)\n" +
                    "    {\n" +
                    "        Database db = doc.Database;\n" +
                    "        Editor ed = doc.Editor;\n" +
                    "        // your code here\n" +
                    "        return \"result\";\n" +
                    "    }\n" +
                    "}");
            }

            throw new InvalidOperationException(
                "No executable entry point found. Code must contain a class with:\n" +
                "  • public static string Execute(Document doc)\n\n" +
                "Example:\n" +
                "public static class GeneratedCommand\n" +
                "{\n" +
                "    public static string Execute(Document doc) { ... }\n" +
                "}");
        }

        private static string InvokeMethod(MethodInfo method, Document doc)
        {
            try
            {
                var result = method.Invoke(null, new object[] { doc });
                return result?.ToString() ?? "Command executed successfully (no output).";
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                var inner = ex.InnerException;
                var acadStatus = inner is Autodesk.AutoCAD.Runtime.Exception acEx ? $" [{acEx.ErrorStatus}]" : "";
                throw new InvalidOperationException(
                    $"Runtime error: {inner.GetType().Name}{acadStatus}: {inner.Message}\n{inner.StackTrace}");
            }
        }

        /// <summary>
        /// Adds the default using lines when the code has none of its own. Code
        /// that lists its own using lines (even after a comment) is left as it is.
        /// A #line directive keeps error line numbers matching the editor.
        /// </summary>
        private static string WrapCode(string code)
        {
            var root = CSharpSyntaxTree.ParseText(code).GetCompilationUnitRoot();
            if (root.Usings.Count > 0)
                return code;

            return string.Join("\n", DefaultUsings) + "\n#line 1\n" + code;
        }

        // ── References ────────────────────────────────────────────────────────

        /// <summary>.NET Framework libraries every script can use.</summary>
        private static readonly string[] FrameworkAssemblies =
        {
            "mscorlib.dll",
            "System.dll",
            "System.Core.dll",
            "System.Data.dll",
            "System.Drawing.dll",
            "System.Numerics.dll",
            "System.Xml.dll",
            "System.Xml.Linq.dll",
            "System.Windows.Forms.dll",
            "Microsoft.CSharp.dll",
            @"WPF\WindowsBase.dll",
            @"WPF\PresentationCore.dll",
            @"WPF\PresentationFramework.dll",
            "System.Xaml.dll",
            @"Facades\netstandard.dll",
            @"Facades\System.Runtime.dll",
        };

        private static readonly Dictionary<string, MetadataReference> ReferenceCache =
            new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);

        private static List<MetadataReference> GetMetadataReferences()
        {
            // One reference per simple name: two versions of an assembly would
            // make Roslyn fail with CS1704, so keep the highest loaded version.
            var byName = new Dictionary<string, (Version Version, string Path)>(StringComparer.OrdinalIgnoreCase);

            void Consider(string path)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
                AssemblyName name;
                try { name = AssemblyName.GetAssemblyName(path); }
                catch { return; }   // native DLL, not .NET
                if (byName.TryGetValue(name.Name, out var existing) && existing.Version >= name.Version) return;
                byName[name.Name] = (name.Version, path);
            }

            // 1) .NET Framework 4.8 libraries
            string runtimeDir = RuntimeEnvironment.GetRuntimeDirectory();
            foreach (var file in FrameworkAssemblies)
                Consider(Path.Combine(runtimeDir, file));

            // 2) Everything AutoCAD has loaded: the AutoCAD API (AcCoreMgd,
            //    AcDbMgd, AcMgd, AdWindows, ...) and other plug-ins' assemblies.
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic) continue;
                string location;
                try { location = assembly.Location; }
                catch { continue; }
                Consider(location);
            }

            var references = new List<MetadataReference>();
            lock (ReferenceCache)
            {
                foreach (var entry in byName.Values)
                {
                    if (!ReferenceCache.TryGetValue(entry.Path, out var reference))
                    {
                        try { reference = MetadataReference.CreateFromFile(entry.Path); }
                        catch { continue; }   // skip assemblies that can't be read
                        ReferenceCache[entry.Path] = reference;
                    }
                    references.Add(reference);
                }
            }
            return references;
        }
    }
}
