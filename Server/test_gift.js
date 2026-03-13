const WebSocket = require('./node_modules/ws');
// Join the 'default' room where Unity game is running
const ws = new WebSocket('ws://localhost:8081');
let joined = false;
let simStarted = false;

ws.on('open', () => {
  ws.send(JSON.stringify({type:'join_room', data:{roomId:'default'}}));
});

ws.on('message', (raw) => {
  const msg = JSON.parse(raw);
  if (msg.type === 'game_state' && !joined) {
    joined = true;
    console.log('State:', msg.data.state);
  }
  if (msg.type === 'run_update' && !simStarted) {
    simStarted = true;
    // Directly call processGift via a fake gift message (bypass toggle_sim)
    ws.send(JSON.stringify({type:'toggle_sim', data:{}}));
    console.log('Simulation toggled in running game, waiting for gift...');
  }
  if (msg.type === 'gift_received') {
    console.log('=== gift_received DATA KEYS ===', Object.keys(msg.data));
    console.log('contribution:', msg.data.contribution);
    console.log('tier:', msg.data.tier, 'type:', typeof msg.data.tier);
    ws.close();
    process.exit(0);
  }
});

ws.on('error', e => console.error('WS Error:', e.message));
setTimeout(() => { console.log('TIMEOUT'); process.exit(1); }, 15000);
