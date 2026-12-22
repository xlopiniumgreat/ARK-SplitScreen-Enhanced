param([switch]$RebuildCore, [switch]$Tests)
$ErrorActionPreference='Stop'
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $compiler)){throw 'Install .NET Framework 4.8 (x64)'}
Push-Location -LiteralPath $PSScriptRoot
try {
    if($RebuildCore -or !(Test-Path -LiteralPath 'core\build\xinput1_3.dll')){
        & '.\core\build.bat' test
        if($LASTEXITCODE){throw 'Core build failed'}
    }
    $null=New-Item -ItemType Directory -Force -Path 'out'
    $common=@('/nologo','/langversion:5','/optimize+','/platform:x64','/warnaserror+','/codepage:65001')
    if($Tests){
        & python -B 'tests\check_locales.py'
        if($LASTEXITCODE){throw 'Localization checks failed'}
        & $compiler @common '/out:out\EngineIniTests.exe' 'EngineIni.cs' 'tests\EngineIniTests.cs'
        if($LASTEXITCODE){throw 'Test build failed'}
        & '.\out\EngineIniTests.exe'
        if($LASTEXITCODE){throw 'INI checks failed'}
    }
    $options=@('/target:winexe','/win32manifest:app.manifest','/out:out\ARK-SplitScreen-Setup.exe',
        '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Management.dll','/r:System.IO.Compression.dll',
        '/resource:core\build\xinput1_3.dll,xinput1_3.dll','/resource:core\build\ArkSplitscreen.ini,ArkSplitscreen.ini',
        '/resource:core\LICENSE,SplitScreen-LICENSE.txt','/resource:assets\graphics.tsv,graphics.tsv',
        '/resource:assets\ReShade-LICENSE.md,ReShade-LICENSE.md','/resource:assets\ReShade.ini,ReShade.ini',
        '/resource:assets\ReShadePreset.ini,ReShadePreset.ini')
    foreach($code in 'en','ja','zh-Hans','ko','es','pt-BR'){
        $options+="/resource:locales\$code.tsv,locales.$code.tsv"
    }
    if(Test-Path -LiteralPath 'assets\setup.ico'){$options+='/win32icon:assets\setup.ico'}
    $files=@('Program.cs','Engine.cs','Disk.cs','EngineIni.cs','Graphics.cs','SetupWindow.cs','I18n.cs','Migration.cs','Diagnostics.cs')
    & $compiler @common @options @files
    if($LASTEXITCODE){throw 'Installer build failed'}
    if($Tests){
        $testOptions=@($options|Where-Object {$_ -notmatch '^/(out|target|win32manifest|win32icon):'})
        & $compiler @common @testOptions '/main:ArkSetup.SetupTests' '/out:out\SetupTests.exe' @files 'tests\SetupTests.cs'
        if($LASTEXITCODE){throw 'Offline tests did not build'}
        & '.\out\SetupTests.exe'
        if($LASTEXITCODE){throw 'Offline tests failed'}
    }
    Get-FileHash -LiteralPath 'out\ARK-SplitScreen-Setup.exe'
}finally{Pop-Location}
