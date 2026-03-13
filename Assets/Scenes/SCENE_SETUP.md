# GameScene 搭建指南（跑酷玩法）

本文档说明如何从零搭建 **GameScene** 的层级结构、Layer、脚本执行顺序及所有关键组件的 Inspector 绑定。参考 `CLAUDE.md` 中的场景与架构说明。

---

## 1. 层级结构（Hierarchy）

建议根节点与顺序如下（可先建空物体再挂脚本与子节点）：

```
GameScene
├── CameraRig
│   ├── Main Camera          （Camera 组件，Tag=MainCamera）
│   │   └── CameraShake      （空物体，挂 CameraShake 脚本，用于震动）
│   └── [可选] 挂 CameraFollow 于 Camera 或 CameraRig，见下
├── TrackRoot                 （空物体，跑道段与障碍物父节点）
├── Hero                      （主角，见下）
├── GameSystems               （空物体，集中管理单例与系统）
│   ├── GameManager
│   ├── NetworkManager
│   ├── ObstacleManager
│   ├── TrackManager
│   ├── GiftHandler
│   └── AudioManager         （若有）
├── Canvas                    （Canvas + CanvasScaler + GraphicRaycaster）
│   └── [UIManager 及所有子面板，见 2.5]
└── EventSystem               （Unity 默认）
```

**说明：**

- **CameraRig**  
  - 若 **CameraFollow** 挂在 **Main Camera** 上：Camera 的 position 由 CameraFollow 在 LateUpdate 中设为 `(targetX, fixedY, fixedZ)`，target 为 Hero。  
  - 若希望 Camera 下再挂子物体：可把 CameraFollow 挂在 CameraRig 上，并让 Main Camera 作为子物体，由 CameraFollow 驱动 CameraRig 的 position（此时需在脚本里改写成改 CameraRig.transform）。  
  - **CameraShake** 必须挂在 **Main Camera** 的子物体上（只改 localPosition，实现震动）。

- **TrackRoot**  
  - 仅作父节点：跑道段由 **TrackManager** 实例化并挂在此下；障碍物由 **ObstacleManager** 生成时 `SetParent(trackRoot, false)` 挂在此下。

- **Hero**  
  - 必须有 **Rigidbody**、**Collider**（如 CapsuleCollider），以及 **HeroController**；**Animator** 可选。  
  - 与障碍物碰撞用 **Trigger**（ObstacleUnitController 所在物体需带 Collider isTrigger）。

- **GameSystems**  
  - 仅作容器，每个系统一个子物体，各挂对应脚本；跑酷核心为 GameManager / NetworkManager / ObstacleManager / TrackManager / GiftHandler。

---

## 2. 关键组件与 Inspector 参数

### 2.1 CameraRig / Main Camera

| 组件 | 说明 |
|------|------|
| **Camera** | 仅 Main Camera 需；Clear Flags / Culling Mask 按项目设置。 |
| **CameraFollow** | 挂在 Main Camera 或 CameraRig 上（见上）。 |

**CameraFollow（SerializeField）**

| 参数 | 类型 | 建议值 | 说明 |
|------|------|--------|------|
| target | Transform | Hero 的 Transform | 跟随目标（主角） |
| smoothTime | float | 0.2 | X 轴 SmoothDamp 平滑时间 |
| fixedY | float | 3 | 相机固定世界 Y |
| fixedZ | float | -6 | 相机固定世界 Z（主角后方） |

**CameraShake**（挂在 Main Camera 子物体上）

- 类需提供 **public static CameraShake Instance** 与 **public void Shake(float duration, float intensity)**，供 Hero 碰撞等调用。
- 无 SerializeField，使用默认即可；Hero 碰撞时通过 `CameraShake.Instance?.Shake(0.3f, 0.2f)` 调用。

---

### 2.2 TrackRoot

- 空 GameObject，**Transform** 可放在 (0, 0, 0)。
- **ObstacleManager** 的 `trackRoot` 和 **TrackManager** 的跑道段父节点可都指向此 Transform（或 TrackManager 用自身 transform 作跑道父节点，ObstacleManager 单独指定 trackRoot）。

