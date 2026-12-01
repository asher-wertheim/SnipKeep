using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SnipKeep
{
    /// <summary>Tells whether a folder is synced to the cloud, so screenshots would leave the PC.</summary>
    internal static class CloudGuard
    {
        /// <summary>Returns the name of the sync service, for example "OneDrive", or null for a local folder.</summary>
        public static string SyncedBy(string folder, IEnumerable<KeyValuePair<string, string>> syncRoots)
        {
            if (string.IsNullOrWhiteSpace(folder)) return null;
            var full = Normalize(folder);
            foreach (var root in syncRoots)
            {
                if (string.IsNullOrWhiteSpace(root.Value)) continue;
                var r = Normalize(root.Value);
                if (full.Equals(r, StringComparison.OrdinalIgnoreCase) ||
                    full.StartsWith(r + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    return root.Key;
                }
            }
            return null;
        }

        /// <summary>Known sync folders on this PC: OneDrive from its environment variables, Google Drive from its usual paths.</summary>
        public static IList<KeyValuePair<string, string>> KnownSyncRoots()
        {
            var roots = new List<KeyValuePair<string, string>>();
            foreach (var name in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" })
            {
                var path = Environment.GetEnvironmentVariable(name);
                if (!string.IsNullOrEmpty(path)) roots.Add(new KeyValuePair<string, string>("OneDrive", path));
            }

            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var name in new[] { "Google Drive", "My Drive", "Dropbox", "iCloudDrive" })
            {
                var path = Path.Combine(profile, name);
                var label = name == "Dropbox" ? "Dropbox" : name == "iCloudDrive" ? "iCloud" : "Google Drive";
                if (Directory.Exists(path)) roots.Add(new KeyValuePair<string, string>(label, path));
            }
            // Google Drive for desktop shows up as its own drive letter, for example G:.
            try
            {
                foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    if (drive.VolumeLabel.IndexOf("Google Drive", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        roots.Add(new KeyValuePair<string, string>("Google Drive", drive.RootDirectory.FullName));
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A drive that cannot be read is not a sync root we can check.
            }
            return roots;
        }

        private static string Normalize(string path)
        {
            return path.Replace('/', '\\').TrimEnd('\\');
        }
    }
}
