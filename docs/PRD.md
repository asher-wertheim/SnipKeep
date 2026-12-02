# SnipKeep: PRD and Spec

Asher Wertheim · Version 2.0 · Status: shipped as v2.0.0 on Dec 1, 2026

The spec of the current app. The v1 spec is kept in [docs/history/PRD-v1.md](history/PRD-v1.md). Release notes are in [CHANGELOG.md](../CHANGELOG.md), and design mockups in [docs/mockups](mockups/README.md).

## Summary

SnipKeep is a small Windows app that saves every Win+Shift+S and Print Screen screenshot to a folder you pick, like macOS does. You set the folder once and forget about it. It installs in under a minute, needs no admin rights and sends no data anywhere.

v1 proved the idea with a plain WinForms app. v2 keeps the same job (catch the snip, save it, stay out of the way) and makes the whole experience friendly, modern and fun. UX is the top priority.

## Problem and goals

On Windows 10, Win+Shift+S copies the snip to the clipboard only. To keep it, you open Snip & Sketch, click Save, pick a folder and type a name. That is 4 extra steps for every screenshot. macOS saves to a set folder by default.

**Goals**

1. Zero extra steps per screenshot after setup.
2. Feels like a real, trusted and friendly Windows app, from the installer to the uninstaller.
3. Small and light enough that you never notice it running.
4. Private by design: nothing leaves the PC.
5. A clean, well-documented repo that works as a portfolio piece.

**Success metrics**

| Metric | Target |
| --- | --- |
| Install to first saved screenshot | under 60 seconds |
| Steps per screenshot after setup | 0 |
| Snips missed in a 100-snip test | 0 |
| Images copied from apps that get saved | 0 |
| Download size | under 2 MB |
| Memory while idle | under 50 MB |
| CPU while idle | 0% (event-driven, no polling) |
| Data sent off the PC | none |

## Users and user stories

The main user is a Windows 10 or 11 user who takes many screenshots for work: PMs, ops, support, QA, designers. Many came from a Mac and miss its screenshot flow. They are comfortable installing apps but do not want to configure much.

1. As a user, I want every snip saved to my folder automatically, so I never lose a screenshot.
2. As a user, I want only real screenshots saved, not images I copy from a browser or Office.
3. As a user, I want to pick the folder once, and be warned if it syncs to the cloud.
4. As a user, I want the app to start with Windows, so it just works after a restart.
5. As a user, I want to pause saving for a while, so private images are not stored.
6. As a user, I want to open SnipKeep from the Start menu or the tray, so changing settings is easy.
7. As a user, I want to be told only when something goes wrong, plus once on my first save.
8. As a user, I want the app to feel friendly and a bit fun, not like a system utility.
9. As a user, I want to install and uninstall it like any other program, without admin rights.

## Scope

**Features**

| Feature | Detail |
| --- | --- |
| Auto-save | Every new screenshot saved to the chosen folder within a second |
| Capture source | Snip tool and Print Screen (default), snip tool only, or Print Screen only. Images copied from apps are never saved |
| Duplicate guard | Skips an image identical to the last one saved |
| File name and type | Pattern like `Screenshot YYYY-MM-DD hh.mm.ss`, PNG (default) or JPG, optional sub-folder per month |
| Settings window | One window with cards, light and dark themes, changes save right away |
| Pause | 15 minutes, 1 hour, until SnipKeep restarts, or until resumed |
| Tray icon | Optional, off by default, with pause, folder and settings actions |
| Latest snip hotkey | Ctrl+Alt+S opens the newest screenshot |
| Notifications | First save, errors, cloud warning. Optional "Saved!" pop-up and sound |
| Cloud guard | Warns when OneDrive or Google Drive syncs the folder |
| App PIN | Optional PIN before opening settings, the folder or the latest snip |
| Dad jokes | 1,036 original jokes on a sticky note, no repeats until all are seen |
| Mascot | Keepy, the app icon come alive, waves and blinks |
| Installer | Own 3-screen installer, per-user, no admin. Uninstall from Settings > Apps |
| Portable | The same exe in a zip, for people who prefer no installer |

**Later**

- Code signing or a Microsoft Store version, to remove the SmartScreen warning.
- Windows Hello as an option for the app PIN.
- winget listing.
- More themes for the joke note.

**Not doing**

