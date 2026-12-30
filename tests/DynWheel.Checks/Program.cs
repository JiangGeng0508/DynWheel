using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace DynWheel.Checks;

internal static class Program
{
    private static int Main()
    {
        foreach (var test in new Action[] { Catalog, DependencyGraph, Dispatch, Clock, Reload, Preload,
                     Rollback, ResourceOwnership, ReloadStress, Shutdown, Performance })
        {
            try
            {
                test();
                Console.WriteLine($"PASS {test.Method.Name}");
            }
            catch (Exception error)
            {
                Console.Error.WriteLine($"FAIL {test.Method.Name} {error}");
                return 1;
            }
        }
        return 0;
    }

    private static void Check(bool value, [CallerArgumentExpression(nameof(value))] string? message = null)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static T Expect<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    private static void Empty(GameEngine engine)
    {
        Check(engine.LoadedModuleCount == 0);
        Check(engine.Events.SubscriptionCount == 0);
        Check(engine.Assets.ActiveAssetCount == 0);
    }

    private static string Report(GameEngine engine)
    {
        var list = new List<string>();
        engine.Events.Publish(list);
        return string.Join(',', list);
    }

    private static void Collected(params ModuleLifetime[] snapshots)
    {
        for (int i = 0; i < 5; ++i)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            if (snapshots.All(s => !s.InstanceReference.IsAlive &&
                    !s.AssemblyReference.IsAlive && !s.LoadContextReference.IsAlive)) return;
        }
        throw new InvalidOperationException("Module retained after unloading");
    }

    private static void Catalog()
    {
        using var fixture = new Fixture();
        fixture.Add("a", ["b"]);
        Expect<InvalidDataException>(() => fixture.Open());
        fixture.Add("b", ["a"]);
        Check(Expect<InvalidDataException>(() => fixture.Open()).Message.Contains("a -> b -> a"));
        fixture.Add("b", path: "../probe.dll");
        Expect<InvalidDataException>(() => fixture.Open());
        fixture.Add("b", assets: ["./value.txt"]);
        Expect<InvalidDataException>(() => fixture.Open());
        fixture.Add("b", assets: [fixture.Config]);
        Expect<InvalidDataException>(() => fixture.Open());
        fixture.Add("b", assets: ["value.txt", "value.txt"]);
        Expect<InvalidDataException>(() => fixture.Open());
        fixture.Add("b");
        using (var binaries = new Fixture())
        {
            File.Delete(fixture.Dll);
            using var engine = new GameEngine(fixture.Root, new() { AssemblyDirectory = binaries.Root });
            using var lease = engine.Load(engine.PrepareAsync("a").GetAwaiter().GetResult());
            Check(Report(engine) == "b/v1/0,a/v1/0");
        }
        fixture.Add("b", file: "other");
        Expect<InvalidDataException>(() => fixture.Open());
        Check(fixture.Log.Count == 0);
    }

    private static void DependencyGraph()
    {
        using var fixture = new Fixture();
        fixture.Add("root", ["left", "right"]);
        fixture.Add("left", ["base"]);
        fixture.Add("right", ["base"]);
        fixture.Add("base");
        using var engine = fixture.Open();
        Check(engine.AvailableModules.Count() == 4);
        using var first = engine.Load("root");
        using var second = engine.Load("root");
        using var keep = engine.Load("base");
        Check(first.Lifetime == second.Lifetime);
        Check(engine.LoadedModuleCount == 4 && engine.Assets.ActiveAssetCount == 1);
        engine.Step();
        Check(Report(engine) == "base/v1/1,left/v1/1,right/v1/1,root/v1/1");
        first.Dispose();
        first.Dispose();
        Check(second.IsValid && !first.IsValid && fixture.Log.Count == 0);
        second.Dispose();
        Check(engine.LoadedModuleCount == 1 && Report(engine) == "base/v1/1");
        keep.Dispose();
        Check(string.Join(',', fixture.Log) == "root/stop,right/stop,left/stop,base/stop");
        Empty(engine);
        Collected(first.Lifetime, keep.Lifetime);
        GC.KeepAlive(engine);
    }

    private static void Dispatch()
    {
        var bus = new EventBus();
        var seen = new List<int>();
        IDisposable? second = null;
        using var first = bus.Subscribe<int>(value =>
        {
            seen.Add(value);
            if (value != 1) return;
            second!.Dispose();
            bus.Subscribe<int>(n => seen.Add(n * 100));
            bus.Publish(2);
        });
        second = bus.Subscribe<int>(n => seen.Add(n * 10));
        bus.Publish(1);
        Check(seen.SequenceEqual([1, 2, 200, 10]));
        second.Dispose();
        Check(bus.SubscriptionCount == 2);

        using var fixture = new Fixture();
        fixture.Add("one");
        using var engine = fixture.Open();
        using var lease = engine.Load("one");
        using var sub = engine.Events.Subscribe<int>(_ => lease.Dispose());
        Expect<InvalidOperationException>(() => engine.Events.Publish(0));
        Check(lease.IsValid);
        lease.Dispose();
        sub.Dispose();
        Empty(engine);
    }

    private static void Clock()
    {
        using var fixture = new Fixture();
        using var engine = new GameEngine(fixture.Root, new EngineOptions { TickRate = 60, MaxStepsPerFrame = 4 });
        long observed = 0;
        using var listener = engine.Events.Subscribe<FixedUpdate>(step =>
        {
            Check(step.Tick == ++observed && step.DeltaSeconds == 1.0 / 60);
        });
        Expect<ArgumentOutOfRangeException>(() => engine.Advance(TimeSpan.FromTicks(-1)));
        for (int i = 0; i < 1000; i++) engine.Advance(TimeSpan.FromMilliseconds(1));
        Check(observed == 60 && engine.Interpolation == 0 && engine.DroppedSteps == 0);
        Check(engine.Advance(TimeSpan.FromMilliseconds(1025)) == 4);
        Check(engine.Interpolation == .5 && engine.DroppedSteps == 57);
        engine.Step();
        Check(observed == 65 && engine.Interpolation == .5);
        Check(engine.Advance(TimeSpan.MaxValue) == 4 && engine.Interpolation is >= 0 and < 1);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        using var cancel = engine.Events.Subscribe<FixedUpdate>(_ => stop.Cancel());
        engine.Run(stop.Token);
        Check(observed >= 70);
        Expect<ArgumentOutOfRangeException>(() => new GameEngine(fixture.Root, new() { TickRate = 0 }));
        Expect<ArgumentOutOfRangeException>(() => new GameEngine(fixture.Root, new() { MaxStepsPerFrame = 0 }));
    }

    private static void Reload()
    {
        using var fixture = new Fixture();
        fixture.Add("child", ["base"]);
        fixture.Add("base");
        using var engine = fixture.Open();
        using var child = engine.Load("child");
        using var lease = engine.Load("base");
        using var copy = engine.Load("base");
        var old = lease.Lifetime;
        using var handle = lease.LoadAsset<string>("value.txt");
        engine.Step();
        File.WriteAllText(fixture.Config, "reject");
        Expect<InvalidDataException>(() => engine.Reload("base"));
        Check(handle.IsValid && lease.Lifetime == old && engine.Assets.ActiveAssetCount == 1);
        File.WriteAllBytes(fixture.Dll, [0, 1, 2]);
        Expect<BadImageFormatException>(() => engine.Reload("base"));
        fixture.Install();
        File.WriteAllText(fixture.Config, "v2");
        AssetHandle<byte[]>? candidate = null;
        Expect<IOException>(() => engine.Reload("base", scope =>
        {
            candidate = scope.Load<byte[]>("value.txt");
            throw new IOException("renderer rejected texture");
        }));
        Check(candidate is { IsValid: false } && engine.Assets.ActiveAssetCount == 1);
        engine.Step();
        Check(Report(engine) == "base/v1/2,child/v1/2" && engine.Events.SubscriptionCount == 6);

        engine.Reload("base");
        Check(!handle.IsValid && lease.Lifetime != old && lease.Lifetime == copy.Lifetime);
        Check(engine.Assets.ActiveAssetCount == 2);
        Check(Report(engine) == "base/v2/0,child/v1/2");
        engine.Step();
        Check(Report(engine) == "base/v2/3,child/v1/3");
        Collected(old);
        child.Dispose();
        Check(engine.Assets.ActiveAssetCount == 1 && engine.IsLoaded("base"));
        copy.Dispose();
        lease.Dispose();
        Empty(engine);
        Collected(lease.Lifetime, child.Lifetime);
        GC.KeepAlive(engine);
    }

    private static void Rollback()
    {
        using var fixture = new Fixture();
        fixture.Add("base");
        fixture.Add("bad", ["base"]);
        fixture.Add("missing", ["base"], "missing.dll");
        fixture.Add("denied", assets: []);
        using var engine = fixture.Open();
        Expect<InvalidDataException>(() => engine.Load("bad"));
        Empty(engine);
        Expect<InvalidOperationException>(() => engine.Load("denied"));
        Empty(engine);
        using var lease = engine.Load("base");
        Expect<FileNotFoundException>(() => engine.Load("missing"));
        Check(Report(engine) == "base/v1/0" && lease.IsValid && engine.LoadedModuleCount == 1);
        lease.Dispose();
        Empty(engine);
    }

    private static void Preload()
    {
        using var fixture = new Fixture();
        fixture.Add("child", ["base"]);
        fixture.Add("base");
        using var engine = fixture.Open();
        using var another = fixture.Open();
        Expect<OperationCanceledException>(() => engine.PrepareAsync("child", new CancellationToken(true))
            .GetAwaiter().GetResult());
        var snapshot = engine.PrepareAsync("child").GetAwaiter().GetResult();
        Check(snapshot.ByteCount == new FileInfo(fixture.Dll).Length + 2);
        Empty(engine);
        Expect<ArgumentException>(() => another.Load(snapshot));
        File.Delete(fixture.Config);
        File.Delete(fixture.Dll);
        int thread = Environment.CurrentManagedThreadId;
        AssetHandle<byte[]>? data = null;
        using var lease = engine.Load(snapshot, scope =>
        {
            Check(Environment.CurrentManagedThreadId == thread);
            data = scope.Load<byte[]>("value.txt");
            Expect<InvalidOperationException>(() => engine.Events.Publish(42));
        });
        Check(data!.Asset.AsSpan().SequenceEqual("v1"u8));
        Check(Report(engine) == "base/v1/0,child/v1/0");
        Expect<InvalidOperationException>(() => engine.Load(snapshot));
        Expect<FileNotFoundException>(() => engine.PrepareAsync("child").GetAwaiter().GetResult());
        fixture.Install();
        File.WriteAllText(fixture.Config, "v2");
        var pending = engine.PrepareAsync("child");
        engine.Step();
        var next = pending.GetAwaiter().GetResult();
        File.WriteAllText(fixture.Config, "v3");
        engine.Reload(next);
        Check(Report(engine) == "base/v1/1,child/v2/0");
        Check(!data.IsValid);
        lease.Dispose();
        Empty(engine);
    }

    private sealed class Resource : IDisposable
    {
        public int Releases;
        public void Dispose() => Releases++;
    }

    private static void ResourceOwnership()
    {
        using var fixture = new Fixture();
        fixture.Add("a");
        fixture.Add("b");
        using var engine = fixture.Open();
        engine.Assets.Register(_ => new Resource());
        using var a = engine.Load("a");
        using var b = engine.Load("b");
        using var first = a.LoadAsset<Resource>("value.txt");
        using var second = b.LoadAsset<Resource>("value.txt");
        using var binary = a.LoadAsset<byte[]>("value.txt");
        Check(binary.Asset.SequenceEqual("v1"u8.ToArray()));
        var resource = first.Asset;
        Check(resource == second.Asset && engine.Assets.ActiveAssetCount == 3);
        Expect<InvalidOperationException>(() => a.LoadAsset<string>("undeclared"));
        Expect<NotSupportedException>(() => a.LoadAsset<int>("value.txt"));
        first.Dispose();
        Expect<ObjectDisposedException>(() => _ = first.Asset);
        a.Dispose();
        Check(!binary.IsValid && resource.Releases == 0);
        b.Dispose();
        Check(!second.IsValid && resource.Releases == 1);
        Empty(engine);
    }

    private static void Shutdown()
    {
        using var fixture = new Fixture();
        fixture.Add("base");
        fixture.Add("broken", ["base"]);
        using var engine = fixture.Open();
        var lease = engine.Load("broken");
        // An OnUnload failure is reported after committing a successful replacement.
        var previous = lease.Lifetime;
        File.WriteAllText(fixture.Config, "v2");
        Expect<AggregateException>(() => engine.Reload("broken"));
        Check(lease.Lifetime != previous && Report(engine) == "base/v1/0,broken/v2/0");
        var handle = lease.LoadAsset<byte[]>("value.txt");
        engine.Assets.OnAssetUnloaded += _ => throw new IOException("cleanup");
        var error = Expect<AggregateException>(engine.Dispose);
        Check(error.Flatten().InnerExceptions.Count == 4);
        Empty(engine);
        Check(!lease.IsValid && !handle.IsValid);
        Expect<ObjectDisposedException>(() => engine.Step());
        Expect<ObjectDisposedException>(() => engine.Load("base"));
        lease.Dispose();
        engine.Dispose();
    }

    private static void ReloadStress()
    {
        using var fixture = new Fixture();
        fixture.Add("player");
        fixture.Add("level", ["player"]);
        using var engine = fixture.Open();
        engine.Assets.Register(_ => new Resource());
        using var player = engine.Load("player");
        using var level = engine.Load("level");
        var retained = player.LoadAsset<Resource>("value.txt");
        var retired = new ModuleLifetime[64];
        AssetHandle<Resource>? current = null;
        for (int i = 0; i < retired.Length; ++i)
        {
            retired[i] = level.Lifetime;
            var old = current?.Asset;
            File.WriteAllText(fixture.Config, $"generation-{i}");
            engine.Reload("level", scope => current = scope.Load<Resource>("value.txt"));
            engine.Step();
            Check(old is null || old.Releases == 1);
            Check(retained.Asset.Releases == 0 && current!.Asset.Releases == 0);
            Check(engine.LoadedModuleCount == 2 && engine.Assets.ActiveAssetCount == 4);
            Check(engine.Events.SubscriptionCount == 6);
            Check(Report(engine) == $"player/v1/{i + 1},level/generation-{i}/{i + 1}");
        }
        Collected(retired);
        level.Dispose();
        Check(engine.Assets.ActiveAssetCount == 2 && !current!.IsValid);
        player.Dispose();
        Empty(engine);
        GC.KeepAlive(engine);
    }

    private static void Performance()
    {
        using var fixture = new Fixture();
        fixture.Add("probe");
        using var engine = fixture.Open();
        using var lease = engine.Load("probe");
        long sum = 0;
        for (int i = 0; i < 7; ++i) engine.Events.Subscribe<FixedUpdate>(step => sum += step.Tick);
        const int iterations = 1_000_000;
        var elapsed = TimeSpan.FromTicks(166_667);
        for (int i = 0; i < 50_000; ++i) engine.Advance(elapsed);
        long initial = engine.Tick;
        long before = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < iterations; ++i) engine.Advance(elapsed);
        var time = Stopwatch.GetElapsedTime(start);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(sum == 7 * engine.Tick * (engine.Tick + 1) / 2);
        Console.WriteLine($"{iterations:N0} Advance, {engine.Tick - initial:N0} ticks, 8 handlers, " +
            $"{time.TotalMilliseconds:F2} ms, {bytes} B allocated");
        Check(bytes == 0);
    }
}
