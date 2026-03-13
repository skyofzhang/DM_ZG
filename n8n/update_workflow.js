/**
 * 更新 workflow_import.json：
 * 1. 构建 Cursor Prompt：加入现有文件内容 + 验证清单
 * 2. 构建 Claude 验证 Prompt：加强歧义说明，防止误判
 * 3. 全部完成通知：美化输出
 * 4. 获取下一个任务：保留级联失败逻辑
 */
const fs = require('fs');
const path = require('path');

const wfPath = path.join(__dirname, 'workflow_import.json');
const wf = JSON.parse(fs.readFileSync(wfPath, 'utf8'));

// ── 1. 构建 Cursor Prompt：加入文件内容 + 验证清单 ──────────────────────────────
const buildPromptNode = wf.nodes.find(n => n.name === '构建 Cursor Prompt');
if (!buildPromptNode) { console.error('Node not found: 构建 Cursor Prompt'); process.exit(1); }

buildPromptNode.parameters.jsCode = `const fs = require('fs');
const path = require('path');

const { currentTask, tasks, projectDir } = $json;
if (!currentTask) throw new Error('没有当前任务');

const { id, file, cursorPrompt, validateChecklist } = currentTask;

// 读取现有文件内容（最多10000字符）
const fullPath = path.join(projectDir, file);
let fileContextSection = '\\n\\n[目标文件不存在，需要新建]';
try {
  if (fs.existsSync(fullPath)) {
    const stat = fs.statSync(fullPath);
    if (stat.isFile()) {
      const raw = fs.readFileSync(fullPath, 'utf8');
      const preview = raw.length > 10000
        ? raw.slice(0, 10000) + '\\n...(文件过长已截断，可用 Read 工具查看完整内容)'
        : raw;
      fileContextSection = '\\n\\n===== 现有文件内容（请基于此修改，保留已正确的部分）=====\\n\`\`\`\\n' + preview + '\\n\`\`\`';
    }
  }
} catch(e) {
  fileContextSection = '\\n\\n[读取文件失败: ' + e.message + ']';
}

// 构建验证清单说明
const checklistStr = (validateChecklist || [])
  .map((item, i) => (i + 1) + '. ' + item)
  .join('\\n');

// 最终 Prompt = 原始需求 + 现有文件 + 验证清单
const prompt = cursorPrompt
  + fileContextSection
  + '\\n\\n===== 验证清单（你的代码必须满足以下全部条件）=====\\n'
  + checklistStr
  + '\\n\\n完成后请明确输出：TASK COMPLETE: ' + id;

return [{
  json: {
    taskId: id,
    taskTitle: currentTask.title,
    taskFile: file,
    prompt,
    currentTask,
    tasks,
    projectDir
  }
}];`;

console.log('✅ 构建 Cursor Prompt updated, code length:', buildPromptNode.parameters.jsCode.length);

// ── 2. 构建 Claude 验证 Prompt：加强歧义说明 ────────────────────────────────────
const validatePromptNode = wf.nodes.find(n => n.name === '构建 Claude 验证 Prompt');
if (!validatePromptNode) { console.error('Node not found: 构建 Claude 验证 Prompt'); process.exit(1); }

validatePromptNode.parameters.jsCode = `const fs = require('fs');
const path = require('path');

const buildCursorNode = $('构建 Cursor Prompt').first().json;
const { currentTask, tasks, projectDir } = buildCursorNode;

// 读取验证文件内容
const fileContents = {};
for (const filePath of (currentTask.validateFiles || [])) {
  const fullPath = path.join(projectDir, filePath);
  try {
    if (fs.existsSync(fullPath)) {
      const stat = fs.statSync(fullPath);
      if (stat.isDirectory()) {
        fileContents[filePath] = '[目录] ' + fs.readdirSync(fullPath).join(', ');
      } else {
        const content = fs.readFileSync(fullPath, 'utf8');
        fileContents[filePath] = content.length > 8000
          ? content.substring(0, 8000) + '\\n...(内容已截断)'
          : content;
      }
    } else {
      fileContents[filePath] = '[文件不存在]';
    }
  } catch(e) {
    fileContents[filePath] = '[读取失败: ' + e.message + ']';
  }
}

const checklistStr = (currentTask.validateChecklist || [])
  .map((item, i) => (i+1) + '. ' + item)
  .join('\\n');

const fileSection = Object.entries(fileContents)
  .map(([file, content]) => '### ' + file + '\\n\`\`\`\\n' + content + '\\n\`\`\`')
  .join('\\n\\n');

const prompt = '请验证以下文件是否符合要求：\\n\\n'
  + '任务ID：' + currentTask.id + '\\n'
  + '任务描述：' + currentTask.title + '\\n\\n'
  + '## 待验证文件内容\\n\\n'
  + fileSection + '\\n\\n'
  + '## 验证点（逐一检查）\\n\\n'
  + checklistStr + '\\n\\n'
  + '## 重要验证说明（防止误判）\\n\\n'
  + '1. 区分"计算"与"字段声明"：若验证点说"不存在X计算"，字段初始化 this.X=0 是允许的，只有存在真正的计算逻辑（如 X=Math.tanh(y)*z）才算不通过\\n'
  + '2. 若验证点说"字段/方法存在"，只需代码中包含该字段声明或函数定义即可\\n'
  + '3. 验证时以代码实际内容为准，不要推断意图\\n'
  + '4. 宽松原则：只有明确违反要求才判FAIL，模糊情况判PASS\\n\\n'
  + '## 输出格式\\n\\n'
  + '对每个验证点输出 PASS 或 FAIL:[原因]\\n\\n'
  + '**最终结论必须在回复末尾单独一行，格式严格如下：**\\n'
  + 'PASS\\n'
  + '或\\n'
  + 'FAIL:[第一个失败验证点的编号和原因]';

return [{
  json: {
    claudePrompt: prompt,
    taskId: currentTask.id,
    currentTask,
    tasks,
    projectDir
  }
}];`;

console.log('✅ 构建 Claude 验证 Prompt updated, code length:', validatePromptNode.parameters.jsCode.length);

// ── 3. 获取下一个任务：保留级联失败逻辑（已在上次更新中设置）──────────────────
const getNextNode = wf.nodes.find(n => n.name === '获取下一个任务');
if (getNextNode) {
  console.log('✅ 获取下一个任务 (cascade logic already in place)');
}

// ── 4. 全部完成通知 ────────────────────────────────────────────────────────────
const doneNode = wf.nodes.find(n => n.name === '全部完成通知');
if (doneNode) {
  doneNode.parameters.jsCode = `const { tasks, projectDir } = $json;
const allTasks = tasks || [];
const completed = allTasks.filter(t => t.status === 'completed').map(t => t.id);
const failed = allTasks.filter(t => t.status === 'failed').map(t => t.id + '(x' + t.retries + ')');
console.log('========================================');
console.log('工作流全部执行完毕！');
console.log('完成(' + completed.length + '):', completed.join(', '));
console.log('失败/跳过(' + failed.length + '):', failed.join(', '));
console.log('========================================');
return [{ json: { type: 'done', completed, failed, completedCount: completed.length, failedCount: failed.length, projectDir } }];`;
  console.log('✅ 全部完成通知 updated');
}

// ── 5. 保存 ────────────────────────────────────────────────────────────────────
fs.writeFileSync(wfPath, JSON.stringify(wf, null, 2));
console.log('✅ workflow_import.json saved');
