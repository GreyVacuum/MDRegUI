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

### Ten-Dimension Parallel Deep Re-Review (2026-12-16)

Five parallel review groups covered 10 dimensions (localization/theme, config/INI/resolution, backup/restore, task framework/registry, file/diagnostics/startup). All were read-only and cross-verified, confirming and fixing 10 previously undetected issues:

| # | Issue | Fix |
|---|-------|-----|
| 22 | **Config system entirely ineffective**: all 22 `[Tasks]` lines in `MDRegUI.cfg` had trailing inline comments (`false   ; note`), but `IniDocument.Parse` only recognized line-leading `;`/`#` and did not strip trailing comments → `NetworkInterface=false` and `DirectXRuntime=false` were parsed as strings with comments, `bool.TryParse` failed and silently fell back to `true`; masked for a long time because the other 20 defaults are already `true` | `AppConfig.Apply` adds `StripInlineComment`: strips trailing comments only when `;`/`#` is preceded by whitespace, avoiding damage to whitespace-free semicolon lists like `VulnerableAvExes=cncnet5.dll;ares.dll`; round-trip verified for false/true/list/resolution values |
| 23 | bool/int/double invalid values silently fell back, inconsistent with the "invalid value warning" promise of resolution items | `ParseBool/ParseInt/ParseDouble` now throw `FormatException` on parse failure; the existing `Apply` catch records a warning and keeps the default |
| 24 | Silent mode hung forever: `RunSilent` triggered `Shutdown` only on `IsRunning` change; with all tasks disabled, `Run()` returned early at line 191 with no signal → process hung and no log was saved | `RunSilent` counts whether any task is checked and calls `Shutdown()` directly when none are, so silent installer scripts never stall |
| 25 | Log export title showed the literal `AppTitle`: `BuildLogMarkdown` used `Strings.T("AppTitle")`, a key absent from all three language tables | Switched to the existing `this.AppTitle` property (from `AppNameFull`); no new key needed |
| 26 | Auto-saved log missed the "execution complete" summary: `AutoSaveLog()` ran before `CompleteMsg` was enqueued | Reordered: append the completion summary message first, then call `AutoSaveLog()` |
| 27 | Confirmation dialog wording lost semantics: `ConfirmIntro` `{0}`=total checked, `{1}`=modifying count, but both arguments were identical (`registryCount+fileCount ≡ count`), hiding how many read-only items were skipped | `ConfirmDialog.Show` adds a `totalChecked` parameter; `{0}`/`{1}` now receive their true values |
| 28 | Firewall rule restore failed on Chinese Windows: `RuleExists`/`FirewallRuleExists` relied on the English text `"No rules match"`, but `chcp 65001` changes the code page, not netsh's display language → Chinese systems misjudged "rule exists" and could not remove tool-added rules via restore | Switched to rule-name echo detection (ASCII rule name in stdout means it exists), language-independent; applied to both locations |
| 29 | `ProcessMitigation` changed the system ASLR setting with no backup snapshot, violating the "back up before modifying" promise, making the change unrestorable | Snapshot the IFEO registry value `MitigationOptions` before running `Set-ProcessMitigation`; added the `Backup_Desc_ProcessMitigation` description key in all three languages |
| 30 | REG_EXPAND_SZ restored as REG_SZ: `SetRegistryValue`'s default branch wrote `ExpandString` and other types as String, so `%SystemRoot%`-style variables no longer expanded | Added `case "ExpandString"` using `RegistryValueKind.ExpandString` for faithful restoration |
| 31 | `MessageItemViewModel.Level` setter notified a nonexistent property `LevelBrushKey` (dead code, no XAML binding) | Removed the invalid notification; `Level` itself is already notified by `SetProperty`, so the color binding refreshes normally |

