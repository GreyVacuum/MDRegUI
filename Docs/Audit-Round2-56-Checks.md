# MDRegUI — 第二轮审查：56 项矩阵（50 轮 + 6 项 Bug 专项回归）

> 语言：[**简体中文**](Audit-Round2-56-Checks.md) · 修改披露见 [Changes-vs-Mo3RegUI.md](Changes-vs-Mo3RegUI.md)

执行日期：2026-12-31 · 版本保持 **1.0.0**（测试版，未递增版本号）

## 审查规则（本轮新增）

- 用户要求「**发现一个 bug 就多一次查**」：本轮共发现 6 个真实缺陷（D1–D6），每个缺陷修复后追加一条**专属回归检查**（R51–R56）并全量重跑矩阵。
- 其中 D1 是**上一轮修复自己引入**的缺陷（尾部兜底收尾与 worker 极速完成竞态），D6 是上一轮修复不正确处（死代码 + 误导注释），其余为存量缺陷。
- 结果：**56 / 56 PASS，0 FAIL**；net40/C#7.3 全量编译零错误零警告（R50）。

## 本轮发现并修复的 6 个缺陷

| # | 缺陷描述 | 修复方案 | 回归检查 |
|---|---|---|---|
| D1 | TaskManager 尾部兜底收尾在 worker 极速完成时会再次触发 TaskCompleted，CompleteRun 执行两次（重复「完成」消息、重复日志落盘与保留策略）——**上一轮修复自行引入** | 记录 startedWorkers 计数，仅当 0 个 worker 成功启动才尾部收尾；CompleteRun 增加 IsRunning 防重入闸 | R51 |
| D2 | RestoreService.OpenKey / BackupStore.OpenKey 对 HKLM 每次调用泄漏 OpenBaseKey 返回的 baseKey 句柄；还原对话框每检测一个注册表项泄漏一次 | 用 using 释放 baseKey（HKCU 静态键除外；子键持独立句柄不受影响） | R52 |
| D3 | 防火墙规则存在性判定依赖英文 netsh 输出 "No rules match"——中文系统输出本地化文本，判定恒错 → 备份 EXISTS 记录错、还原决策错 | 改为区域设置无关判定：exitCode==0 且输出含表格虚线分隔行 "---"（规则匹配时必有，无匹配时无） | R53 |
| D4 | 还原对话框在 UI 线程同步执行 Restore（逐项 netsh，每项最长 60 s），窗口假死数分钟 | 移入 BackgroundWorker：执行期禁用全部按钮 + Wait 光标 + Closing 事件阻止关窗，完成后回 UI 线程弹结果并刷新 | R54 |
| D5 | 还原删除防火墙规则不看 exitCode 即计入「已还原」，删除失败也虚报成功 | 仅 exitCode==0 才 restored++ | R55 |
| D6 | App.xaml.cs 捕获 AbandonedMutexException 属死代码（Mutex 构造函数不抛该异常，仅 WaitOne 抛），注释误导 | 移除 try/catch，按真实语义重写注释：崩溃残留互斥体由 OS 回收，createdNew=false 仅表示另一实例运行中 | R56 |

## 逐项结果（50 轮总矩阵 + 6 专项）

