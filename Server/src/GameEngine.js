/**
 * 游戏引擎模块（跑酷版）
 * 管理游戏状态机、计时器、障碍物生成、距离统计
 *
 * 核心设计：
 * - 主角移动完全由客户端键盘控制，服务端不参与速度计算
 * - 服务端负责：障碍物生成（礼物触发）、游戏计时、距离统计（接收客户端上报）
 * - 每200ms tick推送一次 run_update
 */

const DIFFICULTY_CONFIG = {
  easy:   { duration: 900,  targetDistance: 500,  decayRate: 2.5, minSpeed: 0.3 },
  normal: { duration: 1800, targetDistance: 1000, decayRate: 2.0, minSpeed: 0.3 },
  hard:   { duration: 3600, targetDistance: 2000, decayRate: 1.5, minSpeed: 0.3 }
};

const TIER_CONFIG = {
  1: { name: '小猪',     lifetime: 15000, collisionPenalty: 1.5  },
  2: { name: '小熊',     lifetime: 15000, collisionPenalty: 3.0  },
  3: { name: '牛群',     lifetime: 15000, collisionPenalty: 5.0  },
  4: { name: '大象',     lifetime: 15000, collisionPenalty: 8.0  },
  5: { name: '暴力水豚', lifetime: 15000, collisionPenalty: 15.0 },
  6: { name: '宇宙豚王', lifetime: 15000, collisionPenalty: 30.0 }
};

class GameEngine {
  constructor(config, broadcast, playerManager) {
    this.config = config;
    this.broadcast = broadcast;
    this.playerManager = playerManager;

    // 游戏状态
    this.state = 'idle';
    this.difficulty = 'easy';
    this.matchDuration = 900;
    this.remainingTime = 900;

    // tick 控制
    this._tickCounter = 0;
    this._tickInterval = null;

    // 主角数据（客户端上报）
    this.heroDistance = 0;
    this.heroSpeed = 0;

    // 难度目标
    this.targetDistance = 500;
    this.goalReached = false;

    // 障碍物列表
    this.obstacles = [];
    this.obstacleCounter = 0;
    this.totalObstaclesSpawned = 0;
    this.totalCollisions = 0;

    // 防作弊首次上报标志
    this._firstPositionReceived = false;

    // 兼容字段（旧协议兼容）
    this.leftForce = 0;
    this.rightForce = 0;
    this.orangePos = 0;
    this.heroBaseSpeed = 5;
    this.heroCurrentSpeed = 5;
  }

  /**
   * 开始游戏
   * @param {string} difficulty - 'easy' | 'normal' | 'hard'
   */
  startGame(difficulty = 'easy') {
    // 如果已在运行或结算中，先强制重置到 idle 再开始新局
    if (this.state === 'running' || this.state === 'settlement') {
      console.log(`[GameEngine] startGame: state=${this.state}, resetting to idle first`);
      if (this._tickInterval) {
        clearInterval(this._tickInterval);
        this._tickInterval = null;
      }
      this.state = 'idle';
    }

    if (this.state !== 'idle') {
      console.log(`[GameEngine] startGame ignored, state=${this.state}`);
      return;
    }

    const diffConf = DIFFICULTY_CONFIG[difficulty] || DIFFICULTY_CONFIG.easy;
    this.difficulty = difficulty;
    this.matchDuration = diffConf.duration;
    this.remainingTime = diffConf.duration;
    this.targetDistance = diffConf.targetDistance;

    // 重置游戏数据
    this.heroDistance = 0;
    this.heroSpeed = 0;
    this.goalReached = false;
    this.obstacles = [];
    this.obstacleCounter = 0;
    this.totalObstaclesSpawned = 0;
    this.totalCollisions = 0;
    this._firstPositionReceived = false;
    this._tickCounter = 0;

    // 兼容字段
    this.leftForce = 0;
    this.rightForce = 0;
    this.orangePos = 0;
    this.heroBaseSpeed = 5;
    this.heroCurrentSpeed = 5;

    this.state = 'running';

    this._broadcastGameState();

    // 启动200ms tick
    this._tickInterval = setInterval(() => {
      this._tick();
    }, 200);

    console.log(`[GameEngine] Game started: difficulty=${difficulty}, duration=${this.matchDuration}s, target=${this.targetDistance}m`);
  }

  /**
   * 重置游戏（Room.reset_game / Room.destroy 调用）
   */
  reset() {
    this.resetToIdle();
  }

  /**
   * 暂停 tick（客户端断线时调用）
   * 保留 state='running'，仅停止 tick interval
   */
  pause() {
    if (this._tickInterval) {
      clearInterval(this._tickInterval);
      this._tickInterval = null;
    }
    console.log('[GameEngine] Paused');
  }

  /**
   * 恢复 tick（客户端重连时调用）
   * 仅在 state='running' 时重启 tick interval
   */
  resume() {
    if (this.state !== 'running') return;
    if (this._tickInterval) return; // 已在运行
    this._tickInterval = setInterval(() => {
      this._tick();
    }, 200);
    console.log('[GameEngine] Resumed');
  }

