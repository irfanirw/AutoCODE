using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AutoCODE.UI
{
    /// <summary>
    /// View-model for a single script entry in the gallery list.
    /// </summary>
    internal sealed class ScriptItem
    {
        public string Name { get; set; } = string.Empty;
        public string Meta { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
    }

    public partial class ScriptsGalleryWindow : Window
    {
        private readonly ObservableCollection<ScriptItem> _allItems = new ObservableCollection<ScriptItem>();

        public ScriptsGalleryWindow()
        {
            InitializeComponent();
            LoadScripts();
        }

        // ── Script discovery ──────────────────────────────────────────────────

        private void LoadScripts()
        {
            _allItems.Clear();

            // The default folder is created on demand; a chosen folder that is
            // missing (e.g. an offline share) is reported, not re-created.
            if (App.IsDefaultScriptsFolder)
            {
                try { Directory.CreateDirectory(App.ScriptsFolder); } catch { }
            }
            else if (!Directory.Exists(App.ScriptsFolder))
            {
                SetStatus("The gallery folder can't be reached. Use Folder to choose another.");
            }

            foreach (var path in App.GetScripts())
            {
                var info = new FileInfo(path);
                _allItems.Add(new ScriptItem
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    Meta = $"Modified {info.LastWriteTime:dd MMM yyyy HH:mm}  ·  {info.Length / 1024.0:F1} KB",
                    FilePath = path
                });
            }

            ApplyFilter(SearchBox.Text);
            UpdateHeader();
        }

        private void ApplyFilter(string query)
        {
            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allItems
                : (IEnumerable<ScriptItem>)_allItems.Where(s =>
                    s.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

            ScriptsList.ItemsSource = filtered.ToList();
            EmptyState.Visibility = _allItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateHeader()
        {
            ScriptCountText.Text = _allItems.Count == 1 ? "1 script" : $"{_allItems.Count} scripts";
            FolderText.Text = App.IsDefaultScriptsFolder ? "Default folder" : App.ScriptsFolder;
            FolderText.ToolTip = App.ScriptsFolder;
            DefaultFolderItem.IsEnabled = !App.IsDefaultScriptsFolder;
        }

        // ── Button handlers ───────────────────────────────────────────────────

        private void NewScript_Click(object sender, RoutedEventArgs e)
        {
            // Close first: the editor palette can't take focus while this dialog is open.
            Close();
            App.NewScript();   // opens editor with blank template
        }

        private void FolderButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = FolderButton.ContextMenu;
            menu.PlacementTarget = FolderButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void ChooseFolder_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Choose the folder the AutoCODE gallery loads its scripts (.cs files) from.",
                ShowNewFolderButton = true,
                SelectedPath = Directory.Exists(App.ScriptsFolder) ? App.ScriptsFolder : App.DefaultScriptsFolder
            })
            {
                var owner = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (dialog.ShowDialog(new Win32Window(owner)) != System.Windows.Forms.DialogResult.OK) return;
                ChangeFolder(dialog.SelectedPath);
            }
        }

        private void DefaultFolder_Click(object sender, RoutedEventArgs e) => ChangeFolder(null);

        private void ChangeFolder(string folder)
        {
            try
            {
                if (folder == null) Directory.CreateDirectory(App.DefaultScriptsFolder);
                int count = App.SetScriptsFolder(folder);
                LoadScripts();
                SetStatus($"Gallery now loads from {App.ScriptsFolder} ({count} script{(count == 1 ? "" : "s")}).");
            }
            catch (Exception ex)
            {
                SetStatus($"Could not use that folder: {ex.Message}");
            }
        }

        private sealed class Win32Window : System.Windows.Forms.IWin32Window
        {
            public Win32Window(IntPtr handle) { Handle = handle; }
            public IntPtr Handle { get; }
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (App.IsDefaultScriptsFolder) Directory.CreateDirectory(App.ScriptsFolder);
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{App.ScriptsFolder}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                SetStatus($"Could not open folder: {ex.Message}");
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadScripts();
            SetStatus("Gallery refreshed.");
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter(SearchBox.Text);
        }

        /// <summary>The script picked with Run; it is run once the window has closed.</summary>
        public string ScriptToRun { get; private set; }

        private void RunScript_Click(object sender, RoutedEventArgs e)
        {
            var path = (sender as Button)?.Tag as string;
            if (path == null || !File.Exists(path))
            {
                SetStatus("Script file not found.");
                return;
            }

            // Close the dialog first so scripts that ask the user to pick
            // points or objects in the drawing work too.
            ScriptToRun = path;
            Close();
        }

        private void LoadScript_Click(object sender, RoutedEventArgs e)
        {
            var path = (sender as Button)?.Tag as string;
            if (path == null || !File.Exists(path))
            {
                SetStatus("Script file not found.");
                return;
            }

            string code;
            try { code = File.ReadAllText(path); }
            catch (Exception ex) { SetStatus($"Could not read file: {ex.Message}"); return; }

            Close();

            // Push code to editor and show the palette
            App.ShowEditor();
            App.RequestLoadScript(code);
        }

        private void DeleteScript_Click(object sender, RoutedEventArgs e)
        {
            var path = (sender as Button)?.Tag as string;
            if (path == null) return;

            var name = Path.GetFileNameWithoutExtension(path);
            var result = MessageBox.Show(
                this,
                $"Delete \"{name}\" from the gallery?\nThis cannot be undone.",
                "Delete Script",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                File.Delete(path);
                LoadScripts();
                SetStatus($"Deleted {name}.");
            }
            catch (Exception ex)
            {
                SetStatus($"Could not delete: {ex.Message}");
            }
        }

        // ── Status ─────────────────────────────────────────────────────

        private void SetStatus(string text)
        {
            StatusText.Text = text;
        }
    }
}