| 项 | 检查内容 | 结果 |
|---|---|---|
| R01 | csproj 编译项与实际 .cs 一一对应 | PASS |
| R02 | csproj 页面项与实际 .xaml 一一对应 | PASS |
| R03 | XAML | PASS |
| R04 | XAML | PASS |
| R05 | Static/DynamicResource 键全部已定义 | PASS |
| R06 | manifest 管理员/Win10/DPI/长路径声明 | PASS |
| R07 | 版本号保持 1.0.0 | PASS |
| R08 | LangVersion 7.3 与无 C#8+ 语法 [] | PASS |
| R09 | Release | PASS |
| R10 | 仓库无凭据/二进制/源码包泄漏 [] | PASS |
| R11 | WaitCount 原子递增/递减 + Volatile 读 | PASS |
| R12 | TaskCompleted 在 | PASS |
| R13 | 任务消息转发器在 | PASS |
| R14 | worker 启动失败回滚 + 空批次收尾 | PASS |
| R15 | BackupStore 清单/计数/索引互斥 | PASS |
| R16 | GameConfigIni 快照与读改写同临界区 | PASS |
| R17 | Renderer 部署快照/编辑/拷贝同锁 | PASS |
| R18 | CnCDDrawDeployment 锁覆盖两任务 | PASS |
| R19 | 还原按清单逆序（撤销栈语义） | PASS |
| R20 | 外部命令超时/杀进程树/释放句柄 | PASS |
| R21 | Run() 启动异常回滚 IsRunning IsRunning | PASS |
| R22 | Strings.current | PASS |
| R23 | 单实例 Mutex 废弃异常/确定性命名 | PASS |
| R24 | 目录遍历跳过 ReparsePoint 防循环 | PASS |
| R25 | 全局锁对象 | PASS |
| R26 | 分辨率 Fits 方向正确 Fits | PASS |
| R27 | ScreenResolution.TryParse 健壮解析 TryParse | PASS |
| R28 | 备份清单 Escape/ParseLine 往返一致 6 | PASS |
| R29 | 批次列表兼容同秒序号后缀 | PASS |
| R30 | 同秒批次目录不互相覆盖 | PASS |
| R31 | 备份文件缺失不计入已还原 | PASS |
| R32 | 防火墙规则名/manifest 路径注入防护 | PASS |
| R33 | 注册表写路径空键判空 | PASS |
| R34 | IniDocument 重复区头/键幂等 INI | PASS |
| R35 | AppConfig 数值范围校验与布尔告警 | PASS |
| R36 | 配置警告无重复标题行 | PASS |
| R37 | 22 任务目录与 | PASS |
| R38 | Modifies 标记覆盖全部修改类任务 | PASS |
| R39 | 还原对话框单次加载 + 实时计数 | PASS |
| R40 | 所有 XML 文件语法合法 [] | PASS |
| R41 | 三语键集合一致 | PASS |
| R42 | 三语占位符集合一致 [] | PASS |
| R43 | T/F 调用键全部存在 | PASS |
| R44 | Task_ 本地化键覆盖全部任务 + Restore | PASS |
| R45 | 主题资源键与 XAML 引用一致 | PASS |
| R46 | 无含占位符却经 T() 输出的文案 [] | PASS |
| R47 | 标题栏刷新路径统一 | PASS |
| R48 | 执行按钮无 Command+Click 双入口 | PASS |
| R49 | 中英修改记录同步至 50 轮审查 | PASS |
| R50 | net40/C#7.3 全量编译零错误零警告 | PASS |
| R51 | D1：worker 极速完成不双触发 CompleteRun + 防重入闸 | PASS |
| R52 | D2：HKLM | PASS |
| R53 | D3：防火墙存在性判定与区域设置无关 | PASS |
| R54 | D4：还原移出 UI 线程 + 执行期界面互锁 | PASS |
| R55 | D5：防火墙删除按 | PASS |
| R56 | D6：Mutex 死代码清除与注释属实 | PASS |

## 已完成

- 6 个缺陷全部修复并各配专项回归检查。
- 第一轮 50 项断言全部保持 PASS（无回归）。
- net40/C#7.3 Roslyn 全量编译零错误零警告。

## 未完成 / 已知局限

- 防火墙规则删除的撤销快照仍未重建原规则（需完整 program/方向/动作信息），有意保留上游语义。

## 审查脚本自纠错记录（透明披露）

- 本轮 5 次矩阵 FAIL 均为**审查脚本自身缺陷**（中文注释示例文本误伤 ×2、引用已替换旧逻辑 ×1、切片定位错类 ×1、多余排序断言 ×1），已逐个修正脚本并重跑；未发现需改源码的问题。
