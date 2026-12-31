# MDRegUI — 第四轮审查：65 项矩阵（含 Parite 清除专项回归）

> 语言：[**简体中文**](Audit-Round4-Disinfection.md) · 修改披露见 [Changes-vs-Mo3RegUI.md](Changes-vs-Mo3RegUI.md)

执行日期：2026-12-31 · 版本保持 **1.0.0**（测试版，未递增版本号）

## 本轮内容

新增功能 **DisinfectParite**（Parite 感染清除，修改类、cfg 默认关闭）：算法逐条对齐 52pojie 公开的 ResidentKiller 专杀源码（其样本核心 DLL 与 TeamT5 公布的 IoC 同 hash），全安全闸门 + 写盘前回读验证 + 快照后写盘。审查矩阵由 60 项扩至 **65 项**（R61–R65 专项回归），结果 **65/65 PASS**；net40/C#7.3 Roslyn 全量编译零错误零警告（R50）。

## Parite 清除专项（R61–R65）

| 项 | 检查内容 | 结果 |
|---|---|---|
| R61 | DisinfectParite 注册一致（TaskCatalog / cfg 默认 false / AppConfig） | PASS |
| R62 | 清除算法与 ResidentKiller 源码逐项对应（key 指令模式、配置偏移 +0x10/+0x28/+0x2C、thunk-2、SizeOfImage 校验） | PASS |
| R63 | 安全闸门 ≥10 处 Fail 返回 + 写盘前回读验证 + 快照先于写盘 | PASS |
| R64 | 清除文案三语齐全（6 键 ×3） | PASS |
| R65 | 扫描目标含游戏主程序/启动器，检测与清除两任务共用 | PASS |

## 端到端实证（沙箱合成样本，算法逐行镜像）

- 合成带 kernel32 导入的 PE 按 Parite 布局感染（`.mpg` 病毒节 + 多态解码桩 + XOR 配置 + ILT/IAT 劫持）→ 清除后 **OEP / 导入名（DeleteFileA、ExitProcess）/ 文件大小逐字节精确还原**。
- 负面用例 ×2：导入名 VA 字段损坏、解码数据区指向病毒节外 → 均被闸门正确拒绝、文件不动。
- 已知边界（诚实披露）：OEP 字段单比特损坏仍会落在原节区内，结构闸门无法检测——由快照回滚与「试运行确认」提示兜底。

## 开发过程自纠错记录（透明披露）

- 端到端测试脚本本身迭代 5 次（节头位置、ImageBase 字段序、导入结构 RVA 基准、Name 在 Hint+2 处等合成样本缺陷）——**全部是测试样本构造错误，非算法/实现错误**；每处修正后重跑。
- `ReadThunkName` 的 Name 定位在评审中修正（Hint 占 2 字节，Name 在 entryRva+2）。

## 适用范围与已知局限

- 算法针对 52pojie/TeamT5 同源变体（单层简单 XOR）；TeamT5 描述的 `sub_40232C` 四轮 XOR 变体密钥运算未公开，此类文件被闸门拒绝并明确提示，绝不盲目动手。
- 真实感染样本（52pojie 附件需论坛登录）无法获取，验证基于合成样本；实机回归建议按分层增量方式执行。
- 防火墙规则删除的撤销快照仍未重建原规则（既有局限）。

## 任务总数

任务目录 24 项（修改类 14 项）；cfg [Tasks] 键集与 TaskCatalog / AppConfig 全部一致（R37/R38）。
