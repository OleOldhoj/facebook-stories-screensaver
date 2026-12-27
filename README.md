# Facebook Stories Screensaver for Windows 10 and 11

**A free, open-source Windows screensaver that shows the newest posts from Facebook Pages full screen.** Turn an idle PC, office TV or shop window display into a live Facebook feed of your business Page, club or community.

## Features

- Newest Facebook Page posts first, refreshed automatically (every 15 minutes by default)
- Photo posts fill the screen with a slow pan-and-zoom; text-only posts are set like a magazine page
- Each Page gets its own accent colour, plus clock, story counter and progress line
- Multi-monitor support: every screen shows a different post
- Works offline from the last saved posts
- Demo mode without a token, so you can try it first
- One tiny 40 KB `.scr` file built on .NET Framework 4.8, which ships with every Windows 10/11 PC: nothing to install
- Your access token stays on your own PC (Windows registry, current user only)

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

## FAQ

**Can it show my friends' posts or my Facebook news feed?**
No. Facebook's Graph API does not give any app access to friends' posts or the news feed. It can show posts from Pages and your own posts.

**Can it show Facebook Stories (the 24-hour ones)?**
Not yet. It shows Page posts.

**Which Pages can I show?**
Any Page you manage works straight away. Public Pages you don't manage need a Facebook app approved for "Page Public Content Access".

**Why does it stop working after an hour?**
Tokens from the Graph API Explorer are short-lived. Use a long-lived Page access token, which does not expire.

**Does it work on Windows 7 or Mac?**
It is built for Windows 10 and 11. It is not a macOS screensaver.

## Build

On any OS with the .NET 8 SDK:

```
dotnet build -c Release
```

Then copy `bin/Release/net48/FacebookStories.exe` to `FacebookStories.scr`.

Windows starts a screensaver with `/s` (show), `/c` (settings) or `/p <hwnd>` (preview in the settings dialog).
