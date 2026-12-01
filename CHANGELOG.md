# Changelog

All notable changes to SnipKeep. Versions follow [semantic versioning](https://semver.org).

## 2.0.0 (Dec 1, 2026)

A rebuild with a new look, a smarter capture rule and its own installer. Spec: [docs/PRD.md](docs/PRD.md).

**New**
- New app in WPF: settings window with cards, light and dark themes, rounded windows with their own title bar, the Nunito font and a new green logo.
- Keepy, the SnipKeep mascot. It waves and blinks.
- 1,036 original dad jokes on a sticky note, written by an AI that knows they are not great. No repeats until all are seen.
- "What to save": snip tool and Print Screen, snip tool only, or Print Screen only.
- File name pattern `Screenshot YYYY-MM-DD hh.mm.ss` (date in capitals, time in lowercase), PNG or JPG, and an optional sub-folder per month.
- Optional tray icon with pause, folder and settings actions.
- Ctrl+Alt+S opens the latest snip.
- Optional app PIN, "Saved!" pop-up and save sound.
- Cloud guard: a warning when OneDrive, Google Drive, Dropbox or iCloud Drive syncs the folder.
- Own 3-screen installer and an uninstall window. The download shrank from about 2 MB to 596 KB.
- Crash reports in `%APPDATA%\SnipKeep\crash.log` instead of a silent exit.

**Changed**
- Only real screenshots are saved. SnipKeep checks which program put the image on the clipboard and which formats came with it, instead of formats alone.
- v1 settings and name patterns are upgraded automatically.
- Memory budget raised from 30 MB to 50 MB for WPF.

**Removed**
- The Inno Setup installer. SnipKeep installs itself.

## 1.0.0 (Nov 3, 2026)

The first real app, replacing the PowerShell script. Spec: [docs/history/PRD-v1.md](docs/history/PRD-v1.md).

- WinForms app on .NET Framework 4.8 that saves each Win+Shift+S snip as a PNG.
- Event-driven clipboard listener, no polling.
- Skips images copied from browsers, Office and File Explorer.
- Duplicate guard, name pattern with clash numbers, pause, start with Windows.
- Per-user Inno Setup installer and a portable zip.
- Built and released by GitHub Actions.

## 0.x (2026)

The original PowerShell script, now in [legacy/](legacy/README.md). It polled the clipboard every 500 ms, saved every copied image and ran from a VBScript at startup.
