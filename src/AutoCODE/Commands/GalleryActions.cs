using AutoCODE.Core;
using AutoCODE.UI;
using System;
using System.IO;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoCODE.Commands
{
    /// <summary>Actions shared by the ribbon buttons and the AUTOCODE* commands.</summary>
    internal static class GalleryActions
    {
        /// <summary>Reload Scripts: re-read the scripts folder and say how many scripts there are.</summary>
        internal static void ReloadAndReport()
        {
            int count = App.ReloadScripts();
            AcApp.ShowAlertDialog(
                "AutoCODE — Scripts Gallery\n\n" +
                (count == 0
                    ? "No scripts found in the scripts folder.\n\nUse '⭐ Gallery' in the code editor to save a script."
                    : $"{count} script{(count == 1 ? "" : "s")} loaded."));
        }

        /// <summary>
        /// Manage Gallery: show the gallery as a dialog. Run picked in the gallery
        /// closes it first, then runs the script here, so scripts that ask the user
        /// to pick points or objects in the drawing work too.
        /// </summary>
        internal static void ShowGallery()
        {
            var window = new ScriptsGalleryWindow();
            AcApp.ShowModalWindow(AcApp.MainWindow.Handle, window, false);

            // Scripts may have been deleted in the gallery: keep the dropdown in step.
            App.ReloadScripts();

            if (window.ScriptToRun is string path)
                RunScriptFile(path);
        }

        /// <summary>Run a gallery script without opening it in the editor; show what it returned.</summary>
        internal static void RunScriptFile(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            string code;
            try { code = File.ReadAllText(path); }
            catch (Exception ex)
            {
                ScriptResultWindow.Show(name, "Could not read the script file: " + ex.Message, false);
                return;
            }

            App.ExecutionHandler.Run(code, (result, ok) =>
            {
                App.WriteMessage($"\nAutoCODE — {name}: {(ok ? "ran" : "failed")}\n{result}\n");
                ScriptResultWindow.Show(name, result, ok);
            });
        }

        /// <summary>Run the script in a slot (AUTOCODESLOT00–11): newest gallery scripts first.</summary>
        internal static void RunSlot(int slot)
        {
            if (App.ScriptSlots[slot] == null) App.ReloadScripts();
            var path = App.ScriptSlots[slot];
            if (path == null || !File.Exists(path))
            {
                App.WriteMessage($"\nAutoCODE: no script in slot {slot:00}. Run AUTOCODERELOAD to refresh the slots.\n");
                return;
            }
            RunScriptFile(path);
        }
    }
}
