# 审查第 5 轮：BitDefender 官方工具反汇编交叉验证与算法对齐（2027-01-01）

## 背景与样本获取过程

本轮应「网上找样本」指令执行。结论：**真实 Parite 感染样本在所有免登录渠道均不可得**
（MalwareBazaar / VirusShare / VX-Underground / archive.org / Zenodo / HuggingFace /
GitHub 十余个样本合集仓库逐一排查，全部需账号或已失效）。但过程从 GitHub 中文应急
工具集（pj209/Src-Toolset）获得了**三个官方专杀工具本体**（均 UPX 壳，已卸壳静态分析）：

| 文件 | 卸壳后身份 |
|---|---|
| antiparite-en.bin (59KB) | **BitDefender - Parite Removal Tool**（字符串 `Win32.Parite.A-C`、`Infected/Cleaned/Unable to be cleaned`） |
| avast.bin (407KB) | Avast CleanerPack（aswClnr.exe） |
| ClnPinfi.bin (345KB) | Symantec 系 Pinfi 清理工具 |

## 官方算法反汇编结论（antiparite-en，.text 0x403D8E 检测 / 0x403F82 修复）

- **检测**：最后一节 `Characteristics == 0xE0000020`（RWX）且节名 `Name[4] ∈ {0x06,0x07,0x09}`
  （病毒节标记字节）→ 读取病毒节 raw（≤16KB）→ Imm32 扫描（`(b&0xF0)==0xB0 || b==0x68`）
  → 病毒节 `[0x0A,0x60)` 内找 `0x75 xx`（xx>0xD0 回跳 jne）→ 跳过 0x90 → 滑动 XOR key
  解密（≤2 字节回退）解出 `0xE8` call → 解密 call 目标处 0x50 字节做 hash → 按
  `0xC8E79644 / 0xB2740F34 / 0x6D9C9C20` 区分变种 A/B/C。
- **修复**：配置块以 call 为基准，XOR key 解码：
  `OEP@+0x0C`、`劫持数组#1 文件偏移@+0x2C`、`原值对@+0x30/+0x34`、
  `劫持数组#2 文件偏移@+0x38`、`原值对@+0x3C/+0x40`；
  **原值逐字写回**（无任何 ±2 调整）→ seek `e_lfanew+0x28` 写 OEP → 病毒节 raw 清零
  （保留节头，不清零节头、不减节）。
- **变种 C**：OEP 字段经 v1/v3 字节交错派生密钥二次加密（`sub_40232C` 同源结论）。
- TeamT5 博客 dump（base=call 0x00419020）与官方布局**完全吻合**：
  `+0x2C=0x1AEC`（写回偏移）、`+0x30=0x2B4A / +0x34=0x2AE0`（TeamT5 标注的 imp1/imp2
  即原值对）。

## 发现的缺陷（本轮核心产出）

旧实现按 52pojie 公开描述（帖子完整源码在论坛附件中，需登录未获取）把配置
`+0x28/+0x2C` 解读为「原导入名 Name RVA」并做 `imp-2` 回写。与官方反汇编对照后判定：
该解读**字段错位**（+0x2C 实为劫持数组文件偏移、+0x30 才是原值），真实样本上
ImpVa < ImageBase 闸门会拒绝——安全（绝不改坏文件）但清除功能失效。旧 e2e 合成样本
按同一假设构造，属于**自引用验证**，掩盖了该缺陷。

## 修复内容（SecurityTasks.cs）

| 项 | 旧 | 新（官方语义） |
|---|---|---|
| 配置定位 | 第二条 imm32 指向数据区 | `FindDecoderCall`：0x75 xx 回跳 + 0x90 填充 + 滑动 XOR 解出 0xE8 |
| OEP | data+0x10 | call+0x0C |
| thunk 原值 | +0x28/+0x2C 当 Name RVA，写回 imp−2 | call+0x30/+0x34（#1）、call+0x3C/+0x40（#2）当 IMAGE_IMPORT_BY_NAME 结构 RVA，**逐字写回** |
| 劫持位置 | 运行时检测后盲写两数组 | 配置偏移与运行时检测**双重比对**，不匹配即拒绝 |
| 节头/SizeOfImage/截断 | 保留（比官方更彻底，无冲突） | 保留 |
| 变种 C | 闸门拒绝 | 闸门拒绝（偏移一致性闸门自然拦截），维持不盲修 |

## 回归验证（全部通过）

| 验证 | 结果 |
|---|---|
| Roslyn 全量编译（net40 引用程序集） | exit 0 |
| 审查矩阵 65 项（R62 断言重写为官方语义，并新增「旧 imp-2 语义已移除」反向断言） | 65/65 PASS |
| e2e 4/4：字节级精确还原（新增 `result == clean` 全文件断言，强于旧版仅尺寸断言） | PASS |
| e2e 负面 ×3：v1 字段损坏 / off1 偏移不一致 / 回跳指令改形 → 全部闸门拒绝 | PASS |

## 诚实披露与已知局限

- 本轮缺陷由「官方工具反汇编」这一独立证据源发现——旧审查矩阵 R62 是按旧语义写的
  自引用断言，对此盲视。教训已吸收：**断言必须锚定外部权威实现，不能只锚定自身文档**。
- 真实野生感染样本仍未获取：对齐基于官方工具反汇编（权威但静态）；实机验证仍建议
  分层增量执行。
- 变种 C（交错密钥）维持拒绝策略；官方 hash 识别逻辑（0x50 字节 hash 算法未逆向）
  未引入。
- BitDefender 官方修复不清零节头/不减节，本工具更彻底（多步操作均有闸门与回读验证），
  两方案差异已记录，保留现做法。
- Imm32 启发式：本工具 `(b&0xB0)==0xB0` 是官方 `(b&0xF0)==0xB0` 的超集，由后续
  0xE8 解密验证兜底，保持不变。
