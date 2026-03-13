/**
 * Room - 独立游戏房间
 * 每个主播直播间对应一个Room，拥有独立的GameEngine + PlayerManager + BarrageSimulator
 *
 * 生命周期:
 *   create → active(有WS客户端) → paused(WS断开) → destroyed(超时清理)
 *
 * 数据隔离:
 *   每个Room的PlayerManager独立，数据持久化带roomId前缀
 */

const GameEngine = require('./GameEngine');
const PlayerManager = require('./PlayerManager');
const BarrageSimulator = require('./BarrageSimulator');
const { GIFTS, getContributionValue } = require('./GiftConfig');

// 弹幕触发关键词
const COMMENT_KEYWORDS = ['冲', '666', '6', '哈哈哈', '哈哈', '跑！', '快跑'];

// 弹幕节流冷却（毫秒）—— 单用户级
const COMMENT_THROTTLE_MS = 5000;

// 弹幕全局限速（毫秒）—— 房间级，防止海量观众同时触发导致同屏堆满
// 400ms → 最多 2.5只/秒；结合 COMMENT_THROTTLE_MS=5s，实际同屏tier1稳定在 ~15只
const BARRAGE_GLOBAL_COOLDOWN_MS = 400;

// 主播断线后结束游戏的等待时间（毫秒）
const HOST_DISCONNECT_TIMEOUT = 60000;

class Room {
  /**
   * @param {string} roomId - 房间ID（通常=抖音直播间ID）
   * @param {object} gameConfig - 游戏配置
   */
  constructor(roomId, gameConfig) {
    this.roomId = roomId;
    this.gameConfig = gameConfig;
    this.createdAt = Date.now();
    this.lastActiveAt = Date.now();

    // 状态: active | paused | destroyed
    this.status = 'active';

    // WebSocket客户端集合（一个房间可能有多个观察客户端）
    this.clients = new Set();

    // 新增属性
    this._commentThrottleMap = new Map(); // secOpenId → lastCommentTimestamp
    this._lastBarrageSpawnAt = 0;         // 房间级弹幕全局限速时间戳
    this._connectedClients = new Map();   // playerId → ws
    this._disconnectTimers = new Map();   // playerId → timer
    this._isHostConnected = true;
    this.hostId = null;

    // 核心模块（每个房间独立实例）
    this.playerManager = new PlayerManager(roomId);
    this.gameEngine = new GameEngine(
      gameConfig,
      (msg) => this.broadcast(msg),
      this.playerManager
    );
    this.simulator = new BarrageSimulator(
      this.gameEngine,
      this.playerManager,
      (secOpenId, giftId, giftCount, nickname, avatarUrl) =>
        this.processGift(secOpenId, giftId, giftCount, nickname, avatarUrl),
      (msg) => this.broadcast(msg),
      {
        handleComment: (id, name, avatar, content) =>
          this.handleDouyinComment(id, name, avatar, content),
        handleLike: (id, name, avatar, likeNum) =>
          this.handleDouyinLike(id, name, avatar, likeNum)
      },
      this  // 传入 room 实例，让新版 defaultMode/showcaseMode 可以调用 room.processGift
    );

    // 暂停超时定时器
    this._pauseTimer = null;
    // 默认暂停后30分钟销毁
    this.pauseTimeout = 30 * 60 * 1000;

    console.log(`[Room:${roomId}] Created`);
  }

  // ==================== 客户端管理 ====================

  /**
   * 添加WebSocket客户端到房间
   */
  addClient(ws) {
    this.clients.add(ws);
    this.lastActiveAt = Date.now();

    // 第一个加入的客户端即为主播（与 handleClientMessage join_room 逻辑一致，避免 index 只做 handleClientConnect 时 hostId 未设置）
    if (!this.hostId) {
      this.hostId = 'host';
      this._isHostConnected = true;
      console.log(`[Room:${this.roomId}] Host set: host (first client)`);
    }

    if (this.status === 'paused') {
      this._cancelPauseTimer();
      this.status = 'active';
      console.log(`[Room:${this.roomId}] Resumed from pause (${this.clients.size} clients)`);

      if (this.gameEngine.state === 'running') {
        this.gameEngine.resume();
        console.log(`[Room:${this.roomId}] Game engine resumed`);
      }
    }

    this._sendState(ws);

    // 客户端连接时推送一次当前周礼物榜（无数据时也推送空数组，让客户端显示"暂无贡献数据"）
    const weeklyEntries = this.playerManager.getWeeklyGiftRankings(10);
    try {
      ws.send(JSON.stringify({ type: 'gift_weekly_ranking', data: { entries: weeklyEntries } }));
    } catch (e) { /* ignore */ }

    console.log(`[Room:${this.roomId}] Client added (total: ${this.clients.size})`);
  }

