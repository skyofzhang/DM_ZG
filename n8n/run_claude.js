#!/usr/bin/env node
/**
 * n8n Code 节点辅助脚本
 * 用法：node run_claude.js <prompt-file> [project-dir]
 *
 * 从文件读取 prompt，调用 claude CLI，输出结果到 stdout。
 *
 * 存在的原因：n8n 的 spawnSync 无法直接调用 .cmd 文件（EINVAL），
 * 所以把调用逻辑放到这个普通 Node.js 脚本里，由 spawnSync('node', [...]) 调用。
 *
 * 关键：prompt 通过 stdin 管道传入 claude（不作为 -p 参数），
 * 避免 shell: true 模式下特殊字符（引号、&、| 等）破坏命令行解析。
 */

const { spawnSync } = require('child_process');
const fs = require('fs');
const path = require('path');

const promptFile = process.argv[2];
const projectDir = process.argv[3] || 'E:\\AIProject\\DM_ZG';

// 调试日志文件（写到 TEMP 目录，方便排查）
const logFile = path.join(
  process.env.TEMP || process.env.TMP || 'C:\\Temp',
  'run_claude_debug.log'
);

function log(msg) {
  const line = '[' + new Date().toISOString() + '] ' + msg + '\n';
  try { fs.appendFileSync(logFile, line); } catch (_) {}
  process.stderr.write(msg + '\n');
}

if (!promptFile) {
  log('Usage: node run_claude.js <prompt-file> [project-dir]');
  process.exit(1);
}

let prompt;
try {
  prompt = fs.readFileSync(promptFile, 'utf8');
} catch (e) {
  log('Failed to read prompt file: ' + e.message);
  process.exit(1);
}

log('[run_claude] projectDir=' + projectDir + ' promptLen=' + prompt.length);

// 使用 Windows 8.3 短路径，避免路径中的空格导致 shell 解析失败
const claudeCmd = 'D:\\PROGRA~1\\nodejs\\NODE_G~1\\claude.cmd';

// 关键修复：
//   - 不把 prompt 作为 -p 参数传入（shell: true 下特殊字符会破坏命令）
//   - 改用 input: prompt 通过 stdin 管道传递
//   - claude CLI 支持 -p 无文本时从 stdin 读取 prompt
//   - 显式清除 CLAUDECODE，防止"嵌套会话"检测误拦截
//   - 保留 ANTHROPIC_API_KEY：Pro OAuth 达到每日限额时切换到 API Key 计费模式
const env = Object.assign({}, process.env, { CLAUDECODE: '' });
delete env.ANTHROPIC_API_KEY;  // 使用 OAuth（Pro 订阅），凌晨 2:00 CST 重置配额

const result = spawnSync(
  claudeCmd,
  ['--dangerously-skip-permissions', '-p', '--output-format', 'text'],
  {
    input: prompt,    // <-- prompt 经 stdin 管道传入，不经 shell 参数
    cwd: projectDir,
    encoding: 'utf8',
    timeout: 600000,
    maxBuffer: 10 * 1024 * 1024,
    shell: true,      // .cmd 文件必须在 shell 模式下运行
    env: env
  }
);

if (result.error) {
  log('[run_claude] spawn error: ' + result.error.message);
  process.exit(1);
}

if (result.status !== 0) {
  log('[run_claude] exit code: ' + result.status);
  log('[run_claude] stdout: ' + (result.stdout || '(empty)'));
  log('[run_claude] stderr: ' + (result.stderr || '(empty)'));
  process.exit(result.status || 1);
}

log('[run_claude] success, output length: ' + (result.stdout || '').length);
process.stdout.write(result.stdout || '');
