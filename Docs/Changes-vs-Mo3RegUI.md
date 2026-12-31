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

### 第 11 轮：50 轮全量审查与并行状态机加固（2026-12-31）

按 50 轮审查矩阵（工程一致性 10 轮 + 并行线程与状态机 15 轮 + 功能/数据安全 15 轮 + 本地化/界面 8 轮 + 文档/编译回归 2 轮）逐项核验，并针对并发与状态闭环追加修复 23 项：

| # | 问题 | 修复 |
|---|------|------|
| 22 | 多个并行任务先后修改同一客户端 INI，但 `SnapshotFile` 在锁外执行：后一任务可能在前一任务写回后才拍快照，还原时按清单正序回写会把早期改动重新带回来 | 所有客户端 INI 快照与读改写移入同一个 `Locks.GameConfigIni` 临界区；`RestoreService.Restore` 改为**按清单逆序**执行（撤销栈语义），并支持只还原其中一项 |
| 23 | `RendererTask` 的 ddraw 快照在 `Locks.CnCDDrawDeployment` 之外，与 `RemoveZoneIdentifierTask` 并行交叉 | 快照 + `singlecpu` 编辑 + 部署合并进同一 `CnCDDrawDeployment` 临界区 |
| 24 | `ConsoleCommandManager` 无超时且未释放 Process：netsh/powershell 挂起会永久占住 BackgroundWorker，`IsRunning` 卡死 | 默认 60 秒超时、超时 `taskkill /T /F` 清理进程树、`finally` 释放句柄，异步输出读取加锁 |
| 25 | `TaskManager.WaitCount` 非原子；完成事件若被消息 handler 异常阻断则 `CompleteRun` 永不触发；worker 启动失败不回滚；转发器不退订 | `Interlocked` + `Thread.VolatileRead`；`TaskCompleted` 放 `finally` 必达；启动失败回滚并在零 worker 时主动收尾；`finally` 退订转发器 |
| 26 | `MainWindowViewModel.Run()` 中 `BackupStore.StartNew` / `RunAsync` 抛异常时 `IsRunning` 永久为真，按钮/还原/静默模式全锁死 | 启动阶段 try/catch 回滚 `IsRunning`、落盘已有清单并输出 Critical 日志；静默模式可正常退出 |
| 27 | `CompleteRun`/`SaveLog`/`AutoSaveLog` 异常被静默吞或中断后续收尾 | 备份收尾、日志落盘各自隔离，失败以 Warning/Error 明确提示 |
| 28 | `Strings.current` 非 volatile，且任务执行中可切换语言，导致日志语言撕裂 | 字段改 `volatile`，执行中禁用语言下拉框 |
| 29 | 单实例 Mutex 名称依赖 `string.GetHashCode()` 且未处理 `AbandonedMutexException`（崩溃后重启会直接失败） | 改用路径 SHA256 前 8 字节的确定性命名，并捕获废弃互斥异常视为已获所有权 |
| 30 | `RemoveZoneIdentifierTask` 目录遍历无重解析点防护，junction 自引用可导致无限入队、工作线程挂死 | 跳过 `FileAttributes.ReparsePoint` 目录并记录访问失败项 |
| 31 | 全局锁对象可被外部重新赋值 | `Locks.GameConfigIni` / `CnCDDrawDeployment` 改 `readonly` |
| 32 | 还原对话框单项勾选不更新「执行还原（N 项）」；`Show` 与构造函数重复 `LoadItems`（双倍 netsh 扫描） | 勾选变化实时同步计数；`Show` 单次加载结果直接传入，统一 `RebuildBatches` |
| 33 | 同秒内连续启动两个备份批次会覆盖目录，且 `ListBatches` 的 `????????-??????` 模式识别不到后缀 | 目录冲突追加 `-2/-3`；批次列表改用 `^\d{8}-\d{6}(-\d+)?$` 正则兼容新旧批次 |
| 34 | 备份文件丢失时仍计入「已还原」，误导使用者 | 仅在备份文件实际存在且回写成功时计数 |
| 35 | 手工编辑的 manifest 可造成备份目录穿越或 cmd/netsh 命令注入 | `ResolveBackupFile` 拒绝 `..` 与绝对路径；`IsSafeNetshRuleName` 拒绝 `"` `%` `&` `\|` `<` `>` `^` |
| 36 | `ForegroundLockTimeoutTask` / `DDrawDLLTask` 在注册表键不存在时解引用 null | 前者用 `CreateSubKey` 并判空，后者显式判空抛明确错误 |
| 37 | cfg 中越界数值与非法布尔值静默回退默认 | `ForegroundLockTimeoutMs > 0`、`ClientVolumeDefault 0..1`、`RetentionRuns >= 0` 均校验并记警告；非法布尔亦记警告 |
| 38 | 配置警告标题在 UI 日志中重复显示 N+1 次 | 移除空正文标题项；分组标题由 Markdown 输出自动生成 |
| 39 | 导出日志首行 `Strings.T("AppTitle")` 键不存在，实际输出字面量 `# AppTitle` | 改为三语已定义的 `AppNameFull` |
| 40 | 执行中切换语言会把标题栏重置丢掉「剩余 N 项」；配置警告加入后保存日志按钮未刷新 CanExecute | 统一 `UpdateTitle()`；消息加入时 `CommandManager.InvalidateRequerySuggested()` |
| 41 | 重复应用相同主题导致资源字典反复卸载/重载 | `ThemeManager.Apply` 同主题短路 |
| 42 | 编译期常量分支导致 `warning CS0162: Unreachable code` | 简化 `CompatibilitySettingTask` 列表构造，net40/C#7.3 全量编译零错误零警告 |
| 43 | 未勾选任何任务时点「执行」静默无反应，玩家误以为按钮失效 | 明确提示「请先勾选至少一项任务」（三语新键 `NoTaskSelected`） |
| 44 | `/silent` 模式下若 cfg 默认勾选为空，`Run()` 直接返回而不触发 `IsRunning` 变化，进程永不退出 | 订阅后主动检查 `IsRunning`，未启动则立即 `Shutdown()` |
| 45 | **（第二轮发现，修复引入）** `TaskManager` 尾部兜底收尾在 worker 极速完成时再次触发 `TaskCompleted`，`CompleteRun` 执行两次（重复「完成」消息、重复日志落盘与保留策略） | 记录 `startedWorkers` 计数，仅当 0 个 worker 成功启动才尾部收尾；`CompleteRun` 增加 `IsRunning` 防重入闸 |
| 46 | `RestoreService.OpenKey` / `BackupStore.OpenKey` 对 HKLM 每次调用泄漏 `OpenBaseKey` 返回的 baseKey 句柄（还原对话框每检测一个注册表项泄漏一次） | `using` 释放 baseKey（HKCU 静态键除外；子键持独立句柄不受影响） |
| 47 | 防火墙规则存在性判定依赖英文 netsh 输出 `"No rules match"`——中文系统输出本地化文本，判定恒错，备份 `EXISTS` 记录与还原决策全错 | 改为区域设置无关判定：`exitCode==0` 且输出含表格虚线分隔行 `---`（规则匹配时必有） |
| 48 | 还原对话框在 UI 线程同步执行 `Restore`（逐项 netsh，每项最长 60 秒），窗口假死数分钟 | 移入 `BackgroundWorker`：执行期禁用全部按钮 + Wait 光标 + `Closing` 阻止关窗，完成后回 UI 线程弹结果并刷新 |
| 49 | 还原删除防火墙规则不看 exitCode 即计入「已还原」，删除失败虚报成功 | 仅 `exitCode==0` 才 `restored++` |
| 50 | `App.xaml.cs` 捕获 `AbandonedMutexException` 属死代码（`Mutex` 构造函数不抛该异常），注释误导维护者 | 移除 try/catch，按真实语义重写注释（崩溃残留互斥体由 OS 回收，`createdNew=false` 仅表示另一实例运行中） |
| 51 | **新增功能**：感染文件检测任务 `InfectedExeCheck`（只读诊断，上游不存在） | 见下方「感染文件检测」专节；配套 cfg 键 `InfectedExeCheck`（[Tasks]）与 `InfectedExeKnownGoodHashes`（[TaskParams]） |
| 52 | **新增功能**：Parite 感染清除任务 `DisinfectParite`（修改类，cfg 默认关闭，上游不存在） | 见下方「Parite 感染清除」专节 |

