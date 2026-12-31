# Progress

## State
Version 1.1.2. It works on Windows 10 and 11 with several monitors, also with two graphics cards.

"Turning on" a monitor means adding it to the desktop of Windows. The app cannot switch on a monitor that is off with its own button.

## Versions
| Version | Change |
|---|---|
| 1.0.1 | Modes in a JSON file, editor, frameless window, automatic releases |
| 1.0.2 | Version data and manifest in the exe (M-004) |
| 1.0.4 | With 3 monitors none gets lost when changing mode (M-007) |
| 1.0.6 | The first time only reads the monitors (D-012), confirmation with undo after 15 s (D-013) |
| 1.0.8 | Sees and turns on disabled monitors with the CCD API (D-014) |
| 1.0.10 | The monitor of each output comes from CCD (M-009). "Copy diagnostics" |
| 1.1.0 | English and Spanish, Settings, colors, notice of new versions, bugs and ideas, license, `modes.json` instead of `modos.json`, code split in files, tests |
| 1.1.1 | The file of 1.0 is recognized by its contents, not by its name (M-011). Readable editor without modes |
| 1.1.2 | A monitor connected or awake while the editor is open appears in it (D-019) |

## To confirm on a real PC
- Starting with only one monitor active, the editor shows all of them, and a mode with a disabled one turns it on (D-014).
- The 15 s question and Undo.
- A monitor plugged in with the editor open appears in a second or two.

## Ideas
- Icon in the tray, or a keyboard shortcut for each mode.
- Rename monitors in the editor instead of in the JSON.
- Editor without the frame of Windows, like the main window.