  /**
   * 移除WebSocket客户端
   */
  removeClient(ws) {
    this.clients.delete(ws);
    console.log(`[Room:${this.roomId}] Client removed (remaining: ${this.clients.size})`);

    if (this.clients.size === 0) {
      this._enterPaused();
    }
  }

  /**
   * 进入暂停状态 - 停止模拟器，保留游戏状态
   */
  _enterPaused() {
    this.status = 'paused';
    this.simulator.stop();

    if (this.gameEngine.state === 'running') {
      console.log(`[Room:${this.roomId}] Game paused (was running)`);
      this.gameEngine.pause();
    }

    console.log(`[Room:${this.roomId}] Paused - will destroy in ${this.pauseTimeout / 60000} minutes`);
    this._startPauseTimer();
  }

  _startPauseTimer() {
    this._cancelPauseTimer();
    this._pauseTimer = setTimeout(() => {
      this.destroy();
    }, this.pauseTimeout);
  }

  refreshPauseTimer() {
    this.lastActiveAt = Date.now();
    if (this.status === 'paused' && this._pauseTimer) {
      this._startPauseTimer();
    }
  }

  _cancelPauseTimer() {
    if (this._pauseTimer) {
      clearTimeout(this._pauseTimer);
      this._pauseTimer = null;
    }
  }

  /**
   * 销毁房间 - 清理所有资源
   */
  destroy() {
    this._cancelPauseTimer();
    this.simulator.stop();
    this.gameEngine.reset();

    // 强制写盘，防止防抖定时器在进程退出前未触发导致数据丢失
    this.playerManager.flushSave();

    this.status = 'destroyed';

    // 清理所有断线定时器
    for (const [, timer] of this._disconnectTimers) {
      clearTimeout(timer);
    }
    this._disconnectTimers.clear();
    this._connectedClients.clear();

    for (const ws of this.clients) {
      try {
        ws.send(JSON.stringify({
          type: 'room_destroyed',
          timestamp: Date.now(),
          data: { roomId: this.roomId, reason: 'timeout' }
        }));
        ws.close(1000, 'room_destroyed');
      } catch (e) { }
    }
    this.clients.clear();

    console.log(`[Room:${this.roomId}] Destroyed`);
  }

  // ==================== 消息广播 ====================

  /**
   * 向房间内所有客户端广播消息
   */
  broadcast(message) {
    if (this.clients.size === 0) return;

    message.roomId = this.roomId;
    const data = JSON.stringify(message);

    for (const client of this.clients) {
      try {
        if (client.readyState === 1) { // WebSocket.OPEN
          client.send(data);
        }
      } catch (e) {
        console.warn(`[Room:${this.roomId}] Broadcast error: ${e.message}`);
      }
    }
  }

  /**
   * 发送完整游戏状态给指定客户端
   */
  _sendState(ws) {
    try {
      ws.send(JSON.stringify({
        type: 'game_state',
        roomId: this.roomId,
        timestamp: Date.now(),
        data: this.gameEngine.getFullState()
      }));
    } catch (e) {
      console.warn(`[Room:${this.roomId}] Send state error: ${e.message}`);
    }
  }

  // ==================== WebSocket客户端消息处理 ====================