### Parite 感染清除（DisinfectParite，修改类、默认关闭）

上一节「明确不做自动清除」的结论在获得新资料后更新：52pojie 帖子《Worm.Parite.Residented 详细分析+专杀工具src》（作者 Azure[LCG]，2010）公开了完整的专杀核心源码，且其样本核心 DLL（`cft3B18.tmp`，2001-10-11）与 TeamT5 公布的 IoC **同 hash**——两个独立来源分析的是同一变体，且帖中解码后的配置 dump 与源码偏移逐字段吻合。因此按该源码语义实现了精确匹配修复：

- **key** = 入口点多态解码器第一条 `imm32` 指令（`0x68` 或 `(b&0xB0)==0xB0`）的操作数；**data** = 第二条同类指令的操作数（病毒数据区 VA）
- **oep** = `*(data+0x10) ^ key`；**imp1/imp2** = `(*(data+0x28/0x2C) ^ key) - ImageBase`
- kernel32 导入表前两个 Thunk 回填为 `imp1-2` / `imp2-2`（IMAGE_IMPORT_BY_NAME 的 Hint 前移 2 字节）
- EP=OEP；清零病毒节头；`NumberOfSections--`；`SizeOfImage` 回退到病毒节 VA（比源码硬编码 `-0x1000` 更精确，与 CSDN 手工修复值一致）；病毒节物理上位于文件末尾时恢复原始文件大小
- `.rdata` 节属性不做回改（公开资料未给出原始属性值，运行时无害）

