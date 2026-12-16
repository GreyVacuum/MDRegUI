# MDRegUI — 相对 Mo3RegUI 的修改（GPLv3 修改披露）

> 语言：[**简体中文**](Changes-vs-Mo3RegUI.md) · [English](Changes-vs-Mo3RegUI.en.md)

本项目 **MDRegUI** 是 [SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI)（版权所有 (C) SadPencil）的派生作品，遵循 **GNU 通用公共许可证第 3 版（GNU GPLv3）**。本文档按 GPLv3 第 5(a) 条与第 7 条的要求披露全部修改。

- **上游项目**：https://github.com/SadPencil/Mo3RegUI
- **本项目**：MDRegUI（由 **GreyVacuum** 修改）
- **许可证**：GNU GPLv3（见 [`LICENSE`](../LICENSE)）。本修改版本的源码在同一许可证下提供。

## MDRegUI 是什么

一个可配置、对玩家友好的《红色警戒 2：尤里的复仇》mod 注册 / 环境修复工具（"MD" 系列）。所有 "Mo"（心灵终结）专属行为都被泛化为 "MD"，并移入外部配置文件，使 mod 作者**无需改动源码**即可适配工具。

## 修改清单

| # | 方面 | 上游（Mo3RegUI） | MDRegUI（本项目） |
|---|------|------------------|-------------------|
| 1 | 命名与品牌 | 硬编码 Mo3RegUI、Mental Omega 相关字样 | 更名为 MDRegUI；所有 "Mo" 字样 → "MD"；窗口标题 `MDRegUI — MD 注册机` |
| 2 | 任务选择 | 22 个任务全部硬编码且总是执行 | **运行时任务目录 + 界面勾选框**；默认值来自 `MDRegUI.cfg [Tasks]`，玩家选择记忆在 `MDRegUI.ini [UiState]` |
| 3 | 备份与还原 | **无**——无法撤销改动 | 对每个涉及的注册表值 / 文件 / 防火墙规则在改动前**自动快照**；**可选择、逐项还原**的对话框（按批次分组、"已一致"项置灰、还原前先快照使还原本身可撤销） |
| 4 | 配置 | 常量编译在代码中（`MvvmContract/Constants.cs`） | 外部 `MDRegUI.cfg`（INI 方言）：exe 名、客户端 INI 名、任务默认值、任务参数（分辨率上限、超时、文件列表）、备份保留策略 |
| 5 | 配置校验 | 无 | `MDRegUI.cfg` 中的未知键在日志中作为告警报告（绝不静默忽略） |
| 6 | 本地化 | resx + Designer + 卫星程序集 | 内嵌纯文本字符串表（en / zh-Hans / zh-Hant），零 Designer 文件；界面内语言切换器；界面语言 = 日志语言 |
| 7 | 主题 | 单一固定深色样式 | 深色 / 浅色主题切换（☾/☀），记忆在 `MDRegUI.ini` |
| 8 | 静默模式 | 无 | `/silent` 命令行开关：按 cfg 默认值执行任务、自动备份、自动写日志、无界面——供整合包安装脚本使用 |
| 9 | 日志 | 仅手动保存（当前 + 英文） | 每次执行后自动保存到 `Logs\`，并可按当前界面语言手动保存 |
| 10 | 备份保留策略 | 无 | `[Backup] RetentionRuns` 只保留最新的 N 个批次 |
| 11 | 健壮性 | 基础 | 单实例互斥锁、未处理异常的崩溃转储写入 `Logs\` |
| 12 | 界面布局 | 类似的两栏布局 | 重新设计：顶栏含徽标/主题/语言/作者，任务列表分组并带修改标记，日志栏，备份摘要栏，逐项模拟的按钮栏 |
| 13 | 署名显隐 | 始终显示 | `ShowSourceProject` / `ShowAuthor` / `ShowGitHubLink` 配置键（各自独立，默认显示）。**无论如何设置，LICENSE 与本披露文档始终随附** |
| 14 | 作者署名 | 仅 SadPencil | `SadPencil / GreyVacuum` |
| 15 | 图标资源 | — | 沿用自上游（`Icons/icon.ico`、`soviet.png`、`github-mark.png`、`log.png`） |

## 保留自上游的内容（逻辑未变）

任务级逻辑是**忠实移植，而非重新发明**。尤其：

- 分辨率判定：通过 `GetSystemMetrics(SM_CXSCREEN/SM_CYSCREEN)` 获取桌面分辨率，按上限（默认 1920x1200）封顶，回退 1920x1080，写入 `[Video] ScreenWidth/ScreenHeight`——与上游 `ResolutionTask` 一致。
- 注册表键路径、KnownDLLs 排除项、强制 ASLR 的缓解命令、防火墙哈希规则命名、`AppCompatFlags` 兼容性位、前台锁定超时值的语义——全部保留。
- 并行任务执行模型（`TaskManager` + `BackgroundWorker`，每线程 InvariantCulture）——保留。

## 相对上游新增的文件

- `MDRegUI.cfg` — 外部配置模板（随 exe 分发）
- `Config/AppConfig.cs`、`Config/UiState.cs` — 配置加载 + 校验 + 界面状态
- `Backup/BackupStore.cs`、`Backup/RestoreService.cs` — 快照与还原引擎
- `Localization/Strings.cs` — 内嵌字符串表（en / zh-Hans / zh-Hant）
- `Localization/ThemeManager.cs`、`Themes/Dark.xaml`、`Themes/Light.xaml`
- `View/RestoreDialog.xaml(.cs)`、`View/ConfirmDialog.xaml(.cs)`
- `Docs/MDRegUI-Cfg-Reference.md`、`Docs/Changes-vs-Mo3RegUI.md`

## v1.0.0 测试版审查修复（2026-12-15）

历轮全量代码审查后修复的问题，均在本次测试版中落地：

| # | 问题 | 修复 |
|---|------|------|
| 1 | 任务清单标题显示字面量「任务清单（{0} 项）」 | 改用格式化调用，正确显示任务数（如「任务清单（22 项）」） |
| 2 | 任务清单无全选总开关 | 新增**全局三态全选** + **每个分组各自三态全选**（勾选=全选、取消=全不选、灰态=部分选中） |
| 3 | 界面彩色 emoji（💾🌙💥🟢🟠🔵）在 WPF/.NET 4.0 下显示为方框 | 全部移除或替换为基本平面符号（主题按钮 ☾/☀、日志 ‼），保证跨系统正常显示 |
| 4 | 还原对话框"执行还原"按钮出现「{0}」与重复计数 | 改用格式化调用，正确显示「执行还原（N 项）」 |
| 5 | 执行确认黄条出现 `Backup\Backup\` 路径重复，且语义写成了"已快照" | 新增确认专用文案，改为"执行前将备份…到 Backup\ 目录" |
| 6 | GitHub 主页按钮跳转到上游 Mo3RegUI 仓库 | 改到本项目仓库 `GreyVacuum/MDRegUI` |
| 7 | 还原清单里注册机写入的 5 个值都显示成"游戏序列号" | 按值名分别显示产品名 / 安装路径 / SKU / 版本 / 序列号 |
| 8 | 强制 ASLR 检测失败时日志打印「无法识别的布尔值 False」 | 改为打印实际输出内容 |
| 9 | 繁体中文"分組可折疊"误写为简体"分组" | 更正 |
| 10 | 并行任务同时写备份清单可能丢行 / 文件索引冲突 | 备份清单写入加锁互斥 |
| 11 | 命令输出超过管道缓冲区时可能死锁 | 改为异步读取输出后再等待进程退出 |

第二轮 5 轮制严格复审追加修复：

| # | 问题 | 修复 |
|---|------|------|
| 12 | 「执行」按钮同时绑定了 Command 与 Click，两条路径都会触发执行；按 WPF 事件顺序，Command 会先于确认弹窗运行，可能在用户确认前就修改注册表 / 文件 / 防火墙 | 移除重复的 Command 绑定，仅保留带确认逻辑的 Click 入口；补 `IsEnabled` 在执行中禁用按钮，并在 `Run()` 加防重入保护 |
| 13 | 备份清单序列化时未转义反斜杠：游戏装在含 `\name`、`\new`、`\net` 的目录（如 `C:\Games\name`）时，路径会被还原解析器误判为换行而损坏；UNC 路径 `\\server` 会被折叠 | 序列化时先转义反斜杠自身，与解析器规则严格配对；经往返测试验证所有路径正确还原 |
| 14 | README 顶部只有上游仓库链接，缺少指向本项目仓库主页的显式链接 | 中英 README 顶部新增「项目主页：https://github.com/GreyVacuum/MDRegUI」 |

第三轮对照上游源码复审追加修复：

| # | 问题 | 修复 |
|---|------|------|
| 15 | 分辨率判定方向写反：本地为 `host.Fits(max)`，上游实为 `max.Fits(host)`。这会导致桌面 1920×1080 被错误回退、而 2560×1440/4K 超上限分辨率被写进游戏配置 | 改回与上游一致的 `maxResolution.Fits(hostResolution)`；经上游源码交叉验证 + 5 组分辨率场景模拟确认行为正确 |

### 第 7–10 轮：对照上游源码全量复审（2026-12-15）

将本地合并后的 3 个任务文件与上游 22 个独立任务源码逐一交叉核对。任务清单 22 项全部齐全、关键常量（QRes SHA256、SKU 8448/10496、Version 65542/65537、序列号 22 位、ForegroundLockTimeout、.NET 4.8 阈值、wsock32.dll）逐一相等，逻辑忠实移植。发现并修复 2 项：

| # | 问题 | 修复 |
|---|------|------|
| 16 | `TaskManager.DoWork` 用 `try/catch` 吞掉任务异常并报「执行失败」，但异常未抛给 BackgroundWorker，`e.Error` 仍为 null → `RunWorkerCompleted` 又报「执行完成」。失败时日志出现两条矛盾信息，误导使用者 | 移除 `DoWork` 的 `try/catch`，让异常冒泡到 `e.Error`，由 `RunWorkerCompleted` 统一只报一条失败消息（与上游 RELEASE 行为一致） |
| 17 | 分辨率上限/回退值外置到 cfg 后，`ScreenResolution(string)` 仍用 `int.Parse`；玩家手改成 `1920X1200`、`1920x`、空值等非法格式会抛异常，导致 Resolution 任务崩溃 | 新增 `ScreenResolution.TryParse`（兼容 x/X/× 分隔符、`TryParse` 校验、拒绝非正值）；配置层解析非法值时保留默认并记警告，不再崩溃 |

### 还原对话框专项审查（2026-12-16）

对「还原备份」对话框做布局与功能专项审核，发现并修复 4 项：

| # | 问题 | 修复 |
|---|------|------|
| 18 | 还原后会新生成"撤销快照"批次，其任务名取自 `Task_` + `TaskId("Restore")`，字符串表无 `Task_Restore` 键 → 各语言均显示字面量 `Task_Restore` | 三语各补 `Task_Restore` 键（还原前状态 / 撤销快照），沿用既有 `Strings.T("Task_"+id)` 约定 |
| 19 | 批次头全选框 `AllChecked` 的 getter 检查全部项（含"已一致·不可还原"项），setter 只改可还原项 → 不可还原项恒 false 使 getter 恒 false，点选后被 WPF 弹回 | getter 改为只统计可还原项（`restorable.Count>0 && All(Selected)`），并避免空批次误勾选；不触碰执行时的 `Selected && CanRestore` 安全底线 |
| 20 | 「全选」按钮把所有项设为选中，包括"已一致·无需还原"项，使其显示灰色勾选造成误解（虽执行时会二次过滤不会误还原） | `BtnSelectAll_Click` 增加 `CanRestore` 过滤，只勾选可还原项 |
| 21 | 批次头显示裸时间戳（`Header=BatchName`），字符串表已定义三语 `RestoreBatchHeader`（"运行 {0} — 共 {1} 项修改"）却从未使用 | 保留 `Header` 作分组 key（不破坏分组匹配），新增 `DisplayHeader` 用 `RestoreBatchHeader` 格式化显示，XAML 绑定改指 `DisplayHeader` |

### 十维并行深度复审（2026-12-16）

以 5 组并行审查覆盖 10 个维度（本地化/主题、配置/INI/分辨率、备份/还原、任务框架/注册表、文件/诊断/启动流程），全部仅只读审查后交叉验证，共确认并修复 10 项此前未发现的问题：

| # | 问题 | 修复 |
|---|------|------|
| 22 | **配置系统整体失效**：`MDRegUI.cfg` 的 `[Tasks]` 22 行均写行尾内联注释（`false   ; 说明`），但 `IniDocument.Parse` 只认行首 `;`/`#`，不剥离行尾注释 → `NetworkInterface=false`、`DirectXRuntime=false` 被解析成带注释的字符串，`bool.TryParse` 失败后静默回退 `true`；因其余 20 项默认即 `true` 而长期被掩盖 | `AppConfig.Apply` 新增 `StripInlineComment`：仅当 `;`/`#` 前为空白字符时剥离行尾注释，避免误伤 `VulnerableAvExes=cncnet5.dll;ares.dll` 这类无空白分号分隔列表；经往返验证 false/true/列表/分辨率各类值均正确 |
| 23 | bool/int/double 非法值静默回退，与分辨率项「非法值告警」承诺不一致 | `ParseBool/ParseInt/ParseDouble` 解析失败改抛 `FormatException`，由 `Apply` 既有 catch 统一记录警告并保留默认值 |
| 24 | 静默模式零勾选永久挂起：`RunSilent` 仅靠 `IsRunning` 变化触发 `Shutdown`，若 cfg 全关则 `Run()` 第191行提前返回、不发信号 → 进程挂起且不落盘日志 | `RunSilent` 统计是否有勾选任务，零勾选时直接 `Shutdown()` 收尾退出，保证静默安装脚本不卡死 |
| 25 | 日志导出标题显示字面量 `AppTitle`：`BuildLogMarkdown` 用 `Strings.T("AppTitle")`，三语表无此键 | 改用已有属性 `this.AppTitle`（取 `AppNameFull`），无需新增键 |
| 26 | 自动落盘日志缺「执行完成」摘要：`AutoSaveLog()` 早于 `CompleteMsg` 入列 | 调整顺序：先追加完成摘要消息，再 `AutoSaveLog()` |
| 27 | 确认弹窗文案语义失真：`ConfirmIntro` 的 `{0}`=勾选总数、`{1}`=修改类数，但两参数恒等（`registryCount+fileCount ≡ count`），用户看不出多少只读项被跳过 | `ConfirmDialog.Show` 增加 `totalChecked` 参数，传 `GetCheckedCount()`；`{0}`/`{1}` 各传其真实语义 |
| 28 | 防火墙规则还原在中文 Windows 失效：`RuleExists`/`FirewallRuleExists` 依赖英文文本 `"No rules match"`，而 `chcp 65001` 只切代码页不改 netsh 显示语言 → 中文系统误判"规则存在"，工具新增的防火墙例外无法通过还原删除 | 改为按规则名回显判定（`stdout` 含 ASCII 规则名即存在），与语言无关；两处同步修改 |
| 29 | `ProcessMitigation` 修改系统 ASLR 设置却无备份快照，违反「修改类任务执行前自动备份」承诺，改动不可还原 | 执行 `Set-ProcessMitigation` 前对 IFEO 注册表值 `MitigationOptions` 快照；三语补 `Backup_Desc_ProcessMitigation` 描述键 |
| 30 | REG_EXPAND_SZ 还原退化为 REG_SZ：`SetRegistryValue` 的 default 分支把 `ExpandString` 等类型写成 String，`%SystemRoot%` 等环境变量不再展开 | 增加 `case "ExpandString"` 用 `RegistryValueKind.ExpandString` 忠实还原 |
| 31 | `MessageItemViewModel.Level` setter 通知不存在的属性 `LevelBrushKey`（死代码，无任何 XAML 绑定） | 移除无效通知；`Level` 本身已被 `SetProperty` 通知，颜色绑定正常刷新 |

