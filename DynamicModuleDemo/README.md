# DynamicModuleDemo

三个示例现共用 [DynWheel 引擎](../README.md)。引擎负责模块和资源，`Host.Contracts` 只保留游戏数据与事件。启动脚本独立构建插件，从输出目录读取 DLL。之前留在源码目录的旧 DLL 会被忽略。

一个 .NET 11 控制台宿主，三款可玩的模块示例。Windows 安装 **.NET 11 SDK** 后，双击 [sky.cmd](sky.cmd) 体验动作冒险，双击 [play3d.cmd](play3d.cmd) 进入第三人称探索，或双击 [play.cmd](play.cmd) 进入回合制守城。三者共用动态加载、事件和资产管理代码。

## 逐星航路 · Starwind

![逐星航路标题画面](docs/sky-title.png)

用小狐狸的星弹击退空盗，替迷路的邮船点亮航线。Windows 在本目录运行 `.\sky.cmd`，选择「开始冒险」，进入信标周围的金色光圈并停留至亮起。三座信标全部亮起后，从北面的蓝色航门进入商店。攒够三片羽毛就能制作一架自动攻击的僚机。

**七岛航程**　主线依次经过风铃草甸、琉璃浮礁、霞光空港、暮钟回廊和星蚀天台。草甸、空港后的两座商店还可以选择绕行。先去潮汐船坞护送邮船，再去雷鸣熔炉打破守卫的护盾，就能带着两件专属装备挑战夜枭王的双裂隙阶段。按 **H** 打开手册，切到「航图」，点开岛名查看打法和奖励。

| 风铃草甸 · 点亮信标 | 霞光空港 · 搜寻货箱 | 星蚀天台 · 躲避弹幕 |
|---|---|---|
| ![草甸](docs/sky-meadow.png) | ![空港](docs/sky-harbor.png) | ![星蚀天台](docs/sky-zenith.png) |

**WASD / 方向键** 移动，默认自动瞄准射击。按住鼠标手动瞄准，**空格** 冲刺，**E** 星爆清弹，**Q** 喝药，**Esc** 暂停和查看回放。按 **H** 进入航行手册，切到「引擎」检查精灵图、资产、订阅和已卸载关卡。按 **F3** 显示帧率与碰撞圈。见 [玩法、模块、存档及资源制作指南](docs/sky.md)。

## 逐星行记 · 四境漫游

扮演背着行囊的小狐狸，在四个世界各找到三枚金色星芒。没有解锁顺序，可以随时往返。先按住 **W** 沿路走到第一枚星芒，按 **2** 前往沙漠，再按 **1** 回神社，确认位置和已收集的星芒都保留了。

| [樱渡神社](docs/shrine.jpg) | [赤沙王陵](docs/dunes.jpg) | [夏日海滩](docs/aurora.jpg) |
| --- | --- | --- |
| ![樱林中的鸟居与石灯](docs/shrine.jpg) | ![沙丘间的方尖碑与金字塔](docs/dunes.jpg) | ![夏日海滩上的棕榈、救生塔和帆船](docs/aurora.jpg) |
| **1** · 穿过鸟居，沿红桥过河 | **2** · 绕过方尖碑，探访绿洲 | **3** · 走过沙滩，到帆船旁涉水寻星 |

Windows 也可以从仓库根目录运行以下命令。脚本使用 Release 构建并部署四个场景、一个玩家控制器和一个共用区域插件。浏览器需要支持 WebGL 2，渲染和音效均使用本地代码，无需 Node.js、第三方包或联网取资源。

```powershell
cd DynamicModuleDemo
.\play3d.cmd
```

标准 `dotnet run` 的插件位于 `Host/bin/<配置名>/net11.0/modules/`。使用 Git Bash 或其他 POSIX shell 时，在 `DynamicModuleDemo/` 下运行以下命令。构建和发布 Host 会自动部署插件到输出目录。开发模式可直接修改 `Host/modules` 下的资源后重载。

```sh
./build-modules.sh
dotnet run --project Host -- --play3d
```

