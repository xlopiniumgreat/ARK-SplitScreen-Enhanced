# Contributing to ARK SplitScreen Enhanced

Version 0.2.0 targets local, two-player **ARK: Survival Evolved** on Windows x64, Steam `preaquatica` 358.26. Reports about other clients help us plan compatibility work. Leave an unrecognised client untouched.

## Where to start

- **Bug** — Use the bug report form. Include the installer version, game build, profile, map, input devices and a short reproduction. Explain which player saw the problem.
- **New client** — Use the compatibility form. The read-only [client checker](core/tools/check_client.py) can identify an executable without running it. A file hash, size and build ID are enough to start.
- **Security concern** — Follow [SECURITY.md](SECURITY.md) before posting technical details.

Keep player IDs, Windows usernames, local paths and tokens private. Omit complete logs, memory dumps, saves, backup folders and game files.

## Build and test from source

Use a clean source checkout on Windows x64. Install the Visual Studio C++ x64 build tools with a Windows SDK, .NET Framework 4.8 and Python 3.8 or newer on `PATH`. The existing Visual Studio developer shell and `vswhere` discovery are both supported.

Run this command in PowerShell from the repository root.

```powershell
.\build.ps1 -RebuildCore -Tests
```

This rebuilds the native core, runs the offline tests and produces `out\ARK-SplitScreen-Setup.exe`. A game installation, account, graphics package and second controller are unnecessary for these checks. If you change packaging, also run the following command and inspect the ZIP contents and `SHA256.txt` under `out\release`.

```powershell
.\tools\package.ps1
```

The [Windows workflow](.github/workflows/windows.yml) performs these steps in a fresh checkout. Its artifacts are for review. A passing run establishes build and offline test results only.

## Check the part you changed

| Area | Useful evidence |
| --- | --- |
| Installer and configuration | Test both profiles on disposable fixtures. Check rollback after an interrupted operation and preservation of unrelated settings and files. |
| Core and input | Exercise both controller orders, joining and leaving, and the single-player layout after player 2 leaves. |
| Client compatibility | Keep unknown builds blocked. Document the exact client and evidence for each version check before adding support. |
| Graphics downloads | Document the upstream URL, version, license and SHA-256 changes. Verify the pinned packages locally with `python -B .\tools\graphics_manifest.py "X:\Downloads" --check`. Keep those downloads outside the repository. |
| Transfers and saves | Use a disposable world. Compare survivor identity, creature levels, tribe ownership and both transfer stores before and after the return trip. |

For in-game tests, use a separate local copy and back up the entire `ShooterGame\Saved` directory with ARK closed. Keep tests in single-player mode without BattlEye. Avoid protected servers. If a profile or inventory seems missing, stop and preserve the current files before investigating.

## Submit your change

Keep each pull request focused. Describe the old behaviour, the change, how you tested it and what remains unverified. Separate offline tests from in-game observations. Add a regression test where practical. Update player instructions when the visible behaviour changes.

Preserve the [MIT license](LICENSE) and [upstream attribution](core/LICENSE). Keep personal data, build products, third-party packages, proprietary files and signing material out of commits. Contributions should include only material you have the right to share.
