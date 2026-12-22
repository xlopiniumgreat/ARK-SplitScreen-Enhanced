# ARK split-screen cave fix for a black screen with a visible HUD

On **Steam Win64 `preaquatica` 358.26**, ARK SplitScreen Enhanced includes a fix for a black game world behind a visible HUD when one or both players enter a cave on The Island. Both installation profiles include it. HSF is optional.

A reflection pass can clear the image shared by both cameras. The mod changes how each view handles reflections. On The Island, it also keeps daylight available while one player is outside and adjusts exposure for the camera underground. Extinction gets only the reflection change. Other maps are outside the scope of this fix.

## Check the cave entrance

1. Close ARK, back up `ShooterGame\Saved` and use a test copy. Follow the [PC setup guide](split-screen-pc.md) for two local players.
2. Check the existing entries under `[Settings]` in `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Imported configurations may retain older values. The supplied defaults are

   ```ini
   FixCaveReflections=1
   PreserveOutsideDaylight=1
   CaveExposureBias=2.0
   ```

3. Start single player without BattlEye. In daylight, leave P2 outside and walk P1 into the cave. Have P2 join, then send P1 back outside. Check both views at each transition.

## If one view still goes black

Look for `CaveLighting` in `ArkSplitscreen.log` beside the INI. On The Island, `cave P1=1 P2=0` means the mod detected only P1 underground. Report the map, entrance, affected side and which player entered first. **Diagnostics** can confirm two views were recorded. It cannot confirm what appeared on screen.

The [offline tests](../core/tests/cave_test.cpp) check reflection flags and exposure values using simulated views. The [0.2.0 test run](../TEST-RU.md) did not include a cave walkthrough. See the [lighting code](../core/src/CaveLighting.inc) and [project guide](../README.md).
