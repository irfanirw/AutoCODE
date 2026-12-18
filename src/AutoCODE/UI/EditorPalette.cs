using Autodesk.AutoCAD.Windows;
using System;
using System.Drawing;
using System.IO;

namespace AutoCODE.UI
{
    /// <summary>
    /// The dockable AutoCODE editor palette: AutoCAD's counterpart of the
    /// RevCode dockable pane. It is created the first time it is shown, so
    /// AvalonEdit is only loaded when the editor is actually used.
    /// AutoCAD remembers where it was docked, its size and visibility.
    /// </summary>
    internal static class EditorPalette
    {
        private static readonly Guid PaletteId = new Guid("6A1F3C2E-8D4B-4E7A-9C15-AC0DE2024001");
        private static PaletteSet _paletteSet;

        /// <summary>Marks that AutoCAD has shown the palette before and remembers its place.</summary>
        private static string FirstRunMarker =>
            Path.Combine(Path.GetDirectoryName(App.ScriptsFolder), "palette.docked");

        private static PaletteSet Ensure()
        {
            if (_paletteSet != null) return _paletteSet;

            var ps = new PaletteSet("AutoCODE - C# Editor", PaletteId)
            {
                Style = PaletteSetStyles.ShowCloseButton
                      | PaletteSetStyles.ShowAutoHideButton
                      | PaletteSetStyles.ShowPropertiesMenu
                      | PaletteSetStyles.Snappable,
                MinimumSize = new Size(380, 420),
                DockEnabled = DockSides.Left | DockSides.Right,
                KeepFocus = true,
            };
            ps.AddVisual("Editor", new CodeEditorControl());
            _paletteSet = ps;

            // The first time ever: dock on the right, next to the Properties palette.
            if (!File.Exists(FirstRunMarker))
            {
                try
                {
                    ps.Size = new Size(560, 760);
                    ps.Visible = true;
                    ps.Dock = DockSides.Right;
                    Directory.CreateDirectory(Path.GetDirectoryName(FirstRunMarker));
                    File.WriteAllText(FirstRunMarker, DateTime.Now.ToString("o"));
                }
                catch { /* docking is cosmetic */ }
            }

            return ps;
        }

        /// <summary>Show the palette if hidden, hide it if shown (AutoCODE button).</summary>
        internal static void Toggle()
        {
            bool created = _paletteSet == null;
            var ps = Ensure();
            ps.Visible = created || !ps.Visible;
            if (ps.Visible) ps.KeepFocus = true;
        }

        /// <summary>Make sure the palette is visible.</summary>
        internal static void Show()
        {
            var ps = Ensure();
            if (!ps.Visible) ps.Visible = true;
        }
    }
}
