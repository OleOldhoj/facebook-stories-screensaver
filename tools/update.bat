@echo off
setlocal
title Update Facebook Stories screensaver
cd /d "%~dp0"
set "SYS=%SystemRoot%\System32"
set "REPO=https://github.com/OleOldhoj/facebook-stories-screensaver"
set "SCR=%~dp0FacebookStories.scr"
set "TMPD=%TEMP%\fbstories-update"
set "FAILED="
if not exist "%TMPD%" mkdir "%TMPD%"

echo [1/4] Getting the newest code...
if exist "src\.git" goto pull
"%SYS%\where.exe" git >nul 2>&1
if errorlevel 1 goto codezip
if exist "src" goto codezip
git clone "%REPO%.git" src
if errorlevel 1 set "FAILED=%FAILED% code"
goto build
:pull
git -C src pull --ff-only
if errorlevel 1 set "FAILED=%FAILED% code"
goto build
:codezip
rem No git: download the code as a zip
"%SYS%\curl.exe" -fsSL -o "%TMPD%\code.zip" "%REPO%/archive/refs/heads/main.zip"
if errorlevel 1 goto codefail
if not exist "src" mkdir "src"
"%SYS%\tar.exe" -xf "%TMPD%\code.zip" --strip-components=1 -C "src"
if not errorlevel 1 goto build
:codefail
set "FAILED=%FAILED% code"

:build
echo [2/4] Compiling the screensaver...
set "NET=%ProgramFiles%\dotnet\dotnet.exe"
call :hassdk
if not errorlevel 1 goto compile
echo       Installing the free .NET 8 SDK from Microsoft. This happens once. Say Yes if Windows asks.
winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
call :hassdk
if errorlevel 1 goto buildfail
:compile
if not exist "src\FacebookStories.csproj" goto buildfail
"%NET%" build "src\FacebookStories.csproj" -c Release --nologo -v quiet
if errorlevel 1 goto buildfail
"%SYS%\taskkill.exe" /f /im FacebookStories.scr >nul 2>&1
"%SYS%\timeout.exe" /t 1 /nobreak >nul 2>&1
copy /y "src\bin\Release\net48\FacebookStories.exe" "%SCR%" >nul
if errorlevel 1 goto buildfail
goto data
:buildfail
echo       Could not compile. The screensaver you already have is kept.
set "FAILED=%FAILED% compile"

:data
echo [3/4] Getting data from your Facebook Pages...
rem Runs a copy named .exe, so Windows passes the /i on instead of starting the show
if not exist "%SCR%" goto install
copy /y "%SCR%" "%TMPD%\FacebookStories.exe" >nul
start "" /wait "%TMPD%\FacebookStories.exe" /i "%~dp0index.html"
if errorlevel 1 set "FAILED=%FAILED% page-data"

:install
echo [4/4] Installing the screensaver...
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
