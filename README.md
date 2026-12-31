# MonitorSwitch

![Three modes on the left. Work turns on three screens, with the main one at 2560 × 1440. Gaming turns off the sides and takes the main one up to 3840 × 2160 at 144 Hz. Two screens brings one back](docs/images/hero.gif)

**Your display setups, one click away.** MonitorSwitch is a small portable Windows app that switches between display modes. Each mode says which monitors are on, which one is the main display, where the others go, and the resolution and refresh rate of each one. Three screens to work, and one click later a single one at 4K and its highest refresh rate to play, without digging through Display settings.

![The main window with three modes, next to the mode editor: each monitor gets a position, a resolution and a refresh rate](docs/images/screenshot.png)

**Download:** get the latest zip from [Releases](../../releases), unzip it and run `MonitorSwitch.exe`. There is nothing to install.

## Highlights

- **One button per setup.** Work, gaming, movie night: make as many modes as you like and give each one a name and a color.
- **Starts from what you have.** On first launch it only reads your monitors and creates *Main only*, the main display alone at its highest resolution, plus *Current*, your setup as it is now, when more than one screen is on. It changes nothing until you click.
- **Safe to try.** After every switch it asks whether to keep the new setup. If you don't answer, for example because the screen went black, it goes back on its own after 15 seconds, just like Windows does.
- **Only what your monitors support.** The editor lists the real resolutions and refresh rates of each monitor, so you can't pick one it can't show.

## All features

- **Per monitor, per mode:** main, left, right, above, below or off, plus resolution and refresh rate. Monitors placed on a side are centered on the main one, and several on the same side are lined up outwards.
- **"Copy what I have now"** creates a mode from your current Windows setup, the quickest way to add one.
- **Disabled monitors too:** every connected monitor shows up in the editor, even if it is disabled in Windows, and it is turned back on when a mode needs it.
- **Recognizes each monitor** by its hardware ID, so modes keep working when Windows renumbers the displays.
- **Compact window** that you drag from any empty spot. Press `Esc` to close it.
- **Interface:** English and Spanish, dark theme, and the background and accent colors of your choice.
- **New versions:** a notice inside the app when there is one. It can be turned off.
- **Portable:** your modes live in `modes.json` next to the .exe, readable and editable by hand, and your settings in `settings.json`. If that folder isn't writable, they go to `%APPDATA%\MonitorSwitch`.
- **Private:** nothing about you or your monitors leaves your PC. The only connection asks GitHub, once a day at most, whether there is a new version.

Requirements: Windows 10 or 11 with .NET Framework 4.8, which Windows already includes. The .exe is not signed, so SmartScreen or your antivirus may warn the first time. Choose "More info" and then "Run anyway".

To update, close MonitorSwitch and put the new `MonitorSwitch.exe` in the place of the old one. Leave `modes.json` and `settings.json` where they are.

Something does not work, or you have an idea? [Open an issue](../../issues/new/choose).

## Building on Windows

MonitorSwitch uses the Windows display APIs directly. It is written in C# with no dependencies, and built with the compiler that Windows includes:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This leaves the app in `dist/MonitorSwitch.exe`. [docs/architecture.md](docs/architecture.md) explains how it is organized.

## Tests

Add `-Test` to the same command. It checks the files, the colors, the versions and both languages, and then opens every window with invented monitors and saves a picture of each one in `dist/shots`. It never changes your displays.

## License

MonitorSwitch is source available under the [MIT License with the Commons Clause](LICENSE). You can use it for free, also at work, read the code and change it. You cannot sell MonitorSwitch, or a product or service whose value comes mostly from it.
