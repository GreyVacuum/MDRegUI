# MDRegUI.cfg — Configuration Reference

> Language: [简体中文](MDRegUI-Cfg-Reference.md) · [**English**](MDRegUI-Cfg-Reference.en.md)

`MDRegUI.cfg` is placed **next to MDRegUI.exe**. It is the single file a mod author
edits to adapt the tool — **no source code changes required**.

- Format: Red Alert INI dialect (`[Section]` / `Key=Value`, `;` comments,
  case-insensitive keys, UTF-8).
- If the file is missing, the program falls back to the **read-only default config
  embedded in the exe** (compiled in via `EmbeddedResource`, values identical to
  the template below), with built-in defaults as the last resort. An external cfg
  always wins and remains the only editable entry.
- **Unknown keys are reported as warnings in the log** — nothing is silently ignored.
- Player checkbox state is stored separately in `MDRegUI.ini` (program-managed,
  do not hand-edit) so this file's comments/format are never rewritten.

## Effectiveness Table

| Key | Where it takes effect | Silent-ignore risk |
|---|---|---|
| `AppTitle` | Top-bar heading + log/diagnostic report title (overrides built-in `AppNameFull`); empty = built-in | None |
| `WindowTitle` | Window title bar (taskbar name): empty = same as `AppTitle`; set = independent from heading | None |
| `AppSubtitle` | Top-bar subtitle (overrides built-in `AppSubtitle`); empty = built-in | None |
| `AuthorDisplay` | Top-bar author text (overrides built-in `AuthorDisplay`); empty = built-in | None |
| `AppDisplayName` | Program short name: log/diagnostic filename prefix; illegal chars filtered; empty = built-in `MDRegUI` | None |
| `HomepageUrl` | Target of the bottom homepage button (absolute http/https only; empty = built-in repo URL) | None (invalid URL warns and keeps built-in) |
| `HomepageLabel` | Text of the bottom homepage button (empty = built-in per-language text) | None |
| `[Tasks]` each task-ID key | First-launch checkbox default; misspelled task IDs trigger the unknown-key warning | None |
| `EnableTaskTrimming` | Trimming master switch: `false` disables trimming entirely and restores all tasks; default `true` = lists below apply | None (invalid falls back to true) |
| `EnabledTasks` | Task allow-list (comma-separated): when non-empty, only listed tasks appear; others are hidden and never run; empty = show all | None |
| `DisabledTasks` | Task deny-list (comma-separated): listed tasks are shown but greyed out, cannot be ticked, and are skipped on run | None |
| `Language` | Startup UI language (auto = follow system) | None |
| `WindowSize` | Initial window size (`WxH`, default `960x640`); clamped to the layout minimum `860x520` and to the screen work area | None (invalid format warns and keeps `960x640`) |
| `DefaultTheme` | Default theme on first launch (no `Theme` record in `MDRegUI.ini` yet): `Dark` / `Light`; a player's own toggle wins afterwards | None (invalid value warns and keeps `Dark`) |
| `GameName` | Window title, log header, messages | None |
| `LauncherExeName` | Game-dir check + compatibility task + firewall task | None |
| `GameExeName` / `SecondaryGameExeName` | Game-dir check, ProcessMitigation, firewall | None |
| `GameConfigIniName` | UserName / Resolution / Renderer / ClientVolume read-write target | None |
| `RequireBlowfishRegistration` | Ra2Reg task Blowfish.dll step | None |
| `CheckNonAsciiUsername` | UserName task check | None |
| `FirewallRulePrefix` | Firewall rule names created / restored by prefix | None |
| `ShowSourceProject` | Visibility of the top-bar "Source project: Mo3RegUI (GPLv3)" link (click opens the upstream repo); default `true` | None |
| `ShowAuthor` / `ShowGitHubLink` | Visibility of the top-bar author text / bottom GitHub button (each independent; LICENSE & docs always ship) | None |
| `DiagReportIncludeConfig` | Append an "effective configuration snapshot" (actual values of all keys) to the exported diagnostic report; default `false`; the snapshot contains local paths (`GameDir` etc.) | None (invalid value falls back to false with a warning) |
| `GameDirFromParent` | Game-directory locating switch: `false` (default) = exe dir is the game dir; `true` = locate the game root above the exe via `GameDir` (for when the exe sits in a game subfolder) | None (invalid value falls back to false with a warning) |
| `GameDir` | When `GameDirFromParent=true`, the game root relative to the exe: `..` one level up / `../..` two levels / absolute path; empty defaults to `..`. Backups/logs stay next to the exe and are unaffected | `..` |
| `EnableCustomImages` | Custom-image master switch (default `false` = built-in images) | None (invalid value falls back to false with a warning) |
| `CustomAppIcon` | Replace the `icon.ico` application icon (only when `EnableCustomImages=true`) | None (invalid path / decode failure falls back to built-in with a warning) |
| `CustomBannerImage` | Replace the `soviet.png` top-bar emblem (only when `EnableCustomImages=true`) | None (invalid path / decode failure falls back to built-in with a warning) |
| `MaxGameResolution` / `FallbackGameResolution` | Resolution task cap & fallback | None (format `WxH`; separator `x` / `X` / `×` accepted; invalid values fall back to default with a log warning) |
| `ForegroundLockTimeoutMs` | ForegroundLockTimeout target value (ms) | None |
| `CnCDDrawDllName` / `CnCDDrawIniName` | Renderer deployment & RemoveZoneIdentifier | None |
| `ClientVolumeDefault` | ClientVolume rewrite value when invalid (0–1) | None |
| `DefaultUserName` | Fallback nickname for the UserName task (used when the Windows username is unusable; printable ASCII only; empty = built-in `NewPlayer`) | Empty |
| `ObsoleteFiles` | Files the RemoveObsoleteFiles task deletes (comma-separated, relative to the game folder); default `wsock32.dll`; explicitly empty = delete nothing | Out-of-tree / absolute / drive-letter entries warn and are skipped |
| `Ra2InstallPathExe` / `YrInstallPathExe` | Ra2Reg InstallPath targets | None |
| `VulnerableAvExes` | FalsePositive / InfectedExeCheck / DisinfectParite file list (**comma**-separated, empty items filtered; the latter two append the game/launcher exes to the scan; legacy semicolon-separated configs still work — when the line has no comma it is split on semicolons; `;`/`#` are comment markers — do not use as separators) | None |
| `InfectedExeKnownGoodHashes` | InfectedExeCheck known-good hash whitelist (`name=SHA256`, `;`-separated, hash must be 64 hex chars) | Empty |
| `FirewallExtraExes` | Extra programs the FirewallSetting task allows (comma-separated, relative to the game folder); appended after the fixed four (`GameExeName` and `Resources/clientdx|ogl|xna.exe`); empty = none | Out-of-tree / absolute / drive-letter entries warn and are skipped |
| `RetentionRuns` | Restore dialog batch cleanup on startup & after runs | None |
| `LogRetentionRuns` | Automatic log retention: keep only the newest N tool-generated logs (`0` = keep all, default); cleaned on startup and after each run | None |
| `BackupDir` | Backup batch root directory (relative to exe dir or absolute; empty/invalid falls back to `RegDatas/Backup`) | `RegDatas/Backup` |
| `LogDir` | Log directory (relative to exe dir or absolute; empty/invalid falls back to `RegDatas/Logs`) | `RegDatas/Logs` |
| `AutoBackup` | Whether to snapshot original state (registry/files) before modifying tasks, for restore; the bottom-of-window checkbox can toggle this and takes precedence. ⚠ Off = changes cannot be undone | `true` |
| `AutoSaveLog` | Whether to auto-save the log to `LogDir` after each run; the bottom-of-window checkbox can toggle this and takes precedence | `true` |
| Any unknown key | — | **Warned in log** |

