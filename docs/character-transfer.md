# How to transfer two ARK split-screen survivors and dinosaurs between maps

On Steam Win64 `preaquatica` 358.26, **upload P2 first and the host last. On the destination map, spawn the host first and P2 second.** Upload each creature before its survivor leaves. Use the same player to retrieve that creature on the other map.

![Both local survivors near a Brontosaurus and a Megaloceros at the green obelisk on The Island](the-island-split-screen.jpg)

## Before leaving

Close ARK and back up the entire `ShooterGame\Saved` folder. Include both maps and `LocalProfiles` in the same snapshot. Try the route on a copy with a spare creature first. Confirm the destination has room for both survivors. If ARK asks to overwrite a survivor, cancel.

1. Run **Verify files**. Confirm `SeparateTransferProfiles=1` in `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`.
2. Load the source map in single player without BattlEye and [join with P2](two-controllers.md). Look for `TransferProfiles: load P1` and `TransferProfiles: load P2` in the current session of `ArkSplitscreen.log`. Stop if either is missing.
3. Store valuables at the base. Empty both inventories and hotbars. Remove saddles and items from creatures. Use **ARK Data** for eligible items. Check each upload in the correct player's list.

## At the terminal

```mermaid
flowchart LR
    A["Upload creatures"] --> B["P2 uploads"]
    B --> C["Host uploads"]
    C --> D["Close ARK and back up Saved"]
    D --> E["Host spawns"]
    E --> F["P2 joins and spawns"]
    F --> G["Retrieve creatures"]
```

| Step | Host · P1 | Second survivor · P2 |
|---|---|---|
| At an obelisk or city terminal | Upload your creatures. Check the list. | Upload your creatures next and check your own list. |
| Leave the map | Wait for P2 to appear in the download list on their screen. Then choose **Upload Survivor**. | Choose **Upload Survivor** first. Stay on the download screen. Keep the controller connected. |
| Change maps | Return to the main menu and close ARK. Make a second backup while both survivors are uploaded. Relaunch and load the destination. | Wait for P1. |
| Arrive | Choose **Download Survivor**, select the existing host and spawn. | Once P1 is in the world, press **Menu / Start** and download your existing survivor. |
| Collect creatures | Retrieve your uploads at a suitable terminal with room to spawn. | Retrieve yours separately. |

For the return trip, repeat the same order. Check names, levels, tribe access and creatures before continuing. If a survivor is missing, avoid creating a replacement. Close ARK, preserve the current files and compare the two backups before restoring a complete snapshot.

## Why the lists differ

The [profile code](../core/src/Profiles.inc) uses `PlayerLocalData.arkprofile` for P1 and `P2_LocalArkData.arkprofile` for P2 under `Saved\LocalProfiles`. Setup cannot split an older shared file. Retrieve everything before removing the mod. [Skipping the intro](../core/src/TransferIntro.inc) changes the download sequence but cannot recover a lost profile.

An earlier test build completed The Island → Extinction → The Island with both survivors and a Megaloceros. The screenshot shows a staged test at the obelisk. The [0.2.0 checks](../TEST-RU.md) did not repeat that entire transfer. [Return to the setup guide](../README.md).
