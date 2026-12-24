# ARK split screen crashes when player two joins or rejoins

If ARK closes as the second view appears, look for `UFogOfWar::UpdateTexture` and `RHIUpdateTexture2D` in the same crash report under `ShooterGame\Saved\Logs`. **ARK SplitScreen Enhanced v0.2.1** addresses this map texture crash on Steam Win64 `preaquatica` 358.26. Both **SplitScreen** and **SplitScreen + HSF** include the fix.

## Update and check the fix

1. Close ARK and HSF. Back up the entire `ShooterGame\Saved` folder. Use a copy of the game for testing.
2. [Download v0.2.1 and verify the ZIP checksum](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/releases/tag/v0.2.1). For a managed v0.2.0 installation, open Setup, select the same game folder and press **Check**. Keep the current profile, then select **Update** and **Verify files**. For a first installation, follow the [PC setup guide](split-screen-pc.md). For a manual installation, [check the import requirements](../TECHNICAL.md#import-upgrade-and-removal).
3. Start Single Player without BattlEye. Wait until the host can move. Press **Menu / Start** on the second controller and check both views.
4. Open `ShooterGame\Binaries\Win64\ArkSplitscreen.log` and find the latest startup. Look for `FogTexture: map texture readiness check enabled`.

The [map texture check](../TECHNICAL.md#player-two-rejoins) is on by default, even if an older preset omits `FixFogTexture`. If the log says `disabled in settings`, close ARK, set `FixFogTexture=1` under `[Settings]` in `ArkSplitscreen.ini` beside the log and relaunch.

## What the log means

| Message after `FogTexture:` | Meaning |
|---|---|
| `empty map texture ready after render sync` | ARK requested the map before its texture was ready. The mod waited for queued rendering work and obtained the texture on the next check. |
| `map texture still empty, omitted one invalid upload` | The mod skipped that update. Later map updates can still run. |
| `unsupported build or signature mismatch, disabled` | The fix did not load. Check the [supported Steam build](aquatica-support.md). |

When the texture is ready immediately, the log needs no recovery message. If the game still crashes, include the map, profile, join sequence and relevant log lines in a [bug report](https://github.com/xlopiniumgreat/ARK-SplitScreen-Enhanced/issues). Remove private paths and player IDs first. If ARK stays open but the second player never appears, try the [controller checks](two-controllers.md).

## Repeated joins on The Island

The 25 December 2026 test used a separate copy of The Island at 1920 × 1080 with D3D11. Each mode ran across three full launches. The join count includes the first join after each launch.

| Mode | Total joins | Rejoins | Crashes |
|---|---:|---:|---:|
| SplitScreen | 20 | 17 | 0 |
| SplitScreen + HSF ×2 | 20 | 17 | 0 |

The texture became ready after a wait 19 times with HSF. Without HSF it was ready on every check. Neither mode skipped an update. These observations alone cannot establish what caused the timing difference.

These six runs tested local builds of the fix before packaging. The test tools automated joining and leaving. Checks covered both views, the second HUD and both survivors in each saved world. Physical controller presses and the appearance of the handheld map remain unverified in this series. See the [test report in Russian](../TEST-RU.md) for separate installer checks.

[All player guides](README.md)
