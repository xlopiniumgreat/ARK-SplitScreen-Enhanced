# ARK SplitScreen Enhanced

[Русский](README-RU.md) · [Player guides](https://xlopiniumgreat.github.io/ARK-SplitScreen-Enhanced/) · [Technical guide](TECHNICAL.md) · [Changes](CHANGELOG.md) · [Credits](NOTICE.md) · [Build and test](CONTRIBUTING.md)

Play **ARK: Survival Evolved** in split screen on one Windows PC with two controllers. The host plays on the right, the second survivor on the left. Both players get their own HUD and local ARK Data storage. Choose the base mod or add optional HSF frame generation in the same installer.

**Steam Win64 · PreAquatica 358.26 · Local single player without BattlEye**

**[Download the Windows x64 installer · v0.2.1 (ZIP)](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/download/v0.2.1/ARK-SplitScreen-Enhanced-0.2.1-win64.zip)** · [Release notes and SHA-256](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/tag/v0.2.1) · [Build from source](#build-from-source)

**New in v0.2.1** — Both profiles fix a crash that could occur when player two joined or rejoined before the map texture was ready. The fix is enabled by default. [Update an existing installation](#update-import-or-remove) or [read how the fix was tested](TECHNICAL.md#player-two-rejoins).

Extract the ZIP and open `ARK-SplitScreen-Enhanced\ARK-SplitScreen-Setup.exe`. The installer is unsigned. Keep Windows protection enabled, back up `ShooterGame\Saved` and [try the mod on a copy first](#first-game).

![ARK Survival Evolved vertical split screen on PC. Two players at the green obelisk with a Brontosaurus and a Megaloceros. HSF shows 80 FG and 40 BASE.](docs/the-island-split-screen.jpg)

*The Island, green obelisk. P2 looks toward the Brontosaurus on the left. The host can see P2 on the right. This test build joined P2 automatically. In the installer build, use **Menu / Start** on controller two.*

## Player guides

| Getting started | Troubleshooting and saves |
|---|---|
| [Play ARK split screen on PC](docs/split-screen-pc.md) | [Black screen in a cave with the HUD still visible](docs/cave-black-screen.md) |
| [Connect two controllers for local co-op](docs/two-controllers.md) | [Keep moving while the other player opens inventory](docs/inventory-input.md) |
| [Set up vertical split screen and swap sides](docs/vertical-split-screen.md) | [Transfer both survivors and dinosaurs between maps](docs/character-transfer.md) |
| [Check HSF frame generation](docs/frame-generation.md) | [Does the mod work with Aquatica?](docs/aquatica-support.md) |

## Compatibility

| Component | Support |
|---|---|
| Game | ARK: Survival Evolved, Steam Win64, `preaquatica` 358.26. Setup checks the executable against a [known SHA-256](TECHNICAL.md). |
| Mode | Local single player, two XInput controllers, launch without BattlEye. Do not join servers with these modules installed. |
| Windows | Windows 10 or 11 x64, .NET Framework 4.8, local writable game folder |
| Optional HSF | NVIDIA RTX, current drivers, Direct3D 11, windowed or borderless mode. Frame generation is experimental on RTX 20 and 30 series. |

Steam public, Epic Games Store, ARK: Survival Ascended and other executables are unsupported. Setup does not switch Steam branches.

## Choose a profile

| SplitScreen | SplitScreen + HSF |
|---|---|
| Side-by-side cameras, independent gamepad input while one inventory is open, per-view lighting fixes on The Island and Extinction, and separate survivor transfer storage. Works offline. | All base features plus [Hunter's Sloppy Frames](https://github.com/Capt-Hunter/HSF/releases/tag/v0.13) for the combined image. Requires consent before downloading the graphics components. |

Frame generation changes the displayed frame rate. Input and simulation still run at the base rate. Fast camera movement or HUD elements may show visual artifacts. A shared pause still pauses both players.

![English installer showing SplitScreen and SplitScreen + HSF on a test copy](docs/setup-en.png)

Choose the language in the upper-right menu. **English · Русский · 日本語 · 简体中文 · 한국어 · Español · Português (Brasil)**. This selection applies to Setup and its diagnostics. ARK keeps its own language.

## Frame generation in two-player mode

![A cabin on The Island from two different viewpoints. The HSF overlay in the upper left reads 97 FG and 49 BASE.](docs/split-screen-hsf.jpg)

*The counter in the upper left covers the whole screen. BASE is the source rate. FG includes generated frames. The screenshots come from separate sessions on a test copy.*

![Four HSF measurements on an RTX 3070 Ti Laptop averaged 41.9 real and 83.8 displayed frames per second](docs/hsf-fps.svg)

These are four samples from one 1080p run with generation active. They describe two rates measured at the same time. See [timing measurements, test conditions and limits](docs/frame-generation.md) or [download the five readings including the preceding inactive sample](docs/hsf-samples.csv).

## Build from source

Install Visual Studio C++ x64 Build Tools with the Windows SDK, .NET Framework 4.8 and Python 3.8+. From a PowerShell prompt in a clean checkout, run

```powershell
.\build.ps1 -RebuildCore -Tests
.\tools\package.ps1
```

The installer is `out\ARK-SplitScreen-Setup.exe`. ZIP files and checksums go to `out\release`. No game files or downloaded graphics components are needed to compile. Local builds are unsigned. Leave Windows protection enabled.

## First game

1. Close ARK and HSF. Back up the entire `ShooterGame\Saved` folder. Start with a separate copy. Setup backs up the files it changes, excluding your world and survivor data.
2. Open the installer and choose a language in the header. Check the proposed path carefully or select **Browse** and choose your test copy. Select **Check**.
3. Pick a profile and select **Install**. HSF users can download the pinned components or select a local folder containing the [three original packages](#optional-graphics-packages).
4. Launch ARK without BattlEye, enter single player and load a map. Once the host has spawned, press **Menu / Start** on the second player's controller.
5. If the controllers are reversed, close ARK and set `SwapGamepads=0` in `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Confirm assignments on the copy.

## Update, import or remove

**Already using v0.2.0 or v0.1.0?** Close ARK and HSF, back up `ShooterGame\Saved` and keep `ShooterGame\ARK-SplitScreen-Backup` in place. Open v0.2.1, select the same game folder and choose **Check**. Keep the current profile, select **Update**, then **Verify files**. This preserves existing settings and the original backup. No uninstall or survivor transfer is needed.

- **Import** adopts a [known manual build](TECHNICAL.md), including the original ArkSplitscreen v1.0 and the `20261225.1` fix. It backs up the DLL and INI, adds missing Enhanced defaults and leaves existing graphics mods alone. Removing the managed installation restores the previous manual files. Unknown DLLs are blocked.
- Choose another profile to switch. **Verify files** checks the managed files. **Repair** restores missing ones. Keep this installer and `ShooterGame\ARK-SplitScreen-Backup`.
- Before **Remove**, download stored survivors and creatures and recover items on both players. The second player's data stays on disk but can become inaccessible without the mod. Keep `SeparateTransferProfiles=1`. Importing the mod does not split an old shared save or move any survivors.

## Troubleshooting

**[Does ARK crash when player two joins?](docs/player-two-join-crash.md)** Check the latest session in `ShooterGame\Binaries\Win64\ArkSplitscreen.log` for `FogTexture: map texture readiness check enabled`. Older presets without a `FixFogTexture` line use the default of `1`. If you disabled the fix, close ARK, set `FixFogTexture=1` under `[Settings]` in `ArkSplitscreen.ini` and restart.

Select **Diagnostics** for controller count, configuration checks and camera evidence from the most recent log. Review the report before sharing. Omit raw logs, player IDs, game saves and personal paths.

For HSF, leave the game in focus for a minute. Check **Ctrl + Home → HSF** and look for **GENERATING**. After Alt+Tab, check again with the game in focus. **Verify files** reports the latest successful frame-generation sample if available, including whether it later stopped. See [test notes in Russian](TEST-RU.md) for what was actually tested.

If setup reports `unfinished.txt`, keep ARK closed. Preserve the backup directory and consult [recovery details](TECHNICAL.md). Avoid deleting backup markers or bypassing compatibility checks.

## Optional graphics packages

Setup retrieves the files over HTTPS from the original sources and checks sizes and SHA-256. For offline installation, put these three unmodified files in one folder.

| Local filename | Original download |
|---|---|
| `HSF-0.13.zip` | [Capt-Hunter / HSF 0.13](https://github.com/Capt-Hunter/HSF/releases/tag/v0.13) |
| `ReShade_Setup_6.8.0_Addon.exe` | [ReShade 6.8.0 Full Add-On Support](https://reshade.me/downloads/ReShade_Setup_6.8.0_Addon.exe) |
| `iMMERSE.zip` | [iMMERSE at f57d3afa](https://codeload.github.com/martymcmodding/iMMERSE/zip/f57d3afa1ebe5d1fd6152d4f6fb9a2e75bd1d1cb) · save under the filename shown |

HSF uses `hsf-dlssg-helper64.exe` on Direct3D 11. Read the [HSF guide](https://github.com/Capt-Hunter/HSF/blob/v0.13/docs/user-guide.md) and [third-party terms](NOTICE.md) before installing. HSF is licensed for noncommercial use.

## Citing this project

Use the [citation file](CITATION.cff) and link the commit you tested. For performance claims, include the [GPU, resolution, sample count and measurements](docs/frame-generation.md). Each [player guide](https://xlopiniumgreat.github.io/ARK-SplitScreen-Enhanced/) links to its source at the published revision. The [plain-text index](https://xlopiniumgreat.github.io/ARK-SplitScreen-Enhanced/llms.txt) lists the guides, credits and test evidence.

## Acknowledgements

This independent project builds on [TheSplitScreenGuy's Ark-Survival-Evolved-Splitscreen v1.0](https://github.com/TheSplitScreenGuy/Ark-Survival-Evolved-Splitscreen/tree/68c410bda5fead19ba09d355e99e3a5843babf92), © 2026 JorgeMayo11789, [MIT](core/LICENSE). See [NOTICE](NOTICE.md) for the original work and Enhanced additions.
