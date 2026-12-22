# Does ARK split screen on PC work with Aquatica?

**No. ARK SplitScreen Enhanced supports only ARK Survival Evolved on Steam Win64 `preaquatica` 358.26.** Both profiles require the same executable. Adding [HSF frame generation](frame-generation.md) leaves game compatibility unchanged. The Aquatica client, Epic Games release and ARK Survival Ascended are unsupported.

## Check your game before installing

In Setup, choose **Browse**, select the intended ARK folder and press **Check**. The [installer](../Engine.cs) leaves your Steam branch unchanged. It checks the folder structure, rejects the Epic `.egstore` marker and compares the executable against both values below.

| File property | Supported value |
|---|---|
| File | `ShooterGame\Binaries\Win64\ShooterGame.exe` |
| Size | 80,346,664 bytes |
| SHA-256 | `9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477` |

To check the file yourself without launching ARK, open PowerShell in the folder containing `ShooterGame` and run these read-only commands.

```powershell
$client = '.\ShooterGame\Binaries\Win64\ShooterGame.exe'
(Get-Item -LiteralPath $client).Length
(Get-FileHash -LiteralPath $client -Algorithm SHA256).Hash
```

If either value differs, stop and confirm which copy you selected. A matching version label alone is insufficient. At launch, a separate [client guard](../core/src/ClientGuard.inc) checks the loaded game. If that check fails, the DLL forwards controller calls to Windows and leaves split screen disabled.

## Protect your Aquatica saves

Before testing another branch, close ARK and back up the entire `ShooterGame\Saved` folder separately. Setup cannot convert worlds, survivors or [obelisk data](character-transfer.md) between versions. A successful executable check leaves save compatibility untested.

Use a separate copy with a fresh world for your [first local session](split-screen-pc.md).

[All player guides](README.md)
