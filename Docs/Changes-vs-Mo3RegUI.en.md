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

### Embedded default config: single-file deployment starts with shipped defaults (2027-01-01)

MDRegUI.cfg is compiled into the exe as an `EmbeddedResource` (manifest resource
name `MDRegUI.cfg`, pinned via `LogicalName`). Config source priority:
an external MDRegUI.cfg beside the exe wins and is parsed key-by-key (existing
behavior completely unchanged); when it is missing, the tool falls back to the
embedded read-only defaults and logs a hint ("place MDRegUI.cfg beside the exe
to customize"); if neither is available, built-in defaults apply with a warning.
The external cfg remains the only editable entry; the embedded copy is read-only
and never written to disk. The encoding-detection logic was extracted into
`IniDocument.ReadBytes` for reuse; `ReadFile` semantics unchanged. Audit matrix
now **70/70 PASS**.

### Build variants: standard (external required) / embedded (special) (2027-01-01)

`Release` / `Debug` are the default **external-required** standard build; embedding is a
special variant exposed as the `ReleaseEmbed` configuration:

| Configuration | Variant | Behavior |
|---|---|---|
| `Release` (and `Debug`) | **standard - external required** | No embedded cfg (`NO_EMBED_CFG` define); missing external MDRegUI.cfg refuses to start (message box; under `/silent` writes `Logs\MDRegUI-config-required.log` and exits with code 2) |
| `ReleaseEmbed` | **embedded - special** | Default cfg embedded in the exe (`EmbedCfg=true`); external cfg wins, missing external falls back to the embedded read-only defaults with a log hint |
| `ReleaseEmbedOnly` | **pure embedded - locked** | Default cfg embedded in the exe (`DefineConstants` includes `EMBED_CFG_ONLY`); any external MDRegUI.cfg is ignored even if present (never read or parsed), with a log hint that it was ignored |

Mechanism: `csproj` gates the `<EmbeddedResource>` item with the `EmbedCfg` property
(default `false`); when not embedded (`EmbedCfg != true`) it defines `NO_EMBED_CFG`.
`AppConfig` sets `FatalError` when the external file is missing (never silently falls
back to field defaults) and `App.OnStartup` blocks startup. The pure-embedded variant
additionally defines `EMBED_CFG_ONLY`: `AppConfig.Load` takes a separate branch that
reads only the embedded resource (shared via `TryReadEmbeddedCfg`). Two strings added
in all four languages. Audit matrix **72/72 PASS**.

### Author-facing cfg keys: distributor options + support fingerprint (2027-01-01)

Following the "distributing author / tool maintainer" split, five cfg keys were added
(whitelist 66 -> 71, active template 61 -> 66):

| Key | Default | Behavior |
|---|---|---|
| `[General] DefaultTheme` | `Dark` | Theme on first launch (no `Theme` record in `MDRegUI.ini`): `Dark`/`Light`; a player toggle wins afterwards |
| `[TaskParams] DefaultUserName` | empty=`NewPlayer` | Fallback nickname for the UserName task when the Windows username is unusable (printable ASCII only) |
| `[Brand] HomepageUrl` | empty=built-in repo URL | Target of the bottom homepage button (absolute http/https only; invalid warns and keeps built-in) |
| `[Brand] HomepageLabel` | empty=per-language built-in | Text of the bottom homepage button |
| `[Backup] LogRetentionRuns` | `0`=keep all | Automatic log retention: keep only the newest N tool-generated logs (cleaned on startup and after each run, reusing the name whitelist and secondary safety check) |

Also (support-oriented, no cfg key): the exported diagnostic report header now appends
the **build variant** (standard / embedded / embedded-only), **config source**
(external / embedded / built-in) and the **config text SHA256**, so the author can tell
remotely which exe a user runs and whether the config was modified; three strings added
in all four languages.

Safety notes: `HomepageUrl` accepts only `http`/`https` (no `file:` or custom schemes
handed to `Process.Start`); `SourceProjectUri` (upstream Mo3RegUI link) stays fixed
(GPL attribution; `ShowSourceProject` can still hide it). Audit matrix **73/73 PASS**.

### Author-facing cfg keys, round 2: troubleshooting snapshot + customizable lists (2027-01-01)

Three more cfg keys for distributing authors (whitelist 71 -> 74, active template 66 -> 69):

| Key | Default | Behavior |
|---|---|---|
| `[General] DiagReportIncludeConfig` | `false` | Append an "effective configuration snapshot" section to the exported diagnostic report: actual effective value of every key (parsed typed values, not raw cfg text), incl. task-trimming state and task default check state; contains local paths, hence off by default |
| `[TaskParams] ObsoleteFiles` | `wsock32.dll` | Deletion list of RemoveObsoleteFiles (comma-separated, relative to the game folder); explicitly empty = delete nothing |
| `[TaskParams] FirewallExtraExes` | empty | Extra firewall-allow programs for FirewallSetting (comma-separated, relative to the game folder); the fixed four stay, duplicates skipped |

Safety notes: both list keys accept only relative paths inside the game folder — absolute
paths, drive letters, `..` escapes and quote/wildcard/control characters are rejected at
parse time (warning per entry, never silent); `RemoveObsoleteFiles` additionally re-checks
path containment against the resolved game folder before deleting (defence in depth).
`FirewallExtraExes` rules still carry `FirewallRulePrefix`, are snapshotted per rule and
restore normally. Also fixed the `Language` comment in cfg/docs to list `ru`. One string
added in all four languages (`DiagConfigSnapshot`). Audit matrix **76/76 PASS**.

### Author-facing cfg keys, round 3: config warnings in the report + initial window size (2027-01-01)

| Key / behavior | Default | Notes |
|---|---|---|
| "Configuration warnings" section in the diagnostic report (no new key) | always included | cfg load-time warnings (unknown sections/keys, invalid booleans, out-of-range values, skipped path-list entries) get their own section in the report header; previously they only appeared in the in-app log and were lost when a player sent a report. Texts contain key names and offending values only |
| `[General] WindowSize` | `960x640` | Initial window size (`WxH`): raised to the layout minimum `860x520`, clamped to the screen work area; invalid format warns and keeps the default |

Whitelist 74 -> 75, active template 69 -> 70, one new string in all four languages
(`DiagConfigWarnings`). Audit matrix **78/78 PASS**. Backup compression was evaluated and rejected: snapshots are almost all a few KB of INI
files (only `ddraw.dll`/exe are somewhat larger), so the expected gain is negligible and
does not justify touching `BackupStore` / `RestoreService` preflight / `CleanupService` or
risking the restore safety net; use `[Backup] RetentionRuns=N` to cap disk usage.

## License Notice

This program is free software: you can redistribute it and/or modify it under the
terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later version.
This program is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A
PARTICULAR PURPOSE. See the GNU General Public License for more details.
