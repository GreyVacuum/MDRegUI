# MDRegUI.cfg — Configuration Reference

> Language: [简体中文](MDRegUI-Cfg-Reference.md) · [**English**](MDRegUI-Cfg-Reference.en.md)

`MDRegUI.cfg` is placed **next to MDRegUI.exe**. It is the single file a mod author
edits to adapt the tool — **no source code changes required**.

- Format: Red Alert INI dialect (`[Section]` / `Key=Value`, `;` comments,
  case-insensitive keys, UTF-8).
- If the file is missing, the program runs with built-in defaults (identical to
  the values below).
- **Unknown keys are reported as warnings in the log** — nothing is silently ignored.
- Player checkbox state is stored separately in `MDRegUI.ini` (program-managed,
  do not hand-edit) so this file's comments/format are never rewritten.

## Effectiveness Table

| Key | Where it takes effect | Silent-ignore risk |
|---|---|---|
| `[Tasks]` each key | First-launch checkbox default; misspelled task IDs trigger the unknown-key warning | None |
| `Language` | Startup UI language (auto = follow system) | None |
| `GameName` | Window title, log header, messages | None |
| `LauncherExeName` | Game-dir check + compatibility task + firewall task | None |
| `GameExeName` / `SecondaryGameExeName` | Game-dir check, ProcessMitigation, firewall | None |
| `GameConfigIniName` | UserName / Resolution / Renderer / ClientVolume read-write target | None |
| `RequireBlowfishRegistration` | Ra2Reg task Blowfish.dll step | None |
| `CheckNonAsciiUsername` | UserName task check | None |
| `FirewallRulePrefix` | Firewall rule names created / restored by prefix | None |
| `ShowSourceProject` / `ShowAuthor` / `ShowGitHubLink` | UI attribution visibility (each independent; LICENSE & docs always ship) | None |
| `GameDirFromParent` | Game-directory locating switch: `false` (default) = exe dir is the game dir; `true` = locate the game root above the exe via `GameDir` (for when the exe sits in a game subfolder) | None (invalid value falls back to false with a warning) |
| `GameDir` | When `GameDirFromParent=true`, the game root relative to the exe: `..` one level up / `../..` two levels / absolute path; empty defaults to `..`. Backups/logs stay next to the exe and are unaffected | `..` |
| `EnableCustomImages` | Custom-image master switch (default `false` = built-in images) | None (invalid value falls back to false with a warning) |
| `CustomAppIcon` | Replace the `icon.ico` application icon (only when `EnableCustomImages=true`) | None (invalid path / decode failure falls back to built-in with a warning) |
| `CustomBannerImage` | Replace the `soviet.png` top-bar emblem (only when `EnableCustomImages=true`) | None (invalid path / decode failure falls back to built-in with a warning) |
| `MaxGameResolution` / `FallbackGameResolution` | Resolution task cap & fallback | None (format `WxH`; separator `x` / `X` / `×` accepted; invalid values fall back to default with a log warning) |
| `ForegroundLockTimeoutMs` | ForegroundLockTimeout target value (ms) | None |
| `CnCDDrawDllName` / `CnCDDrawIniName` | Renderer deployment & RemoveZoneIdentifier | None |
| `ClientVolumeDefault` | ClientVolume rewrite value when invalid (0–1) | None |
| `Ra2InstallPathExe` / `YrInstallPathExe` | Ra2Reg InstallPath targets | None |
| `VulnerableAvExes` | FalsePositive file list (**comma**-separated, empty items filtered; `;`/`#` are comment markers — do not use as separators; legacy semicolon configs still work) | None |
| `RetentionRuns` | Restore dialog batch cleanup on startup & after runs | None |
| `BackupDir` | Backup batch root directory (relative to exe dir or absolute; empty/invalid falls back to `RegDatas/Backup`) | `RegDatas/Backup` |
| `LogDir` | Log directory (relative to exe dir or absolute; empty/invalid falls back to `RegDatas/Logs`) | `RegDatas/Logs` |
| `AutoSaveLog` | Whether to auto-save the log to `LogDir` after each run; the bottom-of-window checkbox can toggle this and takes precedence | `true` |
| Any unknown key | — | **Warned in log** |

