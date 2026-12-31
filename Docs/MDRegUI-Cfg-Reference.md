# MDRegUI.cfg — 配置参考

> 语言：[**简体中文**](MDRegUI-Cfg-Reference.md) · [English](MDRegUI-Cfg-Reference.en.md)

`MDRegUI.cfg` 需放在 **MDRegUI.exe 同目录**。它是 mod 作者适配工具时唯一需要编辑的文件——**无需改动源码**。

- 格式：红色警戒 INI 方言（`[Section]` / `Key=Value`、`;` 注释、键名大小写不敏感、UTF-8 编码）。
- 若文件缺失，程序使用内置默认值（与下方模板中的值一致）。
- **未识别的键会在日志中作为告警报告**——绝不静默忽略。
- 玩家的勾选状态单独存放在 `MDRegUI.ini`（由程序维护，请勿手工编辑），因此本文件的注释与格式不会被重写。

## 生效性表

| 配置项 | 生效位置 | 静默忽略风险 |
|---|---|---|
| `[Tasks]` 下各键 | 首次启动时的勾选默认值；任务 ID 拼写错误会触发未知键告警 | 无 |
| `Language` | 启动时的界面语言（auto = 跟随系统） | 无 |
| `GameName` | 窗口标题、日志页眉、提示信息 | 无 |
| `LauncherExeName` | 游戏目录检查 + 兼容性任务 + 防火墙任务 | 无 |
| `GameExeName` / `SecondaryGameExeName` | 游戏目录检查、ProcessMitigation、防火墙 | 无 |
| `GameConfigIniName` | UserName / Resolution / Renderer / ClientVolume 的读写目标 | 无 |
| `RequireBlowfishRegistration` | Ra2Reg 任务的 Blowfish.dll 步骤 | 无 |
| `CheckNonAsciiUsername` | UserName 任务检查 | 无 |
| `FirewallRulePrefix` | 由前缀创建 / 还原的防火墙规则名 | 无 |
| `ShowSourceProject` / `ShowAuthor` / `ShowGitHubLink` | 界面署名元素的显隐（各自独立；LICENSE 与文档始终随附） | 无 |
| `MaxGameResolution` / `FallbackGameResolution` | 分辨率任务的上限与回退值 | 无（格式 `WxH`，分隔符 `x` / `X` / `×` 均可；非法值回退默认并在日志警告） |
| `ForegroundLockTimeoutMs` | ForegroundLockTimeout 目标值（毫秒） | 无 |
| `CnCDDrawDllName` / `CnCDDrawIniName` | 渲染器部署与 RemoveZoneIdentifier | 无 |
| `ClientVolumeDefault` | ClientVolume 值无效时重写为该值（0–1） | 无 |
| `Ra2InstallPathExe` / `YrInstallPathExe` | Ra2Reg 的 InstallPath 目标 | 无 |
| `VulnerableAvExes` | FalsePositive / InfectedExeCheck / DisinfectParite 文件列表（`;` 分隔，空项会被过滤；后两个任务会追加游戏主程序/启动器一并扫描） | 无 |
| `InfectedExeKnownGoodHashes` | InfectedExeCheck 已知干净哈希白名单（`文件名=SHA256`，`;` 分隔，哈希须 64 位十六进制） | 空 |
| `RetentionRuns` | 还原对话框在启动及每次执行后的批次清理 | 无 |
| 任何未知键 | — | **在日志中告警** |

## 完整模板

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

## 关键说明

- **`[Tasks]` 仅设置首次启动的默认值**。玩家一旦改动勾选，其选择会存入 `MDRegUI.ini` 并优先生效。删除 `MDRegUI.ini` 即可重新应用 cfg 默认值。
- **`RetentionRuns`**：`0` 表示永久保留所有备份批次；`N` 表示只保留最新的 N 个执行批次。
- **备份语义**：每个修改类任务在改动前，都会把涉及的原始注册表值 / 文件 / 防火墙规则是否存在快照到 `Backup\<批次>\`。还原 = 写回原始状态；原本不存在的值 / 文件在还原时会被删除。还原前会先对当前状态再次快照，因此还原操作本身也可撤销。
- **署名相关键**只控制界面元素的显隐。无论这些键如何设置，GPLv3 都要求在分发时随附 LICENSE 文件与 `Docs/Changes-vs-Mo3RegUI.md`。
- **配置校验**：未知区/键、无法识别的布尔值、越界数值（`ForegroundLockTimeoutMs <= 0`、`ClientVolumeDefault` 不在 0~1、`RetentionRuns < 0`、非法分辨率）都会在日志中告警并保留默认值，不会静默忽略。
