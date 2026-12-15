# 《空洞骑士：丝之歌》Mod 开发指南

本文档记录一套截至 2026-12-15 可用的 Windows 开发流程。推荐技术栈为：

- **BepInExPack-Silksong**：加载 Mod、管理依赖并提供日志与配置
- **C# / .NET 10 SDK**：编写插件
- **Silksong.Modding.Templates**：官方社区项目模板
- **HarmonyX / MonoDetour**：运行时修改游戏方法
- **Silksong.FsmUtil**：修改 PlayMaker 状态机
- **Thunderstore**：发布和分发 Mod

核心原则：不要直接修改游戏原始文件。Mod 以 DLL 插件的形式加载，并在运行时通过补丁或读取游戏数据改变行为。

## 1. 当前开发环境

工作目录：

```text
D:\GameDev\HollowKnightMods
```

当前机器已配置完成：

- **.NET SDK 10.0.405** 和 .NET SDK 9.0.302
- **JetBrains Rider 2026.1.3**，实际可执行文件位于 `D:\Software\JetBrains Rider 2025.1.4\bin\rider64.exe`（目录名保留了旧版本名称）
- 游戏安装目录：`D:\Software\Steam\steamapps\common\Hollow Knight Silksong`
- **BepInExPack-Silksong 1.0.3**，内置 BepInEx 5.4.23.4，已安装到游戏根目录
- BepInEx 控制台窗口默认关闭，避免启动时抢占游戏焦点；日志写入 `BepInEx\LogOutput.log`
- **Silksong.Modding.Templates 2.8.0** 已安装，可用短名称：`silksongplugin`、`silksongpath`
- 已通过临时工程的端到端验证：依赖还原、插件编译和 Thunderstore 打包均为 0 个警告、0 个错误

换一台机器开发时，需要重新安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)、Rider 2025.3 或更高版本、BepInExPack-Silksong 和官方模板。

## 当前 Mod 子项目

### Area Fishing Reminder / 区域钓鱼提醒

- 目录：`AreaFishingReminder\`
- 目标游戏版本：`1.1.33339`（Sea of Sorrow）
- 功能：玩家靠近可钓鱼水体时，显示该水体可收集的鱼种、所需鱼饵和已收集状态
- 技术实现：读取场景中的 `ReelbugSource` 与 `ReelbugGroup`，通过游戏自身的 `CollectableItemReelbug` 本地化名称和收集数据展示信息
- 构建：`dotnet build AreaFishingReminder\AreaFishingReminder.csproj`
- 详细说明：[AreaFishingReminder/README.md](AreaFishingReminder/README.md)

## 2. 理解主要组件

| 组件 | 用途 |
| --- | --- |
| BepInExPack-Silksong | 加载插件、输出日志、管理配置和 Mod 依赖 |
| HarmonyX / MonoDetour | 拦截或替换游戏 C# 方法 |
| Silksong.GameLibs | 提供编译所需的游戏程序集，模板会自动引用 |
| Silksong.FsmUtil | 读取、添加和修改 PlayMaker FSM 状态 |
| Silksong.ModMenu | 在游戏设置菜单中显示 Mod 选项 |
| Silksong.DataManager | 保存 Mod 自定义数据 |
| Silksong.AssetHelper | 加载自定义贴图、音频和预制体等资源 |
| Silksong.I18N | 多语言文本支持 |

普通数值调整和体验增强一般只需要 BepInEx + HarmonyX。涉及敌人 AI、Boss 或剧情流程时，通常还需要 FsmUtil。

## 3. 安装 Mod 运行环境

玩家侧推荐通过 Thunderstore Mod Manager 或其他兼容管理器安装 `BepInExPack-Silksong`。

如果手动安装：

1. 下载 [BepInExPack-Silksong](https://github.com/silksong-modding/BepInExPack-Silksong)。
2. 解压到一个临时目录，不要直接解压到游戏根目录。
3. 把 `BepInExPack` 文件夹中的内容移动到游戏根目录，也就是 `Hollow Knight Silksong.exe` 所在目录。
4. 启动一次游戏，确认生成以下路径：

```text
BepInEx\plugins\
BepInEx\LogOutput.log
```

使用模组管理器时，项目里的路径应指向管理器的配置档目录，而不是 Steam 原始安装目录。该配置档目录下应当存在 `BepInEx\plugins`。

## 4. 创建第一个 Mod 工程

在 PowerShell 中执行：

```powershell
cd D:\GameDev\HollowKnightMods

