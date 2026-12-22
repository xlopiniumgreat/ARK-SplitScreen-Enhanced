# How to fix a black screen in ARK split-screen caves

A reflection pass can erase the world image shared by both cameras while leaving the HUD visible. **ARK SplitScreen Enhanced** on **Steam Win64 `preaquatica` 358.26** handles reflections separately for each view on The Island and Extinction. Both profiles include this fix.

Only The Island gets the additional daylight and cave exposure adjustments. The [lighting code](../core/src/CaveLighting.inc) covers these two maps in local two-player sessions.

## Check the cave entrance

1. Close ARK, back up `ShooterGame\Saved` and use a test copy. Follow the [PC setup guide](split-screen-pc.md) for two local players.
2. Compare the entries under `[Settings]` in `ShooterGame\Binaries\Win64\ArkSplitscreen.ini` with the defaults below. Keep `FixCaveReflections=1` to enable the entire cave fix. An imported preset may retain older values.

   ```ini
   FixCaveReflections=1
   PreserveOutsideDaylight=1
   CaveExposureBias=2.0
   ```

3. Start Single Player without BattlEye and [join with P2](two-controllers.md). In daylight, start outside together. Send P1 into the cave, then P2. Bring P1 outside first and compare both views at every step.

## Read the cave log on The Island

Open `ArkSplitscreen.log` beside the INI. Find the latest `CaveLighting: cave` entry. The first pair of flags records cave detection for each camera. Use player numbers even if you [swapped sides](vertical-split-screen.md).

| Log fragment | What to check on screen |
|---|---|
| `cave P1=0 P2=0` | Neither camera is detected underground. If a player is inside, note the entrance. |
| `cave P1=1 P2=0` | P1 should see the cave and P2 should retain daylight. |
| `cave P1=1 P2=1` | Both cameras should show the cave. Check each view separately. |
| `cave P1=0 P2=1` | P1 should retain daylight and P2 should see the cave. |

In the second pair, `IBL-driven SSR replaced`, a `1` marks a view where the mod changed the reflection pass. The log updates when either pair changes. **Diagnostics** can confirm recorded cameras but cannot judge image quality.

The [offline tests](../core/tests/cave_test.cpp) simulate reflections and exposure. The [0.2.0 test run](../TEST-RU.md) did not include a cave walkthrough.

[All player guides](README.md)
