# How to play ARK local co-op with two controllers

On Steam Win64 `preaquatica` **358.26**, connect two XInput controllers and install [ARK SplitScreen Enhanced](../README.md). Launch ARK without BattlEye, load a Single Player world and wait until the host can move. Press **Menu** or **Start** on the second controller to join.

## If the second player cannot join

Open the installer, select the same game folder and choose **Diagnostics**. The report checks [Windows controller slots and the latest game log](../Diagnostics.cs) separately.

| What you see | What to try |
|---|---|
| `XInput · 1` | Windows reports only one active XInput slot. Reconnect the second controller, keep both powered on and repeat Diagnostics. |
| `XInput · 2` but one local player | Return to ARK, close any open menu and try joining with the controller that does not move the host. |
| `bUseSplitscreen=False` | Close ARK and use **Repair** on the installed profile. Run **Verify files** before relaunching. |

## If the wrong controller moves the host

The preset exchanges the first two XInput slots. With ARK closed, edit `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Under `[Settings]` change `SwapGamepads=1` to `SwapGamepads=0`. Relaunch and test each controller separately. To change which side each player sees, [swap the screen halves](vertical-split-screen.md).

Keep the game window active and have one player open inventory while the other walks. Switch roles and repeat. [Independent inventory input](../core/src/InventoryInput.inc) covers this situation. Pause still affects both players.

See the [first-game walkthrough](split-screen-pc.md) and [original project credits](../NOTICE.md#original-split-screen-implementation) for this independent mod.
