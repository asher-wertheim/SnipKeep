using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace SnipKeep
{
    /// <summary>Opens folders, files and links with the user's default programs.</summary>
    internal static class Shell
    {
        public static void Open(string target)
        {
            Start(target, null);
        }

        public static void OpenFolder(string folder)
        {
            if (Directory.Exists(folder)) Start("explorer.exe", Quote(folder));
        }

        /// <summary>Opens File Explorer with the file selected.</summary>
        public static void Reveal(string file)
        {
            if (File.Exists(file)) Start("explorer.exe", "/select," + Quote(file));
        }

        private static void Start(string file, string arguments)
        {
            try
            {
                Process.Start(new ProcessStartInfo(file, arguments ?? "") { UseShellExecute = true });
            }
            catch (Win32Exception)
            {
                // Nothing useful to do if Explorer or the browser cannot start.
            }
        }

        private static string Quote(string path)
        {
            return "\"" + path + "\"";
        }
    }
}
