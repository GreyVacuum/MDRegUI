# MDRegUI — Changes vs. Mo3RegUI (GPLv3 Modification Disclosure)

> Language: [简体中文](Changes-vs-Mo3RegUI.md) · [**English**](Changes-vs-Mo3RegUI.en.md)

This project, **MDRegUI**, is a derivative work of
[SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI) (Copyright (C) SadPencil),
licensed under the **GNU General Public License v3.0**. This document discloses all
modifications, as required by GPLv3 §5(a) and §7.

- **Upstream project**: https://github.com/SadPencil/Mo3RegUI
- **This project**: MDRegUI (modified by **GreyVacuum**)
- **License**: GNU GPLv3 (see [`LICENSE`](../LICENSE)). Source code of this modified
  version is available under the same license.

## What MDRegUI Is

A configurable, player-friendly registration / environment repair tool for
Red Alert 2 / Yuri's Revenge mods ("MD" series). All "Mo" (Mental Omega) specific
behaviors were generalized to "MD" and moved into an external configuration file,
so mod authors can adapt the tool **without touching source code**.

## Modification List

| # | Area | Upstream (Mo3RegUI) | MDRegUI (this project) |
|---|------|---------------------|------------------------|
| 1 | Naming & branding | Mo3RegUI, Mental Omega references hardcoded | Renamed to MDRegUI; all "Mo" strings → "MD"; window title `MDRegUI — MD 注册机` |
| 2 | Task selection | All 22 tasks hardcoded and always executed | **Runtime task catalog + UI checkboxes**; defaults from `MDRegUI.cfg [Tasks]`, player choices remembered in `MDRegUI.ini [UiState]` |
| 3 | Backup & restore | **None** — no way to undo changes | **Automatic pre-run snapshot** of every registry value / file / firewall rule touched; **selectable, per-item restore** dialog (batch grouped, "already identical" items grayed out, restore is itself re-snapshotted so it is undoable) |
| 4 | Configuration | Constants compiled in (`MvvmContract/Constants.cs`) | External `MDRegUI.cfg` (INI dialect): exe names, client INI name, task defaults, task parameters (resolution caps, timeouts, file lists), backup retention |
| 5 | Config validation | N/A | Unknown keys in `MDRegUI.cfg` are reported as warnings in the log (never silently ignored) |
| 6 | Localization | resx + Designer + satellite assemblies | Embedded plain-text string tables (en / zh-Hans / zh-Hant), zero designer files; in-app language switcher; UI language = log language |
| 7 | Themes | Single fixed dark style | Dark / Light theme toggle (☾/☀), remembered in `MDRegUI.ini` |
| 8 | Silent mode | N/A | `/silent` command-line switch: runs cfg-default tasks, auto backup, auto log, no UI — for pack installers |
| 9 | Logging | Manual save only (current + English) | Auto-save to `Logs\` after every run + manual save in current UI language |
| 10 | Backup retention | N/A | `[Backup] RetentionRuns` keeps the newest N batches |
| 11 | Robustness | Basic | Single-instance mutex, unhandled-exception crash dump to `Logs\` |
| 12 | UI layout | Similar two-pane layout | Redesigned: top bar with badge/theme/language/author, grouped task list with modify badges, log pane, backup summary bar, per-mockup button bar |
| 13 | Attribution visibility | Always shown | `ShowSourceProject` / `ShowAuthor` / `ShowGitHubLink` config keys (each independent, default show). **LICENSE and this disclosure file always ship regardless** |
| 14 | Author credit | SadPencil only | `SadPencil / GreyVacuum` |
| 15 | Icon assets | — | Reused from upstream (`Icons/icon.ico`, `soviet.png`, `github-mark.png`, `log.png`) |

## Preserved From Upstream (Unchanged Logic)

The task-level logic was **faithfully ported, not re-invented**. In particular:

- Resolution judgment: desktop resolution via `GetSystemMetrics(SM_CXSCREEN/SM_CYSCREEN)`,
  capped at max (default 1920x1200), fallback 1920x1080, written to `[Video]
  ScreenWidth/ScreenHeight` — identical to upstream `ResolutionTask`.
- Registry key paths, KnownDLLs exclusion, force-ASLR mitigation command,
  firewall hash-rule naming, `AppCompatFlags` compatibility bits, foreground
  lock timeout value semantics — all preserved.
- Parallel task execution model (`TaskManager` + `BackgroundWorker`, per-thread
  InvariantCulture) — preserved.

## Files Added vs. Upstream

- `MDRegUI.cfg` — external configuration template (ships with the exe)
- `Config/AppConfig.cs`, `Config/UiState.cs` — config loading + validation + UI state
- `Backup/BackupStore.cs`, `Backup/RestoreService.cs` — snapshot & restore engine
- `Localization/Strings.cs` — embedded string tables (en / zh-Hans / zh-Hant)
- `Localization/ThemeManager.cs`, `Themes/Dark.xaml`, `Themes/Light.xaml`
- `View/RestoreDialog.xaml(.cs)`, `View/ConfirmDialog.xaml(.cs)`
- `Docs/MDRegUI-Cfg-Reference.md`, `Docs/Changes-vs-Mo3RegUI.md`

## v1.0.0 Test-Build Audit Fixes (2026-12-15)

Issues found in full code audits, all fixed in this test build:

| # | Issue | Fix |
|---|-------|-----|
| 1 | Task-list header showed the literal "Task list ({0} items)" | Switched to formatted call; now shows the real count (e.g. "Task list (22 items)") |
| 2 | No select-all master switch on the task list | Added a **global tri-state select-all** plus a **per-group tri-state select-all** (checked = all, unchecked = none, grey = partial) |
| 3 | Color emoji (💾🌙💥🟢🟠🔵) rendered as tofu boxes under WPF/.NET 4.0 | Removed or replaced with Basic-Multilingual-Plane symbols (theme ☾/☀, log ‼) for cross-system display |
| 4 | Restore button showed "{0}" and a duplicate count | Switched to formatted call; now "Restore (N items)" |
| 5 | Confirmation banner showed a duplicated `Backup\Backup\` path and said states were "already snapshotted" | Added a dedicated confirmation string: "will back up … to Backup\ before execution" |
| 6 | GitHub button opened the upstream Mo3RegUI repo | Now opens this project's repo `GreyVacuum/MDRegUI` |
| 7 | All 5 registry values written by the registration task displayed as "Game serial number" | Each value now shows its own label (product name / install path / SKU / version / serial) |
| 8 | ASLR detection failure logged "Unrecognized boolean value False" | Now prints the actual captured output |
| 9 | Traditional-Chinese "分組" was mistakenly written in Simplified form | Corrected |
| 10 | Parallel tasks writing the backup manifest concurrently could drop lines / clash on file indexes | Manifest writes are now guarded by a lock |
| 11 | Command output exceeding the pipe buffer could deadlock | Switched to async output reads before waiting for exit |

A second 5-pass strict re-audit added these fixes:

| # | Issue | Fix |
|---|-------|-----|
| 12 | The Execute button bound both Command and Click, and both paths invoke execution; per WPF event order Command runs before the confirmation dialog, so registry / file / firewall changes could happen before the user confirms | Removed the duplicate Command binding, keeping only the Click entry (which owns confirmation); added `IsEnabled` to disable the button while running, plus a re-entry guard in `Run()` |
| 13 | The backup manifest serializer did not escape backslashes: games installed under paths containing `\name`, `\new`, `\net` (e.g. `C:\Games\name`) had their paths corrupted by the restore parser (misread as newlines); UNC `\\server` paths got collapsed | Backslashes are now escaped first, strictly paired with the parser rules; round-trip tests verify all paths restore correctly |
| 14 | The README top only linked the upstream repo, with no explicit link to this project's home | Added "Project home: https://github.com/GreyVacuum/MDRegUI" to both Chinese and English READMEs |

A third pass against the upstream source added this fix:

| # | Issue | Fix |
|---|-------|-----|
| 15 | Resolution check direction was reversed: local code used `host.Fits(max)`, upstream uses `max.Fits(host)`. This wrongly fell back for a 1920x1080 desktop and wrote above-limit resolutions (2560x1440 / 4K) into the game config | Restored `maxResolution.Fits(hostResolution)` to match upstream; cross-checked against upstream source and verified with 5 resolution scenarios |

### Rounds 7–10: Full Source-Cross-Check Against Upstream (2026-12-15)

Cross-checked the local 3 merged task files against upstream's 22 individual task sources one by one. All 22 tasks are present, and key constants (QRes SHA256, SKU 8448/10496, Version 65542/65537, 22-digit serial, ForegroundLockTimeout, .NET 4.8 threshold, wsock32.dll) are all equal — a faithful port. Found and fixed 2 items:

| # | Issue | Fix |
|---|-------|-----|
| 16 | `TaskManager.DoWork` caught task exceptions and reported "execution failed", but did not rethrow to BackgroundWorker, leaving `e.Error` null → `RunWorkerCompleted` also reported "execution complete". A single failure produced two contradictory log lines, misleading users | Removed the `try/catch` in `DoWork` so exceptions bubble to `e.Error`, handled once by `RunWorkerCompleted` (matching upstream RELEASE behavior) |
| 17 | After the resolution limits were externalized to cfg, `ScreenResolution(string)` still used `int.Parse`; a user editing it to `1920X1200`, `1920x`, or an empty value threw and crashed the Resolution task | Added `ScreenResolution.TryParse` (accepts x/X/× separators, `TryParse` validation, rejects non-positive values); the config layer keeps the default and logs a warning on invalid values instead of crashing |

### Restore Dialog Focused Audit (2026-12-16)

A layout & functional review of the Restore Backup dialog found and fixed 4 items:

| # | Issue | Fix |
|---|-------|-----|
| 18 | Restoring creates a new "undo snapshot" batch whose task name comes from `Task_` + `TaskId("Restore")`; no `Task_Restore` key existed, so every language showed the literal `Task_Restore` | Added a `Task_Restore` key in all three languages ("Pre-restore state / undo snapshot"), following the existing `Strings.T("Task_"+id)` convention |
| 19 | The batch header select-all `AllChecked` getter checked all items (including "already identical / cannot restore" ones) while the setter only changed restorable items → the always-false item kept the getter false, so WPF reverted the check when clicked | Getter now counts only restorable items (`restorable.Count>0 && All(Selected)`) and avoids false-positive on empty batches; the runtime `Selected && CanRestore` safety filter is untouched |
| 20 | The "Select all" button selected every item including "already identical / no restore needed" ones, showing a greyed check that misleads (execution still filtered them out) | `BtnSelectAll_Click` now filters by `CanRestore`, selecting only restorable items |
| 21 | The batch header showed a raw timestamp (`Header=BatchName`); the three-language `RestoreBatchHeader` ("Run {0} — {1} change(s)") was defined but never used | Kept `Header` as the grouping key (preserving group matching), added `DisplayHeader` formatted via `RestoreBatchHeader`, and pointed the XAML binding at `DisplayHeader` |

## License Notice

This program is free software: you can redistribute it and/or modify it under the
terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later version.
This program is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A
PARTICULAR PURPOSE. See the GNU General Public License for more details.
