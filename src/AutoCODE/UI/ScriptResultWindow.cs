using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoCODE.UI
{
    /// <summary>
    /// Shows what a script run from the gallery returned, or its error:
    /// AutoCODE's counterpart of the RevCode result TaskDialog. Long output
    /// scrolls instead of growing off screen, and can be copied.
    /// </summary>
    internal static class ScriptResultWindow
    {
        private static readonly Brush Base = Hex("#1E1E2E");
        private static readonly Brush Mantle = Hex("#181825");
        private static readonly Brush Crust = Hex("#11111B");
        private static readonly Brush Text = Hex("#CDD6F4");
        private static readonly Brush Subtext = Hex("#A6ADC8");
        private static readonly Brush Green = Hex("#A6E3A1");
        private static readonly Brush Red = Hex("#F38BA8");
        private static readonly Brush Surface = Hex("#313244");

        internal static void Show(string name, string result, bool ok)
        {
            var window = new Window
            {
                Title = "AutoCODE — " + name,
                Width = 560,
                Height = 380,
                MinWidth = 360,
                MinHeight = 220,
                Background = Base,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.CanResizeWithGrip,
            };

            var root = new DockPanel();

            var header = new Border { Background = Mantle, Padding = new Thickness(16, 12, 16, 12) };
            header.Child = new TextBlock
            {
                Text = (ok ? "✅ " : "❌ ") + name + (ok ? " ran" : " failed"),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = ok ? Green : Red,
            };
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            var footer = new Border { Background = Mantle, Padding = new Thickness(16, 8, 16, 8) };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var copy = MakeButton("Copy");
            copy.Click += (s, e) => { try { Clipboard.SetText(result ?? ""); } catch { } };
            var close = MakeButton("Close");
            close.IsDefault = true;
            close.IsCancel = true;
            close.Click += (s, e) => window.Close();
            buttons.Children.Add(copy);
            buttons.Children.Add(close);
            footer.Child = buttons;
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            root.Children.Add(new TextBox
            {
                Text = result ?? "",
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Crust,
                Foreground = Subtext,
                BorderThickness = new Thickness(0),
                FontFamily = new FontFamily("Cascadia Code,Consolas,Courier New"),
                FontSize = 12,
                Padding = new Thickness(12),
            });

            window.Content = root;
            AcApp.ShowModalWindow(AcApp.MainWindow.Handle, window, false);
        }

        private static Button MakeButton(string text) => new Button
        {
            Content = text,
            Margin = new Thickness(6, 0, 0, 0),
            Padding = new Thickness(14, 4, 14, 4),
            Background = Surface,
            Foreground = Text,
            BorderBrush = Hex("#45475A"),
        };

        private static Brush Hex(string hex)
        {
            var brush = (Brush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }
    }
}
