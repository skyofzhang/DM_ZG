/**
 * 弹幕模拟器
 * 自动生成假弹幕/礼物事件用于测试
 *
 * 默认模式(defaultMode): 每1~3秒随机弹幕评论，每15~45秒随机礼物（随机tier，1~3个）
 * 展示模式(showcaseMode): 每3秒从tier1到tier6依次触发，循环
 * 压测模式(stressMode): 每500ms发一次礼物，压测性能
 * 旧默认模式(start): 轮流送礼（向后兼容）
 * 旧展示模式(startShowcase): 6种礼物轮流，间隔5秒（向后兼容）
 * 审核演示(startReviewDemo): 完整功能覆盖（向后兼容）
 */

const { GIFTS } = require('./GiftConfig');

// 随机中文名生成
const SURNAMES = ['张', '李', '王', '赵', '刘', '陈', '杨', '黄', '周', '吴'];
const NAMES = ['小明', '大壮', '美美', '强强', '欢欢', '乐乐', '豆豆', '甜甜', '阿宝', '旺财',
               '铁柱', '翠花', '狗蛋', '二狗', '建国', '秀英', '春花', '富贵', '大力', '小花'];

// 弹幕关键词池（触发免费tier1小猪障碍）
const COMMENT_KEYWORDS = ['冲', '666', '冲冲冲', '666', '冲', '加油'];

// 6种礼物从低到高（tier1~tier6）
const GIFT_CYCLE = ['fairy_wand', 'ability_pill', 'donut', 'battery', 'love_blast', 'mystery_drop'];

// 本地辅助函数（不再从GiftConfig导入，自行实现）
function getGift(giftId) {
  return GIFTS[giftId] || null;
}

function getRandomGiftId() {
  return GIFT_CYCLE[Math.floor(Math.random() * GIFT_CYCLE.length)];
}

class BarrageSimulator {
  /**
   * @param {object} gameEngine     - GameEngine实例（检查游戏状态）
   * @param {object} playerManager  - PlayerManager实例（向后兼容旧模式）
   * @param {function} processGift  - 旧版processGift回调（向后兼容）
   * @param {function} broadcast    - 广播函数（向后兼容旧模式）
   * @param {object} roomCallbacks  - { handleComment, handleLike }（向后兼容）
   * @param {object} [room]         - Room实例（新API：room.processGift / room.handleDouyinComment）
   */
  constructor(gameEngine, playerManager, processGift, broadcast, roomCallbacks, room) {
    this.gameEngine = gameEngine;
    this.playerManager = playerManager;
    this.processGift = processGift;
    this.broadcast = broadcast;
    this.room = room || null;
    this.enabled = false;
    this.playerCounter = 0;

    // Room级别的回调（旧模式：审核演示/666/点赞）
    this.roomCallbacks = roomCallbacks || {};

    // 100个固定假人池：保证跨局同一批ID，数据可追溯
    this.playerPool = [];
    this._initFixedPlayerPool(100);

    // 轮流送礼索引（展示模式共用）
    this.giftCycleIndex = 0;

    // 定时器
    this.joinTimer = null;
    this.giftTimer = null;
    this.commentTimer = null;
    this.showcaseTimer = null;
    this.stressTimer = null;
    this.reviewTimer = null;

    // 模式标记（内部用 _isXxxMode 前缀，避免与同名方法冲突）
    this._isDefaultMode = false;
    this._isShowcaseMode = false;
    this._isStressMode = false;
    this._isReviewMode = false;
  }

