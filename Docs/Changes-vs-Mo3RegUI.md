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

## 许可证声明

本程序为自由软件：你可以根据自由软件基金会发布的 GNU 通用公共许可证条款（许可证第 3 版，或你选择的任何更新版本）重新分发和 / 或修改它。本程序的发布出于实用目的，但**不作任何担保**；亦不暗含对适销性或特定用途适用性的担保。详情请参阅 GNU 通用公共许可证。
