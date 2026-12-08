# PixMeta changelog

## v1.0.2 — Tooltip, clipboard and metadata fixes (2026-12-08)

- Non-blocking in-window tooltips no longer intercept mouse clicks and hide on button presses.
- Selected text copied with Ctrl+C or the context menu remains available after PixMeta exits, including Raw metadata.
- Forge/A1111 parameter parsing preserves quoted values containing commas, colons, escaped quotes and multiline text, including full ADetailer prompts.
- Six automated metadata parser regression tests; Windows portable build manually verified by the owner.
- Existing Windows installer AppId retained for in-place upgrades.

## v1.0.1 — Explorer sorting (2026-11-28)

- Follow Windows Explorer image order when a matching folder view is available; otherwise use natural filename order. Navigation and thumbnails share the same sequence.
- Portable Windows build tested by the owner.

## v1.0.0 — First stable Windows installer (2026-11-15)

- Complete Windows x64 setup with the approved PixMeta photo/metadata icon, Start menu and optional Desktop shortcuts.
- Optional **Open with** integration and standard Windows uninstall.
- All installer option descriptions, completion-page choices and Start menu uninstall label localized for Russian and English.
- Self-contained application — no .NET SDK needed to run it.
- Same viewing and AI metadata logic as the previously tested v0.5.19 RC3. The existing AppId is unchanged for updates.

## v0.5.19 RC3

First installer candidate. Built and smoke-tested on GitHub Actions and used successfully by the project owner on Windows.
