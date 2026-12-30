# DynWheel

DynWheel 是一个用 C# 编写的模块化游戏运行时。引擎负责游戏逻辑的固定步更新、DLL 加载与替换、依赖关系、事件和资源生命周期。宿主决定如何读取输入、呈现画面和保存进度。核心面向 **.NET 8**，只依赖基础类库。仓库里的客户端、测试和原有三个 demo 使用 **.NET 11 SDK**。

![同一份 Comet 模块在 MonoGame DesktopGL 下的实机画面](docs/comet.png)

## 运行

在仓库根目录执行。两个客户端都从自己的输出目录加载同一份 [Comet.Module](samples/Comet.Module/Pilot.cs) 和 [模块描述符](samples/modules/comet.module.json)。构建和发布自动把插件放进 `modules/`。

| 用途 | 命令 |
| --- | --- |
| 终端独立运行 | `dotnet run --project samples/Standalone -c Release` |
| 无窗口回放 360 步 | `dotnet run --project samples/Standalone -c Release -- --check` |
| MonoGame 客户端 | `dotnet run --project samples/MonoGame -c Release` |
| 核心验收和调度分配测量 | `dotnet run --project tests/DynWheel.Checks -c Release` |
| 生成本地 NuGet 包 | `dotnet pack src/DynWheel -c Release -o obj/packages` |

按 **W / S** 或 **↑ / ↓** 驾驶，收集金星加分，碰到红色障碍扣分。**R** 重新加载本关，**Esc** 退出。终端的标准输入或输出被重定向时自动执行回放。MonoGame 示例单独引用 DesktopGL，首次构建需要 NuGet 缓存或联网还原。

想看一次热替换，可以在 MonoGame 运行时将 `samples/MonoGame/bin/Release/net11.0/modules/flight.json` 的 `scrollSpeed` 从 84 改为 140，按 **R**。改为 0 再按 **R** 会触发校验失败，当前航行继续。改回 84 即可。要改逻辑，编译插件后只覆盖输出目录里的 DLL，再按 **R**。

```powershell
dotnet build samples/Comet.Module -c Release
Copy-Item samples/Comet.Module/bin/Release/net8.0/Comet.Module.dll samples/MonoGame/bin/Release/net11.0/modules/ -Force
```

## 接入自己的项目

宿主和模块均可通过项目引用接入 [DynWheel.csproj](src/DynWheel/DynWheel.csproj)，或在本地包源中安装上一步打出的包。一个可以独立编译的简单插件见 [包内示例](src/DynWheel/README.md)。玩法数据放在单独的共享程序集，共享契约应只包含普通数据和事件类型。宿主无需引用玩法实现。

```csharp
using DynWheel;
using Comet;

using var engine = new GameEngine(Path.Combine(AppContext.BaseDirectory, "modules"),
    new EngineOptions
    {
        TickRate = 60,
        MaxStepsPerFrame = 8,
        SharedAssemblies = [typeof(Flight).Assembly],
        Log = (id, message) => Console.WriteLine($"[{id}] {message}")
    });
using var game = engine.Load("comet");
var query = new ReadFlight();
engine.Events.Publish(query);
engine.Events.Publish(new Steer(-1));
engine.Step();
Console.WriteLine(query.Result!.ShipY);
```

### 谁推进时间

| 场景 | 调用 | 行为 |
| --- | --- | --- |
| 独立进程 | `Run(cancellationToken)` | 单调时钟驱动，等待下一步时可以取消 |
| MonoGame 或其他 .NET 宿主 | `Advance(elapsed)` | 累积外部帧时间，每帧可执行零步或多步 |
| 固定步宿主、测试或回放 | `Step()` | 精确执行一个逻辑步 |

每一步发布 `FixedUpdate(Tick, DeltaSeconds)`。同一会话选择一种时钟来源，避免重复计时。长帧最多补算 `MaxStepsPerFrame` 步，多余整步记入 `DroppedSteps`，小数余量以 `Interpolation` 暴露给绘制端。可参考 [终端循环](samples/Standalone/Program.cs)、[共享宿主代码](samples/CometGame.cs) 和 [MonoGame 的 Update 与 Draw](samples/MonoGame/Program.cs)。

### 模块和资源

