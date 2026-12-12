# 06 系统架构与数据边界

## 1. 分层

```mermaid
flowchart TD
    Input[Input Layer] --> Gameplay[Gameplay Layer]
    Gameplay --> EventBus[Typed Event Bus]
    EventBus --> UI[UI Toolkit Layer]
    EventBus --> FX[Effect Layer]
    EventBus --> Audio[Audio Layer]
    Data[ScriptableObject / JSON Config] --> Gameplay
    Data --> FX
    Data --> UI
    Save[Settings + Best Score] --> UI
    Gameplay --> Save
```

## 2. 运行时核心类

### `GameSession`

- 管理 `Title / Playing / Paused / LevelUp / GameOver`。
- 保存倒计时、玩家引用、AI 排名和结束条件。
- 广播统一生命周期事件。

### `HoleActor`

- 保存半径、等级、经验、质量和移动状态。
- 执行移动、边界限制与吞入范围查询。
- 不直接更新 UI 或实例化任意特效。

### `PlayerInputRouter`

- 汇总键盘、鼠标、触摸摇杆和手柄。
- 输出统一 `MoveIntent`。
- 通过 `UIInputGate` 判断当前是否允许世界输入。

### `SwallowableRegistry`

- 登记场景内可吞噬物。
- 按空间网格分桶，避免全场景遍历。
- 提供查询半径、类型和奖励效率的方法。

### `ConsumeService`

- 校验尺寸、接触和所有权。
- 锁定目标并返回唯一 `ConsumeRequest`。
- 在吞噬动画关键帧完成经验与排行榜结算。

### `ProgressionService`

- 维护等级表、经验阈值、半径和速度。
- 支持快速升级时连续弹出多次等级信息。
- 输出 `XpChanged`、`LevelUp`、`MaxLevelReached`。

### `AIRivalController`

- 通过注册表选择目标。
- 提供基础风险判断与逃逸。
- 不绕过统一吞噬规则。

### `EffectDirector`

- 订阅玩法事件。
- 按尺寸、类型、等级与设置选择特效档位。
- 统一管理粒子池、临时碎片和屏幕反馈。

### `HudPresenter` / `FloatingXpService`

- 只消费事件，不读取玩法内部字段做逐帧轮询。
- HUD 数值聚合后以固定节奏刷新。
- 浮动经验数字使用可复用 VisualElement 池。

### `SettingsService`

- 提供分辨率、画质、音量、摇杆、震动、减少动态效果等配置。
- 保存格式带版本号，升级时迁移。

## 3. 核心事件

```text
GameStarted
CountdownChanged
MoveIntentChanged
SwallowRejected
ConsumeStarted
ConsumeCommitted
XpChanged(current, required, delta)
LevelUp(previousLevel, newLevel)
RankChanged(localRank)
GamePaused
GameResumed
GameEnded
SettingsChanged
```

事件负载必须包含 `timestamp` 和可选 `worldPosition`，方便 UI 与特效统一处理时间顺序。

## 4. 配置资源

### `LevelCurveConfig`

- 每级所需经验。
- 每级半径。
- 每级速度。
- 镜头缩放值。
- 升级解锁提示。

### `SwallowableDefinition`

- 类型 ID。
- 门槛半径。
- 经验、质量。
- 吸附时长。
- 特效档位和音效档位。
- 可选的建筑坍塌参数。

### `DistrictConfig`

- 区域边界。
- 生成对象权重。
- 基础可吞噬物数量。
- AI 偏好权重。

### `UIEffectProfile`

- 数字弹出速度、持续时长。
- XP 条追赶速度。
- 升级动画时长。
- 低动态模式倍率。

## 5. 数据更新原则

- 经验数量修改只通过 `ProgressionService`。
- 物体移除只通过 `SwallowableRegistry` 注销。
- UI 与特效不得反向修改玩法数据。
- 大物体先锁定、后动画、最后结算。
- 暂停期间除 UI 动画外，不接收成长事件。

## 6. 场景结构建议

```text
BlackHole (Scene)
├─ Stylized City
├─ Gameplay
│  ├─ Hole_Player
│  ├─ AI_Holes
│  └─ SwallowableRegistry
├─ UI
│  ├─ UIDocument_Game
│  └─ UIDocument_System
├─ Effects
│  ├─ HoleFX
│  ├─ ConsumeFX
│  ├─ LevelUpFX
│  └─ ScreenFX
├─ Audio
└─ Main Camera
```

## 7. 测试钩子

- 一键增加/减少等级。
- 一键把任意物体设为可吞/不可吞。
- 目标空间查询可视化。
- 经验事件日志。
- 粒子与 UI 浮动对象池统计。
- 模拟 30/60/120 FPS。
- 强制安全区。

## 8. 不做的事情

- 不把吞噬判定放入 UXML 或 USS。
- 不让 UI 每帧遍历全部物体。
- 不用 `SendMessage` 或全局字符串事件。
- 不把每栋建筑的专属逻辑写进独立脚本；用配置与统一组件。
- 不依赖场景内手工维护的经验奖励数组。
