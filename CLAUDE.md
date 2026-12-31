# MonitorSwitch – working rules

Portable Windows 10/11 desktop app (WinForms, .NET Framework 4.8, C# 5, no packages) that switches between display setups:
which monitors are on, which one is the main one, where the others go, and the resolution and Hz of each.

## Before touching code
1. Read `docs/progress.md` (current state, next steps).
2. Read `docs/catalog.md` before creating **any** function, class, control, dependency or UI pattern.
   If something similar exists, reuse or extend it. Do not duplicate.
3. Read `docs/mistakes.md` before compiling or changing the toolchain: some traps already broke the app.
4. For structural changes, read `docs/architecture.md` and the relevant entries in `docs/decisions.md`.

## After every change (same commit)
- `docs/progress.md`: update state, done items, next steps.
- `docs/catalog.md`: add / change / remove everything reusable you touched.
- `docs/decisions.md`: add an entry for any non-obvious choice (what, why, alternatives rejected). An entry is never deleted: a new one says which it replaces.
- `docs/mistakes.md`: add any bug or wrong approach worth not repeating, with the fix.
- `docs/architecture.md`: update if layers, data flow, file layout or the format of the files changed.

## Checks and releases
- On Windows: `powershell -ExecutionPolicy Bypass -File build.ps1 -Test` builds, runs the tests and opens every window, with a picture of each in `dist/shots`.
- On Linux: compile against the reference assemblies of .NET 4.8 (M-001) and run `Tests.exe` and `Shots.exe` with Mono. The real check is the one of the CI.
- A change in `Config`, `Settings`, `Palette`, `Updates` or `Texts` adds a case in `tests/Tests.cs`. A new window adds a line in `tests/Shots.cs`.
- After a visible change, remake the README images with `tools/make_readme_images.py`.
- Release: write `packaging/release-notes/X.Y.Z.md` for users, bump the version in `src/Program.cs` (two lines) and `src/app.manifest` (as X.Y.Z.0) and
  push to `main`. GitHub Actions publishes the portable zip when no release `vX.Y.Z` exists yet. A push without a bump publishes nothing. Never hand-build release zips.

## Code rules
- Layers in `docs/architecture.md`: the windows only talk to `Display`, `Config`, `Settings` and `Updates`. `DllImport` lives only in `Native`.
- C# 5 only, and `.cs` and `.ps1` files in UTF-8 **with BOM** (M-003).
- Every text of the interface lives in `src/Texts.cs`, in English and Spanish at the same time. The diagnostics and the log are in English.
- Colors come from `Theme`. A new grey is one more constant there and one more line in `Theme.Apply`, or it ignores the background color. The colors of the modes never change.
- `Settings`, `Palette`, `Updates` and the Settings window follow the common base of the sibling desktop apps: same order, same texts, same rules (D-017).
- `modes.json` is also edited by hand: keep it readable, add fields with defaults in `Normalize()`, never rename one without converting the old file.
- The only address the app contacts is `api.github.com`. `Updates.Open` opens only pages of this repository.
- No new dependency without a decision entry.
- The license is MIT with the Commons Clause: write "source available", never "open source".

## Public repo
- Write everything as if the repository were public: README, docs, code, test data, images, commits and releases in English, neutral, without
  personal details, quotes or notes about who asked for what. Never real identifiers or models of someone's monitors: tests and images use invented ones.
- `README.md` is for people who use the app: title, animated GIF, short description, screenshot, 4 or 5 highlights, all features, how to build and test.
  Release and documentation details stay in this file and `docs/`.
