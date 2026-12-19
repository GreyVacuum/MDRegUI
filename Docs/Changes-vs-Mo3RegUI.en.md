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
| 9 | Logging | Manual save only (current + English) | Auto-save to `RegDatas\Logs\` after every run + manual save in current UI language |
| 10 | Backup retention | N/A | `[Backup] RetentionRuns` keeps the newest N batches |
| 11 | Robustness | Basic | Single-instance mutex, unhandled-exception crash dump to `RegDatas\Logs\` |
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

## v1.0.0 Stable Release (2026-12-17)

This is a thoroughly reviewed and tested stable baseline, starting a fresh version line. It consolidates all earlier fixes with a focus on real player usage:

- **Config**: full key validation, invalid values warn and fall back; Chinese encoding (UTF-8 / ANSI/GBK) auto-detected; `VulnerableAvExes` uses commas (`;` is reserved for comments). New `[Brand]` section overrides app title / subtitle / author / short name (filename prefix); empty uses built-in 4-language text, set values are fixed overrides; cleanup recognizes both new and built-in log prefixes.
- **Task list**: stable tri-state select-all with no rebound; sub-item checkboxes render and work; hover shows "what it does / what it touches / restorable". cfg `EnableTaskTrimming` (master switch), `EnabledTasks` (allow-list, hides non-listed tasks) and `DisabledTasks` (deny-list, greys out and skips tasks on run) let distributors trim the task list; turning the master switch off restores all tasks, and unknown IDs are warned in the log.
- **Data safety**: auto-snapshot before changes, selectable per-item restore; read failures are never mistaken for "absent"; failed restores are logged; only successful items are counted. The Defender-exclusion task is **off by default** — an exclusion stops real-time scanning of the whole game folder, and file-infecting viruses (Sality / Jadtre, etc.) hide inside exes, so it must only be enabled for a trusted game copy; the hover text carries the full warning.
- **Robustness**: external commands have timeouts; process-mitigation bypasses execution policy; startup exceptions reset state instead of locking the UI.
- **Localization**: Simplified / Traditional Chinese, English and Russian; UI language is also the log language.
- **Data folders**: backups and logs are gathered under `RegDatas\Backup\` and `RegDatas\Logs\` next to the exe; paths are configurable; a "Clean up" button manages old data visually.
- **File info**: right-click → Properties → Details shows full title / description / company / product / copyright / version (1.0.0).

Verification: all sources pass a real .NET Framework 4.0 semantic compile; dictionaries fully aligned; checkbox-state, config parsing, path and cleanup out-of-scope tests all pass.

## License Notice

This program is free software: you can redistribute it and/or modify it under the
terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later version.
This program is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A
PARTICULAR PURPOSE. See the GNU General Public License for more details.
