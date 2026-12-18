using Autodesk.AutoCAD.ApplicationServices;
using System;
using System.IO;
using System.Threading.Tasks;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoCODE.Core
{
    /// <summary>
    /// Runs editor code safely inside AutoCAD. This is AutoCODE's counterpart of
    /// Revit's ExternalEvent: a palette lives in the application context, so the
    /// code is handed to AutoCAD's command context, where it can use the
    /// drawing, start transactions and prompt the user (GetPoint, GetSelection, ...).
    /// </summary>
    public class CodeExecutionHandler
    {
        private bool _busy;

        /// <summary>True while a script is running; Run does nothing meanwhile.</summary>
        public bool IsBusy => _busy;

        /// <summary>
        /// Run from a modeless window (the editor palette or a ribbon control).
        /// The callback is called once, on AutoCAD's main thread.
        /// </summary>
        public async void Run(string code, Action<string, bool> callback)
        {
            if (_busy) return;

            var docs = AcApp.DocumentManager;
            if (docs.MdiActiveDocument == null)
            {
                callback("Error: No drawing is open. Open or create a drawing, then run the script again.", false);
                return;
            }

            _busy = true;
            bool reported = false;
            void Report(string text, bool ok)
            {
                if (reported) return;
                reported = true;
                callback(text, ok);
            }

            try
            {
                // Hand the keyboard to the drawing so prompts in the script work.
                try { Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView(); } catch { }

                if (docs.IsApplicationContext)
                {
                    await docs.ExecuteInCommandContextAsync(_ =>
                    {
                        var (result, ok) = ExecuteNow(code, docs.MdiActiveDocument);
                        Report(result, ok);
                        return Task.CompletedTask;
                    }, null);
                }
                else
                {
                    // Already in a command (e.g. called from AUTOCODEGALLERY).
                    var (result, ok) = ExecuteNow(code, docs.MdiActiveDocument);
                    Report(result, ok);
                }
            }
            catch (Exception ex)
            {
                Report("Error: AutoCAD could not start the script: " + ex.Message +
                       "\nFinish or cancel the active command (Esc), then run again.", false);
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary>
        /// Compile and run now, in the current (command) context. Text written
        /// with Console.Write / Console.WriteLine is returned before the result.
        /// </summary>
        public static (string Result, bool Success) ExecuteNow(string code, Document doc)
        {
            var console = new StringWriter();
            var previousOut = Console.Out;
            Console.SetOut(console);
            try
            {
                string result;
                using (doc?.LockDocument())
                {
                    result = new Services.CodeCompiler().CompileAndExecute(code, doc);
                }
                return (Combine(console.ToString(), result), true);
            }
            catch (Exception ex)
            {
                return (Combine(console.ToString(), "Error: " + ex.Message), false);
            }
            finally
            {
                Console.SetOut(previousOut);
            }
        }

        private static string Combine(string consoleText, string result)
        {
            consoleText = consoleText.TrimEnd();
            return consoleText.Length == 0 ? result : consoleText + "\n" + result;
        }
    }
}
