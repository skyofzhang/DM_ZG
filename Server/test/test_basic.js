/**
 * 基础集成测试脚本
 * 用法: node test/test_basic.js
 *
 * 测试流程:
 * 1. 建立 WebSocket 连接到 ws://localhost:8081
 * 2. 发送 join_room → 验证收到 game_state
 * 3. 发送 start_game(difficulty='easy') → 验证收到 game_state(state='running')
 * 4. 等待2秒，验证收到至少5个 run_update
 * 5. 发送5个 hero_position（距离递增：0,10,20,30,40）
 * 6. 发送 hero_collision
 * 7. 等待200ms → 验证仍收到 run_update（游戏未因collision结束）
 * 8. 发送 reset_game → 验证收到 game_state(state='idle')
 */

const WebSocket = require('ws');

const SERVER_URL = 'ws://localhost:8081';
const TIMEOUT_MS = 5000;

// ==================== 工具函数 ====================

function sleep(ms) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

/**
 * 等待收到指定类型的消息，超时则reject
 * @param {WebSocket} ws
 * @param {string} type - 期望的消息 type 字段
 * @param {number} timeout - 超时毫秒数
 * @param {function} [predicate] - 可选的额外判断函数
 */
function waitForMessage(ws, type, timeout, predicate) {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => {
      ws.removeListener('message', handler);
      reject(new Error(`Timeout waiting for message type="${type}" (${timeout}ms)`));
    }, timeout);

    function handler(data) {
      let msg;
      try {
        msg = JSON.parse(data.toString());
      } catch (e) {
        return;
      }
      if (msg.type === type) {
        if (!predicate || predicate(msg)) {
          clearTimeout(timer);
          ws.removeListener('message', handler);
          resolve(msg);
        }
      }
    }

    ws.on('message', handler);
  });
}

/**
 * 在指定时间窗口内收集指定类型的消息
 * @param {WebSocket} ws
 * @param {string} type
 * @param {number} durationMs
 */
function collectMessages(ws, type, durationMs) {
  return new Promise((resolve) => {
    const collected = [];

    function handler(data) {
      let msg;
      try {
        msg = JSON.parse(data.toString());
      } catch (e) {
        return;
      }
      if (msg.type === type) {
        collected.push(msg);
      }
    }

    ws.on('message', handler);
    setTimeout(() => {
      ws.removeListener('message', handler);
      resolve(collected);
    }, durationMs);
  });
}

function send(ws, obj) {
  ws.send(JSON.stringify(obj));
}

// ==================== 测试主流程 ====================

