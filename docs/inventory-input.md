# ARK split-screen fix for a controller freezing when inventory opens

On **Steam Win64 `preaquatica` 358.26**, enable `IndependentInventoryInput=1` to let one player keep moving and aiming while the other browses inventory. Both ARK SplitScreen Enhanced profiles enable this by default. Opening the pause menu still pauses the game for both players.

## Check both controllers

1. Close ARK. In the installer, select the correct game folder and open **Diagnostics**. With both controllers connected, look for `XInput · 2`. This counts connected controllers. Joining the game is a separate step.
2. Open `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Check the existing `IndependentInventoryInput` entry under `[Settings]`. Set it to `1` if needed and save. An imported preset can retain a previous value.
3. Launch single player without BattlEye. Wait until the host spawns, then press **Menu** or **Start** on the second controller.
4. In a safe spot, have P1 open their personal inventory. Use both sticks on P2's controller to walk and look around. Close the inventory and repeat with the players reversed.

## If movement still stops

Keep the ARK window active. Check `ArkSplitscreen.log` beside the INI for `independent gameplay capture enabled` at startup. A later `retained gameplay capture` entry indicates the mod kept the other controller active during a focus change. A `skipped` entry in the inventory messages means the fix did not load.

The [input code](../core/src/InventoryInput.inc) leaves other menus, inactive windows and unpaired devices under ARK's normal input handling. See [PC setup](split-screen-pc.md) and the [project guide](../README.md) for controller assignment.
