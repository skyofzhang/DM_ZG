# 卡皮巴拉整蛊冲冲冲 - 项目工作指南

## 项目概述

抖音直播弹幕互动小玩法。主播用键盘操控卡皮巴拉在无限宽跑道上奔跑并跳跃躲避障碍，观众送礼物派遣障碍动物整蛊主播。**主播可以通过操作躲避障碍物，不被命中则无减速惩罚**。服务端负责障碍物生成、计时和距离统计，客户端负责主角物理控制与表现。

## 技术栈

- **客户端**：Unity 2022.3.47f1c1 (Built-In Render Pipeline, 3D)
- **服务端**：Node.js + Express + ws (WebSocket)
- **平台**：抖音直播小玩法插件（抖音伴侣传入 -token）
- **通信**：服务端驱动 WebSocket，200ms tick 推送

## 目录结构

```
DM_ZG/
├── Assets/Scripts/
│   ├── Core/           GameManager.cs, NetworkManager.cs, MessageProtocol.cs
│   ├── Systems/        HeroController.cs, ObstacleManager.cs, TrackManager.cs, GiftHandler.cs, RankingSystem.cs
│   ├── Entity/         ObstacleUnitController.cs
│   ├── UI/             TopBarUI.cs, SettlementUI.cs, UIManager.cs, GiftNotificationUI.cs, VIPAnnouncementUI.cs, PlayerJoinNotificationUI.cs, RankingPanelUI.cs
│   ├── Config/         GameConfig.cs
│   └── Utils/          AvatarLoader.cs, ObjectPool.cs
├── Assets/Art/
│   ├── GiftGifs/       tier1-sp.webm ~ tier6-sp.webm（礼物特效视频）
│   └── VIPEntry/       vip_weekly_rank1~3.webm, vip_weekly_rank4_10.webm, vip_weekly_rank11_20.webm
│                       vip_monthly_rank1~3.webm, vip_monthly_rank4_10.webm, vip_monthly_rank11_20.webm
├── Assets/Editor/      SceneUpdater.cs, SceneGenerator.cs, BuildGame.cs, UpdateGiftRows.cs 等
├── Server/src/
│   ├── GameEngine.js   游戏引擎（计时/障碍物/距离上报接收）
│   ├── Room.js         房间容器，分发抖音事件
│   ├── RoomManager.js  多房间生命周期
│   ├── PlayerManager.js 玩家数据/排行/结算
│   ├── GiftConfig.js   礼物→障碍物配置
│   ├── DouyinAPI.js    抖音签名验证+token换取
│   └── BarrageSimulator.js 弹幕模拟器
└── docs/               开发文档
```

## 核心架构原则

1. **控制分离**：主角移动完全由客户端主播键盘控制，服务端不参与速度计算
2. **服务端职责**：障碍物生成（礼物触发）、游戏计时、距离统计（接收客户端上报）
3. **客户端上报**：客户端每 500ms 上报一次 `hero_position`（当前距离/位置/速度）
4. **200ms 障碍推送**：服务端每 200ms 广播 `run_update`（计时/障碍物信息）
5. **事件驱动 UI**：所有 UI 通过 C# 事件订阅更新，不轮询
6. **对象池复用**：障碍物单位全部走对象池，key=tier（1~6）

## 主角控制方案

| 按键 | 动作 |
|------|------|
| W / ↑ | 加速前进 |
| S / ↓ | 减速/后退（可轻微后退，防止被堵死） |
| A / ← | 向左移动 |
| D / → | 向右移动 |
| Space | 跳跃（单段跳，落地后可再跳） |

- **跑道**：宽跑道（自由横向移动区域约±6m，共12m宽）
- **障碍躲避**：主播可横向走位或跳跃越过障碍，未碰撞则**无任何惩罚**
- **碰撞惩罚**：碰撞障碍物后产生减速惩罚（客户端物理碰撞触发），上报服务端记录

## 游戏状态机

```
Idle → Connecting → Running → Settlement → Idle
       （服务端）   （游戏中）  （结算中）
```

## 开发现状

