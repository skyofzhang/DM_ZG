/**
 * 礼物配置模块
 * 定义所有礼物类型及障碍物派遣配置
 *
 * waveCount: 客户端分多少波派遣，每波间隔 2s（WAVE_INTERVAL）
 * waveSize:  每波激活几只，客户端每帧最多激活3只（SPAWN_PER_FRAME），不卡顿
 * 总数 = waveCount × waveSize
 *   tier4: 3×6=18   tier5: 5×6=30   tier6: 5×8=40
 */

const GIFTS = {
  fairy_wand: {
    id: 'fairy_wand',
    name: '仙女棒',
    price: 0.1,
    tier: 1,
    waveCount: 1,   // 波次数量
    waveSize: 3,    // 每波只数（减半）
    collisionPenalty: 1.5
  },
  ability_pill: {
    id: 'ability_pill',
    name: '能力药丸',
    price: 10,
    tier: 2,
    waveCount: 1,
    waveSize: 8,
    collisionPenalty: 3.0
  },
  donut: {
    id: 'donut',
    name: '甜甜圈',
    price: 52,
    tier: 3,
    waveCount: 2,
    waveSize: 5,
    collisionPenalty: 5.0
  },
  battery: {
    id: 'battery',
    name: '能量电池',
    price: 99,
    tier: 4,
    waveCount: 3,
    waveSize: 6,   // 3×6=18（原3×5=15）
    collisionPenalty: 8.0
  },
  love_blast: {
    id: 'love_blast',
    name: '爱的爆炸',
    price: 199,
    tier: 5,
    waveCount: 5,  // 5×6=30（原3×5=15），5波拉开8s，不卡顿
    waveSize: 6,
    collisionPenalty: 15.0
  },
  mystery_drop: {
    id: 'mystery_drop',
    name: '神秘空投',
    price: 520,
    tier: 6,
    waveCount: 5,  // 5×8=40（原4×5=20），5波拉开8s，不卡顿
    waveSize: 8,
    collisionPenalty: 30.0
  }
};

function getContributionValue(giftId, giftCount) {
  const gift = GIFTS[giftId];
  if (!gift) return 0;
  return Math.round(gift.price * giftCount * 10);
}

module.exports = { GIFTS, getContributionValue };
