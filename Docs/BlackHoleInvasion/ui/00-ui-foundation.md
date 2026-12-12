# UI 00：视觉基础与资源规范

## 1. UI 目标

UI 需要传达三种感受：

1. 黑色旋涡的神秘与危险。
2. 城市低模风格的明快、可爱。
3. 数字不断增长的爽快感。

界面不遮挡吞噬目标，不长时间冻结操作，不使用过度拟物或与城市风格冲突的厚重复古装饰。

## 2. 技术约束

- 运行时 UI 全部使用 UI Toolkit。
- 逻辑分辨率：`1920×1080`。
- Panel Settings 使用 `Scale With Screen Size`，参考分辨率 `1920×1080`，Match `0.5`。
- 桌面支持鼠标和键盘焦点；移动端支持触摸与多指。
- UI 必须遵循设备安全区。
- 不使用 UGUI Canvas 搭建主界面。
- 玩家可见界面统一使用简体中文，不在中文句子中混用英文按钮或状态词。

## 3. 视觉语言

### 3.1 关键词

- 深夜蓝
- 玻璃面板
- 霓虹青
- 经验金
- 低模几何
- 旋涡弧线
- 少量警示红

### 3.2 设计母题

- 主要容器使用“切角 / 斜边”而非大量圆角。
- 装饰线使用同心弧和环形刻度，暗示黑洞引力。
- 大数字使用窄体、全大写、强对比。
- 面板可以是玻璃质感，但信息区必须保持高对比和不透明底板。

## 4. 颜色令牌

| Token | 色值 | 用途 |
| --- | --- | --- |
| `--color-bg-deep` | `#07111F` | 标题背景、模态遮罩 |
| `--color-surface` | `#122238` | 主面板 |
| `--color-surface-2` | `#1A304B` | 二级面板、行背景 |
| `--color-glass` | `rgba(16, 31, 51, 0.78)` | 玻璃面板 |
| `--color-text` | `#F4F8FF` | 主要文字 |
| `--color-text-muted` | `#9BB0C8` | 辅助文字 |
| `--color-accent` | `#50E3FF` | 主按钮、选中状态 |
| `--color-xp` | `#FFD65A` | 经验值、升级 |
| `--color-success` | `#66F2B2` | 成功、可吞噬 |
| `--color-danger` | `#FF6377` | 淘汰、不可吞噬 |
| `--color-locked` | `#7E8EA3` | 锁定状态 |
| `--color-shadow` | `rgba(0, 0, 0, 0.55)` | 阴影 |

等级颜色建议：

- 1～4：青色。
- 5～8：蓝紫。
- 9～11：金色。
- 12～15：橙红。

## 5. 字体

现有字体：

- `Assets/UI/BlackHoleRuntime/Fonts/NotoSansCJKsc-Regular.ttf`
- `Assets/UI/BlackHoleRuntime/Resources/BlackHoleCJK Final SDF.asset`（FontAsset、AtlasTexture、Material 三个持久化资源）

使用方式：

| 层级 | 字体 | 建议字号 |
| --- | --- | --- |
| 游戏标题 | Noto Sans CJK SC | 84～112 |
| 屏幕标题 | Noto Sans CJK SC | 36～52 |
| 按钮 | Noto Sans CJK SC | 22～30 |
| HUD 数值 | Noto Sans CJK SC | 26～44 |
| 正文 | Noto Sans CJK SC | 17～22 |
| 小提示 | Noto Sans CJK SC | 13～17 |

UI Toolkit 中通过 `FontDefinition` 或主题样式统一引用，禁止各 UXML 随意指定不同字体。

## 6. 尺寸令牌

| Token | 值 |
| --- | ---: |
| `--space-1` | 4 |
| `--space-2` | 8 |
| `--space-3` | 12 |
| `--space-4` | 16 |
| `--space-6` | 24 |
| `--space-8` | 32 |
| `--radius-sm` | 8 |
| `--radius-md` | 14 |
| `--radius-lg` | 22 |
| 最小点击区 | 48×48 |
| HUD 外边距 | 桌面 32，手机安全区外再留 16 |

## 7. 现有素材映射

### 面板

- 优先：`Assets/UI2/Vector/Extra/panel_glass*.svg`
- 备选：`Assets/UI2/PNG/*` 中对应面板 PNG。
- UI Toolkit 中使用九宫格切图，确保四角不拉伸。

### 按钮

- 主要按钮：`button_rectangle_depth`/`button_square_depth`。
- 次要按钮：`button_rectangle`/`button_square`。
- 关闭按钮：可用图标或窄方形按钮。
- Hover、Pressed、Disabled 三种状态由 USS 调整颜色、位移和透明度。

### 经验条

- 使用 `bar_shadow_round_*` 系列作为外框与填充切片。
- 不允许直接把复杂长条素材整体缩放，必须设置九宫格边界。

### 移动控制

- 使用 `Assets/UIMobileControl/Vector/Style A/`：
  - 底座：`joystick_circle_pad_b.svg`
  - 摇杆：`joystick_circle_nub_b.svg`
- 若项目未启用 UI Toolkit 的 SVG 矢量导入，则先把 SVG 转为 PNG 并保持 2× 分辨率。

### 图标

- 优先使用 UI/UI2 中已有线性图标。
- 不混用多个图标家族的描边粗细。
- 未提供的图标需要统一补画：设置、音量、全屏、震动、摇杆、暂停、继续、重开、退出。

## 8. 状态规范

按钮必须有：

- Normal
- Hover
- Focus
- Pressed
- Disabled

滑块必须有：

- 轨道
- 填充
- 手柄
- 当前数值
- 键盘焦点环

经验条必须有：

- 底槽
- 追赶层（浅色延迟）
- 即时层（主色）
- 高光扫过
- 升级临界闪烁

## 9. 动效原则

- 普通按钮反馈：`0.08～0.16 秒`。
- 面板打开：`0.18～0.26 秒`。
- HUD 数字跟随：`0.18～0.35 秒`。
- 升级动效：约 `0.4～2.2 秒`，操作阻塞为 `0 秒`。
- 所有移动效果使用缓动，不使用生硬线性位移。
- “减少动态效果”开启后：
  - 关闭大幅缩放。
  - 关闭色差闪烁。
  - 震动幅度降低 70%。
  - 浮动数字只淡入淡出，不做弹跳。

## 10. 可访问性

- 主要文字对比度至少 4.5:1。
- 不仅用颜色表达“可吞噬 / 不可吞噬”，同时使用图标或文案。
- 字号缩放：100% / 115% / 130%。
- 键盘完整导航：`Tab` 移动焦点，`Enter/Space` 激活，`Esc` 返回。
- 触控目标至少 48×48。
