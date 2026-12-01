using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace SnipKeep
{
    /// <summary>Which kind of screenshot SnipKeep saves.</summary>
    internal static class CaptureSources
    {
        public const string Both = "both";
        public const string SnipTool = "snipTool";
        public const string PrintScreen = "printScreen";
    }

    internal static class Themes
    {
        public const string System = "system";
        public const string Light = "light";
        public const string Dark = "dark";
    }

    internal static class FileTypes
    {
        public const string Png = "png";
        public const string Jpg = "jpg";
    }

    /// <summary>User settings, stored as JSON in %APPDATA%\SnipKeep\settings.json.</summary>
    [DataContract]
    internal sealed class Settings
    {
        public const int CurrentVersion = 2;

        [DataMember(Name = "version", Order = 0)]
        public int Version { get; set; }

        [DataMember(Name = "folder", Order = 1)]
        public string Folder { get; set; }

        [DataMember(Name = "namePattern", Order = 2)]
        public string NamePattern { get; set; }

        [DataMember(Name = "fileType", Order = 3)]
        public string FileType { get; set; }

        [DataMember(Name = "monthFolders", Order = 4)]
        public bool MonthFolders { get; set; }

        [DataMember(Name = "captureSource", Order = 5)]
        public string CaptureSource { get; set; }

        [DataMember(Name = "startWithWindows", Order = 6)]
        public bool StartWithWindows { get; set; }

        [DataMember(Name = "paused", Order = 7)]
        public bool Paused { get; set; }

        /// <summary>Round-trip ISO 8601 time, or empty when the pause has no end.</summary>
        [DataMember(Name = "pausedUntil", Order = 8)]
        public string PausedUntil { get; set; }

        [DataMember(Name = "theme", Order = 9)]
        public string Theme { get; set; }

        [DataMember(Name = "trayIcon", Order = 10)]
        public bool TrayIcon { get; set; }

        [DataMember(Name = "savedPopup", Order = 11)]
        public bool SavedPopup { get; set; }

        [DataMember(Name = "sound", Order = 12)]
        public bool Sound { get; set; }

        [DataMember(Name = "latestHotkey", Order = 13)]
        public string LatestHotkey { get; set; }

        [DataMember(Name = "jokes", Order = 14)]
        public bool Jokes { get; set; }

        /// <summary>Salted hash of the app PIN, or empty when there is no PIN.</summary>
        [DataMember(Name = "pinHash", Order = 15)]
        public string PinHash { get; set; }

        [DataMember(Name = "firstSaveShown", Order = 16)]
        public bool FirstSaveShown { get; set; }

        public static string DefaultFolder
        {
            get
            {
                var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                return Path.Combine(pictures, "Screenshots");
            }
        }

        public static Settings CreateDefault()
        {
            var settings = new Settings();
            settings.ApplyDefaults();
            return settings;
        }

        private void ApplyDefaults()
        {
            Version = CurrentVersion;
            Folder = DefaultFolder;
            NamePattern = SnipKeep.NamePattern.Default;
            FileType = FileTypes.Png;
            MonthFolders = false;
            CaptureSource = CaptureSources.Both;
            StartWithWindows = true;
            Paused = false;
            PausedUntil = "";
            Theme = Themes.System;
            TrayIcon = false;
            SavedPopup = false;
            Sound = false;
            LatestHotkey = "Ctrl+Alt+S";
            Jokes = true;
            PinHash = "";
            FirstSaveShown = false;
        }

        // Keys missing from the file keep their defaults.
        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            ApplyDefaults();
            Version = 1;
        }

        public string Extension
        {
            get { return FileType == FileTypes.Jpg ? ".jpg" : ".png"; }
        }

        public DateTime? PausedUntilTime
        {
            get
            {
                DateTime value;
                if (!string.IsNullOrEmpty(PausedUntil) &&
                    DateTime.TryParse(PausedUntil, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value))
                {
                    return value.ToLocalTime();
                }
                return null;
            }
            set
            {
                PausedUntil = value.HasValue
                    ? value.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)
                    : "";
            }
        }

        public static string Serialize(Settings settings)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                {
                    new DataContractJsonSerializer(typeof(Settings)).WriteObject(writer, settings);
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static Settings Deserialize(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var s = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream);
                s.Normalize();
                return s;
            }
        }

        /// <summary>Fixes empty or unknown values and upgrades v1 settings.</summary>
        private void Normalize()
        {
            if (Version < 2) NamePattern = SnipKeep.NamePattern.FromV1(NamePattern);
            Version = CurrentVersion;

            if (string.IsNullOrWhiteSpace(Folder)) Folder = DefaultFolder;
            if (string.IsNullOrWhiteSpace(NamePattern)) NamePattern = SnipKeep.NamePattern.Default;
            if (FileType != FileTypes.Jpg) FileType = FileTypes.Png;
            if (CaptureSource != CaptureSources.SnipTool && CaptureSource != CaptureSources.PrintScreen) CaptureSource = CaptureSources.Both;
            if (Theme != Themes.Light && Theme != Themes.Dark) Theme = Themes.System;
            if (string.IsNullOrWhiteSpace(LatestHotkey)) LatestHotkey = "Ctrl+Alt+S";
            if (PausedUntil == null) PausedUntil = "";
            if (PinHash == null) PinHash = "";
        }
    }

    /// <summary>Reads and writes a JSON file in the user's SnipKeep folder.</summary>
    internal sealed class SettingsStore
    {
        private readonly string _path;

        public SettingsStore(string path)
        {
            _path = path;
        }

        public static string AppDataFolder
        {
            get
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "SnipKeep");
            }
        }

        public static SettingsStore ForCurrentUser()
        {
            return new SettingsStore(Path.Combine(AppDataFolder, "settings.json"));
        }

        public bool Exists
        {
            get { return File.Exists(_path); }
        }

        /// <summary>Loads settings. Returns defaults when the file is missing or damaged.</summary>
        public Settings Load()
        {
            try
            {
                if (File.Exists(_path)) return Settings.Deserialize(File.ReadAllText(_path, Encoding.UTF8));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SerializationException)
            {
                // Fall back to defaults. The file is rewritten on the next save.
            }
            return Settings.CreateDefault();
        }

        public void Save(Settings settings)
        {
            AtomicFile.WriteAllText(_path, Settings.Serialize(settings));
        }
    }

    internal static class AtomicFile
    {
        /// <summary>Writes to a temp file first, so a crash never leaves a half-written file.</summary>
        public static void WriteAllText(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
