# SnipKeep for Windows

SnipKeep saves every Win+Shift+S and Print Screen screenshot to a folder you pick, like macOS does. Set the folder once and forget about it.

![SnipKeep demo: a snip is saved to the Screenshots folder while the settings window is open](docs/demo.gif)

- Saves each snip in under a second. No extra clicks.
- Saves only real screenshots. Images you copy from apps and websites are skipped.
- Light and dark themes, a mascot called Keepy, and 1,036 dad jokes written by an AI that knows they are not great.
- No admin rights, no accounts. Tray icon optional.
- Sends no data anywhere. No telemetry, no network calls.

## Install

1. Download `SnipKeep-Setup.exe` from the [latest release](https://github.com/asher-wertheim/SnipKeep/releases/latest).
2. Run it. Three short screens: hello, a few choices, and the folder for your snips.
3. Press Win+Shift+S and select an area. The file is in your folder.

Prefer no installer? Download `SnipKeep-portable.zip`, unzip it anywhere and run `SnipKeep.exe`.

### "Windows protected your PC"

SnipKeep is not code signed yet, so Windows SmartScreen may warn you the first time. Click **More info**, then **Run anyway**. The app is built from this source code by [GitHub Actions](.github/workflows/build.yml).

## Use

SnipKeep runs in the background. To change settings, open SnipKeep from the Start menu (or the tray icon, if you turned it on).

| Setting | What it does |
| --- | --- |
| Where | The folder for your screenshots. SnipKeep warns you if OneDrive or Google Drive syncs it |
| Name and type | Name pattern, for example `Screenshot YYYY-MM-DD hh.mm.ss` (date in capitals, time in lowercase). PNG or JPG. Optional sub-folder per month |
| What to save | Snip tool and Print Screen, snip tool only, or Print Screen only |
| Look and feel | System, light or dark theme. Dad jokes on or off. Tray icon on or off |
| Extras | Start with Windows, a "Saved!" pop-up, a happy little sound, Ctrl+Alt+S to open the latest snip, and an app PIN |
| Pause | Stop saving for 15 minutes, 1 hour, until SnipKeep restarts, or until you say so |

Changes save right away. Closing the window keeps SnipKeep running. To stop it, click **Quit SnipKeep** at the bottom of the window.

Everything SnipKeep stores is in `%APPDATA%\SnipKeep`: the settings, the jokes you have seen and, if something goes wrong, a crash log.

## Requirements

Windows 10 (version 1903 or later) or Windows 11. SnipKeep uses .NET Framework 4.8, which is part of Windows, so there is nothing else to install.

## Uninstall

Settings > Apps > SnipKeep > Uninstall. SnipKeep asks whether to keep your settings, then removes the app, the Start menu entry and the startup entry. Your screenshots are never deleted.

## Build from source

You need Windows and the [.NET SDK](https://dotnet.microsoft.com/download) 8 or later.

```bat
dotnet test tests\SnipKeep.Tests
dotnet build src\SnipKeep -c Release -o out\app
```

`out\app\SnipKeep.exe` is the app. Rename a copy to `SnipKeep-Setup.exe` and it becomes the installer.

The logic tests also run on Linux and macOS: `dotnet test tests/SnipKeep.Tests -f net8.0`.

| Path | Contents |
| --- | --- |
| `src/SnipKeep` | The app: C# and WPF on .NET Framework 4.8, including the installer screens |
| `src/SnipKeep.Core` | Logic with no UI: file names, settings, the screenshot rule, jokes, PIN. Compiled into the exe |
| `tests/SnipKeep.Tests` | Unit tests, including checks on all 1,036 jokes |
| `docs/PRD.md` | Product spec, decisions and test checklist ([PDF](docs/PRD.pdf)) |
| `docs/mockups` | Design mockups made before the v2 build |
| `docs/history` | The v1 spec, as shipped |
| `legacy` | The original PowerShell version |

### How it works

A hidden window registers with `AddClipboardFormatListener`, so Windows tells SnipKeep about each clipboard change. There is no polling, so it uses no CPU while idle. SnipKeep then checks which program put the image on the clipboard and which formats came with it, so it can tell a Win+Shift+S snip and a Print Screen apart from an image copied in a browser. A second launch signals the running copy to show its settings window, then exits.

## How it was built

SnipKeep started as a PowerShell script for my own PC and grew into a product in three versions. See the [changelog](CHANGELOG.md).

I worked on it as a product manager: I wrote the [spec](docs/PRD.md), made the product and design calls, reviewed the [mockups](docs/mockups/README.md) and tested every build on Windows 10. The code was written with [Claude Code](https://claude.com/claude-code), an AI coding assistant, following the spec and the project brief in [CLAUDE.md](CLAUDE.md). The jokes were written by the same AI, which is why they are self-aware about it.

## License

Copyright (c) 2026 Asher Wertheim. All rights reserved. See [LICENSE](LICENSE).

The Nunito font is licensed under the [SIL Open Font License](src/SnipKeep/Assets/Fonts/OFL.txt).
