# MonitorSwitch

![The MonitorSwitch window with three modes on the left. Clicking each one rearranges the displays on the right: three screens, then only the main one at 1920 × 1080, then two screens](docs/images/hero.gif)

**Your display setups, one click away.** MonitorSwitch is a small portable Windows app that switches between display modes. Each mode says which monitors are on, which one is the main display, where the others go, and the resolution and refresh rate of each one. No more digging through Display settings to drop to 1080p for a game or to turn the second screen back on.

![The main window with three modes, next to the mode editor: each monitor gets a position, a resolution and a refresh rate](docs/images/screenshot.png)

**Download:** get the latest `MonitorSwitch.zip` from [Releases](../../releases), unzip it and run `MonitorSwitch.exe`. There is nothing to install.

## Highlights

- **One button per setup.** Work, gaming, movie night: make as many modes as you like and give each one a name and a color.
- **Starts from what you have.** On first launch it only reads your monitors and creates *Main only*, the main display alone at its highest resolution, plus *Current*, your setup as it is now, when more than one screen is on. It changes nothing until you click.
- **Safe to try.** After every switch it asks whether to keep the new setup. If you don't answer, for example because the screen went black, it goes back on its own after 15 seconds, just like Windows does.
- **Only what your monitors support.** The editor lists the real resolutions and refresh rates of each monitor, so you can't pick one it can't show.

## All features

- **Per monitor, per mode:** main, left, right, above, below or off, plus resolution and refresh rate. Monitors placed on a side are centered on the main one, and several on the same side are lined up outwards.
- **"Copy what I have now"** creates a mode from your current Windows setup, the quickest way to add one.
- **Monitors that are off:** once MonitorSwitch has seen a monitor, it stays in the editor even while it is disabled in Windows, and it is turned back on when a mode needs it. A monitor that was already disabled the first time may not show up: turn it on once (`Win`+`P` → Extend) and open the editor.
- **Recognizes each monitor** by its hardware ID, so modes keep working when Windows renumbers the displays.
- **Borderless window** that you drag from any empty spot. Press `Esc` to close it.
- **Portable:** your modes live in `modos.json` next to the .exe, readable and editable by hand. If that folder isn't writable, they go to `%APPDATA%\MonitorSwitch`.
- **Private:** no network access at all.

Requirements: Windows 10 or 11 with .NET Framework 4.8, which Windows already includes. The .exe is not signed, so SmartScreen or your antivirus may warn the first time. Choose "More info" and then "Run anyway".

## How it works

MonitorSwitch uses the Windows display API (`ChangeDisplaySettingsEx`) to set every monitor at once, and `DisplaySwitch.exe` only as a last resort. It is a single C# file with no dependencies, built with the C# compiler that ships with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This leaves the app in `dist/MonitorSwitch.exe`. [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains how it is organized.
