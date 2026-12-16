# Area Fishing Reminder

A compact, in-game-style fishing reminder for **Hollow Knight: Silksong** (Sea of Sorrow). When you approach a fishable water body, the mod displays a small overlay on the right side of the screen with the fish available there, their collection status, and any special lure requirements.

> The English documentation is the primary version. An optional Chinese summary is available at the bottom of this page.

## Features

- Automatically detects nearby normal fishing spots and lava fishing spots.
- Reads the current fishing spot's fish pool, collection icons, localized fish names, and collection status directly from game data.
- Lists the fish available in the current pool with their original collection icons and localized names.
- Makes collection progress easy to scan:
  - Collected fish stay bright and display a gold `✓`.
  - Uncollected fish are grayed out.
- Displays original in-game HUD icons for Lava and Lifeblood lures; basic lures are not marked.
- When the current pool contains special-lure fish, shows a **Special lures:** legend at the top; each lure label is colored according to whether all fish requiring that lure have been collected.
- Uses the game's own UI font, ESC-menu ornaments, fish icons, and lure sprites for a native look.
- Includes smooth fade-in/out, height transitions, and animated fish-row additions/removals.
- Automatically hides while the pause/options menu, inventory, map, crest, and other game UI panes are open.
- Press `F6` by default to temporarily hide or show the overlay.

## Requirements

- Hollow Knight: Silksong `1.1.33339` (Sea of Sorrow)
- BepInExPack-Silksong `1.0.3`

## Installation

1. Install BepInExPack-Silksong.
2. Place `AreaFishingReminder.dll` (and optionally `AreaFishingReminder.pdb`) in:

```text
BepInEx\plugins\AreaFishingReminder\
```

3. Launch the game.

## Configuration

The configuration file is created after the first launch at:

```text
BepInEx\config\AreaFishingReminder.cfg
```

| Setting | Default | Description |
| --- | --- | --- |
| `General.Enabled` | `true` | Enable or disable the fishing reminder. |
| `Detection.ProximityDistance` | `8` | Trigger distance from the edge of a fishable water body (1-30). |
| `UI.ShowLureRequirement` | `true` | Show special lure icons and the legend. |
| `UI.FontSize` | `20` | Base font size at 1080p; scales with vertical resolution (12-36). |
| `UI.Opacity` | `0.88` | Opacity of the decorative ornaments (0.35-1.0). |
| `Hotkeys.ToggleOverlay` | `F6` | Temporarily hide or show the overlay for the current session. |

## Compatibility and Notes

- Built for Hollow Knight: Silksong `1.1.33339` (Sea of Sorrow).
- Game updates may change fishing data or UI APIs, so an update to the mod may be required.
- The mod reads game state and draws a local overlay only. It does not alter fish pools, catch rates, or fishing results.
- As with any mod, back up your save files before installing or updating.

## Building from Source

```powershell
dotnet build
```

Build output is placed in `bin\Debug\netstandard2.1\`, and the Thunderstore package is written to `thunderstore\dist\`.

Source: [7zf0x/HollowKnightMods](https://github.com/7zf0x/HollowKnightMods/tree/main/AreaFishingReminder)

---

## 中文说明（可选）

以下内容仅为方便中文读者阅读的简要说明；本页面的主要文档为上方英文版本。

**区域钓鱼提醒（Area Fishing Reminder）** 是《空洞骑士：丝之歌》Sea of Sorrow 钓鱼系统的 BepInEx 5 插件。靠近普通或熔岩钓鱼点时，屏幕右侧会显示当前水体的鱼种、收集状态和特殊鱼饵需求。

- 已收集鱼种会高亮并显示金色 `✓`，未收集鱼种以灰色显示。
- 熔岩与生命血鱼饵使用游戏原版 HUD 图标；基础鱼饵不额外标注。
- 当前鱼池包含特殊鱼饵时，顶部会显示“特殊鱼饵：”图例，名称颜色按对应鱼种是否已全部收集区分。
- 界面复用游戏字体、ESC 菜单饰纹和原版图标，并支持淡入淡出、高度过渡及条目增删动画。
- 打开暂停/选项、背包、地图、纹章等界面时自动隐藏；默认按 `F6` 临时隐藏或显示面板。

**安装要求：** Hollow Knight: Silksong `1.1.33339`（Sea of Sorrow）+ BepInExPack-Silksong `1.0.3`。将 `AreaFishingReminder.dll` 放到 `BepInEx\plugins\AreaFishingReminder\` 后启动游戏。

**配置：** 配置文件位于 `BepInEx\config\AreaFishingReminder.cfg`，可调整触发距离、字号、饰纹透明度、特殊鱼饵提示和快捷键。
