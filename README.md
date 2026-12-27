# Facebook Stories screensaver for Windows

A Windows 10/11 screensaver that shows the newest posts from Facebook Pages full screen: photos drift and zoom slowly with the text set over them, and posts without a picture are shown like a magazine page. Each Page gets its own accent colour, and there's a clock, a counter and a progress line. With more than one screen, each one shows a different story.

It is a single 40 KB `.scr` built on .NET Framework 4.8, which every Windows 10/11 PC already has.

## Download

Get `FacebookStoriesScreensaver.zip` from the [latest release](../../releases/latest).

## Install
1. Unzip this folder somewhere permanent (e.g. Documents).
2. Right-click FacebookStories.scr and choose "Install".
   (Windows may warn that the file is from an unknown publisher: More info > Run anyway.)
3. The Windows screensaver dialog opens with "FacebookStories" selected. Click Apply.

## Connect Facebook
Click "Settings..." in that dialog (or right-click the .scr > Configure).
- Access token: get one at https://developers.facebook.com/tools/explorer/
  For a Page you manage, pick the Page under "User or Page" and copy the token.
  Explorer tokens die after about an hour. For one that keeps working, exchange it for a
  long-lived token, then ask /me/accounts for a Page token (those don't expire).
- Pages: one per line - the name from the Page's URL, its ID, or the full link.
  Leave empty to show the posts of whoever owns the token.
- Press "Test connection" to check, then Save.

Without a token it runs in demo mode with sample posts.

## What it can and can't show
Facebook only lets apps read Page posts (and your own posts). No app can read your
friends' posts or your news feed, so this screensaver can't show those.
Reading public Pages you don't manage needs a Facebook app with "Page Public Content
Access", which Facebook must approve.

The newest posts are saved in %LOCALAPPDATA%\FacebookStoriesScreensaver so it still
works offline. Settings are kept in HKCU\Software\FacebookStoriesScreensaver.
Move the mouse or press any key to exit.

## Build

On any OS with the .NET 8 SDK:

```
dotnet build -c Release
```

Then copy `bin/Release/net48/FacebookStories.exe` to `FacebookStories.scr`.

Windows starts a screensaver with `/s` (show), `/c` (settings) or `/p <hwnd>` (preview in the settings dialog).