  /**
   * 处理来自客户端的WebSocket消息（跑酷协议）
   * @param {WebSocket} ws
   * @param {string} playerId
   * @param {object} message
   */
  handleClientMessage(ws, playerId, message) {
    this.lastActiveAt = Date.now();

    switch (message.type) {
      case 'heartbeat':
        ws.send(JSON.stringify({ type: 'heartbeat', roomId: this.roomId, timestamp: Date.now() }));
        break;

      case 'join_room':
        // 第一个加入的客户端成为主播
        if (!this.hostId) {
          this.hostId = playerId;
          this._isHostConnected = true;
          console.log(`[Room:${this.roomId}] Host set: ${playerId}`);
        }
        // 清除可能存在的断线定时器
        if (this._disconnectTimers.has(playerId)) {
          clearTimeout(this._disconnectTimers.get(playerId));
          this._disconnectTimers.delete(playerId);
        }
        this._connectedClients.set(playerId, ws);
        this._sendState(ws);
        break;

      case 'start_game':
        if (playerId !== this.hostId) {
          console.warn(`[Room:${this.roomId}] start_game rejected: not host (${playerId})`);
          return;
        }
        const difficulty = (message.data && message.data.difficulty) ? message.data.difficulty : 'normal';
        console.log(`[Room:${this.roomId}] Start game, difficulty=${difficulty}`);
        this.gameEngine.startGame(difficulty);
        // 本地测试模式：AUTO_SIM=true 时自动启动弹幕模拟器（填充礼物排行数据）
        if (process.env.AUTO_SIM === 'true' && !this.simulator.isEnabled()) {
          this.simulator.showcaseMode();
          console.log(`[Room:${this.roomId}] AUTO_SIM: 自动启动 showcaseMode`);
        }
        break;

      case 'reset_game':
        if (playerId !== this.hostId) {
          console.warn(`[Room:${this.roomId}] reset_game rejected: not host (${playerId})`);
          return;
        }
        console.log(`[Room:${this.roomId}] Reset game`);
        this._commentThrottleMap.clear();
        this.simulator.stop();
        this.gameEngine.reset();
        this.playerManager.reset();
        break;

      case 'hero_position':
        if (message.data) {
          this.gameEngine.handleHeroPosition(message.data);
        }
        break;

      case 'hero_collision':
        if (message.data) {
          this.gameEngine.handleHeroCollision(message.data);
        }
        break;

      case 'toggle_sim': {
        const enabled = message.data && message.data.enabled;
        if (enabled) {
          // 展示模式：每3秒从 tier1→tier6 循环，方便测试障碍物效果
          this.simulator.showcaseMode();
          console.log(`[Room:${this.roomId}] Simulator started (showcaseMode)`);
        } else {
          this.simulator.stop();
          console.log(`[Room:${this.roomId}] Simulator stopped`);
        }
        break;
      }

      case 'request_gift_ranking':
        // 客户端主动请求礼物周榜（打开排行面板时触发）
        this._broadcastWeeklyGiftRanking();
        break;

      case 'rejoin_game':
        this._handleRejoin(ws, playerId, message.data || {});
        break;

      default:
        console.log(`[Room:${this.roomId}] Unknown message: ${message.type}`);
    }
  }

  /**
   * 处理断线重连
   * @param {WebSocket} ws - 新的ws连接
   * @param {string} playerId
   * @param {object} data
   */
  _handleRejoin(ws, playerId, data) {
    // 清除断线定时器
    if (this._disconnectTimers.has(playerId)) {
      clearTimeout(this._disconnectTimers.get(playerId));
      this._disconnectTimers.delete(playerId);
      console.log(`[Room:${this.roomId}] Disconnect timer cleared for ${playerId}`);
    }

    // 重新注册ws
    this._connectedClients.set(playerId, ws);

    // 若是主播重连，恢复标志
    if (playerId === this.hostId) {
      this._isHostConnected = true;
      console.log(`[Room:${this.roomId}] Host reconnected: ${playerId}`);
    }

    // 发送完整游戏状态给重连ws
    try {
      ws.send(JSON.stringify({
        type: 'game_state',
        roomId: this.roomId,
        timestamp: Date.now(),
        data: this.gameEngine.getFullState()
      }));
    } catch (e) {
      console.warn(`[Room:${this.roomId}] Rejoin state send error: ${e.message}`);
    }
  }

  /**
   * 处理客户端断线
   * 若是主播断线，60秒后结束游戏
   * @param {WebSocket} ws
   */
  handleDisconnect(ws) {
    // 从 _connectedClients 中找到断线的 playerId
    let disconnectedPlayerId = null;
    for (const [pid, clientWs] of this._connectedClients) {
      if (clientWs === ws) {
        disconnectedPlayerId = pid;
        break;
      }
    }

    if (disconnectedPlayerId) {
      this._connectedClients.delete(disconnectedPlayerId);
      console.log(`[Room:${this.roomId}] Player disconnected: ${disconnectedPlayerId}`);

      // 主播断线：60秒后结束游戏
      if (disconnectedPlayerId === this.hostId) {
        this._isHostConnected = false;
        console.log(`[Room:${this.roomId}] Host disconnected, ending game in 60s if no rejoin`);

        const timer = setTimeout(() => {
          this._disconnectTimers.delete(this.hostId);
          if (!this._isHostConnected && this.gameEngine.state === 'running') {
            console.log(`[Room:${this.roomId}] Host did not reconnect, ending game`);
            this.gameEngine._endGame('disconnect');
          }
        }, HOST_DISCONNECT_TIMEOUT);

        this._disconnectTimers.set(this.hostId, timer);
      }
    }

    // 从客户端集合移除
    this.removeClient(ws);
  }

