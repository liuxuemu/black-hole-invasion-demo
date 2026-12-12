# 《黑洞入侵》策划与设计文档索引

## 1. 文档目标

本目录定义 Unity 项目 `D:/unityproject/Demo2` 中“黑洞吞噬城市”玩法的产品方向、核心系统、UI 规范和特效规范，并记录首版实装结果。核心玩法、UI Toolkit 界面、AI 黑洞、经验成长和分层吞噬反馈已经落地。

设计基准：

- Unity `2022.3.62f3`，Built-in Render Pipeline。
- 首发目标：Windows 桌面端，同时兼容 Android/iOS 横屏操作。
- 现有资产：低多边形城市、`People`/`People2` 角色、`UI`/`UI2`/`UIMobileControl` 界面素材、`Effect` 彩纸包、Post Processing。
- UI 技术路线：运行时 UI Toolkit（UXML + USS + C#）。
- 体验目标：30 秒理解、5 分钟一局、小物体起步、明显看到黑洞从街道吞到高楼。
- 首版构建：`Builds/Windows/BlackHoleInvasion.exe`。
- 界面语言：简体中文；运行时 UI 使用 `NotoSansCJKsc-Regular.ttf`，所有玩家可见按钮、状态和反馈统一使用中文。

## 2. 文档地图

### 产品与玩法

- [01-产品概述与体验目标](01-game-overview.md)
- [02-核心玩法循环](02-core-gameplay.md)
- [03-操作与镜头](03-controls-and-camera.md)
- [04-成长与数值平衡](04-progression-and-balance.md)
- [05-城市场景与可吞噬物](05-city-and-swallowables.md)
- [06-系统架构与数据边界](06-system-architecture.md)
- [07-开发阶段与验收标准](07-milestones-and-acceptance.md)
- [08-首版实装补充决策](08-implementation-addendum.md)
- [09-运行与构建说明](09-build-and-play-guide.md)

### UI 设计

- [00-UI视觉基础与资源规范](ui/00-ui-foundation.md)
- [01-标题画面](ui/01-title-screen.md)
- [02-游戏HUD](ui/02-game-hud.md)
- [03-设置面板](ui/03-settings-panel.md)
- [04-升级、暂停与结算界面](ui/04-system-screens.md)
- [05-经验值变化数字与反馈](ui/05-xp-number-feedback.md)
- [06-UIToolkit实现架构](ui/06-uitoolkit-implementation.md)

### 特效设计

- [00-分层特效总方案](effects/00-layered-effect-system.md)
- [01-黑洞核心与吞噬特效](effects/01-hole-and-absorption.md)
- [02-大型物体与建筑吞噬特效](effects/02-large-object-and-building.md)
- [03-升级、镜头与屏幕特效](effects/03-level-up-camera-screen.md)
- [04-性能预算与池化规范](effects/04-performance-and-pooling.md)

## 3. 已确认的产品规则

1. 玩家开局是直径约 2 米的小黑洞。
2. 桌面端使用 `WASD` 或方向键移动，移动端使用屏幕虚拟摇杆。
3. 黑洞只能吞噬尺寸低于当前吞噬阈值的物体。
4. 吞噬成功获得经验；单个物体奖励不得低于 `1 XP`。
5. 经验达到阈值后升级，半径、移动能力和可吞噬上限同步提高。
6. 越大的物体奖励越多，并且需要更高等级才能吞噬。
7. 一局可通过清除全城结束；若计时先结束，则以体积、等级和总分综合排名。

## 4. 当前设计边界

首版不包含：

- 联机模式。
- 技能树、装备或付费系统。
- 建筑内部探索。
- 程序化无限地图。

首版必须包含：

- 可完整游玩的城市吞噬循环。
- 键鼠和移动摇杆双端输入。
- 至少 12 个等级、3 类尺寸门槛、4 类奖励档位。
- 标题、HUD、设置、升级、暂停、结算完整流程。
- 小型物、载具、居民楼、高楼的分层吞噬反馈。
- 可配置、可测试、可用于后续扩展的数据结构。

## 5. 推荐开发顺序

1. 核心输入、吞噬判定、经验与升级。
2. HUD 与对象反馈数字。
3. 移动摇杆与安全区适配。
4. 标题、设置、暂停、结算。
5. 黑洞与吞噬基础特效。
6. 建筑级吞噬、升级庆典与最终性能优化。

## 6. 关键设计判断

- “尺寸门槛”优先于物理穿透：是否能吞由明确数据决定，物理碰撞只负责触感和阻挡。
- 经验值必须是低粒度整数字，保证碎片、垃圾桶等小物体也有 `1 XP` 的正反馈。
- 大型物体吞噬需要持续 0.6～1.2 秒的视觉过程，避免直接消失造成廉价感。
- 升级必须短暂、清晰、可跳过，不影响整体节奏。
- UI Toolkit 只负责界面与输入层，不把大世界投射、渲染或粒子逻辑塞入 UXML。
- 特效采用“世界层 + 屏幕层 + UI 层”统一事件驱动，不把逻辑直接散落在各粒子上。
