using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace SnipKeep
{
    /// <summary>Switches between the light and dark color themes, and keeps window title bars in step.</summary>
    internal static class Theming
    {
        private static string _setting = Themes.System;

        public static bool IsDark { get; private set; }

        public static void Initialize(string setting)
        {
            SystemEvents.UserPreferenceChanged += (s, e) =>
            {
                if (e.Category == UserPreferenceCategory.General && _setting == Themes.System)
                {
                    Application.Current.Dispatcher.BeginInvoke(new Action(() => Apply(_setting)));
                }
            };
            Apply(setting);
        }

        public static void Apply(string setting)
        {
            _setting = setting;
            var dark = setting == Themes.Dark || (setting == Themes.System && SystemPrefersDark());
            IsDark = dark;

            var dictionaries = Application.Current.Resources.MergedDictionaries;
            var source = new Uri(dark ? "/SnipKeep;component/Themes/Dark.xaml" : "/SnipKeep;component/Themes/Light.xaml", UriKind.Relative);
            if (dictionaries.Count > 0 && dictionaries[0].Source == source) return;
            dictionaries[0] = new ResourceDictionary { Source = source };

            foreach (Window window in Application.Current.Windows) ApplyTitleBar(window);
        }

        private static bool SystemPrefersDark()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 0;
                }
            }
            catch (System.Security.SecurityException)
            {
                return false;
            }
        }

        /// <summary>Makes the window's title bar dark or light to match the theme (Windows 10 2004 and later).</summary>
        public static void ApplyTitleBar(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                window.SourceInitialized -= OnSourceInitialized;
                window.SourceInitialized += OnSourceInitialized;
                return;
            }

            var on = IsDark ? 1 : 0;
            // Attribute 20 on current builds, 19 on early Windows 10 builds. Errors are ignored on older systems.
            if (DwmSetWindowAttribute(handle, 20, ref on, sizeof(int)) != 0) DwmSetWindowAttribute(handle, 19, ref on, sizeof(int));
        }

        private static void OnSourceInitialized(object sender, EventArgs e)
        {
            ApplyTitleBar((Window)sender);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}
