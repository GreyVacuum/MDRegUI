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

### Round 11: 50-Pass Full Audit & Parallel State-Machine Hardening (2026-12-31)

A 50-pass matrix (10 build/project, 15 concurrency/state, 15 correctness/data safety, 8 localization/UI, 2 docs/compile regression) was executed. 23 additional fixes landed:

| # | Issue | Fix |
|---|-------|-----|
| 22 | Parallel tasks edited the same client INI while `SnapshotFile` ran outside the lock: a later task could snapshot after an earlier task wrote back, so restoring in manifest order reintroduced earlier changes | Moved all client INI snapshots inside `Locks.GameConfigIni` together with the read-modify-write; `RestoreService.Restore` now walks the selection in **reverse order** (undo-stack semantics) and supports restoring a subset |
| 23 | `RendererTask` snapshotted ddraw files outside `Locks.CnCDDrawDeployment`, racing `RemoveZoneIdentifierTask` | Merged snapshot + `singlecpu` edit + deployment into one `CnCDDrawDeployment` critical section |
| 24 | `ConsoleCommandManager` had no timeout and never disposed `Process`: a hung netsh/powershell blocked the BackgroundWorker forever and left `IsRunning` stuck | Added a 60 s timeout, `taskkill /T /F` process-tree cleanup, `finally` disposal and locked async output collection |
| 25 | `TaskManager.WaitCount` was non-atomic; an exception in a message handler could skip `TaskCompleted` so `CompleteRun` never ran; worker start failures did not roll back; message forwarders were never unsubscribed | `Interlocked` + `Thread.VolatileRead`; `TaskCompleted` in `finally`; start-failure rollback with empty-batch finalization; forwarder unsubscribed in `finally` |
| 26 | An exception during `MainWindowViewModel.Run()` startup (`BackupStore.StartNew` / `RunAsync`) left `IsRunning` permanently true, locking out Run, Restore and `/silent` exit | Wrapped startup in try/catch, rolled back `IsRunning`, saved any created manifest and logged a Critical message |
| 27 | `CompleteRun` / `SaveLog` / `AutoSaveLog` swallowed exceptions or aborted remaining finalization | Isolated backup finalization, UI state memory and log writing; surfaced failures as Warning/Error |
| 28 | `Strings.current` was non-volatile and language could be switched during execution, tearing message languages | Made the field `volatile` and disabled the language combo while running |
| 29 | Single-instance mutex name relied on `string.GetHashCode()` and `AbandonedMutexException` crashed restart after a prior crash | Deterministic SHA256-derived path token; abandoned mutex treated as owned |
| 30 | `RemoveZoneIdentifierTask` directory walk had no reparse-point guard; a self-referencing junction caused unbounded queueing and worker hang | Skips `FileAttributes.ReparsePoint` directories and records access failures |
| 31 | Global lock objects could be reassigned | `Locks.GameConfigIni` / `CnCDDrawDeployment` made `readonly` |
| 32 | Checking a single item in the Restore dialog did not update the "Restore (N items)" button; `Show` and the constructor both called `LoadItems` (double netsh scan) | Live count updates on item selection; `Show` passes its loaded list into a single `RebuildBatches` |
| 33 | Two batches started within the same second overwrote each other; `ListBatches` pattern `????????-??????` ignored suffixes | Collision suffix `-2/-3` in `StartNew`; regex `^\d{8}-\d{6}(-\d+)?$` in `ListBatches` |
| 34 | A missing backup file was still counted as "restored" | Only count when the backup file exists and the write succeeds |
| 35 | Hand-edited manifests could traverse outside the backup directory or inject cmd/netsh arguments | `ResolveBackupFile` rejects `..` and rooted paths; `IsSafeNetshRuleName` rejects `"`, `%`, `&`, `\|`, `<`, `>`, `^` |
| 36 | `ForegroundLockTimeoutTask` / `DDrawDLLTask` dereferenced null if the registry key was missing | `CreateSubKey` + null guard in the former; explicit null guard with clear error in the latter |
| 37 | Out-of-range numbers and invalid booleans in cfg silently fell back to defaults | Range checks (`ForegroundLockTimeoutMs > 0`, `ClientVolumeDefault 0..1`, `RetentionRuns >= 0`) and warnings for invalid booleans |
| 38 | The configuration warning header appeared N+1 times in the UI log | Removed the empty-body header entry; the Markdown exporter still emits one group heading |
| 39 | Exported log's first line called `Strings.T("AppTitle")`, a nonexistent key, emitting a literal `# AppTitle` | Switched to the defined `AppNameFull` key |
| 40 | Switching language during execution reset the window title, losing "remaining N tasks"; Save Log button CanExecute was stale after config warnings | Unified `UpdateTitle()`; `CommandManager.InvalidateRequerySuggested()` on message insertion |
| 41 | Re-applying the same theme repeatedly reloaded resource dictionaries | Short-circuit in `ThemeManager.Apply` |
| 42 | Compile-time constant branch produced `warning CS0162: Unreachable code` | Simplified `CompatibilitySettingTask` list construction; full net40/C#7.3 compile is clean with zero errors and warnings |
| 43 | Clicking Run with no tasks checked did nothing silently, looking like a broken button | Show an explicit "Please select at least one task" prompt (new tri-language `NoTaskSelected` key) |
| 44 | In `/silent` mode with all cfg task defaults false, `Run()` returned without ever toggling `IsRunning`, so the process never exited | Check `IsRunning` immediately after `Run()` and call `Shutdown()` if no batch started |
| 45 | **(Round 2, introduced by a prior fix)** `TaskManager`'s tail fallback could fire `TaskCompleted` a second time when a worker finished extremely fast, running `CompleteRun` twice (duplicate completion message, duplicated log save and retention) | Track `startedWorkers`; fire the tail fallback only when zero workers started; add an `IsRunning` reentry gate in `CompleteRun` |
| 46 | `RestoreService.OpenKey` / `BackupStore.OpenKey` leaked the baseKey handle from `OpenBaseKey` on every HKLM call (one leak per registry item scanned by the restore dialog) | Dispose baseKey via `using` (HKCU static key excepted; child keys hold independent handles) |
| 47 | Firewall rule-existence check relied on the English netsh output `"No rules match"` — localized output on Chinese systems made the check always wrong, corrupting `EXISTS` records and restore decisions | Locale-independent check: `exitCode==0` and output contains the table's dashed separator `---` (always present when a rule matches) |
| 48 | The restore dialog ran `Restore` synchronously on the UI thread (per-item netsh, up to 60 s each), freezing the window for minutes | Moved to a `BackgroundWorker`: buttons disabled + wait cursor + `Closing` cancelled while running; result shown and list refreshed back on the UI thread |
| 49 | Firewall rule deletion counted as "restored" regardless of exit code, over-reporting success | Only count `restored++` when `exitCode==0` |
| 50 | `App.xaml.cs` caught `AbandonedMutexException` — dead code (`Mutex` constructors never throw it) with a misleading comment | Removed the try/catch; rewrote the comment to match real semantics (the OS reclaims mutexes of dead processes; `createdNew=false` only means another instance is running) |
| 51 | **New feature**: infected-file check task `InfectedExeCheck` (read-only diagnostic; absent upstream) | See the "Infected file check" section below; adds cfg keys `InfectedExeCheck` ([Tasks]) and `InfectedExeKnownGoodHashes` ([TaskParams]) |
| 52 | **New feature**: Parite disinfection task `DisinfectParite` (modifying, cfg-default-off; absent upstream) | See the "Parite disinfection" section below |

