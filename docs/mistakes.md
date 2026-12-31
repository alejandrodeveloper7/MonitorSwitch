# Mistakes

What happened, why, and how to avoid it. Read it before compiling or changing the toolchain. (Older entries were called L-00x.)

### M-001 · The app closed without a word: `MissingMethodException` in `String.Split(Char, StringSplitOptions)`
Compiled on Linux with the libraries of Mono, `s.Split('#')` used an overload that .NET Framework 4.8 does not have.
**Avoid it:** on Linux, **always** compile against the official reference assemblies:
```bash
# once: download microsoft.netframework.referenceassemblies.net48 from api.nuget.org and unzip it
R=<folder>/build/.NETFramework/v4.8
mcs -langversion:5 -nostdlib -target:winexe -win32icon:src/MonitorSwitch.ico -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll \
  -r:$R/System.Drawing.dll -r:$R/System.Windows.Forms.dll -r:$R/System.Web.Extensions.dll -out:/tmp/MonitorSwitch.exe src/*.cs
```
Add `-target:exe -main:Tests tests/Tests.cs` or `-main:Shots tests/Shots.cs` for the tests; they run with `mono` (`Shots` under `xvfb-run`). The build that counts is the one of the CI.

### M-002 · An error at the start could not be seen
Exceptions in the constructor of the window closed the process, and the first detection froze it for up to 12 seconds.
**Avoid it:** keep the global handlers of `Program`, and slow work in another thread.

### M-003 · Limits of the compiler of Windows
The `csc.exe` of `Framework64\v4.0.30319` only knows C# 5, and without a BOM it reads the code with the code page of the system.
**Avoid it:** no `$"..."`, `?.`, `=>` members, `nameof`, `out var` or tuples. `.cs` and `.ps1` files in UTF-8 **with BOM**. `mcs -langversion:5` finds the syntax errors.

### M-004 · An antivirus marks the zip as `MachineLearning/Anomalous`
False positive: an unsigned exe that changes the display and starts processes. **Avoid it:** keep the version data and the manifest, never pack or obfuscate the exe.

### M-005 · Controls created at run time did not scale with the DPI
`AutoScaleMode.Dpi` only scales what exists when the window is created. **Avoid it:** `AutoScaleMode.None` and `S(px)`. Fonts in points scale by themselves.

### M-006 · Text cut in Settings
With the layout suspended, a `Label` with `AutoSize` gives its height too late, and what goes under it is placed wrong. **Avoid it:** `AddLabel` with `maxWidth` measures the text.

### M-007 · With 3 monitors, one was lost when changing mode
`DisplaySwitch /extend` does not turn on "all": it restores the last extended setup Windows keeps. **Avoid it:** turn each monitor on directly (D-011), and test modes in both directions with every monitor connected.

### M-008 · A monitor disabled in Windows may never show up
`EnumDisplayDevices` does not always list the monitor of a disabled output; it depends on the driver. **Avoid it:** `Display.All()` asks CCD (D-014).

### M-009 · One monitor taken for another: `EnumDisplayDevices(output, 0)` is not always the one in use
With two graphics cards, an active output can give a disabled monitor as "monitor 0" and the real one as "monitor 1". Disabled outputs repeat the same monitor.
**Avoid it:** the monitor of each active output comes from CCD (source → `\\.\DISPLAYn`, target → path of the monitor). If CCD fails, the child with `DISPLAY_DEVICE_ACTIVE`.
For any detection problem, ask for "Copy diagnostics" first. Files made before 1.0.10 can have wrong Ids: those modes must be made again.

### M-010 · A README image is a promise
The images were drawn by hand: they showed another language and a mode that lowered the resolution to play. **Avoid it:** the screenshot comes from the real windows (`Shots`), and the examples show the use people want: gaming goes up to the highest resolution and Hz.

### M-011 · Modes lost: a file of 1.0 renamed to `modes.json` was read as empty and saved over
The converter only looked at the name of the file. The serializer ignores fields it does not know, so the old file became an empty list without any error, and the app saved it.
**Avoid it:** recognize a format by its contents. A file without the expected fields is an error, not an empty file. Copy a file of the person before writing over it.