**策划案**：✅ 完成（13个文档，`E:\AIProject\reverseEngineering\doc\design\`）
**实施计划**：✅ 完成（25个TASK + TASK-FINAL，`doc\design\10_实施计划.md`）
**代码实现**：🔄 进行中（旧版拔河代码已改造为跑酷玩法）
**生产服务器**：✅ 已部署（见下方「生产环境配置」章节）

---

## ⚠️ 当前状态（重开对话必读）

### 已完成的代码修改

| 文件 | 修改内容 |
|------|---------|
| `GameManager.cs` | ParseData bug 修复（直接 FromJson，不再二次提取 data 字段） |
| `GameManager.cs` | `ChangeState()` 添加 `Debug.Log("[GM] 状态切换: {old} → {newState}")` |
| `GameManager.cs` | `HandleConnected()`：重置 `_gameStartRequested=false`，发送 `RequestResetGame()`，调用 `ShowDifficultySelect()` |
| `GameManager.cs` | `_gameStartRequested` flag：防止服务端残留 running 状态覆盖难度选择界面 |
| `GameManager.cs` | `HandleGameState()` running/countdown case：加 `if (!_gameStartRequested) break` 守卫 |
| `GameManager.cs` | `RequestStartGame(difficulty)`：设 `_gameStartRequested = true` |
| `GameManager.cs` | `ResetGame()`：设 `_gameStartRequested = false` |
| `GameManager.cs` | 新增静态事件 `OnPlayerJoined`（`Action<PlayerJoinedData>`）和 `OnGiftReceived`（`Action<GiftReceivedData>`），在 HandleMessage 的 player_joined/gift_received case 中触发 |
| `HeroController.cs` | `FixedUpdate` 中 `targetVel.z` 改为由 `_moveV` 驱动（上下键生效）|
| `MainMenuUI.cs` | `StartGameAfterConnected()` 改为调用 `UIManager.Instance?.ShowDifficultySelect()` |
| `DifficultySelectPanel.cs` | `OnClickStart()`：先调用 `ResetGame()` + `RequestResetGame()`，再 `RequestStartGame(difficulty)` |
| `DifficultySelectPanel.cs` | `Start()` 增加子节点自动查找按钮的 fallback（兼容旧场景） |
| `UIManager.cs` | 新增 `giftInfoPanel` 字段、`ToggleGiftInfoPanel()`、`AutoWirePanels()`、`WireTopBarButtons()` |
| `UIManager.cs` | `Start()` 中调用 `AutoWirePanels()` + `WireTopBarButtons()`（运行时接线 BtnEnd/BtnSettings） |
| `RankingPanelUI.cs` | `SwitchTab()` 加 `!_giftMode` 守卫，防止覆盖礼物榜重置文字 |
| `RankingPanelUI.cs` | `Start()` 末尾加 gift mode 修正块：若 `_giftMode=true`，强制写正确文字并刷新数据（修复 ShowGiftRanking 在 Start 前调用时的竞态） |
| `VIPAnnouncementUI.cs` | **完全重写**：移除 CampSystem 依赖，改为订阅 `GameManager.OnPlayerJoined`/`OnGiftReceived`，触发条件改为当局首次送礼物（详见下方专项说明） |
| `PlayerJoinNotificationUI.cs` | `campName` 固定为 `"整蛊阵营"`（不再区分香橙/柚子） |
| `SceneUpdater.cs` | 多处补全（见下方详细列表） |
| `SceneUpdater.cs` | 移除 `backgroundOverlay` 字段引用（VIPAnnouncementUI 重写后该字段已删除） |
| `SceneGenerator.cs` | 移除 `backgroundOverlay` 字段引用 |
| `BtnSettings`（场景持久监听） | 已通过 `add_persistent_listener` 连线 → `SettingsPanelUI.Toggle()` |

### SceneUpdater.cs 已添加的自动修复项

| 修复项 | 效果 |
|--------|------|
| Canvas 缺少 GraphicRaycaster → 自动补加 | **按钮点击不响应的根本原因** |
| NetworkManager.serverUrl → `ws://111.229.139.80:9001`（始终正式服） | 客户端永远连生产服务器，不再有本地/正式切换 |
| NetworkManager.httpUrl → `http://111.229.139.80:9001` | 同上（HTTP，与WS同端口，避免HTTPS防火墙问题） |
| ObstacleManager / TrackManager 加入 [Managers] | 障碍物和跑道系统正常工作 |
| CameraFollow 挂到主摄像机并 target=Hero | 摄像机跟随主角 |
| OrangeFollowCamera 禁用 | 旧相机不干扰 |
| Orange 对象禁用 | 橘子不再遮挡主角 |
| CountdownPanel 移除全屏 Image 背景 | 不再遮挡游戏视图 |
| DifficultySelectPanel 已存在时重新连线按钮 | BtnStart 等引用补全 |