Verification: three-language keys fully aligned at 149×3; 9 changed files all passed Roslyn (C# 7.3) syntax parsing; the cfg parsing fix was regression-tested against false/true/list/resolution inputs. All changes are local and **have not been committed, compiled, or released**.

### Second-Pass Review: Fix Regressions + Uncovered Areas (2026-12-16)

Four parallel review groups covered "prior-fix regressions / UI resource layer / build & deploy layer / line-by-line task cross-check". Every finding was manually re-verified; 6 items were confirmed and fixed, 2 were classified as false positives or known limitations:

| # | Issue | Handling |
|---|-------|----------|
| 32 | `StripInlineComment` mistook `a.dll ; b.dll` (semicolon preceded by whitespace) in a list value for a trailing comment, truncating it and dropping entries from the false-positive file list | `VulnerableAvExes` now parses the raw `value`, bypassing comment stripping |
| 33 | REG_EXPAND_SZ backup used `GetValue`, which expands environment variables by default, losing the `%SystemRoot%` literal; the identical check expanded as well, causing false mismatches | Both backup and identical check now use `RegistryValueOptions.DoNotExpandEnvironmentNames`, making the restored ExpandString type truly faithful |
| 34 | `push-to-github.bat` used `git push -f` to overwrite remote history, and removed/re-added origin on every run, silently losing remote commits on a divergent local; with no `.gitignore`, `git add -A` committed bin/obj artifacts | Removed `-f` in favor of a normal push; remote setup is now idempotent; added `.gitignore` for build outputs and runtime files |
| 35 | The English disclosure doc `Changes-vs-Mo3RegUI.en.md` was missing items 22–31 (incomplete GPLv3 modification disclosure) | Added items 22–31 to the English version, keeping both languages consistent |
| 36 | Firewall rule restore is not covered by an undo snapshot (the manifest stores only rule name + existence; the hash cannot reverse-engineer program/direction, so a deleted rule cannot be rebuilt from the manifest) | Did NOT add an ineffective snapshot (which would create a dead, non-functioning record); instead documented the limitation honestly in the class comment — restore by re-running the Firewall task |
| 37 | Log line colors do not refresh after a theme switch (the converter samples colors at Convert time; the Binding is not re-evaluated like a DynamicResource) | Recorded as a known, purely visual limitation; not changed (architecture change to the converter carries more risk than benefit) |

Re-verified as **false positives, not changed** (2 items):
- Firewall rule existence detection changed from "English No rules match" to "rule-name echo" — research confirms netsh's exitCode (exists=0/missing≠0) and rule-name echo are both language-independent; the concern about "error text echoing the rule name" is unfounded, and the current dual-signal check is sound.
- `TaskDefaults[key]=ParseBool(v,true)` not writing the key on exception, but `GetTaskDefault` returns `true` for a missing key — equivalent to the fallback; other fields' initial values also equal their fallbacks, so behavior is safe.

Verification: changed files are syntactically balanced; three-language keys remain aligned at 149×3; the `push-to-github.bat` and `.gitignore` changes do not affect compilation. **Not committed, compiled, or released.**

## New Feature: Config-Driven Custom Images (2026-12-16)

Added configuration-driven custom image support relative to upstream Mo3RegUI and prior versions of this tool (disabled by default, so behavior is unchanged):

- `[General] EnableCustomImages=false` (default): use built-in images exclusively — `icon.ico` (doctor application icon) and `soviet.png` (top-bar Soviet emblem).
- When set to `true`: `CustomAppIcon` replaces the window/taskbar application icon; `CustomBannerImage` replaces the top-bar emblem. Either may be specified alone.
- Paths may be relative to the exe directory or absolute, supporting any WPF-decodable format (png / ico / jpg / bmp, etc.).
- An empty path is skipped (built-in image kept, no warning); only a non-empty path that is missing or undecodable **falls back to the built-in image and emits a log warning** without failing startup (loaded with `BitmapCacheOption.OnLoad`, releasing the file handle immediately).
- Changed files: `AppConfig.cs` (fields/parsing/known keys), `MDRegUI.cfg`, `MainWindow.xaml` (emblem given `x:Name`), `MainWindow.xaml.cs` (`ApplyCustomImages`), the config reference and READMEs.

## New in v1.0.3 (2026-12-16)

- **Defender exclusion task** (`DefenderExclusion`): one-click addition of the game folder to Windows Defender exclusions to stop `gamemd.exe` / dlls being falsely flagged and quarantined. Uses the official PowerShell cmdlet (`Add-MpPreference -ExclusionPath`), compatible with Tamper Protection, never writing the registry directly; an unavailable/blocked cmdlet only warns without affecting other tasks. As a modifying task it is covered by auto-backup and restore: folders not previously excluded are removed on restore, while pre-existing user exclusions are left untouched. Adds a `BackupKind.DefenderExclusion` type and an `Infrastructure/DefenderExclusions.cs` wrapper.
- **Diagnostic report export**: a new "Export diagnostics" button re-runs all **read-only** diagnostics (excluding PathCheck, which writes the registry) and compiles them into a shareable Markdown report; no system changes, ideal for support requests. Diagnostic messages are collected separately so they never pollute the execution log.
- **Russian localization**: added the fourth language using upstream Mo3RegUI's `ru-RU` wording. `Strings.cs` gains a `Ru` dictionary (all four languages aligned at 158 keys, zero placeholder drift), the language dropdown gains Русский, the system `ru` culture maps automatically, and the choice persists across sessions.
- Incidental fixes: added the new file to the explicit csproj compile list (legacy projects have no wildcards); `ConsoleCommandManager` now disposes the process via `using` and performs a second timed `WaitForExit()` to drain async output; restore consistency no longer misreports "identical" when the Defender query fails.
- Version unification: the UI subtitle and assembly version updated to v1.0.3.

Verification: 158×4 dictionary keys aligned with zero placeholder drift; 27 source files parse cleanly under C# 7.3; csproj compile items match files on disk one-to-one; XAML `x:Name` entries match code-behind references.

## New in v1.0.4 (2026-12-16)

- **Task hover descriptions**: delivers on the earlier "hover to see what it does / what it touches / restorable" promise — previously the task tooltip was bound to the task name itself (i.e. just repeated the name). All 23 tasks now have a structured description (`TaskDesc_<Id>`, three parts: what it does / what it touches / restorable or not); `TaskCheckItem.Description` reads the key, the main-window task tooltip binds to `Description` with a longer show duration, and it refreshes with `RefreshDisplay` on language change. Each of the four dictionaries gains 23 keys (181 aligned, zero placeholder drift).
- Incidental wording fixes: Traditional Chinese labels unified; DDrawDLL description names the actual registry parent key; RemoveZoneIdentifier restore wording de-ambiguated.

Verification: 181×4 dictionary keys aligned; 27 source files parse cleanly under C# 7.3.

## Human-factor maintenance in v1.0.5 (2026-12-16)

This round reviewed the tool from a "real user" perspective, focusing on execution stability, data safety, and clarity. Mostly internal robustness fixes; the UI layout is structurally unchanged.

- **More stable execution**: external commands (netsh / powershell) now get a 30-second timeout with process-tree termination, so a blocked policy or antivirus scan no longer hangs forever; the process-mitigation task adds `-NoProfile -ExecutionPolicy Bypass` so it no longer silently fails yet reports success; the QRes read-only check opens files read-only + shared, so it works while the game is running.
- **Data safety**: a failed registry snapshot read is no longer misrecorded as "not present" — restore skips it with a warning, preventing accidental deletion of the user's original value (new READ_ERROR semantic); file snapshots are taken inside the shared lock, avoiding a half-written copy under concurrency; "N items restored" counts only successful items, failures are written to `Logs\MDRegUI-RestoreFailed-*.md` and clearly flagged in the dialog; English EXISTS / read-failure restore labels are localized in all four languages.
- **Clearer**: the config-warning log header now correctly shows "Configuration check (N warnings)"; Chinese INI files are detected by BOM → strict UTF-8 → system ANSI (GBK) and written back in the original encoding, so no more mojibake; trailing comments in the false-positive list (VulnerableAvExes) are no longer treated as filenames; a cfg read failure now records a warning + falls back to defaults instead of crashing at startup.
- Four dictionaries gain 6 keys (restore-failure / READ_ERROR related), all aligned at 185 keys per language; version unified to v1.0.5.

Verification: 27 source files parse cleanly under C# 7.3; four languages aligned at 185 keys with matching placeholders; encoding strategy lossless round-trip in 5 cases; all changed method signatures cross-checked against call sites.

## Interaction fixes in v1.0.6 (2026-12-16)

This round reviewed the tool by walking through real user workflows and running executable tests, fixing interaction and robustness issues missed earlier.

- **Task sub-items could not be checked (critical)**: `TaskGroupViewModel.Items` and the restore dialog's `BatchViewModel.Items` were declared as fields; WPF `{Binding Items}` resolves only CLR properties, so the sub-item lists rendered empty and could not be selected. Both changed to collection properties.
- **Tri-state select-all**: kept the `?? false` semantic fix; tests of 12 consecutive clicks and unchecking one item after full-select all converge with no rebound.
- **VulnerableAvExes now comma-separated**: `;` is the INI comment marker and no longer doubles as a list separator (root cause of "trailing comment mistaken for a filename"); comments are stripped before splitting on commas, legacy semicolon configs still work. cfg and reference docs updated.
- **Log titles follow language switch**: log categories now store a language key and translate on display, so exported log headings update after switching language (previously stuck in the old language).
- **Startup exceptions no longer lock the UI**: if initialization (backup / manager / worker start) throws, `Run()` resets `IsRunning` and logs a Critical message — the UI no longer stays stuck on "running" and silent scripts no longer hang.
- **Backup-save resilience**: a failed `SaveManifest` / retention cleanup no longer swallows the completion summary and log auto-save.
- **Registry handle leaks**: XNA detection and the backup/restore `OpenBaseKey` paths now dispose the parent key (while leaving the `Registry.CurrentUser` singleton untouched).
- **Restore dialog resilience**: a corrupt manifest line or a failed status check is skipped instead of preventing the whole restore dialog from opening.
- Four dictionaries gain the `TaskManager_FailedTitle` key (186 aligned); version unified to v1.0.6.

Verification: 27 files parse cleanly under C# 7.3; four languages aligned at 186 keys with no placeholder conflicts; 8 checkbox-state assertions and 4 language-switch assertions pass; config/encoding/INI-idempotency scenarios pass (GBK cases were simulated under Chinese-Windows semantics because the Linux container's ANSI code page differs).

## Feature-complete v1.0.7 (2026-12-17)

This round completes configurable paths, the auto-log toggle and the cleanup feature.

- **Configurable paths**: `[Backup]` gains `BackupDir` / `LogDir` (default `Backup` / `Logs`, matching built-in behavior); relative paths are based on the exe directory, absolute paths also work, and empty/invalid values fall back to defaults. Backup batches, crash/run/restore-failure logs all use the resolver instead of hard-coded paths.
- **Restore-dialog UI**: batches now show newest-first (including after a restore refresh), while retention still deletes oldest-first — the two are independent. A batch header whose items are all already-consistent is disabled, removing the "clicked but nothing happened" confusion.
- **Auto-save-log toggle**: a new checkbox at the bottom of the main window; cfg `AutoSaveLog=true` provides the default, a manual choice is stored in `MDRegUI.ini` and wins. When off, no auto-save and no "saved" message, without affecting the manual "Save log" button.
- **Cleanup feature (new button)**: "Clean up" opens a dialog listing backup batches and logs (name/type/size/date); select items to delete, select all/none, "keep recent (3 backups + 10 logs)", live freed-space estimate, and a confirmation before deletion. Core logic lives in `Backup/CleanupService.cs`.
- **Cleanup safety line**: only scans direct children of the configured directories and only recognizes this tool's naming (`yyyyMMdd-HHmmss` backups, `MDRegUI-*.md` logs); a second path+name check before deletion means files outside the configured directories or unrelated files the player placed there are never touched; per-item fault tolerance.
- Four dictionaries gain 16 + 1 keys (`Cleanup*` / `BtnCleanup` / `AutoSaveLog`), 203 aligned; version unified to v1.0.7.

Verification: 29 files parse cleanly under C# 7.3; four languages aligned at 203 keys with no placeholder conflicts; all XAML well-formed with event/control/string keys cross-checked; cleanup service 9 assertions (incl. out-of-scope protection), auto-log 6, checkbox 8, language 4 all pass.

## License Notice

This program is free software: you can redistribute it and/or modify it under the
terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later version.
This program is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A
PARTICULAR PURPOSE. See the GNU General Public License for more details.
