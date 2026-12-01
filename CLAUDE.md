# CLAUDE.md

Project brief for Claude Code sessions on this repository. Read this first.

## What this is

SnipKeep is a small Windows app that saves Win+Shift+S and Print Screen screenshots to a folder the user picks, like macOS. Owner: Asher Wertheim. The repository is public as a portfolio project, so code, docs and commit history must stay clean, professional and consistent.

- Product spec: `docs/PRD.md`. Follow it. If a change goes against the PRD, say so and update the PRD in the same change.
- Release notes: `CHANGELOG.md`. Add an entry for every user-facing change.
- History: the v1 spec is in `docs/history/PRD-v1.md`, the original PowerShell script in `legacy/`.

## Current state (v2.0.0)

- `src/SnipKeep`: the WPF app on .NET Framework 4.8. It is also the installer: named `SnipKeep-Setup.exe`, it shows the setup screens.
- `src/SnipKeep.Core`: logic with no UI (name pattern, settings, capture rule, jokes, PIN, cloud guard). Compiled into the exe.
- `tests/SnipKeep.Tests`: xUnit tests for Core, on net48 and net8.0.
- `src/SnipKeep/Assets/jokes.json`: the joke bank. The tests check every joke.
- `.github/workflows/build.yml`: builds and tests on every push. A `v*` tag publishes a GitHub Release.

## Working here

- WPF does not build on Linux. CI builds the app. Run the Core tests locally with `dotnet test tests/SnipKeep.Tests -f net8.0`.
- Claude cannot run Windows builds. Asher tests each build on Windows 10 with the checklist in `docs/PRD.md`.
- A WPF style cannot set a property that is not a dependency property (for example `WindowStartupLocation`). That mistake crashes the app at start, so check every new style setter.
- New jokes: original only, no well-known classics, at most 140 characters, and not more than 60% alike to an existing joke. Never change the ids of existing jokes, because users' seen lists use them.

## Rules

- Keep it simple. No telemetry and no network calls. The tray icon stays optional and off by default.
- Writing (README, docs, commits): plain short sentences, no em dashes, no curly quotes, no marketing words.
- UI copy and jokes: playful is welcome, but every error says what happened and what to do. Still no em dashes or curly quotes.
- Never commit personal details: user names, private paths or private email addresses. Blur them in screenshots and recordings.
- Commit as Asher with his GitHub no-reply email: `256417061+asher-wertheim@users.noreply.github.com`. Pushes with his private email are rejected.
