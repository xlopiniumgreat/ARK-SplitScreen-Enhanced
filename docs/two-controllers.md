# How to play ARK local co-op with two controllers

On Steam Win64 `preaquatica` **358.26**, connect two XInput controllers and install [ARK SplitScreen Enhanced](../README.md). Launch ARK without BattlEye, load a Single Player world and wait until the host can move. Press **Menu** or **Start** on the second controller to join.

## If the second player cannot join

If ARK closes as the second view appears, check the [player two crash guide](player-two-join-crash.md). Both v0.2.1 profiles include the map texture fix.

Open the installer, select the same game folder and choose **Diagnostics**. The report checks [Windows controller slots and the latest game log](../Diagnostics.cs) separately.

| What you see | What to try |
|---|---|
| `XInput · 1` | Windows reports only one active XInput slot. Reconnect the second controller, keep both powered on and repeat Diagnostics. |
| `XInput · 2` but one local player | Return to ARK, close any open menu and try joining with the controller that does not move the host. Check that the log is from the current launch. |
| `bUseSplitscreen=False` | Close ARK and use **Repair** on the installed profile. Run **Verify files** before relaunching. |

## If the wrong controller moves the host

Open `ShooterGame\Binaries\Win64\ArkSplitscreen.log` and find the latest `SwapGamepads=` line. Diagnostics counts active slots across all four XInput positions. The [controller mapping](../core/src/dllmain.cpp) exchanges only slots 0 and 1.

| Setting | Host (P1) | Second player (P2) |
|---|---|---|
| `SwapGamepads=1` (supplied preset) | XInput 1 | XInput 0 |
| `SwapGamepads=0` | XInput 0 | XInput 1 |

With ARK closed, edit the existing `SwapGamepads` value under `[Settings]` in `ArkSplitscreen.ini` beside the log. Relaunch and test each controller separately. If each controller moves the correct survivor but you want to exchange sides, [swap the screen halves](vertical-split-screen.md).

If movement stops only when the other player opens inventory, check [independent inventory input](inventory-input.md). Pause still affects both players.

[First game](split-screen-pc.md) · [All player guides](README.md)
