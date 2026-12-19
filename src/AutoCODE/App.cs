using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AutoCODE.Core;
using AutoCODE.Ribbon;
using AutoCODE.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(AutoCODE.App))]
[assembly: CommandClass(typeof(AutoCODE.Commands.AutoCodeCommands))]

namespace AutoCODE
{
    /// <summary>
    /// AutoCODE entry point: loaded by AutoCAD 2024 through the
    /// AutoCODE.bundle (PackageContents.xml, LoadOnAutoCADStartup).
    /// </summary>
    public class App : IExtensionApplication
    {
        /// <summary>Folder where gallery scripts (.cs files) are stored.</summary>
        internal static string ScriptsFolder { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                         "AutoCODE", "Scripts");

        /// <summary>Folder that holds AutoCODE.dll (the bundle's Contents folder).</summary>
        internal static string AssemblyFolder { get; } =
            Path.GetDirectoryName(typeof(App).Assembly.Location);

        /// <summary>Raised when the gallery requests a script to be loaded into the editor.</summary>
        internal static event Action<string> ScriptLoadRequested;

        /// <summary>A script asked for before the editor existed; the editor takes it when it opens.</summary>
        private static string _pendingScript;

        // ── Assembly resolution ───────────────────────────────────────────────

        private static bool _resolverRegistered;

        /// <summary>
        /// Runs when AutoCODE.dll is loaded, before AutoCAD looks at any of its
        /// types, so that Roslyn, AvalonEdit and their System.* dependencies are
        /// always resolved from libs/ (or reused if already loaded).
        /// </summary>
        [ModuleInitializer]
        internal static void RegisterResolver()
        {
            if (_resolverRegistered) return;
            _resolverRegistered = true;
            AppDomain.CurrentDomain.AssemblyResolve += ResolveLibAssembly;
        }

        static App() => RegisterResolver();

        private static Assembly ResolveLibAssembly(object sender, ResolveEventArgs args)
        {
            AssemblyName requested;
            try { requested = new AssemblyName(args.Name); }
            catch { return null; }

            var name = requested.Name;
            if (string.IsNullOrEmpty(name) || name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
                return null;

            var libPath = Path.Combine(AssemblyFolder, "libs", name + ".dll");
            if (!File.Exists(libPath))
                return null;   // not one of ours: let AutoCAD / other plug-ins resolve it

            // Prefer a copy already loaded in AutoCAD (e.g. by Civil 3D or another
            // plug-in), as long as it is at least the version that was asked for.
            var loaded = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic)
                .Select(a => new { Assembly = a, Name = SafeName(a) })
                .Where(a => a.Name != null && string.Equals(a.Name.Name, name, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.Name.Version)
                .FirstOrDefault();
            if (loaded != null && (requested.Version == null || loaded.Name.Version >= requested.Version))
                return loaded.Assembly;

            try { return Assembly.LoadFrom(libPath); }
            catch { return loaded?.Assembly; }
        }

        private static AssemblyName SafeName(Assembly a)
        {
            try { return a.GetName(); } catch { return null; }
        }

        // ── Startup / shutdown ────────────────────────────────────────────────

        internal static CodeExecutionHandler ExecutionHandler { get; private set; }

        // AutoCAD can load AutoCODE twice: through the Autoloader bundle and
        // through the registry startup entry the installer writes. The DLL is
        // loaded only once per session, but Initialize can be called again.
        private static bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            ExecutionHandler = new CodeExecutionHandler();

            EnsureDefaultScripts();

            // The ribbon is created once AutoCAD's ribbon exists, and again
            // whenever a workspace switch or CUI reload drops the tab.
            AutoCodeRibbon.Initialize();

            WriteMessage("\nAutoCODE loaded. Type AUTOCODE or use the AutoCODE ribbon tab.\n");
        }

        public void Terminate()
        {
            // AutoCAD is closing; nothing must throw here.
            // AutoCAD saves the palette state itself; nothing to clean up.
        }

        internal static void WriteMessage(string text)
        {
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(text); }
            catch { /* no document, or AutoCAD busy */ }
        }

        // ── Editor ────────────────────────────────────────────────────────────

        /// <summary>
        /// Load script content into the code editor. If the editor hasn't been
        /// opened yet this session, the script waits until it is.
        /// </summary>
        internal static void RequestLoadScript(string code)
        {
            var handlers = ScriptLoadRequested;
            if (handlers == null) _pendingScript = code;
            else handlers(code);
        }

