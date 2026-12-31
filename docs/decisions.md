# Decisions

What, why and what was rejected. Entries are not deleted: a new one says which it replaces.

### D-001 · WinForms on .NET Framework 4.8, no dependencies
The framework comes with Windows 10 and 11, and its `csc.exe` compiles without installing anything. The exe is tiny and needs no setup.
**Rejected:** .NET 8 (a runtime to install, or an exe of more than 60 MB), WPF (heavier for a few buttons), a PowerShell script (worse interface, execution policy).

### D-002 · One .cs file with layers
Replaced by D-015.

### D-003 · Change the displays with `ChangeDisplaySettingsEx`, and `DisplaySwitch.exe` as support
It sets resolution, Hz and position of each monitor. The part about turning monitors on was replaced by D-011 and D-014.

### D-004 · Modes in a JSON file, with `JavaScriptSerializer`
Modes can be changed without touching the code, and the serializer is in the framework.
**Rejected:** Newtonsoft.Json (a DLL to ship), XML or `Settings` (hard to edit by hand).

### D-005 · Identify monitors by the interface name of the device and, failing that, by model
`\\.\DISPLAYn` changes after a restart. The interface name is stable, and the model helps when the port changes.
**Known limit:** with two monitors of the same model the second way does not work, and they must be assigned again in the editor.

### D-006 · Positions relative to the main monitor and centered, not free coordinates
Left, right, above and below are enough, and the editor cannot hold anything that makes no sense.
**Rejected:** X/Y coordinates or a canvas to drag the monitors (more work, easier to get wrong).

### D-007 · The editor works on a copy and checks when saving
Cancel must not leave half a change, and a mode that cannot be applied must not be saved.

### D-008 · Main window without the frame of Windows
Compact, with its own title. What the frame gives was added back: shadow, minimizing, round corners, dragging, Esc to close.

### D-009 · Automatic releases, exe not signed
A signing certificate costs money every year. SmartScreen and some antivirus may warn (M-004). When to publish was replaced by D-018.

### D-010 · Documentation in `CLAUDE.md` and `docs/`
State, decisions, architecture, catalog and mistakes, updated in the same commit as the change.

### D-011 · Turn monitors on by giving them a mode, not with `DisplaySwitch /extend`
`/extend` restores the last extended setup Windows remembers, which can leave a third monitor out (M-007). `DisplaySwitch` stays as the last resort.

### D-012 · The first time only reads
Switching everything on to discover monitors is a surprise, for example with a projector. The app only reads and creates "Current" (to be able to go back) and "Main only" (highest resolution).

### D-013 · Confirm each change, undo after 15 s
A refresh rate that a monitor announces but cannot show leaves the screen black. Same behavior as Windows. It can be turned off.
**Rejected:** asking only when resolution or Hz change: more complex, and turning a monitor off can go wrong too.

### D-014 · CCD only to see and turn on disabled monitors
The old API does not list the monitor of some disabled outputs (M-008). `QueryDisplayConfig(QDC_ALL_PATHS)` sees any connected output and `SetDisplayConfig` turns it on.
Resolution, Hz and position stay with `ChangeDisplaySettingsEx`, which already works, so the change is small.

### D-015 · One file per part in `src/`
The single file passed 1,700 lines and three more windows were coming. `csc` still builds it with `src\*.cs`. **Replaces** D-002.

### D-016 · `modes.json` in English, converting `modos.json`
The names of the file and its fields were in Spanish, and people read and edit it. `Config.Load` converts the old file the first time and leaves it as `modos.json.old`:
nobody loses a mode, and deleting `modes.json` to start again does not bring the old one back.
**Rejected:** reading both formats forever.

### D-017 · The common base of the sibling apps, written again in C#
Settings in the corner of the top bar, language, background and accent color, notice of new versions, bugs and ideas, license: same order, texts and color rules as the
other desktop apps. Those are web based, so their code cannot be shared; `Tests.cs` compares the colors with values from the original.
In a window this narrow, the notice of a new version has a row of its own under the title.

### D-018 · Publish only when the version is raised
Before, every push published a version, also one that only changed the documentation. Now the release needs a new number and its notes. **Replaces** part of D-009.

### D-019 · The open editor listens to Windows for new monitors
The monitors were only read when the editor opened, so one that woke up later was missing until it was opened again. Now `WM_DISPLAYCHANGE` and `WM_DEVICECHANGE` read them again,
once, 800 ms after the last message. The rows are drawn again only if the monitors changed.
**Rejected:** a button to refresh (nobody should need to know it) and asking every few seconds (work for nothing).
