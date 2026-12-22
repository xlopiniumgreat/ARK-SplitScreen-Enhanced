# ARK split-screen fix for independent inventory controls

In **ARK SplitScreen Enhanced** on **Steam Win64 `preaquatica` 358.26**, set `IndependentInventoryInput=1` so one player can keep moving and aiming while the other browses inventory. Both profiles enable this by default. Pause still stops the game for both players.

## Check both controllers

1. Close ARK. In the installer, select the game folder and open **Diagnostics**. Look for `XInput · 2`. If only one slot responds, follow the [two-controller checks](two-controllers.md).
2. Open `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Check the existing `IndependentInventoryInput` entry under `[Settings]`. Set it to `1` if needed and save. An imported preset can retain a previous value.
3. Launch Single Player without BattlEye. Wait until the host spawns, then press **Menu** or **Start** on the second controller.
4. Keep ARK in focus. In a safe spot, have P1 open their personal inventory. Use both sticks on P2's controller to walk and look around. Close the inventory and switch roles.

## If movement still stops

Open `ArkSplitscreen.log` beside the INI and check the latest launch. Look for the full message around `skipped`. Two separate checks can produce that word.

| Log fragment | Meaning and next step |
|---|---|
| `inventory input: independent gameplay capture enabled` | The controller fix loaded. Repeat the inventory test in both directions. |
| `retained gameplay capture on controller` | The mod kept that controller active when inventory took focus. Confirm movement in the game. |
| `inventory input: disabled in settings` | Check the INI in the copy you launched, then restart ARK. |
| `inventory input:` followed by a reason and `skipped` | The controller fix failed to load. Record the reason and [check the game build](aquatica-support.md). |
| `inventory fix skipped` | The separate [per-player inventory check](../core/src/dllmain.cpp) failed. Look for the controller messages independently. |

The [controller fix](../core/src/InventoryInput.inc) leaves other menus, inactive windows and unpaired devices under ARK's normal input handling.

[All player guides](README.md)
