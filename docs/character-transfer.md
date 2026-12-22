# How to transfer survivors and dinos between maps in ARK split screen

With **ARK SplitScreen Enhanced** on **Steam Win64 `preaquatica` 358.26**, upload the creatures first, then **P2 and finally the host**. On the destination map, **spawn the host first and P2 second**. Each player retrieves their own creatures. Use the same order on the return trip.

![Both local survivors near a Brontosaurus and a Megaloceros at the green obelisk on The Island](the-island-split-screen.jpg)

## Protect both survivors

Close ARK and back up the entire `ShooterGame\Saved` folder. Keep the maps and `LocalProfiles` together. Try the route on a copy with a spare creature first. **Cancel if ARK asks to overwrite a survivor.**

With ARK closed, run **Verify files** on the installed profile. Check both `SeparateTransferProfiles=1` and `SkipTransferIntro=1` under `[Settings]` in `ShooterGame\Binaries\Win64\ArkSplitscreen.ini`.

| Setup or setting | What it does |
|---|---|
| [Import](../Migration.cs) | Adopts a recognised manual mod installation. It adds missing settings and rejects disabled profile separation. It cannot move survivors or split an old shared file. |
| [Verify files](../Engine.cs) | Checks a managed installation, including a single `SeparateTransferProfiles=1` entry. It cannot tell which survivors or creatures are stored. |
| [SkipTransferIntro=1](../core/src/TransferIntro.inc) | Skips the local survivor download intro when applicable. Import preserves an existing `0` and verification can pass with this setting off. |

Load the source map in Single Player without BattlEye and [join with P2](two-controllers.md). In the current session of `ArkSplitscreen.log` beside the INI, look for `TransferProfiles: load P1` and `TransferProfiles: load P2`. **Stop before uploading if either is missing.**

Store valuables at the base. Empty both inventories and hotbars. Remove saddles and items from creatures. Use **ARK Data** for eligible items and check each player's list.

## At the terminal

| Step | Host · P1 | Second survivor · P2 |
|---|---|---|
| At an obelisk or city terminal | Upload your creatures. Check the list. | Upload your creatures next and check your own list. |
| Leave the map | Wait until P2 sees their survivor in their own download list. Then choose **Upload Survivor**. | Choose **Upload Survivor** first. Stay on the download screen. Keep the controller connected. |
| Change maps | Return to the main menu and close ARK. Make a second backup while both survivors are uploaded. Relaunch and load the destination. | Wait for P1. |
| Arrive | Choose **Download Survivor**, select the existing host and spawn. | Once P1 is in the world, press **Menu / Start** and download your existing survivor. |
| Collect creatures | Retrieve your uploads at a suitable terminal with room to spawn. | Retrieve yours separately. |

Check names, levels, tribe access and creatures before continuing. If a survivor is missing, avoid creating a replacement. Close ARK, preserve the current files and compare the two backups before restoring a complete snapshot.

## Why the lists differ

The [profile code](../core/src/Profiles.inc) uses `PlayerLocalData.arkprofile` for P1 and `P2_LocalArkData.arkprofile` for P2 under `Saved\LocalProfiles`. Retrieve everything before removing the mod or [changing game versions](aquatica-support.md). P2's file can remain on disk while inaccessible in game.

An earlier test build completed The Island → Extinction → The Island with both survivors and a Megaloceros. The screenshot shows a staged test at the obelisk. The [0.2.0 checks](../TEST-RU.md) did not repeat that entire transfer.

[All player guides](README.md)
