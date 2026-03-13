#!/usr/bin/env node
/**
 * 一键导入工作流到 n8n
 *
 * 用法：
 *   node import_to_n8n.js                        # 从 .env 文件读取 N8N_API_KEY
 *   N8N_API_KEY=xxx node import_to_n8n.js        # 环境变量
 *   node import_to_n8n.js --api-key xxx          # 命令行参数
 *   node import_to_n8n.js --url http://localhost:5678 --api-key xxx
 *
 * 前置条件：
 *   n8n 界面 → Settings → n8n API → Create an API key → 复制
 */

const fs = require('fs');
const path = require('path');
const http = require('http');
const https = require('https');

// ─── 配置 ───────────────────────────────────────────────────────────────────

const SCRIPT_DIR = __dirname;
const WORKFLOW_FILE = path.join(SCRIPT_DIR, 'workflow_import.json');
const ENV_FILE = path.join(SCRIPT_DIR, '.env');

// 解析命令行参数
const args = process.argv.slice(2);
function getArg(name) {
  const idx = args.indexOf('--' + name);
  return idx !== -1 ? args[idx + 1] : null;
}

// 读取 .env 文件（如果存在）
function loadEnv() {
  if (!fs.existsSync(ENV_FILE)) return;
  const lines = fs.readFileSync(ENV_FILE, 'utf8').split('\n');
  for (const line of lines) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith('#')) continue;
    const eqIdx = trimmed.indexOf('=');
    if (eqIdx < 0) continue;
    const key = trimmed.slice(0, eqIdx).trim();
    const val = trimmed.slice(eqIdx + 1).trim().replace(/^["']|["']$/g, '');
    if (!process.env[key]) process.env[key] = val;
  }
}
loadEnv();

const N8N_BASE_URL = getArg('url') || process.env.N8N_BASE_URL || 'http://localhost:5678';
const API_KEY = getArg('api-key') || process.env.N8N_API_KEY || '';

if (!API_KEY) {
  console.error('❌ 缺少 n8n API Key！');
  console.error('');
  console.error('获取方式：n8n 界面 → Settings → n8n API → Create an API key');
  console.error('');
  console.error('使用方式（三选一）：');
  console.error('  1. N8N_API_KEY=your-key node import_to_n8n.js');
  console.error('  2. node import_to_n8n.js --api-key your-key');
  console.error(`  3. 在 ${ENV_FILE} 中写入 N8N_API_KEY=your-key`);
  process.exit(1);
}

// ─── HTTP 辅助函数 ────────────────────────────────────────────────────────────

function request(method, urlPath, body) {
  return new Promise((resolve, reject) => {
    const fullUrl = N8N_BASE_URL + urlPath;
    const parsedUrl = new URL(fullUrl);
    const isHttps = parsedUrl.protocol === 'https:';
    const lib = isHttps ? https : http;

    const bodyStr = body ? JSON.stringify(body) : '';
    const options = {
      hostname: parsedUrl.hostname,
      port: parsedUrl.port || (isHttps ? 443 : 80),
      path: parsedUrl.pathname + parsedUrl.search,
      method,
      headers: {
        'X-N8N-API-KEY': API_KEY,
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        ...(bodyStr ? { 'Content-Length': Buffer.byteLength(bodyStr) } : {})
      }
    };

    const req = lib.request(options, (res) => {
      let data = '';
      res.on('data', chunk => { data += chunk; });
      res.on('end', () => {
        try {
          const parsed = data ? JSON.parse(data) : {};
          if (res.statusCode >= 200 && res.statusCode < 300) {
            resolve(parsed);
          } else {
            reject(new Error(`HTTP ${res.statusCode}: ${JSON.stringify(parsed)}`));
          }
        } catch (e) {
          reject(new Error(`解析响应失败: ${data}`));
        }
      });
    });

    req.on('error', reject);
    if (bodyStr) req.write(bodyStr);
    req.end();
  });
}

// ─── 辅助函数 ─────────────────────────────────────────────────────────────────

function sleep(ms) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

// ─── 主逻辑 ──────────────────────────────────────────────────────────────────

