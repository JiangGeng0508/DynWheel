using System.Runtime.CompilerServices;
using Host.Contracts;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host.Explore;

internal sealed class ExploreSession : IDisposable
{
    private readonly AssetSystem _assets;
    private readonly EventBus _events = new();
    private readonly ModuleLoader _loader;
    private readonly ModuleHandle _player;
    private ModuleHandle? _scene;
    private bool _disposed;

    public World World { get; private set; } = null!;
    public int Revision { get; private set; }
    public int Assets => _assets.ActiveAssetCount;
    public int Subscriptions => _events.SubscriptionCount;
    public RegionStream Regions { get; }

    public ExploreSession(string moduleDir)
    {
        _assets = new AssetSystem(moduleDir);
        _loader = new ModuleLoader(moduleDir, _assets, _events, (id, text) => Console.WriteLine($"[{id}] {text}"));
        Regions = new RegionStream(_loader, _events);
        _player = _loader.Load("player");
        try { Switch("shrine"); }
        catch { Dispose(); throw; }
    }

    // 先准备候选场景。两个场景同时订阅时，只有指定 ID 会应答。
    [MethodImpl(MethodImplOptions.NoInlining)]
    private (ModuleHandle, World) Prepare(string id)
    {
        var candidate = _loader.Load(id);
        try
        {
            var request = new SceneRequest(id);
            _events.Publish(request);
            if (request.Result is not { } world || world.Id != id || world.Stars.Count != 3 ||
                world.Heights.Length != (2 * world.Extent + 1) * (2 * world.Extent + 1))
                throw new InvalidDataException($"场景 {id} 未提供完整的世界数据");
            return (candidate, world);
        }
        catch
        {
            candidate.Dispose();
            throw;
        }
    }

    public void Switch(string id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (id is not ("shrine" or "dunes" or "aurora" or "city")) throw new ArgumentException("未知场景");
        if (id == _scene?.ModuleId) return;
        var old = _scene;
        var next = Prepare(id);
        if (old is not null) Regions.Clear(World);
        (_scene, World) = next;
        Revision++;
        Release(old);
        if (World.Regions.Count != 0) Step(new());
        Console.WriteLine($"  player + {id}  |  活跃资产 {Assets}  事件订阅 {Subscriptions}");
    }

    public PlayerState Step(PlayerInput input)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var frame = new PlayerFrame(World, input);
        _events.Publish(frame);
        var player = frame.Result ?? throw new InvalidOperationException("没有玩家控制器应答");
        Regions.Update(World, player.X, player.Z);
        return player;
    }

    private static void Release(ModuleHandle? module)
    {
        if (module is null) return;
        module.Dispose();
        Program.CheckCollected(module);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            try { if (_scene is not null) Regions.Clear(World); }
            finally { Release(_scene); }
        }
        finally { Release(_player); }
        Console.WriteLine($"已退出  |  活跃资产 {Assets}  事件订阅 {Subscriptions}");
        if (Assets != 0 || Subscriptions != 0)
            throw new InvalidOperationException("3D 模块卸载后仍有资产或事件订阅");
    }
}