  /**
   * 重置到idle状态
   */
  resetToIdle() {
    if (this._tickInterval) {
      clearInterval(this._tickInterval);
      this._tickInterval = null;
    }

    this.state = 'idle';
    this.difficulty = 'easy';
    this.matchDuration = 900;
    this.remainingTime = 900;
    this._tickCounter = 0;
    this.heroDistance = 0;
    this.heroSpeed = 0;
    this.targetDistance = 500;
    this.goalReached = false;
    this.obstacles = [];
    this.obstacleCounter = 0;
    this.totalObstaclesSpawned = 0;
    this.totalCollisions = 0;
    this._firstPositionReceived = false;

    // 兼容字段
    this.leftForce = 0;
    this.rightForce = 0;
    this.orangePos = 0;
    this.heroBaseSpeed = 5;
    this.heroCurrentSpeed = 5;

    this._broadcastGameState();
    console.log('[GameEngine] Reset to idle');
  }

  /**
   * 每200ms tick一次
   */
  _tick() {
    if (this.state !== 'running') return;

    this._tickCounter++;

    // 每5个tick=1秒，减少倒计时
    if (this._tickCounter % 5 === 0) {
      this.remainingTime -= 1;

      // 最后60秒广播倒计时
      if (this.remainingTime <= 60) {
        this.broadcast({
          type: 'countdown',
          timestamp: Date.now(),
          data: { remainingTime: this.remainingTime }
        });
      }

      // 时间耗尽
      if (this.remainingTime <= 0) {
        this._endGame('timeout');
        return;
      }
    }

    // 清理过期障碍物
    this._clearExpiredObstacles();

    // 广播 run_update
    this.broadcast({
      type: 'run_update',
      timestamp: Date.now(),
      data: {
        remainingTime: Math.round(this.remainingTime),
        heroDistance: Math.round(this.heroDistance * 10) / 10,
        heroSpeed: Math.round(this.heroSpeed * 10) / 10,
        obstacleCount: this.obstacles.length,
        totalObstaclesSpawned: this.totalObstaclesSpawned,
        totalCollisions: this.totalCollisions,
        goalReached: this.goalReached,
        targetDistance: this.targetDistance
      }
    });
  }

  /**
   * 处理客户端上报的主角位置
   * 防作弊：首次跳过增量检查，后续增量超6m则忽略
   */
  handleHeroPosition(data) {
    if (this.state !== 'running') return;

    const { distance, posX, speed } = data;

    if (!this._firstPositionReceived) {
      // 首次上报：记录距离，跳过增量检查
      this._firstPositionReceived = true;
      this.heroDistance = distance || 0;
      this.heroSpeed = speed || 0;
      console.log(`[GameEngine] First position received: distance=${this.heroDistance}m`);
      return;
    }

    // 后续上报：增量检查（500ms内最多6m，约12m/s最高速度）
    const delta = (distance || 0) - this.heroDistance;
    if (delta > 6) {
      console.warn(`[GameEngine] Position jump ignored: delta=${delta.toFixed(2)}m (max 6m per report)`);
      return;
    }

    // 更新位置数据（距离只增不减）
    if (distance !== undefined) this.heroDistance = Math.max(this.heroDistance, distance);
    if (speed !== undefined) this.heroSpeed = speed;

    // 检查是否达到目标终点
    if (!this.goalReached && this.heroDistance >= this.targetDistance) {
      this.goalReached = true;
      this.broadcast({
        type: 'goal_reached',
        timestamp: Date.now(),
        data: {
          distance: this.heroDistance,
          remainingTime: Math.round(this.remainingTime)
        }
      });
      console.log(`[GameEngine] Goal reached! distance=${this.heroDistance}m`);

      // 4秒后结束游戏，触发结算界面（GoalReachedPanel 动画约3.3秒，4秒后安全切换）
      setTimeout(() => {
        if (this.state === 'running') {
          this._endGame('goal_reached');
        }
      }, 4000);
    }
  }

  /**
   * 处理客户端上报的碰撞事件
   */
  handleHeroCollision(data) {
    if (this.state !== 'running') return;

    this.totalCollisions++;

    const { obstacleId, tier, posX } = data;
    console.log(`[GameEngine] Hero collision: obstacleId=${obstacleId}, tier=${tier}, totalCollisions=${this.totalCollisions}`);

    // 标记对应障碍物已碰撞
    const obstacle = this.obstacles.find(o => o.id === obstacleId);
    if (obstacle) {
      obstacle.hasCollided = true;
    }
  }