宿主只监听 `127.0.0.1` 的随机端口。若没有自动打开页面，复制终端中的完整网址到本机浏览器。可用 `--play3d --no-browser` 仅启动宿主。一次启动对应一个单人世界，同一宿主的页面共享进度。刷新可继续，关闭标签页不会停止宿主。

| 操作 | 按键或手势 |
| --- | --- |
| 移动、奔跑、跳跃 | WASD、按住 Shift、空格 |
| 旋转和俯仰视角 | 拖动画面或用方向键 |
| 切换场景 | 1 / 2 / 3 / 4 或点右上角场景名 |
| 拾取星芒 | 接近即拾取，右下角罗盘标出剩余目标的方向 |
| 调查共鸣碑 | 接近青色碑座后按 E，部分碑需要先收集本境星芒 |
| 回到当前场景起点 | R，保留收集进度 |
| 旅行手册 | H、Esc 或书本图标。打开时暂停，集齐十二枚后可选择重新收集 |
| 触控 | 左侧摇杆推到边缘奔跑，滑动画面转向，右侧箭头跳跃 |
| 退出 | 在手册中点“退出游戏”或在终端按 Ctrl+C。退出后进度清空 |

### 在同一张海滩地图里跨区

按 **3** 到夏日海滩，按 **R** 面向大海。按住 **W** 从椰林营地经过救生海岸，继续涉水到[浅海帆湾](docs/bay.jpg)。左上角显示所在区域，随时按 **H** 暂停并查看已加载的区域。按 **S** 可以原路返回，只需看终端中的 `+ 加载区域` 和 `- 卸载区域` 即可跟踪模块进出。

| 区域 | 范围（米） | 局部资产 |
| --- | --- | --- |
| 椰林营地 | Z 从 9 到 23 | [帐篷、冲浪板、沙滩球](Host/modules/explore/regions/camp.json) |
| 救生海岸 | Z 从 -6 到 9 | [彩色遮阳伞、冲浪板、帐篷](Host/modules/explore/regions/coast.json) |
| 浅海帆湾 | Z 从 -23 到 -6 | [近海帆船、浮标、沙洲遮阳伞](Host/modules/explore/regions/bay.json) |

出生点 Z 为 16，营地和海岸已加载。走到 Z 小于 -15 的深处只剩帆湾。距离区域 **7 米以内** 开始加载，离开 **超过 9 米** 才释放。中间的 2 米缓冲带能防止在边界反复读盘。试着走到浮标处，确认营地已卸载，修改 `camp.json` 第一把遮阳伞的 `scale`，再返回营地就能看到变化。区域文件暂时缺失或格式错误时，宿主保留现有内容并定时重试。

[RegionStream](Host/Explore/RegionStream.cs) 按玩家位置选择区域。三个描述符分别实例化 [RegionModule](Modules/RegionModule/RegionEntry.cs)，每个区域都有独立的加载上下文、资产作用域和事件订阅。海岸线、主要地标、星芒和玩家常驻。跨区只同步有变化时的区域物件集合，保留未变化区域的 GPU 缓冲，直接释放离开区域的缓冲和碰撞体。海滩按 Z 轴分带，城市按 X/Z 二维网格选择街区，均同步读取小型本地 JSON；神社和王陵仍采用整图加载。

### 晴川新城：25 个街区的动态加载展示

按 **4** 进入[晴川新城](docs/city.jpg)。城市可行走范围 **240 × 240 米**，约为海滩面积的 27 倍，分为 **5 × 5 个 48 米见方的街区**。沿南北大道按住 **W + Shift**，经过[中央公园](docs/city-park.jpg)，再沿横向道路用 **A / D** 探索东西街区。每个场景仍有三枚星芒，四境共十二枚。

![晴川新城与街区加载地图](docs/city.jpg)