- Editing, markup or annotation. Snip & Sketch already does this.
- Cloud upload, sharing, accounts or an update check. No network calls at all.
- Our own capture tool or hotkey for capturing. We use the Windows ones.
- A screenshot gallery. File Explorer does this.
- macOS or Linux versions.

## UX flows

**Install**

1. Download `SnipKeep-Setup.exe` from GitHub Releases and run it. No admin prompt.
2. Screen 1, welcome and privacy: Keepy says hi, and the promise "Your screenshots never leave this PC."
3. Screen 2, a few choices: Start with Windows (on), Desktop icon (off), Tray icon (off).
4. Screen 3, the folder: `Pictures\Screenshots` by default, with the cloud guard line.
5. "Install and start" copies SnipKeep into place, then shows "All set!". SnipKeep starts and shows the toast "SnipKeep is on! Press Win+Shift+S to try it."

Running setup again updates SnipKeep. The first screen then says "Welcome back!", and all settings and choices are kept.

**First save**

The first saved snip shows "Your first snip is safe! Click to see where it lives." Later saves stay silent, unless the "Saved!" pop-up is on.

**Daily use**

1. The user presses Win+Shift+S or Print Screen.
2. Windows shows its own alert. SnipKeep saves the file in under a second, without a word.

**Settings**

The user opens SnipKeep from the Start menu, the desktop icon or the tray. The running copy shows its window. No second copy starts. Changes save right away, and closing the window keeps SnipKeep running.

![Settings window](mockups/settings-light.png)

The window has a status card with Pause, then cards for Where, Name and type, Look and feel, What to save and Extras. The joke note sits in the bottom right corner. The footer has Quit, GitHub, the version and the copyright line.

**Failure**

- Folder missing: "Your folder vanished. Spooky. Click to pick a new folder." Click opens settings.
- Other save errors: "I couldn't save that snip." Click opens settings.
- Crash: a message with the error, and details in `%APPDATA%\SnipKeep\crash.log`.

**Uninstall**

1. Settings > Apps > SnipKeep > Uninstall opens a SnipKeep window: "Leaving so soon?"
2. "Keep my settings" is on by default. Uninstall removes the app, the shortcuts and the startup entry.
3. Screenshots are never deleted. The window ends with "Bye for now!"

## Look and feel

| Item | Decision |
| --- | --- |
| Style | Bright, warm and playful, inspired by Duolingo, Focus Friend and Bluey's Quest for the Gold Pen |
| Logo | Crop corners around a down arrow, in brand green `#12B886` |
| Mascot | Keepy, the logo with eyes, cheeks and a waving arm |
| Font | Nunito, bundled inside the exe (SIL Open Font License) |
| Theme | System (default), Light or Dark |
| Window frame | Rounded corners, soft shadow and our own title bar on every window, also on Windows 10 |
| Motion | Playful: chunky buttons that press down, toggles with a little overshoot, a bouncing joke note |
| Copy | Quirky everywhere, but every error still says what happened and what to do |
| Branding | Footer on every window: "SnipKeep • version 2.0.0" and "© 2026 Asher Wertheim. All rights reserved." |

## Spec sheet

| Item | Choice | Why |
| --- | --- | --- |
| Language and UI | C#, WPF | Modern look, animations and themes |
| Runtime | .NET Framework 4.8 | Built into Windows 10 (1903+) and 11, nothing to download |
| Project layout | `SnipKeep.Core` (logic, no UI) compiled into `SnipKeep.exe` | One exe to ship, logic testable on any OS |
| Clipboard watch | `AddClipboardFormatListener` on a message-only window | Event-driven, 0% CPU when idle |
| Single instance | Named mutex and named events | A second launch shows the running copy's window, then exits |
| Settings | `%APPDATA%\SnipKeep\settings.json` | Easy to read, back up and delete |
| Start with Windows | `HKCU\...\CurrentVersion\Run` value "SnipKeep" | Shows as SnipKeep in Task Manager. No admin |
| Installer | The app itself, named `SnipKeep-Setup.exe` | Same look as the app. Per-user install to `%LOCALAPPDATA%\Programs\SnipKeep` |
| Notifications | Short-lived notification icon | Nothing stays in the tray unless the tray icon is on |
| Build and release | GitHub Actions on `windows-latest`. A `v*` tag publishes a release | Every release is built the same way, from source |
| License | All rights reserved, with an "as is" no-warranty clause | Keeps every option open, including a paid version later |

![SnipKeep architecture](architecture.png)

The top row runs on every clipboard change. The bottom row runs only when the user opens SnipKeep.

