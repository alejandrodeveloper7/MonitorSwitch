# Catalog

Everything that exists and can be reused. **Look here before creating something**, and keep it up to date. No line numbers: search the name.

## Dependencies
| What | For | Notes |
|---|---|---|
| .NET Framework 4.8 (in Windows) | Running the app | No NuGet packages |
| `System.Web.Extensions` → `JavaScriptSerializer` | JSON | In the full framework (D-004) |
| `user32.dll`, `dwmapi.dll` | Displays; round corners and dark title bar | Declared in `Native`. Sizes of the CCD structs: path 72, mode 64, name 420 bytes |
| `DisplaySwitch.exe` (of Windows) | Last resort to turn whole monitors on or off | Through `Display.DisplaySwitch` |
| Development: `Microsoft.NETFramework.ReferenceAssemblies.net48`, Mono | Compiling and testing on Linux | M-001 |
| Development: Python, Pillow, Inter font | Icon and README images | `tools/` |

## Data
| Piece | What it does |
|---|---|
| `Store.Dir`, `PathOf(name)` | Folder of the files, with the alternative in `%APPDATA%` |
| `Store.Read<T>(name)`, `Write(name, data)`, `Pretty(json)` | Read and write an indented JSON file |
| `Store.Exists(name)`, `Backup(name, copy)` | A copy that never replaces another one |
| `Config`, `MonitorInfo`, `Mode`, `ScreenSetup`, `Position` | Contents of `modes.json` |
| `Config.Load / Save / Normalize / Clone` | `Load` also converts a file of version 1.0. `Normalize` fills what is missing |
| `Config.Remember(live)`, `FindInfo(id)`, `Defaults(live, all)` | Known monitors; first modes |
| `OldConfig` | The `modos.json` of 1.0, only to convert it (D-016) |
| `Settings.Current`, `Clean`, `Save`, `Lang` | What the person chose |
| `T.Get(key, args)`, `T.In(lang, key, args)`, `T.Languages` | Texts, with `{0}` gaps |
| `Palette.Accents / Backs / Readable / On / Tint / Contrast` | Color rules, same results as the sibling apps |
| `Updates.Found / CheckDaily / CheckNow / Open / IsNewer / VersionOf` | New versions and links to the repository |

## Monitors
| Piece | What it does |
|---|---|
| `Display.Attached()` | Monitors in the desktop now, with stable Id (from CCD, M-009) and the modes they support |
| `Display.All()` | Those plus the connected but disabled ones (`Active = false`, `Device = null`) |
| `Display.SameId(a, b)` | Compares Ids. Always use it instead of `==` |
| `Display.Apply(mode, cfg, log)` | Applies a whole mode, plan B included |
| `Display.TakeSnapshot() / Restore(snap)` | Undo any change |
| `Display.FromCurrent(live, name, color)`, `PickMain(list)` | A mode from the current setup; the main monitor of Windows |
| `Display.Diagnostics()`, `Ccd.Dump()` | Everything the APIs and the app see, as text. Use it before guessing about a detection problem |
| `Ccd.Targets()`, `Ccd.Activate(ids)` | Every connected monitor once; turn on the disabled ones |
| `Monitor.ModeKey / ParseKey / ParseHz` | The format `"3840x2160@144"` |

## Windows
| Piece | What it does |
|---|---|
| `Theme.Bg, Card, CardHover, Input, Line, Dim, Accent, OnAccent, Fg` | Colors. Never write a color elsewhere |
| `Theme.Apply(settings)` | Calculates them again |
| `Theme.FlatButton / MainButton / Combo / Font / Fit` | Controls and fonts. `MainButton` is the main action; `Fit` gives a button the width of its text |
| `Theme.PaintSliders` | Icon of Settings, shared with the sibling apps |
| `Theme.Scale(control)`, `Zoom` | DPI factor. Each window keeps it in `k` and uses `S(px)` |
| `DarkCombo`, `Swatch` | Dark drop-down list; round color |
| `AppForm` | Base of every window: `k`, `S`, `AddLabel`, `ClearControls`, dark title bar |
| `BorderlessForm` | Window without frame: shadow, corners, dragging, `TitleButton` |
| `DialogForm` | Dialog with frame: `Foot` (buttons at the bottom right), `CloseButton` |
| `MainForm.InBackground(work, then, failed)` | Work in another thread, answer in the one of the window |
| `Program.Log(ex)` | Adds a failure to `MonitorSwitch-error.txt` |

## Rest of the repository
| File | What it is |
|---|---|
| `tests/Tests.cs` | Tests of the data, colors, versions and texts |
| `tests/Shots.cs` | Opens every window with invented monitors and saves a picture of each one |
| `tools/make_icon.py`, `tools/make_readme_images.py` | Icon; `hero.gif` (illustration) and `screenshot.png` (from the pictures of `Shots`) |
| `packaging/README.txt`, `packaging/release-notes/` | Text inside the zip; text of each release |
| `build.ps1`, `.github/workflows/release.yml` | Build, tests and release |
