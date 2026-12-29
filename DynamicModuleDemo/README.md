# DynamicModuleDemo

需要 **.NET 11 SDK** 和 POSIX shell（Windows 可用 Git Bash）。从工作区根目录执行以下三行，脚本会运行 `dotnet build` 并将两个模块 DLL 复制到 `Host/modules/`。

```sh
cd DynamicModuleDemo
./build-modules.sh
dotnet run --project Host
```

每个模块使用独立的可卸载 `AssemblyLoadContext`（ALC）。解析 `Host.Contracts` 和系统程序集时，`Load` 返回 `null`，让默认 ALC 提供共享程序集。若模块各自加载一份契约，名称相同的 `IGameModule` 和 `WaveStartEvent` 也会被视为不同的类型，导致入口转换失败或事件无法送达。

`ui` 通过描述符依赖 `enemy`。为满足活跃资产数 `1 → 3 → 1 → 0`，UI 除 `ui/hud.txt` 外还读取波次模板 `ui/wave-format.txt`。成功时最后一行为 `ALL CHECKS PASSED`，退出码为 0。
