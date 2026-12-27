# Facebook Stories Screensaver for Windows 10 and 11

**A free, open-source Windows screensaver that shows the newest posts from Facebook Pages full screen.** Turn an idle PC, office TV or shop window display into a live Facebook feed of your business Page, club or community.

## Features

- Newest Facebook Page posts first, refreshed automatically (every 15 minutes by default)
- Photo posts fill the screen with a slow pan-and-zoom; text-only posts are set like a magazine page
- Each Page gets its own accent colour, plus clock, story counter and progress line
- Multi-monitor support: every screen shows a different post
- Works offline from the last saved posts
- Writes `index.html` next to the `.scr`: every Page with its followers and newest posts, sortable and searchable, works offline
- Demo mode without a token, so you can try it first
- One small `.scr` file (about 250 KB) built on .NET Framework 4.8, which ships with every Windows 10/11 PC: nothing to install
- One-click **Log in with Facebook**, read-only, no token copying
- Your Page tokens stay on your own PC (Windows registry, current user only)

## Download

Get `FacebookStoriesScreensaver.zip` from the [latest release](https://github.com/OleOldhoj/facebook-stories-screensaver/releases/latest).

## Install

1. Download the zip from the [latest release](https://github.com/OleOldhoj/facebook-stories-screensaver/releases/latest) and unzip it somewhere permanent (e.g. Documents).
2. Double-click `FacebookStories.scr`. (Windows may warn that the file is from an unknown publisher: More info > Run anyway.)
3. The first time, it asks for your **e-mail** and has a **Log in with Facebook** button. Log in in your browser, pick your Pages, and the screensaver starts by itself with their newest posts.
4. To use it as your real screensaver, right-click `FacebookStories.scr` > **Install**, choose the wait time and click OK.

Press **Not now** in the welcome window to try it with sample posts first.

## Settings

Right-click `FacebookStories.scr` > **Configure** (or Settings in the Windows screensaver dialog):

- Log in again, or log out
- Extra Pages to show, one per line (name from the Page's URL, its ID or the full link)
- Seconds per story, how often to check for new posts, clock on or off
- Advanced: paste a Graph API access token instead of logging in

## Overview page (index.html)

Each time the screensaver starts it writes a fresh `index.html` in its own folder, with followers and the five newest posts of every connected Page. Your Facebook login is never in the file. If the folder is read-only, nothing is written.

To update: run `git pull`, then double-click `BuildEverything.bat`. It compiles the screensaver (installing the .NET 8 SDK the first time, no admin rights needed), writes a fresh `index.html` and installs it. The code and everything it makes are in the folder `app`, which it hides, so `BuildEverything.bat` is the only file you see.

## Log

There is no log file. The screensaver and `BuildEverything.bat` send their log to groupdash.fullstackpartner.com, so problems can be found and fixed without anyone mailing files around.

- **In it:** starts, errors, how many posts were fetched, names and numbers of your Pages, the version of the screensaver and of Windows, what `BuildEverything.bat` printed, and a random number for your computer.
- **Never in it:** your Facebook login or your posts.
- Deleted after 30 days.
- **Turn it off:** untick **Send the log** in the welcome window or in the settings. `BuildEverything.bat` follows the same choice.

## How "Log in with Facebook" works

The screensaver opens your normal browser at groupdash.fullstackpartner.com, which sends you to Facebook's own login page. You give **read-only** access to your Pages (`pages_show_list`, `pages_read_engagement`). The server swaps the login for Page tokens that don't expire and hands them to the screensaver once; it deletes them straight after, and after 15 minutes at the latest. Your e-mail address and Facebook name are kept on the server. The tokens are stored on your PC in `HKCU\Software\FacebookStoriesScreensaver`.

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

**Why does it ask for my e-mail?**
So we know who uses it and can tell you about updates or problems with the Facebook connection.

**Why does it stop working after an hour?**
Only if you pasted a token from the Graph API Explorer: those are short-lived. Use Log in with Facebook instead; it gives Page tokens that don't expire.

**Does it work on Windows 7 or Mac?**
It is built for Windows 10 and 11. It is not a macOS screensaver.

## Build

On any OS with the .NET 8 SDK:

```
dotnet build app -c Release
```

Then copy `app/bin/Release/net48/FacebookStories.exe` to `FacebookStories.scr`.

Windows starts a screensaver with `/s` (show), `/c` (settings) or `/p <hwnd>` (preview in the settings dialog). `/i [file]` writes the overview page and opens it.