- 左下角面板可展开或收起。地图北方朝上，金色为所在街区、绿色为已加载街区、灰色为远景；白色箭头标出玩家位置和朝向。手机默认收起。
- 出生点只加载 **3 / 25** 个街区。正常漫游时最多保留 9 个街区，面板实时显示加载、释放、详细物件、资产、事件订阅数及最近三条事件。
- 加载距离按玩家到街区矩形的最短距离计算，同时考虑 X 与 Z。**26 米内**加载，离开 **超过 34 米**卸载，8 米缓冲防止边界抖动。
- 常驻的平面地面、道路边线和简化楼体提供远景轮廓；窗户、商铺雨棚、绿地喷泉、树木、长椅、路灯、路牌、车辆及碰撞体随区域模块一起加载。离开后释放详细 GPU 缓冲及碰撞体。阴影跟随玩家覆盖附近街区。
- 跨街区只更新区域版本，基础地图版本、玩家与收集进度保持不变。切换到其他场景时清空所有城市区域，返回时恢复玩家位置并重新计算附近街区。

### 共鸣碑与传承成长

四境各有三座青色共鸣碑，合计十二座。星芒是主线目标，共鸣碑是需要绕路观察和主动按 **E** 调查的支线目标。三座碑的要求依次为无需星芒、已有一枚本境星芒、已有三枚本境星芒，因此可以选择先走主线，或先记住碑的位置再回来完成。

调查总数会跨场景保留，并在 4 / 8 / 12 座时解锁传承。

| 调查数量 | 传承 | 效果 |
| --- | --- | --- |
| 4 | 风行 | 奔跑速度提高 10% |
| 8 | 轻跃 | 跳跃速度提高 12% |
| 12 | 引星 | 星芒拾取范围提高 22% |

传承会改变之后的路线成本。先完成碑可以更快横穿城市，先完成星芒可以打开后两座碑，集齐后还可以回到已完成场景用更快的移动重新规划路线。详细的循环、数值和后续扩展见 [玩法深度设计](docs/gameplay-depth.md)。

每个街区用一个 `city-行-列` 描述符实例化共用的 `RegionModule.dll`，拥有独立可回收 ALC。数据位于 [explore/regions](Host/modules/explore/regions)，例如南门大道是 [city-4-2.json](Host/modules/explore/regions/city-4-2.json)。可以先走远确认它卸载，修改建筑的 `height` 或车辆的 `yaw`，再走回来观察重新读取；若改建筑体积，请一并调整 `radius`、`halfDepth` 和城市插件中的远景轮廓。损坏 JSON 时界面会提示，修复后自动重试。

这是本地同步加载示范，远景和基础地形常驻。面板中的资产数是活动资产记录数，并非内存占用或网络流量。涉及共享契约和宿主更新，请通过 `play3d.cmd` 启动新版。

### 模块如何协作

| 模块 | 入口 | 作用 |
| --- | --- | --- |
| `player` | [PlayerEntry.cs](Modules/PlayerControllerModule/PlayerEntry.cs) | 常驻，处理移动、重力、跳跃、碰撞、视角和各世界的进度 |
| `shrine` | [ShrineEntry.cs](Modules/ShrineSceneModule/ShrineEntry.cs) | 樱林、河谷、桥和神社 |
| `dunes` | [DunesEntry.cs](Modules/DunesSceneModule/DunesEntry.cs) | 沙丘、绿洲、营地和王陵 |
| `aurora` | [AuroraEntry.cs](Modules/AuroraSceneModule/AuroraEntry.cs) | 夏日海滩、浅滩、救生塔和帆船 |
| `city` | [CityEntry.cs](Modules/CitySceneModule/CityEntry.cs) | 晴川新城、25 街区、远景楼体与街区描述 |

第三个场景已由极光星台热替换为夏日海滩。为兼容已启动的宿主和玩家进度，保留了 `aurora` 标识、原 DLL 文件名、入口名及三枚星芒的顺序。[海滩配置](Host/modules/explore/aurora.json) 控制名称、天空和沙地配色。修改浏览器模型或着色器后，将改过的 Web 文件复制到宿主输出目录的 `Web/`，再刷新页面即可，无需重启宿主。

[ExploreSession](Host/Explore/ExploreSession.cs) 持有玩家句柄。场景也在描述符里声明依赖 `player`。切换时先加载目标 DLL，以带 ID 的 `SceneRequest` 取得地图，成功后才释放旧区域及场景。若目标 DLL 或资产加载失败，修好文件后可再次选择。切换场景时终端检查旧实例、程序集与加载上下文的弱引用，三项应均为 `False`。玩家和一个场景共 **2 份资产、2 个订阅**，每个在线区域各加 1。区域句柄在离开时立即释放，弱引用在累计 16 个或离开场景时批量检查，退出时计数归零。