### Parite disinfection (DisinfectParite, modifying, default off)

The "deliberately not implemented" conclusion above was updated after new material surfaced: the 52pojie thread "Worm.Parite.Residented detailed analysis + dedicated-killer src" (author Azure[LCG], 2010) publishes the complete killer source, and its core-DLL sample (`cft3B18.tmp`, 2001-10-11) shares the same hash as TeamT5's published IoC — two independent sources analyzed the same variant, and the thread's decoded config dump matches the source offsets field by field. The repair is therefore implemented to that source's exact semantics:

- **key** = operand of the first `imm32` instruction (`0x68` or `(b&0xB0)==0xB0`) in the polymorphic decoder at the entry point; **data** = operand of the second such instruction (virus data-area VA)
- **oep** = `*(data+0x10) ^ key`; **imp1/imp2** = `(*(data+0x28/0x2C) ^ key) - ImageBase`
- kernel32's first two import thunks are restored to `imp1-2` / `imp2-2` (2-byte Hint precedes IMAGE_IMPORT_BY_NAME)
- EP=OEP; virus section header zeroed; `NumberOfSections--`; `SizeOfImage` rolled back to the virus section VA (more precise than the source's hardcoded `-0x1000`, matching the CSDN manual-fix value); original file size restored only when the virus section is physically last
- `.rdata` attributes are left untouched (original values not published; harmless at runtime)

**Safety gates (any failure → refuse, file untouched)**: decoded data area must lie inside the virus section VA range; OEP must land in a non-virus section with raw data; imp1/imp2 must decode to readable ASCII import names; kernel32's first two thunks must be confirmed hijacked; the entire repair happens in an in-memory buffer and is **re-verified before write** (re-parse the PE, infection signatures must be gone, import names must match the recovered values); a BackupStore snapshot is mandatory before writing (revertible from the restore dialog).

**Empirical verification** (sandbox-synthesized samples, algorithm mirrored line by line): a PE with kernel32 imports was infected per the Parite layout (`.mpg` trailing section + polymorphic decoder stub + XOR config + ILT/IAT hijack) → after disinfection the **OEP, import names and file size were recovered byte-exactly**; two negative cases (corrupted import-name field, data area outside the virus section) were correctly refused by the gates. Known boundary: a single-bit corruption of the OEP field still lands inside the original section and is undetectable by structural gates — mitigated by snapshot rollback and the "please test-launch the game" hint.

**Scope limitation (honest disclosure)**: this algorithm targets the 52pojie/TeamT5 same-source variant (single-layer simple XOR). TeamT5's blog additionally describes a variant whose OEP is decoded via four XOR rounds driven by `sub_40232C` inside the DLL, with the key computation unpublished — such files are refused by the gates with a "structure does not match the supported repairable variant" message; they are never touched blindly.

### Infected file check (InfectedExeCheck, read-only)

All detection signatures come from public sources with multi-source agreement; nothing is guesswork:

- **Win32.Parite/Pinfi structural signature**: entry point points into the trailing section whose name starts with `.` plus random letters (e.g. `.mpg` / `.heb` / `.spm-`). Sources: TeamT5 "Win32.Parite in-depth analysis and scanner", Microsoft MMPC "Virus:Win32/Parite", CSDN "Encountering Parite".
- **Ramnit signature**: appended section named `.rmnet` (exact-match blacklist).
- **PE checksum weak indicator**: reported only when the header checksum is non-zero and mismatches the computed value (many legacy EXEs never maintain it; explicitly labeled as possible false positive).
- **Known-good SHA256 whitelist**: entries recorded in cfg `InfectedExeKnownGoodHashes` report "verified clean" on match.
- **Benign section-name whitelist** (`.text`/`.rdata`/`.reloc` etc.) reduces Parite-heuristic false positives.

**Decision evolution on automatic disinfection**: the initial assessment (based on TeamT5's blog only) found three key steps undocumented — (1) the polymorphic decoder at the entry point mutates per sample with no public parsing algorithm; (2) the 16-byte key computation for the OEP decode (`sub_40232C` in TeamT5's analysis) is unpublished; (3) where the original import names are stored for restoration is unpublished — so only detection shipped at first. Later research uncovered the complete disinfection source published on 52pojie (see #52), which resolved (1) and (3); the disinfection task landed with full structural gates. This detection task itself remains strictly read-only: it reports "suspected infection" with verification guidance (compare against a trusted SHA256 / full antivirus scan).

Verification: on 40 official .NET Framework 4.0 reference assemblies the checksum algorithm matched the official declared values 40/40 with zero false positives; a synthesized "simulated Parite infection" PE (entry point in a `.mpg` trailing section) was detected on the spot.

See the per-pass verification matrix in [`Docs/Audit-50-Passes.md`](Audit-50-Passes.md) and [`Docs/Audit-Round2-56-Checks.md`](Audit-Round2-56-Checks.md) (round 2: 50-pass matrix plus one dedicated regression check per discovered bug — 56/56 PASS).

### Parite disinfection aligned with the official implementation (audit round 5, 2027-01)

Audit round 5 obtained and disassembled the **official BitDefender Parite Removal Tool** (bundled with a Chinese incident-response toolset on GitHub; statically analyzed after UPX unpacking) and surgically corrected the config-block semantics of the disinfection algorithm:

- **Before**: per the publicly available 52pojie description, config fields `+0x28/+0x2C` were read as original import-name RVAs and written back as `imp-2` — inconsistent with the official implementation; on real samples the gates would safely refuse (feature inert, but never corrupting).
- **After**: aligned field-by-field with the official tool — the decoder call is located via "0x75 xx backward jump + 0x90 padding + sliding XOR decryption resolving 0xE8"; OEP at call+0x0C; two "hijacked-array file offset + original value pair" groups (call+0x2C/0x30/0x34 and call+0x38/0x3C/0x40) written back **verbatim**; config offsets are cross-checked against runtime hijack detection and any mismatch refuses.
- The disinfected synthetic sample is now **byte-identical to the pristine file** (strongest possible assertion added); audit matrix 65/65 PASS, e2e 4/4 PASS.
- Known limitations (honest disclosure): variant C (interleaved-key double encryption of OEP) is still refused; no wild infected sample has been obtained, so on-machine verification should proceed incrementally.

See [`Docs/Audit-Round5-BitDefender-Alignment.md`](Audit-Round5-BitDefender-Alignment.md).

### Audit round 6 + self anti-infection protection (2027-01-01)

Every constant from audit round 5 was re-verified field-by-field against the BitDefender
official disassembly; two defects were found and fixed:

- **Decoder 0x90 padding skip bound** tightened to the official `0x60` window (previously
  bounded by the section end, more permissive than official).
- **Deterministic variant C refusal**: a standard reflected CRC32 is implemented per the
  official `0x401000` semantics; when the hash of the 50 decrypted bytes at the call
  target hits `0x6d9c9c20` (the interleaved-OEP-mask variant) the repair is refused —
  fixing a hazard where only the probabilistic OEP gate guarded against writing a broken EP.

New **self anti-infection protection** (R68): at startup the tool checks its own exe
using the same structural signatures as the infection-check task; on detection it shows
a trilingual warning and refuses to run; `/silent` mode writes
`Logs\MDRegUI-selfcheck-*.md` and exits. Always on, no cfg key. Audit matrix now
**68/68 PASS**; e2e extended to **5 cases** all PASS (including a CRC32-forged variant C
negative case).

See [`Docs/Audit-Round6-Review-SelfProtection.md`](Audit-Round6-Review-SelfProtection.md).

### Self-repair: an infected copy of this tool can shed the virus and return to normal (2027-01-01)

On top of the startup self-check (R68 "infected, refuse to run"), a self-repair path was
added (R69): when a Parite infection is detected and all disinfection gates pass, the
user is asked for consent, then the same disinfection engine repairs the tool itself —
repaired bytes are written to a temp file and verified byte-by-byte on read-back, the
infected original is renamed to `.infected-<timestamp>.backup` (kept as evidence and
rollback), and the repaired file is moved into place; failure there rolls the backup
back automatically. Restarting the tool afterwards returns it to normal. Unrepairable
cases (non-Parite / gate refusal) fall back to the refuse-to-run behavior with a
reason; silent mode never modifies files. Four trilingual strings were added (including
a resident-virus re-infection warning). Audit matrix now **69/69 PASS**.

## License Notice

This program is free software: you can redistribute it and/or modify it under the
terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later version.
This program is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A
PARTICULAR PURPOSE. See the GNU General Public License for more details.