## What gets saved

SnipKeep saves only real screenshots. For each clipboard change it checks which program put the image there and which formats came with it.

| Source | How SnipKeep recognizes it |
| --- | --- |
| Snip tool owns the clipboard | The owner is ScreenClippingHost, ScreenSketch or SnippingTool |
| Win+Shift+S through Windows | The owner is Windows itself (no owner, or svchost) and the formats include `Preferred DropEffect` |
| Print Screen | The owner is Windows itself and there is no `Preferred DropEffect` |
| Anything else | Not saved: other owners, or formats that browsers, Office and File Explorer add (`HTML Format`, `FileDrop`, Office drawing formats and others) |

Content marked `ExcludeClipboardContentFromMonitorProcessing`, which password managers use, is never saved. These rules come from capture logs on Windows 10 22H2, where a system service owns both kinds of screenshot. If Windows sets the Print Screen key to open the snip tool (the default on Windows 11), Print Screen snips count as snip tool snips.

The optional file `%APPDATA%\SnipKeep\capture-log.txt` turns on a log of the owner, the formats and the decision for each clipboard change, never the content. It is for checking the rules on other PCs.

## File name pattern

The pattern shows the date in capitals and the time in lowercase, so the two never mix up. Default: `Screenshot YYYY-MM-DD hh.mm.ss`.

| Part | Means |
| --- | --- |
| `YYYY` | year, 4 digits |
| `MM` | month, 2 digits |
| `DD` | day, 2 digits |
| `hh` | hour, 24-hour clock |
| `mm` | minutes |
| `ss` | seconds |

- Only `MM` and `mm` depend on case. The other parts work in any case.
- A run of letters only becomes date parts when the whole run is date parts, so "Assets" stays "Assets".
- Any other text is kept. Characters Windows does not allow are removed.
- Name clashes get ` (2)`, ` (3)` and so on.
- The live example in settings uses the time the window opened, so it does not tick while you watch.
- v1 patterns (`{yyyy-MM-dd HH.mm.ss}`) are converted on upgrade.

## Settings file

| Key | Default |
| --- | --- |
| `version` | 2 |
| `folder` | `%USERPROFILE%\Pictures\Screenshots` |
| `namePattern` | `Screenshot YYYY-MM-DD hh.mm.ss` |
| `fileType` | `png` |
| `monthFolders` | false |
| `captureSource` | `both` |
| `startWithWindows` | true |
| `paused` / `pausedUntil` | false / empty |
| `theme` | `system` |
| `trayIcon` | false |
| `savedPopup` | false |
| `sound` | false |
| `latestHotkey` | `Ctrl+Alt+S` |
| `jokes` | true |
| `pinHash` | empty |
| `firstSaveShown` | false |

Missing keys get their defaults, and v1 files are upgraded on load. Seen jokes are kept in `jokes-seen.json` next to it.

## Dad jokes

- 1,036 original jokes in ten themes: screenshots and tech, food, animals, office, home, nature, hobbies, travel and school, everyday life, and the AI that wrote them. Well-known classics were left out.
- The jokes are self-aware: an AI wrote them and knows they are not great. Jokes without their own comment get one of twelve short AI comments, always the same one for the same joke.
- Shown on a sticky note tilted about 8 degrees in the bottom right corner of the settings window. Click it for the next joke.
- No joke repeats until all are seen. Then the comment says so and the list starts over in a new random order.
- Tests check the bank: at least 1,000 jokes, unique ids, length limits, no em dashes or curly quotes, and no two jokes more than 60% alike.
- Jokes can be turned off in settings.

## Privacy

- No network calls. No telemetry. No update check: updates are manual from GitHub.
- **Cloud guard:** warns when the folder is inside OneDrive, Google Drive, Dropbox or iCloud Drive, because screenshots would leave the PC.
- **App PIN:** 4 to 12 digits, stored as a salted PBKDF2 hash. It guards the settings, the folder and the latest snip inside SnipKeep. The files are not encrypted, so File Explorer can still open them. A forgotten PIN is reset by deleting `%APPDATA%\SnipKeep\settings.json`.
- **Local logs only:** the crash log and the optional capture log stay on the PC and hold no image or text content.

## Performance budgets

| Measure | Budget |
| --- | --- |
| Snip to file on disk | under 1 s for a 4K screenshot |
| Memory, idle | under 50 MB (v2.0.0: 9.4 MB after 1 hour) |
| CPU, idle | 0% |
| Settings window opens | under 0.3 s |
| Exe size (also the setup file) | under 2 MB (v2.0.0: 596 KB) |

