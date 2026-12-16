# Area Fishing Reminder / 区域钓鱼提醒

为《空洞骑士：丝之歌》的 Sea of Sorrow 钓鱼系统制作的 BepInEx 5 插件。靠近可钓鱼水体时，在屏幕右侧显示鱼种、收集状态和特殊鱼饵信息。

## 功能

- 自动识别附近普通水体与熔岩钓鱼点
- 从游戏数据读取鱼池、图鉴图标、本地化鱼名和收集状态
- 鱼名按长度排序，条目居中显示：图标 + 鱼名 + 可选原版特殊鱼饵图标 + `✓`
- 熔岩鱼饵、生命血鱼饵使用游戏原版 HUD 图标；基础鱼饵不额外标注
- 当前鱼池包含特殊鱼饵时，顶部显示“特殊鱼饵”图例，名称颜色按对应鱼种是否已全部收集区分
- 复用游戏字体与 ESC 菜单饰纹，支持淡入淡出、高度过渡和条目增删动画
- 打开暂停/选项菜单、背包、地图、纹章等界面时自动隐藏
- 默认按 `F6` 临时隐藏/显示面板

## 环境要求

- Hollow Knight: Silksong `1.1.33339`（Sea of Sorrow）
- BepInExPack-Silksong `1.0.3`

## 安装

将 `AreaFishingReminder.dll`（可选 `AreaFishingReminder.pdb`）放到：

```text
BepInEx\plugins\AreaFishingReminder\
```

## 配置

配置文件：`BepInEx\config\AreaFishingReminder.cfg`

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `General.Enabled` | `true` | 是否启用钓鱼提醒 |
| `Detection.ProximityDistance` | `8` | 与水体边缘的触发距离 |
| `UI.ShowLureRequirement` | `true` | 是否显示特殊鱼饵图标与标题图例 |
| `UI.FontSize` | `20` | 1080p 基础字号，随分辨率缩放 |
| `UI.Opacity` | `0.88` | 装饰饰纹不透明度 |
| `Hotkeys.ToggleOverlay` | `F6` | 临时切换面板显示 |

## 构建

```powershell
dotnet build
```

构建产物位于 `bin\Debug\netstandard2.1\`，Thunderstore 压缩包位于 `thunderstore\dist\`。