---

### VIP 入场视频系统（VIPAnnouncementUI）— 当前状态

#### 触发逻辑

- **触发条件**：玩家在**本局游戏**中**第一次送礼物**时播放（每局每人只触发一次）
- **资格条件**：该玩家为周榜或月榜前20名（来自服务端 `player_joined` 的 `vipRank` 字段）
- **视频规格**：第1-3名全屏视频；第4-20名半屏叠加视频

#### 工作流程

1. 服务端 `Room.js` `processGift()` 中，**先**广播 `player_joined`（含实时计算的 VIP 排名），**后**广播 `gift_received`
2. `GameManager.OnPlayerJoined` 触发 → `VIPAnnouncementUI.HandlePlayerJoined()` 缓存 VIP 信息到 `_vipCache`
3. `GameManager.OnGiftReceived` 触发 → `VIPAnnouncementUI.HandleGiftReceived()` 查缓存 → 若首次且排名 1-20 → 入队播放

#### 关键实现细节

- `_triggeredThisSession`（HashSet）：本局已触发过的玩家，防重复
- `_vipCache`（Dictionary）：缓存 player_joined 带来的 VIP 信息
- 每局结束（`GameManager.OnRunEnded`）时清空 `_triggeredThisSession`
- 最多队列 3 个，超过丢弃
- VideoPlayer → RenderTexture → RawImage，淡入淡出

#### 视频素材路径

```
Assets/Art/VIPEntry/
  vip_weekly_rank1.webm    vip_monthly_rank1.webm
  vip_weekly_rank2.webm    vip_monthly_rank2.webm
  vip_weekly_rank3.webm    vip_monthly_rank3.webm
  vip_weekly_rank4_10.webm vip_monthly_rank4_10.webm
  vip_weekly_rank11_20.webm vip_monthly_rank11_20.webm
```

#### 场景节点结构

```
Canvas/GameUIPanel/VIPAnnouncement          ← VIPAnnouncementUI 组件所在，CanvasGroup
  ├── VIPText                               ← TextMeshProUGUI（announcementText）
  └── VideoContainer                        ← CanvasGroup（videoCanvasGroup）
        └── VideoDisplay                    ← RawImage（videoDisplay）
```

#### Inspector 字段已赋值（场景保存状态）

| 字段 | 值 |
|------|-----|
| announcementText | Canvas/GameUIPanel/VIPAnnouncement/VIPText |
| canvasGroup | Canvas/GameUIPanel/VIPAnnouncement |
| videoDisplay | Canvas/GameUIPanel/VIPAnnouncement/VideoContainer/VideoDisplay |
| videoCanvasGroup | Canvas/GameUIPanel/VIPAnnouncement/VideoContainer |
| weeklyRank1Clip ~ weeklyRank11_20Clip | Assets/Art/VIPEntry/vip_weekly_*.webm |
| monthlyRank1Clip ~ monthlyRank11_20Clip | Assets/Art/VIPEntry/vip_monthly_*.webm |

#### ⚠️ 若 Inspector 引用丢失的恢复方法

通过 Coplay MCP `set_property` 逐一重新赋值，或重写一个 Editor 脚本批量赋值。视频文件本身不会丢失（在 Assets/Art/VIPEntry/ 下）。

---

### 礼物特效系统（GiftAnimationUI）— 当前状态

#### 当前实现：VideoPlayer（WebM 视频）

- **文件**：`Assets/Scripts/UI/GiftAnimationUI.cs`
- **视频素材**：`Assets/Art/GiftGifs/tier1-sp.webm` ~ `tier6-sp.webm`
- **Inspector 赋值**：已由 `AssignVideoClips.cs` 自动完成，场景已保存
- **工作方式**：`VideoPlayer → RenderTexture → RawImage`，每次礼物事件动态创建，超时后淡出销毁
- **摄像机震动**：已移除（体验像卡顿，不适合本游戏）

#### ⚠️ Inspector 赋值丢失时的处理

字段名改变后 Unity 序列化会清空数组，需重新执行：
```
execute_script("Assets/Editor/AssignVideoClips.cs", "Execute")
```

---