## Full Template

```ini
[Meta]
ConfigVersion=1

; Branding (for mods): empty = built-in 4-language text; set = fixed override, no language switch
[Brand]
; AppTitle=My RA2 MD — Custom Edition
; WindowTitle=My RA2 MD (taskbar)
; AppSubtitle=Built on the original · study use only
; AuthorDisplay=Author: YourName
; AppDisplayName=MyMod
; HomepageUrl=https://example.com/my-mod-page
; HomepageLabel=Guide
[General]
Language=auto
WindowSize=960x640
DefaultTheme=Dark
GameName=RA2-MD
LauncherExeName=RA2MD.exe
GameExeName=gamemd.exe
SecondaryGameExeName=Syringe.exe
GameConfigIniName=RA2MD.ini
RequireBlowfishRegistration=false
CheckNonAsciiUsername=false
FirewallRulePrefix=MDRegUI
ShowSourceProject=true
ShowAuthor=true
ShowGitHubLink=true
DiagReportIncludeConfig=false
; Game-directory locating (enable when the exe sits in a game subfolder; search upward)
GameDirFromParent=false
GameDir=..
; Custom images (default off = built-in icon.ico doctor icon / soviet.png emblem)
EnableCustomImages=false
; CustomAppIcon=MyImages\my-doctor.ico
; CustomBannerImage=MyImages\my-banner.png

[Tasks]
; Task-list trimming (optional): empty = show all, none disabled
; EnableTaskTrimming=true
; EnabledTasks=BasicInfo,RuntimeComponent,Ra2Reg
; DisabledTasks=DefenderExclusion
BasicInfo=true
RuntimeComponent=true
EncodingCheck=true
PathCheck=true
QRes=true
FalsePositive=true
InfectedExeCheck=true
DisinfectParite=false
SpeakerNum=true
NetworkInterface=false
DirectXRuntime=false
Ra2Reg=true
CompatibilitySetting=true
ForegroundLockTimeout=true
DDrawDLL=true
ProcessMitigation=true
FirewallSetting=true
DefenderExclusion=false       ; off by default: exclusion stops real-time scanning of the game folder; file-infecting viruses hide in exes — enable only for trusted copies
XboxGameBar=true
UserName=true
Resolution=true
Renderer=true
ClientVolume=true
RemoveObsoleteFiles=true
RemoveZoneIdentifier=true

[TaskParams]
MaxGameResolution=1920x1200
FallbackGameResolution=1920x1080
ForegroundLockTimeoutMs=200000
CnCDDrawDllName=cnc-ddraw.dll
CnCDDrawIniName=cnc-ddraw.ini
ClientVolumeDefault=0.8
DefaultUserName=
Ra2InstallPathExe=RA2.EXE
YrInstallPathExe=RA2MD.EXE
VulnerableAvExes=cncnet5.dll,ares.dll,Phobos.dll,Syringe.exe,Resources/ddraw_dxwnd.dll
InfectedExeKnownGoodHashes=
ObsoleteFiles=wsock32.dll
FirewallExtraExes=

[Backup]
RetentionRuns=0
LogRetentionRuns=0
BackupDir=RegDatas/Backup
LogDir=RegDatas/Logs
AutoBackup=true
AutoSaveLog=true
```