  // ==================== 礼物处理 ====================

  /**
   * 处理礼物事件（来自抖音推送或模拟器）
   * @param {string} secOpenId - 用户openid
   * @param {string} giftId - 游戏礼物ID
   * @param {number} giftCount - 礼物数量
   * @param {string} nickname - 用户昵称
   * @param {string} avatarUrl - 用户头像
   */
  processGift(secOpenId, giftId, giftCount, nickname, avatarUrl) {
    if (this.gameEngine.state !== 'running') return;

    const gift = GIFTS[giftId];
    if (!gift) {
      console.warn(`[Room:${this.roomId}] Unknown giftId: ${giftId}`);
      return;
    }

    // 注册或更新玩家信息
    this.playerManager.registerOrUpdatePlayer(secOpenId, nickname, avatarUrl);

    // 累加贡献值
    const contribution = getContributionValue(giftId, giftCount);
    this.playerManager.addContribution(secOpenId, contribution, contribution);

    const waveCount = gift.waveCount || 1;
    const waveSize  = gift.waveSize  || (gift.obstacleCount || 1);
    const totalObstacles = waveCount * waveSize * giftCount;

    // 广播 player_joined（含VIP信息，供客户端VIP入场视频使用）
    const vipInfo = this.playerManager.getVipInfo(secOpenId);
    this.broadcast({
      type: 'player_joined',
      timestamp: Date.now(),
      data: {
        playerId: secOpenId,
        playerName: nickname,
        avatarUrl: avatarUrl || '',
        isVip: vipInfo?.isVip || false,
        vipRank: vipInfo?.vipRank || 0,
        vipTitle: vipInfo?.vipTitle || '',
        vipType: vipInfo?.vipType || ''
      }
    });

    // 广播礼物通知
    this.broadcast({
      type: 'gift_received',
      timestamp: Date.now(),
      data: {
        playerId: secOpenId,
        playerName: nickname,
        avatarUrl: avatarUrl || '',
        giftId: gift.id,
        giftName: gift.name,
        giftCount,
        contribution,
        tier: gift.tier,
        obstacleCount: totalObstacles,
        waveCount,
        waveSize
      }
    });

    // 每份礼物发一条 obstacle_spawned，由客户端负责分波（waveCount波，每波waveSize只，间隔2s）
    for (let gi = 0; gi < giftCount; gi++) {
      this.gameEngine.spawnObstacle(gift.tier, waveSize, secOpenId, nickname, avatarUrl || '', gift.name, waveCount);
    }

    // 广播最新周礼物榜 Top10
    this._broadcastWeeklyGiftRanking();

    this.lastActiveAt = Date.now();
  }

  /**
   * 广播周礼物贡献榜 Top10 给所有客户端
   */
  _broadcastWeeklyGiftRanking() {
    const entries = this.playerManager.getWeeklyGiftRankings(10);
    this.broadcast({
      type: 'gift_weekly_ranking',
      data: { entries }
    });
  }

  // ==================== 抖音弹幕/礼物/点赞处理 ====================