  /**
   * 生成障碍物（礼物触发）
   */
  spawnObstacle(tier, count, sponsorId, sponsorName, sponsorAvatar, giftName, waveCount = 1) {
    if (this.state !== 'running') return;

    const tierConf = TIER_CONFIG[tier];
    if (!tierConf) {
      console.warn(`[GameEngine] Unknown tier: ${tier}`);
      return;
    }

    const spawnedIds = [];
    const now = Date.now();

    for (let i = 0; i < count; i++) {
      this.obstacleCounter++;
      this.totalObstaclesSpawned++;

      const obstacle = {
        id: this.obstacleCounter,
        tier,
        name: tierConf.name,
        collisionPenalty: tierConf.collisionPenalty,
        spawnedAt: now,
        expireAt: now + tierConf.lifetime,
        hasCollided: false,
        sponsorId: sponsorId || null,
        sponsorName: sponsorName || null,
        sponsorAvatar: sponsorAvatar || null,
        giftName: giftName || null
      };

      this.obstacles.push(obstacle);
      spawnedIds.push(obstacle.id);
    }

    // 广播障碍物派遣（count=每波数量，waveCount=总波次，客户端负责分波定时）
    this.broadcast({
      type: 'obstacle_spawned',
      timestamp: Date.now(),
      data: {
        tier,
        name: tierConf.name,
        count,        // 每波派遣数量（waveSize）
        waveCount,    // 客户端需要重复派遣的波次数
        collisionPenalty: tierConf.collisionPenalty,
        obstacleIds: spawnedIds,
        sponsorId: sponsorId || null,
        sponsorName: sponsorName || null,
        sponsorAvatar: sponsorAvatar || null,
        giftName: giftName || null
      }
    });

    console.log(`[GameEngine] Spawned ${count}x tier${tier}(${tierConf.name}), ids=[${spawnedIds.join(',')}]`);
  }

  /**
   * 清理过期障碍物
   */
  _clearExpiredObstacles() {
    if (this.obstacles.length === 0) return;

    const now = Date.now();
    const before = this.obstacles.length;
    this.obstacles = this.obstacles.filter(o => now < o.expireAt);

    const removed = before - this.obstacles.length;
    if (removed > 0) {
      console.log(`[GameEngine] Cleared ${removed} expired obstacles, remaining: ${this.obstacles.length}`);
    }
  }

  /**
   * 结束游戏
   */
  _endGame(reason) {
    if (this.state === 'settlement' || this.state === 'idle') return;

    this.state = 'settlement';

    if (this._tickInterval) {
      clearInterval(this._tickInterval);
      this._tickInterval = null;
    }

    const diffConf = DIFFICULTY_CONFIG[this.difficulty] || DIFFICULTY_CONFIG.easy;

    const finalDistance = Math.round(this.heroDistance * 10) / 10;
    const actualDuration = Math.round(this.matchDuration - this.remainingTime);

    const settlementData = this.playerManager && this.playerManager.buildRunSettlementData
      ? this.playerManager.buildRunSettlementData(
          reason,
          finalDistance,
          this.difficulty,
          actualDuration,
          this.totalObstaclesSpawned,
          this.totalCollisions
        )
      : {
          reason,
          difficulty: this.difficulty,
          finalDistance,
          actualDuration,
          totalObstacles: this.totalObstaclesSpawned,
          totalCollisions: this.totalCollisions
        };

    this.broadcast({
      type: 'game_ended',
      timestamp: Date.now(),
      data: settlementData
    });

    // 游戏结束时广播最终礼物周榜（方便结算后打开排行面板查看）
    if (this.playerManager && typeof this.playerManager.getWeeklyGiftRankings === 'function') {
      const giftEntries = this.playerManager.getWeeklyGiftRankings(10);
      this.broadcast({
        type: 'gift_weekly_ranking',
        data: { entries: giftEntries }
      });
    }

    console.log(`[GameEngine] Game ended: reason=${reason}, distance=${this.heroDistance.toFixed(1)}m, collisions=${this.totalCollisions}`);
  }

  /**
   * 获取完整游戏状态（用于断线重连）
   * 含 decayRate 字段
   */
  getFullState() {
    const diffConf = DIFFICULTY_CONFIG[this.difficulty] || DIFFICULTY_CONFIG.easy;

    return {
      state: this.state,
      difficulty: this.difficulty,
      matchDuration: this.matchDuration,
      remainingTime: Math.round(this.remainingTime),
      heroDistance: Math.round(this.heroDistance * 10) / 10,
      heroSpeed: Math.round(this.heroSpeed * 10) / 10,
      targetDistance: this.targetDistance,
      goalReached: this.goalReached,
      obstacleCount: this.obstacles.length,
      totalObstaclesSpawned: this.totalObstaclesSpawned,
      totalCollisions: this.totalCollisions,
      decayRate: diffConf.decayRate,
      minSpeed: diffConf.minSpeed || 0.3,
      // 兼容字段
      leftForce: this.leftForce,
      rightForce: this.rightForce,
      orangePos: this.orangePos,
      heroBaseSpeed: this.heroBaseSpeed,
      heroCurrentSpeed: this.heroCurrentSpeed
    };
  }

  /**
   * 广播当前游戏状态
   */
  _broadcastGameState() {
    this.broadcast({
      type: 'game_state',
      timestamp: Date.now(),
      data: this.getFullState()
    });
  }
}

module.exports = GameEngine;
