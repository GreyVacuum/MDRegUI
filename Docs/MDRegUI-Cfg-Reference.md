# MDRegUI.cfg — 配置参考

> 语言：[**简体中文**](MDRegUI-Cfg-Reference.md) · [English](MDRegUI-Cfg-Reference.en.md)

`MDRegUI.cfg` 需放在 **MDRegUI.exe 同目录**。它是 mod 作者适配工具时唯一需要编辑的文件——**无需改动源码**。

- 格式：红色警戒 INI 方言（`[Section]` / `Key=Value`、`;` 注释、键名大小写不敏感、UTF-8 编码）。
- 若文件缺失，程序回退 **exe 内嵌的只读默认配置**（编译时随 `EmbeddedResource` 打入，值与下方模板一致），并继续以内置默认值兜底；外部 cfg 永远优先，是唯一可编辑入口。
- **未识别的键会在日志中作为告警报告**——绝不静默忽略。
- 玩家的勾选状态单独存放在 `MDRegUI.ini`（由程序维护，请勿手工编辑），因此本文件的注释与格式不会被重写。

## 生效性表

| 配置项 | 生效位置 | 静默忽略风险 |
|---|---|---|
| `AppTitle` | 顶栏大标题 + 日志/诊断报告标题（覆盖内置四语 `AppNameFull`）；空=用内置 | 无 |
| `WindowTitle` | 窗口标题栏（任务栏名称）：空=同 `AppTitle`；填了与顶栏标题分开 | 无 |
| `AppSubtitle` | 顶栏副标题（覆盖内置四语 `AppSubtitle`）；空=用内置 | 无 |
| `AuthorDisplay` | 顶栏作者文字（覆盖内置四语 `AuthorDisplay`）；空=用内置 | 无 |
| `AppDisplayName` | 程序短名：日志/诊断文件名前缀；自动过滤非法字符；空=用内置 `MDRegUI` | 无 |
| `HomepageUrl` | 底部主页按钮的目标链接（仅绝对 http/https；空=内置仓库地址） | 无（非法 URL 告警并保留内置地址） |
| `HomepageLabel` | 底部主页按钮文字（空=随语言的内置文字） | 无 |
| `[Tasks]` 下各任务 ID 键 | 首次启动时的勾选默认值；任务 ID 拼写错误会触发未知键告警 | 无 |
| `EnableTaskTrimming` | 任务裁剪总开关：`false`=整体停用裁剪、恢复全部任务；默认 `true`=下方列表生效 | 无（非法值回退 true） |
| `EnabledTasks` | 任务白名单（逗号分隔）：非空时只显示名单内任务，其余隐藏且不执行；空=全部显示 | 无 |
| `DisabledTasks` | 任务黑名单（逗号分隔）：名单内任务显示但灰掉、不可勾选、执行跳过 | 无 |
| `Language` | 启动时的界面语言（auto = 跟随系统） | 无 |
| `WindowSize` | 窗口初始尺寸（`WxH`，默认 `960x640`）；下限夹到布局最小 `860x520`，上限夹到屏幕工作区 | 无（格式非法告警并保留 `960x640`） |
| `DefaultTheme` | 首次启动（`MDRegUI.ini` 尚无 `Theme` 记录）的默认主题：`Dark` / `Light`；玩家切换后以记忆为准 | 无（非法值告警并保留 `Dark`） |
| `GameName` | 窗口标题、日志页眉、提示信息 | 无 |
| `LauncherExeName` | 游戏目录检查 + 兼容性任务 + 防火墙任务 | 无 |
| `GameExeName` / `SecondaryGameExeName` | 游戏目录检查、ProcessMitigation、防火墙 | 无 |
| `GameConfigIniName` | UserName / Resolution / Renderer / ClientVolume 的读写目标 | 无 |
| `RequireBlowfishRegistration` | Ra2Reg 任务的 Blowfish.dll 步骤 | 无 |
| `CheckNonAsciiUsername` | UserName 任务检查 | 无 |
| `FirewallRulePrefix` | 由前缀创建 / 还原的防火墙规则名 | 无 |
| `ShowSourceProject` | 顶栏"源码项目：Mo3RegUI（GPLv3）"链接的显隐（点击打开上游仓库）；默认 `true` | 无 |
| `ShowAuthor` / `ShowGitHubLink` | 顶栏作者文字 / 底部 GitHub 按钮的显隐（各自独立；LICENSE 与文档始终随附） | 无 |
| `DiagReportIncludeConfig` | 导出诊断报告时末尾附「生效配置快照」（全部键的实际生效值，便于远程排障）；默认 `false`，快照含本机路径（`GameDir` 等） | 无（非法值回退 false 并告警） |
| `GameDirFromParent` | 游戏目录定位开关：`false`（默认）=exe 所在目录；`true`=按 `GameDir` 向exe 上级定位游戏本体（exe 放在游戏子文件夹时用） | 无（非法值回退 false 并告警） |
| `GameDir` | `GameDirFromParent=true` 时游戏根目录相对 exe 的路径：`..` 退一步 / `../..` 退两步 / 绝对路径；留空默认 `..`。备份/日志仍在 exe 旁，不受影响 | `..` |
| `EnableCustomImages` | 自定义图像总开关（默认 `false`=内置图） | 无（非法值回退 false 并告警） |
| `CustomAppIcon` | 替换 `icon.ico` 应用图标（仅 `EnableCustomImages=true` 时生效） | 无（路径无效/解码失败回退内置图并告警） |
| `CustomBannerImage` | 替换 `soviet.png` 顶栏徽标（仅 `EnableCustomImages=true` 时生效） | 无（路径无效/解码失败回退内置图并告警） |
| `MaxGameResolution` / `FallbackGameResolution` | 分辨率任务的上限与回退值 | 无（格式 `WxH`，分隔符 `x` / `X` / `×` 均可；非法值回退默认并在日志警告） |
| `ForegroundLockTimeoutMs` | ForegroundLockTimeout 目标值（毫秒） | 无 |
| `CnCDDrawDllName` / `CnCDDrawIniName` | 渲染器部署与 RemoveZoneIdentifier | 无 |
| `ClientVolumeDefault` | ClientVolume 值无效时重写为该值（0–1） | 无 |
| `DefaultUserName` | UserName 任务的兜底昵称（Windows 用户名不可用时写入；仅保留可打印 ASCII；空=内置 `NewPlayer`） | 空 |
| `ObsoleteFiles` | RemoveObsoleteFiles 任务要删除的过时文件清单（逗号分隔，相对游戏目录）；默认 `wsock32.dll`；显式留空=不删任何文件 | 越界/绝对路径/盘符条目告警并跳过 |
| `Ra2InstallPathExe` / `YrInstallPathExe` | Ra2Reg 的 InstallPath 目标 | 无 |
| `VulnerableAvExes` | FalsePositive / InfectedExeCheck / DisinfectParite 文件列表（**逗号**分隔，空项会被过滤；后两个任务会追加游戏主程序/启动器一并扫描；旧版分号分隔配置仍兼容——整行不含逗号时按分号拆分；`;`/`#` 是注释符勿作分隔） | 无 |
| `InfectedExeKnownGoodHashes` | InfectedExeCheck 已知干净哈希白名单（`文件名=SHA256`，`;` 分隔，哈希须 64 位十六进制） | 空 |
| `FirewallExtraExes` | FirewallSetting 额外添加防火墙例外的进程（逗号分隔，相对游戏目录）；追加在固定四项（`GameExeName` 与 `Resources/clientdx|ogl|xna.exe`）之后；空=不加 | 越界/绝对路径/盘符条目告警并跳过 |
| `RetentionRuns` | 还原对话框在启动及每次执行后的批次清理 | 无 |
| `LogRetentionRuns` | 日志自动保留：仅保留最近 N 份本工具日志（`0`=永久保留，默认）；启动与每次执行后清理 | 无 |
| `BackupDir` | 备份批次根目录（相对 exe 目录或绝对路径；空/非法回退 `RegDatas/Backup`） | `RegDatas/Backup` |
| `LogDir` | 日志目录（相对 exe 目录或绝对路径；空/非法回退 `RegDatas/Logs`） | `RegDatas/Logs` |
| `AutoBackup` | 执行任务前是否自动备份原始状态（注册表/文件）供还原；界面底部复选框可切换并优先生效。⚠ 关闭后修改不可撤销 | `true` |
| `AutoSaveLog` | 每次执行任务后是否自动保存日志到 `LogDir`；界面底部复选框可切换并优先生效 | `true` |
| 任何未知键 | — | **在日志中告警** |