[ExploreServer](Host/Explore/ExploreServer.cs) 串行处理输入。[共享契约](Host.Contracts/Exploration.cs) 传递高度网格、地标、碰撞体和玩家状态。玩家只保留各场景的位置、朝向、跳跃状态、星芒和共鸣碑记录，传承位掩码由常驻玩家模块计算。浏览器的 [WebGL 2 渲染器](Host/Web/render.js) 进入场景时接收基础地图，区域集合和基础地图使用独立版本号。地形与碰撞共用同一网格和三角形划分。

### 不退出宿主，修改一处场景

1. 按 **2** 离开神社，在终端确认 `[shrine]` 的三项弱引用均已失效。
2. 打开 [shrine.json](Host/modules/explore/shrine.json)，把 `ground` 从 `#90c957` 改为 `#e2ad4b`，保存后按 **1**，观察草地颜色。切走后可改回原值。
3. 也可以修改 [ShrineEntry.cs](Modules/ShrineSceneModule/ShrineEntry.cs) 中的地形或地标。用 play3d.cmd 启动并在其他场景停留时，从 `DynamicModuleDemo/` 单独构建并复制该插件，按 **1** 返回。

```powershell
dotnet build Modules/ShrineSceneModule -c Release
Copy-Item Modules/ShrineSceneModule/bin/Release/net11.0/ShrineSceneModule.dll Host/obj/ExploreBuild/bin/Host/release/modules/ -Force
```

[player.json](Host/modules/explore/player.json) 可调步速、奔跑速度和跳跃高度。玩家一直驻留，修改玩家文件、共享契约、模块描述符或宿主后请重启。切换场景时已收集的星芒按各自列表的顺序记忆。

### 3D 自动验收

用 `play3d.cmd` 部署过 Release 后，在 `DynamicModuleDemo/` 执行 `dotnet Host/obj/ExploreBuild/bin/Host/release/Host.dll --check3d`。用默认 `./build-modules.sh` 部署后执行 `dotnet run --project Host -- --check3d`。验收使用随附的玩家参数，检查移动、跳跃、碰撞、边界、海滩分区及城市 25 街区的二维预加载与卸载、边界滞回、碰撞、长距离往返、跨场景状态保留、全部十二枚星芒和十二座共鸣碑可达、三档传承、重置以及卸载回收。成功时输出 `ALL 3D CHECKS PASSED`。此项无需浏览器。

## 烽火隘口 · 回合制守城

你是城门最后一名守卫。看准敌人的下一招，用剑、盾和两瓶药水守住三波进攻。游戏是回合制，停下来改文件不会消耗回合。

## 开始试玩

需要 **.NET 11 SDK**。Windows 可双击 [play.cmd](play.cmd) 构建并开玩。也可以从工作区根目录用 Git Bash 或其他 POSIX shell 运行以下三行。

```sh
cd DynamicModuleDemo
./build-modules.sh
dotnet run --project Host -- --play
```

战斗时按单个键即可。第一波试试 **1 → 1 → 3**，两次挥剑积满蓄力，接着用重击赶在敌人出招前结束战斗。每波之间可以选择磨剑或休整。

| 按键 | 效果 |
| --- | --- |
| 1 / 2 | 挥剑 / 格挡。格挡降低 30 点伤害，受到攻击时反击并获得蓄力 |
| 3 / 4 | 消耗 2 点蓄力打出重击 / 喝药回复 40 点生命，占用一回合 |
| E | 修改敌人初始血量。输入数字后回车保存到源文件，直接回车取消 |
| U | 卸载或重新加载 UI 横幅，保留回合、血量和补给 |
| X | 卸载两个模块并检查 GC，暂停战斗，方便替换 DLL |
| R | 重新读取描述符、DLL 和资产，恢复到当前波开始时的状态 |
| N / Q | 新开一局 / 卸载并退出。新开一局也会读取已保存的配置 |

