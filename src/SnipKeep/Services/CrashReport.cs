using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace SnipKeep
{
    /// <summary>
    /// Catches crashes, writes them to %APPDATA%\SnipKeep\crash.log and tells the user,
    /// instead of SnipKeep closing without a word.
    /// </summary>
    internal static class CrashReport
    {
        public static string LogPath
        {
            get { return Path.Combine(SettingsStore.AppDataFolder, "crash.log"); }
        }

        public static void Install(Application app)
        {
            app.DispatcherUnhandledException += OnDispatcherException;
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Write(e.ExceptionObject as Exception, "AppDomain");
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Write(e.Exception, "Task");
                e.SetObserved();
            };
        }

        private static void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Write(e.Exception, "UI");
            MessageBox.Show(
                "Oops, I tripped over something and have to close.\n\n" +
                e.Exception.GetType().Name + ": " + e.Exception.Message + "\n\n" +
                "Details are saved in:\n" + LogPath,
                "SnipKeep", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
            Environment.Exit(1);
        }

        public static void Write(Exception ex, string where)
        {
            if (ex == null) return;
            try
            {
                Directory.CreateDirectory(SettingsStore.AppDataFolder);
                var text = new StringBuilder()
                    .AppendLine("----")
                    .AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  SnipKeep " + SnipKeepApp.Version + "  (" + where + ")")
                    .AppendLine(Environment.OSVersion.VersionString)
                    .AppendLine(ex.ToString())
                    .ToString();
                File.AppendAllText(LogPath, text);
            }
            catch (Exception)
            {
                // Writing the crash report must never cause a second crash.
            }
        }
    }
}
