# 09 运行与构建说明

## 1. 启动游戏

编辑器：

1. 打开 `Assets/Scenes/BlackHole.unity`。
2. 点击 Play。
3. 在标题画面点击 `START INVASION`。

Windows 构建：

- 可执行文件：`Builds/Windows/BlackHoleInvasion.exe`
- 构建配置：StandaloneWindows64
- 构建结果：成功
- 启动冒烟测试：成功，无脚本、Shader、资源加载错误

## 2. 操作

桌面端：

- `WASD` 或方向键移动。
- `Esc` 暂停/继续。
- 升级不打断操作；界面会显示本次半径增量并继续播放黑洞扩张动画。

移动端：

- 左下角虚拟摇杆移动。
- 右下角暂停按钮。
- 摇杆大小、透明度和左右手布局的数据结构已经保留。

## 3. 玩法

- 开局黑洞半径约 1 米。
- 角色靠近并覆盖尺寸足够小的物体时自动吞噬。
- 单次奖励最低 1 XP。
- 达到等级阈值后升级并扩大半径。
- 尺寸不足的目标会显示红色提示与冲击反馈。
- 单局 300 秒（5 分钟），结束时根据等级、经验和质量计算排名。

## 4. 当前 UI

UI 使用 UI Toolkit：

- `Assets/UI/BlackHoleRuntime/GameUI.uxml`
- `Assets/UI/BlackHoleRuntime/GameUI.uss`
- `Assets/UI/BlackHoleRuntime/BlackHolePanelSettings.asset`
- `Assets/Scripts/BlackHole/BlackHoleUIController.cs`

游戏内 UI 使用简体中文。源字体为 `Assets/UI/BlackHoleRuntime/Fonts/NotoSansCJKsc-Regular.ttf`，运行时使用 `Assets/UI/BlackHoleRuntime/Resources/BlackHoleCJK Final SDF.asset`。标题、HUD、设置、暂停、升级和结算界面统一使用中文文案。

## 5. 重建场景

在 Unity 菜单执行：

```text
Tools > Black Hole > Build Stylized City Scene
```

该命令会重建城市、刷新可吞噬数据并重新安装：

- 游戏管理器
- UI Toolkit 文档
- PanelSettings
- 音效引用

## 6. 构建

通过 Unity Build Settings 选择 `StandaloneWindows64`，场景列表中的 `BlackHole` 必须启用。输出目录可继续使用：

```text
Builds/Windows/BlackHoleInvasion.exe
```

如动态 Shader 报错，确认 `Project Settings > Graphics > Always Included Shaders` 包含：

- `Unlit/Color`
- `Sprites/Default`
- `Particles/Standard Unlit`