  /**
   * 初始化固定假人池：sim_001 ~ sim_N
   * 每个假人有固定ID和名字，跨局复用以支持连胜/SP累积
   */
  _initFixedPlayerPool(count) {
    this.playerPool = [];
    const styles = ['adventurer', 'avataaars', 'bottts', 'fun-emoji', 'lorelei'];
    for (let i = 1; i <= count; i++) {
      const id = `sim_${String(i).padStart(3, '0')}`;
      const name = `${SURNAMES[i % SURNAMES.length]}${NAMES[i % NAMES.length]}`;
      const style = styles[i % styles.length];
      const avatarUrl = `https://api.dicebear.com/7.x/${style}/png?seed=${id}&size=128`;
      this.playerPool.push({ id, name, avatarUrl });
    }
    this.playerCounter = count;
    console.log(`[BarrageSimulator] 初始化${count}个固定假人池（含头像）`);
  }

  // ==================== 新版主要模式入口 ====================

  /**
   * 默认模拟模式（新版跑酷游戏）：
   * - 每1~3秒随机发弹幕评论（冲/666等关键词，触发免费tier1障碍）
   * - 每15~45秒随机发礼物（随机tier 1~6，1~3个）
   * 通过 room.processGift() 和 room.handleDouyinComment() 驱动
   */
  defaultMode() {
    if (this.enabled) this.stop();
    this.enabled = true;
    this._isDefaultMode = true;
    this._isShowcaseMode = false;
    this._isStressMode = false;
    this._isReviewMode = false;
    this.giftCycleIndex = 0;
    console.log('[SIM] 默认模式启动：弹幕评论(1~3s间隔) + 随机礼物(15~45s，tier随机，1~3个)');

    this._scheduleDefaultComment();
    this._scheduleDefaultGift();
  }

  /**
   * 展示模式（新版）：
   * 每3秒从tier1开始依次触发到tier6，循环往复
   * 通过 room.processGift() 驱动
   */
  showcaseMode() {
    if (this.enabled) this.stop();
    this.enabled = true;
    this._isShowcaseMode = true;
    this._isDefaultMode = false;
    this._isStressMode = false;
    this._isReviewMode = false;
    this.giftCycleIndex = 0;
    console.log('[SIM] 展示模式启动：tier1→tier2→...→tier6 每3秒循环');

    this._scheduleShowcaseModeGift();
  }