---

### 2.3 Hero

| 组件 | 说明 |
|------|------|
| Rigidbody | 使用重力，Interpolate = Interpolate；Constraints 可冻结 Rotation、Freeze Position Z（若希望严格 Z 不动）。 |
| Collider | CapsuleCollider 或 BoxCollider，用于地面检测与障碍 Trigger；若障碍用 Trigger，Hero 需勾选 isTrigger 或与障碍一方为 Trigger。 |
| HeroController | 必挂。 |
| Animator | 可选；有则挂，用于 Impact / 跑步等。 |

**HeroController（SerializeField）**

| 参数 | 类型 | 建议值 | 说明 |
|------|------|--------|------|
| groundLayer | LayerMask | Track | 落地检测射线只打 Track（Layer 8），不打障碍（Layer 9）。 |

其余为脚本内私有默认值（如 _baseMaxSpeed=8、_lateralMaxSpeed=6、_jumpForce=8 等），无需在 Inspector 改除非调参。

---

### 2.4 GameSystems 下各物体

**GameManager**

- 单例，负责状态机与消息分发。  
- **Script Execution Order** 设为 **-100**（见第 4 节）。  
- Inspector：  
  - `Current State`：currentState 默认 Idle。  
  - `Subsystems`：跑酷玩法下 **GiftHandler** 可绑（用于礼物通知）；ForceSystem / CampSystem / RankingSystem / spawner / orangeController 为旧拔河，可留空或拖引用（若代码仍引用）。

**NetworkManager**

- 无跑酷专用 SerializeField；原有 serverUrl、heartbeatInterval、roomId 等按项目配置。

**ObstacleManager**

| 参数 | 类型 | 说明 |
|------|------|------|
| tierPrefabs | GameObject[] | 长度 6，对应 tier 1~6 障碍预制体（顺序与 GetFromPool(tier) 一致）。 |
| trackRoot | Transform | 指向 TrackRoot，障碍生成时 SetParent(trackRoot, false)。 |
| spawnAheadDistance | float | 18 | 障碍生成在主角前方距离（世界单位）。 |

**TrackManager**

- 速度来源必须使用 **Hero.ForwardSpeedPositive**（不可用 CurrentSpeed 或 velocity.magnitude），符合“世界向后流”策略。

| 参数 | 类型 | 建议值 | 说明 |
|------|------|--------|------|
| trackSegmentPrefab | GameObject | 跑道段预制体 | 单段跑道（可含 Mesh + 距离 TMP）。 |
| segmentLength | float | 20 | 每段长度（米）。 |
| visibleSegments | int | 8 | 同时存在的段数。 |

**GiftHandler**

- 无 SerializeField；仅负责 OnGiftReceived 事件，供 GiftNotificationUI 等订阅。

**TrackManager 的跑道段预制体**

- 预制体子物体上可挂 **TMP_Text**（用于距离标记）；TrackManager 通过 `GetComponentInChildren<TMP_Text>(true)` 更新 `UpdateDistanceMarker`。

---

### 2.5 Canvas 与 UIManager 子面板

Canvas 根或其下某节点挂 **UIManager**，其余为子面板（可都设为 Canvas 子物体，默认 SetActive(false)，由 UIManager 控制显示）。

**UIManager（SerializeField）**

| 参数 | 类型 | 说明 |
|------|------|------|
| mainMenuPanel | GameObject | 主菜单面板。 |
| difficultySelectPanel | GameObject | 难度选择面板。 |
| countdownPanel | GameObject | 倒计时 3-2-1-GO 面板。 |
| gameUIPanel | GameObject | 游戏中主 UI（TopBar、速度条、障碍警告等容器）。 |
| goalReachedPanel | GameObject | 达成终点面板。 |
| announcementPanel | GameObject | 结算前公告（距离滚动+彩带）。 |
| settlementPanel | GameObject | 结算面板（SettlementUI）。 |
| reconnectingOverlay | GameObject | 重连中遮罩。 |
| connectionFailedPanel | GameObject | 连接失败提示。 |
| giftNotificationUI | GameObject | 礼物通知（复用现有 GiftNotificationUI 所在物体）。 |

