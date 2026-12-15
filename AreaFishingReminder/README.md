# Area Fishing Reminder / 区域钓鱼提醒

为《空洞骑士：丝之歌》的《Sea of Sorrow》钓鱼系统制作的 BepInEx 5 插件。

当玩家走近可钓鱼的水体时，在屏幕右侧显示该水体可收集的鱼种、所需鱼饵以及是否已经收集。

## 功能

- 靠近普通水体或熔岩钓鱼点时自动显示钓鱼提醒面板
- 从游戏自身的 `ReelbugSource` 数据读取当前水体的鱼池，不依赖手工维护的固定鱼种表
- 使用游戏当前语言显示鱼类名称
- 使用游戏自身的收集状态判断鱼种是否已收集
- 显示每种鱼需要的鱼饵：基础、熔岩或生命血
- 显示当前水体的收集进度，例如 `3/8 已收集`
- 支持中文和英文界面文本
- 可通过热键临时隐藏或显示面板
- 所有主要参数均可在 BepInEx 配置文件中调整

## 环境要求

- Hollow Knight: Silksong `1.1.33339`（Sea of Sorrow）
- BepInExPack-Silksong 1.0.3（BepInEx 5.4.23.4）

## 安装

1. 先安装 `BepInExPack-Silksong`。
2. 将构建生成的 `AreaFishingReminder.dll` 放到：

```text
<游戏目录>\BepInEx\plugins\7zf0x-AreaFishingReminder\
```

3. 启动游戏。

## 使用

- 靠近可钓鱼的水体，面板会显示在屏幕右侧。
- `[✓]` 表示该鱼种已经收集。
- `[ ]` 表示该鱼种尚未收集。
- 默认按 `F6` 临时隐藏或显示面板。
- 普通 UI 文本会根据游戏语言在中文和英文之间自动切换；鱼名由游戏自身本地化数据提供。

## 配置

首次加载后会在以下路径生成配置文件：

```text
BepInEx\config\io.github.7zf0x.areafishingreminder.cfg
```

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `General.Enabled` | `true` | 是否启用钓鱼提醒 |
| `Detection.ProximityDistance` | `8` | 与水体碰撞体边缘的触发距离，单位为游戏世界单位 |
| `UI.ShowLureRequirement` | `true` | 是否显示所需鱼饵 |
| `UI.FontSize` | `20` | 1080p 下的基础字号，会随分辨率缩放 |
| `UI.Opacity` | `0.88` | 面板背景不透明度 |
| `Hotkeys.ToggleOverlay` | `F6` | 临时切换面板显示 |

## 工作原理

- 通过 `ReelbugSource` 查找当前场景中启用的可钓鱼水体。
- 如果是 `SurfaceWaterRegion` 或 `LavaBox`，使用碰撞体边界计算玩家与水体的实际距离。
- 从 `ReelbugSource.reelbugGroup`、一次性鱼池或当前区域的默认鱼池读取鱼种。
- 仅保留 `Reelbug.GetCollectibleReelbug()` 返回有效图鉴物品且 `ShowInCollection` 为真的鱼种。
- 通过 `CollectableItemReelbug.GetDisplayName(...)` 获取本地化名称。
- 通过 `CollectableItemReelbug.IsListedInCollection()` 与 `CollectedAmount` 判断是否已收集。

## 构建

在项目目录执行：

```powershell
dotnet build
```

构建完成后：

- DLL 会复制到 `BepInEx\plugins\7zf0x-AreaFishingReminder\`
- Thunderstore 压缩包会生成到 `thunderstore\dist\`

## 兼容性

本项目针对《Sea of Sorrow》`1.1.33339` 编译。游戏更新后，鱼池数据结构或本地化 API 可能发生变化，需要重新构建并测试。
