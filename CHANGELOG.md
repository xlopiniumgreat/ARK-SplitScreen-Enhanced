# Changelog

## 0.2.1 · 2026-12-25

[Windows x64 release](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/tag/v0.2.1) · [Player two join crash guide](docs/player-two-join-crash.md)

- Fix a crash in the exploration map update when player two joins or reconnects on Steam PreAquatica 358.26. Both profiles include the fix. On a missing texture, the game thread waits once for queued rendering work and checks the resource again. If it is still empty, the mod skips only that upload.
- Enable `FixFogTexture` by default, including existing presets without the key. Preserve explicit opt-outs.
- Upgrade recognized 0.1.0 and 0.2.0 installations while retaining the original backup and user settings. Recognize manual build 20261225.1 on import.
- Test texture readiness, repeat joins, upgrade checks and restoration of previously imported files. See the [test report](TEST-RU.md).

## 0.2.0 · 2026-12-22

First public [Windows x64 installer](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/tag/v0.2.0) for Steam PreAquatica 358.26. Choose SplitScreen or SplitScreen + HSF in the same installer.

- Choose English, Russian, Japanese, Simplified Chinese, Korean, Spanish or Brazilian Portuguese in the installer and CLI. Keep the selected folder and profile when switching languages.
- Add player guides, two split-screen screenshots and HSF measurements with downloadable data.
- Detect the supported Steam Win64 executable by size and SHA-256. Block unknown clients and check the loaded image before activating the core.
- Upgrade a recognized 0.1.0 installation while retaining preferences, the original Engine.ini baseline and the existing profile.
- Import known manual installations with consent. Back up the original DLL and preset and restore them when the managed installation is removed.
- Report local controller count, configuration conflicts, the last recorded camera layout and HSF samples. Avoid writing player IDs in new core log entries.
- Add a Windows CI build, offline tests, migration tests and separate source and Windows packages.

## 0.1.0 · local prototype

- Introduced the Russian installer for SplitScreen and SplitScreen + HSF, with an explicit graphics opt-in, download verification, profile switching, backup and rollback.
- Integrated side-by-side rendering, controller fixes, per-view lighting and separate transfer storage for local players.

See [credits](NOTICE.md) for the original split-screen project and optional components.
