# How to play ARK Survival Evolved split screen on PC

You can play together on one Windows PC with **ARK SplitScreen Enhanced**, two XInput controllers and the Steam Win64 `preaquatica` build **358.26**. Choose **SplitScreen** for local co-op. The optional HSF profile adds frame generation and requires an NVIDIA RTX GPU.

The installer checks the [exact game executable](../TECHNICAL.md#target-and-boundaries) and leaves your Steam branch unchanged. The current Steam public branch, Epic Games release and ARK Survival Ascended are unsupported.

## Start a game together

1. Close ARK and HSF. Back up the entire `ShooterGame\Saved` folder before testing on a separate copy. The installer backs up the files it changes, so your world and survivor saves need their own backup.
2. Follow the [project setup instructions](../README.md) to get the installer. Open `ARK-SplitScreen-Setup.exe` and use **Browse** to select your test copy. Confirm the path and press **Check**.
3. Select **SplitScreen**, then **Install**. If Setup recognises a manual installation, review [how import works](../TECHNICAL.md#import-upgrade-and-removal) first.
4. Launch the same copy without BattlEye. Choose **Single Player** and load a map. Stay off servers while the mod is installed.
5. Once the host can move, press **Menu** or **Start** on the second controller. Turn each camera separately to check both views.

If only one player appears, follow the [two-controller checks](two-controllers.md). To put the host on the other side, see [vertical split screen](vertical-split-screen.md).

Enhanced is an independent project based on [TheSplitScreenGuy’s original work](../NOTICE.md#original-split-screen-implementation), © 2026 JorgeMayo11789, [MIT](../core/LICENSE).
