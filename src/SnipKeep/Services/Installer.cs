using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace SnipKeep
{
    internal sealed class InstallOptions
    {
        public string Folder { get; set; }
        public bool StartWithWindows { get; set; }
        public bool DesktopIcon { get; set; }
        public bool TrayIcon { get; set; }
    }

    /// <summary>
    /// SnipKeep installs itself: SnipKeep-Setup.exe is the app, and it copies itself to
    /// %LOCALAPPDATA%\Programs\SnipKeep. Per-user, so no admin rights. Uninstall works from
    /// Settings > Apps like any other program.
    /// </summary>
    internal static class Installer
    {
        public const string UninstallArg = "--uninstall";
        public const string QuietArg = "--quiet";
        public const string AfterInstallArg = "--after-install";

        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SnipKeep";

        // Left behind by the Inno Setup installer of version 1.
        private const string OldInnoKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6B0E3C8A-5F2D-4D7A-9E41-2C8B7A1D5F30}_is1";

        public static string InstallFolder
        {
            get
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(local, "Programs", "SnipKeep");
            }
        }

        public static string InstalledExe
        {
            get { return Path.Combine(InstallFolder, "SnipKeep.exe"); }
        }

        private static string StartMenuShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "SnipKeep.lnk"); }
        }

        private static string DesktopShortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SnipKeep.lnk"); }
        }

        /// <summary>True when this exe was started as the setup file (SnipKeep-Setup.exe, or with --setup).</summary>
        public static bool IsSetupFile(string exePath, string[] args)
        {
            if (Array.Exists(args, a => string.Equals(a, "--setup", StringComparison.OrdinalIgnoreCase))) return true;
            var name = Path.GetFileNameWithoutExtension(exePath) ?? "";
            return name.IndexOf("setup", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool IsInstalled
        {
            get { return File.Exists(InstalledExe); }
        }

        /// <summary>Copies SnipKeep into place and registers it. Throws on failure.</summary>
        public static void Install(InstallOptions options)
        {
            Program.QuitRunningCopy();

            var source = SnipKeepApp.ExePath;
            Directory.CreateDirectory(InstallFolder);
            CopyWithRetry(source, InstalledExe);
            WriteConfigFile();
            RemoveOldInstaller();

            // Settings: keep everything from an earlier install, apply the choices from setup.
            Directory.CreateDirectory(options.Folder);
            var store = SettingsStore.ForCurrentUser();
            var settings = store.Load();
            settings.Folder = options.Folder;
            settings.StartWithWindows = options.StartWithWindows;
            settings.TrayIcon = options.TrayIcon;
            store.Save(settings);

            StartupRegistry.Apply(options.StartWithWindows, InstalledExe);
            ShellLink.Create(StartMenuShortcut, InstalledExe, null, "Save Win+Shift+S screenshots to a folder");
            if (options.DesktopIcon) ShellLink.Create(DesktopShortcut, InstalledExe, null, "SnipKeep");
            else DeleteQuietly(DesktopShortcut);

            RegisterUninstall();
        }

        public static void Launch()
        {
            Process.Start(new ProcessStartInfo(InstalledExe, AfterInstallArg) { UseShellExecute = false, WorkingDirectory = InstallFolder });
        }

        /// <summary>Removes SnipKeep. Screenshots are never touched.</summary>
        public static void Uninstall(bool keepSettings)
        {
            Program.QuitRunningCopy();

            StartupRegistry.Apply(false, null);
            DeleteQuietly(StartMenuShortcut);
            DeleteQuietly(DesktopShortcut);
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            }
            catch (UnauthorizedAccessException)
            {
                // Nothing more we can do. The entry just stays in Settings > Apps.
            }

            if (!keepSettings)
            {
                try
                {
                    if (Directory.Exists(SettingsStore.AppDataFolder)) Directory.Delete(SettingsStore.AppDataFolder, true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Settings that cannot be deleted are harmless.
                }
            }

            // This exe is running from the folder it removes, so a short-lived helper deletes it after we exit.
            var folder = InstallFolder.Replace("\"", "");
            Process.Start(new ProcessStartInfo("cmd.exe",
                "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + folder + "\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
        }

        private static void RegisterUninstall()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                if (key == null) return;
                var exe = "\"" + InstalledExe + "\"";
                key.SetValue("DisplayName", "SnipKeep");
                key.SetValue("DisplayVersion", SnipKeepApp.Version);
                key.SetValue("Publisher", "Asher Wertheim");
                key.SetValue("DisplayIcon", InstalledExe);
                key.SetValue("InstallLocation", InstallFolder);
                key.SetValue("UninstallString", exe + " " + UninstallArg);
                key.SetValue("QuietUninstallString", exe + " " + UninstallArg + " " + QuietArg);
                key.SetValue("URLInfoAbout", "https://github.com/asher-wertheim/SnipKeep");
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                key.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void RemoveOldInstaller()
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(OldInnoKey, false);
            }
            catch (UnauthorizedAccessException)
            {
                // Not ours to fight over.
            }
            foreach (var name in new[] { "unins000.exe", "unins000.dat", "LICENSE" })
            {
                DeleteQuietly(Path.Combine(InstallFolder, name));
            }
        }

        private static void WriteConfigFile()
        {
            using (var stream = typeof(Installer).Assembly.GetManifestResourceStream("app.config"))
            {
                if (stream == null) return;
                using (var file = File.Create(InstalledExe + ".config")) stream.CopyTo(file);
            }
        }

        private static void CopyWithRetry(string from, string to)
        {
            if (string.Equals(Path.GetFullPath(from), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) return;

            // The old copy may need a moment to let go of its file after quitting.
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(from, to, true);
                    return;
                }
                catch (IOException) when (attempt < 10)
                {
                    Thread.Sleep(300);
                }
            }
        }

        private static void DeleteQuietly(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A leftover file is not worth failing over.
            }
        }
    }
}
