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
if not exist ".git" goto codezip
"%SYS%\where.exe" git >nul 2>&1
if errorlevel 1 goto codezip
git pull --ff-only
if errorlevel 1 set "FAILED=%FAILED% code"
goto app
:codezip
"%SYS%\curl.exe" -fsSL -o "%TMPD%\code.zip" "%REPO%/archive/refs/heads/main.zip"
if errorlevel 1 goto codefail
if not exist "code" mkdir "code"
"%SYS%\tar.exe" -xf "%TMPD%\code.zip" --strip-components=1 -C "code"
if errorlevel 1 goto codefail
echo       Saved in %~dp0code
goto app
:codefail
set "FAILED=%FAILED% code"

:app
echo [2/4] Getting the newest screensaver...
del /q "%TMPD%\FacebookStories.scr" >nul 2>&1
"%SYS%\curl.exe" -fsSL -o "%TMPD%\app.zip" "%REPO%/releases/latest/download/FacebookStoriesScreensaver.zip"
if errorlevel 1 goto appfail
"%SYS%\tar.exe" -xf "%TMPD%\app.zip" -C "%TMPD%"
if not exist "%TMPD%\FacebookStories.scr" goto appfail
"%SYS%\taskkill.exe" /f /im FacebookStories.scr >nul 2>&1
"%SYS%\timeout.exe" /t 1 /nobreak >nul 2>&1
copy /y "%TMPD%\FacebookStories.scr" "%SCR%" >nul
if errorlevel 1 goto appfail
goto data
:appfail
set "FAILED=%FAILED% screensaver"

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
