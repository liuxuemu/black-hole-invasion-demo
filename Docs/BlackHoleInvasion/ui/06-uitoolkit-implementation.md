# UI 06：UIToolkit 实现架构

## 1. 目录建议

```text
Assets/UI/BlackHoleRuntime/
├─ UXML/
│  ├─ TitleScreen.uxml
│  ├─ GameHud.uxml
│  ├─ SettingsScreen.uxml
│  ├─ LevelUpScreen.uxml
│  ├─ PauseScreen.uxml
│  └─ ResultScreen.uxml
├─ USS/
│  ├─ theme.uss
│  ├─ layout.uss
│  ├─ components.uss
│  ├─ responsive.uss
│  └─ motion.uss
├─ Scripts/
│  ├─ UiRootController.cs
│  ├─ TitleScreenController.cs
│  ├─ HudController.cs
│  ├─ SettingsScreenController.cs
│  ├─ FloatingXpService.cs
│  ├─ MobileJoystickController.cs
│  └─ SystemScreenController.cs
└─ PanelSettings.asset
```

## 2. UIDocument 数量

首版建议：

- `UIDocument_System`：标题、暂停、设置、结算。
- `UIDocument_GameHud`：HUD、非阻塞升级横幅、摇杆、浮动经验数字。

也可以使用单个 UIDocument，但系统模态与游戏 HUD 必须使用独立根节点，避免暂停时误清除 HUD 状态。

## 3. UXML 命名

- 根：`root`
- 面板：`settings-panel`
- 标题：`game-title`
- 按钮：`start-button`
- HUD：`hud-root`
- 经验条：`xp-track`、`xp-fill-live`、`xp-fill-lag`
- 浮动层：`floating-xp-layer`
- 摇杆：`joystick-root`、`joystick-pad`、`joystick-nub`

命名统一使用 kebab-case；USS 类使用相同语言。

## 4. USS Token 化

在 `theme.uss` 中集中定义：

```css
:root {
  --color-surface: rgb(18, 34, 56);
  --color-accent: rgb(80, 227, 255);
  --space-4: 16px;
  --radius-md: 14px;
}
```

组件尺寸与文字字号使用变量或统一类，不在 UXML 内大量写 inline style。

## 5. 控制器职责

### `UiRootController`

- 启用/禁用 UIDocument。
- 维护 UI 输入阻断状态。
- 将玩法事件分发给各页面。

### `HudController`

- 更新等级、经验、倒计时、排名。
- 管理 XP 条双填充层。
- 播放小型 HUD 动画。

### `FloatingXpService`

- 管理 VisualElement 对象池。
- 执行屏幕坐标换算、数字聚合和回收。

### `MobileJoystickController`

- 监听 `PointerDown`、`PointerMove`、`PointerUp`、`PointerCancel`。
- 将 `delta / maxRadius` 映射到 `MoveIntent`。
- 支持动态生成和左右手布局。
- 在暂停、失焦、触摸取消时归零。

### `SettingsScreenController`

- 读取与校验设置。
- 即时应用音量、摇杆透明度和动态效果。
- 将图形设置提交给统一显示配置服务。

## 6. 输入阻断

UI Toolkit 的按钮事件不能自动阻止所有世界输入，需要显式门控：

```text
InputGate.WorldInputEnabled =
    gameState == Playing
    && !modalVisible
    && !pointerStartedOnInteractiveUi
```

世界输入使用统一 `MoveIntent`，不直接读取 `Input.GetAxis`。

## 7. 响应式与安全区

- `Screen.safeArea` 转换为 Panel 坐标。
- 根节点通过 padding 避开刘海和圆角。
- 短边小于 600dp：
  - HUD 字号降低 10%。
  - 排行折叠。
  - 摇杆保持至少 136dp。
- 横屏比例超过 21:9：
  - 增加左右 HUD 边距。
  - 中央提示仍保持视觉居中。

## 8. 动画实现

优先级：

1. USS transition：Hover、颜色、透明度。
2. `IVisualElementScheduledItem` 或统一 Tween 服务：位置、缩放、经验追赶。
3. 复杂升级时由 EffectDirector 驱动世界层，UI 只接收阶段事件。

不要依赖大量 `schedule.Execute` 形成不可取消的重复任务。

## 9. UI 与玩法事件

建议只订阅：

```text
XpChanged
LevelUp
TimerChanged
RankChanged
ConsumeCommitted
SwallowRejected
SettingsChanged
```

禁止 HUD 每帧查询 `HoleController` 内部字段。

## 10. 图形资源导入

- PNG 面板、按钮和条状素材设置合理九宫格边界。
- SVG 如需矢量显示，确保项目具备 UI Toolkit 可用的 SVG/Vector Graphics 支持。
- 当前包未列出 Vector Graphics 依赖时，优先使用现有 PNG，或把需要的 SVG 导出为 2× PNG。
- 图集建议：
  - UI common
  - UI joystick
  - UI icons

## 11. 测试

- 1920×1080
- 1280×720
- 1920×1200
- 2560×1080
- 2400×1080 手机安全区
- 1024×768 平板

每个分辨率都检查：

- 面板不溢出。
- 文字不截断。
- 摇杆和按钮不重叠。
- 焦点顺序合理。

## 12. 验收

- 所有核心界面均由 UXML/USS 构建。
- 没有每帧创建/销毁 VisualElement。
- 打开/关闭系统界面不会丢失已有 HUD 数据。
- 触摸、鼠标、键盘三套输入可共存且互不冲突。
