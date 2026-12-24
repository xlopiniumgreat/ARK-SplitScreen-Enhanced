# How to play ARK Survival Evolved split screen on PC

**ARK SplitScreen Enhanced** lets two people play ARK Survival Evolved on one Windows PC with two XInput controllers. Use Steam Win64 `preaquatica` **358.26**, launch without BattlEye and load a single-player map. Once the host can move, press **Menu / Start** on the second controller.

## Which version do I need?

[Download v0.2.1 for Windows x64 (ZIP)](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/download/v0.2.1/ARK-SplitScreen-Enhanced-0.2.1-win64.zip) and compare the ZIP's SHA-256 with [SHA256.txt on the release page](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/tag/v0.2.1). Extract the archive and open the `ARK-SplitScreen-Enhanced` folder. The installer is unsigned. Leave Windows protection enabled.

Both profiles include the [fix for a crash when player two joins or rejoins](player-two-join-crash.md). To upgrade a managed v0.2.0 installation, select the existing profile and choose **Update**, then **Verify files**.

Setup checks the [exact game executable](../TECHNICAL.md#target-and-boundaries) and leaves your Steam branch unchanged. [Aquatica](aquatica-support.md), the Steam public branch, Epic Games and ARK Survival Ascended are unsupported.

## Start a game together

1. Close ARK and HSF. Back up the entire `ShooterGame\Saved` folder before testing on a separate copy. The installer backs up the files it changes, so your world and survivor saves need their own backup.
2. Open `ARK-SplitScreen-Setup.exe` and use **Browse** to select your test copy. Confirm the path and press **Check**.
3. Choose **SplitScreen** for local co-op or **SplitScreen + HSF** for [optional frame generation on NVIDIA RTX](frame-generation.md). Press **Install**. If Setup recognises a manual installation, review [how import works](../TECHNICAL.md#import-upgrade-and-removal) first.
4. Launch the same copy without BattlEye. Choose **Single Player** and load a map. Stay off servers while the mod is installed.
5. Once the host can move, press **Menu** or **Start** on the second controller. Turn each camera separately to check both views.

## What should I see?

[![ARK Survival Evolved on PC with two hotbars and two camera views at the green obelisk](the-island-split-screen.jpg)](the-island-split-screen.jpg)

The host starts on the right, P2 on the left. Each has a separate hotbar. The screenshot used a test build that joined P2 automatically. The regular build needs the controller button press.

If only one player appears, follow the [two-controller checks](two-controllers.md). To put the host on the other side, see [vertical split screen](vertical-split-screen.md). For other questions, see the [player guides](README.md).

Enhanced is an independent project based on [TheSplitScreenGuy’s original work](../NOTICE.md#original-split-screen-implementation), © 2026 JorgeMayo11789, [MIT](../core/LICENSE).