验证：三语键 149×3 完全对齐；9 个改动文件全部通过 Roslyn（C# 7.3）语法解析；cfg 解析修复经 false/true/列表/分辨率多组输入回归验证。改动均已在本地落地，**尚未提交/编译/发行**。

### 第二轮复审：修复回归 + 未覆盖区域（2026-12-16）

以 4 组并行审查覆盖「上轮修复回归 / UI 资源层 / 构建部署层 / 任务逐行对照」，并对每条发现逐一人工复核，确认并修复 6 项、明确 2 项为误报或已知限制：

| # | 问题 | 处理 |
|---|------|------|
| 32 | `StripInlineComment` 会把列表值中的 `a.dll ; b.dll`（分号前有空格）误当行尾注释截断，导致杀软误检清单漏项 | `VulnerableAvExes` 改用原始 `value` 解析，不经过注释剥离 |
| 33 | REG_EXPAND_SZ 备份时 `GetValue` 默认展开环境变量，快照丢失 `%SystemRoot%` 字面量；一致性判定同样展开造成误判 | 备份与一致性判定均改用 `RegistryValueOptions.DoNotExpandEnvironmentNames`，使还原的 ExpandString 类型真正忠实 |
| 34 | `push-to-github.bat` 使用 `git push -f` 强制覆盖远端历史，且每次先删后建 origin，本地分叉时静默丢失远端提交；项目无 `.gitignore`，`git add -A` 会提交 bin/obj 产物 | 去掉 `-f` 改为普通推送；remote 改幂等设置；新增 `.gitignore` 忽略构建产物与运行期文件 |
| 35 | 英文披露文档 `Changes-vs-Mo3RegUI.en.md` 缺失第 22–31 项（GPLv3 修改披露不完整） | 补齐英文版第 22–31 项，中英披露一致 |
| 36 | 防火墙规则还原不纳入撤销快照（清单仅存规则名+存在性，hash 无法反推 program/direction，删除后无法从清单重建） | 未强行补无效快照（会产生无法生效的死记录），改为在类注释中如实说明此限制，恢复方式＝重跑防火墙任务 |
| 37 | 主题切换后既有日志行颜色不刷新（转换器在 Convert 时取色，Binding 不随 DynamicResource 重新求值） | 记录为已知的纯视觉限制，不改动（改动转换器架构风险大于收益） |

