# DynWheel

基于 .NET 8 的模块化游戏运行时。核心只依赖 .NET 基础类库。可以自带循环运行，也可以嵌入 MonoGame 等 .NET 客户端。宿主、插件和共享游戏契约引用同一版 DynWheel。

```csharp
using DynWheel;

using var engine = new GameEngine(Path.Combine(AppContext.BaseDirectory, "modules"));
using var level = engine.Load("level");
engine.Step();
```

在 `modules/level.module.json` 声明模块，将编译好的 `Level.dll` 和资源放在同一目录。

```json
{
  "id": "level",
  "assemblyPath": "Level.dll",
  "entryType": "Level",
  "dependencies": [],
  "assets": ["level.txt"]
}
```

```csharp
using DynWheel;

public sealed class Level : IGameModule
{
    public void OnLoad(IModuleContext context)
    {
        var text = context.Assets.Load<string>("level.txt");
        context.Subscribe<FixedUpdate>(step =>
        {
            if (step.Tick == 1) context.Log(text.Asset);
        });
    }

    public void OnUnload() { }
}
```

给 `EngineOptions.Log` 传日志函数即可接收模块消息。实时宿主调用 `engine.Advance(elapsed)`，独立运行调用 `engine.Run(cancellationToken)`。在一次事件派发结束后调用 `engine.Reload("level")` 可替换 DLL 和资源。用 `EngineOptions.SharedAssemblies` 共享单独编译的游戏契约程序集。

每个引擎按串行方式调用。只加载可信本地插件。卸载会解除订阅并释放模块持有的资源。请勿在宿主保留插件实例、反射对象或回调。
