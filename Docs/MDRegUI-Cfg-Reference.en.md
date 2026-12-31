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
| `MaxGameResolution` / `FallbackGameResolution` | Resolution task cap & fallback | None (format `WxH`; separator `x` / `X` / `×` accepted; invalid values fall back to default with a log warning) |
| `ForegroundLockTimeoutMs` | ForegroundLockTimeout target value (ms) | None |
| `CnCDDrawDllName` / `CnCDDrawIniName` | Renderer deployment & RemoveZoneIdentifier | None |
| `ClientVolumeDefault` | ClientVolume rewrite value when invalid (0–1) | None |
| `Ra2InstallPathExe` / `YrInstallPathExe` | Ra2Reg InstallPath targets | None |
| `VulnerableAvExes` | FalsePositive / InfectedExeCheck / DisinfectParite file list (`;`-separated, empty items filtered; the latter two append the game/launcher exes to the scan) | None |
| `InfectedExeKnownGoodHashes` | InfectedExeCheck known-good hash whitelist (`name=SHA256`, `;`-separated, hash must be 64 hex chars) | Empty |
| `RetentionRuns` | Restore dialog batch cleanup on startup & after runs | None |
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

[Tasks]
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
VulnerableAvExes=cncnet5.dll;ares.dll;Phobos.dll;Syringe.exe;Resources/ddraw_dxwnd.dll
InfectedExeKnownGoodHashes=

[Backup]
RetentionRuns=0
```

## Key Notes

- **`[Tasks]`** only sets first-launch defaults. Once the player changes checkboxes,
  their choices live in `MDRegUI.ini` and win. Delete `MDRegUI.ini` to re-apply
  cfg defaults.
- **`RetentionRuns`**: `0` keeps every backup batch forever; `N` keeps only the
  newest N run batches.
- **Backup semantics**: every modifying task snapshots the original registry
  value / file / firewall-rule existence **before** changing anything, into
  `Backup\<batch>\`. Restore = write back the original state; values/files that
  did not exist before are deleted on restore. Restoring snapshots the current
  state first, so restore itself is undoable.
- **Attribution keys** hide UI elements only. GPLv3 requires the LICENSE file and
  `Docs/Changes-vs-Mo3RegUI.md` to ship with any distribution regardless.
- **Validation**: unknown sections/keys, unrecognized booleans and out-of-range
  numbers (`ForegroundLockTimeoutMs <= 0`, `ClientVolumeDefault` outside 0..1,
  `RetentionRuns < 0`, invalid resolutions) produce a warning in the log and keep
  the built-in default instead of failing silently.
