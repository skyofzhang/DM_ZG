# n8n 工作流配置指南
# 卡皮巴拉整蛊冲冲冲 - Claude ↔ Cursor ↔ Claude 自动开发流

## 文件说明

```
n8n/
├── task_queue.json      ← 全部任务定义（S01~TASK-FINAL，含Prompt和验证点）
├── workflow_import.json ← n8n 工作流导入文件（直接在 n8n 界面导入）
├── workflow_helpers.js  ← 各 Code 节点的代码片段（参考用）
├── README.md            ← 本文件
└── state/
    └── progress.json    ← 运行时自动生成，记录执行进度（支持断点续跑）
```

---

## 快速开始

### 第一步：配置环境变量

在 n8n 的 Settings → Environment Variables 中添加：

```
ANTHROPIC_API_KEY=sk-ant-xxxxx
CURSOR_API_KEY=xxxxx（Cursor Background Agent API Key）
```

### 第二步：导入工作流

1. 打开 n8n 界面（http://localhost:5678）
2. 点击右上角 **Import** 按钮
3. 选择 `workflow_import.json` 文件
4. 工作流导入后，检查各节点连接是否正确

### 第三步：配置 Cursor Background Agent

> **注意**：Cursor Background Agent API 目前在 Beta 阶段，以下为预期配置。
> 实际 API endpoint 和认证方式以 Cursor 官方文档为准。

**「调用 Cursor Background Agent」节点配置**：
- URL：`https://api.cursor.sh/v1/agents/background`（或实际 API 地址）
- Header: `Authorization: Bearer {CURSOR_API_KEY}`

**Cursor 需要在完成后调用以下 Webhook**：
```
POST http://localhost:5678/webhook/cursor-complete
Content-Type: application/json

{
  "taskId": "S01",
  "message": "TASK COMPLETE: S01",
  "status": "success"
}
```

### 第四步：配置 Claude API

「调用 Claude API 验证」节点已预置 Anthropic API 配置，确认：
- Header: `x-api-key: {{ $env.ANTHROPIC_API_KEY }}`
- Model: `claude-opus-4-5`（可改为 `claude-3-5-sonnet-20241022` 节省成本）

### 第五步：运行工作流

1. 点击 **Execute Workflow** 按钮启动
2. 工作流将自动按依赖顺序执行所有任务
3. 每个任务：Cursor 实现 → Claude 验证 → PASS继续 / FAIL重试

---

## 工作流逻辑图

```
手动启动
    ↓
初始化任务队列（读取 task_queue.json + state/progress.json）
    ↓
获取下一个任务（按依赖顺序，跳过已完成）
    ↓
有待执行任务？
  ├─ YES → 构建 Cursor Prompt
  │           ↓
  │         调用 Cursor Background Agent API
  │           ↓
  │         等待 Cursor 完成 Webhook 回调
  │           ↓
  │         构建 Claude 验证 Prompt（读取文件内容 + 验证点）
  │           ↓
  │         调用 Claude API（Anthropic）
  │           ↓
  │         解析 PASS/FAIL（更新 progress.json）
  │           ↓
  │         验证通过？
  │           ├─ PASS → 回到「获取下一个任务」（循环）
  │           └─ FAIL → 还可以重试？
  │                       ├─ YES（< maxRetries）→ 回到「构建 Cursor Prompt」重试
  │                       └─ NO（>= maxRetries）→ 错误通知（人工介入）
  │
  └─ NO → 全部完成通知 🎉
```

---

## 任务执行顺序

```
S01 ──────────────────────────────────────────────┐
S03 ─────────────────────────────────────────┐    │
S05 ────────────────────────────────────┐    │    │
S06 ───────────────────────────────┐    │    │    │
                                   ↓    ↓    ↓    ↓
S02 ← (依赖S01)              S04 ← (依赖S01+S02+S03)
                                   ↓
S07 ← (依赖S01~S06，服务端完成)

U01 ──────────┐
U02 ──────┐   │
          ↓   ↓
U03 ← (依赖U01)
U04 ← (依赖U01+U03)
          ↓
U05 ← (依赖U04)
U06 ← (依赖U04)
U07 ← (依赖U04+U06)
U08 ← (依赖U05)
U09（无依赖，可提前）
U10 ← (依赖U05)

U11~U22 ← (大部分依赖U04，可并行)

U23 ← (依赖U05~U11)
U24 ← (依赖所有Unity任务，编译修复)
U25 ← (依赖S01~S07+U24，联调验证)
TASK-FINAL ← (依赖U25，最终验证)
```

---

## 手动控制说明

### 跳过某个任务
编辑 `state/progress.json`，将对应任务 status 改为 `completed`：
```json
{
  "S01": { "status": "completed", "retries": 0 },
  "S02": { "status": "pending", "retries": 0 }
}
```

### 重试失败的任务
将 progress.json 中该任务的 retries 重置为 0：
```json
{
  "S04": { "status": "pending", "retries": 0 }
}
```

### 从头开始
删除 `state/progress.json` 文件，重启工作流。

### 仅运行某个任务
将 progress.json 中其他任务设为 `completed`，目标任务设为 `pending`。

---

## Cursor Background Agent API 替代方案

如果 Cursor Background Agent API 不可用，有两种替代方式：

### 方案A：手动粘贴 + Webhook 触发

1. 删除「调用 Cursor Background Agent」节点
2. 在「构建 Cursor Prompt」后加一个 **Stop and Wait** 节点
3. n8n 暂停，显示 Cursor Prompt
4. 手动将 Prompt 粘贴到 Cursor，等待完成
5. Cursor 完成后，手动 POST 到 Webhook 继续工作流：
   ```bash
   curl -X POST http://localhost:5678/webhook/cursor-complete \
     -H "Content-Type: application/json" \
     -d '{"taskId":"S01","status":"success"}'
   ```

### 方案B：使用 Claude Code CLI

将「调用 Cursor Background Agent」节点替换为 Execute Command 节点：
```bash
cd E:\AIProject\DM_ZG && claude -p "{{ $json.prompt }}" --allowedTools Edit,Write,Bash
```

---

## 验证节点说明

Claude 验证 Prompt 结构：
- 读取对应文件的实际内容（最多6000字符/文件）
- 逐一检查验证点
- 最终必须输出 `PASS` 或 `FAIL:[原因]`

验证使用的 Claude 模型：`claude-opus-4-5`
- 可改为 `claude-3-5-sonnet-20241022` 降低成本（速度更快）
- TASK-FINAL 建议用 `claude-opus-4-5` 保证准确性

---

## 常见问题

**Q: 工作流一直等待 Webhook，Cursor 没有回调怎么办？**
A: 使用手动触发方式（见方案A），或检查 Cursor API 是否支持 callback_url 参数。

**Q: Claude 验证频繁 FAIL，但代码看起来是对的？**
A: 可能是文件被截断导致验证不完整。检查 workflow_helpers.js 中截断长度设置，适当增大（默认6000字符）。

**Q: 如何监控进度？**
A: 查看 `E:\AIProject\DM_ZG\n8n\state\progress.json`，或在 n8n 界面查看执行历史。

**Q: S01~S07 和 U01~U04 可以并行吗？**
A: 可以！在 n8n 中将服务端分支和 Unity 协议层分支并行执行，然后在 S07 和 U04 完成后汇聚到 U05。