复核后确认为**误报、不改动**的 2 项：
- 防火墙规则存在性判定由「英文 No rules match」改为「规则名回显」——经查证 netsh 的 exitCode（存在=0/不存在≠0）与规则名回显均为语言无关信号，不存在代理担忧的「错误提示回显规则名」误判，当前双信号判定稳健。
- `TaskDefaults[key]=ParseBool(v,true)` 抛异常时不写键，但 `GetTaskDefault` 缺键恰好返回 `true`，与 fallback 等价；其余字段初始值也等于各自 fallback，行为安全。

验证：改动文件语法平衡、三语键仍 149×3 对齐；`push-to-github.bat` 与 `.gitignore` 变更不影响编译。**尚未提交/编译/发行**。

## 新增功能：cfg 自定义图像（2026-12-16）

相对上游 Mo3RegUI / 本工具此前版本，新增可由配置驱动的自定义图像能力（默认关闭，行为与旧版一致）：

- `[General] EnableCustomImages=false`（默认）：完全使用内置图——`icon.ico`（医生应用图标）与 `soviet.png`（顶栏苏联徽标）。
- 设为 `true` 后：`CustomAppIcon` 替换窗口 / 任务栏应用图标；`CustomBannerImage` 替换顶栏徽标。两项可只填其一。
- 路径可为相对 exe 目录或绝对路径，支持 WPF 可解码的 png / ico / jpg / bmp 等格式。
- 留空＝跳过该项（保留内置图，不告警）；仅当路径非空但文件不存在或解码失败时**回退内置图并在执行日志告警**，不会导致启动失败（`BitmapCacheOption.OnLoad` 加载后立即释放文件句柄）。
- 改动文件：`AppConfig.cs`（字段/解析/已知键）、`MDRegUI.cfg`、`MainWindow.xaml`（徽标加 `x:Name`）、`MainWindow.xaml.cs`（`ApplyCustomImages`）、配置参考与 README。

