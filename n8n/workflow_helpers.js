/**
 * n8n Code 节点辅助函数集
 * 复制对应片段到 n8n Code 节点中使用
 *
 * 工作流节点顺序：
 * 1. Manual Trigger
 * 2. Initialize Queue        ← 初始化任务状态
 * 3. Get Next Task           ← 取下一个待执行任务
 * 4. Route Task              ← IF: 有任务? / 全部完成?
 * 5. Build Cursor Prompt     ← 构建给 Cursor 的 Prompt
 * 6. Call Cursor Agent       ← HTTP POST to Cursor Background Agent API
 * 7. Wait for Completion     ← Webhook 等待 "TASK COMPLETE: {id}"
 * 8. Build Claude Prompt     ← 读取文件 + 构建验证 Prompt
 * 9. Call Claude API         ← HTTP POST to Anthropic API
 * 10. Parse Result           ← 解析 PASS/FAIL
 * 11. IF PASS → Get Next Task（循环）
 *     IF FAIL → Increment Retry → IF retry < maxRetries → Build Cursor Prompt（重试）
 *                                  ELSE → Error Notify
 * 12. All Done Notify
 */

// ============================================================
// 节点 2: Initialize Queue
// ============================================================
const INIT_QUEUE_CODE = `
// 从文件读取 task_queue.json
const fs = require('fs');
const path = require('path');

const queuePath = 'E:\\\\AIProject\\\\DM_ZG\\\\n8n\\\\task_queue.json';
const stateDir = 'E:\\\\AIProject\\\\DM_ZG\\\\n8n\\\\state';
const statePath = path.join(stateDir, 'progress.json');

// 确保 state 目录存在
if (!fs.existsSync(stateDir)) {
  fs.mkdirSync(stateDir, { recursive: true });
}

let taskQueue;
try {
  taskQueue = JSON.parse(fs.readFileSync(queuePath, 'utf8'));
} catch (e) {
  throw new Error('无法读取 task_queue.json: ' + e.message);
}

// 检查是否有已有进度文件（支持断点续跑）
let progress = {};
if (fs.existsSync(statePath)) {
  try {
    progress = JSON.parse(fs.readFileSync(statePath, 'utf8'));
    console.log('发现已有进度，继续上次执行');
  } catch(e) {
    console.log('进度文件损坏，重新开始');
  }
}

// 将进度合并到任务队列
const tasks = taskQueue.tasks.map(t => ({
  ...t,
  status: progress[t.id]?.status || t.status,
  retries: progress[t.id]?.retries || t.retries
}));

// 保存初始化后的进度
const progressData = {};
tasks.forEach(t => { progressData[t.id] = { status: t.status, retries: t.retries }; });
fs.writeFileSync(statePath, JSON.stringify(progressData, null, 2));

return [{
  json: {
    tasks,
    projectDir: taskQueue.projectDir,
    totalTasks: tasks.length,
    pendingCount: tasks.filter(t => t.status === 'pending').length,
    completedCount: tasks.filter(t => t.status === 'completed').length
  }
}];
`;

// ============================================================
// 节点 3: Get Next Task
// ============================================================
const GET_NEXT_TASK_CODE = `
const fs = require('fs');
const statePath = 'E:\\\\AIProject\\\\DM_ZG\\\\n8n\\\\state\\\\progress.json';

const { tasks, projectDir } = $json;

// 读取最新进度
let progress = {};
try {
  progress = JSON.parse(fs.readFileSync(statePath, 'utf8'));
} catch(e) {}

// 合并最新进度
const updatedTasks = tasks.map(t => ({
  ...t,
  status: progress[t.id]?.status || t.status,
  retries: progress[t.id]?.retries || t.retries
}));

// 找下一个可执行的任务
// 规则：status=pending，且所有依赖都已 completed
const completedIds = new Set(updatedTasks.filter(t => t.status === 'completed').map(t => t.id));

const nextTask = updatedTasks.find(t => {
  if (t.status !== 'pending') return false;
  if (!t.deps || t.deps.length === 0) return true;
  return t.deps.every(dep => completedIds.has(dep));
});

if (!nextTask) {
  const allDone = updatedTasks.every(t => t.status === 'completed');
  return [{
    json: {
      hasTask: false,
      allDone,
      message: allDone ? '🎉 所有任务已完成！' : '⚠️ 没有可执行的任务（可能存在依赖死锁）',
      tasks: updatedTasks,
      projectDir
    }
  }];
}

return [{
  json: {
    hasTask: true,
    allDone: false,
    currentTask: nextTask,
    tasks: updatedTasks,
    projectDir
  }
}];
`;

