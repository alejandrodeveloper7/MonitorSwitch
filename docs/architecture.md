# Architecture

WinForms app on .NET Framework 4.8, which Windows 10 and 11 include. No external packages. The code is in `src/`, one file per part (D-015).

```
 Windows (UI)   MainForm, ConfirmForm (BorderlessForm) · EditorForm, SettingsForm, UpdateForm (DialogForm)
                 │        AppForm, Theme, Swatch, DarkCombo: look and shared pieces
                 ▼
 Data           Config (modes.json) · Settings (settings.json) · Store (where and how they are saved) · T (texts) · Palette · Updates
                 │
 System         Display (find monitors, apply modes) ── Ccd (CCD API: see and turn on disabled monitors)
                 │
 Windows API    Native (P/Invoke: user32, dwmapi)
```

A layer only uses the ones below. The exceptions: `Display` and `Ccd` write failures with `Program.Log`, `Display` takes its messages from `T`, and
the base windows use `Native` for shadow, corners and dragging.

## Flows

### Start
1. `Program.Main` registers the error handlers, which show the error and write it to `MonitorSwitch-error.txt`.
2. `MainForm` shows up at once with "Looking for monitors...".
3. In another thread, `LoadOrCreate` reads `modes.json` (or converts a file of version 1.0, recognized by its contents, D-016). Without a file it **only reads** the monitors and creates the
   first modes with `Config.Defaults`: "Current", when more than one monitor is active, and "Main only", at its highest resolution (D-012).
4. `Config.Remember(Display.All())` keeps the connected monitors and what each one supports, to be able to edit them while they are off.
5. `Updates.CheckDaily` asks GitHub, once a day at most, and the window draws the notice when there is a newer version.

### Applying a mode (`Display.Apply`)
1. The mode must have a main monitor.
2. `All()` finds the monitors: the active ones (old API for modes and position, CCD for which monitor each output has) and the disabled ones (only CCD).
   The disabled ones are turned on first with `Ccd.Activate` (D-014). If one is still missing, `TurnAllOn` (`DisplaySwitch /extend`) is the last resort.
   A screen without a resolution, because it was never seen active, gets the highest one.
3. `Match` pairs each `ScreenSetup` with a real monitor: exact Id or, failing that, model.
4. Positions: the main one at (0,0) and the others on their side, centered. Several on the same side pile up outwards.
5. Each change is prepared with `CDS_NORESET`, the active monitors that are not in the mode are turned off, and `ApplyAll` applies everything at once.
6. Plan B: for a mode with one monitor, when Windows does not turn off the others, `DisplaySwitch /internal`.
7. `Display.TakeSnapshot()` runs before. After, if `Config.AskToKeep`, `ConfirmForm` asks with a 15 s countdown, and `Display.Restore` goes back
   when the answer is Undo or there is none (D-013).

It runs in another thread (`MainForm.InBackground`), and its progress comes back with `BeginInvoke`.

### Editing
`EditorForm` reads the monitors again when Windows says that something changed (`UpdateMonitors`). It gets a **copy** (`Config.Clone`). Save checks it (every mode with a name and one main monitor), drops the screens that are "Off", and
the main window saves it and draws itself again. Cancel throws the copy away.

### Settings
Each change applies and is saved at once. Language and colors: `Theme.Apply`, and both windows draw themselves again (`Build`).

## Files of the person
Next to the exe or, when that folder cannot be written, in `%APPDATA%\MonitorSwitch` (`Store.Dir`). Indented, to be edited by hand.

`modes.json`:
```json
{
  "Monitors": [ { "Id": "\\\\?\\DISPLAY#ABC4K01#...", "Name": "Monitor 3840×2160 (ABC4K01)", "Modes": ["3840x2160@144", "3840x2160@60"] } ],
  "Modes": [
    { "Name": "Work", "Color": "#78C88C",
      "Screens": [
        { "Monitor": "<Id>", "Position": "Main", "Width": 2560, "Height": 1440, "Hz": 60 },
        { "Monitor": "<Id>", "Position": "Left", "Width": 1920, "Height": 1080, "Hz": 60 }
      ] }
  ],
  "AskToKeep": true
}
```
`Position`: `Main`, `Left`, `Right`, `Above`, `Below` or `Off`. A monitor that is not in `Screens` is off.

`settings.json`: `Language` ("" follows Windows), `Accent`, `Background` ("" is the original color), `Updates`, `LastCheck`, `Latest`, `Skip`.

## Build and release
- `build.ps1` compiles `src/*.cs` with the `csc.exe` of Windows (C# 5), the icon and the manifest. With `-Test` it also builds and runs `tests/`.
- `.github/workflows/release.yml`: every push to `main` builds and tests, and publishes only when the version has no release yet (D-018).
