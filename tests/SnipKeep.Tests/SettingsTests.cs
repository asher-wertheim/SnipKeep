using System;
using Xunit;

namespace SnipKeep.Tests
{
    public class SettingsTests
    {
        [Fact]
        public void DefaultsMatchSpec()
        {
            var s = Settings.CreateDefault();
            Assert.EndsWith("Screenshots", s.Folder);
            Assert.Equal("Screenshot YYYY-MM-DD hh.mm.ss", s.NamePattern);
            Assert.Equal(FileTypes.Png, s.FileType);
            Assert.Equal(CaptureSources.Both, s.CaptureSource);
            Assert.Equal(Themes.System, s.Theme);
            Assert.Equal("Ctrl+Alt+S", s.LatestHotkey);
            Assert.True(s.StartWithWindows);
            Assert.True(s.Jokes);
            Assert.False(s.TrayIcon);
            Assert.False(s.SavedPopup);
            Assert.False(s.Sound);
            Assert.False(s.MonthFolders);
            Assert.False(s.Paused);
            Assert.Equal("", s.PinHash);
        }

        [Fact]
        public void RoundTrips()
        {
            var s = Settings.CreateDefault();
            s.Folder = @"D:\Shots";
            s.NamePattern = "Snip hh.mm";
            s.FileType = FileTypes.Jpg;
            s.CaptureSource = CaptureSources.SnipTool;
            s.Theme = Themes.Dark;
            s.Paused = true;
            s.PausedUntilTime = new DateTime(2026, 11, 3, 14, 30, 0, DateTimeKind.Local);

            var copy = Settings.Deserialize(Settings.Serialize(s));

            Assert.Equal(@"D:\Shots", copy.Folder);
            Assert.Equal("Snip hh.mm", copy.NamePattern);
            Assert.Equal(".jpg", copy.Extension);
            Assert.Equal(CaptureSources.SnipTool, copy.CaptureSource);
            Assert.Equal(Themes.Dark, copy.Theme);
            Assert.True(copy.Paused);
            Assert.Equal(s.PausedUntilTime, copy.PausedUntilTime);
        }

        [Fact]
        public void UpgradesV1Settings()
        {
            var v1 = "{\"folder\":\"D:\\\\Shots\",\"namePattern\":\"Screenshot {yyyy-MM-dd HH.mm.ss}\",\"screenshotsOnly\":true,\"startWithWindows\":false,\"firstSaveShown\":true}";
            var s = Settings.Deserialize(v1);

            Assert.Equal(Settings.CurrentVersion, s.Version);
            Assert.Equal(@"D:\Shots", s.Folder);
            Assert.Equal("Screenshot YYYY-MM-DD hh.mm.ss", s.NamePattern);
            Assert.False(s.StartWithWindows);
            Assert.True(s.FirstSaveShown);
            Assert.True(s.Jokes);
        }

        [Fact]
        public void V2PatternsAreNotConvertedAgain()
        {
            var s = Settings.CreateDefault();
            s.NamePattern = "Shot {weird}";
            var copy = Settings.Deserialize(Settings.Serialize(s));
            Assert.Equal("Shot {weird}", copy.NamePattern);
        }

        [Fact]
        public void UnknownValuesFallBackToDefaults()
        {
            var s = Settings.Deserialize("{\"version\":2,\"theme\":\"pink\",\"captureSource\":\"all\",\"fileType\":\"gif\"}");
            Assert.Equal(Themes.System, s.Theme);
            Assert.Equal(CaptureSources.Both, s.CaptureSource);
            Assert.Equal(FileTypes.Png, s.FileType);
        }
    }
}