**安全闸门（任一不过即拒绝动手，文件原样不动）**：解码数据区必须落在病毒节 VA 范围内；OEP 必须落在非病毒节且有 raw 数据；imp1/imp2 必须是可读 ASCII 导入名；kernel32 前两个 Thunk 必须确认被劫持；修复全部在内存缓冲完成后**回读验证**（重新解析 PE、感染特征必须清零、导入名必须与恢复值一致）通过后才写盘；写盘前强制 BackupStore 快照（可从还原对话框撤销）。

**实证验证**（沙箱合成样本，算法逻辑逐行镜像）：合成带 kernel32 导入的 PE 按 Parite 布局感染（病毒节 `.mpg` + 多态解码桩 + XOR 配置 + ILT/IAT 劫持）→ 清除后 **OEP/导入名/文件大小逐字节精确还原**；破坏导入名字段、数据区指向病毒节外两个负面用例均被闸门正确拒绝。已知边界：OEP 字段单比特损坏仍会落在原节区内，结构闸门无法检测——由快照回滚与「请试运行游戏确认」提示兜底。

**适用范围限制（诚实披露）**：本算法针对 52pojie/TeamT5 同源变体（简单 XOR 单层解码）。TeamT5 博客另描述了一种经 DLL 内 `sub_40232C` 做四轮 XOR 的 OEP 解码变体，其密钥运算未公开——此类文件会被闸门拒绝并提示「结构不符合已支持的精确匹配变体」，绝不盲目动手。

### 感染文件检测（InfectedExeCheck，只读）

检测依据全部来自公开资料且多源一致，不做任何猜测式判定：

- **Win32.Parite/Pinfi 结构特征**：入口点指向最后一个节区，且该节区名以 `.` 开头 + 随机字母（如 `.mpg` / `.heb` / `.spm-`）。来源：TeamT5《Win32.Parite 深度分析與掃描程式》、Microsoft MMPC《Virus:Win32/Parite》、CSDN《遭遇"帕日特"》。
- **Ramnit 特征**：追加节区名 `.rmnet`（精确匹配黑名单）。
- **PE 校验和弱信号**：仅当 PE 头声明校验和非零且与实际计算不符时提示（很多老 EXE 从不维护校验和，明确标注「可能误报」）。
- **已知好 SHA256 白名单**：cfg `InfectedExeKnownGoodHashes` 登记后命中即报「已验证干净」。
- **良性节名白名单**（`.text`/`.rdata`/`.reloc` 等）降低 Parite 启发式误报。

**自动清除的决策演变**：初版评估时（依据 TeamT5 博客）Parite 修复算法的三个关键环节公开资料不完整——①入口点多态解码器逐样本变形，无公开的解析算法；②OEP 解码所需的 16 字节密钥运算（TeamT5 分析中的 `sub_40232C`）未公开；③导入表原名还原位置未公开——故当时只做检测不做清除。后续深挖到 52pojie 公开的完整专杀源码（见 #52），①③两项已补齐，清除任务据此落地并保持全闸门防护。本检测任务本身始终只读：报告「疑似感染」并给出验证指引（比对可信 SHA256 / 杀软全盘扫描）。

