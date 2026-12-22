# Does ARK SplitScreen Enhanced support Aquatica?

**No. ARK SplitScreen Enhanced supports ARK Survival Evolved on Steam Win64 `preaquatica` 358.26 only.** Neither installation profile supports the Aquatica client. Adding HSF changes frame generation and leaves game compatibility unchanged.

## Check your game before installing

1. In Setup, choose **Browse** and select the ARK folder you actually intend to use. Check the path carefully if you keep several copies.
2. Select **Check**. Setup compares the size and SHA-256 of `ShooterGame\Binaries\Win64\ShooterGame.exe` with the [known build](../TECHNICAL.md). It leaves your Steam branch unchanged.
3. If Setup reports an unrecognized client, stop there. Renaming a folder or copying the mod DLL into a newer build cannot make it compatible.

The [installer](../Engine.cs) checks the executable on disk. At launch, a separate [client guard](../core/src/ClientGuard.inc) checks the layout of the loaded game. If that check fails, the DLL forwards controller calls to Windows and leaves the split-screen changes disabled. A new game build needs a separate review and in-game testing.

## Protect your Aquatica saves

Before testing another branch, close ARK and back up the entire `ShooterGame\Saved` folder separately. Setup backs up the files it changes. It does not convert worlds, survivors or obelisk data between versions. A successful client check says nothing about save compatibility.

Use a separate copy with a fresh world for the [first local session](split-screen-pc.md). See the [project guide](../README.md) for supported platforms and setup requirements.