**TopBarUI**（挂在 gameUIPanel 或其子物体）

| 参数 | 类型 | 说明 |
|------|------|------|
| heroDistanceText | TMP_Text | 已跑距离，如 "123.4m"。 |
| distToGoalText | TMP_Text | 距终点，如 "500m"。 |
| timerText | TMP_Text | 倒计时 "MM:SS"。 |
| leftProgressBar | Image | 已跑进度（fillAmount）。 |
| rightProgressBar | Image | 剩余进度。 |
| obstacleCountText | TMP_Text | 可选，障碍数量。 |
| goalReachedBadge | GameObject | 可选，达成终点时显示。 |

**CountdownPanel**

| 参数 | 类型 | 说明 |
|------|------|------|
| countText | TMP_Text | "3" / "2" / "1" / "GO!"。 |
| canvasGroup | CanvasGroup | 用于淡入淡出。 |

**GoalReachedPanel**

| 参数 | 类型 | 说明 |
|------|------|------|
| distanceText | TMP_Text | "已跑 xxxm · 还剩 xs"。 |
| confettiParticle | ParticleSystem | 可选，彩带。 |
| canvasGroup | CanvasGroup | 淡出用。 |

**AnnouncementPanel**

| 参数 | 类型 | 说明 |
|------|------|------|
| distanceText | TMP_Text | 最终距离滚动。 |
| difficultyText | TMP_Text | 简单/困难/极难。 |
| fullscreenConfetti | ParticleSystem | 可选。 |

**SettlementUI**

| 参数 | 类型 | 说明 |
|------|------|------|
| finalDistanceText | TMP_Text | 最终距离。 |
| difficultyText | TMP_Text | 难度。 |
| totalObstaclesText | TMP_Text | 障碍总数。 |
| mvpNameText | TMP_Text | MVP 名字。 |
| mvpContributionText | TMP_Text | MVP 贡献。 |
| mvpAvatar | Image | MVP 头像（AvatarLoader 加载）。 |
| rankingContainer | Transform | 排行榜条目父节点。 |
| rankingItemPrefab | GameObject | 单条排行预制体（含 TMP_Text 等）。 |
| restartButton | Button | 再开一局，onClick 发 reset_game。 |

**SpeedIndicator**

| 参数 | 类型 | 说明 |
|------|------|------|
| speedBar | Image | Fill 型进度条。 |
| greenColor / orangeColor / redColor | Color | 速度比 >0.7 / 0.4~0.7 / <0.4。 |

**MilestonePopup**

| 参数 | 类型 | 说明 |
|------|------|------|
| milestoneText | TMP_Text | 如 "500m 达成!"。 |
| milestonePanel | GameObject | 弹窗根。 |

**BarrageIndicator**

| 参数 | 类型 | 说明 |
|------|------|------|
| bubblePrefab | GameObject | 单条弹幕气泡预制体。 |
| container | Transform | 气泡实例的父节点。 |

**ObstacleWarning**

| 参数 | 类型 | 说明 |
|------|------|------|
| countText | TMP_Text | "⚠ 障碍 ×N"。 |
| normalColor / warningColor / dangerColor | Color | 颜色档位。 |

**DifficultySelectPanel**

| 参数 | 类型 | 说明 |
|------|------|------|
| easyBtn / normalBtn / hardBtn | Button | 三个难度按钮；OnClickStart 可绑到同一面板的“开始”按钮并调用 DifficultySelectPanel.OnClickStart()。 |

---

## 3. LayerMask 设置

在 **Edit → Project Settings → Tags and Layers** 中：

