using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.Windows;
using AutoCODE.Commands;
using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoCODE.Ribbon
{
    /// <summary>
    /// Builds the AutoCODE ribbon tab:
    ///   Code Editor panel             — AutoCODE (show/hide the editor palette)
    ///   AutoCODE Scripts Gallery panel — Scripts dropdown, New Script, Reload Scripts, Manage Gallery
    /// </summary>
    internal static class AutoCodeRibbon
    {
        internal const string TabId = "AUTOCODE_TAB";
        internal const string TabTitle = "AutoCODE";

        /// <summary>The ribbon dropdown that lists the gallery scripts.</summary>
        internal static RibbonCombo ScriptsCombo { get; private set; }

        private static bool _populating;

        // ── Life cycle ────────────────────────────────────────────────────────

        internal static void Initialize()
        {
            if (ComponentManager.Ribbon != null)
                CreateRibbon();
            else
                ComponentManager.ItemInitialized += OnItemInitialized;

            // A workspace switch or a CUI reload rebuilds the ribbon and drops
            // tabs added by code: add the tab again when that happens.
            AcApp.SystemVariableChanged += OnSystemVariableChanged;
        }

        private static void OnItemInitialized(object sender, RibbonItemEventArgs e)
        {
            if (ComponentManager.Ribbon == null) return;
            ComponentManager.ItemInitialized -= OnItemInitialized;
            CreateRibbon();
        }

        private static void OnSystemVariableChanged(object sender, Autodesk.AutoCAD.ApplicationServices.SystemVariableChangedEventArgs e)
        {
            if (!string.Equals(e.Name, "WSCURRENT", StringComparison.OrdinalIgnoreCase)) return;
            // Wait until AutoCAD has finished rebuilding the ribbon.
            AcApp.Idle += RecreateOnIdle;
        }

        private static void RecreateOnIdle(object sender, EventArgs e)
        {
            AcApp.Idle -= RecreateOnIdle;
            CreateRibbon();
        }

        // ── Tab and panels ────────────────────────────────────────────────────

        private static void CreateRibbon()
        {
            var ribbon = ComponentManager.Ribbon;
            if (ribbon == null || ribbon.FindTab(TabId) != null) return;

            try
            {
                var tab = new RibbonTab { Title = TabTitle, Id = TabId };
                ribbon.Tabs.Add(tab);

                tab.Panels.Add(CreateCodeEditorPanel());

                try
                {
                    tab.Panels.Add(CreateScriptsGalleryPanel());
                }
                catch (System.Exception ex)
                {
                    AcApp.ShowAlertDialog(
                        "AutoCODE – Gallery Setup Error\n\nThe Scripts Gallery panel could not be created.\n\n" +
                        ex.Message + "\n\nThe Code Editor is still available (command AUTOCODE).");
                }
            }
            catch (System.Exception ex)
            {
                App.WriteMessage("\nAutoCODE: the ribbon tab could not be created: " + ex.Message +
                                 "\nUse the commands AUTOCODE, AUTOCODENEW, AUTOCODERELOAD and AUTOCODEGALLERY.\n");
            }
        }

        private static RibbonPanel CreateCodeEditorPanel()
        {
            var source = new RibbonPanelSource { Title = "Code Editor", Id = "AUTOCODE_PANEL_EDITOR" };

            source.Items.Add(new RibbonButton
            {
                Id = "AUTOCODE_EDITOR",
                Text = "AutoCODE",
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Large,
                Orientation = Orientation.Vertical,
                LargeImage = App.LoadEmbeddedImage("codeeditor32.png"),
                Image = App.LoadEmbeddedImage("codeeditor16.png"),
                ToolTip = new RibbonToolTip
                {
                    Title = "AutoCODE",
                    Content = "Open C# code editor for AutoCAD API automation",
                    ExpandedContent = "Write and execute C# code directly against the AutoCAD API. " +
                                      "Ideal for quick scripts, testing API calls, and automation tasks.",
                    Command = "AUTOCODE",
                },
                CommandHandler = new RelayCommand(App.ToggleEditor),
            });

            return new RibbonPanel { Source = source };
        }

        private static RibbonPanel CreateScriptsGalleryPanel()
        {
            var source = new RibbonPanelSource { Title = "AutoCODE Scripts Gallery", Id = "AUTOCODE_PANEL_GALLERY" };

            // ── Dropdown list of saved scripts ──
            var combo = new RibbonCombo
            {
                Id = "AUTOCODE_SCRIPTS_COMBO",
                Width = 220,
                ShowText = false,
                ToolTip = "Select a saved script to load its code into the editor",
            };
            combo.CurrentChanged += OnScriptSelected;
            ScriptsCombo = combo;

            var comboRow = new RibbonRowPanel();
            comboRow.Items.Add(combo);
            source.Items.Add(comboRow);

            App.ReloadScripts();   // fills the dropdown and the slot commands

            // ── Three stacked action buttons ──
            var buttons = new RibbonRowPanel();
            buttons.Items.Add(SmallButton("AUTOCODE_NEW", "New Script", "newscript16.png",
                "Open the code editor with a blank script", "AUTOCODENEW", App.NewScript));
            buttons.Items.Add(new RibbonRowBreak());
            buttons.Items.Add(SmallButton("AUTOCODE_RELOAD", "Reload Scripts", "reloadscripts16.png",
                "Refresh the dropdown with the latest scripts from the scripts folder", "AUTOCODERELOAD",
                GalleryActions.ReloadAndReport));
            buttons.Items.Add(new RibbonRowBreak());
            buttons.Items.Add(SmallButton("AUTOCODE_MANAGE", "Manage Gallery", "managegallery16.png",
                "Open Scripts Gallery to run, load, or delete saved scripts", "AUTOCODEGALLERY",
                GalleryActions.ShowGallery));
            source.Items.Add(buttons);

            return new RibbonPanel { Source = source };
        }

        private static RibbonButton SmallButton(string id, string text, string icon, string tip, string command, Action action)
        {
            return new RibbonButton
            {
                Id = id,
                Text = text,
                ShowText = true,
                ShowImage = true,
                Size = RibbonItemSize.Standard,
                Orientation = Orientation.Horizontal,
                Image = App.LoadEmbeddedImage(icon),
                ToolTip = new RibbonToolTip { Title = text, Content = tip, Command = command },
                CommandHandler = new RelayCommand(action),
            };
        }

        // ── Scripts dropdown ──────────────────────────────────────────────────

        /// <summary>
        /// Fills (or refreshes) the dropdown from the given scripts. Unlike
        /// Revit, AutoCAD's ribbon can remove items, so deleted and renamed
        /// scripts disappear straight away.
        /// </summary>
        internal static void PopulateScriptsCombo(string[] scripts)
        {
            var combo = ScriptsCombo;
            if (combo == null) return;

            _populating = true;
            try
            {
                var currentPath = (combo.Current as RibbonItem)?.Tag as string;
                combo.Items.Clear();

                RibbonButton keep = null;
                foreach (var path in scripts)
                {
                    var item = new RibbonButton
                    {
                        Text = Path.GetFileNameWithoutExtension(path),
                        ShowText = true,
                        ShowImage = false,
                        Tag = path,
                    };
                    combo.Items.Add(item);
                    if (string.Equals(path, currentPath, StringComparison.OrdinalIgnoreCase)) keep = item;
                }

                combo.Current = keep;
            }
            finally
            {
                _populating = false;
            }
        }

        /// <summary>Fired when the user picks a script in the dropdown: load it into the editor.</summary>
        private static void OnScriptSelected(object sender, RibbonPropertyChangedEventArgs e)
        {
            if (_populating) return;
            if (!(e.NewValue is RibbonItem item) || !(item.Tag is string path)) return;

            if (!File.Exists(path))
            {
                AcApp.ShowAlertDialog("The script \"" + item.Text + "\" no longer exists.\n\nClick Reload Scripts to refresh the list.");
                return;
            }

            try { App.LoadScriptIntoEditor(path); }
            catch { /* silently ignore read errors */ }
        }
    }

    /// <summary>ICommand that runs an action when a ribbon button is clicked.</summary>
    internal sealed class RelayCommand : ICommand
    {
        private readonly Action _action;
        public RelayCommand(Action action) { _action = action; }

        public event EventHandler CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object parameter) => true;

        public void Execute(object parameter)
        {
            try { _action(); }
            catch (System.Exception ex) { AcApp.ShowAlertDialog("AutoCODE\n\n" + ex.Message); }
        }
    }
}