## v1.0.3 新增功能（2026-12-16）

- **Defender 排除项任务**（`DefenderExclusion`）：一键把游戏目录加入 Windows Defender 排除项，防止 `gamemd.exe` / dll 被误报隔离。走官方 PowerShell cmdlet（`Add-MpPreference -ExclusionPath`），兼容 Defender 篡改防护，不直接写注册表；cmdlet 不可用或被策略拦截时只告警、不影响其它任务。作为修改类任务纳入自动备份与还原：原本不在排除列表的目录在还原时被移除，玩家已有的排除项保持不变。为此新增 `BackupKind.DefenderExclusion` 类型与 `Infrastructure/DefenderExclusions.cs` 封装。
- **诊断报告导出**：主窗口新增"导出诊断报告"按钮，同步重跑全部**只读**诊断（排除会改注册表的 PathCheck），汇总为可分享的 Markdown 报告；不修改系统，方便玩家求助。诊断消息收集在独立列表，不污染执行日志。
- **俄语本地化**：参考上游 Mo3RegUI 的 `ru-RU` 文案补齐第四语言，`Strings.cs` 新增 `Ru` 字典（四语各 158 键完全对齐、占位符零偏差），语言下拉框加入 Русский，系统 `ru` 文化自动映射，语言选择可持久化。
- 顺带修复：新文件加入 csproj 显式编译列表（老式项目无通配符）；`ConsoleCommandManager` 改用 `using` 释放进程并在 `WaitForExit()` 后追加一次带超时等待排空异步输出；还原一致性判定在 Defender 查询失败时不再误判为"已一致"。
- 版本统一：界面副标题与程序集版本更新为 v1.0.3。