- 启动时读取目录顶层的 `*.module.json`，校验 ID、依赖环、缺失依赖和相对路径。地址区分大小写，目录分隔符统一用 `/`。通过 `EngineOptions.AssemblyDirectory` 可将编译输出和资源目录分开。仅运行可信插件，可回收的加载上下文不提供安全隔离。
- 每个 ID 共用一个活动实例。每次 `Load` 得到一份独立的 `ModuleLease`，每条依赖边也持有一份引用。先启动依赖，最后一个引用释放时先卸载使用者，再反向释放依赖。不同 ID 可以复用同一 DLL。
- 在 `OnLoad` 里用 `context.Subscribe<T>` 和 `context.Assets.Load<T>`。引擎在卸载时自动解除订阅、调用 `OnUnload`、释放剩余资源、请求卸载程序集。初始化失败也会执行清理，`OnUnload` 需兼容只完成部分初始化的状态。
- 内置 `string` 和 `byte[]`。宿主可注册 `engine.Assets.Register<Texture2D>(s => Texture2D.FromStream(GraphicsDevice, s))`，再用 `game.LoadAsset<Texture2D>("sky.png")` 获取句柄。流只在解码时有效。相同地址与类型的对象共享，按只读使用。最后一个资源引用释放时会调用对象的 `Dispose`。无需使用 MonoGame 的宿主可注册自己的类型。
- 调用方串行操作同一个引擎。事件同步派发，订阅变化从下一次发布起生效，含嵌套发布。模块在生命周期函数中不可发布事件。请在事件派发结束后切换模块，在图形设备所属线程解码和释放 GPU 资源。

### 异步预取与热重载

`engine.PrepareAsync(id, cancellationToken)` 在后台读取入口 DLL、依赖模块及其声明的资源，返回一次性 `PreparedModule`。工作线程不执行模块代码。以 [MonoGame 示例](samples/MonoGame/Program.cs) 为例，按 R 启动预取，后续帧检测任务完成后才调用 `Reload`。同一引擎可用 `Load(snapshot, prepare)` 启动新模块，或用 `Reload(snapshot, prepare)` 替换当前版本。也可以直接同步调用 `Reload(id)`。

- 预取占用与文件总量相关的额外内存，`ByteCount` 可查看字节数。未声明的私有托管依赖仍在使用时从入口 DLL 所在目录解析。预取不会使构造函数、配置解析、JIT 或 GPU 上传变成异步。
- 候选模块通过 `OnLoad` 和可选的 `prepare(AssetScope)` 后才会切换。准备期间的异常会回滚候选资源和订阅。旧模块的卸载回调若在提交后抛错，新版本仍生效，调用方可检查 `lease.Lifetime`。外部文件写入等副作用由业务代码管理。
- 成功后原有模块租约指向新版本，旧资源句柄失效。其他模块仍持有的旧资源会留到最后一次释放。示例重载后重开本关，需保留进度时将数据放在常驻模块或共享契约中。描述符和共享程序集在创建引擎时确定，更新它们需要重建会话或重启宿主。
- 宿主如果缓存插件对象、委托、反射类型或异常，可能阻止程序集回收。用 `lease.Lifetime` 保存弱引用快照。引擎本身不会强制 GC。

## 验收

PowerShell 7 下运行 `./verify.ps1` 发布并检查核心、独立回放和三个原 demo。有图形设备时运行 `./verify.ps1 -Graphics`，额外启动真实 MonoGame 窗口，核对回放结果、帧缓冲和重载时旧纹理的释放。加 `-Configuration Debug` 验证调试构建。输出、日志和截图位于 `obj/verify/<配置>/`。

[核心验收](tests/DynWheel.Checks/Program.cs) 会连续重载关卡 64 次，检查旧实例、程序集和加载上下文均可回收，常驻玩家的资源保持有效。性能测试在预热后运行 100 万次 `Advance`，以一个动态插件和七个宿主订阅者检查固定更新路径的当前线程托管分配。该项要求 0 字节，耗时随硬件与 JIT 状态变化。测量不含模块装卸、资源读取、完整游戏逻辑或渲染。

[原有三个 demo](DynamicModuleDemo/README.md) 已改用这个核心。守城验证依赖、事件顺序和回收。四境漫游验证按位置加载区域、边界滞回和跨区状态。逐星航路验证常驻逻辑、关卡切换、共享资源和存档。原 demo 的 `.module.json` 与资源可沿用，旧插件二进制需用新契约重编译。
