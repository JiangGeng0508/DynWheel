using System.Reflection;

namespace DynWheel;

/// <summary>A diagnostic snapshot containing only weak references to one generation of a plugin.</summary>
public sealed record ModuleLifetime(WeakReference InstanceReference, WeakReference AssemblyReference,
    WeakReference LoadContextReference);

internal sealed class ModuleInstance(ModuleSpec spec, AssetStore assets, EventBus events, long order,
    Action<string, string>? log, bool refresh) : IModuleContext
{
    private readonly Stack<IDisposable> _subscriptions = new();
    private ModuleLoadContext? _context;
    private IGameModule? _instance;
    private bool _active;
    private bool _closed;

    public string ModuleId => spec.Id;
    public AssetScope Assets { get; } = new(assets, spec.Assets, refresh);

    internal ModuleLifetime Start(IReadOnlyDictionary<string, Assembly> shared, Action<AssetScope>? prepare = null)
    {
        _context = new ModuleLoadContext(spec, shared);
        Assembly assembly;
        using (var image = assets.Open(spec.AssemblyPath)) assembly = _context.LoadFromStream(image);
        var type = assembly.GetType(spec.EntryType, throwOnError: true)!;
        if (!typeof(IGameModule).IsAssignableFrom(type))
            throw new InvalidOperationException($"{type.FullName} 未实现 {nameof(IGameModule)}");

        _instance = (IGameModule)Activator.CreateInstance(type)!;
        _instance.OnLoad(this);
        prepare?.Invoke(Assets);
        var lifetime = new ModuleLifetime(new(_instance), new(assembly), new(_context, trackResurrection: true));
        Assets.Commit();
        _active = true;
        return lifetime;
    }

    public void Subscribe<T>(Action<T> handler)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        _subscriptions.Push(events.Subscribe(handler, order));
    }

    public void Publish<T>(T message)
    {
        if (!_active) throw new InvalidOperationException("模块只能在运行期间发布事件");
        events.Publish(message);
    }

    public void Log(string message) => log?.Invoke(ModuleId, message);

    internal void Stop(Cleanup cleanup)
    {
        _active = false;
        _closed = true;
        while (_subscriptions.TryPop(out var token)) cleanup.Try(token.Dispose);
        if (_instance is not null) cleanup.Try(_instance.OnUnload);
        _instance = null;
        Assets.Close(cleanup);
        if (_context is not null) cleanup.Try(_context.Unload);
        _context = null;
    }
}
