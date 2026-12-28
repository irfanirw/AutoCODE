using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using System.IO;
using System.Linq;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoCODE.Commands
{
    /// <summary>
    /// AutoCAD commands. Every ribbon button has a command, so AutoCODE can
    /// also be used from the command line, aliases, macros and tool palettes.
    /// </summary>
    public class AutoCodeCommands
    {
        /// <summary>AutoCODE button: show or hide the editor palette.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODE", "AUTOCODE", CommandFlags.Modal | CommandFlags.NoBlockEditor)]
        public void ShowEditor() => App.ToggleEditor();

        /// <summary>New Script: open the editor with the blank template.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODENEW", "AUTOCODENEW", CommandFlags.Modal)]
        public void NewScript() => App.NewScript();

        /// <summary>Reload Scripts: refresh the dropdown from the scripts folder.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODERELOAD", "AUTOCODERELOAD", CommandFlags.Modal)]
        public void ReloadScripts() => GalleryActions.ReloadAndReport();

        /// <summary>Manage Gallery: search, run, load and delete saved scripts.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODEGALLERY", "AUTOCODEGALLERY", CommandFlags.Modal)]
        public void ShowGallery() => GalleryActions.ShowGallery();

        /// <summary>Choose the folder the gallery loads scripts from, on the command line.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODEFOLDER", "AUTOCODEFOLDER", CommandFlags.Modal)]
        public void GalleryFolder()
        {
            var ed = AcApp.DocumentManager.MdiActiveDocument?.Editor;
            if (ed == null) return;

            ed.WriteMessage($"\nGallery folder: {App.ScriptsFolder}" + (App.IsDefaultScriptsFolder ? " (default)" : ""));
            var options = new PromptStringOptions("\nNew gallery folder path, or . for the default folder <keep current>: ")
            {
                AllowSpaces = true
            };
            var answer = ed.GetString(options);
            if (answer.Status != PromptStatus.OK || string.IsNullOrWhiteSpace(answer.StringResult)) return;

            var input = answer.StringResult.Trim().Trim('"');
            try
            {
                if (input == ".") Directory.CreateDirectory(App.DefaultScriptsFolder);
                int count = App.SetScriptsFolder(input == "." ? null : input);
                ed.WriteMessage($"\nGallery now loads from {App.ScriptsFolder}: {count} script(s).");
            }
            catch (System.Exception ex)
            {
                ed.WriteMessage($"\nCould not use that folder: {ex.Message}");
            }
        }

        /// <summary>Run a gallery script by name, without opening it.</summary>
        [CommandMethod("AUTOCODE", "AUTOCODERUN", "AUTOCODERUN", CommandFlags.Modal)]
        public void RunByName()
        {
            var ed = AcApp.DocumentManager.MdiActiveDocument?.Editor;
            if (ed == null) return;

            while (true)
            {
                var options = new PromptStringOptions("\nScript name to run (or ? to list): ") { AllowSpaces = true };
                var answer = ed.GetString(options);
                if (answer.Status != PromptStatus.OK || string.IsNullOrWhiteSpace(answer.StringResult)) return;

                if (answer.StringResult.Trim() == "?")
                {
                    var names = App.GetScripts().Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).ToArray();
                    ed.WriteMessage(names.Length == 0
                        ? "\nNo scripts in the gallery."
                        : "\nGallery scripts:\n  " + string.Join("\n  ", names));
                    continue;
                }

                var path = App.FindScript(answer.StringResult);
                if (path == null)
                {
                    ed.WriteMessage($"\nNo gallery script named \"{answer.StringResult.Trim()}\".");
                    continue;
                }

                GalleryActions.RunScriptFile(path);
                return;
            }
        }

        // ── Slot commands ─────────────────────────────────────────────────────
        // Run the 12 newest gallery scripts without a dialog; handy for
        // aliases (acad.pgp), toolbar buttons and macros. Reload Scripts
        // reassigns the slots.

        [CommandMethod("AUTOCODE", "AUTOCODESLOT00", CommandFlags.Modal)] public void Slot00() => GalleryActions.RunSlot(0);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT01", CommandFlags.Modal)] public void Slot01() => GalleryActions.RunSlot(1);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT02", CommandFlags.Modal)] public void Slot02() => GalleryActions.RunSlot(2);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT03", CommandFlags.Modal)] public void Slot03() => GalleryActions.RunSlot(3);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT04", CommandFlags.Modal)] public void Slot04() => GalleryActions.RunSlot(4);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT05", CommandFlags.Modal)] public void Slot05() => GalleryActions.RunSlot(5);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT06", CommandFlags.Modal)] public void Slot06() => GalleryActions.RunSlot(6);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT07", CommandFlags.Modal)] public void Slot07() => GalleryActions.RunSlot(7);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT08", CommandFlags.Modal)] public void Slot08() => GalleryActions.RunSlot(8);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT09", CommandFlags.Modal)] public void Slot09() => GalleryActions.RunSlot(9);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT10", CommandFlags.Modal)] public void Slot10() => GalleryActions.RunSlot(10);
        [CommandMethod("AUTOCODE", "AUTOCODESLOT11", CommandFlags.Modal)] public void Slot11() => GalleryActions.RunSlot(11);
    }
}
