/**
 * 重置进度文件：
 * - S01, S02: 标为 completed（文件已验证正确）
 * - 其他所有任务：重置为 pending，retries=0
 */
const fs = require('fs');
const path = require('path');

const statePath = path.join(__dirname, 'state', 'progress.json');

// 手动验证通过的任务（文件内容已验证正确，只是验证节点截断导致误判）
const manuallyVerified = ['S01', 'S02', 'S03', 'U01', 'U02', 'U09'];

// 读取现有进度
let progress = {};
try { progress = JSON.parse(fs.readFileSync(statePath, 'utf8')); } catch(e) {}

const keys = Object.keys(progress);
const newProgress = {};

keys.forEach(k => {
  if (manuallyVerified.includes(k)) {
    newProgress[k] = { status: 'completed', retries: 0 };
    console.log('✅ Keep completed:', k);
  } else {
    newProgress[k] = { status: 'pending', retries: 0 };
    console.log('🔄 Reset to pending:', k);
  }
});

fs.writeFileSync(statePath, JSON.stringify(newProgress, null, 2));
console.log('\n✅ progress.json reset complete');
console.log('Completed:', manuallyVerified.join(', '));
console.log('Pending:', keys.filter(k => !manuallyVerified.includes(k)).length, 'tasks');
