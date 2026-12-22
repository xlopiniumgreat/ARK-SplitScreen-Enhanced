# ARK PC vertical split screen mod

On Steam Win64 `preaquatica` **358.26**, [ARK SplitScreen Enhanced](../README.md) uses `VerticalSplit=1` for two side-by-side cameras in ARK Survival Evolved. The default preset places **P1 on the right** and **P2 on the left**. To exchange sides during play, open P2’s pause menu and select **SWAP SCREENS**.

![Two independently framed views at the green obelisk. Each has a separate hotbar and status indicators.](the-island-split-screen.jpg)

At 1920 × 1080 each view is 960 × 1080. The image shows a test session with automatic P2 joining. In a regular session a second controller is required.

## Put the host on the left

1. [Start a local game](split-screen-pc.md) without BattlEye and have the second player join.
2. With both players in the game, open the pause menu **from P2’s controller**.
3. Select **SWAP SCREENS**. After the menu closes, turn each camera to check that the views and HUDs traded places.

The swap keeps both survivors and their controller assignments. To change which controller moves the host, use the [two-controller guide](two-controllers.md).

## If the views are stacked

Close ARK and open `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`. Check that the existing `[Settings]` section contains `VerticalSplit=1`. An imported preset can retain `VerticalSplit=0`. Edit the existing line, save the file, restart ARK and have P2 join again.

If the layout stays stacked, check `ArkSplitscreen.log` in the same folder for `keeping engine layout` or `Vertical HUD unavailable`. The [layout code](../core/src/dllmain.cpp) keeps the game’s layout when its compatibility checks fail. Run **Diagnostics** and review the [client requirements](../TECHNICAL.md#target-and-boundaries). Two recorded cameras alone cannot confirm correct HUD placement.

[Supplied preset](../core/build/ArkSplitscreen.ini) · [Layout tests](../core/tests/layout_test.cpp) · [All player guides](README.md)
