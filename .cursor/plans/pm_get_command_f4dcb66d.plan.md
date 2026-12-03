---
name: PM GET command
overview: 在光谱调节自动化 TCP 协议中新增同步指令 PM;GET，读取两路功率计瞬时值并回传；同步更新接口文档与 UIOperateInterleaver 命令处理。
todos:
  - id: doc-pm-get
    content: 更新 光谱调节_自动化数据接口.md：PM;GET 命令/应答/边界说明
    status: completed
  - id: impl-pm-get
    content: 在 CallBackSeverDataDeal 实现 PM;GET 读双 PM 并同步应答
    status: completed
  - id: verify-contract
    content: 核对文档与实现格式一致，确认不影响既有 TEST/DATA 流程
    status: completed
isProject: false
---

# 新增 PM;GET 功率计查询指令

> **For agentic workers:** 按任务逐步实现；改动范围小，建议本会话内联执行。

**Goal:** 自动化可通过 TCP 查询两路功率计当前读数（同步应答）。

**Architecture:** 在既有 `CallBackSeverDataDeal` 命令分发中增加 `PM;GET` 分支；即时读 PM1/PM2 原始功率（`ReadPowerAvg`，不扣归零）并用 `cltSocket.SendData` 回 `PM;PASS;…` / `PM;FAIL`。文档在第 3/4/7 节补充该同步命令契约。

**Tech Stack:** C# / .NET Framework WPF、`ClientSocket`（GB2312 + `\r\n`）、`IPowermeter`

## 协议约定（已选定）

| 项 | 约定 |
|----|------|
| 请求 | `PM;GET\r\n` |
| 成功 | `PM;PASS;{pm1};{pm2}\r\n`（单位与仪表一致，一般为 dBm；小数 `#0.000`） |
| 失败 | `PM;FAIL\r\n`（设备未就绪或读失败） |
| 语义 | **同步查询**：收到后立刻读表并应答（不像 `TEST;NOPDL` 异步扫） |
| 数值 | **原始读数**（不减 `port1830Ref`），避免未归零时无值可查；与界面实时相对功率不同 |
| apiVersion | 保持 `1.0`（仅增命令，属兼容变更） |

示例：

```text
自动化 -> OCITS: PM;GET\r\n
OCITS -> 自动化: PM;PASS;-12.345;-18.901\r\n
```

```mermaid
sequenceDiagram
  participant Auto as Automation
  participant OCITS as OperateInterleaver
  participant PM as PowerMeters
  Auto->>OCITS: PM;GET
  OCITS->>PM: ReadPowerAvg PM1/PM2
  PM-->>OCITS: raw values
  OCITS-->>Auto: PM;PASS;pm1;pm2
```

## 关键改动文件

- 修改：[doc/光谱调节_自动化数据接口.md](doc/光谱调节_自动化数据接口.md)
- 修改：[library/UIOperateInterleaver/OperateInterleaver.xaml.cs](library/UIOperateInterleaver/OperateInterleaver.xaml.cs)（`CallBackSeverDataDeal` ~912–955；复用现有 `DeviceControl.GetPowermeterByIndex` + `ReadPowerAvg`，见 `GetPowers` ~565–605）

不改 Gateway（`ITL.AutomationGateway.Api`）：同事诉求是 OCITS↔自动化直连 TCP；Gateway 可后续再加 `pm_get` 映射。

---

### Task 1: 文档补充 PM;GET

**Files:**

- Modify: `doc/光谱调节_自动化数据接口.md`

- [ ] 第 3 节命令表增加一行：`PM;GET` / 查询两路功率计瞬时值 / 同步回 `PM;PASS` 或 `PM;FAIL`
- [ ] 将「均为异步」改为：扫描类命令异步；`PM;GET`、`TEST;UV` 为同步应答
- [ ] 第 4 节增加应答表行：`PM;PASS;{pm1};{pm2}`、`PM;FAIL`，并注明原始读数、单位、格式
- [ ] 第 7 节边界：PM 未初始化或读失败 → `PM;FAIL`；不写共享目录、不发 `DATA;READY`

### Task 2: 实现命令处理

**Files:**

- Modify: `library/UIOperateInterleaver/OperateInterleaver.xaml.cs`（`CallBackSeverDataDeal`）

- [ ] 在 `splits[0]=="SNNO"` / `"TEST"` 旁增加 `splits[0]=="PM"` 且第二段为 `GET`（去掉 `\r`）
- [ ] 实现小逻辑（可内联或私有方法 `TryReadDualPowermeterRaw`）：
  - `GetPowermeterByIndex(1/2)` + `ReadPowerAvg(..., 1, false, channel)`
  - 两路均有效 → `PM;PASS;{0:#0.000};{1:#0.000}\r\n`
  - 否则 → `PM;FAIL\r\n`
- [ ] `RealtimeMsg` 记录收发；`cltSocket.SendData`；`cltSocket==null` 时只记日志不抛
- [ ] 不改扫描/`SpectrumSharePublisher` 路径

参考插入位置（现有分发）：

```912:953:library/UIOperateInterleaver/OperateInterleaver.xaml.cs
        public void CallBackSeverDataDeal(string message)
        {
            // ...
            if(splits.Length>=2)
            {
                if(splits[0]== "SNNO") { /* ... */ }
                else if(splits[0]== "TEST") { /* NOPDL/PDL/UV */ }
                // 新增: else if (splits[0] == "PM") { /* GET -> 读双 PM 并应答 */ }
            }
        }
```

### Task 3: 自检

- [ ] 对照文档：请求/应答字段与代码 `string.Format` 一致
- [ ] 无硬件时逻辑审查：空 PM → `PM;FAIL`；有 PM → 双值回传
- [ ] 确认未改动 `TEST;*` / `DATA;READY` 既有行为

## 范围外

- 不改终测模块 `UIOperateInterleaverFinalTest`
- 不强制改 AutomationGateway（非本次请求）
- 不返回扣归零后的界面相对功率