| Layer | Index | 用途 |
|-------|--------|------|
| Track | 8 | 跑道/地面；HeroController 的 groundLayer 只选此层，用于落地检测。 |
| Obstacle | 9 | 障碍物；障碍预制体设为此 Layer，避免落地射线打到障碍。 |

- **Hero**：可不改 Layer（Default 即可）或单独一层。  
- **障碍物预制体**：Layer = Obstacle；Collider 设为 **Is Trigger**，与 Hero 的碰撞由 HeroController.OnTriggerEnter 处理。  
- **跑道段**：Layer = Track，保证 `Physics.Raycast(..., groundLayer)` 只命中地面。

---

## 4. Script Execution Order

- **Edit → Project Settings → Script Execution Order**  
- 添加 **GameManager**（或含 GameManager 的脚本），顺序设为 **-100**，确保其 Awake 早于其他脚本，`GameManager.Instance` 在 ObstacleManager、TrackManager、UIManager 等 Awake/Start 中可用。

---

## 5. [SerializeField] 绑定汇总（跑酷相关脚本）

仅列本场景搭建必须绑定的项（省略脚本内部私有且无 [SerializeField] 的字段）。

| 脚本 | 字段 | 绑定对象 |
|------|------|----------|
| **CameraFollow** | target | Hero.transform |
| **CameraFollow** | smoothTime, fixedY, fixedZ | 数值 |
| **HeroController** | groundLayer | 勾选 Track (Layer 8) |
| **ObstacleManager** | tierPrefabs | 6 个障碍预制体 |
| **ObstacleManager** | trackRoot | TrackRoot Transform |
| **ObstacleManager** | spawnAheadDistance | 18 |
| **TrackManager** | trackSegmentPrefab | 跑道段预制体 |
| **TrackManager** | segmentLength, visibleSegments | 20, 8 |
| **UIManager** | mainMenuPanel ~ giftNotificationUI | 对应 GameObject |
| **TopBarUI** | heroDistanceText ~ goalReachedBadge | 对应 TMP_Text / Image / GameObject |
| **CountdownPanel** | countText, canvasGroup | TMP_Text, CanvasGroup |
| **GoalReachedPanel** | distanceText, confettiParticle, canvasGroup | TMP_Text, ParticleSystem, CanvasGroup |
| **AnnouncementPanel** | distanceText, difficultyText, fullscreenConfetti | TMP_Text, TMP_Text, ParticleSystem |
| **SettlementUI** | finalDistanceText ~ restartButton | 见上表 |
| **SpeedIndicator** | speedBar, greenColor, orangeColor, redColor | Image, Color |
| **MilestonePopup** | milestoneText, milestonePanel | TMP_Text, GameObject |
| **BarrageIndicator** | bubblePrefab, container | 预制体, Transform |
| **ObstacleWarning** | countText, normalColor, warningColor, dangerColor | TMP_Text, Color |
| **DifficultySelectPanel** | easyBtn, normalBtn, hardBtn | Button, Button, Button |
| **ObstacleUnitController**（预制体上） | _sponsorLabel, _animator | TMP_Text, Animator（可选） |

---

## 6. 简要检查清单

- [ ] CameraRig：Main Camera + CameraFollow（target=Hero）+ 子物体 CameraShake  
- [ ] TrackRoot 为空，ObstacleManager.trackRoot、TrackManager 跑道父节点指向正确  
- [ ] Hero：Rigidbody + Collider + HeroController，groundLayer = Track (8)  
- [ ] GameSystems：GameManager（Execution Order -100）、NetworkManager、ObstacleManager、TrackManager、GiftHandler  
- [ ] Canvas：UIManager 及所有子面板引用绑齐  
- [ ] Layer：Track=8，Obstacle=9；跑道段=Track，障碍预制体=Obstacle、Trigger  
- [ ] 障碍预制体带 **ObstacleUnitController** 和 Collider（Is Trigger）

完成以上即可运行跑酷流程：难度选择 → 开始游戏 → 倒计时 → 游戏中 UI → 达成终点 / 结算。
