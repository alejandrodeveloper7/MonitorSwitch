MonitorSwitch {{VERSION}} - portable
====================================

Run MonitorSwitch.exe. No install needed. It uses .NET Framework 4.8, which Windows 10 and 11 already include.

First launch: Windows SmartScreen may say "Windows protected your PC" because the exe isn't digitally signed.
Click "More info" > "Run anyway".

What it keeps, and where
- modes.json: your modes, and the name, identifier and resolutions of the monitors you have connected.
- settings.json: language, colors and the notice of new versions.
- MonitorSwitch-error.txt: only if something fails.
They are next to the exe or, when that folder cannot be written, in %APPDATA%\MonitorSwitch. They never leave your PC.

To update without losing your data
1. Close MonitorSwitch.
2. Put the new MonitorSwitch.exe in the place of the old one. Leave modes.json and settings.json where they are.
Coming from version 1.0: your modos.json is converted to modes.json the first time, and a copy stays as modos.json.old.

Connections: once a day at most, MonitorSwitch asks GitHub whether there is a new version. It sends nothing about you or
your monitors, and you can turn it off in Settings. There are no other connections.

License: free to use, also at work. Selling MonitorSwitch is not allowed. See LICENSE.txt.
