using System.Reflection;

namespace DynWheel;

/// <summary>One serial game session. Apply module changes between dispatches, on the host's update thread.</summary>
public sealed partial class GameEngine : IDisposable
{
    private readonly Dictionary<string, ModuleSpec> _catalog;
    private readonly Dictionary<string, ModuleSlot> _loaded = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Assembly> _shared = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ModuleSlot> _startOrder = [];
    private readonly Action<string, string>? _log;
    private bool _disposed;

    public EventBus Events { get; } = new();
    public AssetStore Assets { get; }
    public int LoadedModuleCount => _loaded.Count;
    public IEnumerable<string> AvailableModules => _catalog.Keys;
    public bool IsLoaded(string id) => _loaded.ContainsKey(id);

    public GameEngine(string directory, EngineOptions? options = null)
    {
        options ??= new();
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TickRate, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.TickRate, TimeSpan.TicksPerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxStepsPerFrame, 1);
        TickRate = options.TickRate;
        MaxStepsPerFrame = options.MaxStepsPerFrame;
        _log = options.Log;
        string root = Path.GetFullPath(directory);
        _catalog = ModuleCatalog.Read(root, Path.GetFullPath(options.AssemblyDirectory ?? root));
        Assets = new AssetStore(root);
        foreach (var assembly in options.SharedAssemblies.Prepend(typeof(IGameModule).Assembly))
        {
            var name = assembly.GetName().Name!;
            if (assembly.IsCollectible || (!_shared.TryAdd(name, assembly) && _shared[name] != assembly))
                throw new ArgumentException($"无效或冲突的共享程序集 {name}");
        }
    }

    internal void CheckBoundary()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Events.ChangingModules || Events.Dispatching || Assets.InCallback)
            throw new InvalidOperationException("请在事件派发和生命周期回调结束后操作引擎");
    }

    private void BeginChange(PreparedModule? snapshot)
    {
        CheckBoundary();
        Assets.Prepared = snapshot?.Take(_catalog);
        Events.ChangingModules = true;
    }

    private void EndChange()
    {
        Assets.Prepared = null;
        Events.ChangingModules = false;
    }

    public ModuleLease Load(string id) => LoadCore(id, null, null);

    public ModuleLease Load(PreparedModule snapshot, Action<AssetScope>? prepare = null) =>
        LoadCore(snapshot.ModuleId, snapshot, prepare);

    private ModuleLease LoadCore(string id, PreparedModule? snapshot, Action<AssetScope>? prepare)
    {
        BeginChange(snapshot);
        try { return new ModuleLease(Acquire(id, prepare)); }
        finally { EndChange(); }
    }

    private ModuleSlot Acquire(string id, Action<AssetScope>? prepare = null)
    {
        if (_loaded.TryGetValue(id, out var existing))
        {
            if (prepare is not null) throw new InvalidOperationException($"模块 {id} 已启动，请使用 Reload 更新资源");
            existing.References++;
            return existing;
        }
        if (!_catalog.TryGetValue(id, out var spec)) throw new KeyNotFoundException($"找不到模块 {id}");

        var slot = new ModuleSlot(this, spec);
        try
        {
            foreach (var dependency in spec.Dependencies) slot.Dependencies.Add(Acquire(dependency));
            slot.Order = Events.NextOrder();
            slot.Instance = new ModuleInstance(spec, Assets, Events, slot.Order, _log, refresh: false);
            slot.Lifetime = slot.Instance.Start(_shared, prepare);
            _loaded.Add(id, slot);
            _startOrder.Add(slot);
            return slot;
        }
        catch (Exception error)
        {
            var cleanup = new Cleanup();
            Stop(slot, cleanup);
            cleanup.Finish($"加载 {id} 后回滚失败", error);
            throw;
        }
    }

    /// <summary>Replace code and assets for all leases. Startup failure keeps the old generation running.</summary>
    public void Reload(string id, Action<AssetScope>? prepare = null) => ReloadCore(id, null, prepare);

    public void Reload(PreparedModule snapshot, Action<AssetScope>? prepare = null) =>
        ReloadCore(snapshot.ModuleId, snapshot, prepare);

    private void ReloadCore(string id, PreparedModule? snapshot, Action<AssetScope>? prepare)
    {
        CheckBoundary();
        if (!_loaded.TryGetValue(id, out var slot)) throw new InvalidOperationException($"模块尚未加载 {id}");
        BeginChange(snapshot);
        try
        {
            var previous = slot.Instance!;
            var next = new ModuleInstance(slot.Spec, Assets, Events, slot.Order, _log, refresh: true);
            var cleanup = new Cleanup();
            try { slot.Lifetime = next.Start(_shared, prepare); }
            catch (Exception error)
            {
                next.Stop(cleanup);
                cleanup.Finish($"重载 {id} 后回滚失败", error);
                throw;
            }
            slot.Instance = next;
            previous.Stop(cleanup);
            cleanup.Finish($"模块 {id} 已切换，但旧版本未能正常清理");
        }
        finally { EndChange(); }
    }

    internal void Release(ModuleSlot slot)
    {
        BeginChange(null);
        try
        {
            var cleanup = new Cleanup();
            Release(slot, cleanup);
            cleanup.Finish($"卸载模块 {slot.Spec.Id} 失败");
        }
        finally { EndChange(); }
    }

    private void Release(ModuleSlot slot, Cleanup cleanup)
    {
        if (--slot.References == 0) Stop(slot, cleanup);
    }

    private void Stop(ModuleSlot slot, Cleanup cleanup)
    {
        _loaded.Remove(slot.Spec.Id);
        _startOrder.Remove(slot);
        slot.Engine = null;
        var instance = slot.Instance;
        slot.Instance = null;
        instance?.Stop(cleanup);
        for (int i = slot.Dependencies.Count - 1; i >= 0; --i)
            Release(slot.Dependencies[i], cleanup);
        slot.Dependencies.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        CheckBoundary();
        _disposed = true;
        Events.ChangingModules = true;
        var cleanup = new Cleanup();
        while (_startOrder.Count != 0) Stop(_startOrder[^1], cleanup);
        Events.Close();
        Assets.Close();
        cleanup.Finish("关闭引擎时清理失败");
    }
}
