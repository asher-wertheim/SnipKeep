# SnipKeep v2 mockups

Design mockups made before the v2 build, in November 2026. They were reviewed and then built, with small changes along the way: the installer became part of the app, the file name pattern became `YYYY-MM-DD hh.mm.ss`, and the windows got a rounded frame (see `rounded-frame.png`). The built app is described in [docs/PRD.md](../PRD.md).

Open `v2-mockups.html` in a browser, or look at the images below. The style: the logo in brand green (`#12B886`), chunky rounded buttons, playful copy, light and dark themes, and the footer on every window.

## Installer

| 1. Welcome and privacy | 2. A few choices | 3. Pick a folder |
| --- | --- | --- |
| ![Installer 1](installer-1.png) | ![Installer 2](installer-2.png) | ![Installer 3](installer-3.png) |

- Defaults: Start with Windows on, desktop icon off, tray icon off.
- Screen 3 shows the cloud guard: a green line when the folder is local, a warning when it is synced by OneDrive or Google Drive.

## Settings window

![Settings, light](settings-light.png)

![Settings, dark](settings-dark.png)

- The top card shows the status and the Pause button.
- "What to save" is the 3-way capture source setting.
- The joke note sits in the bottom right corner, tilted about 8 degrees. Click it for the next joke.

## Window frame

Windows 10 has no rounded windows, so SnipKeep draws its own frame. Left: the standard Windows 10 frame. Right: the SnipKeep frame that was built.

![Window frame](rounded-frame.png)

## Tray menu and notifications

| Tray menu | Notifications |
| --- | --- |
| ![Tray menu](tray.png) | ![Toasts](toasts.png) |

## Mascot options

![Mascots](mascots.png)

A. Keepy, the app icon come alive (chosen). B. Snippy, scissors with googly eyes. C. Pip, an instant photo with a face.

## Joke tone

See [jokes-sample.md](jokes-sample.md) for the 30 sample jokes used to set the tone. The full bank of 1,036 jokes is in `src/SnipKeep/Assets/jokes.json`.

## Decisions from the review (Nov 30)

1. Mascot: A, Keepy.
2. Copy tone: approved.
3. Settings: one window with cards.
4. No snip count.
5. Hotkey for "Open latest snip": Ctrl+Alt+S.
6. Joke tone: approved.
7. The file name field shows `YYYY-MM-DD hh.mm.ss`: date in capitals, time in lowercase. See "File name pattern" in the PRD.
