using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SnipKeep.Views
{
    /// <summary>
    /// Base for every SnipKeep window: rounded corners, a soft shadow and our own title bar
    /// (see the Window.SnipKeep style in Themes/Controls.xaml). Windows 10 has no rounded windows of its own.
    /// </summary>
    public class SnipKeepWindow : Window
    {
        /// <summary>False for small dialogs that should not be minimized on their own.</summary>
        public bool ShowMinimize { get; set; } = true;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            var titleBar = GetTemplateChild("PART_TitleBar") as UIElement;
            if (titleBar != null)
            {
                titleBar.MouseLeftButtonDown += (s, e) =>
                {
                    if (e.ButtonState == MouseButtonState.Pressed) DragMove();
                };
            }

            var minimize = GetTemplateChild("PART_Minimize") as Button;
            if (minimize != null)
            {
                minimize.Visibility = ShowMinimize ? Visibility.Visible : Visibility.Collapsed;
                minimize.Click += (s, e) => WindowState = WindowState.Minimized;
            }

            var close = GetTemplateChild("PART_Close") as Button;
            if (close != null) close.Click += (s, e) => Close();
        }
    }
}
