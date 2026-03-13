const http = require('http');
const API_KEY = process.argv[2] || '';
const WF_ID = 'u2IkOt1rknCnU13h';

function get(path) {
  return new Promise((resolve, reject) => {
    const options = {
      hostname: 'localhost', port: 5678, path,
      headers: { 'X-N8N-API-KEY': API_KEY, 'Accept': 'application/json' }
    };
    http.get(options, res => {
      let d = '';
      res.on('data', c => d += c);
      res.on('end', () => {
        try { resolve(JSON.parse(d)); } catch (e) { reject(new Error(d)); }
      });
    }).on('error', reject);
  });
}

async function main() {
  const list = await get(`/api/v1/executions?workflowId=${WF_ID}&limit=1`);
  const latestId = (list.data||[])[0]?.id;
  if (!latestId) { console.log('无执行记录'); return; }

  // 获取带数据的详情
  const detail = await get(`/api/v1/executions/${latestId}?includeData=true`);
  console.log('状态:', detail.status, '| finished:', detail.finished);
  console.log('开始:', detail.startedAt, '结束:', detail.stoppedAt);

  // 提取错误信息
  const resultData = detail.data?.resultData;
  if (resultData?.error) {
    console.log('\n❌ 顶层错误:', JSON.stringify(resultData.error, null, 2));
  }
  if (resultData?.runData) {
    const nodes = Object.keys(resultData.runData);
    console.log('\n已执行节点:', nodes.join(', '));
    for (const nodeName of nodes) {
      const runs = resultData.runData[nodeName];
      for (const run of (runs || [])) {
        if (run.error) {
          console.log(`\n❌ 节点「${nodeName}」报错:`);
          console.log('  message:', run.error.message);
          console.log('  description:', run.error.description || '');
        }
      }
    }
  }
}

main().catch(e => console.error(e.message));