// ============================================================
// 节点 5: Build Cursor Prompt
// ============================================================
const BUILD_CURSOR_PROMPT_CODE = `
const { currentTask, tasks, projectDir } = $json;

if (!currentTask) {
  throw new Error('没有当前任务');
}

// 构建完整的 Cursor 提示词
const prompt = currentTask.cursorPrompt;

return [{
  json: {
    taskId: currentTask.id,
    taskTitle: currentTask.title,
    taskFile: currentTask.file,
    prompt,
    currentTask,
    tasks,
    projectDir
  }
}];
`;

// ============================================================
// 节点 6: Call Cursor Agent - HTTP Request 配置
// ============================================================
const CURSOR_API_CONFIG = `
HTTP Request 节点配置：
- Method: POST
- URL: https://api.cursor.sh/v1/agents/background
  (注意：实际 URL 以 Cursor 官方文档为准)

- Headers:
  Authorization: Bearer {{$env.CURSOR_API_KEY}}
  Content-Type: application/json

- Body (JSON):
{
  "model": "claude-opus-4",
  "instructions": "{{$json.prompt}}",
  "workspace": "E:\\\\AIProject\\\\DM_ZG",
  "callback_url": "http://localhost:5678/webhook/cursor-complete",
  "timeout": 300
}

- Response: 存储 agentId 供后续追踪
`;

// ============================================================
// 节点 7: Wait for Completion - Webhook 节点配置
// ============================================================
const WEBHOOK_CONFIG = `
Webhook 节点配置：
- HTTP Method: POST
- Path: cursor-complete
- Response Mode: Last Node

Cursor 完成时应调用：
POST http://localhost:5678/webhook/cursor-complete
{
  "taskId": "S01",
  "message": "TASK COMPLETE: S01",
  "status": "success"
}

注意：如果 Cursor Background Agent API 不支持 callback，
可改用 Wait 节点 + 轮询方式，或手动触发 Webhook。
`;

// ============================================================
// 节点 8: Build Claude Prompt
// ============================================================
const BUILD_CLAUDE_PROMPT_CODE = `
const fs = require('fs');
const path = require('path');

const { currentTask, tasks, projectDir } = $json;

// 读取需要验证的文件内容
const fileContents = {};
for (const filePath of (currentTask.validateFiles || [])) {
  const fullPath = path.join(projectDir, filePath);
  try {
    if (fs.existsSync(fullPath)) {
      const stat = fs.statSync(fullPath);
      if (stat.isDirectory()) {
        // 目录：列出文件
        fileContents[filePath] = '[目录] ' + fs.readdirSync(fullPath).join(', ');
      } else {
        // 文件：读取内容（最多5000字符）
        const content = fs.readFileSync(fullPath, 'utf8');
        fileContents[filePath] = content.length > 5000
          ? content.substring(0, 5000) + '\\n...(内容已截断)'
          : content;
      }
    } else {
      fileContents[filePath] = '[文件不存在]';
    }
  } catch(e) {
    fileContents[filePath] = '[读取失败: ' + e.message + ']';
  }
}

// 构建验证 Prompt
const checklistStr = (currentTask.validateChecklist || [])
  .map((item, i) => \`\${i+1}. \${item}\`)
  .join('\\n');

const fileSection = Object.entries(fileContents)
  .map(([file, content]) => \`### \${file}\\n\\\`\\\`\\\`\\n\${content}\\n\\\`\\\`\\\`\`)
  .join('\\n\\n');

const prompt = \`请验证以下文件是否符合要求：

任务ID：\${currentTask.id}
任务描述：\${currentTask.title}

## 待验证文件内容

\${fileSection}

## 验证点（逐一检查）

\${checklistStr}

## 输出格式

对每个验证点输出 ✅ PASS 或 ❌ FAIL:[原因]

最终结论必须是以下之一（单独一行）：
PASS
FAIL:[第一个失败原因的简短说明]\`;

return [{
  json: {
    taskId: currentTask.id,
    claudePrompt: prompt,
    currentTask,
    tasks,
    projectDir
  }
}];
`;

// ============================================================
// 节点 9: Call Claude API - HTTP Request 配置
// ============================================================
const CLAUDE_API_CONFIG = `
HTTP Request 节点配置：
- Method: POST
- URL: https://api.anthropic.com/v1/messages

- Headers:
  x-api-key: {{$env.ANTHROPIC_API_KEY}}
  anthropic-version: 2023-06-01
  Content-Type: application/json

- Body (JSON):
{
  "model": "claude-opus-4-5",
  "max_tokens": 2048,
  "messages": [
    {
      "role": "user",
      "content": "{{$json.claudePrompt}}"
    }
  ]
}
`;