### Editor 脚本（Assets/Editor/）

| 脚本 | 用途 | 执行方法 |
|------|------|---------|
| `UpdateGiftRows.cs` | 激活 GiftInfoPanel 的 GiftRow1-6，写入六个礼物效果文字 | `execute_script("Assets/Editor/UpdateGiftRows.cs", "Execute")` |
| `CheckGiftRows.cs` | 诊断 GiftInfoPanel 各子节点状态/文字内容 | `execute_script("Assets/Editor/CheckGiftRows.cs", "Execute")` |
| `AssignVideoClips.cs` | 将 tier1-sp.webm ~ tier6-sp.webm 赋给 GiftAnimationUI.tierVideoClips[0..5] | `execute_script("Assets/Editor/AssignVideoClips.cs", "Execute")` |
| `AssignSpineEffects.cs` | 将 SpineEffects/ 下 6 个 SkeletonDataAsset 赋给 GiftAnimationUI.tierSkeletonData[0..5] | 切换到 Spine 模式时使用 |
| `ProcessOutputImages.cs` | 将 img/ 源图裁剪缩放输出到 img/output/（rules_sticker_750x1334、joystick_bg_750x104） | `execute_script("Assets/Editor/ProcessOutputImages.cs", "Execute")` |
| `BuildGame.cs` | 打包 Windows64（ZGMX） | **只能用 Unity 菜单栏**：`CapybaraDuel → Build ZGMX (Windows64)`，不要用 execute_script（会超时） |

> **GiftInfoPanel 状态**：GiftRow1-6 已激活，内容如下：
> 小猪×1 减速1.5 / 小熊×3 减速3.0 / 牛群×5 减速5.0 / 大象×3 减速8.0 / 暴力水豚×5 减速15 / 宇宙豚王×2 减速30（单位 m/s）
> GiftRow7 保持隐藏。场景已保存。

---

### 抖音平台素材（img/output/）

| 文件 | 尺寸 | 用途 | 来源脚本 |
|------|------|------|---------|
| `rules_sticker_750x1334.png` | 750×1334 | 直播间规则贴纸（全屏） | `ProcessOutputImages.cs` |
| `joystick_bg_750x104.png` | 750×104 | 操作区背景横幅 | `ProcessOutputImages.cs` |
| `icon_132x132.png` | 132×132 | 小玩法图标 | 手动 |
| `intro_horizontal_548x260.png` | 548×260 | 横版介绍图 | 手动 |
| `intro_vertical_1/2_501x600.jpg` | 501×600 | 竖版介绍图 | 手动 |
| `mobile_guide_1029x579.jpg` | 1029×579 | 手机端操作指引 | 手动 |

> 源图更新后执行 `ProcessOutputImages.cs` 即可自动裁剪输出，无需手动 PS

---

### ⚠️ 必须先执行的操作（每次重开 Unity 后）

```
1. 退出 Play Mode
2. CapybaraDuel → Update Scene (Safe)
   → Console 应出现：[SceneUpdater] ✅ 已补加 GraphicRaycaster 到 Canvas
   → Console 应出现：[SceneUpdater] ✅ NetworkManager.serverUrl → ws://111.229.139.80:9001 (正式服)
3. Ctrl+S 保存场景
4. ▶ 进入 Play Mode
```

### ⚠️ 客户端始终连接正式服

**SceneUpdater.cs 已硬编码**：`Update Scene (Safe)` 会把 NetworkManager.serverUrl 强制改为 `ws://111.229.139.80:9001`。没有本地/正式切换选项，这是故意的。如需本地测试，手动改 Inspector 字段即可（不要修改 SceneUpdater）。

### 正确的游戏测试流程

```
▶ Play Mode
→ 点 BtnConnect（左下角）→ 连接 ws://111.229.139.80:9001（正式服）
→ Console: [GM] 工具就绪 + [Net] 已连接
→ 自动出现"选择难度"面板
→ 选难度 + 点"开始游戏"
→ Console: [GM] 状态切换: Idle → Running
→ 方向键上下左右移动主角（KpblUnit）+ Space 跳跃
→ 点右上角"公告"按钮 → 切换 GiftInfoPanel 显示/隐藏
→ 点右上角"设置"按钮 → 切换 SettingsPanel 显示/隐藏
→ 送礼物事件到来 → 约几秒后 VIP 入场视频触发（若玩家在周/月榜前20）
```