正常运行时底部显示 **3 份资产、2 个订阅**。按 `U` 只剩 **1 份资产、1 个订阅**。再按 `X` 两项都归零。按 `R` 恢复游戏。若配置错误，修正文件后再按 `R`，无需退出宿主。

## 修改示例

以下路径均以 `DynamicModuleDemo/` 为根目录。在本地开发模式，游戏直接读取 [Host/modules](Host/modules) 下的资源和描述符。修改前可先备份，`E` 保存的值会一直保留。

### 1. 用两剑打倒训练木桩

在第一波按 `E`，输入 `60` 并回车，敌人会从 120 生命变成 60 生命。按两次 `1` 即可过关。按 `E` 输入 `120` 可以恢复默认初始血量。

还可以用文本编辑器把 [config/goblin.json](Host/modules/config/goblin.json) 改成以下内容，保存后按 `R`。

```json
{
  "name": "训练木桩",
  "hp": 60,
  "hpPerWave": 0,
  "damage": [0, 5]
}
```

每波生命为 `hp + (波次 - 1) × hpPerWave`。`damage` 是循环伤害序列，0 表示不攻击。每波的起手向后移动一格，因此木桩第一波先休息，第二波先打 5 点。要恢复默认配置，可将文件替换为下方内容，再按 `N`。

```json
{ "name": "哥布林", "hp": 120, "hpPerWave": 45, "damage": [14, 0, 3, 18] }
```

想提高难度，可试试原来的重击配置 `[14, 0, 36, 18]`。

### 2. 战斗中换 HUD 文案

保持 UI 开启，先按 `U` 卸载它。用 UTF-8 保存下方两个文件，再按一次 `U`。第一波会显示 **北门警报，敌袭 · 第 1 队**。保留 `{0}` 作为波次占位符。

| 文件 | 示例内容 | 默认内容 |
| --- | --- | --- |
| [ui/hud.txt](Host/modules/ui/hud.txt) | 北门警报 | HUD 更新 |
| [ui/wave-format.txt](Host/modules/ui/wave-format.txt) | 敌袭 · 第 {0} 队 | 第 {0} 波 |

### 3. 不退出宿主，替换敌人 DLL

使用训练木桩配置进入第二波，确认第一次攻击是 5 点。按 `X` 释放 DLL 后，打开 [EnemyModuleEntry.cs](Modules/EnemyModule/EnemyModuleEntry.cs)，把 `int offset = (evt.Wave - 1) % damage.Length;` 改为 `int offset = 0;`。在另一个终端中进入 `DynamicModuleDemo/`，用 Git Bash 运行以下命令。

```sh
./build-modules.sh --modules-only
```

上面的脚本用于标准的 dotnet run 输出。使用 play.cmd 启动时，用 PowerShell 单独编译插件并复制到对应的独立目录。

```powershell
dotnet build Modules/EnemyModule
Copy-Item Modules/EnemyModule/bin/Debug/net11.0/EnemyModule.dll Host/obj/BattleBuild/bin/Host/debug/modules/ -Force
```

构建成功后回到原游戏按 `R`，第二波也会先休息。恢复原来的 `offset` 表达式并重复卸载、构建、重载即可还原。若改动宿主或共享契约，需要退出游戏并重新构建整个解决方案。

## 自动验收

从工作区根目录执行以下三行。省略 `--play` 时宿主自动执行八步验收，检查事件送达、资产回收、模块实例、程序集与 ALC 弱引用以及再次加载。

```sh
cd DynamicModuleDemo
./build-modules.sh
dotnet run --project Host
```

每个模块使用独立的可卸载 `AssemblyLoadContext`（ALC）。引擎自动共享 `DynWheel`，宿主在 `Program.CreateEngine` 里注册 `Host.Contracts`。这样即使插件目录里也有一份契约 DLL，模块和宿主仍使用相同的 `IGameModule` 与 `WaveStartEvent` 类型。

`ui` 通过描述符依赖 `enemy`。为满足活跃资产数 `1 → 3 → 1 → 0`，UI 除 `ui/hud.txt` 外还读取波次模板 `ui/wave-format.txt`。成功时最后一行为 `ALL CHECKS PASSED`，退出码为 0。