  /**
   * 处理抖音评论
   * 关键词匹配 + 5秒节流 → 触发tier1障碍物（小猪）
   */
  handleDouyinComment(secOpenId, nickname, avatarUrl, content) {
    this.lastActiveAt = Date.now();
    if (this.gameEngine.state !== 'running') return;

    const trimmed = content.trim();

    // 关键词检查
    const isKeyword = COMMENT_KEYWORDS.some(kw => trimmed.includes(kw));
    if (!isKeyword) return;

    // 节流检查1：单用户5秒冷却
    const now = Date.now();
    const lastTime = this._commentThrottleMap.get(secOpenId) || 0;
    if (now - lastTime < COMMENT_THROTTLE_MS) return;
    this._commentThrottleMap.set(secOpenId, now);

    // 节流检查2：房间全局限速（400ms），防止海量观众同时涌入
    if (now - this._lastBarrageSpawnAt < BARRAGE_GLOBAL_COOLDOWN_MS) return;
    this._lastBarrageSpawnAt = now;

    // 注册或更新玩家
    this.playerManager.registerOrUpdatePlayer(secOpenId, nickname, avatarUrl);

    // 弹幕积分（免费参与维度，满足平台"非纯付费榜单"要求）
    const player = this.playerManager.getPlayer(secOpenId);
    if (player) player.barrageCount = (player.barrageCount || 0) + 1;
    this.playerManager.addContribution(secOpenId, 10);

    // 触发tier1障碍物（小猪，1只）
    this.gameEngine.spawnObstacle(1, 1, secOpenId, nickname, avatarUrl || '', '弹幕');

    // 广播弹幕障碍物消息
    this.broadcast({
      type: 'barrage_obstacle',
      timestamp: Date.now(),
      data: {
        playerId: secOpenId,
        playerName: nickname,
        avatarUrl: avatarUrl || '',
        content: trimmed,
        tier: 1,
        count: 1
      }
    });

    this.lastActiveAt = Date.now();
  }

  /**
   * 处理抖音礼物（原始抖音事件，先映射giftId再处理）
   */
  handleDouyinGift(secOpenId, nickname, avatarUrl, secGiftId, giftNum, giftValue) {
    this.lastActiveAt = Date.now();
    if (this.gameEngine.state !== 'running') return;

    const mappedGiftId = this._mapDouyinGift(secGiftId);
    this.processGift(secOpenId, mappedGiftId, giftNum, nickname, avatarUrl);
  }

  /**
   * 处理抖音点赞（跑酷模式暂不响应点赞）
   */
  handleDouyinLike(secOpenId, nickname, avatarUrl, likeNum) {
    this.lastActiveAt = Date.now();
    // 跑酷模式不处理点赞推力
  }

  /**
   * 将抖音 sec_gift_id 映射到游戏礼物ID
   */
  _mapDouyinGift(secGiftId) {
    const GIFT_ID_MAP = {
      'n1/Dg1905sj1FyoBlQBvmbaDZFBNaKuKZH6zxHkv8Lg5x2cRfrKUTb8gzMs=': 'fairy_wand',
      '28rYzVFNyXEXFC8HI+f/WG+I7a6lfl3OyZZjUS+CVuwCgYZrPrUdytGHu0c=': 'ability_pill',
      'PJ0FFeaDzXUreuUBZH6Hs+b56Jh0tQjrq0bIrrlZmv13GSAL9Q1hf59fjGk=': 'donut',
      'IkkadLfz7O/a5UR45p/OOCCG6ewAWVbsuzR/Z+v1v76CBU+mTG/wPjqdpfg=': 'battery',
      'gx7pmjQfhBaDOG2XkWI2peZ66YFWkCWRjZXpTqb23O/epru+sxWyTV/3Ufs=': 'love_blast',
      'pGLo7HKNk1i4djkicmJXf6iWEyd+pfPBjbsHmd3WcX0Ierm2UdnRR7UINvI=': 'mystery_drop',
    };

    const mapped = GIFT_ID_MAP[secGiftId];
    if (mapped) {
      console.log(`[Room:${this.roomId}] Gift mapped: ${secGiftId.substring(0, 20)}... → ${mapped}`);
      return mapped;
    }

    console.warn(`[Room:${this.roomId}] ⚠️ Unknown sec_gift_id: ${secGiftId}, treating as fairy_wand`);
    return 'fairy_wand';
  }

  // ==================== 向后兼容旧消息入口 ====================

  /**
   * 处理来自客户端的WebSocket消息（兼容旧版调用入口）
   * 从消息中提取playerId，委托给 handleClientMessage
   */
  handleMessage(ws, msg) {
    const playerId = msg.playerId || (msg.data && msg.data.playerId) || 'host';
    this.handleClientMessage(ws, playerId, msg);
  }

  // ==================== 状态查询 ====================

  getInfo() {
    return {
      roomId: this.roomId,
      status: this.status,
      clientCount: this.clients.size,
      gameState: this.gameEngine.state,
      playerCount: this.playerManager.getTotalCount(),
      hostId: this.hostId,
      isHostConnected: this._isHostConnected,
      simulatorEnabled: this.simulator.isEnabled(),
      createdAt: this.createdAt,
      lastActiveAt: this.lastActiveAt
    };
  }
}

module.exports = Room;