验证：四语字典 158×4 键一致、占位符零偏差；27 个源文件 C# 7.3 语法解析零错误；csproj 编译项与磁盘文件一一对应；XAML `x:Name` 与后台引用匹配。

## v1.0.4 新增功能（2026-12-16）

- **任务悬停描述**：兑现此前"悬停查看做什么·改哪里·可否还原"的承诺——原先任务项 ToolTip 绑定的是任务名本身（等于重复显示名字）。现为全部 23 个任务编写结构化描述（`TaskDesc_<Id>`，三段式：做什么 / 改哪里 / 可否还原），`TaskCheckItem.Description` 读取该键，主窗口任务项 ToolTip 改为 `Description` 并延长显示时长；语言切换时随 `RefreshDisplay` 一起刷新。四语字典各新增 23 键（181 键全对齐、占位符零偏差）。
- 顺带修正文案：繁体描述标签统一为繁体；DDrawDLL 描述写明实际注册表父键；RemoveZoneIdentifier 还原说明消除歧义。

验证：四语字典 181×4 键一致、27 个源文件 C# 7.3 语法零错误。

## v1.0.5 人因维护（2026-12-16）

本轮从"真实使用者"角度审查，聚焦执行稳定性、数据安全与易理解性。内部健壮性修复为主，界面布局无结构变化。

