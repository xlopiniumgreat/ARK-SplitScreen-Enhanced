# Windows, NVIDIA RTX, all ARK and HSF processes closed. No downloads.
# Run only after reviewing the HSF license. These tests pass --accept-hsf.
# Both installers run hidden. ShooterGame.exe is only copied and hashed.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Wizard,
    [Parameter(Mandatory)][string]$Previous,
    [Parameter(Mandatory)][string]$Client,
    [Parameter(Mandatory)][string]$Packages,
    [Parameter(Mandatory)][string]$Scratch
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-TestCondition([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}
function Get-TestDigest([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}
function Get-TestInstaller([string]$Path, [string]$Version) {
    $item = Get-Item -LiteralPath $Path
    Assert-TestCondition (!$item.PSIsContainer -and $item.Extension -eq '.exe' -and
        $item.Name -ne 'ShooterGame.exe' -and $item.VersionInfo.ProductName -eq 'ARK SplitScreen Enhanced' -and
        $item.VersionInfo.FileVersion -eq $Version) "Expected ARK SplitScreen Enhanced installer $Version."
    $item.FullName
}
$currentSetup = Get-TestInstaller $Wizard '0.2.1.0'
$oldVersion = (Get-Item -LiteralPath $Previous).VersionInfo.FileVersion
Assert-TestCondition ($oldVersion -in '0.1.0.0','0.2.0.0') 'Supply a 0.1.0 or 0.2.0 installer.'
$oldSetup = Get-TestInstaller $Previous $oldVersion
$clientFile = Get-Item -LiteralPath $Client
$packageDir = Get-Item -LiteralPath $Packages
$clientHash = '9BC401417A776C5244A1B0B3255DC3AF4A9D73E3F5C1BA96228FBE3FB1A43477'
$oldDllHash = if ($oldVersion -eq '0.2.0.0') {
    '87584D094829B4CFDDA88E2ADC4AFA5441B59661854BE6E55A71EB35924D99E9'
} else { '64958D4655D3ADD0C4AE4BCF8207B09EBAE077EEA15EE15A52DCDBF37BE51769' }
Assert-TestCondition (!$clientFile.PSIsContainer -and $clientFile.Name -eq 'ShooterGame.exe' -and
    (Get-TestDigest $clientFile.FullName) -eq $clientHash) 'Supply a known Steam 358.26 client copy.'
Assert-TestCondition $packageDir.PSIsContainer 'Supply a local package directory.'

$scratchRoot = (New-Item -ItemType Directory -Force -Path $Scratch).FullName
$run = (New-Item -ItemType Directory -Path (Join-Path $scratchRoot ('migration-' + [Guid]::NewGuid().ToString('N').Substring(0,12)))).FullName
Write-Output "Retained test artifacts: $run"
$localPacks = (New-Item -ItemType Directory -Path "$run\Packages").FullName
foreach ($name in 'HSF-0.13.zip','ReShade_Setup_6.8.0_Addon.exe','iMMERSE.zip') {
    [IO.File]::Copy((Join-Path $packageDir.FullName $name), "$localPacks\$name")
}
$initial = "[/Script/EngineSettings.GameMapsSettings]`r`n  bUseSplitscreen = False ; previous`r`n[Other]`r`nKeep=42"
$script:step = 0

# Read-only operations must leave every file, directory and last-write time intact.
# After uninstall, compare file contents only and allow retained transaction backups.
function Get-TreeState($Tree, [switch]$ContentsOnly) {
    $rows = foreach ($item in Get-ChildItem -LiteralPath $Tree.Root -Recurse -Force | Sort-Object FullName) {
        $relative = $item.FullName.Substring($Tree.Root.Length + 1)
        if ($ContentsOnly -and ($item.PSIsContainer -or $relative.StartsWith('ShooterGame\ARK-SplitScreen-Backup\'))) { continue }
        $digest = if ($item.PSIsContainer) { 'dir' } else { Get-TestDigest $item.FullName }
        # A parent directory listing can cache a timestamp from before the receipt was committed.
        # Query the child directly on both sides of the comparison.
        $time = if (!$ContentsOnly) { $item.Refresh(); $item.LastWriteTimeUtc.Ticks }
        "$relative|$digest|$time"
    }
    $rows -join "`n"
}
function New-TestTree([string]$Name, $PairFrom, [switch]$ForeignGraphics, [switch]$ForeignInput) {
    $root = (New-Item -ItemType Directory -Path "$run\$Name").FullName
    $sg = "$root\ShooterGame"
    $win = "$sg\Binaries\Win64"
    $config = "$sg\Saved\Config\WindowsNoEditor"
    $profiles = "$sg\Saved\LocalProfiles"
    $saves = "$sg\Saved\SavedArksLocal"
    foreach ($path in $win,$config,$profiles,$saves,"$sg\Content") {
        [void][IO.Directory]::CreateDirectory($path)
    }
    [IO.File]::Copy($clientFile.FullName, "$win\ShooterGame.exe")
    [IO.File]::WriteAllText("$sg\ShooterGame.uproject", '{"FileVersion":3}')
    [IO.File]::WriteAllText("$config\Engine.ini", $initial, [Text.UTF8Encoding]::new($true))
    $protected = @{}
    foreach ($file in "$saves\TheIsland.ark","$profiles\PlayerLocalData.arkprofile","$profiles\P2_LocalArkData.arkprofile") {
        [IO.File]::WriteAllBytes($file, [Guid]::NewGuid().ToByteArray())
        $protected[$file] = Get-TestDigest $file
    }
    if ($PairFrom) {
        foreach ($file in 'xinput1_3.dll','ArkSplitscreen.ini') {
            [IO.File]::Copy("$($PairFrom.Win)\$file", "$win\$file")
        }
    }
    if ($ForeignInput) { [IO.File]::WriteAllBytes("$win\xinput1_3.dll", [Guid]::NewGuid().ToByteArray()) }
    if ($ForeignGraphics) {
        [IO.File]::WriteAllText("$win\dxgi.dll", 'Unmanaged graphics')
        $protected["$win\dxgi.dll"] = Get-TestDigest "$win\dxgi.dll"
    }
    $tree = [pscustomobject]@{
        Name = $Name; Root = $root; Win = $win; Ini = "$config\Engine.ini"
        Backup = "$sg\ARK-SplitScreen-Backup"; Protected = $protected; Original = ''
    }
    $tree.Original = Get-TreeState $tree -ContentsOnly
    $tree
}
function Invoke-SetupCase($Tree, [string]$Action, [int]$Exit = 0, [string]$Language = 'en',
                          [switch]$Old, [switch]$AcceptImport) {
    $script:step++
    $log = Join-Path $run ('{0:00}-{1}-{2}-{3}' -f $script:step,$Tree.Name,$Action,$Language)
    $argsText = '--action {0} --game "{1}" --packages "{2}"' -f $Action,$Tree.Root,$localPacks
    $exe = if ($Old) { $oldSetup } else { $currentSetup }
    if (!$Old) { $argsText += " --lang $Language" }
    if ($Action -eq 'hsf') { $argsText += ' --accept-hsf' }
    if ($AcceptImport) { $argsText += ' --accept-import' }
    $readOnly = $Exit -ne 0 -or $Action -in 'diagnose','verify'
    if ($readOnly) { $before = Get-TreeState $Tree }
    $process = Start-Process -FilePath $exe -WorkingDirectory $run -WindowStyle Hidden -Wait -PassThru `
        -ArgumentList $argsText -RedirectStandardOutput "$log.out" -RedirectStandardError "$log.err"
    $script:lastOutput = [IO.File]::ReadAllText("$log.out")
    if ($process.ExitCode -ne $Exit) {
        $message = [IO.File]::ReadAllText("$log.err")
        throw "Step $script:step $Action returned $($process.ExitCode), expected $Exit. $message See $log.out"
    }
    if ($readOnly) {
        $after = Get-TreeState $Tree
        if ($after -cne $before) {
            $diff = Compare-Object ($before -split "`n") ($after -split "`n") -CaseSensitive | Out-String
            throw "Unexpected write at step $script:step.$diff"
        }
    }
    foreach ($file in $Tree.Protected.Keys) {
        Assert-TestCondition ((Get-TestDigest $file) -eq $Tree.Protected[$file]) "Protected file changed: $file"
    }
    Assert-TestCondition (![IO.File]::Exists("$($Tree.Backup)\unfinished.txt")) 'Pending transaction.'
    Write-Output ("PASS {0:00}  {1} {2}  exit={3}" -f $script:step,$Tree.Name,$Action,$Exit)
}
function Assert-Installed($Tree, [string]$Mode) {
    $receipt = [IO.File]::ReadAllLines("$($Tree.Backup)\current.txt")
    Assert-TestCondition ($receipt[0] -eq 'ARK-SSE/2' -and $receipt[7] -eq '0.2.1' -and $receipt[4] -ne $oldDllHash) 'Upgrade did not replace the core.'
    Assert-TestCondition ($receipt[1] -eq $Mode -and $receipt[4] -eq (Get-TestDigest "$($Tree.Win)\xinput1_3.dll")) 'Incorrect receipt.'
    Assert-TestCondition ([IO.File]::ReadAllText($Tree.Ini) -ceq $initial.Replace('False','True')) 'Unexpected Engine.ini.'
    Assert-TestCondition ([IO.File]::Exists("$($Tree.Win)\hsf.addon64") -eq ($Mode -eq 'hsf')) 'Wrong graphics profile.'
    Invoke-SetupCase $Tree verify
}
function Test-Removal($Tree) {
    Invoke-SetupCase $Tree remove
    Assert-TestCondition (![IO.File]::Exists("$($Tree.Backup)\current.txt")) 'Active receipt after uninstall.'
    Assert-TestCondition ((Get-TreeState $Tree -ContentsOnly) -ceq $Tree.Original) "Files not restored in $($Tree.Name)."
}

# Produce a genuine managed pair via the previous wizard. Only the DLL and INI
# cross into the unmanaged fixtures, never the receipt or transaction directory.
$split = New-TestTree 'Managed split'
Invoke-SetupCase $split split -Old
Assert-TestCondition ((Get-TestDigest "$($split.Win)\xinput1_3.dll") -eq $oldDllHash) 'Unexpected old DLL.'
Invoke-SetupCase $split verify
if ($oldVersion -eq '0.2.0.0') {
    # Never accept a current core with a stale version label or vice versa.
    $receipt = "$($split.Backup)\current.txt"
    $raw = [IO.File]::ReadAllBytes($receipt)
    try {
        $fake = [Text.Encoding]::UTF8.GetString($raw).Replace('0.2.0','0.2.1')
        [IO.File]::WriteAllText($receipt,$fake,[Text.UTF8Encoding]::new($false))
        Invoke-SetupCase $split split 1
    } finally { [IO.File]::WriteAllBytes($receipt,$raw) }

    # Import with 0.2.0, upgrade with the current wizard, then restore the
    # unmanaged pair including its exact original preset and foreign graphics.
    $upgradedImport = New-TestTree 'Managed import' $split -ForeignGraphics
    Invoke-SetupCase $upgradedImport import -Old -AcceptImport
    Invoke-SetupCase $upgradedImport split
    Assert-Installed $upgradedImport split
    Test-Removal $upgradedImport
}
$unknown = New-TestTree 'Unknown' $split -ForeignInput
Invoke-SetupCase $unknown import 1 -AcceptImport

$manual = New-TestTree 'Manual DXGI' $split -ForeignGraphics
Invoke-SetupCase $manual import 1
Invoke-SetupCase $manual split 1
Invoke-SetupCase $manual import -AcceptImport
Assert-Installed $manual split
Assert-TestCondition ([IO.File]::ReadAllText("$($manual.Win)\ArkSplitscreen.ini").Contains('FixFogTexture=1')) 'Missing fog fix on import.'
Invoke-SetupCase $manual split
Invoke-SetupCase $manual hsf 1
Test-Removal $manual

$clean = New-TestTree 'Manual switch' $split
Invoke-SetupCase $clean import -AcceptImport
Assert-Installed $clean split
Invoke-SetupCase $clean hsf
Assert-Installed $clean hsf
Invoke-SetupCase $clean split
Assert-Installed $clean split
Test-Removal $clean

# Edit the previous installation as a user would. Upgrading must not
# overwrite preferences or reset the original Engine.ini backup.
$hsf = New-TestTree 'Managed HSF'
Invoke-SetupCase $hsf hsf -Old
foreach ($mode in 'split','hsf') {
    $tree = if ($mode -eq 'hsf') { $hsf } else { $split }
    $ini = "$($tree.Win)\ArkSplitscreen.ini"
    $text = [IO.File]::ReadAllText($ini)
    Assert-TestCondition ($text.Contains('SwapGamepads=1')) 'Unexpected old preset.'
    [IO.File]::WriteAllText($ini, $text.Replace('SwapGamepads=1','SwapGamepads=0'))
    $custom = @{}
    $custom[$ini] = Get-TestDigest $ini
    if ($mode -eq 'hsf') {
        foreach ($name in 'HSF.ini','ReShade.ini','ReShadePreset.ini') {
            $path = "$($tree.Win)\$name"
            [IO.File]::AppendAllText($path, "`r`n[MigrationTest]`r`nKeepPreference=42`r`n")
            $custom[$path] = Get-TestDigest $path
        }
    }
    Invoke-SetupCase $tree $mode
    Assert-Installed $tree $mode
    foreach ($path in $custom.Keys) {
        Assert-TestCondition ((Get-TestDigest $path) -eq $custom[$path]) "Overwritten preference: $path"
    }
    if ($mode -eq 'hsf') {
        $reports = @()
        foreach ($lang in 'en','ru','ja','zh-Hans','ko','es','pt-BR') {
            Invoke-SetupCase $tree diagnose -Language $lang
            Assert-TestCondition ($script:lastOutput.Contains('SplitScreen') -and $script:lastOutput.Contains('HSF')) "Missing profile information ($lang)."
            Assert-TestCondition ($reports -cnotcontains $script:lastOutput) "Duplicate report language ($lang)."
            $reports += $script:lastOutput
        }
    }
    Test-Removal $tree
}
Assert-TestCondition ((Get-TestDigest $clientFile.FullName) -eq $clientHash) 'Source EXE changed.'
Write-Output "PASS $script:step migration cases. Mock trees, backups and logs remain at $run"