dotnet new install Silksong.Modding.Templates --add-source https://git.silksong-modding.org/api/packages/silksong-modding/nuget/index.json

dotnet new silksongplugin --help
```

查看帮助并确认参数后创建工程：

```powershell
dotnet new silksongplugin `
  -n FirstMod `
  -o FirstMod `
  --username 7zf0x `
  --silksong-install-path "D:/Software/Steam/steamapps/common/Hollow Knight Silksong"

cd .\FirstMod
dotnet build
```

参数说明：

- `--username`：用于生成默认插件 GUID 和仓库地址，当前项目使用 GitHub 用户名 `7zf0x`
- `--silksong-install-path`：当前机器已安装的 Steam 游戏根目录；使用模组管理器时改填对应配置档目录
- 如果 Thunderstore 用户名与 GitHub 用户名不同，请查看 `--help` 中的 Thunderstore 参数
- 需要针对旧版游戏时，通过 `--help` 查看 `-gv` 参数的可用版本

模板默认面向最新版游戏。截至本文档更新时，模板已支持《Sea of Sorrow》更新 `1.1.33339`。

生成的主要文件：

| 文件 | 用途 |
| --- | --- |
| `Plugin.cs` 或模板生成的插件类 | Mod 入口 |
| `*.csproj` | 编译、依赖和构建后复制配置 |
| `Directory.Build.props` | Mod 名称、版本等公共元数据 |
| `SilksongPath.props` | 本地游戏路径和插件复制路径 |
| `thunderstore\thunderstore.toml` | Thunderstore 发布配置 |
| `.github\workflows\build-publish.yml` | 自动构建和发布工作流 |

`SilksongPath.props` 包含本机路径，不应提交到 Git。

## 5. 编写初始插件

模板生成的入口类大致如下：

```csharp
using BepInEx;

namespace FirstMod;