### 打包方式

**Unity 菜单栏**：`CapybaraDuel → Build ZGMX (Windows64)`
- 输出：`E:/AIProject/DM_ZG/Builds/ZGMX/ZGMX.exe`
- 场景：`Assets/Main.unity`
- ⚠️ 不要用 `execute_script` 触发打包，`delayCall` 不可靠且会超时

### 服务端部署方式

```python
# Python 3.14 路径：C:\Users\Administrator\AppData\Local\Programs\Python\Python314\python.exe
# 密码在 deploy.py 中（PASS 字段）
python deploy.py   # 上传 Server/ 目录并 pm2 restart kpbl
```

也可单文件部署：
```python
import paramiko, io, sys
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8', errors='replace')
ssh = paramiko.SSHClient()
ssh.set_missing_host_key_policy(paramiko.AutoAddPolicy())
ssh.connect('111.229.139.80', username='root', password='Ouxuanze@qq#$@')
sftp = ssh.open_sftp()
sftp.put('E:/AIProject/DM_ZG/Server/src/Room.js', '/root/DM_ZG/Server/src/Room.js')
sftp.close()
ssh.exec_command('pm2 restart kpbl')
ssh.close()
```

### 已知问题 / 待验证

- **⚠️ HeroController Z轴移动注意**：`_moveV` 现在直接驱动 `targetVel.z`，同时 `TrackManager` 也基于 `ForwardSpeedPositive` 滚动跑道。按 W 时 Hero 在世界空间会向 +Z 移动，同时跑道向 -Z 滚动，相对速度会双倍。若视觉上感觉太快，考虑让 TrackManager 继续驱动视觉、Hero Z 轴固定（恢复 `targetVel.z = 0`）。
- **GiftInfoPanel 文字右侧溢出**：HorizontalOverflow=Overflow，内容可见但超出面板右边缘少许，视觉上可接受。

---

### 生产环境配置

#### 服务器信息

| 项目 | 值 |
|------|-----|
| 服务器 IP | `111.229.139.80`（腾讯云，OpenCloudOS 9.4） |
| 服务器路径 | `/root/DM_ZG/` |
| 进程管理 | pm2，应用名 `kpbl`，`pm2 restart kpbl` |
| Node.js 版本 | v20.20.0（nvm 管理） |
| SSH 密码 | `Ouxuanze@qq#$@`（root 用户，密码登录） |

#### 域名 & HTTPS

| 项目 | 值 |
|------|-----|
| 域名 | `kpbl2.jiuqian2025.com` |
| DNS A 记录 | `kpbl2.jiuqian2025.com → 111.229.139.80` |
| SSL 证书 | Let's Encrypt via acme.sh + DNS-01（DNSPod API） |
| 证书路径 | `/etc/ssl/kpbl2/fullchain.pem` + `key.pem` |
| 证书有效期 | 2026-03-04 ~ 2026-06-02（acme.sh 自动续期） |
| HTTPS 实现 | Node.js `https.createServer()` 直接监听端口 443 |
| 端口 9001 | HTTP + WebSocket，Unity 直连（`ws://111.229.139.80:9001`） |
| 端口 443 | HTTPS，仅供抖音推送 API 使用 |

#### 抖音开发者后台配置

| 字段 | 值 |
|------|-----|
| 推送 URL | `https://kpbl2.jiuqian2025.com/api/douyin/push` |
| 推送密钥（pushSecret） | `qK858kRxeJ8KyLqaLnOoxsYvEJvHahiX` |
| appId | `ttc149b7f45f29399910` |
| appSecret | `96a12ec1de3b317cdb9d7fe0b457dfd427dbf677` |

> pushSecret 存放于服务器 `/root/DM_ZG/Server/.env` → `DOUYIN_PUSH_SECRET=qK858kRxeJ8KyLqaLnOoxsYvEJvHahiX`

#### Unity 客户端生产配置

| 文件 | 字段 | 值 |
|------|------|-----|
| `GameConfig.cs` | `serverUrl` | `ws://111.229.139.80:9001` |
| `GameConfig.cs` | `httpUrl` | `http://111.229.139.80:9001` |
| `SceneUpdater.cs` | 强制注入 | 每次 Update Scene (Safe) 都会覆盖为正式服地址 |

#### 生产模式 vs GM 测试模式

