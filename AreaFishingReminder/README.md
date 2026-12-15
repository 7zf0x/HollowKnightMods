# Area Fishing Reminder / 区域钓鱼提醒

为《空洞骑士：丝之歌》的《Sea of Sorrow》钓鱼系统制作的 BepInEx 5 插件。

当玩家走近可钓鱼的水体时，在屏幕右侧以游戏原版装饰风格显示该水体的鱼种图标、名称和收集状态。

## 功能

- 靠近普通水体或熔岩钓鱼点时自动显示钓鱼提醒面板
- 从游戏自身的 `ReelbugSource` 数据读取当前水体的鱼池，不依赖手工维护的固定鱼种表
- 使用游戏当前语言显示鱼类名称
- 使用游戏自身的收集状态判断鱼种是否已收集
- 每行显示对应鱼种在游戏图鉴中的图标，所有鱼图标均保持完全不透明，不按收集状态降低透明度；鱼名按长度从短到长排列
- 每行整体居中显示为“图标 + 鱼名 + `✓` + 可选鱼饵标签”，`✓` 紧跟在已收集鱼名之后
- 鱼池变化导致条目新增或删除时，新条目线性淡入、被删除条目在原槽位线性淡出；淡出期间保留原占位，上下高度在变更前后平滑过渡，同一鱼池刷新不会重复播放
- 已收集鱼种使用明亮图标、亮色文字和 `✓` 标记；未收集鱼种使用与游戏提示文字一致的 `#555555` 灰色
- 鱼名使用游戏暂停菜单的 `TrajanPro-Bold` 字体，并通过其内置回退字体显示中文
- 复用暂停菜单的 9 帧原版精灵 `pause_top_fleur0000`–`0008` 与 `bottom_fleur0000`–`0008`，不使用左右边框
- 不绘制黑色背景板，仅显示上下饰纹、鱼类图标和文字
- 紧凑面板不显示标题和计数，按游戏 ESC 菜单的真实实现线性淡入/淡出并逐帧展开/收起饰纹；切换鱼池或持续停留时不会重复播放
- 显示每种鱼需要的鱼饵：基础、熔岩或生命血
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
- 靠近水体时文字与图标按游戏实际速度 `5.0` 线性淡入，上下饰纹同时以 30 FPS 从第 0 帧播放到第 8 帧；离开时反向播放。
- 明亮图标、亮色文字和 `✓` 表示该鱼种已经收集。
- 与游戏提示文字一致的灰色图标和文字表示该鱼种尚未收集。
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
| `UI.Opacity` | `0.88` | 装饰饰纹的不透明度 |
| `Hotkeys.ToggleOverlay` | `F6` | 临时切换面板显示 |

## 工作原理

- 通过 `ReelbugSource` 查找当前场景中启用的可钓鱼水体。
- 如果是 `SurfaceWaterRegion` 或 `LavaBox`，使用碰撞体边界计算玩家与水体的实际距离。
- 从 `ReelbugSource.reelbugGroup`、一次性鱼池或当前区域的默认鱼池读取鱼种。
- 仅保留 `Reelbug.GetCollectibleReelbug()` 返回有效图鉴物品且 `ShowInCollection` 为真的鱼种。
- 通过 `CollectableItemReelbug.GetDisplayName(...)` 获取本地化名称。
- 通过 `CollectableItemReelbug.GetCollectionIcon()` 获取游戏内鱼种图标。
- 通过 `CollectableItemReelbug.IsListedInCollection()` 与 `CollectedAmount` 判断是否已收集。
- 从游戏已加载的 `Title Fleurs` 图集中读取上下饰纹各 9 帧；必要时通过 Addressables 加载 `titlefleurs.spriteatlas.bundle`，再调用 `SpriteAtlas.GetSprite` 取得精灵，资源尚未就绪时仅绘制简洁的上下细线兜底。
- 从游戏已加载字体中取得暂停菜单使用的 `TrajanPro-Bold`；尚未取得时暂用系统中文字体兜底。
- 仅在扫描结果从“附近无钓鱼点”变为“附近有钓鱼点”时开始淡入，反向变化时保留最后一份鱼池数据并淡出。
- 正文透明度按 `UIManager.MENU_FADE_SPEED = 5.0` 线性变化约 0.2 秒完成；上下饰纹使用原版动画控制器的 9 帧、30 FPS、约 0.3 秒播放节奏。
- 鱼类条目以本地化鱼名作为稳定标识比较前后鱼池；新增项从透明度 0 淡入到 1，删除项在原槽位从当前透明度淡出后移除。
- 条目淡出期间不会立即压缩布局；新增项先获得临时槽位并带动面板高度展开，淡出结束后再用约 0.2 秒收拢到最终排序高度，避免条目重叠和高度跳变。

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