## Release and testing

Every push builds and tests in GitHub Actions. A `v*` tag publishes a GitHub Release with `SnipKeep-Setup.exe` and `SnipKeep-portable.zip`. Asher tests each build on Windows 10 with the checklist below.

**v2.0.0 test checklist** (Windows 10, Dec 1, 2026)

**Install and update**

- [x] Setup shows 3 screens with rounded corners, the dots move, Back works
- [x] Install with no admin prompt. SnipKeep starts and shows "SnipKeep is on!"
- [x] Start menu entry, and a desktop icon only when chosen
- [x] SnipKeep appears in Settings > Apps with version 2.0.0
- [x] Running setup again says "Welcome back!" and keeps settings, choices and the joke progress
- [x] Update from v1.0 keeps the folder and removes the old uninstaller

**Saving**

- [x] Win+Shift+S and Print Screen both save with "Snip tool and Print Screen"
- [x] "Snip tool only" and "Print Screen only" each save only their own kind
- [x] Images copied from Chrome, Word and Paint are not saved
- [x] 20 snips in a row: 20 files, no duplicates
- [x] File name follows `Screenshot YYYY-MM-DD hh.mm.ss`, JPG works, month sub-folders work
- [x] Pause and resume, including "Until SnipKeep restarts"
- [x] Folder deleted while running: "Your folder vanished" toast, click opens settings

**Settings window**

- [x] Light, Dark and System themes, title bar included
- [x] Joke note: a new joke on each open and click, no repeats, and the counter goes up
- [x] Keepy waves and blinks
- [x] Tray icon on and off, menu items work, left-click opens settings
- [x] Ctrl+Alt+S opens the latest snip
- [x] App PIN: set, required to open settings and the folder, turn off
- [x] Cloud guard warns for a OneDrive folder
- [x] "Saved!" pop-up and sound, both off by default

**Uninstall and limits** (tested Dec 2, 2026)

- [x] Uninstall from Settings > Apps: SnipKeep window, keep settings on or off, screenshots kept, folder removed
- [x] Restart Windows: SnipKeep starts, shows as "SnipKeep" in Task Manager > Startup
- [x] Idle memory under 50 MB after 1 hour (measured 9.4 MB)

## Risks

| Risk | Impact | Plan |
| --- | --- | --- |
| Unsigned exe shows "Windows protected your PC" | Users may not trust it | README explains "More info > Run anyway". Consider code signing or a Microsoft Store version |
| Antivirus flags an unknown app that reads the clipboard | Install blocked | Public source, built by GitHub Actions. Submit to Microsoft for review if flagged |
| Capture rule misreads a new Windows version | Wrong files saved or skipped | Capture log to check other PCs. Rules live in one tested class |
| Self-installer cannot replace a running copy | Update fails | Setup asks the running copy to quit and retries the copy |
| Windows 11 Snipping Tool already auto-saves | Less need on 11 | Windows 10 first. On 11 SnipKeep still adds folder choice, naming, filters and fun |

## Decisions

- **Name:** SnipKeep. A paid macOS app called SnapKeep exists, so the README always says "for Windows".
- **License:** all rights reserved, with an "as is" no-warranty clause. It replaced MIT before v1.0.0, so a paid version stays possible.
- **Default folder:** `Pictures\Screenshots`. Desktop was rejected because OneDrive often syncs it.
- **UI technology:** WPF on .NET Framework 4.8, for a modern look that still needs no download on Windows 10.
- **Installer:** SnipKeep installs itself. Inno Setup could not draw the rounded, playful screens, and the download shrank from about 2 MB to about 0.6 MB.
- **Distribution:** GitHub Releases only for now.
- **Mascot:** Keepy, chosen from three options in the mockups.
- **Settings layout:** one window with cards, no tabs, and no snip counter.
- **Tray:** left-click opens the settings window.
- **PIN:** also locks the settings window.

## Open questions

None right now. Closed on Dec 2, 2026:

- **™ after the name:** skipped for now. It adds little legal value for a free portfolio app. Revisit if SnipKeep is ever sold.
- **SmartScreen warning:** kept for now, with the "More info > Run anyway" note in the README. Code signing (about $10 a month) and a Microsoft Store version (free, but needs MSIX packaging, code changes and review for every update) were both considered and postponed.