## 完整模板

```ini
[Meta]
ConfigVersion=1

; 品牌定制（mod 用）：留空 = 内置四语；填了 = 固定覆盖、不随语言切换
[Brand]
; AppTitle=红警MD — 定制版
; WindowTitle=红警MD 定制版（任务栏）
; AppSubtitle=基于原版制作 · 仅供学习
; AuthorDisplay=作者：YourName
; AppDisplayName=MyMod
; HomepageUrl=https://example.com/my-mod-page
; HomepageLabel=使用教程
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
; 游戏目录定位（exe 放进游戏子文件夹时开启，向上找游戏本体）
GameDirFromParent=false
GameDir=..
; 自定义图像（默认关闭 = 使用内置 icon.ico 医生图标 / soviet.png 苏联徽标）
EnableCustomImages=false
; CustomAppIcon=MyImages\my-doctor.ico
; CustomBannerImage=MyImages\my-banner.png

[Tasks]
; 任务清单裁剪（可选）：留空 = 默认全部显示、无禁用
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
DefenderExclusion=false       ; 默认关闭：排除后不再实时扫描游戏目录，感染型病毒会寄生 exe，请确认来源可信后再开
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

## 关键说明

- **`[Tasks]` 仅设置首次启动的默认值**。玩家一旦改动勾选，其选择会存入 `MDRegUI.ini` 并优先生效。删除 `MDRegUI.ini` 即可重新应用 cfg 默认值。
- **`EnableTaskTrimming` / `EnabledTasks` / `DisabledTasks`（任务清单裁剪）**：供分发者按需要定制玩家看到的任务。
  - `EnableTaskTrimming` 是**总开关**，默认 `true`（裁剪列表生效）。设为 `false` 时，`EnabledTasks` / `DisabledTasks` 全部被忽略、恢复显示所有任务且不禁用任何项——方便临时关闭裁剪而不必删掉列表配置。非法值回退 `true`。
  - `EnabledTasks` 是**白名单**：一旦非空，只有名单内的任务会出现在界面；其余任务**完全隐藏**，既看不到也不会执行。留空（默认）= 显示全部。
  - `DisabledTasks` 是**黑名单**：名单内任务仍显示，但复选框灰掉、无法勾选，执行与静默模式都会跳过它，旁边标注"已禁用"。
  - 两者可同时配置：先用白名单决定"显示哪些"，再用黑名单决定"其中哪些禁用"。均为逗号分隔的任务 ID，支持前后空格、大小写不敏感、自动去重；写了清单里不存在的 ID 会在日志告警，方便发现拼写错误。
  - **注意**：这两项控制的是"任务是否存在/可用"，优先级高于 `[Tasks]` 下各任务的勾选默认值与 `MDRegUI.ini` 记忆——被隐藏或禁用的任务，无论默认值或记忆如何都不会执行。
- **`RetentionRuns`**：`0` 表示永久保留所有备份批次；`N` 表示只保留最新的 N 个执行批次。
- **`BackupDir` / `LogDir`**：默认把备份与日志统一收进 exe 目录下的 `RegDatas\Backup\` 与 `RegDatas\Logs\`（一个 RegDatas 文件夹管两类数据）。可改为其它目录（相对路径基于 exe 目录，也可用绝对路径），留空/非法回退默认。**升级注意**：新版本只使用新的 RegDatas 目录，不会迁移根目录旧的 `Backup\` / `Logs\`（旧目录原样保留，可自行处理）；切换自定义目录时同样不迁移数据。
- **`AutoBackup`**：`true`（默认）表示执行修改类任务前自动快照原始状态供还原；改为 `false` 则修改照常执行但**不备份、事后无法撤销**。主窗口底部有"修改前自动备份"复选框可随时切换（悬停有风险提示），手选结果记入 `MDRegUI.ini` 并**优先于**此默认值。若本次关闭且执行了修改类任务，日志会留一条不可撤销警告。注意：还原操作自带的撤销快照**不受此开关影响**（那是安全网，始终启用）。
- **`AutoSaveLog`**：`true`（默认）表示每次执行后自动把日志写入 `LogDir`；改为 `false` 则不自动落盘。主窗口底部有"执行后自动保存日志"复选框可随时切换，手选结果记入 `MDRegUI.ini` 并**优先于**此默认值。关闭自动保存不影响"保存日志"按钮的手动导出。
- **备份语义**：每个修改类任务在改动前，都会把涉及的原始注册表值 / 文件 / 防火墙规则 / Defender 排除项是否存在快照到 `Backup\<批次>\`。还原 = 写回原始状态；原本不存在的值 / 文件 / 排除项在还原时会被删除。还原前会先对当前状态再次快照，因此还原操作本身也可撤销。
- **备份预检**：还原对话框打开时会校验每个文件项的 `.bak` 副本是否仍存在（注册表/防火墙/Defender 项的原值存在清单里，不依赖独立副本）。若副本被清理或丢失，该项在列表中标记"备份副本已丢失 → 无法还原"并禁止勾选，避免点击还原后才报失败。
- **`DefenderExclusion` 任务**（**默认关闭**）：把游戏目录加入 Windows Defender 排除项，防止 `gamemd.exe` / dll 被误报隔离。走官方 PowerShell cmdlet（`Add-MpPreference -ExclusionPath`），兼容 Defender 篡改防护，不直接写注册表；若 cmdlet 不可用或被策略拦截，只告警不影响其它任务。该任务可还原：原本不在排除列表的目录在还原时会被移除；原本已存在的（玩家自己的设置）保持不变。
  - **⚠ 风险提示**：排除后 Defender 不再**实时扫描**该目录（整棵目录树，含子文件夹）。感染型病毒（`Virus/Sality.*`、`Virus/Jadtre.*` 等）会寄生在 `.exe` 里、多态变形躲特征码，被排除的目录正是它们喜欢的传播环境。因此本任务默认不勾选，仅当你对游戏来源确信时显式设 `true` 或在界面勾选；拿不准请先做一次**完全扫描**（排除不影响按需/计划扫描，第三方杀软也不受影响）。界面另有"导出诊断报告"按钮，重跑全部只读诊断并生成可分享文本，不修改系统。
- **界面语言**：支持 `auto` / `zh-Hans` / `zh-Hant` / `en` / `ru`（俄语），手动选择记入 `MDRegUI.ini`，界面语言即日志语言。
- **`[Brand]` 品牌定制（mod 级）**：把界面显示的"名字"做成可配置，做定制版无需改源码。
  - `AppTitle` 覆盖**顶栏大标题 + 日志/诊断报告标题**；`WindowTitle` 单独覆盖**窗口标题栏（任务栏名称）**，留空则与 `AppTitle` 相同——两者可以不一样；`AppSubtitle` 覆盖顶栏副标题；`AuthorDisplay` 覆盖顶栏作者文字；`AppDisplayName` 是程序短名，用作日志/诊断文件名前缀（如 `MyMod-20251217-120000.md`），会自动过滤 Windows 文件名非法字符与空格。
  - **留空 = 用内置四语文字**（默认行为完全不变，切语言照常翻译）；**填非空值 = 固定覆盖，且不随界面语言切换**——因为这是 mod 作者定的品牌，不该随玩家语言变。
  - 文件名前缀改动后，"清理备份"对话框会同时识别新前缀和内置 `MDRegUI` 前缀的日志，旧日志仍能清理；玩家自放的无关文件不会被碰。
  - 注意：`GameName` 是**游戏名**（用于游戏目录检查/提示），与应用品牌无关，两者互不影响。
- **署名相关键**只控制界面元素的显隐：`ShowSourceProject` 控制顶栏"源码项目"链接（点击打开上游 Mo3RegUI 仓库），`ShowAuthor` 控制作者文字，`ShowGitHubLink` 控制底部 GitHub 按钮。三者在界面上同时用一个即隐藏一个，互不影响。无论这些键如何设置，GPLv3 都要求在分发时随附 LICENSE 文件与 `Docs/Changes-vs-Mo3RegUI.md`。
- **`HomepageUrl` / `HomepageLabel`（分发者链接）**：底部「GitHub 主页」按钮默认指向本项目仓库。分发整合包时可用 `HomepageUrl` 改指自己的发布帖 / 教程页（只接受绝对 `http`/`https`，其它协议告警并保留内置地址），用 `HomepageLabel` 改按钮文字（留空=随语言的内置「GitHub 主页」）。顶栏「源码项目」链接固定指向 Mo3RegUI 上游仓库，不提供改写（GPL 归属）。
- **`DefaultTheme`**：仅决定**首次启动 / 尚无主题记忆时**的主题（`Dark` 默认 / `Light`）。玩家点过主题按钮后结果写入 `MDRegUI.ini`，之后始终以玩家选择为准；想重新应用默认值删除 `MDRegUI.ini` 即可。
- **`DefaultUserName`**：UserName 任务在 Windows 用户名不可用（如纯中文名被 ASCII 过滤为空）时写入的兜底昵称，只保留可打印 ASCII；留空沿用上游 `NewPlayer`。已有 `MultiPlayer/Handle` 的客户端不会被覆盖。
- **`LogRetentionRuns`**：`0`（默认）= 永久保留全部日志；`N` = 仅保留最近 N 份（启动时与每次执行后清理，只按命名白名单处理 `LogDir` 直系子级中本工具生成的日志，不碰其它文件）。
- **`WindowSize`**：窗口初始尺寸（`宽x高`，分隔符 `x`/`X`/`×` 均可）。默认 `960x640`；小于布局最小尺寸（`860x520`）时按最小尺寸显示，大于屏幕工作区时自动夹到工作区（不会把窗口开到屏幕外）。仅影响初始尺寸，不记忆玩家调整后的窗口大小。
- **诊断报告附带的配置警告**：cfg 加载期的告警（未知区/键、非法布尔值、越界数值与路径清单中被跳过的条目）会以「配置加载警告」一节附在诊断报告头部（**始终附带**，不需要开启 `DiagReportIncludeConfig`）——这些告警此前只显示在主界面日志，玩家发报告时容易丢失。告警文本只含键名与错误值，不含本机路径。
- **诊断报告附带的配置指纹**：导出诊断报告会在头部追加构建变体（`standard` / `embedded` / `embedded-only`）、配置来源（`external` / `embedded` / `built-in`）与配置文本 SHA256，便于作者远程判断用户究竟跑的是哪一版 exe、配置是否被改过（不含敏感内容）。
- **`DiagReportIncludeConfig`**：设为 `true` 后，导出的诊断报告末尾追加一节「生效配置快照」——按 cfg 分区列出全部键的**实际生效值**（解析后的强类型值，不贴 cfg 原文/注释；含任务裁剪结果与各任务默认勾选状态）。用途：玩家发来报告即可核对到底跑的是哪套配置（例如内嵌默认还是外部 cfg 改过哪几项）。默认 `false`，因为快照含本机路径（`GameDir` / `BackupDir` 等），分发者开启后应提示玩家分享前自行确认。
- **`ObsoleteFiles`**：`RemoveObsoleteFiles` 任务的删除清单（相对游戏目录，逗号分隔）。默认 `wsock32.dll`（上游行为）；mod 有其它遗留旧文件（如旧版客户端残留）可在此追加；显式留空 = 清单为空、任务不删除任何文件。仅接受游戏目录内的相对路径：绝对路径、盘符、含 `..` 越界的条目在解析时告警并跳过，执行时还会再按解析后的真实路径做一次目录包含校验（纵深防御），绝不会删到游戏目录之外。
- **`FirewallExtraExes`**：`FirewallSetting` 任务的**追加**清单（相对游戏目录，逗号分隔）。固定四项（`GameExeName`、`Resources/clientdx.exe`、`Resources/clientogl.exe`、`Resources/clientxna.exe`）始终保留；自定义客户端或启动器文件名不在其中时在此添加（与既有项重复的条目自动跳过）。生成的规则仍按 `FirewallRulePrefix` 命名并逐条快照，可正常还原。
- **自定义图像**：`EnableCustomImages=false`（默认）时界面完全使用内置图（`icon.ico` 医生图标 + `soviet.png` 顶栏苏联徽标）。设为 `true` 后，`CustomAppIcon` 替换窗口/任务栏图标、`CustomBannerImage` 替换顶栏徽标；两者可只填其一。路径支持相对 exe 目录与绝对路径，格式为 WPF 可解码的 png/ico/jpg/bmp 等；**留空＝跳过该项（保留内置图，不告警）；仅当路径非空但文件不存在或解码失败时，才回退内置图并在执行日志告警**，不会导致启动失败。窗口图标建议使用 `.ico`（含多尺寸显示最佳），顶栏徽标建议约 1:1 宽高比。修改后需重启程序生效。
- **配置校验**：未知区/键、无法识别的布尔值、越界数值（`ForegroundLockTimeoutMs <= 0`、`ClientVolumeDefault` 不在 0~1、`RetentionRuns` / `LogRetentionRuns` < 0、`DefaultTheme` 非 Dark/Light、`HomepageUrl` 非 http/https、非法分辨率）都会在日志中告警并保留默认值，不会静默忽略；`ObsoleteFiles` / `FirewallExtraExes` 中的越界或非法路径条目逐条告警并跳过。
