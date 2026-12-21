@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Microsoft .NET Framework 4.8 is required.
    goto failed
)
if not exist bin mkdir bin
if not exist bin goto failed
set "FLAGS=/nologo /platform:anycpu /langversion:5 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Security.dll /r:System.Web.Extensions.dll"
echo Building Nema 1.2 and running offline checks...
"%CSC%" %FLAGS% /target:exe /out:bin\Checks.exe src\*.cs tests\*.cs
if errorlevel 1 goto failed
bin\Checks.exe --test
if errorlevel 1 goto failed
"%CSC%" %FLAGS% /target:winexe /out:bin\Nema.exe src\*.cs tests\*.cs
if errorlevel 1 goto failed
echo Ready: bin\Nema.exe
popd
exit /b 0
:failed
echo Nema build or verification failed.
popd
exit /b 1