## Key Notes

- **`[Tasks]`** only sets first-launch defaults. Once the player changes checkboxes,
  their choices live in `MDRegUI.ini` and win. Delete `MDRegUI.ini` to re-apply
  cfg defaults.
- **`EnableTaskTrimming` / `EnabledTasks` / `DisabledTasks` (task-list trimming)**: for distributors who want to tailor which tasks players see.
  - `EnableTaskTrimming` is the **master switch**, default `true` (lists apply). Set to `false` and both `EnabledTasks` / `DisabledTasks` are ignored — all tasks show again and none are disabled — handy for temporarily turning trimming off without deleting the list config. Invalid values fall back to `true`.
  - `EnabledTasks` is an **allow-list**: once non-empty, only listed tasks appear;
    all others are **completely hidden** and never run. Empty (default) = show all.
  - `DisabledTasks` is a **deny-list**: listed tasks still appear but their checkbox
    is greyed out and cannot be ticked; they are skipped on run and in silent mode,
    and marked "disabled" in the UI.
  - Both can be set together: the allow-list first decides "what shows", then the
    deny-list decides "which of those are disabled". Both are comma-separated task
    IDs, whitespace-tolerant, case-insensitive, de-duplicated; IDs not in the task
    catalog produce a log warning to catch typos.
  - **Note**: these control "whether a task exists / is usable" and take priority over
    both the `[Tasks]` checkbox defaults and the `MDRegUI.ini` memory — a hidden or
    disabled task never runs regardless of default or remembered state.
- **`RetentionRuns`**: `0` keeps every backup batch forever; `N` keeps only the
  newest N run batches.