async function main() {
  console.log('🚀 卡皮巴拉整蛊冲冲冲 - 工作流自动导入工具');
  console.log(`📡 n8n 地址：${N8N_BASE_URL}`);
  console.log('');

  // 1. 读取工作流文件
  if (!fs.existsSync(WORKFLOW_FILE)) {
    throw new Error(`工作流文件不存在：${WORKFLOW_FILE}`);
  }
  const workflowDef = JSON.parse(fs.readFileSync(WORKFLOW_FILE, 'utf8'));
  const workflowName = workflowDef.name;
  console.log(`📄 读取工作流：${workflowName}`);

  // 2. 检查 n8n 连接
  try {
    await request('GET', '/api/v1/workflows?limit=1');
    console.log('✅ n8n 连接正常');
  } catch (e) {
    throw new Error(`无法连接 n8n（${N8N_BASE_URL}）：${e.message}\n请确保 n8n 正在运行。`);
  }

  // 3. 清理工作流定义，只保留 n8n API 允许的字段
  function cleanWorkflow(def, id) {
    // 清理每个节点上的 notes 字段（n8n API 不接受）
    const cleanNodes = (def.nodes || []).map(node => {
      const n = { ...node };
      delete n.notes;
      return n;
    });

    // n8n API: id 字段是 read-only，无论创建还是更新都不传 body 里
    const payload = {
      name: def.name,
      nodes: cleanNodes,
      connections: def.connections || {},
      settings: def.settings || {},
    };

    return payload;
  }

  // 4. 查询是否已存在同名工作流
  console.log(`🔍 检查是否存在同名工作流...`);
  const listResp = await request('GET', `/api/v1/workflows?limit=100`);
  const existing = (listResp.data || []).find(w => w.name === workflowName);

  let workflowId;

  if (existing) {
    // 4a. 已存在，覆盖更新
    workflowId = existing.id;
    console.log(`🔄 发现已有工作流（ID: ${workflowId}），执行覆盖更新...`);

    const updatePayload = cleanWorkflow(workflowDef, workflowId);
    await request('PUT', `/api/v1/workflows/${workflowId}`, updatePayload);
    console.log(`✅ 工作流已更新（ID: ${workflowId}）`);
  } else {
    // 4b. 不存在，创建新工作流
    console.log(`➕ 创建新工作流...`);
    const createPayload = cleanWorkflow(workflowDef);
    const created = await request('POST', `/api/v1/workflows`, createPayload);
    workflowId = created.id;
    console.log(`✅ 工作流已创建（ID: ${workflowId}）`);
  }

  // 5. 激活工作流（让定时触发器生效）
  console.log(`⚡ 激活工作流（启用定时触发）...`);
  try {
    // n8n API v1: POST /workflows/{id}/activate
    await request('POST', `/api/v1/workflows/${workflowId}/activate`);
    console.log(`✅ 工作流已激活`);
  } catch (e) {
    // 激活失败不阻断流程（可能需要配置 credentials）
    console.warn(`⚠️  激活失败（${e.message}）`);
    console.warn('   可在 n8n 界面手动激活：点击右上角的 Active 开关。');
  }

  // 6. 通过 Webhook 触发测试执行（比 /execute API 更可靠）
  console.log('');
  console.log('🧪 触发测试执行（调用 Webhook）...');
  let testStatus = 'skipped';

  // Webhook 路径与 workflow_import.json 中的 path 字段保持一致
  const WEBHOOK_PATH = '/webhook/capybara-run';

  try {
    // 调用 Webhook 触发执行
    await request('POST', WEBHOOK_PATH, { source: 'import_script', timestamp: new Date().toISOString() });
    console.log('   ✅ Webhook 已触发');

    // 稍等 2 秒，让 n8n 创建执行记录
    await sleep(2000);

    // 查询最新执行记录
    process.stdout.write('   轮询状态');
    let status = 'running';
    const maxAttempts = 15; // 最多等 30 秒
    let lastExecutionId = null;

    for (let i = 0; i < maxAttempts; i++) {
      await sleep(2000);
      process.stdout.write('.');
      try {
        const listResp = await request('GET', `/api/v1/executions?workflowId=${workflowId}&limit=1`);
        const latest = (listResp.data || [])[0];
        if (latest) {
          lastExecutionId = latest.id;
          status = latest.status || 'running';
          // 只在明确的终态时停止轮询
          const terminalStates = ['success', 'error', 'crashed', 'canceled'];
          if (terminalStates.includes(status)) break;
        }
      } catch (_) { /* 轮询中间失败不阻断 */ }
    }
    console.log(` ${status}`);

    if (status === 'success') {
      console.log('✅ 测试执行成功！工作流运行正常');
      testStatus = 'success';
    } else if (status === 'running' || status === 'waiting') {
      console.log('✅ 工作流已启动并正在运行（Claude Code 执行中，正常现象）');
      testStatus = 'running';
    } else if (status === 'error' || status === 'crashed') {
      console.log(`❌ 执行失败（${status}），请查看执行日志排查原因`);
      if (lastExecutionId) {
        console.log(`   日志地址：${N8N_BASE_URL}/workflow/${workflowId}/executions/${lastExecutionId}`);
      }
      testStatus = 'error';
    } else {
      console.log(`⚠️  执行状态：${status}`);
      testStatus = status;
    }
  } catch (webhookErr) {
    // Webhook 返回 404 可能是工作流还未注册，稍等重试一次
    if (webhookErr.message.includes('404')) {
      console.log('   ⚠️  Webhook 尚未注册（工作流刚激活，等待 3 秒后重试）...');
      await sleep(3000);
      try {
        await request('POST', WEBHOOK_PATH, { source: 'import_script_retry' });
        console.log('   ✅ 重试成功，工作流已启动');
        testStatus = 'running';
      } catch (retryErr) {
        console.log(`   ⚠️  重试失败：${retryErr.message}`);
        testStatus = 'webhook-error';
      }
    } else {
      console.log(`⚠️  Webhook 调用失败：${webhookErr.message}`);
      testStatus = 'webhook-error';
    }
  }

  // 7. 最终汇总
  console.log('');
  console.log('═══════════════════════════════════════════');
  console.log(`🎉 完成！工作流已就绪`);
  console.log(`   ID:       ${workflowId}`);
  console.log(`   名称:     ${workflowName}`);
  console.log(`   定时触发: 每天 09:00（cron: 0 9 * * *）`);
  console.log(`   测试结果: ${
    testStatus === 'success'       ? '✅ 成功' :
    testStatus === 'running'       ? '✅ 运行中' :
    testStatus === 'error'         ? '❌ 失败（查看执行日志）' :
                                     `⚠️  ${testStatus}`
  }`);
  console.log(`   查看地址: ${N8N_BASE_URL}/workflow/${workflowId}`);
  console.log('═══════════════════════════════════════════');
}

main().catch(err => {
  console.error('');
  console.error('❌ 导入失败：', err.message);
  process.exit(1);
});