## Full Template

```ini
[Meta]
ConfigVersion=1

[General]
Language=auto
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
; Game-directory locating (enable when the exe sits in a game subfolder; search upward)
GameDirFromParent=false
GameDir=..
; Custom images (default off = built-in icon.ico doctor icon / soviet.png emblem)
EnableCustomImages=false
; CustomAppIcon=MyImages\my-doctor.ico
; CustomBannerImage=MyImages\my-banner.png

[Tasks]
BasicInfo=true
RuntimeComponent=true
EncodingCheck=true
PathCheck=true
QRes=true
FalsePositive=true
SpeakerNum=true
NetworkInterface=false
DirectXRuntime=false
Ra2Reg=true
CompatibilitySetting=true
ForegroundLockTimeout=true
DDrawDLL=true
ProcessMitigation=true
FirewallSetting=true
DefenderExclusion=true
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
Ra2InstallPathExe=RA2.EXE
YrInstallPathExe=RA2MD.EXE
VulnerableAvExes=cncnet5.dll,ares.dll,Phobos.dll,Syringe.exe,Resources/ddraw_dxwnd.dll

[Backup]
RetentionRuns=0
BackupDir=RegDatas/Backup
LogDir=RegDatas/Logs
AutoSaveLog=true
```

## Key Notes

- **`[Tasks]`** only sets first-launch defaults. Once the player changes checkboxes,
  their choices live in `MDRegUI.ini` and win. Delete `MDRegUI.ini` to re-apply
  cfg defaults.
- **`RetentionRuns`**: `0` keeps every backup batch forever; `N` keeps only the
  newest N run batches.
- **`BackupDir` / `LogDir`**: by default both kinds of data are gathered under
  one folder next to the exe: `RegDatas\Backup\` and `RegDatas\Logs\`. They can be
  relocated (relative paths are based on the exe directory; absolute paths also
  work); empty or invalid values fall back to those defaults. **Upgrade note**:
  the new version only uses the RegDatas directory; old root-level `Backup\` /
  `Logs\` are left untouched (not migrated) — handle them yourself if needed.
  Switching to a custom directory likewise does not migrate data.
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
- **`DefenderExclusion` task**: adds the game folder to Windows Defender exclusions
  to stop `gamemd.exe` / dlls being falsely flagged and quarantined. It uses the
  official PowerShell cmdlet (`Add-MpPreference -ExclusionPath`), compatible with
  Tamper Protection, and never writes the registry directly; if the cmdlet is
  unavailable or blocked by policy it only warns without affecting other tasks.
  The task is restorable: folders not previously excluded are removed on restore,
  while pre-existing (user-owned) exclusions are left untouched. The UI also has
  an "Export diagnostics" button that re-runs all read-only diagnostics into a
  shareable text report without changing the system.
- **UI language**: `auto` / `zh-Hans` / `zh-Hant` / `en` / `ru` (Russian). A manual
  choice is remembered in `MDRegUI.ini`; the UI language is also the log language.
- **Attribution keys** hide UI elements only. GPLv3 requires the LICENSE file and
  `Docs/Changes-vs-Mo3RegUI.md` to ship with any distribution regardless.
- **Custom images**: `EnableCustomImages=false` (default) uses built-in images
  exclusively (`icon.ico` doctor icon + `soviet.png` top-bar emblem). When set to
  `true`, `CustomAppIcon` replaces the window/taskbar icon and `CustomBannerImage`
  replaces the top-bar emblem; either may be left unset. Paths may be relative to
  the exe directory or absolute, in any WPF-decodable format (png/ico/jpg/bmp).
  **An empty path is skipped silently (built-in image kept, no warning); only a
  non-empty path that is missing or undecodable falls back with a log warning.**
  Restart the program for changes to take effect.