- **执行更稳**：外部命令（netsh / powershell）新增 30 秒超时并终止进程树，策略拦截或杀软扫描时不再永久卡住；进程缓解任务补 `-NoProfile -ExecutionPolicy Bypass`，不再静默失败却显示成功；QRes 只读校验改用只读+共享方式打开文件，游戏运行中也能检查。
- **数据安全**：注册表快照读取失败不再误记为"原本不存在"，还原时跳过并告警，杜绝误删玩家原有值（新增 READ_ERROR 语义）；文件快照移入共享锁内，避免并发复制到"半成品"；"已还原 N 项"仅统计成功项，失败项写入 `Logs\MDRegUI-RestoreFailed-*.md` 并在弹窗明确提示；还原项英文 EXISTS / 读取失败改为四语本地化文案。
- **看得更懂**：配置警告日志顶部正确显示"配置检查（N 条警告）"；中文 ini 按 BOM → 严格 UTF-8 → 系统 ANSI(GBK) 顺序探测编码并用原编码写回，不再乱码；易误报列表项（VulnerableAvExes）尾部注释不再被当成文件名；cfg 读取失败改为记警告 + 回退默认值，不再启动崩溃。
- 四语字典新增 6 键（还原失败 / READ_ERROR 相关），各语言 185 键完全一致；版本号统一至 v1.0.5。

验证：27 文件 C# 7.3 语法 0 错误；四语 185 键一致、占位符匹配；编码策略 5 例 round-trip 无损；所有改动方法签名与调用点核对无遗漏。

## v1.0.6 交互修复（2026-12-16）

本轮以"真实使用者操作流程"逐项审查并实测，修复此前遗漏的交互与健壮性问题。