- **`BackupDir` / `LogDir`**: by default both kinds of data are gathered under
  one folder next to the exe: `RegDatas\Backup\` and `RegDatas\Logs\`. They can be
  relocated (relative paths are based on the exe directory; absolute paths also
  work); empty or invalid values fall back to those defaults. **Upgrade note**:
  the new version only uses the RegDatas directory; old root-level `Backup\` /
  `Logs\` are left untouched (not migrated) — handle them yourself if needed.
  Switching to a custom directory likewise does not migrate data.
- **`AutoBackup`**: `true` (default) snapshots the original state before
  modifying tasks so they can be restored; `false` still runs the changes but
  does **not** back them up, so they **cannot be undone**. The main window has
  an "auto-backup before changes" checkbox at the bottom (hover for risk hint);
  a manual choice is stored in `MDRegUI.ini` and takes precedence over this
  default. If auto-backup was off for a run that made changes, a warning is
  written to the log. Note: the undo snapshot taken by the restore operation is
  **not** affected by this switch (it is a safety net, always enabled).
- **`AutoSaveLog`**: `true` (default) auto-writes the log to `LogDir` after each
  run; `false` disables auto-saving. The main window has an "auto-save log after
  each run" checkbox at the bottom; a manual choice is stored in `MDRegUI.ini`
  and takes precedence over this default. Turning auto-save off does not affect
  the manual "Save log" button.
- **Backup semantics**: every modifying task snapshots the original registry
  value / file / firewall-rule / Defender-exclusion existence **before** changing
  anything, into `Backup\<batch>\`. Restore = write back the original state;
  values/files/exclusions that did not exist before are removed on restore.
  Restoring snapshots the current state first, so restore itself is undoable.
- **Backup pre-check**: when the restore dialog opens, it verifies each file item's
  `.bak` copy still exists (registry/firewall/Defender originals live in the manifest,
  not a separate copy). If a copy was cleaned up or lost, that item is flagged
  "backup copy missing → cannot restore" and disabled up front, so you never learn
  about a failed restore only after clicking it.
- **`DefenderExclusion` task** (**off by default**): adds the game folder to Windows
  Defender exclusions to stop `gamemd.exe` / dlls being falsely flagged and quarantined.
  It uses the official PowerShell cmdlet (`Add-MpPreference -ExclusionPath`), compatible
  with Tamper Protection, and never writes the registry directly; if the cmdlet is
  unavailable or blocked by policy it only warns without affecting other tasks.
  The task is restorable: folders not previously excluded are removed on restore,
  while pre-existing (user-owned) exclusions are left untouched.
  - **⚠ Security note**: an exclusion stops Defender from **real-time scanning** that
    folder (the whole tree, including subfolders). File-infecting viruses
    (`Virus/Sality.*`, `Virus/Jadtre.*`, etc.) hide inside `.exe` files and use
    polymorphism to evade signatures — an excluded folder is exactly the environment
    they thrive in. This task is therefore off by default; only set it to `true` (or
    tick it in the UI) if you trust the game's source. If unsure, run a **full scan**
    first (exclusions do not affect on-demand/scheduled scans, and third-party
    antiviruses are unaffected). The UI also has
  an "Export diagnostics" button that re-runs all read-only diagnostics into a
  shareable text report without changing the system.
- **UI language**: `auto` / `zh-Hans` / `zh-Hant` / `en` / `ru` (Russian). A manual
  choice is remembered in `MDRegUI.ini`; the UI language is also the log language.
- **`[Brand]` branding (mod-level)**: makes the UI's displayed "names" configurable so custom builds need no source changes.
  - `AppTitle` overrides the **top-bar heading + log/diagnostic report title**; `WindowTitle` separately overrides the **window title bar (taskbar name)**, falling back to `AppTitle` when empty — the two can differ; `AppSubtitle` the top-bar subtitle; `AuthorDisplay` the top-bar author; `AppDisplayName` is the short program name used as the log/diagnostic filename prefix (e.g. `MyMod-20251217-120000.md`), with Windows-illegal characters and spaces filtered out.
  - **Empty = built-in 4-language text** (default behavior unchanged, translations still follow UI language); **non-empty = fixed override that does NOT follow the UI language** — branding set by the mod author should not change with the player's language.
  - After changing the filename prefix, the "Clean up" dialog recognizes both the new prefix and the built-in `MDRegUI` prefix, so old logs remain cleanable; unrelated files dropped by the player are still untouched.
  - Note: `GameName` is the **game's name** (used for game-dir checks/prompts) and is independent of the app branding.
- **Attribution keys** hide UI elements only: `ShowSourceProject` controls the top-bar
  "Source project" link (click opens the upstream Mo3RegUI repo), `ShowAuthor` the author
  text, and `ShowGitHubLink` the bottom GitHub button. Each is independent. GPLv3 requires
  the LICENSE file and `Docs/Changes-vs-Mo3RegUI.md` to ship with any distribution regardless.
- **`HomepageUrl` / `HomepageLabel` (distributor links)**: the bottom "Homepage" button points at this project's repo by default. Repackagers can point `HomepageUrl` at their own release post / guide (absolute `http`/`https` only; other schemes warn and keep the built-in URL) and change the button text with `HomepageLabel` (empty = built-in per-language "GitHub" text). The top-bar "Source project" link stays fixed to the upstream Mo3RegUI repo (GPL attribution) and is not overridable.
- **`DefaultTheme`**: only decides the theme on **first launch / when no theme is remembered yet** (`Dark` default / `Light`). Once the player clicks the theme button the choice is written to `MDRegUI.ini` and always wins; delete `MDRegUI.ini` to re-apply the default.
- **`DefaultUserName`**: fallback nickname written by the UserName task when the Windows username is unusable (e.g. a non-ASCII name filtered to empty); printable ASCII only; empty keeps upstream `NewPlayer`. Clients that already have `MultiPlayer/Handle` are never overwritten.
- **`LogRetentionRuns`**: `0` (default) keeps all logs forever; `N` keeps only the newest N (cleaned on startup and after each run; only files in `LogDir`'s direct children matching the tool's log-name whitelist are touched).
- **`WindowSize`**: initial window size (`WxH`, separators `x`/`X`/`×` accepted). Default `960x640`; smaller values are raised to the layout minimum (`860x520`), larger ones are clamped to the screen work area so the window never opens off-screen. Only the initial size — a player's resized window is not remembered.
- **Configuration warnings in the diagnostic report**: cfg load-time warnings (unknown sections/keys, invalid booleans, out-of-range numbers and skipped entries of the path lists) are appended to the diagnostic report header as a "Configuration warnings" section — **always**, no `DiagReportIncludeConfig` needed (previously they only appeared in the in-app log and were easily lost when a player sent a report). Warning texts contain only key names and offending values, no local paths.
- **Config fingerprint in the diagnostic report**: the report header now appends the build variant (`standard` / `embedded` / `embedded-only`), config source (`external` / `embedded` / `built-in`) and the config text's SHA256, so the author can tell remotely which exe a user runs and whether the config was modified (no sensitive content).
- **`DiagReportIncludeConfig`**: when set to `true`, the exported diagnostic report ends with an "effective configuration snapshot" section — all keys grouped by cfg section with their **actual effective values** (parsed typed values, not the raw cfg text/comments; task-trimming state and each task's default check state included). Use it when a player's report should show exactly which configuration ran (e.g. built-in embedded defaults vs. an edited external cfg). Default `false`, since the snapshot contains local paths (`GameDir` / `BackupDir` etc.); distributors who enable it should tell players to review before sharing.
- **`ObsoleteFiles`**: deletion list of the `RemoveObsoleteFiles` task (comma-separated, relative to the game folder). Default `wsock32.dll` (upstream behaviour); add other legacy leftovers (old client remnants etc.) here; explicitly empty = empty list, the task deletes nothing. Only relative paths inside the game folder are accepted: absolute paths, drive letters and entries containing `..` warn and are skipped at parse time, and the task re-checks path containment against the resolved game folder before deleting (defence in depth) — it can never delete outside the game folder.
- **`FirewallExtraExes`**: **extra** list for the `FirewallSetting` task (comma-separated, relative to the game folder). The fixed four (`GameExeName`, `Resources/clientdx.exe`, `Resources/clientogl.exe`, `Resources/clientxna.exe`) are always kept; add custom client or launcher names here (duplicates of existing entries are skipped). Rules are still named after `FirewallRulePrefix` and snapshotted individually, so they restore normally.
- **Custom images**: `EnableCustomImages=false` (default) uses built-in images
  exclusively (`icon.ico` doctor icon + `soviet.png` top-bar emblem). When set to
  `true`, `CustomAppIcon` replaces the window/taskbar icon and `CustomBannerImage`
  replaces the top-bar emblem; either may be left unset. Paths may be relative to
  the exe directory or absolute, in any WPF-decodable format (png/ico/jpg/bmp).
  **An empty path is skipped silently (built-in image kept, no warning); only a
  non-empty path that is missing or undecodable falls back with a log warning.**
  Restart the program for changes to take effect.
- **Validation**: unknown sections/keys, unrecognized booleans and out-of-range
  numbers (`ForegroundLockTimeoutMs <= 0`, `ClientVolumeDefault` outside 0..1,
  `RetentionRuns` / `LogRetentionRuns` < 0, `DefaultTheme` not Dark/Light,
  `HomepageUrl` not http/https, invalid resolutions) produce a warning in the log and keep
  the built-in default instead of failing silently. Out-of-tree / invalid entries in
  `ObsoleteFiles` / `FirewallExtraExes` warn individually and are skipped.
