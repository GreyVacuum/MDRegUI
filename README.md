# MDRegUI — MD 注册机

> 语言：[**简体中文**](README.md) · [English](README.en.md)

> 《红色警戒 2：尤里的复仇》mod 注册与环境修复工具。
>
> **项目主页**：https://github.com/GreyVacuum/MDRegUI
> **基于** [SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI) · GNU GPLv3
> **作者**：SadPencil（上游） / **GreyVacuum**（本派生项目）

---

## 简介

MDRegUI 面向 RA2/YR mod 整合包与玩家，一键完成游戏注册表写入、系统环境修复与游戏配置初始化。相比上游 Mo3RegUI，本项目的核心升级：

| 能力 | 说明 |
|---|---|
| ✅ **任务可选** | 23 个任务在界面上自由勾选；默认值由 `MDRegUI.cfg [Tasks]` 控制 |
| ✅ **自动备份 + 可选择还原** | 修改类任务执行前自动快照原始状态；还原对话框按批次分组、逐项勾选、仅差异项默认勾选、还原本身可撤销。还原前**预检备份副本完整性**：副本已丢失的文件项提前标记并禁止勾选，避免点了还原才发现失败。底部"修改前自动备份"复选框可开关（默认开，cfg `AutoBackup` 可配），关闭后修改不可撤销 |
| ✅ **零源码适配** | mod 作者只改 `MDRegUI.cfg`（exe 名、客户端 INI 名、任务默认值、行为参数），不改代码 |
| ✅ **配置校验** | 未识别的 cfg 键在日志中告警，绝不静默忽略 |
| ✅ **四语界面** | 简体中文 / 繁體中文 / English / Русский（俄语），界面语言 = 日志语言 |
| ✅ **任务悬停描述** | 每个任务悬停即显示"做什么 · 改哪里 · 可否还原"三段说明，四语齐全，一眼看懂任务作用 |
| ✅ **日夜主题** | 🌙/☀️ 一键切换，记忆选择 |
| ✅ **静默模式** | `/silent` 命令行参数，供整合包脚本调用（cfg 默认值 + 自动备份 + 日志自动落盘） |
| ✅ **日志自动落盘** | 每次执行完成自动保存到 `RegDatas\Logs\` |
| ✅ **自定义图像** | `MDRegUI.cfg` 开启 `EnableCustomImages` 后，可替换应用图标与顶栏徽标（默认关闭，用内置图） |
| ✅ **Defender 排除项** | 一键把游戏目录加入 Windows Defender 排除项，防 gamemd.exe / dll 被误杀（可还原；走官方 cmdlet，兼容篡改防护） |
| ✅ **诊断报告导出** | "导出诊断报告"按钮重跑全部只读诊断并生成可分享的文本报告，不修改系统，方便求助 |

## 使用方法

1. 将 `MDRegUI.exe`（含 `MDRegUI.cfg`）放入 **游戏目录**（与 `gamemd.exe` 同目录）。
2. 双击运行，勾选需要的任务，点击 **▶ 开始执行**。
3. 修改类任务执行前会自动备份到 `RegDatas\Backup\`；点击 **↺ 还原备份** 可按批次逐项还原。
4. 整合包脚本调用：`MDRegUI.exe /silent`。

## 构建

- 用 Visual Studio 2019/2022 打开 `MDRegUI.sln`，目标 **.NET Framework 4.0 / AnyCPU**。
- **零 NuGet 依赖**（本地化字符串表与 INI 解析器均为内嵌实现）。
- 编译版本分类：`Release`（及 `Debug`）= **标准版**（不内嵌，外部 `MDRegUI.cfg` 必须随 exe 分发，缺失时拒绝启动）；`ReleaseEmbed` = **内嵌版**（外部优先，缺失外部 cfg 时回退只读默认值）；`ReleaseEmbedOnly` = **纯内嵌版**（只读内嵌 cfg，外部 `MDRegUI.cfg` 存在也一律忽略）。
- 注意：新版 VS2022 默认不再附带 .NET Framework 4.0 目标包，若报 `MSB3644`，需先安装 **.NET Framework 4.0 Targeting Pack**（或通过 NuGet 安装 `Microsoft.NETFramework.ReferenceAssemblies.net40`），之后即可编译。

## 配置

详见 [Docs/MDRegUI-Cfg-Reference.md](Docs/MDRegUI-Cfg-Reference.md)（含全部配置项参考与生效性表）。核心要点：

- `MDRegUI.cfg` — 作者手写，mod 适配的唯一入口；未知键会告警。
- `MDRegUI.ini` — 程序自动维护（勾选记忆 / 主题），可随时删除。

## 许可证 / License

- 本项目为 **GPLv3** 衍生作品：修改披露见
  [Docs/Changes-vs-Mo3RegUI.md](Docs/Changes-vs-Mo3RegUI.md)，
  许可证原文见 [LICENSE](LICENSE)。
- 图标资源（`Icons/`）沿用自上游 Mo3RegUI（同为 GPLv3 作品）。
- 分发时必须随附 LICENSE 与修改披露文档——即使通过 cfg 隐藏了界面署名元素。

## 致谢

- [SadPencil/Mo3RegUI](https://github.com/SadPencil/Mo3RegUI) — 上游项目
- CnCNet / Ares / Phobos 社区 — 各类环境修复判定的来源