| 模式 | 触发条件 | 连接方式 |
|------|---------|---------|
| **生产模式** | 抖音伴侣传入 `-token=xxx` 命令行参数 | `LoadingScreenUI` 自动调用 `/api/douyin/init`，获取 roomId 后连接 WebSocket |
| **GM 测试模式** | 无 token（Editor/直接启动） | 左下角 BtnConnect 手动连接 |

#### 验证命令

```bash
curl https://kpbl2.jiuqian2025.com/health
# → {"status":"ok","rooms":0}

pm2 restart kpbl
pm2 logs kpbl --lines 50
```

---

### Coplay MCP 使用说明

- 配置文件：`E:\AIProject\DM_ZG\.mcp.json`
- uvx 路径：`C:\Users\Administrator\AppData\Local\Programs\Python\Python312\Scripts\uvx.exe`
- **必须新开 Claude Code 会话**才能加载 Coplay MCP 工具
- Unity 必须已打开且 Coplay 插件已登录

---

## 关键技术约束（编码强制规范）

**1. JSON 序列化 — 禁止匿名对象**
```csharp
// ✅ 正确（字符串插值）
$"{{\"type\":\"hero_position\",\"data\":{{\"distance\":{dist:F1}}}}}"
// ❌ 禁止（返回空JSON {}）
JsonUtility.ToJson(new { type = "hero_position", data = new { distance = dist } })
```

**2. 世界向后流策略（当前：主角Z轴也移动）**
- ⚠️ 当前实现：HeroController `FixedUpdate` 中 `targetVel.z = _moveV * effectiveMax`（上下键驱动）
- TrackManager 驱动跑道向 -Z 移动，速度 = `_hero.ForwardSpeedPositive`
- 若体感速度过快（双倍），可改回 `targetVel.z = 0` 让主角Z轴固定，仅 TrackManager 驱动视觉
- `CameraFollow.fixedZ = -6f`（绝对世界Z坐标）

**3. TrackManager 速度来源**
```csharp
// ✅ 正确
float speed = _hero.ForwardSpeedPositive;
// ❌ 禁止
float speed = _hero.CurrentSpeed; // velocity.magnitude
```

**4. 障碍物 SetParent 规范**
- SpawnOne：`go.transform.SetParent(trackRoot)` + 设置世界坐标 position
- ReturnToPool：`go.transform.SetParent(null)` + `SetActive(false)`

**5. HasCollided 防重复碰撞**
- `Initialize()` 时 `HasCollided = false`
- `OnHitHero()` 先 `if (HasCollided) return;` 再设为 true

**6. 防作弊首次上报跳过**
- `handleHeroPosition()` 首次调用：记录距离 → return（跳过增量检查）

**7. Raycast 落地检测规范**
```csharp
Physics.Raycast(transform.position + Vector3.up * 0.05f, Vector3.down, 0.15f, groundLayer)
// groundLayer = TrackLayer (Layer 8)，不含 ObstacleLayer (Layer 9)
```

**8. Script Execution Order**
- GameManager 设为 -100（保证 Instance 在所有 Awake 前可用）

---

## 消息协议

### 服务端→客户端

| 消息 | 频率 | 用途 |
|------|------|------|
| run_update | 200ms | 计时/障碍物数量 |
| obstacle_spawned | 按需 | 礼物触发的障碍物派遣 |
| game_ended | 一次 | 结算数据 |
| gift_received | 按需 | 礼物通知UI |
| game_state | 状态变化 | 状态同步 |
| player_joined | 礼物时同步广播 | 玩家VIP信息（processGift中先于gift_received发出） |
| countdown | 倒计时 | 最后60秒/开局3秒 |
| goal_reached | 一次 | 到达目标终点 |

### 客户端→服务端

| 消息 | 频率 | 用途 |
|------|------|------|
| hero_position | 500ms | 上报当前距离/位置/速度 |
| hero_collision | 碰撞时 | 上报碰撞事件 |
| start_game | 按需 | 开始游戏（含difficulty字段） |
| reset_game | 按需 | 再来一局 |
| rejoin_game | 断线重连 | 重连后重新获取游戏状态 |

## 礼物→障碍物映射

