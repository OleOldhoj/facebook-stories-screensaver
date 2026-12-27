@echo off
rem Run "git pull" first, then this: compiles the screensaver, writes index.html, installs it.
setlocal
title Update Facebook Stories screensaver
cd /d "%~dp0"
set "SYS=%SystemRoot%\System32"
set "SCR=%~dp0FacebookStories.scr"
set "TMPD=%TEMP%\fbstories-update"
set "FAILED="
if not exist "%TMPD%" mkdir "%TMPD%"

echo [1/3] Compiling the screensaver...
set "NET=%ProgramFiles%\dotnet\dotnet.exe"
call :hassdk
if not errorlevel 1 goto compile
echo       Installing the free .NET 8 SDK from Microsoft. This happens once. Say Yes if Windows asks.
winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
call :hassdk
if errorlevel 1 goto buildfail
:compile
"%NET%" build FacebookStories.csproj -c Release --nologo -v quiet
if errorlevel 1 goto buildfail
"%SYS%\taskkill.exe" /f /im FacebookStories.scr >nul 2>&1
"%SYS%\timeout.exe" /t 1 /nobreak >nul 2>&1
copy /y "bin\Release\net48\FacebookStories.exe" "%SCR%" >nul
if errorlevel 1 goto buildfail
goto data
:buildfail
echo       Could not compile. The screensaver you already have is kept.
set "FAILED=%FAILED% compile"

:data
echo [2/3] Getting data from your Facebook Pages...
rem Runs a copy named .exe, so Windows passes the /i on instead of starting the show
if not exist "%SCR%" goto install
copy /y "%SCR%" "%TMPD%\FacebookStories.exe" >nul
start "" /wait "%TMPD%\FacebookStories.exe" /i "%~dp0index.html"
if errorlevel 1 set "FAILED=%FAILED% page-data"

:install
echo [3/3] Installing the screensaver...
if not exist "%SCR%" goto done
"%SYS%\reg.exe" query "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE 2>nul | "%SYS%\find.exe" /i "%SCR%" >nul
if not errorlevel 1 goto done
echo       Choose the wait time in the window that opens, then click OK.
start "" "%SYS%\rundll32.exe" desk.cpl,InstallScreenSaver %SCR%

:done
echo.
if defined FAILED echo NOT everything worked. Failed:%FAILED%
if not defined FAILED echo Done. Everything is up to date.
pause
exit /b

:hassdk
if not exist "%NET%" exit /b 1
"%NET%" --list-sdks | "%SYS%\findstr.exe" /r "^[0-9]" >nul
exit /b
