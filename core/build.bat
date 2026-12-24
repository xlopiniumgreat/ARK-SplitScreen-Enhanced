@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if /I "%VSCMD_ARG_TGT_ARCH%"=="x64" goto compile
set "findvs=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%findvs%" goto novs
for /f "tokens=*" %%I in ('"%findvs%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath') do set "rootvs=%%I"
if not defined rootvs goto novs
call "%rootvs%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
:compile
if not exist build mkdir build
set "opts=/nologo /O2 /MT /W4 /WX /EHsc /std:c++17 /utf-8 /I. /Fobuild\"
cl %opts% /LD src\dllmain.cpp /Fdbuild\ /link /Brepro /DEF:src\xinput1_3.def /OUT:build\xinput1_3.dll /IMPLIB:build\xinput1_3.lib /PDB:build\xinput1_3.pdb /PDBALTPATH:xinput1_3.pdb /DEBUG /INCREMENTAL:NO /OPT:REF kernel32.lib user32.lib || exit /b 2
if /I not "%~1"=="test" exit /b 0
python -B tools\extract_test_parts.py || exit /b 3
for %%T in (slots_test layout_test cave_test transfer_intro_test fog_texture_test client_guard_test) do (
    cl %opts% tests\%%T.cpp /Febuild\%%T.exe || exit /b 4
    build\%%T.exe || exit /b 5
    if "%%T"=="slots_test" build\slots_test.exe reverse || exit /b 6
)
dumpbin /nologo /exports /dependents build\xinput1_3.dll || exit /b 7
exit /b 0
:novs
echo Install MSVC x64 C++ Build Tools, or run from an x64 Developer Command Prompt.
exit /b 1
