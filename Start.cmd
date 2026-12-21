@echo off
setlocal
pushd "%~dp0" || exit /b 1
if exist bin\Nema.exe goto launch
call build.cmd
if errorlevel 1 (
    pause
    popd
    exit /b 1
)
:launch
start "" "bin\Nema.exe"
popd
