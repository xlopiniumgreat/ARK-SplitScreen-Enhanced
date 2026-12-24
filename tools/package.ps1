# Package only reviewed inputs. Run build.ps1 -RebuildCore -Tests first.
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=(Get-Item -LiteralPath "$PSScriptRoot\..").FullName
$target="$root\out\release"
$exe='out\ARK-SplitScreen-Setup.exe'
$version='0.2.1'
if ((Get-Item -LiteralPath "$root\$exe").VersionInfo.FileVersion -ne "$version.0"){throw 'Wrong or missing setup build.'}
$null=New-Item -ItemType Directory -Force -Path $target
if ((Get-Item -LiteralPath "$root\out").LinkType -or (Get-Item -LiteralPath $target).LinkType){throw 'Use regular output directories.'}

$docs=@('README.md','README-RU.md','TECHNICAL.md','TECHNICAL-RU.md','TEST-RU.md','CHANGELOG.md',
    'LICENSE','core\LICENSE','assets\ReShade-LICENSE.md','NOTICE.md','SECURITY.md','CONTRIBUTING.md','docs\setup-ru.png','docs\setup-en.png')
$docs+=@('CITATION.cff','docs\README.md','docs\the-island-split-screen.jpg','docs\split-screen-hsf.jpg',
    'docs\hsf-sessions.svg','docs\hsf-sessions.csv',
    'docs\split-screen-pc.md','docs\two-controllers.md','docs\player-two-join-crash.md','docs\vertical-split-screen.md',
    'docs\inventory-input.md','docs\cave-black-screen.md','docs\character-transfer.md','docs\aquatica-support.md',
    'docs\frame-generation.md','docs\hsf-fps.svg','docs\hsf-latency.svg','docs\hsf-samples.csv')
$sources=$docs+@('.gitignore','.gitattributes','app.manifest','build.ps1',
    'docs\_config.yml','docs\_data\guides.yml','docs\_layouts\default.html','docs\index.html',
    'docs\guides.css','docs\split.svg','docs\sitemap.xml','docs\llms.txt',
    'locales\en.tsv','locales\ja.tsv','locales\zh-Hans.tsv','locales\ko.tsv','locales\es.tsv','locales\pt-BR.tsv',
    'tests\check_locales.py',
    'Program.cs','SetupWindow.cs','Disk.cs','Engine.cs','I18n.cs','EngineIni.cs','Migration.cs','Diagnostics.cs','Graphics.cs',
    'assets\setup.ico','assets\ReShade.ini','assets\ReShadePreset.ini','assets\graphics.tsv',
    'core\build.bat','core\build\ArkSplitscreen.ini','core\src\CaveLighting.inc','core\src\ClientGuard.inc',
    'core\src\dllmain.cpp','core\src\InventoryInput.inc','core\src\Profiles.inc','core\src\TransferIntro.inc','core\src\FogTexture.inc','core\src\xinput1_3.def',
    'core\tests\cave_test.cpp','core\tests\client_guard_test.cpp','core\tests\layout_test.cpp','core\tests\slots_test.cpp',
    'core\tests\transfer_intro_test.cpp','core\tests\fog_texture_test.cpp','core\tools\check_client.py','core\tools\extract_test_parts.py',
    'tests\Deploy.ps1','tests\EngineIniTests.cs','tests\Migration.ps1','tests\SetupTests.cs','tools\graphics_manifest.py','tools\package.ps1',
    '.github\ISSUE_TEMPLATE\bug-report.yml','.github\ISSUE_TEMPLATE\client-compatibility.yml',
    '.github\PULL_REQUEST_TEMPLATE.md','.github\workflows\windows.yml')
function New-ReviewedPackage([string]$Suffix,[string[]]$Files){
    $name="ARK-SplitScreen-Enhanced-$version-$Suffix.zip"
    $filePath="$target\$name"
    $stage="$target\$([guid]::NewGuid()).tmp"
    $zip=[IO.Compression.ZipFile]::Open($stage,[IO.Compression.ZipArchiveMode]::Create)
    try{
        foreach ($file in $Files) {
            $item=Get-Item -LiteralPath "$root\$file" -Force
            if ($item.LinkType -or $item.PSIsContainer -or $item.Length -eq 0){throw "Invalid entry $file"}
            $entry=if ($file -eq $exe){$item.Name}else{$file.Replace('\','/')}
            $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$item.FullName,"ARK-SplitScreen-Enhanced/$entry")
        }
    }finally{$zip.Dispose()}
    $zip=[IO.Compression.ZipFile]::OpenRead($stage)
    try{
        if ($zip.Entries.Count -ne $Files.Count){throw 'File count mismatch'}
        for ($i=0;$i -lt $Files.Count;$i++) {
            $stream=$zip.Entries[$i].Open()
            try { $sha=(Get-FileHash -InputStream $stream).Hash }finally{ $stream.Dispose() }
            if($sha -ne (Get-FileHash -LiteralPath "$root\$($Files[$i])").Hash){throw 'ZIP content mismatch'}
        }
    }finally{$zip.Dispose()}
    if(Test-Path -LiteralPath $filePath){
        if((Get-Item -LiteralPath $filePath).LinkType){throw 'Unsafe target'}
        [IO.File]::Replace($stage,$filePath,[System.Management.Automation.Language.NullString]::Value)
    }else{[IO.File]::Move($stage,$filePath)}
    (Get-FileHash -LiteralPath $filePath).Hash.ToLowerInvariant()+'  '+$name
}
$lines=@(New-ReviewedPackage 'win64' ($docs+@($exe)))
$lines+=@(New-ReviewedPackage 'source' $sources)
$shaPath="$target\SHA256.txt"
if((Test-Path -LiteralPath $shaPath) -and (Get-Item -LiteralPath $shaPath).LinkType){throw 'Unsafe checksum file'}
$lines | Set-Content -LiteralPath $shaPath -Encoding ASCII
$lines