[BepInAutoPlugin(id: "io.github.your_github_name.firstmod")]
public partial class FirstModPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        Logger.LogInfo($"Mod 已加载: {Name} ({Id})");
    }
}
```

关键约定：

- `Awake()` 是插件初始化入口。
- `id` 是 BepInEx 插件 GUID，必须全局唯一，首次发布后不要修改。
- Mod 显示名称和版本在 `Directory.Build.props` 中维护。
- 如果依赖其他 Mod，在插件类上添加 `[BepInDependency("...")]`，并在 Thunderstore 配置中声明依赖。

## 6. 构建和测试

在工程目录执行：

```powershell
dotnet build
```

模板会：

1. 编译插件 DLL。
2. 把 DLL 和 PDB 复制到 `SilksongPath.props` 指定的 `BepInEx\plugins` 目录。
3. 在 `thunderstore\dist` 下生成可发布的压缩包。

启动游戏后检查日志：

```text
<游戏目录或配置档目录>\BepInEx\LogOutput.log
```

如果看到“Mod 已加载”日志，说明开发环境已经打通。

测试建议：

- 测试时先只保留当前开发的 Mod，减少其他 Mod 的干扰。
- 遇到崩溃或功能无效时，先检查日志中的插件加载错误和 Harmony 补丁错误。
- 每次测试后确认退出重进、存档读取和配置开关仍然正常。

## 7. 按功能选择实现方式

| 目标功能 | 推荐实现 |
| --- | --- |
| 修改血量、伤害、移动速度、资源倍率 | HarmonyX 修改对应方法或字段 |
| 添加快捷键和功能开关 | BepInEx Config + 输入检测 |
| 自动回血、跳过动画、显示提示 | HarmonyX Postfix / Prefix |
| 修改敌人 AI、Boss 行为或剧情流程 | HarmonyX + Silksong.FsmUtil |
| 增加 Mod 设置界面 | Silksong.ModMenu |
| 保存自定义进度或物品 | Silksong.DataManager |
| 导入新图片、音效或物体 | Silksong.AssetHelper |
| 新物品、新技能、新地图、新 Boss | 组合 Harmony、FSM、资源、动画和场景逻辑 |

查找游戏内部类型和方法时，可以使用 ILSpy 等 .NET 反编译工具查看游戏程序集。优先使用改动范围小的 `Prefix` 或 `Postfix`；只有在无法通过前后置补丁实现时，再考虑复杂的 `Transpiler` 或直接改写 IL。

如果修改 PlayMaker 状态机，添加 FsmUtil 后通常需要在插件类上声明：

```csharp
[BepInDependency("org.silksong-modding.fsmutil")]
```

具体 NuGet 版本和 Thunderstore 依赖字符串应以 [Silksong.FsmUtil](https://github.com/silksong-modding/Silksong.FsmUtil) 文档为准。

## 8. 推荐的第一个项目

不要从“新地图”或“新 Boss”开始。推荐按以下顺序推进：

1. 让插件成功加载并写入日志。
2. 增加一个可以保存和读取的配置项。
3. 找到一个安全的 Harmony 补丁点，修改一个简单数值。
4. 把开关接入 `Silksong.ModMenu`。
5. 测试存档、退出重进和配置切换。
6. 再增加第二个功能或引入 FSM 修改。

一个合适的小目标包括：

- 可配置的玩家移动速度倍率
- 无限或自动恢复的丝线
- Boss 血量或伤害显示
- 自定义快捷键触发特定效果
- 可开关的自动拾取或跳过重复流程

## 9. 常见注意事项

- 不要修改游戏原始文件，优先通过 BepInEx 插件工作。
- 不要打包或传播游戏原版 DLL、模型、音频、贴图等专有资源。
- 不要随意更换已发布 Mod 的插件 GUID。
- 不要把 `SilksongPath.props`、本地构建产物和密钥提交到 Git。
- Thunderstore、NuGet 等发布密钥应保存在 GitHub Actions Secrets 中。
- 游戏更新后必须重新测试。Harmony 补丁、IL 逻辑和 FSM 路径可能因游戏更新失效。
- 功能尽量提供配置开关和默认值，出现问题时便于玩家回退。
- 公开使用第三方库时，保留其许可证和依赖声明。

## 10. 发布

功能稳定后：

1. 更新 `Directory.Build.props` 中的版本号。
2. 完善 `thunderstore\thunderstore.toml` 中的名称、描述、依赖和图标。
3. 执行 `dotnet build`。
4. 检查 `thunderstore\dist` 中生成的压缩包。
5. 上传到 [Thunderstore Silksong 社区](https://thunderstore.io/c/hollow-knight-silksong/) 或 GitHub Releases。

模板附带 GitHub Actions，可以在配置好仓库、版本号和发布密钥后自动完成构建与发布。

## 参考链接

- [Silksong Modding 官方文档](https://docs.silksong-modding.org/)
- [Silksong.Modding.Templates](https://github.com/silksong-modding/Silksong.Modding.Templates)
- [BepInExPack-Silksong](https://github.com/silksong-modding/BepInExPack-Silksong)
- [Silksong.GameLibs](https://github.com/silksong-modding/Silksong.GameLibs)
- [Silksong.FsmUtil](https://github.com/silksong-modding/Silksong.FsmUtil)
- [Silksong.ModMenu](https://github.com/silksong-modding/Silksong.ModMenu)
- [Hollow Knight Modding Discord](https://discord.gg/VDsg3HmWuB)
