using System.Runtime.CompilerServices;
using System.Text;
using Host.Contracts;
using Host.Explore;
using Host.Sky;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host;

internal static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            var moduleDir = Path.Combine(AppContext.BaseDirectory, "modules");
            if (args is ["--play"] or ["--play3d"] or ["--play3d", "--no-browser"] or ["--check3d"]
                or ["--sky"] or ["--sky", "--no-browser"] or ["--check-sky"])
            {
                // 交互模式从源码目录重读插件和资产。发布目录使用随附的 modules。
                var project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
                // Only the SDK's bin/<configuration>/<framework> layout is a source run.
                // A published copy under obj may also have Host.csproj three parents up.
                if (new DirectoryInfo(AppContext.BaseDirectory).Parent?.Parent?.Name == "bin" &&
                    File.Exists(Path.Combine(project, "Host.csproj")))
                    moduleDir = Path.Combine(project, "modules");
                if (args[0] == "--play") return new PlaySession(moduleDir).Run();
                if (args[0] == "--check3d") return ExploreChecks.Run(moduleDir);
                if (args[0] == "--check-sky") return SkyChecks.Run(moduleDir);
                if (args[0] == "--sky") return SkyServer.Run(moduleDir, args.Length == 1).GetAwaiter().GetResult();
                return ExploreServer.Run(moduleDir, args.Length == 1).GetAwaiter().GetResult();
            }
            if (args.Length != 0)
            {
                Console.Error.WriteLine("可用参数 --play、--play3d [--no-browser]、--check3d、--sky [--no-browser]、--check-sky。省略参数执行原八步验收。");
                return 1;
            }

            var assets = new AssetSystem(moduleDir);
            assets.OnAssetUnloaded += address => Console.WriteLine($"  资产已释放 {address}");
            var events = new EventBus();
            var senders = new List<string>();
            var loader = new ModuleLoader(moduleDir, assets, events, (id, message) =>
            {
                senders.Add(id);
                Console.WriteLine($"  [{id}] {message}");
            });

            void CheckCounts(int expectedAssets, int expectedSubscriptions)
            {
                Console.WriteLine($"  ActiveAssetCount = {assets.ActiveAssetCount}, SubscriptionCount = {events.SubscriptionCount}");
                if (assets.ActiveAssetCount != expectedAssets || events.SubscriptionCount != expectedSubscriptions)
                    throw new InvalidOperationException($"预期资产数 {expectedAssets}，订阅数 {expectedSubscriptions}");
            }

            void PublishAndCheck(WaveStartEvent evt, params string[] expected)
            {
                senders.Clear();
                events.Publish(evt);
                if (!senders.SequenceEqual(expected))
                    throw new InvalidOperationException(
                        $"第 {evt.Wave} 波预期收到 [{string.Join(", ", expected)}] 的日志，实际 [{string.Join(", ", senders)}]");
            }

            // 让加载和回调的栈帧先退出，避免 JIT 延长临时强引用的生命周期。
            [MethodImpl(MethodImplOptions.NoInlining)]
            (ModuleHandle, ModuleHandle) FirstRun()
            {
                Console.WriteLine("1. 加载 enemy");
                using var enemy = loader.Load("enemy");
                CheckCounts(1, 1);

                Console.WriteLine("2. 加载 ui，复用依赖 enemy");
                using var ui = loader.Load("ui");
                CheckCounts(3, 2);

                Console.WriteLine("3. 发布 WaveStartEvent(3)");
                PublishAndCheck(new WaveStartEvent(3), "enemy", "ui");

                Console.WriteLine("4. 卸载 ui");
                ui.Dispose();
                CheckCounts(1, 1);

                Console.WriteLine("5. 卸载 enemy");
                enemy.Dispose();
                CheckCounts(0, 0);
                return (enemy, ui);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            ModuleHandle Reload()
            {
                using var enemy = loader.Load("enemy");
                CheckCounts(1, 1);
                PublishAndCheck(new WaveStartEvent(4), "enemy");
                enemy.Dispose();
                CheckCounts(0, 0);
                return enemy;
            }

            var (enemy, ui) = FirstRun();
            Console.WriteLine("6. 强制 GC 并检查弱引用");
            CheckCollected(enemy, ui);

            Console.WriteLine("7. 重新加载 enemy，发布事件后再次卸载");
            CheckCollected(Reload());
            GC.KeepAlive(loader);

            Console.WriteLine("8. 所有检查完成");
            Console.WriteLine("ALL CHECKS PASSED");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"ERROR: {error}");
            return 1;
        }
    }

    internal static void CheckCollected(params ModuleHandle[] modules)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        foreach (var module in modules)
        {
            bool instance = module.InstanceReference.IsAlive;
            bool assembly = module.AssemblyReference.IsAlive;
            bool alc = module.LoadContextReference.IsAlive;
            Console.WriteLine($"  [{module.ModuleId}] Instance.IsAlive = {instance}, Assembly.IsAlive = {assembly}, ALC.IsAlive = {alc}");
            if (instance || assembly || alc)
                throw new InvalidOperationException($"模块 {module.ModuleId} 卸载后仍存活，请检查事件订阅、静态引用和加载上下文");
        }
    }
}
