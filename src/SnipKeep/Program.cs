using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace SnipKeep
{
    internal static class Program
    {
        /// <summary>Passed by the startup entry: start without showing a window.</summary>
        public const string BackgroundArg = "--background";

        /// <summary>Passed by the uninstaller: ask the running copy to quit.</summary>
        public const string QuitArg = "--quit";

        // Only one copy runs per user session. A second launch signals the first one and exits.
        public const string MutexName = "SnipKeep.Running";
        private const string ShowEventName = "SnipKeep.ShowWindow";
        private const string QuitEventName = "SnipKeep.Quit";

        [STAThread]
        private static int Main(string[] args)
        {
            var background = args.Contains(BackgroundArg, StringComparer.OrdinalIgnoreCase);
            var quit = args.Contains(QuitArg, StringComparer.OrdinalIgnoreCase);
            var afterInstall = args.Contains(Installer.AfterInstallArg, StringComparer.OrdinalIgnoreCase);

            // SnipKeep-Setup.exe is this same app. Setup and uninstall run without the single-instance lock.
            if (args.Contains(Installer.UninstallArg, StringComparer.OrdinalIgnoreCase))
            {
                if (args.Contains(Installer.QuietArg, StringComparer.OrdinalIgnoreCase))
                {
                    Installer.Uninstall(keepSettings: true);
                    return 0;
                }
                return RunWindow(() => new Views.UninstallWindow());
            }
            if (Installer.IsSetupFile(SnipKeepApp.ExePath, args)) return RunWindow(() => new Views.SetupWindow());

            bool firstInstance;
            using (var mutex = new Mutex(true, MutexName, out firstInstance))
            {
                if (!firstInstance)
                {
                    if (quit) QuitRunningCopy();
                    else Signal(ShowEventName, allowForeground: true);
                    return 0;
                }

                if (quit) return 0;

                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (var quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName))
                {
                    // WinForms pieces (tray menu, folder picker fallback) get the modern Windows look.
                    System.Windows.Forms.Application.EnableVisualStyles();

                    App app;
                    SnipKeepApp snipKeep;
                    try
                    {
                        app = new App();
                        CrashReport.Install(app);
                        snipKeep = new SnipKeepApp(app, background, afterInstall, showEvent, quitEvent);
                    }
                    catch (Exception ex)
                    {
                        // Startup runs before the message loop, so report it here.
                        CrashReport.Write(ex, "Startup");
                        System.Windows.MessageBox.Show(
                            "Oops, I couldn't start.\n\n" + ex.GetType().Name + ": " + ex.Message +
                            "\n\nDetails are saved in:\n" + CrashReport.LogPath,
                            "SnipKeep", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                        return 1;
                    }
                    app.Run();
                    GC.KeepAlive(snipKeep);
                }

                mutex.ReleaseMutex();
            }
            return 0;
        }

        private static void Signal(string name, bool allowForeground)
        {
            EventWaitHandle handle;
            if (!EventWaitHandle.TryOpenExisting(name, out handle)) return;
            using (handle)
            {
                // Let the running copy bring its window to the front.
                if (allowForeground) AllowSetForegroundWindow(ASFW_ANY);
                handle.Set();
            }
        }

        /// <summary>Asks a running SnipKeep to quit and waits until it has. Does nothing when none is running.</summary>
        public static void QuitRunningCopy()
        {
            Mutex mutex;
            if (!Mutex.TryOpenExisting(MutexName, out mutex)) return;
            using (mutex)
            {
                Signal(QuitEventName, allowForeground: false);
                try
                {
                    // The running copy owns the mutex. Getting it means that copy has exited.
                    if (mutex.WaitOne(TimeSpan.FromSeconds(10))) mutex.ReleaseMutex();
                }
                catch (AbandonedMutexException)
                {
                    // The other copy exited without releasing the mutex. That is fine here.
                }
            }
        }

        /// <summary>Runs a single window (setup or uninstall) and exits when it closes.</summary>
        private static int RunWindow(Func<System.Windows.Window> create)
        {
            try
            {
                var app = new App();
                CrashReport.Install(app);
                Theming.Initialize(Themes.System);
                var window = create();
                window.Closed += (s, e) => app.Shutdown();
                window.Show();
                return app.Run();
            }
            catch (Exception ex)
            {
                CrashReport.Write(ex, "Setup");
                System.Windows.MessageBox.Show(
                    "Oops, something went wrong.\n\n" + ex.GetType().Name + ": " + ex.Message +
                    "\n\nDetails are saved in:\n" + CrashReport.LogPath,
                    "SnipKeep", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return 1;
            }
        }

        private const int ASFW_ANY = -1;

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);
    }
}
