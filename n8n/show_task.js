/**
 * show_task.js
 * 输出下一个待执行任务的 Cursor Prompt（含现有文件内容 + 验证清单）
 * 用法：node show_task.js
 */
const fs = require('fs');
const path = require('path');

const BASE = 'E:\\AIProject\\DM_ZG';
const QUEUE_FILE = path.join(__dirname, 'task_queue.json');
const PROGRESS_FILE = path.join(__dirname, 'state', 'progress.json');

// ── 读取数据 ──────────────────────────────────────────────────────────────────
const { tasks, projectDir } = JSON.parse(fs.readFileSync(QUEUE_FILE, 'utf8'));
let progress = {};
try { progress = JSON.parse(fs.readFileSync(PROGRESS_FILE, 'utf8')); } catch (_) {}

// 合并进度
const updatedTasks = tasks.map(t => ({
  ...t,
  status: progress[t.id] ? progress[t.id].status : (t.status || 'pending'),
  retries: progress[t.id] ? progress[t.id].retries : 0
}));

const taskById = {};
updatedTasks.forEach(t => { taskById[t.id] = t; });

// ── 找下一个可执行任务 ────────────────────────────────────────────────────────
const completedIds = new Set(updatedTasks.filter(t => t.status === 'completed').map(t => t.id));
const pendingTasks = updatedTasks.filter(t => t.status === 'pending');
const totalPending = pendingTasks.length;
const totalDone = updatedTasks.filter(t => t.status === 'completed').length;

const nextTask = updatedTasks.find(t => {
  if (t.status !== 'pending') return false;
  if (!t.deps || t.deps.length === 0) return true;
  return t.deps.every(dep => completedIds.has(dep));
});

if (!nextTask) {
  if (totalPending === 0) {
    console.log('🎉 所有任务已完成！');
  } else {
    console.log('⚠️ 没有可执行任务（依赖未满足）');
    console.log('待处理：', pendingTasks.map(t => t.id + '[deps:' + t.deps.join(',') + ']').join(', '));
    console.log('已完成：', [...completedIds].join(', '));
  }
  process.exit(0);
}

// ── 读取现有文件内容 ──────────────────────────────────────────────────────────
const fullPath = path.join(BASE, nextTask.file);
let fileSection = '[文件不存在，需要新建]';
try {
  if (fs.existsSync(fullPath)) {
    const stat = fs.statSync(fullPath);
    if (stat.isFile()) {
      const raw = fs.readFileSync(fullPath, 'utf8');
      const ext = path.extname(nextTask.file).slice(1) || 'text';
      fileSection = raw.length > 30000
        ? '```' + ext + '\n' + raw.slice(0, 30000) + '\n...(内容已截断，Cursor 可查看完整文件)\n```'
        : '```' + ext + '\n' + raw + '\n```';
    } else if (stat.isDirectory()) {
      fileSection = '[目录，无需提供内容]';
    }
  }
} catch (e) {
  fileSection = '[读取失败: ' + e.message + ']';
}

// ── 构建验证清单 ──────────────────────────────────────────────────────────────
const checklist = (nextTask.validateChecklist || [])
  .map((item, i) => (i + 1) + '. ' + item)
  .join('\n');

// ── 输出 ──────────────────────────────────────────────────────────────────────
const bar = '═'.repeat(60);
console.log('\n' + bar);
console.log('  任务 ' + nextTask.id + '  [' + totalDone + '/' + updatedTasks.length + ' 已完成，剩余 ' + totalPending + ' 个]');
console.log('  ' + nextTask.title);
console.log(bar);
console.log('文件：' + fullPath);
if (nextTask.deps && nextTask.deps.length > 0) {
  const depStatus = nextTask.deps.map(d => d + (completedIds.has(d) ? '✅' : '⏳')).join(' ');
  console.log('依赖：' + depStatus);
}
console.log('');
console.log('━━━ 复制以下内容到 Cursor Agent ━━━');
console.log('');
console.log(nextTask.cursorPrompt);
console.log('');
console.log('━━━ 现有文件内容（供参考）━━━');
console.log('');
console.log(fileSection);
console.log('');
console.log('━━━ 验证清单（你的实现必须满足全部条件）━━━');
console.log('');
console.log(checklist);
console.log('');
console.log('完成后请在 Claude 对话输入 "done"');
console.log(bar + '\n');