验证方式：对 40 个官方 .NET Framework 4.0 引用程序集实测，校验和算法 40/40 与官方声明值吻合、零误报；对合成「模拟 Parite 感染」PE（EP 指向 `.mpg` 末节）实测正中命中。

完整逐轮核验记录见 [`Docs/Audit-50-Passes.md`](Audit-50-Passes.md) 与 [`Docs/Audit-Round2-56-Checks.md`](Audit-Round2-56-Checks.md)（第二轮：50 轮总矩阵 + 每个 bug 一条专项回归检查，56/56 PASS）。

### Parite 清除算法对齐官方实现（第 5 轮审查，2027-01）

第 5 轮审查获取并反汇编了 **BitDefender 官方 Parite Removal Tool**（GitHub 中文应急工具集随附，UPX 卸壳后静态分析），据此外科手术式修正了清除算法的配置块语义：

- **修正前**：按 52pojie 公开描述把配置 `+0x28/+0x2C` 解读为原导入名 RVA 并做 `imp-2` 回写——与官方实现不符，真实样本上会被闸门安全拒绝（功能失效，但绝不改坏文件）。
- **修正后**：与官方逐字段对齐——解码器 call 以「0x75 xx 回跳 + 0x90 填充 + 滑动 XOR 解密解出 0xE8」定位；OEP@call+0x0C；两组「劫持数组文件偏移 + 原值对」（call+0x2C/0x30/0x34、call+0x38/0x3C/0x40）**逐字回写**；配置偏移与运行时劫持检测双重比对，不一致即拒绝。
- 清除后合成样本与原始干净文件**全文件字节级一致**（新增最强断言）；审查矩阵 65/65 PASS，e2e 4/4 PASS。
- 已知局限（诚实披露）：变种 C（OEP 交错密钥二次加密）维持拒绝策略；真实野生感染样本仍未获取，实机验证建议分层增量执行。

详见 [`Docs/Audit-Round5-BitDefender-Alignment.md`](Audit-Round5-BitDefender-Alignment.md)。

### 第 6 轮复核 + 工具自身防感染（2027-01-01）

对第 5 轮的每个常量逐条对回 BitDefender 官方反汇编复核，发现并修复 2 个缺陷：

- **解码器 0x90 填充跳过边界**收紧为官方 `0x60` 窗口（原用节尾做界，比官方宽松）。
- **变种 C 确定性拒绝**：按官方 `0x401000` 语义实现标准反射 CRC32，call 目标 0x50
  解密字节 hash 命中 `0x6d9c9c20`（OEP 交错掩码变种）即拒绝——修复此前仅概率性
  OEP 闸门兜底、可能写坏 EP 的隐患。

新增**工具自身防感染**（R68）：启动时对本程序 exe 做感染检测（与感染检测任务同一套
结构特征），检出即三语警告并拒绝启动；`/silent` 模式写 `Logs\MDRegUI-selfcheck-*.md`
后退出。自保护恒开、无 cfg 键。审查矩阵扩至 **68 项**全 PASS，e2e 扩至 **5 用例**
全 PASS（新增 CRC32 逆向伪造变种 C 负面用例）。

详见 [`Docs/Audit-Round6-Review-SelfProtection.md`](Audit-Round6-Review-SelfProtection.md)。

### 自身修复：被感染的本工具可移除病毒恢复正常（2027-01-01）

在启动自检（R68「感染即拒绝」）基础上新增自修复路径（R69）：检出 Parite 感染且全部
闸门通过时，经用户同意后用同一清除引擎修复自身——修复字节先写临时文件并逐字节回读
比对，感染本体重命名为 `.infected-<时间戳>.backup` 保留证据与回滚，修复文件挪到原
路径，放置失败自动回滚；完成后重启即恢复正常。无法修复（非 Parite / 闸门拒绝）时
回退为拒绝行为并附原因；静默模式不修改文件。新增三语文案 4 键（含驻留病毒再感染
警告）。审查矩阵 **69/69 PASS**。

## 许可证声明

本程序为自由软件：你可以根据自由软件基金会发布的 GNU 通用公共许可证条款（许可证第 3 版，或你选择的任何更新版本）重新分发和 / 或修改它。本程序的发布出于实用目的，但**不作任何担保**；亦不暗含对适销性或特定用途适用性的担保。详情请参阅 GNU 通用公共许可证。
