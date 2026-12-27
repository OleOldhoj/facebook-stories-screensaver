@echo off
rem Run "git pull" first, then this: compiles the screensaver, writes index.html, installs it.
setlocal
title Build everything: Facebook Stories screensaver
cd /d "%~dp0"
if not exist "app\FacebookStories.csproj" (
  echo The folder "app" is missing next to this file. Run "git pull" and try again.
  pause
  exit /b 1
)
set "SYS=%SystemRoot%\System32"
set "APP=%~dp0app"
set "SCR=%~dp0app\FacebookStories.scr"
set "OLDSCR=%~dp0FacebookStories.scr"
set "TMPD=%TEMP%\fbstories-update"
set "LOG=%TMPD%\log.txt"
set "OUT=%TMPD%\output.txt"
set "FAILED="

echo.
echo  FACEBOOK STORIES SCREENSAVER: BUILD EVERYTHING
echo.
echo  This will:
echo    1. Compile the screensaver from the code in this folder.
echo       The first time it also downloads the free .NET 8 SDK from Microsoft, about 300 MB.
echo    2. Get followers and newest posts from your Facebook Pages,
echo       write them to index.html and open it in your browser.
echo    3. Install the screensaver in Windows, if it is not installed yet.
echo.
echo  Everything else is in the folder "app", which is hidden to keep this folder tidy.
echo.
echo  A running screensaver is closed. The log is sent to groupdash.fullstackpartner.com,
echo  unless "Send the log" is off in the screensaver's settings.
echo.
echo  Run "git pull" first to get the newest code.
echo.
echo  Press SPACE to continue, or close this window to stop.
pause >nul
echo.

if not exist "%TMPD%" mkdir "%TMPD%"

>"%LOG%" echo ==== BuildEverything.bat %DATE% %TIME% ====
ver >>"%LOG%"
echo [1/3] Compiling the screensaver...
set "NETDIR=%LOCALAPPDATA%\Microsoft\dotnet"
call :hassdk
if not errorlevel 1 goto compile
echo       Downloading the free .NET 8 SDK from Microsoft, about 300 MB. This happens once.
echo       It can take several minutes. Please wait...
"%SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol='Tls12'; $f=Join-Path $env:TMPD 'dotnet-install.ps1'; Invoke-WebRequest -UseBasicParsing 'https://dot.net/v1/dotnet-install.ps1' -OutFile $f; & $f -Channel 8.0 -InstallDir $env:NETDIR -NoPath" >"%OUT%" 2>&1
type "%OUT%"
type "%OUT%" >>"%LOG%"
call :hassdk
if errorlevel 1 goto buildfail
:compile
"%NET%" build "%APP%\FacebookStories.csproj" -c Release --nologo -v quiet >"%OUT%" 2>&1
set "CODE=%ERRORLEVEL%"
type "%OUT%"
type "%OUT%" >>"%LOG%"
if not "%CODE%"=="0" goto buildfail
"%SYS%\taskkill.exe" /f /im FacebookStories.scr >nul 2>&1
"%SYS%\timeout.exe" /t 1 /nobreak >nul 2>&1
copy /y "%APP%\bin\Release\net48\FacebookStories.exe" "%SCR%" >"%OUT%" 2>&1
if errorlevel 1 goto copyfail
goto data
:copyfail
type "%OUT%"
type "%OUT%" >>"%LOG%"
:buildfail
echo       Could not compile. The screensaver you already have is kept.
set "FAILED=%FAILED% compile"

:data
call :sendlog
echo [2/3] Getting data from your Facebook Pages...
rem Runs a copy named .exe, so Windows passes the /i on instead of starting the show
if not exist "%SCR%" goto install
copy /y "%SCR%" "%TMPD%\FacebookStories.exe" >nul
start "" /wait "%TMPD%\FacebookStories.exe" /i "%APP%\index.html"
if errorlevel 1 set "FAILED=%FAILED% page-data"

:install
echo [3/3] Installing the screensaver...
if not exist "%SCR%" goto done
call :installed "%SCR%"
if not errorlevel 1 goto tidy
rem Installed from the place it had before: only the address changes
call :installed "%OLDSCR%"
if errorlevel 1 goto ask
"%SYS%\reg.exe" add "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE /t REG_SZ /d "%SCR%" /f >nul
goto tidy
:ask
echo       Choose the wait time in the window that opens, then click OK.
start "" "%SYS%\rundll32.exe" desk.cpl,InstallScreenSaver %SCR%

:tidy
rem What earlier versions left in this folder goes to app\old
if not exist "%APP%\old" mkdir "%APP%\old"
for %%F in (FacebookStories.scr index.html pages-data.js log.txt log.old.txt bin obj src code) do if exist "%%F" move /y "%%F" "%APP%\old\" >nul 2>&1

:done
for %%F in (app .github .gitignore) do if exist "%%F" "%SYS%\attrib.exe" +h "%%F"
echo.
if defined FAILED echo NOT everything worked. Failed:%FAILED%
if defined FAILED >>"%LOG%" echo BuildEverything.bat FAILED:%FAILED%
if not defined FAILED >>"%LOG%" echo BuildEverything.bat OK
if not defined FAILED echo Done. Everything is up to date.
call :sendlog
pause
exit /b

:installed
rem Is this the screensaver Windows uses? Windows may have saved its short 8.3 name
"%SYS%\reg.exe" query "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE 2>nul | "%SYS%\find.exe" /i "%~1" >nul
if not errorlevel 1 exit /b 0
"%SYS%\reg.exe" query "HKCU\Control Panel\Desktop" /v SCRNSAVE.EXE 2>nul | "%SYS%\find.exe" /i "%~s1" >nul
exit /b

:sendlog
rem Hands what is in the log so far to the server and starts a new one
if exist "%LOG%" "%SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%APP%\sendlog.ps1" "%LOG%" >nul 2>&1 || echo       Could not send the log.
del "%LOG%" >nul 2>&1
exit /b

:hassdk
rem Needs version 8 or newer, installed for everyone or by this file
set "NET=%ProgramFiles%\dotnet\dotnet.exe"
call :sdkin
if not errorlevel 1 exit /b 0
set "NET=%NETDIR%\dotnet.exe"
:sdkin
if not exist "%NET%" exit /b 1
"%NET%" --list-sdks | "%SYS%\findstr.exe" /r "^[89]\. ^[1-9][0-9]\." >nul
exit /b
