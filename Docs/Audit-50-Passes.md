# MDRegUI — 50 轮源码审查矩阵（v1.0.0 测试版）

> 语言：[**简体中文**](Audit-50-Passes.md) · 修改披露见 [Changes-vs-Mo3RegUI.md](Changes-vs-Mo3RegUI.md)

执行日期：2026-12-31 · 版本保持 **1.0.0**（测试版，未递增版本号）

## 审查方法

- **5 个阶段 × 10 轮 = 50 轮**：工程与构建一致性、并行线程与状态机、功能正确性与数据安全、本地化与界面、文档与编译回归。
- 每轮均为可执行断言：静态解析（csproj / XAML / manifest / Strings / cfg）、语义断言（锁序、快照时机、逆序还原、超时、异常回滚）、清单转义往返模拟，以及 **Roslyn 按 .NET Framework 4.0 引用程序集 + C# 7.3 全量编译**。
- 结果：**50 / 50 PASS，0 FAIL**；编译零错误零警告。
- 本轮共落地 23 项修复（详见 `Docs/Changes-vs-Mo3RegUI.md` 第 22–44 项）。

## 逐轮结果

| 轮次 | 阶段 | 检查项 | 结果 |
|---|---|---|---|
| R01 | PASS | csproj 编译项与实际 .cs 一一对应 missing=[] extra=[] | PASS |
| R02 | PASS | csproj 页面项与实际 .xaml 一一对应 missing=[] extra=[] | PASS |
| R03 | PASS | XAML x:Class 与 code-behind 匹配 [] | PASS |
| R04 | PASS | XAML x:Name 与 code-behind 引用合法 [] | PASS |
| R05 | PASS | Static/DynamicResource 键全部已定义 undefined=[] | PASS |
| R06 | PASS | manifest 管理员/Win10/DPI/长路径声明 manifest flags | PASS |
| R07 | PASS | 版本号保持 1.0.0 version=1.0.0.0 | PASS |
| R08 | PASS | LangVersion 7.3 与无 C#8+ 语法 [] | PASS |
| R09 | PASS | Release workflow 打包清单完整 release package inputs | PASS |
| R10 | PASS | 仓库无凭据/二进制/源码包泄漏 [] | PASS |
| R11 | PASS | WaitCount 原子递增/递减 + Volatile 读 atomic WaitCount | PASS |
| R12 | PASS | TaskCompleted 在 finally 中必达 TaskCompleted in finally | PASS |
| R13 | PASS | 任务消息转发器在 finally 退订 unsubscribe in finally | PASS |
| R14 | PASS | worker 启动失败回滚 + 空批次收尾 start failure rollback | PASS |
| R15 | PASS | BackupStore 清单/计数/索引互斥 locks=5 writes=9 | PASS |
| R16 | PASS | GameConfigIni 快照与读改写同临界区 unlocked snapshots=[] | PASS |
| R17 | PASS | Renderer 部署快照/编辑/拷贝同锁 render lock covers snapshot+copy | PASS |
| R18 | PASS | CnCDDrawDeployment 锁覆盖两任务 shared ddraw lock | PASS |
| R19 | PASS | 还原按清单逆序（撤销栈语义） reverse restore order | PASS |
| R20 | PASS | 外部命令超时/杀进程树/释放句柄 timeout+kill+dispose | PASS |
| R21 | PASS | Run() 启动异常回滚 IsRunning IsRunning rollback | PASS |
| R22 | PASS | Strings.current volatile + 执行中禁切语言 volatile + combobox disabled | PASS |
| R23 | PASS | 单实例 Mutex 废弃异常/确定性命名 abandoned mutex handling | PASS |
| R24 | PASS | 目录遍历跳过 ReparsePoint 防循环 reparse point guard | PASS |
| R25 | PASS | 全局锁对象 readonly readonly locks | PASS |
| R26 | PASS | 分辨率 Fits 方向正确 Fits direction | PASS |
| R27 | PASS | ScreenResolution.TryParse 健壮解析 TryParse robustness | PASS |
| R28 | PASS | 备份清单 Escape/ParseLine 往返一致 6 round-trip cases | PASS |
| R29 | PASS | 批次列表兼容同秒序号后缀 suffix pattern | PASS |
| R30 | PASS | 同秒批次目录不互相覆盖 collision suffix | PASS |
| R31 | PASS | 备份文件缺失不计入已还原 missing bak not counted | PASS |
| R32 | PASS | 防火墙规则名/manifest 路径注入防护 netsh/path sanitization | PASS |
| R33 | PASS | 注册表写路径空键判空 null key guards | PASS |
| R34 | PASS | IniDocument 重复区头/键幂等 INI idempotency | PASS |
| R35 | PASS | AppConfig 数值范围校验与布尔告警 range + bool warnings | PASS |
| R36 | PASS | 配置警告无重复标题行 no duplicate header | PASS |
| R37 | PASS | 22 任务目录与 cfg [Tasks] 键集一致 tasks=22 cfgkeys=22 diff=[] | PASS |
| R38 | PASS | Modifies 标记覆盖全部修改类任务 total=22 modifying=13 | PASS |
| R39 | PASS | 还原对话框单次加载 + 实时计数 single initial load + live count | PASS |
| R40 | PASS | 所有 XML 文件语法合法 [] | PASS |
| R41 | PASS | 三语键集合一致 keys=149 | PASS |
| R42 | PASS | 三语占位符集合一致 [] | PASS |
| R43 | PASS | T/F 调用键全部存在 calls=139 missing=[] | PASS |
| R44 | PASS | Task_ 本地化键覆盖全部任务 + Restore missing=[] | PASS |
| R45 | PASS | 主题资源键与 XAML 引用一致 undefined=[] | PASS |
| R46 | PASS | 无含占位符却经 T() 输出的文案 [] | PASS |
| R47 | PASS | 标题栏刷新路径统一 unified title refresh | PASS |
| R48 | PASS | 执行按钮无 Command+Click 双入口 single entry | PASS |
| R49 | PASS | 中英修改记录同步至 50 轮审查 docs synced | PASS |
| R50 | PASS | net40/C#7.3 全量编译零错误零警告 files: 26 stub: WpfGeneratedStub.cs exit: 0 | PASS |

## 已完成

- 并行状态机闭环：原子 `WaitCount`、完成事件 `finally` 必达、worker 启动失败回滚、转发器退订、`Run()` 异常回滚 `IsRunning`。
- 共享资源临界区：客户端 INI 快照与读改写同锁、CnCDDraw 部署快照/编辑/拷贝同锁、还原逆序（撤销栈语义）。
- 外部进程安全：60 秒超时、进程树清理、句柄释放、异步输出互斥。
- 还原与备份数据安全：同秒批次不覆盖、备份文件缺失不计已还原、manifest 路径穿越与 netsh 注入防护、单项勾选实时计数、单次加载。
- 界面与本地化：`AppTitle` 缺失键修复、标题栏刷新统一、配置警告去重、非法配置可诊断、无勾选/静默空批次明确退出。

## 未完成（有意保留上游语义）

- 防火墙规则删除的「撤销快照」：仅记录存在性，未重建原规则（需要完整 program/方向/动作信息），故撤销快照批次不含防火墙删除的反向重建。

## 已知局限

- Windows 实机行为无法在 Linux 沙箱直接运行验证；已用 net40 引用程序集做全量编译验证，并逐轮静态核验逻辑与锁序，实机回归仍建议按分层增量方式执行。
- `/silent` 与还原对话框在超长防火墙规则列表场景下会逐条调用 `netsh`（每条受 60 秒超时保护）。
