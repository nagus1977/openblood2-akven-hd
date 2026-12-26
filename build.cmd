@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The x64 Microsoft .NET Framework compiler is missing.
  exit /b 1
)
if not exist bin mkdir bin
if not exist bin exit /b 1
set "OPTIONS=/nologo /codepage:65001 /platform:x64 /warn:4 /warnaserror+ /optimize+ /debug- /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll"
set "FILES=Archives.cs Geometry.cs Conversion.cs MenuArt.cs Classic.cs Installer.cs Windows.cs Presets.cs Launcher.cs"
"%CSC%" %OPTIONS% /target:winexe /main:BloodHD.Program /win32manifest:app.manifest /out:bin\OpenBlood2-HD.exe %FILES%
if errorlevel 1 exit /b 1
if /I not "%~1"=="test" exit /b 0
"%CSC%" %OPTIONS% /target:exe /main:BloodHD.Tests /out:bin\Tests.exe %FILES% Tests.cs
if errorlevel 1 exit /b 1
bin\Tests.exe
exit /b %errorlevel%
