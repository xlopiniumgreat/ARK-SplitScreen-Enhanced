# ARK SplitScreen Enhanced 0.2.1 — technical reference

[Русский](TECHNICAL-RU.md) · [Player guide](README.md) · [Инструкция](README-RU.md) · [Test notes in Russian](TEST-RU.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

[ARK SplitScreen Enhanced](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced) is an independent project. Its native core builds on [TheSplitScreenGuy/Ark-Survival-Evolved-Splitscreen at `68c410b`](https://github.com/TheSplitScreenGuy/Ark-Survival-Evolved-Splitscreen/commit/68c410bda5fead19ba09d355e99e3a5843babf92). The original [MIT license](core/LICENSE) and copyright notice © 2026 JorgeMayo11789 are preserved. The optional graphics components have their own terms.

## Target and boundaries

For local co-op, use two XInput controllers and start ARK in single-player mode without BattlEye. Keep the mod off protected servers. Close ARK and HSF and back up the entire `ShooterGame\Saved` folder before making changes. Setup backs up the files it changes. Worlds, survivor profiles and transfer stores need a separate backup.

| Client check | Required value |
|---|---|
| ARK: Survival Evolved | Steam Win64 `preaquatica` 358.26 |
| `ShooterGame.exe` size | 80,346,664 bytes |
| `ShooterGame.exe` SHA-256 | `9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477` |

The x64 WinForms app and CLI share [Engine.cs](Engine.cs). Setup runs as the current user. [Program.cs](Program.cs) looks for Steam libraries only when opening the GUI without `--game`. The installer checks the directory layout, rejects the Epic `.egstore` marker and validates the whole executable before installation and again before committing changes. It leaves the game executable and branch unchanged.

At game launch, [ClientGuard.inc](core/src/ClientGuard.inc) checks readable memory ranges, PE headers, architecture, build timestamp, image size and selected code and virtual table entries. If the check fails, the DLL only forwards calls to system XInput. Even controller swapping stays off. A new client requires a separate compatibility review and in-game tests.

## What each profile installs

**SplitScreen** places `xinput1_3.dll`, `ArkSplitscreen.ini` and `licenses\ArkSplitscreen-LICENSE.txt` in `ShooterGame\Binaries\Win64`. [EngineIni.cs](EngineIni.cs) enables `bUseSplitscreen` under `[/Script/EngineSettings.GameMapsSettings]` in `ShooterGame\Saved\Config\WindowsNoEditor\Engine.ini`. It handles duplicate keys, comments, encodings and line endings.

| Native component | Behaviour with the supplied preset |
|---|---|
| [dllmain.cpp](core/src/dllmain.cpp) | Forwards XInput functions individually, swaps the first two slots, puts P1 on the right and P2 on the left, and adjusts HUD elements and the hotbar. |
| [InventoryInput.inc](core/src/InventoryInput.inc) | Keeps the other controller active while one player uses inventory. Pause remains shared. |
| [CaveLighting.inc](core/src/CaveLighting.inc) | Adjusts reflections per camera on The Island and Extinction. Outdoor daylight and cave exposure adjustments apply only to The Island. |
| [FogTexture.inc](core/src/FogTexture.inc) | Checks that the exploration map texture is ready before ARK submits an update, including when player two reconnects. |
| [Profiles.inc](core/src/Profiles.inc) | Gives each local player separate transfer filenames, including temporary saves. Under `Saved\LocalProfiles`, P1 keeps `PlayerLocalData.arkprofile` and P2 uses `P2_LocalArkData.arkprofile`. |
| [TransferIntro.inc](core/src/TransferIntro.inc) | Uses the already-seen intro path for local survivor downloads. ARK still handles the transfer and character creation. |

Setup leaves existing transfer data in place and cannot separate players from an old shared file. Before removing the mod or restoring a version without separate storage, download both survivors, creatures and items in game. Otherwise, P2's file can remain on disk while inaccessible in game.

**SplitScreen + HSF** adds 53 files from [the graphics manifest](assets/graphics.tsv) and two presets, `ReShade.ini` and `ReShadePreset.ini`. The profile requires a recognised NVIDIA RTX adapter. The supplied preset enables LaunchPad, HSF Motion and HSF Depth. For the DX11 setup, use a window or borderless window and check generation with ARK in the foreground.

[Graphics.cs](Graphics.cs) pins HSF 0.13, ReShade 6.8.0 Full Add-On and iMMERSE LaunchPad at `f57d3afa1ebe5d1fd6152d4f6fb9a2e75bd1d1cb`. The installer ships the manifest and presets. It obtains third-party graphics binaries and shaders separately via HTTPS with TLS 1.2 and restricted redirects, or reads these original files from `--packages`.

- `HSF-0.13.zip`
- `ReShade_Setup_6.8.0_Addon.exe`
- `iMMERSE.zip`

Both paths check exact package sizes and SHA-256 before extraction. Setup reads the embedded ZIP from ReShade Setup without executing it, extracts the selected files within size limits and checks the resulting hashes. See the [HSF installer guide](https://github.com/Capt-Hunter/HSF/blob/v0.13/docs/installers.md) and [player guide](README.md) for component terms and sources.

## Player two rejoins

The [join crash](docs/player-two-join-crash.md) occurred after ARK had already created the second view. In five crashes, `UFogOfWar::UpdateTexture` passed an empty texture reference to the renderer. The Direct3D 11 call to `RHIUpdateTexture2D` then tried to read address `0x44`.

Both profiles enable `FixFogTexture=1` in `[Settings]` by default, including when an older `ArkSplitscreen.ini` omits this key. A ready texture follows the normal path without waiting. If the reference is empty on the game thread and threaded rendering is active, the core waits once for queued render commands and reads the resource again. If the reference is still empty, it skips only that upload. The next update can proceed normally. The check leaves exploration data and saves intact.

Look for `FogTexture: map texture readiness check enabled` in the latest session of `ArkSplitscreen.log`. A message ending in `ready after render sync` indicates a successful retry. The core disables the check if the expected code signatures differ. Setting `FixFogTexture=0` and restarting ARK disables it for diagnosis and may bring the crash back.

In [pre-release tests](TEST-RU.md) of the local core on The Island, player two joined 20 times with HSF and 20 times without it. Those 40 automated joins included 34 rejoins. All 19 empty texture references became available on retry. No uploads were skipped and ARK did not crash. These runs used a local build and automated inputs. They do not measure physical controller behaviour or establish HSF as the cause.

## Import, upgrade and removal

| Starting state | Operation | Result after `remove` |
|---|---|---|
| Clean folder | Select `split` or `hsf`. | Removes managed files and restores the original split-screen setting. |
| Manual SplitScreen with a recognised DLL and no receipt | Confirm `import`. Setup first manages SplitScreen alone. | Restores the exact original DLL and preset. If there was no INI, Setup removes the one it created. |
| Managed 0.1.0 | Select the same or another profile to update in place. | Uses the original 0.1.0 installation's Engine.ini backup. |
| Managed 0.2.0 | Select the installed profile and choose **Update** to keep its preferences and original backups. | Returns to the original clean or manual state. |
| Managed 0.2.1 | Select the same profile to repair missing files, or switch profiles. | Returns to the original clean or manual state. |

[Migration.cs](Migration.cs) recognises exact DLL hashes for ArkSplitscreen v1.0, `20261220.2`, `20261222.2`, `20261222.3`, `20261225.1`, Enhanced 0.1.0, Enhanced 0.2.0 and the core embedded in the running 0.2.1 installer. A matching filename or version label is insufficient. Ordinary installation refuses to replace an unmanaged pair. Import rejects an unknown or missing DLL.

With no manual INI, import uses the supplied preset. An existing preset needs exactly one `[Settings]` section and unique keys in that section. An explicit `SeparateTransferProfiles` value must be `1`. Import keeps existing values and supplies only the missing entries from this list.

```ini
SeparateTransferProfiles=1
SkipTransferIntro=1
FixFogTexture=1
FixCaveReflections=1
PreserveOutsideDaylight=1
CaveExposureBias=2.0
SwapGamepads=1
VerticalSplit=1
IndependentInventoryInput=1
```

Import leaves third-party graphics files such as `dxgi.dll` unmanaged. A later switch to HSF stops on conflicting files or add-ons. During an in-place update, editable `ArkSplitscreen.ini`, `HSF.ini`, `ReShade.ini` and `ReShadePreset.ini` retain user changes when their component remains installed. Modified managed binaries block replacement. Switching from HSF to SplitScreen moves managed graphics files into the transaction backup. Switching back creates a fresh graphics preset.

## Transactions and recovery

[Disk.cs](Disk.cs) limits installation writes to the selected `ShooterGame` tree on a fixed local drive and rejects reparse points along checked paths. A session mutex serialises operations. Setup checks for running game, server and HSF processes before writing. It stages changes on the target volume, rechecks files and applies changes one file at a time. An unchanged installation needs no new transaction.

Under `ShooterGame\ARK-SplitScreen-Backup`, keep the following files together.

| File | Purpose |
|---|---|
| `current.txt` | The `ARK-SSE/2` receipt records profile, first transaction ID, baseline Engine.ini hash, installed DLL hash, original manual DLL and preset hashes, and version. The known `ARK-SSE/1` receipt allows migration from 0.1.0. |
| `<id>\engine.original`, `input.original`, `settings.original` | Original files when present. Setup checks them against the receipt. The last two belong to a manual import. |
| `<id>\changes.tsv` and `NNN.bak` | Relative filenames, before and after hashes and backup names. A dash means no file or backup. |
| `unfinished.txt`, `<id>\complete.txt`, `<id>\rolled-back.txt` | Pending, committed or reverted transaction. |

If a write fails, Setup attempts to reverse completed steps. An outstanding `unfinished.txt` blocks further installation changes. Keep ARK closed, preserve the folder and investigate the interrupted operation before retrying. Setup never replays paths from the log automatically.

If Engine.ini is unchanged since Setup enabled split-screen, removal restores the original file byte for byte or removes the file Setup created. If ARK has rewritten it, Setup restores or removes the split-screen key while preserving other current settings. A missing current file stays absent. Backups remain available after removal. Keep the matching installer because another build may embed a different core hash.

## CLI and diagnostics

Supply an absolute `--game` path to the ARK root, `ShooterGame`, its `Binaries\Win64` folder or `ShooterGame.exe`. Omitting `--action` opens the GUI.

Setup matches the Windows UI language and falls back to English. Override it with `--lang en`, `ru`, `ja`, `zh-Hans`, `ko`, `es` or `pt-BR`. The short forms `zh` and `pt` select Simplified Chinese and Brazilian Portuguese. Spanish uses neutral wording. The menu changes the current session without rescanning the folder or changing the profile. Windows dialogs and system error details may use the OS language. This setting leaves the game and third-party overlays unchanged.

English and Russian strings live in the source. [I18n.cs](I18n.cs) looks up the other five translations by matching English keys in the embedded [catalogs](locales). [The localization test](tests/check_locales.py) checks coverage, row numbers and placeholders. Reuse the installer that created an existing managed installation. Even a rebuild of the same version can produce a different native DLL hash.

| CLI arguments | Effect |
|---|---|
| `--action diagnose` | Read-only report, including detected problems. A successful report can describe a failed check. |
| `--action verify` | Checks the managed profile, original backups, expected files, transfer isolation and split-screen setting. Leaves the installed version in place. |
| `--action split` | Installs, updates, switches to or repairs SplitScreen. |
| `--action hsf --accept-hsf` | Chooses SplitScreen + HSF after acceptance of its terms. Add `--packages "D:\Packages"` for local packages. |
| `--action import --accept-import` | Confirms adoption of a recognised manual installation. |
| `--action remove` | Removes the managed installation and restores its baseline. |

This PowerShell example checks a copy without changing it. The two redirected files are created in the working directory. CLI output uses UTF-8. Exit code `0` means the requested action succeeded. Code `1` indicates refusal or failure.

```powershell
$p = Start-Process -FilePath '.\out\ARK-SplitScreen-Setup.exe' -Wait -PassThru `
    -ArgumentList '--game "D:\ARK copy" --action diagnose --lang en' `
    -RedirectStandardOutput '.\diagnose.out' -RedirectStandardError '.\diagnose.err'
$p.ExitCode
```

[Diagnostics.cs](Diagnostics.cs) checks the selected client, GPU, four system XInput slots, running processes, profile and settings. It runs verification for managed installs and flags external HSF or DXGI files for other profiles. The GUI can copy the report to the clipboard. Review it for private information before sharing.

Each log read covers at most the last 512 KiB under `Binaries\Win64`. For managed installs the file must be at least as recent as `current.txt`.

- `ArkSplitscreen.log` confirms both cameras only when the latest detected launch has a final player count of two and subsequent P1 and P2 viewport entries. A missing launch marker or a later unsupported-client message prevents confirmation. This check cannot judge image quality.
- `HSF.log` supplies actual DLSS-G presenter samples during HSF verification. Setup reports the last `generating yes` sample, real and displayed rates, measured multiplier and whether generation later stopped. File integrity alone cannot establish active generation.

## Building and testing

Use Windows x64, Visual Studio C++ x64 Build Tools with Windows SDK, .NET Framework 4.8, PowerShell and Python 3.8 or later. Run the following in the repository root.

```powershell
.\build.ps1 -RebuildCore -Tests
```

This builds the C++17 core with `/MT`, runs offline tests and compiles the WinForms installer to `out\ARK-SplitScreen-Setup.exe`. No game installation or graphics downloads are needed. To check the graphics manifest against the original packages, run `python -B .\tools\graphics_manifest.py D:\Packages --check`.

`tests\Deploy.ps1` covers installation, switching, repair, rollback and removal. `tests\Migration.ps1` adds import and upgrade cases with the previous installer. Both use a copied client EXE, local packages and disposable directories under `-Scratch`. They run the installer with HSF consent and leave the test directories in place. They never start ARK. See [test notes](TEST-RU.md) for the scope of in-game checks.
