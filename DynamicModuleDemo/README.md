# 烽火隘口 · DynamicModuleDemo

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

以下路径均以 `DynamicModuleDemo/` 为根目录。在本地开发模式，游戏直接读取 [Host/modules](Host/modules) 下的文件。修改前可先备份，`E` 保存的值会一直保留。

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
{ "name": "哥布林", "hp": 120, "hpPerWave": 45, "damage": [14, 0, 36, 18] }
```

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

使用 PowerShell 时也可以只编译并复制敌人模块。

```powershell
dotnet build Modules/EnemyModule
Copy-Item Modules/EnemyModule/bin/Debug/net11.0/EnemyModule.dll Host/modules/ -Force
```

构建成功后回到原游戏按 `R`，第二波也会先休息。恢复原来的 `offset` 表达式并重复卸载、构建、重载即可还原。若改动宿主或共享契约，需要退出游戏并重新构建整个解决方案。

## 自动验收

从工作区根目录执行以下三行。省略 `--play` 时宿主自动执行八步验收，检查事件送达、资产回收、模块实例、程序集与 ALC 弱引用以及再次加载。

```sh
cd DynamicModuleDemo
./build-modules.sh
dotnet run --project Host
```

每个模块使用独立的可卸载 `AssemblyLoadContext`（ALC）。解析 `Host.Contracts` 和系统程序集时，`Load` 返回 `null`，让默认 ALC 提供共享程序集。若模块各自加载一份契约，名称相同的 `IGameModule` 和 `WaveStartEvent` 也会被视为不同的类型，导致入口转换失败或事件无法送达。

`ui` 通过描述符依赖 `enemy`。为满足活跃资产数 `1 → 3 → 1 → 0`，UI 除 `ui/hud.txt` 外还读取波次模板 `ui/wave-format.txt`。成功时最后一行为 `ALL CHECKS PASSED`，退出码为 0。