  /**
   * 压测模式：每500ms发一次随机礼物，用于压测客户端/服务端性能
   * 通过 room.processGift() 驱动
   */
  stressMode() {
    if (this.enabled) this.stop();
    this.enabled = true;
    this._isStressMode = true;
    this._isDefaultMode = false;
    this._isShowcaseMode = false;
    this._isReviewMode = false;
    console.log('[SIM] 压测模式启动：每500ms发一次随机礼物');

    this.stressTimer = setInterval(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateStressGift();
      }
    }, 500);
  }

  // ==================== 新模式内部调度 ====================

  _scheduleDefaultComment() {
    if (!this.enabled || !this._isDefaultMode) return;
    const delay = 1000 + Math.random() * 2000; // 1~3秒
    this.commentTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateDefaultComment();
      }
      this._scheduleDefaultComment();
    }, delay);
  }

  _scheduleDefaultGift() {
    if (!this.enabled || !this._isDefaultMode) return;
    const delay = 15000 + Math.random() * 30000; // 15~45秒
    this.giftTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateDefaultGift();
      }
      this._scheduleDefaultGift();
    }, delay);
  }

  _scheduleShowcaseModeGift() {
    if (!this.enabled || !this._isShowcaseMode) return;
    this.showcaseTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateShowcaseModeGift();
      }
      this._scheduleShowcaseModeGift();
    }, 3000);
  }

  _scheduleStressGift() {
    if (!this.enabled || !this._isStressMode) return;
    this.stressTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateStressGift();
      }
      this._scheduleStressGift();
    }, 500);
  }

  // ==================== 新模式模拟操作 ====================

  _simulateDefaultComment() {
    const player = this._getRandomSimPlayer();
    const keyword = COMMENT_KEYWORDS[Math.floor(Math.random() * COMMENT_KEYWORDS.length)];
    console.log(`[SIM] 弹幕: ${player.name} 发送 "${keyword}"`);
    this._callProcessComment(player, keyword);
  }

  _simulateDefaultGift() {
    const player = this._getRandomSimPlayer();
    const tierIndex = Math.floor(Math.random() * GIFT_CYCLE.length); // 随机tier 1~6
    const giftId = GIFT_CYCLE[tierIndex];
    const count = Math.floor(Math.random() * 3) + 1; // 1~3个
    const gift = getGift(giftId);
    console.log(`[SIM] 礼物: ${player.name} 送出 ${gift ? gift.name : giftId} ×${count} (tier${tierIndex + 1})`);
    this._callProcessGift(player, giftId, count);
  }

  _simulateShowcaseModeGift() {
    const player = this._getRandomSimPlayer();
    const giftId = GIFT_CYCLE[this.giftCycleIndex];
    const gift = getGift(giftId);
    console.log(`[SIM-展示] tier${this.giftCycleIndex + 1}: ${player.name} 送出 ${gift ? gift.name : giftId}`);
    this._callProcessGift(player, giftId, 1);
    this.giftCycleIndex = (this.giftCycleIndex + 1) % GIFT_CYCLE.length;
  }

  _simulateStressGift() {
    const player = this._getRandomSimPlayer();
    const giftId = getRandomGiftId();
    const gift = getGift(giftId);
    console.log(`[SIM-压测] ${player.name} 送出 ${gift ? gift.name : giftId}`);
    this._callProcessGift(player, giftId, 1);
  }

  // ==================== Room API调用封装 ====================

  /**
   * 调用礼物处理：优先使用 room.processGift()，回退到旧版回调
   */
  _callProcessGift(player, giftId, count) {
    if (this.room && typeof this.room.processGift === 'function') {
      // room.processGift(secOpenId, giftId, giftCount, nickname, avatarUrl)
      this.room.processGift(player.id, giftId, count, player.name, player.avatarUrl || '');
    } else if (typeof this.processGift === 'function') {
      // 旧版回调（camp传null，新游戏无阵营概念）
      this.processGift(player.id, giftId, count, player.name, player.avatarUrl || '');
    }
  }

  /**
   * 调用弹幕评论处理：优先使用 room.handleDouyinComment()，回退到旧版回调
   */
  _callProcessComment(player, content) {
    if (this.room && typeof this.room.handleDouyinComment === 'function') {
      this.room.handleDouyinComment(player.id, player.name, player.avatarUrl || '', content);
    } else if (this.roomCallbacks && typeof this.roomCallbacks.handleComment === 'function') {
      this.roomCallbacks.handleComment(player.id, player.name, player.avatarUrl || '', content);
    }
  }

  /**
   * 从假人池随机取一个玩家（新版方法，无需判断阵营）
   */
  _getRandomSimPlayer() {
    return this.playerPool[Math.floor(Math.random() * this.playerPool.length)];
  }

  // ==================== 旧版默认模式（向后兼容） ====================

  /**
   * 旧版默认模拟模式：
   * - 先加入6个玩家（左右各3）
   * - 然后每3~5秒轮流送1个礼物（从仙女棒到神秘空投循环）
   * - 同时每2秒缓慢加入新玩家（30%概率）
   */
  start() {
    if (this.enabled) return;
    this.enabled = true;
    this._isShowcaseMode = false;
    this._isReviewMode = false;
    this._isDefaultMode = false;
    this._isStressMode = false;
    this.giftCycleIndex = 0;
    console.log('[SIM] 弹幕模拟器已开启（轮流送礼模式：3~5秒间隔，低→高循环）');

    // 先加入6个玩家
    for (let i = 0; i < 6; i++) {
      this._simulateJoin();
    }

    // 轮流送礼
    this._scheduleCycleGift();
    // 缓慢加入新玩家
    this._scheduleJoin();
  }

  /**
   * 旧版展示模式：6种礼物按顺序轮流送，间隔5秒，每次1个
   */
  startShowcase() {
    if (this.enabled) this.stop();
    this.enabled = true;
    this._isShowcaseMode = true;
    this._isReviewMode = false;
    this._isDefaultMode = false;
    this._isStressMode = false;
    this.giftCycleIndex = 0;
    console.log('[SIM] 礼物展示模式已开启 - 6种礼物轮流送，间隔5秒');

    // 先快速加入6个玩家（左右各3）
    for (let i = 0; i < 6; i++) {
      this._simulateJoin();
    }

    // 开始轮流送礼
    this._scheduleShowcaseGift();
  }

  /**
   * ==================== 审核演示模式 ====================
   * 完整功能覆盖，按时间线编排所有功能点，适合录屏提交平台审核
   */
  startReviewDemo() {
    if (this.enabled) this.stop();
    this.enabled = true;
    this._isShowcaseMode = false;
    this._isReviewMode = true;
    this._isDefaultMode = false;
    this._isStressMode = false;
    this._reviewStepIndex = 0;
    this._reviewTimers = [];

    this._reviewBiasCamp = Math.random() < 0.5 ? 'left' : 'right';
    this._reviewBiasRatio = 0.70;

    console.log('[SIM] ===== 审核演示模式启动 =====');
    console.log(`[SIM] 偏向阵营: ${this._reviewBiasCamp} (${this._reviewBiasRatio * 100}%礼物偏向)`);
    console.log('[SIM] 时间线: P1入场(0~15s) → P2礼物展示(15~45s) → P3升级(45~75s) → P4指令(75~95s) → P5混合互动(95s+)');

    this._buildReviewTimeline();
  }

  /**
   * 构建审核演示时间线
   */
  _buildReviewTimeline() {
    const schedule = (delayMs, fn, label) => {
      const timer = setTimeout(() => {
        if (!this.enabled || !this._isReviewMode) return;
        if (this.gameEngine.state !== 'running') return;
        console.log(`[SIM-审核] ${label}`);
        fn();
      }, delayMs);
      this._reviewTimers.push(timer);
    };

    let t = 0;

    // ========== Phase 1: 玩家入场 [0~15s] ==========
    console.log('[SIM-审核] Phase 1: 玩家入场（20人，每0.6秒1人）');
    for (let i = 0; i < 20; i++) {
      const camp = i % 2 === 0 ? 'left' : 'right';
      schedule(t, () => this._simulateJoinCamp(camp), `P1: 玩家${i + 1}加入${camp}阵营`);
      t += 600;
    }

    // ========== Phase 2: 6种礼物逐一展示 [15~45s] ==========
    t = 15000;
    console.log('[SIM-审核] Phase 2: 6种礼物展示（每4秒1种）');
    const giftNames = ['仙女棒', '能力药丸', '甜甜圈', '能量电池', '爱的爆炸', '神秘空投'];
    for (let i = 0; i < GIFT_CYCLE.length; i++) {
      const giftId = GIFT_CYCLE[i];
      const giftName = giftNames[i];
      const camp = i % 2 === 0 ? 'left' : 'right';
      schedule(t, () => {
        const player = this._getPlayerByCamp(camp);
        if (player) {
          this.processGift(player.id, player.name, player.camp, giftId, 1);
        }
      }, `P2: ${giftName}(tier${i + 1}) → ${camp}阵营`);
      t += 4000;
    }

    // ========== Phase 3: 升级系统展示 [45~75s] ==========
    t = 45000;
    console.log('[SIM-审核] Phase 3: 升级系统展示（连续仙女棒升级）');
    const upgradeBatches = [
      { count: 10, delay: 0,     note: '送10根仙女棒(接近Lv2)' },
      { count: 2,  delay: 2000,  note: '再送2根→升级到Lv.2!' },
      { count: 30, delay: 4000,  note: '送30根(累计42)' },
      { count: 36, delay: 6000,  note: '再送36根→升级到Lv.3!(累计78)' },
      { count: 90, delay: 8000,  note: '送90根(累计168)' },
      { count: 98, delay: 10000, note: '再送98根→升级到Lv.4!(累计266)' },
    ];

    for (const batch of upgradeBatches) {
      schedule(t + batch.delay, () => {
        const player = this._getPlayerByCamp('left');
        if (player) {
          this.processGift(player.id, player.name, player.camp, 'fairy_wand', batch.count);
        }
      }, `P3: 左阵营${batch.note}`);
    }

    schedule(t + 3000, () => {
      const player = this._getPlayerByCamp('right');
      if (player) {
        this.processGift(player.id, player.name, player.camp, 'fairy_wand', 12);
      }
    }, 'P3: 右阵营送12根仙女棒→Lv.2');

    schedule(t + 9000, () => {
      const player = this._getPlayerByCamp('right');
      if (player) {
        this.processGift(player.id, player.name, player.camp, 'fairy_wand', 66);
      }
    }, 'P3: 右阵营再送66根→Lv.3');

    // ========== Phase 4: 666指令 + 点赞展示 [75~95s] ==========
    t = 75000;
    console.log('[SIM-审核] Phase 4: 666指令+点赞展示');

    for (let i = 0; i < 4; i++) {
      const camp = i % 2 === 0 ? 'left' : 'right';
      schedule(t + i * 2500, () => {
        const player = this._getPlayerByCamp(camp);
        if (player && this.roomCallbacks.handleComment) {
          this.roomCallbacks.handleComment(player.id, player.name, player.avatarUrl || '', '666');
        }
      }, `P4: ${camp}阵营玩家发送666`);
    }

    const likeCounts = [5, 12, 30];
    for (let i = 0; i < 3; i++) {
      schedule(t + 12000 + i * 2500, () => {
        const camp = i % 2 === 0 ? 'left' : 'right';
        const player = this._getPlayerByCamp(camp);
        if (player && this.roomCallbacks.handleLike) {
          this.roomCallbacks.handleLike(player.id, player.name, player.avatarUrl || '', likeCounts[i]);
        }
      }, `P4: 点赞×${likeCounts[i]}`);
    }

    // ========== Phase 5: 混合高频互动 [95s+] ==========
    t = 95000;
    console.log('[SIM-审核] Phase 5: 混合高频互动（持续到对局结束）');

    schedule(t, () => {
      const player = this._getPlayerByCamp('left');
      if (player) {
        this.processGift(player.id, player.name, player.camp, 'love_blast', 1);
      }
    }, 'P5: 左阵营送爱的爆炸→橘子大幅偏移');

    schedule(t + 5000, () => {
      const player = this._getPlayerByCamp('right');
      if (player) {
        this.processGift(player.id, player.name, player.camp, 'battery', 2);
      }
    }, 'P5: 右阵营送2个能量电池反击');

    schedule(t + 10000, () => {
      this._startMixedLoop();
    }, 'P5: 启动持续混合互动循环');

    schedule(t + 5000, () => {
      this._startSlowJoinLoop();
    }, 'P5: 启动持续玩家加入');
  }

  /**
   * 混合互动循环（Phase 5）
   * 每2秒执行一个随机事件：送礼(50%) / 666(25%) / 点赞(25%)
   */
  _startMixedLoop() {
    if (!this.enabled || !this._isReviewMode) return;

    const doMixed = () => {
      if (!this.enabled || !this._isReviewMode) return;
      if (this.gameEngine.state !== 'running') return;

      const rand = Math.random();
      const biasRatio = this._reviewBiasRatio || 0.5;
      const biasCamp = this._reviewBiasCamp || 'left';
      const camp = Math.random() < biasRatio ? biasCamp : (biasCamp === 'left' ? 'right' : 'left');
      const player = this._getPlayerByCamp(camp);
      if (!player) return;

      if (rand < 0.50) {
        const giftId = getRandomGiftId();
        const gift = getGift(giftId);
        const count = (player.camp === biasCamp && Math.random() < 0.4) ? 2 : 1;
        console.log(`[SIM-审核] 混合: ${player.name} 送 ${gift?.name || giftId}×${count}`);
        this.processGift(player.id, player.name, player.camp, giftId, count);
      } else if (rand < 0.75) {
        if (this.roomCallbacks.handleComment) {
          console.log(`[SIM-审核] 混合: ${player.name} 发送666`);
          this.roomCallbacks.handleComment(player.id, player.name, player.avatarUrl || '', '666');
        }
      } else {
        const likeNum = Math.floor(Math.random() * 20) + 1;
        if (this.roomCallbacks.handleLike) {
          console.log(`[SIM-审核] 混合: ${player.name} 点赞×${likeNum}`);
          this.roomCallbacks.handleLike(player.id, player.name, player.avatarUrl || '', likeNum);
        }
      }
    };

    const loop = () => {
      if (!this.enabled || !this._isReviewMode) return;
      doMixed();
      this.reviewTimer = setTimeout(loop, 2000);
    };
    loop();
  }

  /**
   * 持续缓慢加入新玩家（Phase 5）
   */
  _startSlowJoinLoop() {
    if (!this.enabled || !this._isReviewMode) return;

    const loop = () => {
      if (!this.enabled || !this._isReviewMode) return;
      if (this.gameEngine.state === 'running') {
        this._simulateJoin();
      }
      this.joinTimer = setTimeout(loop, 3000);
    };
    loop();
  }

  /**
   * 获取指定阵营的一个随机玩家（旧模式专用）
   */
  _getPlayerByCamp(camp) {
    const players = [];
    for (const [id, p] of this.playerManager.players) {
      if (p.camp === camp) players.push(p);
    }
    if (players.length === 0) return null;
    return players[Math.floor(Math.random() * players.length)];
  }

  /**
   * 加入指定阵营（旧模式专用）
   */
  _simulateJoinCamp(camp) {
    const available = this.playerPool.filter(p => !this.playerManager.players.has(p.id));
    if (available.length === 0) return;
    const picked = available[Math.floor(Math.random() * available.length)];

    const avatarUrl = picked.avatarUrl || '';
    const result = this.playerManager.joinCamp(picked.id, picked.name, avatarUrl, camp);
    if (result.success) {
      this.gameEngine.addForce(camp, 10);
      this.playerManager.addContribution(picked.id, 10);

      const vipInfo = this.playerManager.getVipInfo(picked.id);
      this.broadcast({
        type: 'player_joined',
        timestamp: Date.now(),
        data: {
          playerId: picked.id,
          playerName: picked.name,
          avatarUrl,
          camp,
          totalLeft: result.totalLeft,
          totalRight: result.totalRight,
          isVip: vipInfo?.isVip || false,
          vipRank: vipInfo?.vipRank || 0,
          vipTitle: vipInfo?.vipTitle || '',
          vipType: vipInfo?.vipType || ''
        }
      });

      this.broadcast({
        type: 'ranking_update',
        timestamp: Date.now(),
        data: this.playerManager.getAllRankings()
      });
    }
  }

  stop() {
    this.enabled = false;
    this._isDefaultMode = false;
    this._isShowcaseMode = false;
    this._isStressMode = false;
    this._isReviewMode = false;
    if (this.joinTimer)    clearTimeout(this.joinTimer);
    if (this.giftTimer)    clearTimeout(this.giftTimer);
    if (this.commentTimer) clearTimeout(this.commentTimer);
    if (this.showcaseTimer) clearTimeout(this.showcaseTimer);
    if (this.stressTimer)  clearInterval(this.stressTimer);
    if (this.reviewTimer)  clearTimeout(this.reviewTimer);
    this.joinTimer = null;
    this.giftTimer = null;
    this.commentTimer = null;
    this.showcaseTimer = null;
    this.stressTimer = null;
    this.reviewTimer = null;

    // 清理审核模式的所有定时器
    if (this._reviewTimers) {
      for (const t of this._reviewTimers) clearTimeout(t);
      this._reviewTimers = [];
    }

    console.log('[SIM] 弹幕模拟器已关闭');
  }

  // ==================== 旧默认模式：轮流送礼 ====================

  /**
   * 旧默认模式的礼物调度：3~5秒间隔，从低级到高级循环
   */
  _scheduleCycleGift() {
    if (!this.enabled || this._isShowcaseMode || this._isReviewMode) return;
    const delay = 3000 + Math.random() * 2000;
    this.giftTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateCycleGift();
      }
      this._scheduleCycleGift();
    }, delay);
  }

  /**
   * 送出当前轮次的礼物（固定1个，从低到高循环）
   */
  _simulateCycleGift() {
    const player = this.playerManager.getRandomPlayer();
    if (!player) return;

    const giftId = GIFT_CYCLE[this.giftCycleIndex];
    const gift = getGift(giftId);
    if (!gift) return;

    console.log(`[SIM] 轮流送礼 ${this.giftCycleIndex + 1}/6: ${player.name}(${player.camp}) 送出 ${gift.name}`);
    this.processGift(player.id, player.name, player.camp, giftId, 1);

    this.giftCycleIndex = (this.giftCycleIndex + 1) % GIFT_CYCLE.length;
  }

  // ==================== 旧展示模式 ====================

  _scheduleShowcaseGift() {
    if (!this.enabled || !this._isShowcaseMode) return;
    this.showcaseTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running') {
        this._simulateShowcaseGift();
      }
      this._scheduleShowcaseGift();
    }, 5000);
  }

  _simulateShowcaseGift() {
    const player = this.playerManager.getRandomPlayer();
    if (!player) return;

    const giftId = GIFT_CYCLE[this.giftCycleIndex];
    const gift = getGift(giftId);
    if (!gift) return;

    console.log(`[SIM-展示] 第${this.giftCycleIndex + 1}/6: ${player.name} 送出 ${gift.name} (${giftId})`);
    this.processGift(player.id, player.name, player.camp, giftId, 1);

    this.giftCycleIndex = (this.giftCycleIndex + 1) % GIFT_CYCLE.length;
  }

  // ==================== 旧玩家加入 ====================

  _scheduleJoin() {
    if (!this.enabled || this._isReviewMode) return;
    this.joinTimer = setTimeout(() => {
      if (this.gameEngine.state === 'running' && Math.random() < 0.3) {
        this._simulateJoin();
      }
      this._scheduleJoin();
    }, 2000);
  }

  _simulateJoin() {
    const available = this.playerPool.filter(p => !this.playerManager.players.has(p.id));
    if (available.length === 0) return;
    const picked = available[Math.floor(Math.random() * available.length)];

    const camp = Math.random() < 0.5 ? 'left' : 'right';
    const avatarUrl = picked.avatarUrl || '';
    const result = this.playerManager.joinCamp(picked.id, picked.name, avatarUrl, camp);
    if (result.success) {
      this.gameEngine.addForce(camp, 10);
      this.playerManager.addContribution(picked.id, 10);

      const vipInfo = this.playerManager.getVipInfo(picked.id);
      this.broadcast({
        type: 'player_joined',
        timestamp: Date.now(),
        data: {
          playerId: picked.id,
          playerName: picked.name,
          avatarUrl,
          camp,
          totalLeft: result.totalLeft,
          totalRight: result.totalRight,
          isVip: vipInfo?.isVip || false,
          vipRank: vipInfo?.vipRank || 0,
          vipTitle: vipInfo?.vipTitle || '',
          vipType: vipInfo?.vipType || ''
        }
      });

      this.broadcast({
        type: 'ranking_update',
        timestamp: Date.now(),
        data: this.playerManager.getAllRankings()
      });
    }
  }

  isEnabled() {
    return this.enabled;
  }
}

module.exports = BarrageSimulator;
