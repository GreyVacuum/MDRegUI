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
| 9 | 日志 | 仅手动保存（当前 + 英文） | 每次执行后自动保存到 `RegDatas\Logs\`，并可按当前界面语言手动保存 |
| 10 | 备份保留策略 | 无 | `[Backup] RetentionRuns` 只保留最新的 N 个批次 |
| 11 | 健壮性 | 基础 | 单实例互斥锁、未处理异常的崩溃转储写入 `RegDatas\Logs\` |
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

## v1.0.0 稳定版（2026-12-17）

本版本是经过完整审查与实测的稳定基线，作为新的版本起点。相对早期迭代，整合了全部修复并以"玩家实际使用"为准做了收敛：

- **配置**：`MDRegUI.cfg` 全键校验，非法值告警并回退默认；中文编码（UTF-8 / ANSI/GBK）自动识别；`VulnerableAvExes` 用逗号分隔（分号回归注释符）。新增 `[Brand]` 段可覆盖应用标题/副标题/作者/程序短名（文件名前缀），留空用内置四语、填了固定覆盖；清理服务同时识别新旧日志前缀。
- **任务清单**：三态全选稳定无回弹；子项复选框正常显示与勾选；悬停可见"做什么 / 改哪里 / 可否还原"。cfg 的 `EnableTaskTrimming`（总开关）、`EnabledTasks`（白名单，隐藏非名单任务）、`DisabledTasks`（黑名单，灰掉不可勾且执行跳过）可供分发者按需裁剪任务清单；总开关关闭即恢复全部任务，未知 ID 记日志告警。
- **数据安全**：改动前自动快照，可选择逐项还原；注册表读取失败不误判为"不存在"；还原失败项落盘并提示；仅成功项计入统计。Defender 排除项任务**默认关闭**——排除会让实时防护不再扫描整个游戏目录，感染型病毒（Sality / Jadtre 等）会寄生 exe，故仅在玩家确信游戏来源可信时手动开启，悬停说明含完整风险警告。
- **执行稳定**：外部命令带超时防卡死；进程缓解绕过执行策略；启动异常自动复位、不锁死界面。
- **本地化**：简体 / 繁体 / 英文 / 俄语四语齐全，界面语言即日志语言。
- **数据目录**：备份与日志统一收进 exe 目录下的 `RegDatas\Backup\` 与 `RegDatas\Logs\`；路径可在 cfg 自定义；底部"清理备份"可视化管理旧数据。
- **程序信息**：右键属性 → 详细信息含完整标题 / 描述 / 公司 / 产品 / 版权 / 版本（1.0.0）。

验证：全部源码通过 .NET Framework 4.0 真实语义编译；四语字典完全对齐；勾选状态机、配置解析、路径/迁移、清理越权防护等测试全部通过。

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

### 嵌入默认配置：单文件也能按发行默认启动（2027-01-01）

MDRegUI.cfg 在编译时以 `EmbeddedResource` 打入 exe（清单资源名
`MDRegUI.cfg`，由 `LogicalName` 固定）。配置来源优先级：外部
MDRegUI.cfg 存在 → 逐键解析（现状行为完全不变）；外部缺失 → 回退内嵌只读
默认值并在日志提示（"place MDRegUI.cfg beside the exe to customize"）；两处
都不可用 → 内置默认值并警告。外部 cfg 永远是唯一可编辑入口，嵌入那份只读、
不写盘。编码探测逻辑抽取为 `IniDocument.ReadBytes` 复用，`ReadFile` 语义
不变。审查矩阵 **70/70 PASS**。

### 编译版本分类：标准版（必须外部）/ 内嵌版（特殊）（2027-01-01）

默认（`Release` / `Debug`）为**必须外部 cfg** 的标准版；内嵌作为特殊版单列为
`ReleaseEmbed` 配置：

| 配置 | 类别 | 行为 |
|---|---|---|
| `Release`（及 `Debug`） | **标准版 · 必须外部** | exe 不含内嵌 cfg（编译常量 `NO_EMBED_CFG`）；外部 MDRegUI.cfg 缺失即拒绝启动（弹窗提示；`/silent` 下写 `Logs\MDRegUI-config-required.log` 并以退出码 2 退出） |
| `ReleaseEmbed` | **内嵌版 · 特殊** | exe 内嵌默认 cfg（`EmbedCfg=true`）；外部优先，缺失回退内嵌只读默认值并日志提示 |
| `ReleaseEmbedOnly` | **纯内嵌版 · 锁死** | exe 内嵌默认 cfg（`DefineConstants` 含 `EMBED_CFG_ONLY`）；外部 MDRegUI.cfg 存在也一律忽略（不读不解析），日志提示外部 cfg 已被忽略 |

机制：`csproj` 以 `EmbedCfg` 属性（默认 `false`）控制 `<EmbeddedResource>` 是否参与编译，
未内嵌（`EmbedCfg != true`）时定义 `NO_EMBED_CFG`；`AppConfig` 在外部缺失时置
`FatalError`（不回退内置字段默认值），`App.OnStartup` 拦截并终止。纯内嵌版额外定义
`EMBED_CFG_ONLY`，`AppConfig.Load` 走独立分支只读内嵌资源（`TryReadEmbeddedCfg` 抽取共用）。
新增四语文案 2 键。审查矩阵 **72/72 PASS**。

### 作者向 cfg 扩展：分发定制键 + 维护支持指纹（2027-01-01）

按「分发作者 / 工具维护作者」两类诉求新增 5 个 cfg 键（白名单 66 → 71，模板生效 61 → 66）：

| 键 | 默认 | 行为 |
|---|---|---|
| `[General] DefaultTheme` | `Dark` | 首次启动（`MDRegUI.ini` 无 `Theme` 记录）时的主题：`Dark`/`Light`；玩家切换后以记忆为准 |
| `[TaskParams] DefaultUserName` | 空=`NewPlayer` | UserName 任务在 Windows 用户名不可用时的兜底昵称（仅保留可打印 ASCII） |
| `[Brand] HomepageUrl` | 空=内置仓库地址 | 底部主页按钮目标链接（仅接受绝对 http/https，非法告警并保留内置） |
| `[Brand] HomepageLabel` | 空=随语言内置文字 | 底部主页按钮文字 |
| `[Backup] LogRetentionRuns` | `0`=永久 | 日志自动保留：仅保留最近 N 份本工具日志（启动与每次执行后清理，复用命名白名单与二次安全校验） |

同时（维护支持向，不需配置键）：导出诊断报告头部追加**构建变体**（standard / embedded / embedded-only）、**配置来源**（external / embedded / built-in）与**配置文本 SHA256**，便于作者远程判断用户运行的 exe 版本与配置是否被改动；新增四语文案 3 键。

安全考量：`HomepageUrl` 只接受 `http`/`https`（拒绝 `file:` 等自定义协议被 `Process.Start` 打开）；`SourceProjectUri`（上游 Mo3RegUI 链接）保持固定不可改写（GPL 归属，`ShowSourceProject` 仍可隐藏）。审查矩阵 **73/73 PASS**。

### 作者向 cfg 扩展（第二轮）：排障快照 + 可定制清单（2027-01-01）

继续按分发作者需要新增 3 个 cfg 键（白名单 71 → 74，模板生效 66 → 69）：

| 键 | 默认 | 行为 |
|---|---|---|
| `[General] DiagReportIncludeConfig` | `false` | 导出诊断报告时末尾附「生效配置快照」节：全部键的实际生效值（强类型解析结果，不贴 cfg 原文），含任务裁剪状态与各任务默认勾选；含本机路径故默认关 |
| `[TaskParams] ObsoleteFiles` | `wsock32.dll` | RemoveObsoleteFiles 的删除清单（逗号分隔，相对游戏目录）；显式留空=不删任何文件 |
| `[TaskParams] FirewallExtraExes` | 空 | FirewallSetting 的追加例外进程清单（逗号分隔，相对游戏目录）；固定四项始终保留，重复项跳过 |

安全考量：两个清单键仅接受「游戏目录内的相对路径」——解析期即拒绝绝对路径、盘符、`..` 越界、引号/通配/控制字符（逐条告警跳过，不静默忽略），`RemoveObsoleteFiles` 执行时再按解析后的真实路径做一次目录包含校验（纵深防御）；`FirewallExtraExes` 生成规则仍按 `FirewallRulePrefix` 命名并逐条快照，可正常还原。顺带修正 cfg/文档中 `Language` 注释漏列 `ru`。新增四语文案 1 键（`DiagConfigSnapshot`）。审查矩阵 **76/76 PASS**。

### 作者向 cfg 扩展（第三轮）：诊断报告补配置警告 + 窗口初始尺寸（2027-01-01）

| 键 / 行为 | 默认 | 说明 |
|---|---|---|
| 诊断报告「配置加载警告」节（无新键） | 始终附带 | cfg 加载期告警（未知区/键、非法布尔、越界值、路径清单被跳过项）在诊断报告头部单独成节；此前只出现在主界面日志，玩家发报告时丢失。文案只含键名与错误值 |
| `[General] WindowSize` | `960x640` | 窗口初始尺寸（`WxH`）：下限夹到布局最小 `860x520`，上限夹到屏幕工作区；格式非法告警并保留默认 |

白名单 74 → 75，模板生效 69 → 70，四语新增 1 键（`DiagConfigWarnings`）。审查矩阵 **78/78 PASS**。备份压缩经评估定为不做：快照对象几乎全是几 KB 的 ini（仅 `ddraw.dll`/exe 略大），理论收益极小，不值得为其改动 `BackupStore` / `RestoreService` 预检 / `CleanupService` 并冒破坏还原安全网的风险；需要控占用时用 `[Backup] RetentionRuns=N` 保留最近 N 份即可。

## 许可证声明

本程序为自由软件：你可以根据自由软件基金会发布的 GNU 通用公共许可证条款（许可证第 3 版，或你选择的任何更新版本）重新分发和 / 或修改它。本程序的发布出于实用目的，但**不作任何担保**；亦不暗含对适销性或特定用途适用性的担保。详情请参阅 GNU 通用公共许可证。