- **任务清单子项无法勾选（关键）**：`TaskGroupViewModel.Items` 与还原对话框 `BatchViewModel.Items` 原声明为字段，WPF `{Binding Items}` 只解析 CLR 属性，导致子项列表渲染为空、无法单独勾选。均改为集合属性。
- **三态全选**：全局/组头框 `?? false` 语义修正保留；实测连续点击 12 次、部分勾选后取消一项均收敛、无回弹。
- **VulnerableAvExes 改逗号分隔**：`;` 是 INI 注释符，不再兼作列表分隔符（从根源消除"行尾注释被误当文件名"）；先剥离注释再按逗号拆分，旧版分号配置仍兼容。cfg 与参考文档同步。
- **语言切换日志标题**：日志分类改存语言键、显示时翻译，切换语言后导出的日志标题同步更新（此前残留旧语言）。
- **启动异常不锁死**：`Run()` 初始化阶段（建备份/建管理器/启 worker）异常时复位 `IsRunning` 并记 Critical 日志，界面不再永久停在"执行中"、静默脚本不再挂起。
- **备份落盘容错**：`SaveManifest` / 保留策略失败不再吞掉完成摘要与日志落盘。
- **注册表句柄泄漏**：诊断 XNA 检查、备份/还原的 `OpenBaseKey` 父键补齐释放（区分 `Registry.CurrentUser` 静态单例不可释放）。
- **还原界面容错**：单个清单行损坏或状态判定失败时跳过，不再让整个还原对话框打不开。
- 四语字典新增 `TaskManager_FailedTitle` 键（186 键全对齐）；版本号统一至 v1.0.6。

验证：27 文件 C# 7.3 语法 0 错误；四语 186 键一致、占位符无冲突；勾选状态机 8 项 + 语言切换 4 项断言通过；配置/编码/ini 幂等等真实场景测试通过（GBK 场景在 Linux 容器因系统代码页差异，已单独模拟中文 Windows 验证逻辑正确）。

## v1.0.7 功能齐全（2026-12-17）

本轮补齐路径可配置、自动日志开关与清理功能，让工具更贴合玩家实际使用。

- **cfg 路径可配置**：`[Backup]` 新增 `BackupDir` / `LogDir`（默认 `Backup` / `Logs`，与内置一致），可填相对路径（基于 exe 目录）或绝对路径，空/非法回退默认。备份批次、崩溃/执行/还原失败日志统一走解析 helper，不再写死。
- **备份还原 UI 优化**：还原对话框按备份时间倒序显示（最近批次在最前，还原后刷新保持），但保留策略仍按正序删最旧、互不干扰；整批无可还原项时批次头全选框自动置灰，消除"点了没反应"的困惑。
- **执行后自动保存日志开关**：主窗口底部新增复选框，cfg `AutoSaveLog=true` 提供默认值，手动选择记入 `MDRegUI.ini` 并优先；关闭后不自动落盘、也不写"已保存"消息，不影响手动"保存日志"按钮。
- **备份与日志清理功能（新按钮）**：底部新增"清理备份"，弹出对话框分组列出备份批次与日志（名称/类型/大小/日期），可勾选删除、全选/全不选、一键"仅留最近 3 备份 + 10 日志"，实时统计释放空间，删除前二次确认。核心逻辑在 `Backup/CleanupService.cs`。
- **清理安全红线**：只扫描配置目录直系子级、只认本工具命名规则（备份 `yyyyMMdd-HHmmss`、日志 `MDRegUI-*.md`）；删除前二次校验路径与命名，配置目录外的文件或玩家自放的其它文件绝不被删；逐项容错。
- 四语字典新增 16 + 1 键（`Cleanup*` / `BtnCleanup` / `AutoSaveLog`），共 203 键全对齐；版本统一至 v1.0.7。

验证：29 文件 C# 7.3 语法 0 错误；四语 203 键一致、占位符无冲突；全部 XAML 格式良好、事件/控件/字符串键核对无遗漏；清理服务 9 项断言（含越权防护）、自动日志 6 项、勾选 8 项、语言 4 项全部通过。

## 许可证声明

本程序为自由软件：你可以根据自由软件基金会发布的 GNU 通用公共许可证条款（许可证第 3 版，或你选择的任何更新版本）重新分发和 / 或修改它。本程序的发布出于实用目的，但**不作任何担保**；亦不暗含对适销性或特定用途适用性的担保。详情请参阅 GNU 通用公共许可证。
