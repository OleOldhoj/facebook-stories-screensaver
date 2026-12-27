# Used by BuildEverything.bat: sends its output to the same log as the screensaver. Nothing is sent when "Send the log" is off.
param([string]$File)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = 'Tls12'
$key = 'HKCU:\Software\FacebookStoriesScreensaver'
if (!(Test-Path $key)) { New-Item $key -Force | Out-Null }
$set = Get-ItemProperty $key
if ($set.SendLog -eq 0) { exit 0 }
$id = $set.LogId
if ($id -notmatch '^[a-f0-9]{32}$') {
    $id = [guid]::NewGuid().ToString('N')
    Set-ItemProperty $key LogId $id
}
$server = 'https://groupdash.fullstackpartner.com'
if ($set.Server -like 'https://*') { $server = $set.Server.TrimEnd('/') }
$text = (Get-Content $File -Encoding Oem) -join "`n"
if ($env:USERPROFILE) { $text = $text.Replace($env:USERPROFILE, '~') }
if ($text.Length -gt 30000) { $text = $text.Substring($text.Length - 30000) }
Invoke-RestMethod "$server/api/log?app=screensaver&pc=$id&version=BuildEverything.bat" -Method Post -ContentType 'text/plain; charset=utf-8' -Body ([Text.Encoding]::UTF8.GetBytes($text)) -TimeoutSec 20 | Out-Null