async function runTests() {
  const results = [];
  let ws;

  function pass(step) {
    results.push({ step, ok: true });
    console.log(`  PASS: ${step}`);
  }

  function fail(step, reason) {
    results.push({ step, ok: false, reason });
    console.log(`  FAIL: ${step} — ${reason}`);
  }

  // 连接
  try {
    ws = await new Promise((resolve, reject) => {
      const conn = new WebSocket(SERVER_URL);
      conn.once('open', () => resolve(conn));
      conn.once('error', (err) => reject(err));
      setTimeout(() => reject(new Error('Connection timeout')), TIMEOUT_MS);
    });
    pass('连接到 ws://localhost:8081');
  } catch (e) {
    console.log(`  FAIL: 无法连接到服务器 — ${e.message}`);
    console.log('\nFAIL: 无法建立 WebSocket 连接，请确认服务端已启动');
    process.exit(1);
  }

  ws.on('error', (err) => {
    // 静默处理，避免测试期间的网络错误使进程崩溃
  });

  // ---- Step 1: join_room → 验证收到 game_state ----
  try {
    const waitPromise = waitForMessage(ws, 'game_state', TIMEOUT_MS);
    send(ws, { type: 'join_room', data: { roomId: 'test_room_' + Date.now() } });
    const msg = await waitPromise;
    if (msg && msg.data && msg.data.state !== undefined) {
      pass('join_room → 收到 game_state');
    } else {
      fail('join_room → 收到 game_state', `收到 game_state 但 data.state 字段缺失: ${JSON.stringify(msg)}`);
    }
  } catch (e) {
    fail('join_room → 收到 game_state', e.message);
  }

  // ---- Step 2: start_game → 验证收到 game_state(state='running') ----
  try {
    const waitPromise = waitForMessage(ws, 'game_state', TIMEOUT_MS,
      (msg) => msg.data && msg.data.state === 'running'
    );
    send(ws, { type: 'start_game', data: { difficulty: 'easy' } });
    await waitPromise;
    pass('start_game → 收到 game_state(state=running)');
  } catch (e) {
    fail('start_game → 收到 game_state(state=running)', e.message);
  }

  // ---- Step 3: 等待2秒，验证至少收到5个 run_update ----
  try {
    const msgs = await collectMessages(ws, 'run_update', 2000);
    if (msgs.length >= 5) {
      pass(`等待2秒 → 收到 ${msgs.length} 个 run_update（≥5）`);
    } else {
      fail('等待2秒 → 收到至少5个 run_update', `仅收到 ${msgs.length} 个 run_update（期望 ≥5）`);
    }
  } catch (e) {
    fail('等待2秒 → 收到至少5个 run_update', e.message);
  }

  // ---- Step 4: 发送5个 hero_position（距离递增：0,10,20,30,40）----
  try {
    const distances = [0, 10, 20, 30, 40];
    for (const dist of distances) {
      send(ws, {
        type: 'hero_position',
        data: { distance: dist, posX: 0, speed: 6.0 }
      });
      await sleep(50); // 间隔50ms，模拟500ms上报间距的压缩版本
    }
    pass('发送5个 hero_position（距离: 0,10,20,30,40）');
  } catch (e) {
    fail('发送5个 hero_position', e.message);
  }

  // ---- Step 5: 发送 hero_collision ----
  try {
    send(ws, {
      type: 'hero_collision',
      data: { obstacleId: 1, tier: 1, penalty: 1.5 }
    });
    pass('发送 hero_collision');
  } catch (e) {
    fail('发送 hero_collision', e.message);
  }

  // ---- Step 6: 等待200ms → 验证仍收到 run_update（游戏未结束）----
  try {
    const runUpdatePromise = waitForMessage(ws, 'run_update', 500);
    await sleep(200);
    await runUpdatePromise;
    pass('hero_collision 后200ms → 仍收到 run_update（游戏未结束）');
  } catch (e) {
    fail('hero_collision 后200ms → 仍收到 run_update', e.message);
  }

  // ---- Step 7: 发送 reset_game → 验证收到 game_state(state='idle') ----
  try {
    const waitPromise = waitForMessage(ws, 'game_state', TIMEOUT_MS,
      (msg) => msg.data && msg.data.state === 'idle'
    );
    send(ws, { type: 'reset_game', data: {} });
    await waitPromise;
    pass('reset_game → 收到 game_state(state=idle)');
  } catch (e) {
    fail('reset_game → 收到 game_state(state=idle)', e.message);
  }

  // ==================== 结果汇总 ====================

  ws.close();

  const failed = results.filter(r => !r.ok);
  console.log('\n' + '='.repeat(50));

  if (failed.length === 0) {
    console.log('ALL TESTS PASSED');
  } else {
    console.log(`FAIL: ${failed.length}/${results.length} 个步骤失败`);
    for (const f of failed) {
      console.log(`  - ${f.step}: ${f.reason}`);
    }
    process.exit(1);
  }
}

// ==================== 入口 ====================

console.log('=== 卡皮巴拉整蛊冲冲冲 基础集成测试 ===');
console.log(`连接目标: ${SERVER_URL}\n`);

runTests().catch((err) => {
  console.error('测试异常退出:', err.message);
  process.exit(1);
});