        /// <summary>The script waiting for the editor, if any; cleared once taken.</summary>
        internal static string TakePendingScript()
        {
            var code = _pendingScript;
            _pendingScript = null;
            return code;
        }

        /// <summary>Show or hide the editor palette (the AutoCODE button).</summary>
        internal static void ToggleEditor() => EditorPalette.Toggle();

        /// <summary>Make sure the editor palette is visible.</summary>
        internal static void ShowEditor() => EditorPalette.Show();

        /// <summary>Open the editor with the blank template (New Script).</summary>
        internal static void NewScript()
        {
            ShowEditor();
            RequestLoadScript(string.Empty);
        }

        /// <summary>Load a gallery script into the editor and show it.</summary>
        internal static void LoadScriptIntoEditor(string path)
        {
            if (path == null || !File.Exists(path)) return;
            var code = File.ReadAllText(path);
            ShowEditor();
            RequestLoadScript(code);
        }

        // ── Scripts gallery ───────────────────────────────────────────────────

        /// <summary>Gallery scripts, newest first.</summary>
        internal static string[] GetScripts()
        {
            if (!Directory.Exists(ScriptsFolder)) return Array.Empty<string>();
            return Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.TopDirectoryOnly)
                            .OrderByDescending(File.GetLastWriteTime)
                            .ToArray();
        }

        /// <summary>Stores the script file paths assigned to the slot commands (AUTOCODESLOT00–11).</summary>
        internal static readonly string[] ScriptSlots = new string[12];

        /// <summary>
        /// Re-reads the scripts folder: refreshes the ribbon dropdown, the slot
        /// commands and an open gallery. Returns how many scripts there are.
        /// </summary>
        internal static int ReloadScripts()
        {
            var scripts = GetScripts();
            for (int i = 0; i < ScriptSlots.Length; i++)
                ScriptSlots[i] = i < scripts.Length ? scripts[i] : null;

            AutoCodeRibbon.PopulateScriptsCombo(scripts);
            return scripts.Length;
        }

        /// <summary>Gallery script whose file name (without .cs) matches, ignoring case.</summary>
        internal static string FindScript(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            name = name.Trim().Trim('"');
            if (name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 3);
            return GetScripts().FirstOrDefault(p =>
                string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.OrdinalIgnoreCase));
        }

        // ── Default (sample) scripts ──────────────────────────────────────────

        private static void EnsureDefaultScripts()
        {
            try { Directory.CreateDirectory(ScriptsFolder); }
            catch { return; }

            string defaultScriptsDir = Path.Combine(AssemblyFolder, "DefaultScripts");
            if (!Directory.Exists(defaultScriptsDir)) return;

            foreach (var file in Directory.GetFiles(defaultScriptsDir, "*.cs", SearchOption.TopDirectoryOnly))
            {
                string name = Path.GetFileName(file);
                string target = Path.Combine(ScriptsFolder, name);
                try
                {
                    if (!File.Exists(target))
                        File.Copy(file, target);
                    else if (OutdatedDefaultScripts.TryGetValue(name, out var oldHash) && ContentHash(target) == oldHash)
                        File.Copy(file, target, overwrite: true);   // an untouched copy of an old sample: update it
                }
                catch
                {
                    // A script that can't be copied must not stop AutoCAD from starting.
                }
            }
        }

        /// <summary>
        /// Sample scripts that were fixed after they first shipped, with the content
        /// hash of the old version. A user's copy is replaced only while it is still
        /// exactly that old version, so scripts the user has edited are never touched.
        /// </summary>
        private static readonly Dictionary<string, string> OutdatedDefaultScripts =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // ["01_Selection_GetSelectedEntities.cs"] = "<sha256 of the old version>",
            };

        /// <summary>SHA-256 of a text file, ignoring line endings and a byte-order mark.</summary>
        private static string ContentHash(string path)
        {
            var bytes = File.ReadAllBytes(path);
            int start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            var text = bytes.Skip(start).Where(b => b != (byte)'\r').ToArray();
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return string.Concat(sha.ComputeHash(text).Select(b => b.ToString("x2")));
        }

        // ── Icons ─────────────────────────────────────────────────────────────

        internal static BitmapImage LoadEmbeddedImage(string fileName)
        {
            try
            {
                var assembly = typeof(App).Assembly;
                using (var stream = assembly.GetManifestResourceStream("AutoCODE.Resources." + fileName))
                {
                    if (stream == null) return null;
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.StreamSource = stream;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    return bitmap;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>.NET Framework 4.8 lacks this attribute; the C# compiler only needs it to exist.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    internal sealed class ModuleInitializerAttribute : Attribute { }
}