// ============================================================
// 节点 10: Parse Result
// ============================================================
const PARSE_RESULT_CODE = `
const fs = require('fs');
const statePath = 'E:\\\\AIProject\\\\DM_ZG\\\\n8n\\\\state\\\\progress.json';

// 解析 Claude API 响应
const claudeResponse = $json;
const taskId = $('Build Claude Prompt').first().json.taskId;
const currentTask = $('Build Claude Prompt').first().json.currentTask;
const tasks = $('Build Claude Prompt').first().json.tasks;
const projectDir = $('Build Claude Prompt').first().json.projectDir;

// 提取回复文本
let responseText = '';
try {
  responseText = claudeResponse.content[0].text || '';
} catch(e) {
  responseText = JSON.stringify(claudeResponse);
}

// 判断 PASS/FAIL
const lines = responseText.split('\\n').map(l => l.trim()).filter(Boolean);
let finalResult = 'FAIL:无法解析验证结果';

for (const line of lines.reverse()) { // 从最后往前找最终结论
  if (line === 'PASS') {
    finalResult = 'PASS';
    break;
  }
  if (line.startsWith('FAIL:') || line === 'FAIL') {
    finalResult = line.startsWith('FAIL:') ? line : 'FAIL:未说明原因';
    break;
  }
}

const isPassed = finalResult === 'PASS';

// 更新进度文件
let progress = {};
try { progress = JSON.parse(fs.readFileSync(statePath, 'utf8')); } catch(e) {}

if (isPassed) {
  progress[taskId] = { status: 'completed', retries: currentTask.retries || 0 };
  console.log(\`✅ TASK \${taskId} PASSED\`);
} else {
  const newRetries = (currentTask.retries || 0) + 1;
  progress[taskId] = { status: 'pending', retries: newRetries };
  console.log(\`❌ TASK \${taskId} FAILED (retry \${newRetries}/\${currentTask.maxRetries}): \${finalResult}\`);
}

fs.writeFileSync(statePath, JSON.stringify(progress, null, 2));

// 更新 tasks 中当前任务的状态
const updatedTasks = tasks.map(t => {
  if (t.id === taskId) {
    return {
      ...t,
      status: isPassed ? 'completed' : 'pending',
      retries: isPassed ? t.retries : (t.retries + 1)
    };
  }
  return t;
});

return [{
  json: {
    taskId,
    isPassed,
    finalResult,
    fullResponse: responseText,
    currentTask: updatedTasks.find(t => t.id === taskId),
    tasks: updatedTasks,
    projectDir,
    retries: progress[taskId]?.retries || 0,
    maxRetries: currentTask.maxRetries
  }
}];
`;

// ============================================================
// 节点 11a: Check Retry (IF 节点条件)
// ============================================================
const CHECK_RETRY_CONDITION = `
IF 节点配置：
条件1（去 Get Next Task）：
  {{$json.isPassed}} === true

条件2（重试 / 报错）：
  {{$json.isPassed}} === false AND {{$json.retries}} < {{$json.maxRetries}}
  → 输出到 Build Cursor Prompt（重试）

条件3（超过最大重试）：
  {{$json.isPassed}} === false AND {{$json.retries}} >= {{$json.maxRetries}}
  → 输出到 Error Notify
`;

// ============================================================
// 节点 12: All Done / Error Notify
// ============================================================
const NOTIFY_CODE = `
// 可接微信企业号/钉钉/飞书 Webhook
const isDone = $json.allDone;
const taskId = $json.taskId || 'unknown';

let message;
if (isDone) {
  message = '🎉 卡皮巴拉整蛊冲冲冲 - 所有任务完成！';
} else {
  message = \`❌ 任务 \${taskId} 失败超过最大重试次数，需人工介入\\n原因：\${$json.finalResult}\`;
}

console.log(message);

return [{
  json: { message, timestamp: new Date().toISOString() }
}];
`;

module.exports = {
  INIT_QUEUE_CODE,
  GET_NEXT_TASK_CODE,
  BUILD_CURSOR_PROMPT_CODE,
  BUILD_CLAUDE_PROMPT_CODE,
  PARSE_RESULT_CODE,
  CURSOR_API_CONFIG,
  WEBHOOK_CONFIG,
  CLAUDE_API_CONFIG,
  CHECK_RETRY_CONDITION,
  NOTIFY_CODE
};
