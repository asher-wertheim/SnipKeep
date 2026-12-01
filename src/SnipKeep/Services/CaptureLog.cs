using System;
using System.Globalization;
using System.IO;

namespace SnipKeep
{
    /// <summary>
    /// Optional diagnostics for the capture rule. Off unless the file %APPDATA%\SnipKeep\capture-log.txt exists.
    /// Each line records only the clipboard owner, the formats and the decision. Never any image or text content.
    /// </summary>
    internal static class CaptureLog
    {
        private static readonly string Path = System.IO.Path.Combine(SettingsStore.AppDataFolder, "capture-log.txt");

        public static void Write(string owner, string[] formats, ClipSource source, bool saved)
        {
            try
            {
                if (!File.Exists(Path)) return;
                var line = string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd HH:mm:ss}\towner={1}\tsource={2}\tsaved={3}\tformats={4}{5}",
                    DateTime.Now, owner ?? "(none)", source, saved, string.Join(",", formats ?? new string[0]), Environment.NewLine);
                File.AppendAllText(Path, line);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Diagnostics must never get in the way of saving.
            }
        }
    }
}