| 礼物 | 抖币 | Tier | 障碍名 | 派遣数量 | 碰撞减速 |
|------|------|------|--------|---------|---------|
| 仙女棒 | 0.1 | 1 | 小猪 | 1 | 1.5 m/s |
| 能力药丸 | 10 | 2 | 小熊 | 3 | 3.0 m/s |
| 甜甜圈 | 52 | 3 | 牛群 | 5 | 5.0 m/s |
| 能量电池 | 99 | 4 | 大象 | 3 | 8.0 m/s |
| 爱的爆炸 | 199 | 5 | 暴力水豚 | 5 | 15.0 m/s |
| 神秘空投 | 520 | 6 | 宇宙豚王 | 2 | 30.0 m/s |

**弹幕触发（免费）**：发"冲"/"666" → tier1 小猪 1只，碰撞减速1.5 m/s

## 难度模式

| 难度 | 时长 | 碰撞减速衰减 | 目标终点 |
|------|------|------------|---------|
| 简单 (easy) | 15分钟 | 2.5 m/s/s | 500m |
| 困难 (normal) | 30分钟 | 2.0 m/s/s | 1000m |
| 极难 (hard) | 60分钟 | 1.5 m/s/s | 2000m |

- **终点逻辑**：主角到达目标距离时显示"完美通关！"特效，游戏**不结束**，继续跑直到时间耗尽

## 关键文件变更记录

| 文件 | 状态 | 说明 |
|------|------|------|
| GameEngine.js | 大改 | 去掉速度计算，改为计时+距离接收+障碍物管理 |
| GiftConfig.js | 改 | forceValue→collisionPenalty |
| Room.js | 改 | processGift() 中先广播 player_joined（含VIP信息）再广播 gift_received；hero_position/hero_collision处理 |
| PlayerManager.js | 改 | 新增 buildRunSettlementData()，加入totalCollisions |
| MessageProtocol.cs | 扩展 | 新增跑酷协议结构体；PlayerJoinedData 含 isVip/vipRank/vipTitle/vipType 字段 |
| GameManager.cs | 改 | 新消息路由+静态事件（OnPlayerJoined/OnGiftReceived/OnRunUpdate/OnObstacleSpawned等） |
| HeroController.cs | **新建** | 主角控制器（键盘输入+物理移动+跳跃+碰撞减速+距离统计） |
| ObstacleManager.cs | **新建** | 障碍物对象池管理+横向分布生成策略 |
| ObstacleUnitController.cs | **新建** | 障碍物单位：直线移动+碰撞检测+回池 |
| TrackManager.cs | **新建** | 无限滚动跑道（世界向后流策略） |
| VIPAnnouncementUI.cs | **重写** | 触发条件改为"当局首次送礼物"；移除CampSystem依赖；订阅GameManager静态事件 |
| PlayerJoinNotificationUI.cs | 改 | campName 固定为"整蛊阵营" |
| RankingPanelUI.cs | 改 | SwitchTab !_giftMode 守卫 + Start() gift mode 修正 |
| TopBarUI.cs | 大改 | 拔河进度条→距离/倒计时/速度条 |
| SettlementUI.cs | 改 | 双阵营→单列结算+最终距离显示 |
| GiftHandler.cs | 改 | 触发ObstacleManager而非CapybaraSpawner |
| SceneUpdater.cs | 改 | 始终注入正式服URL；移除backgroundOverlay引用 |
| SceneGenerator.cs | 改 | 移除backgroundOverlay引用 |
| BuildGame.cs | **新建** | Editor打包脚本，菜单项CapybaraDuel→Build ZGMX |
| ForceSystem.cs | 废弃 | 保留文件，不再调用 |
| OrangeController.cs | 废弃 | 保留文件，不再调用 |
| CampSystem.cs | 废弃 | 保留文件，不再调用 |
| CapybaraSpawner.cs | 废弃 | 对象池逻辑迁移到ObstacleManager |

## 开发命令

```bash
# 服务端本地启动
cd Server && node src/index.js

# 部署到正式服
C:\Users\Administrator\AppData\Local\Programs\Python\Python314\python.exe deploy.py

# 正式服重启
pm2 restart kpbl

# 查看日志
pm2 logs kpbl --lines 50
```

## 参考资料

- 参考游戏截图：`E:\AIProject\reverseEngineering\doc\frames\`
- 参考游戏文档：`E:\AIProject\reverseEngineering\doc\【整蛊冲冲冲】开播文档.docx`
- 策划案目录：`E:\AIProject\reverseEngineering\doc\design\`
