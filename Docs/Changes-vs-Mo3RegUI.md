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

## 许可证声明

本程序为自由软件：你可以根据自由软件基金会发布的 GNU 通用公共许可证条款（许可证第 3 版，或你选择的任何更新版本）重新分发和 / 或修改它。本程序的发布出于实用目的，但**不作任何担保**；亦不暗含对适销性或特定用途适用性的担保。详情请参阅 GNU 通用公共许可证。
