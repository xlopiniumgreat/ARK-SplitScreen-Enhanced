# Windows, NVIDIA RTX, all ARK/HSF processes closed. No network downloads.
# Run after reviewing HSF's license (the HSF tests pass --accept-hsf).
# The input EXE is copied as opaque test data. Only the installer is executed.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Wizard,
    [Parameter(Mandatory)][string]$Client,
    [Parameter(Mandatory)][string]$Packages,
    [Parameter(Mandatory)][string]$Scratch
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$setupFile = Get-Item -LiteralPath $Wizard
$sourceFile = Get-Item -LiteralPath $Client
$packageDir = Get-Item -LiteralPath $Packages
if ($setupFile.PSIsContainer -or $setupFile.Extension -ne '.exe' -or
    $setupFile.VersionInfo.ProductName -ne 'ARK SplitScreen Enhanced' -or
    $setupFile.Name -eq 'ShooterGame.exe') { throw 'Expected the ARK SplitScreen Enhanced installer.' }
if ($sourceFile.Name -ne 'ShooterGame.exe' -or $sourceFile.PSIsContainer -or
    !$packageDir.PSIsContainer) { throw 'Invalid client or package directory.' }

function Get-TestDigest([string]$File) {
    (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash
}
function Assert-TestCondition([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}
$clientHash = '9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477'
Assert-TestCondition ((Get-TestDigest $sourceFile.FullName) -eq $clientHash) 'Supply a known Steam 358.26 client copy.'
$packageNames = @('HSF-0.13.zip', 'ReShade_Setup_6.8.0_Addon.exe', 'iMMERSE.zip')
foreach ($name in $packageNames) {
    Assert-TestCondition ([IO.File]::Exists((Join-Path $packageDir.FullName $name))) "Missing package $name"
}
$graphics = @{}
foreach ($line in Get-Content -LiteralPath "$PSScriptRoot\..\assets\graphics.tsv") {
    $sha,$path = $line.Split([char]9)
    if ($sha -notmatch '^[A-F0-9]{64}$' -or $path -notmatch '^[A-Za-z0-9_.\\-]+$' -or
        $path.Contains('..') -or [IO.Path]::IsPathRooted($path)) { throw 'Unexpected graphics manifest.' }
    $graphics[$path] = $sha
}
Assert-TestCondition ($graphics.Count -eq 53) 'Unexpected graphics payload count.'

$scratchRoot = (New-Item -ItemType Directory -Force -Path $Scratch).FullName
$run = (New-Item -ItemType Directory -Path (Join-Path $scratchRoot ('ark-' + [Guid]::NewGuid().ToString('N').Substring(0,12)))).FullName
Write-Output "Retained test artifacts: $run"
$fixture = Join-Path $run 'Mock ARK'
$sg = Join-Path $fixture 'ShooterGame'
$win = Join-Path $sg 'Binaries\Win64'
$config = Join-Path $sg 'Saved\Config\WindowsNoEditor'
$saves = Join-Path $sg 'Saved\SavedArksLocal'
$backup = Join-Path $sg 'ARK-SplitScreen-Backup'
$receipt = Join-Path $backup 'current.txt'
$localPacks = Join-Path $run 'Local packages'
foreach ($path in @($win, $config, $saves, "$sg\Content", $localPacks)) {
    [void][IO.Directory]::CreateDirectory($path)
}
$localExe = Join-Path $win 'ShooterGame.exe'
$ini = Join-Path $config 'Engine.ini'
$dll = Join-Path $win 'xinput1_3.dll'
$save = Join-Path $saves 'TheIsland.ark'
$settings = Join-Path $win 'ArkSplitscreen.ini'
$foreign = Join-Path $win 'unrelated.txt'
$encoding = [Text.UTF8Encoding]::new($true)
$initial = "[Other]`r`nbUseSplitscreen=False`r`n[/Script/EngineSettings.GameMapsSettings]`r`n  bUseSplitscreen = False ; previous`r`nTest=1`r`n"
$enabled = $initial.Replace(' = False ;', ' = True ;')
[IO.File]::Copy($sourceFile.FullName, $localExe)
foreach ($name in $packageNames) {
    [IO.File]::Copy((Join-Path $packageDir.FullName $name), "$localPacks\$name")
}
[IO.File]::WriteAllText("$sg\ShooterGame.uproject", '{"FileVersion":3}')
[IO.File]::WriteAllText($ini, $initial, $encoding)
[IO.File]::WriteAllText($save, 'Synthetic world ' + [Guid]::NewGuid().ToString())
[IO.File]::WriteAllText($foreign, 'Unmanaged asset')
$iniHash = Get-TestDigest $ini
$saveHash = Get-TestDigest $save
$otherHash = Get-TestDigest $foreign
$script:step = 0

function Invoke-SetupTest([string]$Action, [int]$Exit = 0, [switch]$WithoutConsent) {
    $script:step++
    $log = Join-Path $run ('{0:00}-{1}' -f $script:step,$Action)
    $arguments = '--action {0} --game "{1}" --packages "{2}"' -f $Action,$fixture,$localPacks
    if ($Action -eq 'hsf' -and !$WithoutConsent) { $arguments += ' --accept-hsf' }
    $p = Start-Process -FilePath $setupFile.FullName -WorkingDirectory $run -WindowStyle Hidden -Wait -PassThru `
         -ArgumentList $arguments -RedirectStandardOutput "$log.out" -RedirectStandardError "$log.err"
    if ($p.ExitCode -ne $Exit) {
        $message = [IO.File]::ReadAllText("$log.err")
        throw "Step $script:step $Action returned $($p.ExitCode), expected $Exit. $message See $log.out"
    }
    Assert-TestCondition (!(Test-Path -LiteralPath "$backup\unfinished.txt")) 'Pending transaction after CLI exit.'
    Assert-TestCondition ((Get-TestDigest $save) -eq $saveHash) 'World changed.'
    Assert-TestCondition ((Get-TestDigest $foreign) -eq $otherHash) 'Unrelated file changed.'
    Write-Output ("PASS {0:00}  {1}  exit={2}" -f $script:step,$Action,$Exit)
}

# All deliberate faults operate exclusively on files copied into this run.
function Switch-TestByte([string]$Path) {
    if (![IO.Path]::GetFullPath($Path).StartsWith("$run\", [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe fault target.' }
    [IO.File]::SetAttributes($Path, [IO.FileAttributes]::Normal)
    $stream = [IO.File]::Open($Path, 'Open', 'ReadWrite', 'None')
    try {
        $stream.Position = $stream.Length - 1
        $last = $stream.ReadByte()
        $stream.Position = $stream.Length - 1
        $stream.WriteByte([byte]($last -bxor 1))
    } finally { $stream.Dispose() }
}
function Assert-ProfileState([string]$Mode) {
    if ($Mode -eq 'none') {
        Assert-TestCondition (![IO.File]::Exists($receipt) -and ![IO.File]::Exists($dll) -and
            ![IO.File]::Exists($settings) -and ![IO.File]::Exists("$win\licenses\ArkSplitscreen-LICENSE.txt")) 'Core files remain.'
        Assert-TestCondition ((Get-TestDigest $ini) -eq $iniHash) 'Engine.ini did not round-trip.'
    } else {
        Assert-TestCondition (([IO.File]::ReadAllLines($receipt))[1] -eq $Mode) 'Incorrect profile receipt.'
        Assert-TestCondition (([IO.File]::ReadAllLines($receipt))[4] -eq (Get-TestDigest $dll)) 'Wrong DLL hash.'
        Assert-TestCondition ([IO.File]::Exists($settings) -and [IO.File]::Exists("$win\licenses\ArkSplitscreen-LICENSE.txt")) 'Core installation incomplete.'
        Assert-TestCondition ([IO.File]::ReadAllText($ini) -ceq $enabled) 'Wrong Engine.ini content.'
    }
    foreach ($rel in $graphics.Keys) {
        if ($Mode -eq 'hsf') {
            Assert-TestCondition ((Get-TestDigest "$win\$rel") -eq $graphics[$rel]) "Wrong graphics file $rel"
        } else {
            Assert-TestCondition (![IO.File]::Exists("$win\$rel")) "Unexpected graphics file $rel"
        }
    }
    foreach ($name in 'ReShade.ini','ReShadePreset.ini') {
        Assert-TestCondition ([IO.File]::Exists("$win\$name") -eq ($Mode -eq 'hsf')) "Unexpected state of $name"
    }
}
function Assert-RepeatInstall([string]$Mode) {
    $receiptHash = Get-TestDigest $receipt
    $before = @(Get-ChildItem -LiteralPath $backup -Directory).Count
    Invoke-SetupTest $Mode
    Assert-ProfileState $Mode
    Assert-TestCondition ((Get-TestDigest $receipt) -eq $receiptHash -and
        @(Get-ChildItem -LiteralPath $backup -Directory).Count -eq $before) 'Repeat install was not a no-op.'
}

Invoke-SetupTest verify 1
Switch-TestByte $localExe
try { Invoke-SetupTest split 1 } finally { Switch-TestByte $localExe }
Assert-ProfileState none
Assert-TestCondition ((Get-TestDigest $localExe) -eq $clientHash) 'Mock EXE not restored.'
[IO.File]::WriteAllText($dll, 'foreign input')
Invoke-SetupTest split 1
Assert-TestCondition ([IO.File]::ReadAllText($dll) -ceq 'foreign input') 'Foreign XInput overwritten.'
[IO.File]::Move($dll, "$run\foreign-input.txt")
Assert-ProfileState none
Invoke-SetupTest split
Assert-ProfileState split
Invoke-SetupTest verify
Assert-RepeatInstall split
$cleanProfile = [IO.File]::ReadAllBytes($settings)
try {
    foreach ($bad in @("[Other]`nSeparateTransferProfiles=1", "[Settings]`nSeparateTransferProfiles=0`nSeparateTransferProfiles=1", "[Settings]`nSeparateTransferProfiles=0")) {
        [IO.File]::WriteAllText($settings, $bad)
        Invoke-SetupTest verify 1
        Assert-TestCondition ([IO.File]::ReadAllText($settings) -ceq $bad) 'Unexpected config rewrite.'
    }
} finally { [IO.File]::WriteAllBytes($settings, $cleanProfile) }
[IO.File]::Move($dll, "$run\missing-input.bin")
Invoke-SetupTest verify 1
Invoke-SetupTest split
Assert-ProfileState split
Invoke-SetupTest verify

# Force a sharing violation after Engine.ini has been restored by the first change.
$locked = [IO.File]::Open($dll, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read)
try { Invoke-SetupTest remove 1 } finally { $locked.Dispose() }
Assert-TestCondition (@(Get-ChildItem -LiteralPath $backup -Filter 'rolled-back.txt' -File -Recurse).Count -eq 1) 'No completed rollback.'
Assert-ProfileState split
Invoke-SetupTest verify
Invoke-SetupTest hsf 1 -WithoutConsent
[IO.File]::WriteAllText("$win\dxgi.dll", 'foreign graphics')
Invoke-SetupTest hsf 1
Assert-TestCondition ([IO.File]::ReadAllText("$win\dxgi.dll") -ceq 'foreign graphics') 'Foreign DXGI overwritten.'
[IO.File]::Move("$win\dxgi.dll", "$run\foreign-graphics.txt")
[IO.File]::WriteAllText("$win\unrelated.addon", 'foreign addon')
Invoke-SetupTest hsf 1
[IO.File]::Move("$win\unrelated.addon", "$run\foreign-addon.txt")
Assert-ProfileState split
foreach ($name in $packageNames) {
    $package = Join-Path $localPacks $name
    Switch-TestByte $package
    try { Invoke-SetupTest hsf 1 } finally { Switch-TestByte $package }
    Assert-ProfileState split
}
Invoke-SetupTest hsf
Assert-ProfileState hsf
Invoke-SetupTest verify
Assert-RepeatInstall hsf
[IO.File]::Move("$win\hsf.addon64", "$run\missing-addon.bin")
Invoke-SetupTest verify 1
Invoke-SetupTest hsf
Assert-ProfileState hsf
Invoke-SetupTest verify
Invoke-SetupTest split
Assert-ProfileState split
Invoke-SetupTest verify
Invoke-SetupTest hsf
Assert-ProfileState hsf
Invoke-SetupTest remove
Assert-ProfileState none

# Fresh graphics install, then emulate a UE rewrite before uninstall.
Invoke-SetupTest hsf
Assert-ProfileState hsf
$suffix = "[NewSection]`r`nKeepThis=1`r`n"
[IO.File]::WriteAllText($ini, $enabled + $suffix, $encoding)
Invoke-SetupTest remove
Assert-TestCondition ([IO.File]::ReadAllText($ini) -ceq ($initial + $suffix)) 'Lost new UE settings.'
$iniHash = Get-TestDigest $ini
Assert-ProfileState none
[void][IO.Directory]::CreateDirectory("$fixture\.egstore")
Invoke-SetupTest split 1
Assert-ProfileState none
Assert-TestCondition ((Get-TestDigest $localExe) -eq $clientHash) 'Mock client changed.'
Assert-TestCondition ((Get-TestDigest $sourceFile.FullName) -eq $clientHash) 'Source EXE changed.'
Write-Output "PASS $script:step CLI cases. Logs, the isolated mock tree and backups remain at $run"
